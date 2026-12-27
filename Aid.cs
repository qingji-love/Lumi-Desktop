using W=System.Windows;
using C=System.Windows.Controls;
using M=System.Windows.Media;
using System.Diagnostics;
sealed partial class Aid:C.UserControl{
 const string Ui="""
<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Width="674" Height="630" TextElement.Foreground="#EBF2F7FF" Typography.NumeralAlignment="Tabular">
 <Grid.Resources>
  <LinearGradientBrush x:Key="hair" StartPoint="0,0" EndPoint="1,0"><GradientStop Color="#00DAEAFF"/><GradientStop Color="#2EDAEAFF" Offset=".16"/><GradientStop Color="#2EDAEAFF" Offset=".84"/><GradientStop Color="#00DAEAFF" Offset="1"/></LinearGradientBrush>
  <Style TargetType="TextBlock"><Setter Property="VerticalAlignment" Value="Center"/><Setter Property="TextTrimming" Value="CharacterEllipsis"/></Style>
  <Style TargetType="TextBox"><Setter Property="BorderThickness" Value="0"/><Setter Property="Padding" Value="0"/><Setter Property="Background" Value="Transparent"/><Setter Property="Foreground" Value="#EBF2F7FF"/><Setter Property="IsReadOnly" Value="True"/><Setter Property="VerticalContentAlignment" Value="Center"/></Style>
  <Style TargetType="Path"><Setter Property="Stroke" Value="#8ECBFF"/><Setter Property="StrokeThickness" Value="1.35"/><Setter Property="StrokeLineJoin" Value="Round"/></Style>
  <Style TargetType="Ellipse"><Setter Property="Fill" Value="#E6F6FF"/><Setter Property="Width" Value="6"/><Setter Property="Height" Value="6"/><Setter Property="Effect"><Setter.Value><DropShadowEffect BlurRadius="10" ShadowDepth="0" Color="#8ECBFF"/></Setter.Value></Setter></Style>
 </Grid.Resources>
 <StackPanel>
  <StackPanel.Effect><DropShadowEffect ShadowDepth="1" BlurRadius="4" Color="#060C18" Opacity=".76"/></StackPanel.Effect>
  <DockPanel Height="43">
   <StackPanel DockPanel.Dock="Right" Orientation="Horizontal">
    <Button x:Name="speed" Content="网络测速"/><Button x:Name="refresh" Content="重新检查"/><Button x:Name="probe" Content="联网复测" ToolTip="测试网关，解析并访问 https://www.microsoft.com/"/><Button x:Name="repairLink" Content="网络修复  ›"/>
   </StackPanel>
   <TextBlock Text="网络诊断" FontSize="28" FontWeight="SemiBold"/>
  </DockPanel>
  <TextBlock x:Name="stamp" Height="27" Foreground="#ADBECEE8" FontSize="13"/>
  <Canvas Height="141">
   <Path x:Name="lanRoute" Data="M24 56 C89 146 180 83 266 50" Opacity=".75" StrokeThickness="1"/>
   <Path x:Name="wanRoute" Data="M266 50 C370 7 433 19 500 56" Opacity=".75" StrokeThickness="1"/>
   <Path Data="M24 56 C106 170 302 -11 500 56" StrokeThickness=".6" Opacity=".32"/>
   <Ellipse x:Name="lanProbe" Visibility="Collapsed"/><Ellipse x:Name="wanProbe" Visibility="Collapsed"/>
   <Ellipse Canvas.Left="21" Canvas.Top="53"/><Ellipse Canvas.Left="263" Canvas.Top="47"/><Ellipse Canvas.Left="497" Canvas.Top="53"/>
   <Path Canvas.Left="14" Canvas.Top="21" Data="M0 0 H20 V14 H0 Z M10 14 V18 M5 18 H15"/>
   <TextBox x:Name="addr2" Canvas.Left="46" Canvas.Top="14" Width="148" Height="25" FontSize="17" AutomationProperties.Name="所选网卡"/>
   <TextBlock x:Name="nicStatus" Canvas.Left="48" Canvas.Top="41" Foreground="#C3D4EB" FontSize="13"/>
   <Path x:Name="lanGlyph" Canvas.Left="256" Canvas.Top="67" Data="M0 10 H20 V18 H0 Z M4 14 H6 M10 10 V6 M4 3 Q10 -2 16 3"/>
   <TextBlock x:Name="pingGate" Canvas.Left="287" Canvas.Top="65" Width="184" FontSize="16"/>
   <TextBlock x:Name="lanTime" Canvas.Left="287" Canvas.Top="91"/>
   <Path x:Name="wanGlyph" Canvas.Left="490" Canvas.Top="20" Data="M0 10 A10 10 0 1 0 20 10 A10 10 0 1 0 0 10 M0 10 H20 M10 0 C4 4 4 16 10 20 C16 16 16 4 10 0"/>
   <TextBlock x:Name="pingSite" Canvas.Left="523" Canvas.Top="17" FontSize="16"/>
   <TextBlock x:Name="wanTime" Canvas.Left="523" Canvas.Top="42"/>
   <Button x:Name="ping" Canvas.Left="514" Canvas.Top="85" Width="152" Height="40" Background="#1F8ECBFF" BorderBrush="#73B2DCFF"><StackPanel Orientation="Horizontal"><Path Data="M0 10 H5 L8 2 L13 18 L16 10 H21" Margin="0,0,12,0"/><TextBlock x:Name="pingLabel" Text="一键 Ping" FontWeight="SemiBold"/></StackPanel></Button>
  </Canvas>
  <StackPanel Orientation="Horizontal" Height="36"><TextBlock Text="有线 IP" Foreground="#BDCCE6"/><TextBox x:Name="addr0" Width="144" Margin="10,0"/><TextBlock Text="有线网关" Foreground="#BDCCE6"/><TextBox x:Name="addr1" Width="160" Margin="10,0"/><Button x:Name="switchNic" Content="切换网卡"/><Button x:Name="detail" Content="全部详情"/></StackPanel>
  <Grid Height="46"><TextBlock Text="逐项检查" FontSize="18" FontWeight="SemiBold"/><TextBlock x:Name="summary" HorizontalAlignment="Right"/></Grid>
  <Border Height="1" Background="{StaticResource hair}"/>
  <ScrollViewer Height="216" VerticalScrollBarVisibility="Hidden" HorizontalScrollBarVisibility="Disabled"><StackPanel x:Name="rows"/></ScrollViewer>
  <Grid Height="75"><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width="174"/></Grid.ColumnDefinitions>
   <StackPanel VerticalAlignment="Center"><TextBlock x:Name="plan" Foreground="#8ECBFF"/><TextBlock x:Name="suggest" Margin="0,4,8,0" TextWrapping="Wrap" MaxHeight="43" ToolTip="{Binding Text,RelativeSource={RelativeSource Self}}"/></StackPanel>
   <StackPanel Grid.Column="1" VerticalAlignment="Center">
   <Button x:Name="action" Height="37" Content="打开系统代理设置" ToolTip="{Binding Text,ElementName=note}" IsEnabled="False" BorderBrush="#45B2DCFF"/>
   <Button x:Name="associate" Height="29" FontSize="12" Content="关联 VPN 软件…" ToolTip="选择桌面快捷方式或本地程序，也可恢复系统设置入口"/>
   </StackPanel>
  </Grid>
  <TextBlock x:Name="note" FontSize="13" Foreground="#CDCEDEF4" ToolTip="{Binding Text,RelativeSource={RelativeSource Self}}"/>
  <TextBlock x:Name="state" FontSize="13" Margin="0,8,0,0" Foreground="#C4D5EE" ToolTip="{Binding Text,RelativeSource={RelativeSource Self}}"/>
 </StackPanel>
</Grid>
""";
 readonly W.FrameworkElement root;
 readonly IProxySettings system;
 readonly ProxyCare care;
 readonly CancellationTokenSource cancel=new();
 Report current;
 string selected;
 bool busy;
 public Action<string,bool> OpenRepair;
 T At<T>(string id)where T:class=>(T)root.FindName(id);
 C.Button Btn(string id)=>At<C.Button>(id);
 void Set(string id,string s)=>At<C.TextBlock>(id).Text=s;
 public Aid(IProxySettings os,string folder,bool auto=true){
  system=os;care=new(os,folder);
  FontFamily=new M.FontFamily("Microsoft YaHei UI");FontSize=14;

  Content=root=(W.FrameworkElement)W.Markup.XamlReader.Parse(Ui);

  pingOps=new(()=>Task.Run(()=>Report.Local(system)),System.Net.Dns.GetHostAddressesAsync,SendEcho);
  Set("pingSite",PingSite);
  Btn("ping").Click+=async(_,_)=>await PingOnce();
  Btn("refresh").Click+=async(_,_)=>await Run(false);
  Btn("speed").Click+=async(_,_)=>await MeasureSpeed();
  Btn("probe").Click+=async(_,_)=>await Run(true);
  Btn("switchNic").Click+=(_,_)=>{
   if(!busy&&current?.Links.Length>1){
    selected=current.Links[1].Name;
    ShowReport(current.SelectNic(selected),"已切换网卡   ·   有线地址保持显示，网关按所选网卡检查，域名解析和网页测试使用系统路由");
   }
  };
  Btn("detail").Click+=(_,_)=>Details();
  Btn("repairLink").Click+=(_,_)=>OpenRepair?.Invoke(selected,false);
  vpnFile=Path.Combine(folder,"vpn-app.txt");
  try{vpnPath=File.ReadAllText(vpnFile);}catch(IOException){}catch(UnauthorizedAccessException){}
  Btn("associate").Click+=(_,_)=>VpnMenu();
  Btn("action").Click+=(_,_)=>{
   if(care.HasBackup||current?.Proxy?.Eligible==true){OpenRepair?.Invoke(selected,true);return;}
   if(!string.IsNullOrEmpty(vpnPath)){LaunchVpn();return;}
   try{Process.Start(new ProcessStartInfo("ms-settings:network-proxy"){UseShellExecute=true});}catch{Set("state","无法打开设置，请在 Windows 设置中搜索代理。");}
  };
  

  if(auto)Loaded+=async(_,_)=>{if(!busy)await Run(false);};
 }
 static M.SolidColorBrush ColorOf(string hex)=>(M.SolidColorBrush)new M.BrushConverter().ConvertFromString(hex);
 public void ShowReport(Report r,string message=""){
  current=r;selected=r.Main?.Name;
  ResetPing(r.Main);
  Btn("switchNic").IsEnabled=r.Links.Length>1;
  Btn("action").IsEnabled=true;
  var rows=At<C.StackPanel>("rows");rows.Children.Clear();
  var findings=r.Rows();
  int issues=findings.Count(item=>item.Level is 1 or 2);
  var summary=At<C.TextBlock>("summary");
  summary.Text=issues>0?$"{issues} 项需关注":r.Online?"未发现明显异常":"配置未见明显异常";
  summary.Foreground=ColorOf(findings.Any(item=>item.Level==2)?"#FFADC4":issues>0?"#FFDAA8":"#8ECBFF");
  foreach(var item in findings){
   var line=new C.StackPanel{Orientation=C.Orientation.Horizontal,Height=33};
   var tone=new[]{"#8ECBFF","#FFDAA8","#FFADC4","#BCCDE6"}[item.Level];
   var mark=new W.Shapes.Path{
    Data=M.Geometry.Parse(item.Level switch{0=>"M2,7 L5,10 L12,3",1 or 2=>"M7,2 V8 M7,11 V11.5",_=>"M3,7 H11"}),
    Width=14,Height=14,Stroke=ColorOf(tone),StrokeThickness=1.8,
    StrokeStartLineCap=M.PenLineCap.Round,StrokeEndLineCap=M.PenLineCap.Round,StrokeLineJoin=M.PenLineJoin.Round
   };
   line.Children.Add(new C.Border{Child=mark,Width=20,Height=20,Margin=new(0,0,10,0),CornerRadius=new(5),
    Background=M.Brushes.Transparent,
    ToolTip=new[]{"正常","需关注","异常","信息"}[item.Level]});
   void Text(string str,int w,string color,bool bold=false){
    line.Children.Add(new C.TextBlock{Text=str,Width=w,ToolTip=str,TextWrapping=W.TextWrapping.NoWrap,TextTrimming=W.TextTrimming.CharacterEllipsis,VerticalAlignment=W.VerticalAlignment.Center,FontSize=14,Foreground=ColorOf(color),FontWeight=bold?W.FontWeights.SemiBold:W.FontWeights.Normal});
   }
   Text(item.Name,164,"#F1F6FF",true);Text(item.Value,444,item.Level is 1 or 2?tone:"#BCCDE6");
   rows.Children.Add(new C.Border{Child=line,BorderBrush=(M.Brush)root.FindResource("hair"),BorderThickness=new W.Thickness(0,0,0,rows.Children.Count==findings.Length-1?0:1)});
  }
  string[] values={r.LocalIp,r.Ethernet?.Gates.FirstOrDefault(a=>a.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork)?.ToString()??"未配置",r.Main?.Name??"未连接"};
  for(int i=0;i<3;i++){var field=At<C.TextBox>("addr"+i);field.Text=string.IsNullOrWhiteSpace(values[i])?"未分配":values[i];field.ToolTip=field.Text;}
  Set("nicStatus",r.Main==null?"未检测到网卡":r.Main.Ready?"已分配网络地址":"缺少可用地址");
  Set("stamp",(r.Online?"联网复测":"本机检查")+"   ·   "+DateTime.Now.ToString("HH:mm:ss")+"   ·   "+(r.Main==null?"无可用网卡":"网关按所选网卡检查，网页走系统路由"));
  Set("suggest",r.Advice());
  bool backup=care.HasBackup,fix=r.Proxy?.Eligible==true;
  Set("plan",backup?"已保留代理还原点":fix?"可选修复   ·   关闭手动代理":r.Dead?"请手动检查代理":"系统代理设置");
  Set("note",backup?"仅当代理地址和开关仍匹配时才能还原。其他软件更改过配置时会停止操作。":fix?"关闭后应用可能直接联网。保存还原点并经你确认后才会执行。":r.Dead?"检测到策略、脚本或复杂配置。请在 Windows 设置里核对。":"可在 Windows 里核对手动代理和自动配置脚本。打开设置不会修改配置。");
  Btn("action").Content=backup?"查看还原方案":fix?"预览修复方案":string.IsNullOrEmpty(vpnPath)?"打开系统代理设置":"打开 VPN 软件";
  if(!backup&&!fix&&!string.IsNullOrEmpty(vpnPath))Set("note","已关联 "+Path.GetFileName(vpnPath)+"，仅在点击时启动。");
  Set("state",message!=""?message:r.Online?"复测完成   ·   单个站点的结果仅供参考":"本机检查完成   ·   没有发送测试请求或更改设置");
 }
 public void Close()=>cancel.Cancel();
 void Enable(bool value){
  Btn("speed").IsEnabled=value;busy=!value;
  Btn("switchNic").IsEnabled=value&&current?.Links.Length>1;
  foreach(string id in new[]{"ping","probe","refresh","repairLink","action","detail"})Btn(id).IsEnabled=value&&(id is "ping" or "probe" or "refresh" or "repairLink"||current!=null);
 }
 async Task Run(bool online,string message=""){
  if(busy)return;Enable(false);
  Set("state",online?"正在测试网关、域名解析和网页访问…":"正在读取网卡和代理配置…");
  try{
   var r=await Task.Run(()=>Report.Local(system).SelectNic(selected));
   if(online)r=await Task.Run(()=>r.TestSite(cancel.Token)).WaitAsync(TimeSpan.FromSeconds(12),cancel.Token);
   if(cancel.IsCancellationRequested)return;
   ShowReport(r,message);
   if(Environment.GetCommandLineArgs().Contains("--verify"))File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"aid-check.txt"),$"rows={r.Rows().Length} proxyRead={r.Proxy!=null} active={r.Links.Length} online={online}");
  }catch(Exception){
   Set("state",message+" 检查未完成，请重新检查。");Set("stamp","数据未更新");
   for(int i=0;i<3;i++){var field=At<C.TextBox>("addr"+i);field.Text="—";field.ToolTip=null;}
   Set("nicStatus","无法读取网卡");Set("summary","");At<C.StackPanel>("rows").Children.Clear();
   Set("suggest","请重新检查以更新诊断结果。");Set("plan","");Set("note","");
   current=null;ResetPing(null);
  }
  finally{Enable(true);}
 }
 void Details(){
  var info=string.Join("\n\n",current.Links.Select(n=>n.Name+"\nIP 地址    "+string.Join("   ",n.Addresses.Select(x=>x.ToString()))+"\n网关    "+string.Join("   ",n.Gates.Select(x=>x.ToString()))+"\nDNS    "+string.Join("   ",n.Dns.Select(x=>x.ToString()))));
  var text=new C.TextBox{IsReadOnly=true,Text=info.Length==0?"暂无可显示的网卡":info,TextWrapping=W.TextWrapping.Wrap,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto,Padding=new W.Thickness(16),FontSize=14};
  new W.Window{Owner=W.Window.GetWindow(this),Title="本机网卡详情  ·  含网络地址，请谨慎分享",Content=text,Width=Math.Min(600,ActualWidth),Height=Math.Min(440,ActualHeight),WindowStartupLocation=W.WindowStartupLocation.CenterOwner}.ShowDialog();
 }
}
