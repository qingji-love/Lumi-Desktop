using W=System.Windows;
using C=System.Windows.Controls;
using M=System.Windows.Media;
using static RepairKind;

// Selecting a row is always read-only. Only a confirmed plan reaches the worker.
sealed class RepairPage : C.UserControl {
 const string Layout="""
 <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Width="812" Height="606" TextElement.Foreground="#F1F6FF">
  <Grid.Resources>
   <Style TargetType="TextBlock"><Setter Property="TextWrapping" Value="Wrap"/></Style>
   <Style x:Key="choice" TargetType="Button">
    <Setter Property="Background" Value="Transparent"/><Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
     <Border x:Name="plate" CornerRadius="10" Padding="12,0" BorderThickness="1" BorderBrush="Transparent" Background="{TemplateBinding Background}">
      <ContentPresenter VerticalAlignment="Center"/>
     </Border>
     <ControlTemplate.Triggers>
      <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="plate" Property="BorderBrush" Value="#C8B4EA"/></Trigger>
      <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="plate" Property="BorderBrush" Value="#A8D4FF"/></Trigger>
      <Trigger Property="IsPressed" Value="True"><Setter TargetName="plate" Property="Opacity" Value=".72"/></Trigger>
     </ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
   </Style>
  </Grid.Resources>
  <Grid.RowDefinitions><RowDefinition Height="80"/><RowDefinition/><RowDefinition Height="82"/></Grid.RowDefinitions>
  <Border x:Name="skyHeader" Margin="0,-8,0,10"/>
  <StackPanel Margin="18,0,0,0">
   <TextBlock Text="网络修复" Foreground="White" FontSize="25" FontWeight="Bold"/>
   <TextBlock Text="一键修复仅执行常规项目，不含高级重置。" Margin="0,6,0,0" Foreground="#CBDBFA"/>
  </StackPanel>
  <Button x:Name="quick" HorizontalAlignment="Right" VerticalAlignment="Top" Margin="0,12,164,0" Content="一键修复 · 仅常规" Background="#368ECBFF" ToolTip="依次检查 DNS、IP 续租、网卡重启和本机代理，不执行高级重置"/>
  <Button x:Name="diagnose" HorizontalAlignment="Right" VerticalAlignment="Top" Margin="0,12,18,0" Content="返回网络诊断" ToolTip="查看诊断或手动联网复测"/>
  <Grid Grid.Row="1">
   <Grid.ColumnDefinitions><ColumnDefinition Width="324"/><ColumnDefinition Width="16"/><ColumnDefinition/></Grid.ColumnDefinitions>
   <Border CornerRadius="16" Background="#08DEEDFF" Padding="12,8"><StackPanel x:Name="choices"/></Border>
   <Border Grid.Column="2" CornerRadius="16" Background="#08DEEDFF" Padding="24,23">
    <Grid>
     <Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="*"/><RowDefinition Height="Auto"/></Grid.RowDefinitions>
     <StackPanel>
      <DockPanel>
       <Border x:Name="riskBox" DockPanel.Dock="Right" CornerRadius="6" Padding="10,4" VerticalAlignment="Center">
        <TextBlock x:Name="risk" FontSize="12" FontWeight="SemiBold"/>
       </Border>
       <TextBlock x:Name="title" FontSize="20" FontWeight="Bold" VerticalAlignment="Center"/>
      </DockPanel>
      <TextBlock x:Name="why" Foreground="#BCCDE6" Margin="0,10,0,0" LineHeight="22"/>
      <Border Background="#12AACFFF" CornerRadius="10" Padding="15,12" Margin="0,18,0,0">
       <StackPanel>
        <TextBlock x:Name="scope" FontWeight="SemiBold" Foreground="#A8D4FF" TextTrimming="CharacterEllipsis" TextWrapping="NoWrap"/>
        <ComboBox x:Name="nic" DisplayMemberPath="Name" Height="32" Padding="8,4" Margin="0,7,0,0"/>
        <TextBlock x:Name="impact" Foreground="#BCCDE6" LineHeight="21" Margin="0,6,0,0"/>
       </StackPanel>
      </Border>
      <TextBlock x:Name="attention" Margin="0,12,0,0" LineHeight="21" FontSize="13" Foreground="#BCCDE6"/>
     </StackPanel>
     <StackPanel Grid.Row="2">
      <TextBlock x:Name="prompt" FontSize="12" Foreground="#BCCDE6" Margin="0,0,0,9"/>
      <Button x:Name="go" Height="42" Foreground="White" FontWeight="SemiBold"/>
     </StackPanel>
    </Grid>
   </Border>
  </Grid>
  <DockPanel Grid.Row="2" Margin="0,14,0,0" VerticalAlignment="Center">
   <Button DockPanel.Dock="Right" x:Name="reload" Content="刷新配置" VerticalAlignment="Center" Margin="12,0,0,0"/>
   <StackPanel VerticalAlignment="Center">
    <TextBlock x:Name="stamp" FontSize="13" FontWeight="SemiBold" Foreground="#A8D4FF"/>
    <TextBlock x:Name="message" FontSize="13" LineHeight="20" Foreground="#BCCDE6" Margin="0,4,0,0"/>
   </StackPanel>
  </DockPanel>
 </Grid>
 """;
 sealed record Option(RepairKind? Kind,string Name,string Hint,string Icon,string Why,string Scope,string Impact,string Caution);
 static readonly Option[] Items=[
  new(FlushDns,"清除 DNS 缓存","网页打不开或仍指向旧地址","Globe",
   "换网后打不开网页，或网站仍指向旧地址时，可以先试这一项。",
   "本机  ·  所有应用","清除 Windows 保存的域名解析记录。下次访问时，系统会重新查询地址。",
   "不会更改 DNS 服务器、代理或网卡设置。浏览器可能保留自己的缓存。"),
  new(RenewDhcp,"重新获取 IP 地址","已连接，但没有可用地址","Wifi",
   "向路由器或 DHCP 服务器重新申请地址，适用于自动获取 IPv4 的网卡。",
   "仅所选网卡","续租当前 IPv4 地址，不预先释放。服务器可能分配原来的地址。","IP 变化可能中断下载和远程连接。"),
  new(RestartNic,"重启网卡","网络卡住或连接不稳定","RotateCcw",
   "让 Windows 重新启动选定的实体网卡，尝试恢复异常的连接。",
   "仅所选网卡","网卡会短暂断开。重新连接可能需要一些时间。","请先保存工作。远程控制这台电脑时，请勿重启当前连接使用的网卡。"),
  new(null,"本机代理","检查失效代理或还原开关","SlidersHorizontal",
   "代理退出后系统仍在用它，可能导致部分应用无法上网。",
   "当前 Windows 用户","",""),
  new(Winsock,"重置 Winsock","多个应用都无法建立连接","LayoutGrid",
   "当网络已接入，但多个应用仍无法连接时，可考虑恢复 Windows 的网络套接字目录。",
   "整台电脑  ·  所有网卡","会重置 Winsock 目录，第三方网络组件可能需要重新配置或安装。",
   "可能影响 VPN 和网络过滤软件。无法一键撤销，请先保存工作。完成后需手动重启电脑。"),
  new(TcpIp,"重置 TCP/IP","常规修复无效时再使用","Monitor",
   "用于排查全机网络协议配置异常。仅在常规修复无效、并已记录原配置时使用。",
   "整台电脑  ·  所有网卡","重置 TCP/IP 配置，可能中断所有连接，影响 DNS、路由和 VPN。手动 IP 或 DNS 配置受到保护。",
   "无法一键撤销，请提前备份网络配置。完成后需手动重启电脑。")
 ];
 readonly W.FrameworkElement root;
 readonly IProxySettings system;
 readonly ProxyCare care;
 readonly C.ComboBox nic;
 readonly List<C.Button> choices=[];
 ProxyState proxy;
 bool reading,undo,canReset;
 string requested;
 (string caption,RepairResult result,DateTime time)? lastAction;
 int selected;
 string blocked;
 public bool Working{get;private set;}
 T At<T>(string id) where T:W.FrameworkElement=>(T)root.FindName(id);
 C.Button Button(string id)=>At<C.Button>(id);
 C.TextBlock Label(string id)=>At<C.TextBlock>(id);
 static M.SolidColorBrush Color(string hex)=>(M.SolidColorBrush)new M.BrushConverter().ConvertFromString(hex);
 public RepairPage(IProxySettings os,string folder,Action diagnose){
  system=os;care=new(os,folder);
  Content=root=(W.FrameworkElement)W.Markup.XamlReader.Parse(Layout);((C.Border)root.FindName("skyHeader")).Background=SectorArt.Header();
  nic=At<C.ComboBox>("nic");
  var list=At<C.StackPanel>("choices");
  foreach(var item in Items){
   if(item.Kind is FlushDns or Winsock)list.Children.Add(new C.TextBlock{
    Text=item.Kind==FlushDns?"常规修复":"高级重置",FontWeight=W.FontWeights.SemiBold,FontSize=13,
    Foreground=Color("#BCCDE6"),Margin=new(14,11,0,6)});
   int i=choices.Count;
   var row=new C.DockPanel();
   var icon=OrbitIcons.Make(item.Icon,19,Color("#A8D4FF"));icon.Margin=new(0,0,14,0);row.Children.Add(icon);
   var arrow=OrbitIcons.Make("ChevronRight",16,Color("#9C8BB3"));C.DockPanel.SetDock(arrow,C.Dock.Right);row.Children.Add(arrow);
   var text=new C.StackPanel();row.Children.Add(text);
   text.Children.Add(new C.TextBlock{Text=item.Name,Foreground=Color("#F1F6FF"),FontWeight=W.FontWeights.SemiBold,FontSize=14});
   text.Children.Add(new C.TextBlock{Text=item.Hint,Foreground=Color("#BCCDE6"),FontSize=12,Margin=new(0,2,0,0)});
   var b=new C.Button{Height=58,Content=row,Style=(W.Style)root.FindResource("choice")};
   W.Automation.AutomationProperties.SetName(b,item.Name);
   b.Click+=(_,_)=>{selected=i;Render();};
   list.Children.Add(b);choices.Add(b);
  }
  nic.SelectionChanged+=(_,_)=>{if(!reading)Render();};
  Button("quick").Click+=async(_,_)=>await QuickRepair();
  Button("diagnose").Click+=(_,_)=>diagnose();
  Button("reload").Click+=async(_,_)=>await Refresh();
  Button("go").Click+=async(_,_)=>await Execute();
  Button("go").IsEnabled=false;
  Loaded+=async(_,_)=>await Refresh();
 }
 public void FromDiagnosis(string name,bool focusProxy){
  if(Working)return;
  requested=name;selected=focusProxy?Array.FindIndex(Items,x=>x.Kind==null):0;
 }
 void Status(string title,string body,bool? success=null,DateTime? time=null){
  Label("stamp").Text=title+"   ·   "+(time??DateTime.Now).ToString("HH:mm:ss");
  Label("stamp").Foreground=Color(success==null?"#A8D4FF":success==true?"#8EF0D0":"#FFADC4");
  Label("message").Text=body;
 }
 void Lock(bool locked){
  foreach(var b in choices)b.IsEnabled=!locked;
  Button("quick").IsEnabled=nic.IsEnabled=Button("reload").IsEnabled=Button("diagnose").IsEnabled=!locked;
  if(locked)Button("go").IsEnabled=false;
 }
 async Task Refresh(){
  if(reading||Working)return;
  reading=true;Lock(true);
  var last=nic.SelectedItem as RepairTarget;
  Status("正在核对配置","仅读取本地网卡和系统代理。");
  try{
   var state=await Task.Run(()=>{
    RepairTarget[] targets=null;ProxyState p=null;
    try{targets=NetworkRepair.Targets();}catch{}
    try{p=system.Read();}catch{}
    return (targets,p,safe:NetworkRepair.CanResetTcpIp());
   });
   var all=state.targets??[];
   proxy=state.p;undo=care.HasBackup;canReset=state.safe;
   nic.ItemsSource=all;
   nic.SelectedItem=requested!=null?all.FirstOrDefault(x=>x.Name==requested):
    last!=null?all.FirstOrDefault(x=>x.Id==last.Id):all.FirstOrDefault();
   requested=null;
   if(lastAction is { } lastResult)Status("上次操作   ·   "+lastResult.caption,lastResult.result.Message,lastResult.result.Success,lastResult.time);
   else if(state.targets==null||proxy==null)Status("部分配置不可用","请刷新配置后重试。无法核实的操作已停用。",false);
   else Status("已读取本机配置","未更改网络设置。需要测试连通性时，请在网络急救箱里点击「联网复测」。");
  }finally{reading=false;Lock(false);Render();}
 }

 void Render(){
  var item=Items[selected];var type=item.Kind;
  bool high=type is Winsock or TcpIp,adapter=type is RenewDhcp or RestartNic;
  var target=nic.SelectedItem as RepairTarget;
  foreach(var b in choices)b.Background=b==choices[selected]?Color("#258ECBFF"):M.Brushes.Transparent;
  Label("title").Text=item.Name;Label("why").Text=item.Why;
  Label("scope").Text=item.Scope;
  nic.Visibility=adapter?W.Visibility.Visible:W.Visibility.Collapsed;
  nic.ToolTip=target?.Name;
  string impact=item.Impact,caution=item.Caution,action=item.Name;
  blocked=null;
  if(adapter){
   if(target==null)blocked="请选择要修复的网卡。若列表为空，请检查驱动或重新连接设备。";
   else{
    Label("scope").Text=item.Scope+"   ·   "+(target.Active?"已连接":"未连接")+(target.Dhcp?"   ·   DHCP":"");
    if(type==RenewDhcp&&(!target.Dhcp||!target.Active))blocked="仅支持已连接且启用 DHCP 的网卡。请选择其他网卡。";
    if(type==RestartNic&&!target.Physical)blocked="仅允许重启实体网卡，虚拟网卡和隧道连接不支持此操作。";
   }
  }
  if(type==TcpIp&&!canReset)blocked="检测到手动 IP、手动 DNS 或无法核实配置，已停用此项以保留原设置。";
  if(type==null){
   impact=ProxyDescription(out action,out blocked);
   caution="切换代理可能中断连接。关闭后应用可能直接联网，对外显示真实网络地址。";
  }
  string risk=high?"需重启电脑":type==FlushDns?"保持连接":type==RestartNic?"短暂断网":"可能断网";
  bool normal=type==null&&!undo&&proxy!=null&&(!proxy.Manual||proxy.Listening==true)&&!proxy.Pac&&!proxy.Managed;
  Label("risk").Text=normal?"无需修复":blocked!=null?"当前不可用":risk;
  Label("risk").Foreground=Color(high?"#FFADC4":type==FlushDns||normal?"#8EF0D0":"#FFDAA8");
  At<C.Border>("riskBox").Background=Color(high?"#29FFB3BD":type==FlushDns||normal?"#258ECBFF":"#26FFD4A0");
  Label("impact").Text=impact;
  Label("attention").Foreground=Color(normal?"#8EF0D0":blocked!=null||high?"#FFADC4":"#BCCDE6");
  Label("attention").Text=blocked??caution;
  Label("prompt").Text=blocked!=null?"可在「网络急救箱」中查看诊断结果。":
   type==null?"执行前会再次核对代理地址和开关。":"点击后需确认。Windows 可能请求管理员权限。";
  var go=Button("go");
  go.Content=Working?"正在执行…":action+"…";
  go.Background=go.BorderBrush=Color(blocked!=null?"#8B809E":high?"#A24A42":"#268ECBFF");
  go.IsEnabled=!reading&&!Working&&blocked==null;
 }
 string ProxyDescription(out string action,out string reason){
  action=undo?"还原手动代理":"关闭失效代理";reason=null;
  if(undo){
   try{
    var point=care.Backup();
    if(proxy==null||!point.Matches(proxy)||proxy.Flags!=point.Before&&proxy.Flags!=point.After)
     throw new IOException();
    if(proxy.Flags==point.Before){action="清除已恢复的还原点";return "原代理开关已经恢复。本次只清除已使用的还原点。";}
    return "恢复手动代理 "+proxy.Server+"。若代理程序未启动，部分应用会无法上网。还原后清除本次还原点。";
   }catch{reason="还原点不可用或代理配置已变化，为避免覆盖新设置，已停止还原。";return "已保留原代理还原点。";}
  }
  if(proxy?.Eligible==true)return "本机端口 "+proxy.Server+" 无程序监听。先保存还原点，再关闭手动代理，保留地址及自动检测设置。";
  reason=proxy==null?"未能读取代理设置，请刷新后重试。":
   proxy.Managed||proxy.Pac?"当前代理受策略或配置脚本控制，请在系统设置中核对。":
   !proxy.Manual?"手动代理已关闭，无需修复。":proxy.Listening==true?"本机代理端口正在监听，无需关闭。":"当前配置无法确认是失效的本机代理。";
  return "仅在手动代理指向本机且端口无人监听时允许关闭。不会接管远程代理或自动配置脚本。";
 }
 internal static async Task<(string[],bool)> Routine(RepairTarget card,Func<RepairKind,string,Task<RepairResult>> run,Action fixProxy,Action<string> progress){
  var notes=new List<string>();bool success=true;
  async Task Step(string label,RepairKind kind,string id,bool allowed){
   progress(label);
   if(!allowed){notes.Add(label+" · 跳过（没有适用的网卡）");return;}
   try{
    var result=await run(kind,id);
    success &= result.Success;notes.Add(label+" · "+result.Message);
   }catch{success=false;notes.Add(label+" · 执行未完成，请手动核对。");}
  }
  await Step("清除 DNS 缓存",FlushDns,null,true);
  bool active=card is {Active:true,Physical:true};
  await Step("重新获取 IP",RenewDhcp,card?.Id,active&&card.Dhcp);
  await Step("重启网卡",RestartNic,card?.Id,active);
  progress("检查本机代理");
  if(fixProxy==null)notes.Add("本机代理 · 未发现可安全关闭的失效代理，保留原设置。");
  else try{fixProxy();notes.Add("本机代理 · 已关闭失效代理并保存还原点。");}
  catch{success=false;notes.Add("本机代理 · 未完成，请检查代理配置和还原点。");}
  return (notes.ToArray(),success);
 }
 async Task QuickRepair(){
  if(Working||reading)return;
  var selectedCard=nic.SelectedItem as RepairTarget;
  Working=true;Lock(true);
  try{
   Status("一键修复","检查常规项目…");
   var cards=await Task.Run(NetworkRepair.Targets);
   var active=cards.Where(x=>x.Active&&x.Physical).ToArray();
   var card=active.FirstOrDefault(x=>x.Id==selectedCard?.Id)??(active.Length==1?active[0]:null);
   ProxyState before=null;
   try{before=await Task.Run(system.Read);}catch{}
   bool fix=before?.Eligible==true&&!care.HasBackup;
   string adapter=card==null?"未确定已连接的物理网卡，跳过续租和重启。可在「重启网卡」中选择后重试。":
    $"网卡「{card.Name}」："+(card.Dhcp?"重新获取 IP，再重启网卡。":"跳过 DHCP 续租，重启网卡。")+"将短暂断网，可能中断下载和远程连接。";
   string scope="仅执行常规修复，不重置 Winsock 或 TCP/IP。\n\n① 清除 DNS 缓存。\n②③ "+adapter+
    "\n④ "+(fix?"关闭已失效的本机手动代理并保存还原点，应用可能改为直接联网。":"检查本机代理，保留当前配置。")+
    "\n\n请先保存工作，远程连接时请勿执行。Windows 可能请求管理员权限。继续吗？";
   if(W.MessageBox.Show(W.Window.GetWindow(this),scope,"一键修复 · 仅常规",W.MessageBoxButton.YesNo,W.MessageBoxImage.Warning,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
   var (results,ok)=await Routine(card,NetworkRepair.RunAsync,fix?()=>care.Apply(before):null,s=>Status("仅常规修复",s+"…"));
   lastAction=("一键修复",new(ok,ok?"常规流程已结束，请返回诊断复测。":"部分项目未完成。请按逐项结果处理，网络重新连接后返回诊断复测。"),DateTime.Now);
   W.MessageBox.Show(string.Join("\n\n",results)+"\n\n未执行高级重置。请等待网络重新连接后返回诊断复测。","常规修复结果",W.MessageBoxButton.OK,W.MessageBoxImage.Information);
  }catch{lastAction=("一键修复",new(false,"未能核实配置或执行结果，请返回诊断复测。"),DateTime.Now);}
  finally{Working=false;await Refresh();}
 }
 async Task Execute(){
  if(Working||reading||blocked!=null||!Button("go").IsEnabled)return;
  var item=Items[selected];var kind=item.Kind;
  var nicTarget=kind is RenewDhcp or RestartNic?nic.SelectedItem as RepairTarget:null;
  var name=Button("go").Content.ToString().TrimEnd('…');
  var scope=nicTarget!=null?"仅对网卡「"+nicTarget.Name+"」执行":item.Scope;
  var msg=scope+"\n\n"+Label("impact").Text+"\n\n"+Label("attention").Text+"\n\n确认"+name+"吗？";
  if(W.MessageBox.Show(W.Window.GetWindow(this),msg,"网络修复  ·  "+name,W.MessageBoxButton.YesNo,
    kind==FlushDns?W.MessageBoxImage.Question:W.MessageBoxImage.Warning,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
  Working=true;Lock(true);Render();Status(name,"正在等待 Windows 返回结果，请稍候。");
  RepairResult result;
  try{
   if(kind.HasValue)result=await NetworkRepair.RunAsync(kind.Value,nicTarget?.Id);
   else{
    if(undo)care.Undo(proxy);else care.Apply(proxy);
    result=new(true,undo?"已核对原开关并清除还原点。":"已关闭失效代理并保存还原点，可在这里还原。");
   }
  }catch{result=new(false,"无法确认操作结果，请核对当前网络设置后再试。");}
  finally{Working=false;}
  lastAction=(name+(nicTarget!=null?"  ·  "+nicTarget.Name:""),result,DateTime.Now);
  await Refresh();
 }
}
