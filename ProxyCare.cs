using System.Runtime.InteropServices;
using System.Net;
using System.Net.NetworkInformation;
using Microsoft.Win32;
using System.Text.Json;
using System.Security.Cryptography;

record ProxyState(int Flags,string Server,bool Managed,bool? Listening){
 public bool Manual=>(Flags&2)!=0;
 public bool Pac=>(Flags&4)!=0;
 public bool Auto=>(Flags&8)!=0;
 public static IPEndPoint Local(string server){
  if(!IPEndPoint.TryParse(server,out var ep)||ep.Port==0||!ep.Address.Equals(IPAddress.Loopback)&&!ep.Address.Equals(IPAddress.IPv6Loopback))return null;
  return ep;
 }
 public bool Eligible=>!Managed&&Flags is 2 or 3 or 10 or 11&&Local(Server)!=null&&Listening==false;
 public string Fingerprint=>Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Server)));
}
interface IProxySettings{
 ProxyState Read();
 void Write(int flags);
}
sealed unsafe class WindowsProxy:IProxySettings{
 // WinINet INTERNET_PER_CONN_OPTIONW and INTERNET_PER_CONN_OPTION_LISTW (x64)
 [StructLayout(LayoutKind.Sequential)]struct Option{public int Id;public nint Value;}
 [StructLayout(LayoutKind.Sequential)]struct Options{public int Size;public nint Connection;public int Count,Error;public Option* Items;}
 [DllImport("wininet.dll",SetLastError=true)]static extern bool InternetQueryOptionW(nint h,int id,Options* list,ref int bytes);
 [DllImport("wininet.dll",SetLastError=true)]static extern bool InternetSetOptionW(nint h,int id,Options* list,int bytes);
 [DllImport("kernel32.dll")]static extern nint GlobalFree(nint p);
 static bool Managed(){
  foreach(var hive in new[]{Registry.CurrentUser,Registry.LocalMachine}){
   using var policy=hive.OpenSubKey(@"Software\Policies\Microsoft\Internet Explorer\Control Panel");
   if(policy?.GetValue("Proxy") is 1||policy?.GetValue("ConnectionsTab") is 1)return true;
   using var net=hive.OpenSubKey(@"Software\Policies\Microsoft\Windows\CurrentVersion\Internet Settings");
   if(net?.GetValue("ProxySettingsPerUser") is 0||net?.GetValue("ProxyEnable")!=null||net?.GetValue("ProxyServer")!=null)return true;
  }
  return false;
 }
 public ProxyState Read(){
  if(IntPtr.Size!=8)throw new PlatformNotSupportedException();
  Option* items=stackalloc Option[2];items[0]=new(){Id=10};items[1]=new(){Id=2};
  int size=sizeof(Options);var list=new Options{Size=size,Count=2,Items=items};
  if(!InternetQueryOptionW(0,75,&list,ref size))throw new IOException("无法读取系统代理");
  string server;
  try{server=Marshal.PtrToStringUni(items[1].Value)??"";}finally{if(items[1].Value!=0)GlobalFree(items[1].Value);}
  var ep=ProxyState.Local(server);bool? listening=null;
  if(ep!=null)try{
   listening=IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(a=>a.Port==ep.Port&&
    (a.Address.Equals(ep.Address)||a.Address.Equals(IPAddress.IPv6Any)||ep.Address.Equals(IPAddress.Loopback)&&a.Address.Equals(IPAddress.Any)));
  }catch(NetworkInformationException){}
  return new((int)items[0].Value,server,Managed(),listening);
 }
 public void Write(int flags){
  if(Managed()||flags is not(1 or 2 or 3 or 9 or 10 or 11))throw new IOException("当前策略不允许修改");
  var item=new Option{Id=1,Value=flags};
  var list=new Options{Size=sizeof(Options),Count=1,Items=&item};
  if(!InternetSetOptionW(0,75,&list,sizeof(Options)))throw new IOException("代理修改失败");
  InternetSetOptionW(0,39,null,0);InternetSetOptionW(0,37,null,0);
 }
}
record RestorePoint(int Before,string Fingerprint){
 public int After=>(Before&~2)|1;
 public bool Matches(ProxyState p)=>Before is 2 or 3 or 10 or 11&&!p.Managed&&p.Fingerprint==Fingerprint&&ProxyState.Local(p.Server)!=null;
}
sealed class ProxyCare(IProxySettings settings,string folder){
 string FileName=>Path.Combine(folder,"proxy-undo-v06.json");
 public bool HasBackup=>File.Exists(FileName);
 public RestorePoint Backup()=>JsonSerializer.Deserialize<RestorePoint>(File.ReadAllText(FileName))??throw new IOException();
 public void Apply(ProxyState expected){
  var before=settings.Read();
  if(before!=expected||!before.Eligible||HasBackup)throw new IOException("请重新检查");
  Directory.CreateDirectory(folder);
  var b=new RestorePoint(before.Flags,before.Fingerprint);
  using(var f=new FileStream(FileName,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
   JsonSerializer.Serialize(f,b);f.Flush(true);
  }
  if(settings.Read()!=before||Backup()!=b){File.Delete(FileName);throw new IOException("配置变化");}
  settings.Write(b.After);
  var after=settings.Read();
  if(after.Flags!=b.After||after.Fingerprint!=b.Fingerprint)throw new IOException("请检查还原点");
 }
 public void Undo(ProxyState expected){
  var b=Backup();var now=settings.Read();
  if(now!=expected||!b.Matches(now)||now.Flags!=b.After&&now.Flags!=b.Before)throw new IOException("配置不匹配");
  if(now.Flags!=b.Before)settings.Write(b.Before);
  var restored=settings.Read();
  if(restored.Flags!=b.Before||!b.Matches(restored))throw new IOException("未能验证还原");
  File.Delete(FileName);
 }
}
