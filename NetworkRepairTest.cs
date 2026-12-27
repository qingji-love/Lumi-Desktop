internal static partial class NetworkRepair{
 sealed record Field(object Value);
 sealed class FakeAdapter(Guid id,bool dhcp=true,bool hardware=true,bool virtualNic=false,int code=0){
  public string Called;
  public FakeAdapter Properties_=>this;
  public Field Item(string key)=>new(key switch{
   "SettingID" or "InterfaceGuid"=>id.ToString("B"),"DHCPEnabled"=>dhcp,
   "HardwareInterface"=>hardware,"Virtual"=>virtualNic,"ReturnValue"=>code,
   _=>throw new InvalidOperationException(key)
  });
  public FakeAdapter ExecMethod_(string method){
   if(Called!=null)throw new InvalidOperationException("重复执行网卡操作");
   Called=method;return this;
  }
 }
 // Pure checks. Never start a process, obtain privileges, contact a server or change a setting.
 public static void SelfTest(){
  static void Assert(bool ok,[System.Runtime.CompilerServices.CallerArgumentExpression(nameof(ok))]string text=null){
   if(!ok)throw new InvalidOperationException("网络修复自测未通过 "+text);
  }
  var id=Guid.Parse("a708fd9e-a1d4-4313-90cb-a53f2f74cf48");
  var nic=new RepairTarget(id.ToString(),"以太网 * & \"",true,true,true);
  const RepairKind lease=RepairKind.RenewDhcp,restart=RepairKind.RestartNic,dns=RepairKind.FlushDns,
   winsock=RepairKind.Winsock,tcp=RepairKind.TcpIp;
  Assert(!TryHandle([])&&!TryHandle(["--aid-test"]));
  Assert(Allowed(lease,id,nic)&&Allowed(restart,id,nic));
  Assert(!Allowed(lease,id,nic with{Active=false})&&!Allowed(lease,id,nic with{Dhcp=false}));
  Assert(!Allowed(restart,id,nic with{Physical=false})&&Allowed(restart,id,nic with{Active=false}));
  Assert(!Allowed(restart,id,nic with{Id="*"})&&!Allowed(lease,id,null));
  Assert(!Allowed(restart,Guid.Empty,nic)&&!Allowed(lease,Guid.Empty,nic));
  Assert(!Allowed((RepairKind)255,Guid.Empty,null)&&!Allowed(tcp,id,nic));
  Assert(StaticAddress(new[]{"0.0.0.0","192.0.2.3"})&&StaticAddress("192.0.2.1"));
  Assert(!StaticAddress(null)&&!StaticAddress(new[]{"","0.0.0.0"}));
  Assert(!ManualDns(" ")&&!ManualDns(null)&&ManualDns("192.0.2.53")&&ManualDns(new[]{"","2001:db8::1"}));
  var unrelated=new FakeAdapter(Guid.Empty);var selected=new FakeAdapter(id);
  var offline=new FakeAdapter(id,dhcp:false);var vpn=new FakeAdapter(id,virtualNic:true);
  var soft=new FakeAdapter(id,hardware:false);var wireless=new FakeAdapter(id);
  Assert(ApplyToAdapter(lease,id,new[]{unrelated,selected},g=>g==id)==Receipt.Done);
  Assert(ApplyToAdapter(restart,id,new[]{unrelated,wireless},null)==Receipt.Done);
  Assert(unrelated.Called==null&&selected.Called=="RenewDHCPLease"&&wireless.Called=="Restart");
  Assert(ApplyToAdapter(lease,id,new[]{offline},null)==Receipt.Stale&&offline.Called==null);
  Assert(ApplyToAdapter(restart,id,new[]{vpn},null)==Receipt.Stale&&vpn.Called==null);
  Assert(ApplyToAdapter(restart,id,new[]{soft},null)==Receipt.Stale&&soft.Called==null);
  Assert(ApplyToAdapter(lease,id,new[]{new FakeAdapter(id,code:91)},null)==Receipt.Denied);
  Assert(ApplyToAdapter(lease,id,new[]{new FakeAdapter(id,code:1)},null)==Receipt.Reboot);
  Assert(ApplyToAdapter(lease,id,new[]{new FakeAdapter(id)},_=>false)==Receipt.NoAddress);
  foreach(var spec in new[]{(dns,"ipconfig.exe","/flushdns"),(winsock,"netsh.exe","winsock reset"),(tcp,"netsh.exe","int ip reset")}){
   var si=StartInfo(spec.Item1);
   Assert(Allowed(spec.Item1,Guid.Empty,null)&&!si.UseShellExecute);
   Assert(si.FileName==Path.Combine(Environment.SystemDirectory,spec.Item2)&&si.Arguments==spec.Item3);
  }
  Assert(ReadReceipt(dns,0,"已成功刷新 DNS 解析缓存。","")==Receipt.Done);
  Assert(ReadReceipt(dns,0,"The requested operation requires elevation.","")==Receipt.Denied);
  Assert(ReadReceipt(winsock,0,"Successfully reset the Winsock Catalog.","")==Receipt.Reboot);
  Assert(ReadReceipt(winsock,0,"成功地重置 Winsock 目录。\n你必须重新启动计算机才能完成重置。","")==Receipt.Reboot);
  Assert(ReadReceipt(tcp,0,"正在重置 接口，完成!\n重新启动计算机来完成此操作。","")==Receipt.Reboot);
  Assert(ReadReceipt(tcp,0,"重新启动计算机来完成此操作。","")==Receipt.Incomplete);
  Assert(ReadReceipt(tcp,0,"Resetting Interface, OK!\nResetting , failed.\nRestart the computer.","")==Receipt.Incomplete);
  Assert(ReadReceipt(tcp,0,"重置完成。拒绝访问。请重新启动。","")==Receipt.Incomplete);
  Assert(ReadReceipt(dns,1,"Successfully flushed the DNS Resolver Cache.","")==Receipt.Incomplete);
  Assert(ReadReceipt(winsock,0,"Winsock 成功","stderr")==Receipt.Incomplete);
  Assert(ReadReceipt(tcp,0,"","")==Receipt.Incomplete);
  Assert(!Describe(tcp,(Receipt)0).Success&&!Describe(tcp,Receipt.Done).Success);
  Assert(Describe(winsock,Receipt.Reboot).Success&&!Describe(lease,Receipt.NoAddress).Success);
 }
}
