using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.Http;

record LinkInfo(string Name,IPAddress[] Addresses,IPAddress[] Gates,IPAddress[] Dns){
 public static bool Usable(IPAddress a)=>!IPAddress.IsLoopback(a)&&!a.IsIPv6LinkLocal&&!a.Equals(IPAddress.Any)&&!a.Equals(IPAddress.IPv6Any)&&!a.ToString().StartsWith("169.254.");
 public bool Ready=>Addresses.Any(Usable);
 public static LinkInfo[] Scan(){
  var list=new List<LinkInfo>();
  foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){
   if(nic.NetworkInterfaceType==NetworkInterfaceType.Loopback||nic.OperationalStatus!=OperationalStatus.Up)continue;
   try{
    var p=nic.GetIPProperties();
    list.Add(new(nic.Name,p.UnicastAddresses.Where(u=>u.DuplicateAddressDetectionState is DuplicateAddressDetectionState.Preferred or DuplicateAddressDetectionState.Deprecated).Select(u=>u.Address).ToArray(),
     p.GatewayAddresses.Select(x=>x.Address).Where(a=>!a.Equals(IPAddress.Any)&&!a.Equals(IPAddress.IPv6Any)).ToArray(),p.DnsAddresses.ToArray()));
   }catch(NetworkInformationException){}
  }
  return list.OrderByDescending(n=>n.Ready&&n.Gates.Length>0).ThenByDescending(n=>n.Ready).ToArray();
 }
}
record Finding(string Name,string Value,int Level=0);
record Report(LinkInfo[] Links,ProxyState Proxy,bool? Ping=null,bool? Resolve=null,int? Http=null){
 public Physical[] Devices{get;init;}=[];
 public LinkInfo Ethernet=>Links.FirstOrDefault(x=>Devices.Any(d=>d.Up&&!d.Wireless&&x.Name==d.Name));
 public string LocalIp=>Ethernet==null?"未连接实体以太网":Ethernet.Addresses.FirstOrDefault(ip=>LinkInfo.Usable(ip)&&ip.AddressFamily==AddressFamily.InterNetwork)?.ToString()??"未获得局域网地址";
 public const string Site="www.microsoft.com";
 public Report SelectNic(string name){
  int i=Array.FindIndex(Links,n=>n.Name==name);
  if(i<=0)return this;
  return new(Links.Skip(i).Concat(Links.Take(i)).ToArray(),Proxy){Devices=Devices};
 }
 public bool Online=>Http.HasValue;
 public LinkInfo Main=>Links.FirstOrDefault();
 public IPAddress Gateway=>Main?.Gates.FirstOrDefault();
 public bool Dead=>Proxy is {Manual:true,Listening:false};
 public string Advice(){
  if(Main==null)return "没有发现已连接的网卡。先检查网线或 Wi-Fi，再点重新检查。";
  if(!Main.Ready)return "没有可用的网络地址。检查自动获取地址设置，或重新连接网络。";
  if(Dead)return "本机代理端口没有程序监听。先重启代理软件，确认不用代理时再考虑关闭。";
  if(Online&&Http<0&&Resolve==false)return "域名解析和网页测试都没成功。先确认网络已接入，再检查 DNS 与代理。";
  if(Online&&Http<0)return "网页测试没有成功。可能与站点、代理或网络限制有关，可换个网站交叉验证。";
  if(Http>=400)return "已收到 HTTP 响应，但网站或代理返回错误。请核对访问权限和代理设置。";
  if(Online&&Resolve==false)return "网页有响应，但系统域名解析失败。代理可能代为解析，请检查 DNS 设置。";
  if(Gateway==null)return "未看到常规网关，隧道或自定义路由也可能正常工作。可运行联网复测。";
  if(Main.Dns.Length==0)return "这张网卡没有列出 DNS 服务器。可运行联网复测，确认系统能否解析域名。";
  if(Proxy==null)return "未能读取系统代理。可打开 Windows 代理设置检查。";
  return Online?"测试站点已响应。若只有个别应用断网，请检查该应用的代理和联网权限。":"所选网卡配置暂未发现明显异常。需要确认网页能否打开时，点「联网复测」。";
 }
 public Finding[] Rows(){
  var a=Main;var p=Proxy;
  string mode=p==null?"未能读取":p.Manual?p.Listening switch{true=>"本机代理端口正在监听",false=>"本机代理端口没有监听",_=>"已开启手动代理，未验证服务"}:"手动代理已关闭";
  if(p?.Pac==true)mode+=" · 脚本已启用";
  if(p?.Auto==true)mode+=" · 自动检测";
  if(p?.Managed==true)mode+=" · 策略管理";
  bool hasDns=a?.Dns.Length>0;
  return [
   new("网络适配器",a==null?"未检测到已连接的网卡":a.Name+"   ·   共 "+Links.Length+" 张已连接",a==null?2:0),
   new("网络地址",a?.Ready==true?"已分配可用地址":"未获取可用地址",a?.Ready==true?0:2),
   new("网关",Gateway==null?"未列出常规网关":Ping switch{true=>"已响应",false=>"未回应，可能禁用了回显",_=>"已配置   ·   未发送测试包"},Gateway==null||Ping==false?1:0),
   new("域名解析",Resolve switch{true=>"系统成功解析测试域名",false=>"解析失败或超时",_=>hasDns?"已配置 "+a.Dns.Length+" 个 DNS 地址   ·   未查询":"未列出 DNS 地址"},Resolve==false?2:Resolve==null&&!hasDns?1:0),
   new("系统代理",mode,Dead?2:p==null||p.Manual&&p.Listening!=true?1:3),
   new("网页访问",Http switch{null=>"未访问外部网站",<0=>"HTTPS 连接失败或超时",_=>"测试站点响应   ·   HTTP "+Http},Http switch{null=>3,<0=>2,>=400=>1,_=>0})];
 }
 public static Report Local(IProxySettings system){
  ProxyState p=null;try{p=system.Read();}catch(Exception){}
  var r=new Report(LinkInfo.Scan(),p){Devices=Physical.Read()};return r.SelectNic(r.Ethernet?.Name);
 }
 static async Task<bool?> Echo(IPAddress ip,CancellationToken ct){
  if(ip==null)return null;
  try{using var ping=new Ping();return (await ping.SendPingAsync(ip,1200).WaitAsync(ct)).Status==IPStatus.Success;}catch(Exception){return false;}
 }
 static async Task<bool> Lookup(CancellationToken ct){
  try{return (await Dns.GetHostAddressesAsync(Site,ct).WaitAsync(TimeSpan.FromSeconds(5),ct)).Length>0;}catch(Exception){return false;}
 }
 static async Task<int> Web(CancellationToken ct){
  try{
#pragma warning disable SYSLIB0014
   using var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,Proxy=WebRequest.GetSystemWebProxy()};
#pragma warning restore SYSLIB0014
   using var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(7)};
   using var msg=new HttpRequestMessage(HttpMethod.Head,"https://"+Site+"/");
   using var reply=await client.SendAsync(msg,HttpCompletionOption.ResponseHeadersRead,ct);
   return (int)reply.StatusCode;
  }catch(Exception){return -1;}
 }
 public async Task<Report> TestSite(CancellationToken token){
  var ping=Echo(Gateway,token);var dns=Lookup(token);var web=Task.Run(()=>Web(token),token);
  await Task.WhenAll(ping,dns,web).WaitAsync(TimeSpan.FromSeconds(10),token);
  token.ThrowIfCancellationRequested();
  return this with{Ping=ping.Result,Resolve=dns.Result,Http=web.Result};
 }
}
