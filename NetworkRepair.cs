using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

internal enum RepairKind { FlushDns, RenewDhcp, RestartNic, Winsock, TcpIp }
internal record RepairTarget(string Id,string Name,bool Dhcp,bool Physical,bool Active);
internal record RepairResult(bool Success,string Message);

internal static partial class NetworkRepair{
 const string Switch="--lumi-network-worker";
 // Only an explicit receipt counts as success, even if the worker exits normally.
 enum Receipt { Done=4100, Reboot, Stale, Protected, NoAddress, Incomplete, Denied, TimedOut, Busy, Error }
 static int busy;
 static bool PerAdapter(RepairKind kind)=>kind is RepairKind.RenewDhcp or RepairKind.RestartNic;
 static bool Allowed(RepairKind kind,Guid id,RepairTarget target)=>kind switch{
  RepairKind.FlushDns or RepairKind.Winsock or RepairKind.TcpIp=>id==Guid.Empty,
  RepairKind.RenewDhcp or RepairKind.RestartNic=>id!=Guid.Empty&&target!=null&&
   Guid.TryParse(target.Id,out var actual)&&actual==id&&
   (kind==RepairKind.RenewDhcp?target.Active&&target.Dhcp:target.Physical),
  _=>false
 };
 public static RepairTarget[] Targets(){
  var physical=Physical.Read().Select(x=>x.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
  var list=new List<RepairTarget>();
  foreach(var n in NetworkInterface.GetAllNetworkInterfaces()){
   if(n.NetworkInterfaceType==NetworkInterfaceType.Loopback||!Guid.TryParse(n.Id,out var id)||id==Guid.Empty)continue;
   bool dhcp=false;
   try{dhcp=n.Supports(NetworkInterfaceComponent.IPv4)&&n.GetIPProperties().GetIPv4Properties()?.IsDhcpEnabled==true;}
   catch(NetworkInformationException){}
   bool real=physical.Contains(n.Name),active=n.OperationalStatus==OperationalStatus.Up;
   if(active||real)list.Add(new(id.ToString("D"),n.Name,dhcp,real,active));
  }
  return list.OrderByDescending(n=>n.Active).ThenByDescending(n=>n.Physical).ThenBy(n=>n.Name).ToArray();
 }

 static bool StaticAddress(object value)=>value switch{
  null=>false,
  string s=>!string.IsNullOrWhiteSpace(s)&&s.Trim()!="0.0.0.0",
  string[] entries=>entries.Any(StaticAddress),
  _=>true
 };
 static bool ManualDns(object value)=>value switch{
  null=>false,
  string s=>!string.IsNullOrWhiteSpace(s),
  string[] entries=>entries.Any(ManualDns),
  _=>true
 };
 public static bool CanResetTcpIp(){
  // Check live addresses, disconnected NICs and configuration retained for absent adapters.
  try{
   var all=NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.NetworkInterfaceType!=NetworkInterfaceType.Loopback).ToArray();
   if(all.Length==0)return false;
   foreach(var n in all){
    var p=n.GetIPProperties();
    if(p.UnicastAddresses.Any(a=>a.PrefixOrigin==PrefixOrigin.Manual&&!IPAddress.IsLoopback(a.Address)))return false;
    if(n.Supports(NetworkInterfaceComponent.IPv4)&&p.GetIPv4Properties()?.IsDhcpEnabled!=true)return false;
   }
   foreach(var service in new[]{"Tcpip","Tcpip6"}){
    using var settings=Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{service}\Parameters");
    if(settings==null||ManualDns(settings.GetValue("NameServer")))return false;
    using var configs=settings.OpenSubKey("Interfaces");
    if(configs==null||configs.SubKeyCount==0)return false;
    foreach(var name in configs.GetSubKeyNames()){
     using var entry=configs.OpenSubKey(name);
     if(entry==null||StaticAddress(entry.GetValue("IPAddress"))||ManualDns(entry.GetValue("NameServer")))return false;
    }
   }
   return true;
  }catch{return false;}
 }
 static Receipt Check(RepairKind kind,Guid id){
  var target=PerAdapter(kind)?Targets().SingleOrDefault(n=>n.Id==id.ToString("D")):null;
  if(!Allowed(kind,id,target))return Receipt.Stale;
  if(kind==RepairKind.TcpIp&&!CanResetTcpIp())return Receipt.Protected;
  return Receipt.Done;
 }
 static RepairResult Describe(RepairKind kind,Receipt status)=>status switch{
  Receipt.Done when kind==RepairKind.FlushDns=>new(true,"已清空本机 DNS 缓存。"),
  Receipt.Done when kind==RepairKind.RenewDhcp=>new(true,"已续租并确认所选网卡取得 DHCP 地址。"),
  Receipt.Done when kind==RepairKind.RestartNic=>new(true,"Windows 已重启所选网卡，重新连接可能需要一点时间。"),
  Receipt.Reboot when kind==RepairKind.Winsock=>new(true,"已重置 Winsock，请保存工作后手动重启电脑。"),
  Receipt.Reboot when kind==RepairKind.TcpIp=>new(true,"已重置 TCP/IP，请保存工作后手动重启电脑。"),
  Receipt.Reboot when kind==RepairKind.RenewDhcp=>new(true,"Windows 已接受续租请求，请手动重启电脑使更改生效。"),
  Receipt.Protected=>new(false,"检测到手动 IP、DNS 或无法核实全部配置，已跳过 TCP/IP 重置。"),
  Receipt.Stale=>new(false,"网卡或配置已变化，请刷新后重新选择。"),
  Receipt.NoAddress=>new(false,"续租后未确认有效的 DHCP 地址，请检查连接和路由器。"),
  Receipt.Incomplete=>new(false,"Windows 未确认全部操作成功，可能已部分生效，请检查网络配置。"),
  Receipt.Denied=>new(false,"Windows 拒绝了操作，请核对管理员权限或系统策略。"),
  Receipt.TimedOut=>new(false,"等待 Windows 回执超时，操作可能仍在进行，请稍后检查。"),
  Receipt.Busy=>new(false,"已有网络修复正在进行，请稍候。"),
  _=>new(false,"未能确认修复结果，请检查 Windows 网络设置。")
 };

 public static Task<RepairResult> RunAsync(RepairKind kind,string targetId)=>Task.Run(()=>{
  if(Interlocked.Exchange(ref busy,1)!=0)return Describe(kind,Receipt.Busy);
  try{
   Guid id=default;
   if(PerAdapter(kind)&&!Guid.TryParse(targetId,out id))return Describe(kind,Receipt.Stale);
   var status=Check(kind,id);
   if(status!=Receipt.Done)return Describe(kind,status);
   if(kind==RepairKind.FlushDns){
    status=Command(kind);
    if(status!=Receipt.Denied||Administrator())return Describe(kind,status);
   }
   return Describe(kind,Worker(kind,id));
  }catch(Win32Exception ex)when(ex.NativeErrorCode==1223){return new RepairResult(false,"已取消管理员授权，未执行修复。");}
  catch(UnauthorizedAccessException){return Describe(kind,Receipt.Denied);}
  catch(TimeoutException){return Describe(kind,Receipt.TimedOut);}
  catch{return Describe(kind,Receipt.Error);}
  finally{Volatile.Write(ref busy,0);}
 });
 static bool Administrator(){
  using var user=WindowsIdentity.GetCurrent();
  return new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator);
 }

 // Pass one fixed-size request over a private pipe. No adapter or operation on the command line.
 [DllImport("kernel32.dll")]static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe,out int pid);
 [DllImport("kernel32.dll")]static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe,out int pid);
 static Receipt Worker(RepairKind kind,Guid id){
  var token=Guid.NewGuid().ToString("N");
  using var pipe=new NamedPipeServerStream("Lumi.Repair."+token,PipeDirection.Out,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous);
  var exe=Environment.ProcessPath;
  if(string.Equals(Path.GetFileName(exe),"dotnet.exe",StringComparison.OrdinalIgnoreCase))return Receipt.Error;
  using var child=Process.Start(new ProcessStartInfo(exe){
   UseShellExecute=true,Verb="runas",WindowStyle=ProcessWindowStyle.Hidden,
   WorkingDirectory=Environment.SystemDirectory,ArgumentList={Switch,token}
  })??throw new IOException();
  using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(15));
  try{pipe.WaitForConnectionAsync(timeout.Token).GetAwaiter().GetResult();}
  catch(OperationCanceledException){return Receipt.TimedOut;}
  if(!GetNamedPipeClientProcessId(pipe.SafePipeHandle,out var pid)||pid!=child.Id)return Receipt.Denied;
  pipe.Write([(byte)kind,..id.ToByteArray()]);
  return child.WaitForExit(95000)?(Receipt)child.ExitCode:Receipt.TimedOut;
 }
 public static bool TryHandle(string[] args){
  if(args.FirstOrDefault()!=Switch)return false;
  Environment.ExitCode=(int)Receipt.Error;
  try{
   if(args.Length!=2||!Guid.TryParseExact(args[1],"N",out var token)||!Administrator())return true;
   using var pipe=new NamedPipeClientStream(".","Lumi.Repair."+token.ToString("N"),PipeDirection.In,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification);
   pipe.Connect(5000);
   if(!GetNamedPipeServerProcessId(pipe.SafePipeHandle,out var pid))return true;
   using var parent=Process.GetProcessById(pid);
   if(!string.Equals(parent.MainModule?.FileName,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase))return true;
   var request=new byte[17];
   using var wait=new CancellationTokenSource(TimeSpan.FromSeconds(10));
   pipe.ReadExactlyAsync(request,wait.Token).AsTask().GetAwaiter().GetResult();
   var kind=(RepairKind)request[0];var id=new Guid(request.AsSpan(1));
   using var mutex=new Mutex(true,@"Local\Lumi.NetworkRepair",out bool first);
   var status=first?Check(kind,id):Receipt.Busy;
   if(status==Receipt.Done&&!parent.HasExited)status=PerAdapter(kind)?Adapter(kind,id):Command(kind);
   else if(status==Receipt.Done)status=Receipt.Error;
   Environment.ExitCode=(int)status;
  }catch(UnauthorizedAccessException){Environment.ExitCode=(int)Receipt.Denied;}
  catch{}
  return true;
 }

 static Receipt Adapter(RepairKind kind,Guid id){
  // Call a single instance method. Alias wildcards and all-adapter operations are never used.
  bool renew=kind==RepairKind.RenewDhcp;
  dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator",true));
  dynamic svc=locator.ConnectServer(".",renew?@"root\cimv2":@"root\StandardCimv2");
  string query=renew?"SELECT * FROM Win32_NetworkAdapterConfiguration":"SELECT * FROM MSFT_NetAdapter";
  return ApplyToAdapter(kind,id,(object)svc.ExecQuery(query),LeaseReady);
 }
 static Receipt ApplyToAdapter(RepairKind kind,Guid id,dynamic adapters,Func<Guid,bool> leaseReady){
  if(!PerAdapter(kind)||id==Guid.Empty)return Receipt.Stale;
  bool renew=kind==RepairKind.RenewDhcp;
  foreach(dynamic nic in adapters){
   string key=(string)nic.Properties_.Item(renew?"SettingID":"InterfaceGuid").Value;
   if(!Guid.TryParse(key,out var actual)||id!=actual)continue;
   if(renew){
    if(nic.Properties_.Item("DHCPEnabled").Value is not true)return Receipt.Stale;
   }else if(nic.Properties_.Item("HardwareInterface").Value is not true||nic.Properties_.Item("Virtual").Value is not false)return Receipt.Stale;
   object result=nic.ExecMethod_(renew?"RenewDHCPLease":"Restart").Properties_.Item("ReturnValue").Value;
   if(result==null||!int.TryParse(result.ToString(),out var code))return Receipt.Error;
   if(renew&&code==1)return Receipt.Reboot;
   if(code!=0)return code is 5 or 91?Receipt.Denied:Receipt.Incomplete;
   return !renew||leaseReady(id)?Receipt.Done:Receipt.NoAddress;
  }
  return Receipt.Stale;
 }
 static bool LeaseReady(Guid id){
  for(int i=0;i<10;i++){
   var n=NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(x=>Guid.TryParse(x.Id,out var g)&&g==id);
   if(n?.OperationalStatus==OperationalStatus.Up&&n.GetIPProperties().UnicastAddresses.Any(a=>
    a.Address.AddressFamily==AddressFamily.InterNetwork&&a.PrefixOrigin==PrefixOrigin.Dhcp&&
    a.DuplicateAddressDetectionState==DuplicateAddressDetectionState.Preferred&&LinkInfo.Usable(a.Address)))return true;
   Thread.Sleep(400);
  }
  return false;
 }

 [DllImport("kernel32.dll")]static extern int GetOEMCP();
 static ProcessStartInfo StartInfo(RepairKind kind){
  (string file,string args)=kind switch{
   RepairKind.FlushDns=>("ipconfig.exe","/flushdns"),
   RepairKind.Winsock=>("netsh.exe","winsock reset"),
   RepairKind.TcpIp=>("netsh.exe","int ip reset"),
   _=>throw new ArgumentOutOfRangeException(nameof(kind))
  };
  var encoding=CodePagesEncodingProvider.Instance.GetEncoding(GetOEMCP())??Encoding.UTF8;
  return new(Path.Combine(Environment.SystemDirectory,file),args){
   WorkingDirectory=Environment.SystemDirectory,UseShellExecute=false,CreateNoWindow=true,
   RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=encoding,StandardErrorEncoding=encoding
  };
 }
 static Receipt Command(RepairKind kind){
  using var p=Process.Start(StartInfo(kind))??throw new IOException();
  var output=p.StandardOutput.ReadToEndAsync();var error=p.StandardError.ReadToEndAsync();
  if(!p.WaitForExit(60000)){try{p.Kill();}catch{}return Receipt.TimedOut;}
  return ReadReceipt(kind,p.ExitCode,output.GetAwaiter().GetResult(),error.GetAwaiter().GetResult());
 }
 static Receipt ReadReceipt(RepairKind kind,int code,string output,string error){
  string all=output+"\n"+error;
  bool Has(params string[] tokens)=>tokens.Any(t=>all.Contains(t,StringComparison.OrdinalIgnoreCase));
  if(kind==RepairKind.FlushDns&&(code==5||Has("elevation","access is denied","拒绝访问","需要提升","系統管理員","管理员权限")))return Receipt.Denied;
  // netsh may report a failed sub-operation on stdout even with exit code zero.
  if(code!=0||!string.IsNullOrWhiteSpace(error)||Has("failed","failure","error","denied","失败","失敗","错误","錯誤","拒绝","拒絕","无法","無法"))return Receipt.Incomplete;
  bool ok=Has("successfully","成功");
  return kind switch{
   RepairKind.FlushDns when ok&&Has("DNS")=>Receipt.Done,
   RepairKind.Winsock when ok&&Has("winsock")=>Receipt.Reboot,
   RepairKind.TcpIp when Has("OK!","，完成","，确定","，確定","，成功")&&Has("restart","重启","重新启动","重新啟動")=>Receipt.Reboot,
   _=>Receipt.Incomplete
  };
 }
}
