using Microsoft.Win32;
using System.Diagnostics;
using System.ComponentModel;
using W=System.Windows;

static class GentleMode{
 public const string Label="贴心守护模式";
 public const string Hint="为了少弹两次，这是个折中办法。\nWindows 继续防护并保留关键警报，龙龙用头顶气泡提醒可读的安全事件。\n本机所有用户的非关键提示都会减少，通知中心可能不留卡片，保护历史仍可查。\n龙龙可能漏掉未写入日志的事件。关闭或退出时恢复原设置。";
 const string Policy=@"SOFTWARE\Policies\Microsoft\Windows Defender Security Center\Notifications";
 const string Setting="DisableEnhancedNotifications";
 const string Switch="--gentle-session";
 static Process helper;
 static EventWaitHandle stop;
 static bool pending,closing;
 public static bool Busy=>pending;
 public static bool Active=>helper is {HasExited:false}&&stop!=null;
 public static event Action Changed;
 static bool Clear(RegistryKey key)=>key?.GetValue(Setting)==null&&key?.GetValue("DisableNotifications") is null or 0;
 static string EventName(Guid id)=>@"Local\LumiNotice-"+id.ToString("N");
 // The elevated child owns only a previously absent noncritical notification preference.
 // It holds the original key handle until the pet closes, including unexpected exits.
 static int Lease(RegistryKey root,string path,Action ready,Func<bool> wait){
  using var key=root.CreateSubKey(path,true);
  if(!Clear(key))return 2;
  int result=0;
  try{
   key.SetValue(Setting,1,RegistryValueKind.DWord);
   if(key.GetValue(Setting) is not 1)return 3;
   ready();
   while(!wait()){
    if(key.GetValue(Setting) is not 1||key.GetValue("DisableNotifications") is 1){result=4;break;}
   }
  }finally{
   if(key.GetValue(Setting) is 1&&key.GetValueKind(Setting)==RegistryValueKind.DWord)key.DeleteValue(Setting,false);
   if(key.GetValue(Setting) is 1)result=5;
  }
  return result;
 }
 public static bool Handle(string[] args){
  if(args.Length==0)return false;
#if DEBUG
  if(args[0]!=Switch&&args[0]!=Switch+"-qa")return false;
#else
  if(args[0]!=Switch)return false;
#endif
  Environment.ExitCode=1;
  try{
   if(args.Length!=3||!int.TryParse(args[1],out var pid)||!Guid.TryParseExact(args[2],"N",out var id))return true;
   using var parent=Process.GetProcessById(pid);
   if(!string.Equals(parent.MainModule?.FileName,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase)||parent.HasExited)return true;
   using var signal=EventWaitHandle.OpenExisting(EventName(id));
   using var ready=EventWaitHandle.OpenExisting(EventName(id)+"-ready");
   if(signal.WaitOne(0))return true;
#if DEBUG
   if(args[0]==Switch+"-qa"){
    Environment.ExitCode=Lease(Registry.CurrentUser,@"Software\LumiPet\LeaseTest-"+id.ToString("N"),()=>ready.Set(),()=>signal.WaitOne(500)||parent.HasExited);
    return true;
   }
#endif
   Environment.ExitCode=Lease(Registry.LocalMachine,Policy,()=>ready.Set(),()=>signal.WaitOne(500)||parent.HasExited);
  }catch{Environment.ExitCode=5;}
  return true;
 }
 static void Report(string text){if(!closing)W.MessageBox.Show(text,Label);}
 public static async void Toggle(){
  if(pending||closing)return;
  pending=true;Changed?.Invoke();
  try{
   if(helper!=null){Finish();return;}
   if(!ProtectionInbox.Healthy){Report("安全事件监听还未就绪，已保留 Windows 提醒。");return;}
   using(var key=Registry.LocalMachine.OpenSubKey(Policy)){
    if(!Clear(key)){Report("这台电脑已有通知策略，龙龙会保留原设置。");return;}
   }
   if(W.MessageBox.Show(Hint+"\n\n本次运行期间开启吗？",Label,W.MessageBoxButton.YesNo,W.MessageBoxImage.Question,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
   var id=Guid.NewGuid();var name=EventName(id);
   using var ready=new EventWaitHandle(false,EventResetMode.ManualReset,name+"-ready");
   stop=new EventWaitHandle(false,EventResetMode.ManualReset,name);
   var proc=Process.Start(new ProcessStartInfo(Environment.ProcessPath){
    UseShellExecute=true,Verb="runas",WindowStyle=ProcessWindowStyle.Hidden,
    Arguments=$"{Switch} {Environment.ProcessId} {id:N}"
   })??throw new IOException();
   helper=proc;
   bool started=await Task.Run(()=>{for(int i=0;i<100;i++){if(ready.WaitOne(75))return true;if(proc.HasExited)return false;}return false;});
   if(closing)return;
   if(!started||proc.HasExited||!ProtectionInbox.Healthy){
    Finish();Report("没有开启成功。请检查管理员权限、系统策略和事件监听状态。");return;
   }
   _=Monitor(proc);
  }catch(Win32Exception ex)when(ex.NativeErrorCode==1223){Finish();}
  catch{Finish();Report("未能切换模式，请核对 Windows 安全中心通知设置。");}
  finally{pending=false;Changed?.Invoke();}
 }
 static async Task Monitor(Process p){
  while(helper==p&&!closing){
   await Task.Delay(1800);
   if(helper!=p||closing)return;
   if(!ProtectionInbox.Healthy||p.HasExited){
    Finish();Changed?.Invoke();Report("监听中断或系统策略变化，贴心模式已停止，请核对 Windows 通知设置。");return;
   }
  }
 }
 static void Finish(){
  var child=helper;helper=null;
  stop?.Set();stop?.Dispose();stop=null;
  if(child==null)return;
  try{
   if(!child.WaitForExit(3500)||child.ExitCode==5)W.MessageBox.Show("无法确认是否恢复，请核对 Windows 安全中心的「隐藏非关键通知」策略。",Label);
  }finally{child.Dispose();}
 }
 public static void Close(){closing=true;Finish();}
 public static void Test(){
#if DEBUG
  var session=Guid.NewGuid();string name=EventName(session);
  using var signal=new EventWaitHandle(false,EventResetMode.ManualReset,name);
  using var ready=new EventWaitHandle(false,EventResetMode.ManualReset,name+"-ready");
  string test=@"Software\LumiPet\LeaseTest-"+session.ToString("N");
  using var proc=Process.Start(new ProcessStartInfo(Environment.ProcessPath){UseShellExecute=false,Arguments=$"{Switch}-qa {Environment.ProcessId} {session:N}"});
  try{
   if(!ready.WaitOne(6000))throw new Exception("child not ready");
   using var opened=Registry.CurrentUser.OpenSubKey(test);
   if(opened?.GetValue(Setting) is not 1)throw new Exception("child enable");
  }finally{signal.Set();proc.WaitForExit(5000);}
  if(!proc.HasExited||proc.ExitCode!=0)throw new Exception("child exit");
  using(var restored=Registry.CurrentUser.OpenSubKey(test))if(!Clear(restored))throw new Exception("child restore");
  Registry.CurrentUser.DeleteSubKey(test);
#endif
  var path=@"Software\LumiPet\ModeTest-"+Guid.NewGuid().ToString("N");
  using var key=Registry.CurrentUser.CreateSubKey(path,true);
  try{
   bool seen=false;
   if(Lease(Registry.CurrentUser,path,()=>seen=key.GetValue(Setting) is 1,()=>true)!=0||!seen||!Clear(key))throw new Exception("restore");
   foreach(int v in new[]{0,1}){
    key.SetValue(Setting,v);
    if(Lease(Registry.CurrentUser,path,()=>{},()=>true)!=2||!Equals(key.GetValue(Setting),v))throw new Exception("preexisting");
   }
   key.DeleteValue(Setting);
   try{Lease(Registry.CurrentUser,path,()=>throw new OperationCanceledException(),()=>true);}catch(OperationCanceledException){}
   if(!Clear(key))throw new Exception("exception");
   key.SetValue("DisableNotifications",1);
   if(Lease(Registry.CurrentUser,path,()=>{},()=>true)!=2)throw new Exception("policy");
  }finally{Registry.CurrentUser.DeleteSubKey(path,false);}
 }
}
