using Microsoft.Win32;
static class LoginLaunch {
 internal const string Name="LumiPet";
 const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string Command=>"\""+Environment.ProcessPath+"\" --login";
 internal static bool Enabled {
  get{using var key=Registry.CurrentUser.OpenSubKey(Run);return Matches(key);}
 }
 static bool Matches(RegistryKey key)=>string.Equals(key?.GetValue(Name) as string,Command,StringComparison.OrdinalIgnoreCase);
 internal static void Set(bool enabled){
  using var key=Registry.CurrentUser.CreateSubKey(Run);
  Update(key,enabled);
 }
 internal static void Update(RegistryKey key,bool enabled){
  if(enabled)key.SetValue(Name,Command,RegistryValueKind.String);
  else if(Matches(key))key.DeleteValue(Name,false);
  if(Matches(key)!=enabled)throw new IOException("无法更新登录启动项。");
 }
}
