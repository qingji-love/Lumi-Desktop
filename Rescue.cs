using W=System.Windows;
using C=System.Windows.Controls;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Text;
sealed partial class Rescue:C.UserControl{
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_ID_List_SizeW(out uint len,string filter,uint flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_ID_ListW(string filter,[Out]char[] buf,uint len,uint flags);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Locate_DevNodeW(out uint node,string id,uint flags);
 [DllImport("cfgmgr32.dll")]static extern int CM_Get_DevNode_Status(out uint status,out uint code,uint node,uint flags);
 public static IEnumerable<string> CurrentPciDisplays(){
  const uint present=0x100;
  if(CM_Get_Device_ID_List_SizeW(out uint n,null,present)!=0)yield break;
  var buffer=new char[n];if(CM_Get_Device_ID_ListW(null,buffer,n,present)!=0)yield break;
  foreach(var id in new string(buffer).Split('\0',StringSplitOptions.RemoveEmptyEntries)){
   if(!id.StartsWith("PCI\\")||CM_Locate_DevNodeW(out var node,id,0)!=0||CM_Get_DevNode_Status(out _,out var code,node,0)!=0||code!=0)continue;
   using var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\"+id);
   if(key?.GetValue("Driver") is string driver&&driver.StartsWith("{4d36e968-e325-11ce-bfc1-08002be10318}\\",StringComparison.OrdinalIgnoreCase))yield return driver;
  }
 }
 public static string Folder=>Path.Combine(AppContext.BaseDirectory,"Drivers");
 readonly C.TextBox result;
 readonly C.Button scan;
 public Rescue(){
  Content=W.Markup.XamlReader.Parse("""
  <StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" MaxWidth="850" Margin="0,0,0,0" TextElement.Foreground="#F1F6FF">
   <DockPanel Height="70">
    <Button Margin="0,0,16,0" x:Name="scan" Content="重新识别" DockPanel.Dock="Right" Height="39" Background="#1F8ECBFF" BorderBrush="#73B2DCFF" Foreground="White"/>
    <TextBlock Text="断网救援" Foreground="White" VerticalAlignment="Center" Margin="18,0,0,0" FontWeight="Bold" FontSize="25"/>
   </DockPanel>
   <TextBlock Text="本机网卡型号与驱动状态   ·   未识别型号的设备显示硬件 ID" Margin="0,8,0,17" Foreground="#BCCDE6"/>
   <Border Background="#08DEEDFF" CornerRadius="15" Padding="18">
    <TextBox x:Name="devices" Text="正在读取设备…" IsReadOnly="True" TextWrapping="Wrap" VerticalScrollBarVisibility="Auto" Height="142" BorderThickness="0" FontSize="14" Foreground="#F1F6FF"/>
   </Border>
   <Border Margin="0,14,0,12" Background="#08DEEDFF" CornerRadius="15" Padding="18,15">
    <StackPanel>
     <DockPanel>
      <Button x:Name="install" DockPanel.Dock="Right" Content="选择 U 盘驱动目录" Background="#1F8ECBFF" BorderBrush="#73B2DCFF" Foreground="White"/>
      <TextBlock Text="从 U 盘安装网卡驱动" FontSize="17" VerticalAlignment="Center" FontWeight="Bold"/>
     </DockPanel>
     <TextBlock Text="选择已解压的官方驱动目录，自动匹配网卡 INF。核对下面的型号与文件后点击安装。" Margin="0,6,0,10"/>
     <DockPanel>
      <Button x:Name="apply" DockPanel.Dock="Right" Content="安装所选驱动…" IsEnabled="False" Margin="10,0,0,0"/>
      <ComboBox x:Name="choices" VerticalContentAlignment="Center" FontSize="13"/>
     </DockPanel>
    </StackPanel>
   </Border>
   <Border Background="#08DEEDFF" CornerRadius="15" Padding="18,15">
    <DockPanel>
     <Button x:Name="test" Content="测试网络连通性" DockPanel.Dock="Right" VerticalAlignment="Center"/>
     <StackPanel>
      <TextBlock Text="安卓手机网络共享" FontSize="17" FontWeight="Bold"/>
      <TextBlock Text="① 用数据线连接安卓手机　② 打开手机设置，开启 USB 网络共享。" Margin="0,6,0,5"/>
      <TextBlock Text="测试通过系统路由访问 www.microsoft.com，可能使用手机流量。" FontSize="12" Foreground="#BCCDE6"/>
     </StackPanel>
    </DockPanel>
   </Border>
   <StackPanel Orientation="Horizontal" Margin="0,14,0,0">
    <Button x:Name="manager" Content="设备管理器"/>
    <Button x:Name="folder" Content="打开驱动目录" Margin="10,0"/>
    <Button x:Name="copy" Content="复制路径"/>
    <TextBlock x:Name="status" Width="365" Margin="12,0,0,0" VerticalAlignment="Center" Foreground="#BCCDE6"/>
   </StackPanel>
  </StackPanel>
  """);
  ((System.Windows.Controls.DockPanel)((System.Windows.Controls.StackPanel)Content).Children[0]).Background=SectorArt.Header();
  var page=(C.StackPanel)Content;
  result=(C.TextBox)page.FindName("devices");
  scan=(C.Button)page.FindName("scan");
  void Wire(string name,Action action){
   ((C.Button)page.FindName(name)).Click+=(_,_)=>{
    var status=(C.TextBlock)page.FindName("status");
    try{action();status.Text=name=="copy"?"路径已复制":"";}
    catch{status.Text="操作失败，请检查路径或权限。";}
   };
  }
  Wire("manager",()=>Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"devmgmt.msc")){UseShellExecute=true}));
  Wire("folder",()=>{if(source==Folder)Directory.CreateDirectory(source);Process.Start(new ProcessStartInfo(source){UseShellExecute=true});});
  Wire("copy",()=>W.Clipboard.SetText(source));
  InstallUi(page);
  scan.Click+=async(_,_)=>await RefreshList();
  Loaded+=async(_,_)=>await RefreshList();
 }
 async Task RefreshList(){
  if(!scan.IsEnabled)return;scan.IsEnabled=false;apply.IsEnabled=false;choices.ItemsSource=null;pick.IsEnabled=false;
  try{
   var candidates=new List<Candidate>();
   result.Text=await Task.Run(()=>Inventory(source,candidates));
   choices.ItemsSource=candidates;choices.SelectedIndex=candidates.Count==0?-1:0;
   apply.IsEnabled=candidates.Count>0;
  }
  catch{result.Text="未能读取设备或驱动目录，请通过设备管理器检查硬件 ID。";}
  finally{scan.IsEnabled=pick.IsEnabled=true;}
 }
 public void Preview(){
  var matches=new List<Candidate>();result.Text=Inventory(Folder,matches);
  choices.ItemsSource=matches;choices.SelectedIndex=matches.Count>0?0:-1;apply.IsEnabled=matches.Count>0;
  File.WriteAllText("driver-check.txt",$"Candidates={matches.Count}");
 }
 public static string Inventory()=>Inventory(Folder,new());
 static string Inventory(string root,List<Candidate> candidates){
  var files=new List<(string name,HashSet<string> ids)>();
  if(Directory.Exists(root)){
   foreach(var f in Directory.EnumerateFiles(root,"*.inf",new EnumerationOptions{RecurseSubdirectories=true,AttributesToSkip=FileAttributes.ReparsePoint,MaxRecursionDepth=12})){
    if(new FileInfo(f).Length>16*1024*1024)continue;
    bool network=false;
    var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach(var raw in File.ReadLines(f)){
     var line=raw.Split(';')[0];
     if(System.Text.RegularExpressions.Regex.IsMatch(line,@"^\s*Class\s*=\s*Net\s*$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))network=true;
     if(!line.Contains('='))continue;
     foreach(var id in line.Split(',').Skip(1))ids.Add(id.Trim().Trim('"'));
    }
    if(network)files.Add((Path.GetFullPath(f),ids));
   }
  }
  const uint present=0x100;
  if(CM_Get_Device_ID_List_SizeW(out uint len,null,present)!=0)throw new IOException();
  var buf=new char[len];if(CM_Get_Device_ID_ListW(null,buf,len,present)!=0)throw new IOException();
  var rows=new List<string>();
  foreach(var id in new string(buf).Split('\0',StringSplitOptions.RemoveEmptyEntries)){
   if(CM_Locate_DevNodeW(out var node,id,0)!=0||CM_Get_DevNode_Status(out _,out var code,node,0)!=0)continue;
   using var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\"+id);
   if(key==null)continue;
   bool net=string.Equals(key.GetValue("ClassGUID") as string,"{4d36e972-e325-11ce-bfc1-08002be10318}",StringComparison.OrdinalIgnoreCase);
   if(code!=28&&!(net&&(id.StartsWith("PCI\\")||id.StartsWith("USB\\"))))continue;
   string name=(key.GetValue("FriendlyName") as string??key.GetValue("DeviceDesc") as string??"未知设备").Split(';').Last();
   var hw=key.GetValue("HardwareID") as string[]??[];
   var compatible=key.GetValue("CompatibleIDs") as string[]??[];
   var match=files.Where(f=>hw.Concat(compatible).Any(f.ids.Contains)).Select(f=>f.name).ToArray();
   foreach(var inf in match){
    var matched=hw.Concat(compatible).FirstOrDefault(x=>files.First(f=>f.name==inf).ids.Contains(x)&&(x.StartsWith(@"PCI\VEN_",StringComparison.OrdinalIgnoreCase)||x.StartsWith(@"USB\VID_",StringComparison.OrdinalIgnoreCase)));
    if(matched!=null)candidates.Add(new(name,inf,matched));
   }
   string desc=code==28?"缺少驱动，待核对设备类别":code==0?"已识别":"设备代码 "+code;
   var row=$"{(net?"网卡型号":"待识别设备")}    {name}    ·    {desc}\n{hw.FirstOrDefault()}    ·    "+(match.Length>0?"候选 "+string.Join("、",match.Select(x=>Path.GetFileName(x))):"包内未找到相同 ID");
   if(code==28)rows.Insert(0,row);else rows.Add(row);
  }
  return (rows.Count==0?"未识别到 PCI / USB 网卡，请打开设备管理器核对。":string.Join("\n\n",rows))+$"\n\n驱动目录    {root}   ·   {files.Count} 个网卡 INF";
 }
}
