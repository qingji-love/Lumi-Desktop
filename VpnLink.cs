using C=System.Windows.Controls;
using W=System.Windows;
using System.Diagnostics;
sealed partial class Aid{
 readonly string vpnFile;
 string vpnPath;
 static string LocalExe(string path){
  if(string.IsNullOrWhiteSpace(path)||!Path.IsPathFullyQualified(path)||path.Length<4||path[1]!=':'||!string.Equals(Path.GetExtension(path),".exe",StringComparison.OrdinalIgnoreCase)||!File.Exists(path)||new DriveInfo(Path.GetPathRoot(path)).DriveType!=DriveType.Fixed)
   throw new IOException("请选择指向本机已安装程序的快捷方式或 EXE。");
  return Path.GetFullPath(path);
 }
 internal static string ResolveVpn(string file){
  if(!file.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))return LocalExe(file);
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
  dynamic link=shell.CreateShortcut(file);
  return LocalExe(Environment.ExpandEnvironmentVariables((string)link.TargetPath));
 }
 void LaunchVpn(){
  try{
   var exe=LocalExe(vpnPath);
   Process.Start(new ProcessStartInfo(exe){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)});
  }catch{Set("state","无法启动，请重新关联 VPN 软件或恢复系统设置入口。");}
 }
 void VpnMenu(){
  var menu=new C.ContextMenu{PlacementTarget=Btn("associate"),Placement=W.Controls.Primitives.PlacementMode.Bottom};
  void Add(string label,Action click){
   var item=new C.MenuItem{Header=label};
   item.Click+=(_,_)=>{try{click();}catch(Exception ex){W.MessageBox.Show(ex.Message,"VPN 关联失败");}};
   menu.Items.Add(item);
  }
  void Save(string path){
   if(path==null)File.Delete(vpnFile);
   else{Directory.CreateDirectory(Path.GetDirectoryName(vpnFile));File.WriteAllText(vpnFile,path);}
   vpnPath=path;
   if(current!=null)ShowReport(current);
  }
  Add("选择桌面快捷方式或 EXE…",()=>{
   var dlg=new Microsoft.Win32.OpenFileDialog{InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Filter="快捷方式和程序|*.lnk;*.exe",DereferenceLinks=false,CheckFileExists=true};
   if(dlg.ShowDialog()!=true)return;
   var exe=ResolveVpn(dlg.FileName);
   if(W.MessageBox.Show("请确认这是可信的 VPN 程序。仅保存本机程序路径，不传递快捷方式参数。\n"+exe,"关联 VPN 软件",W.MessageBoxButton.YesNo,W.MessageBoxImage.Question,W.MessageBoxResult.No)==W.MessageBoxResult.Yes)Save(exe);
  });
  if(!string.IsNullOrEmpty(vpnPath)){Add("打开关联程序",LaunchVpn);Add("取消关联，恢复系统代理入口",()=>Save(null));}
  Add("打开系统代理设置",()=>Process.Start(new ProcessStartInfo("ms-settings:network-proxy"){UseShellExecute=true}));
  menu.IsOpen=true;
 }
}
