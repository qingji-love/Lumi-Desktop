using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using C=System.Windows.Controls;
using A=System.Windows.Media.Animation;
using W=System.Windows;

sealed partial class Aid{
 const string PingSite="www.baidu.com";
 sealed record PingOps(Func<Task<Report>> Read,Func<string,CancellationToken,Task<IPAddress[]>> Resolve,
  Func<IPAddress,CancellationToken,Task<(IPStatus Status,long Time)>> Send);
 PingOps pingOps;
 sealed record Echo(string Text,bool Ok=false,bool? Resolved=null);

 static bool ValidAddress(IPAddress a)=>!IPAddress.IsLoopback(a)&&!a.Equals(IPAddress.Any)&&
  !a.Equals(IPAddress.IPv6Any)&&!a.Equals(IPAddress.Broadcast)&&!a.IsIPv6Multicast;
 static IPAddress Router(LinkInfo link)=>link?.Gates.Where(ValidAddress)
  .OrderByDescending(a=>a.AddressFamily==AddressFamily.InterNetwork).FirstOrDefault();
 static async Task<(IPStatus,long)> SendEcho(IPAddress address,CancellationToken token){
  using var ping=new Ping();
  var reply=await ping.SendPingAsync(address,TimeSpan.FromSeconds(2),cancellationToken:token);
  return (reply.Status,reply.RoundtripTime);
 }
 async Task<Echo> Measure(IPAddress address,CancellationToken token){
  if(address==null)return new("无网关");
  try{
   var (status,time)=await pingOps.Send(address,token);
   return status switch{
    IPStatus.Success=>new(time==0?"<1 ms":$"{time} ms",true),
    IPStatus.TimedOut=>new("请求超时"),
    IPStatus.DestinationHostUnreachable or IPStatus.DestinationNetworkUnreachable or IPStatus.DestinationUnreachable=>new("不可达"),
    _=>new("未收到回复")
   };
  }catch(TimeoutException){return new("请求超时");}
  catch(Exception)when(!token.IsCancellationRequested){return new("发送失败");}
 }
 async Task<Echo> PingOutside(CancellationToken token){
  IPAddress address;
  try{
   using var limit=CancellationTokenSource.CreateLinkedTokenSource(token);
   limit.CancelAfter(3000);
   address=(await pingOps.Resolve(PingSite,limit.Token).WaitAsync(limit.Token)).FirstOrDefault(ValidAddress);
  }catch(OperationCanceledException)when(!token.IsCancellationRequested){return new("解析超时",Resolved:false);}
  catch(TimeoutException){return new("解析超时",Resolved:false);}
  catch(Exception)when(!token.IsCancellationRequested){return new("解析失败",Resolved:false);}
  if(address==null)return new("解析失败",Resolved:false);
  return (await Measure(address,token)) with{Resolved=true};
 }
 void DisplayEcho(string field,Echo result=null,string pending="待测试"){
  var label=At<C.TextBlock>(field);
  label.Text=result?.Text??pending;
  bool idle=result==null&&pending=="待测试";
  var tone=ColorOf(idle?"#BCCDE6":result==null?"#A8D4FF":result.Ok?"#8ECBFF":"#FFDAA8");
  label.Foreground=tone;
  label.FontSize=result?.Ok==true?16:14;
  string node=field=="lanTime"?"lan":"wan";
  At<System.Windows.Shapes.Path>(node+"Route").Stroke=idle?ColorOf("#A5B5D3"):tone;
  At<System.Windows.Shapes.Path>(node+"Glyph").Stroke=idle?ColorOf("#A8D4FF"):tone;
  var point=At<W.Shapes.Ellipse>(node+"Probe");
  bool waiting=!idle&&result==null&&W.SystemParameters.ClientAreaAnimation&&IsVisible;
  point.Visibility=waiting?W.Visibility.Visible:W.Visibility.Collapsed;
  if(waiting){
   var track=At<W.Shapes.Path>(node+"Route").Data.GetFlattenedPathGeometry();
   var translate=new W.Media.TranslateTransform(-3,-3);
   point.RenderTransform=translate;
   foreach(bool horizontal in new[]{true,false}){
    var anim=new A.DoubleAnimationUsingPath{PathGeometry=track,Duration=TimeSpan.FromMilliseconds(850),
     Source=horizontal?A.PathAnimationSource.X:A.PathAnimationSource.Y,RepeatBehavior=new A.RepeatBehavior(TimeSpan.FromSeconds(6)),AutoReverse=true};
    translate.BeginAnimation(horizontal?W.Media.TranslateTransform.XProperty:W.Media.TranslateTransform.YProperty,anim);
   }
  }else{
   point.RenderTransform=W.Media.Transform.Identity;
   if(!idle&&IsVisible&&W.SystemParameters.ClientAreaAnimation)
    label.BeginAnimation(OpacityProperty,new A.DoubleAnimation(.45,1,TimeSpan.FromMilliseconds(180)){FillBehavior=A.FillBehavior.Stop});
  }
 }
 void ResetPing(LinkInfo link){
  var gateway=At<C.TextBlock>("pingGate");
  gateway.Text=Router(link)?.ToString()??(link==null?"未连接网卡":"未配置网关");
  gateway.ToolTip=gateway.Text;
  DisplayEcho("lanTime");DisplayEcho("wanTime");
 }
 async Task PingOnce(){
  if(busy||cancel.IsCancellationRequested)return;
  Enable(false);
  var token=cancel.Token;
  Set("pingLabel","测试中…");
  Set("state","正在测试所选网卡的网关和 "+PingSite+" …");
  DisplayEcho("lanTime",pending:"测试中…");DisplayEcho("wanTime",pending:"测试中…");
  try{
   // Re-read the gateway on click. A missing selection must never silently ping another NIC.
   var snapshot=(await pingOps.Read().WaitAsync(token)).SelectNic(selected);
   bool gone=selected!=null&&snapshot.Main?.Name!=selected;
   var gateway=gone?null:Router(snapshot.Main);
   Set("pingGate",gone?"原网卡已断开":gateway?.ToString()??"未配置网关");
   At<C.TextBlock>("pingGate").ToolTip=gateway?.ToString();
   var lanTask=Measure(gateway,token);
   var wanTask=PingOutside(token);
   if(await Task.WhenAny(lanTask,wanTask)==wanTask)DisplayEcho("wanTime",await wanTask);
   var lan=await lanTask;
   if(gone)lan=new("未测试");
   DisplayEcho("lanTime",lan);
   var wan=await wanTask;
   token.ThrowIfCancellationRequested();
   string note=gone?"原网卡已断开，已跳过内网测试。":
    lan.Ok&&wan.Ok?"内外网均已回复，显示的是本次 Ping 往返时间。":
    wan.Resolved==false?"未能解析百度域名，外网 Ping 未发送。请检查 DNS 或网络连接。":
    gateway==null?"未找到网关，已跳过内网测试。":"部分目标未回复，可能禁用了 Ping。可用「联网复测」检查网页访问。";
   ShowReport(snapshot with{Ping=gateway==null?null:lan.Ok,Resolve=wan.Resolved},note);
   Set("stamp","一键 Ping   ·   "+DateTime.Now.ToString("HH:mm:ss")+"   ·   外网使用系统路由");
   if(!snapshot.Dead&&!gone&&snapshot.Main!=null){
    Set("suggest",wan.Resolved==false?"域名解析未完成。请先检查 DNS 设置，或点「联网复测」用另一站点验证。":
     wan.Ok&&lan.Ok?"路由器和百度都已回复。若网页仍打不开，可用「联网复测」检查 HTTPS 访问。":
     wan.Ok?"外网已收到回复。网关可能未配置或禁用了回显，单次 Ping 无法判断是否断网。":
     "百度域名已解析，但没有收到 Ping 回复。可用「联网复测」检查网页能否访问。");
   }
   if(gone){Set("pingGate","原网卡已断开");At<C.TextBlock>("pingGate").ToolTip=null;}
   DisplayEcho("lanTime",lan);DisplayEcho("wanTime",wan);
  }catch(OperationCanceledException)when(token.IsCancellationRequested){}
  catch(Exception){ResetPing(current?.Main);Set("state","无法完成 Ping，请重新检查网卡配置后再试。");}
  finally{Set("pingLabel","一键 Ping");Enable(true);}
 }
}
