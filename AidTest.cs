using C=System.Windows.Controls;
using W=System.Windows;
using System.Windows.Media.Imaging;
using M=System.Windows.Media;
using System.Net;
using System.Net.NetworkInformation;
sealed partial class Aid{
 sealed class Fake(ProxyState p):IProxySettings{
  public ProxyState Value=p;public int Writes;
  public ProxyState Read()=>Value;
  public void Write(int flags){Writes++;Value=Value with{Flags=flags};}
 }
 void Snapshot(string path){
  root.Measure(new W.Size(858,646));root.Arrange(new W.Rect(root.DesiredSize));root.UpdateLayout();
  var bmp=new RenderTargetBitmap(858,646,96,96,M.PixelFormats.Pbgra32);bmp.Render(root);
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));using var f=File.Create(path);encoder.Save(f);
 }
 static void PingTest(){
  var proxy=new ProxyState(0,"",false,null);
  var os=new Fake(proxy);
  var box=new Aid(os,Path.Combine(Path.GetTempPath(),"LumiPing-"+Guid.NewGuid().ToString("N")),false);
  var wired=new LinkInfo("以太网",[IPAddress.Parse("192.0.2.10")],[IPAddress.Parse("192.0.2.1")],[]);
  var wifi=new LinkInfo("Wi-Fi",[IPAddress.Parse("198.51.100.72")],[IPAddress.Parse("198.51.100.1")],[IPAddress.Parse("198.51.100.1")]);
  var outside=IPAddress.Parse("203.0.113.8");
  var snapshot=new Report([wired,wifi],proxy){Devices=[new("以太网",false,true)]};
  var sent=new List<IPAddress>();var lookedUp=new List<string>();
  var status=IPStatus.Success;
  Exception dnsError=null;
  bool locked=false;
  string Text(string name)=>box.At<C.TextBlock>(name).Text;
  void Click(string name)=>box.Btn(name).RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
  void Require(bool condition){if(!condition)throw new InvalidOperationException("模拟 Ping 自测未通过");}
  box.pingOps=new(()=>Task.FromResult(snapshot),(host,ct)=>{
   lookedUp.Add(host);
   return dnsError!=null?Task.FromException<IPAddress[]>(dnsError):
    Task.FromResult(new[]{IPAddress.IPv6Loopback,outside});
  },(address,ct)=>{
   sent.Add(address);
   locked=box.busy&&!box.Btn("ping").IsEnabled&&!box.Btn("probe").IsEnabled&&!box.Btn("switchNic").IsEnabled;
   if(sent.Count==1)Click("ping");
   return Task.FromResult(address.Equals(outside)?(status,23L):(IPStatus.Success,0L));
  });
  box.ShowReport(snapshot);
  Click("switchNic");
  Require(sent.Count==0&&lookedUp.Count==0&&Text("pingGate")=="198.51.100.1");
  Click("ping");
  Require(locked&&box.Btn("ping").IsEnabled&&box.Btn("speed").IsEnabled&&!box.busy);
  Require(sent.SequenceEqual([wifi.Gates[0],outside])&&lookedUp.SequenceEqual(["www.baidu.com"]));
  Require(Text("lanTime")=="<1 ms"&&Text("wanTime")=="23 ms"&&box.current.Ping==true&&!box.current.Online);
  box.Set("state","模拟结果   ·   内外网均已回复，本次演示没有实际发送请求。");
  box.Snapshot("一键Ping预览.png");
  Click("switchNic");
  Require(Text("lanTime")=="待测试"&&Text("wanTime")=="待测试"&&Text("pingGate")=="192.0.2.1");
  snapshot=snapshot with{Links=[wired with{Gates=[]},wifi]};
  sent.Clear();status=IPStatus.TimedOut;
  Click("ping");
  Require(Text("lanTime")=="无网关"&&Text("wanTime")=="请求超时"&&sent.SequenceEqual([outside]));
  snapshot=snapshot with{Links=[wired,wifi]};
  sent.Clear();dnsError=new System.Net.Sockets.SocketException();
  Click("ping");
  Require(Text("wanTime")=="解析失败"&&sent.SequenceEqual([wired.Gates[0]])&&box.current.Resolve==false);
  sent.Clear();dnsError=new TimeoutException();
  Click("ping");
  Require(Text("wanTime")=="解析超时"&&sent.SequenceEqual([wired.Gates[0]]));
  snapshot=snapshot with{Links=[wifi]};
  sent.Clear();dnsError=null;
  Click("ping");
  Require(Text("lanTime")=="未测试"&&sent.SequenceEqual([outside])&&os.Writes==0);
  box.Close();
 }
 public static void Test(){
  NetworkRepair.SelfTest();
  PingTest();
  var dir=Path.Combine(Path.GetTempPath(),"LumiAid-"+Guid.NewGuid().ToString("N"));
  var p=new ProxyState(11,"127.0.0.1:7890",false,false);
  var os=new Fake(p);var box=new Aid(os,dir,false);
  var link=new LinkInfo("以太网",[System.Net.IPAddress.Parse("192.0.2.2")],[System.Net.IPAddress.Parse("192.0.2.1")],[System.Net.IPAddress.Parse("192.0.2.1")]);
  var r=new Report([link],p);
  void Check(bool ok){if(!ok)throw new Exception("network test failed");}
  Check(r.Dead&&r.Rows()[4].Level==2&&r.Proxy.Eligible);
  box.ShowReport(r,"模拟故障   ·   仅演示，无真实网络修改");box.Snapshot("修复预览.png");
  bool proxySelected=false;
  box.OpenRepair=(nic,focus)=>proxySelected=nic=="以太网"&&focus;
  box.Btn("action").RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
  Check(proxySelected&&os.Writes==0);
  var multi=new Report([link,link with{Name="VPN"}],p,true,true,200);
  box.ShowReport(multi);
  box.Btn("switchNic").RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
  Check(box.current.Main.Name=="VPN"&&!box.current.Online&&box.current.Ping==null);
  Check(new Report([],null).Rows()[0].Level==2);
  Check(!LinkInfo.Usable(System.Net.IPAddress.Parse("169.254.1.1")));
  Check((r with{Ping=false,Resolve=false,Http=-1}).Rows()[2].Level==1);
  Check((r with{Http=403}).Rows()[5].Level==1);
  var care=new ProxyCare(os,dir);
  foreach(var bad in new[]{p with{Managed=true},p with{Listening=true},p with{Flags=15},p with{Server="proxy.example:80"},p with{Listening=null}}){
   os.Value=bad;
   try{care.Apply(bad);}catch(IOException){}
   Check(os.Writes==0&&!care.HasBackup);
  }
  os.Value=p;care.Apply(p);Check(os.Value.Flags==9&&care.HasBackup);
  care=new ProxyCare(os,dir);var after=os.Value;
  os.Value=after with{Server="127.0.0.1:8081"};
  try{care.Undo(os.Value);}catch(IOException){}
  Check(os.Writes==1&&care.HasBackup);
  os.Value=after;care.Undo(after);Check(os.Value==p&&!care.HasBackup&&os.Writes==2);
  var actual=Report.Local(new WindowsProxy());
  var test=(new Report([link with{Name="VPN",Addresses=[System.Net.IPAddress.Parse("198.51.100.5")]},link],p){Devices=[new("以太网",false,true)]});
  Check(test.LocalIp=="192.0.2.2"&&test.SelectNic("以太网").LocalIp=="192.0.2.2");
  box.ShowReport(actual);box.Snapshot("急救箱预览.png");box.Close();
  File.WriteAllText("aid-test.txt",$"PASS simulated LAN/WAN Ping, gateway selection, timeout, missing NIC, DNS failure, busy guard, repair, restart, stale configuration, restore, guardrails, offline, DNS, HTTP, local rows={actual.Rows().Length} proxy={actual.Proxy!=null} interfaces={actual.Links.Length} physical={actual.Devices.Length} ethernet={actual.Ethernet?.Name}");
 }
}

