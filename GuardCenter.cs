using C=System.Windows.Controls;
using W=System.Windows;
using M=System.Windows.Media;
record ProtectionReadout(string Firewall,string Av,string Components);
sealed class GuardCenter:C.StackPanel{
 readonly C.StackPanel overview=new();
 readonly C.ContentControl host=new(){Height=555,VerticalContentAlignment=W.VerticalAlignment.Top};
 readonly C.TextBlock heading=Easy.Text("防护概览",24,true);

 readonly GuardPage options;
 readonly Guardian live;
 readonly C.TextBlock title=Easy.Text("",19,true),state=Easy.Text("",13),stats=Easy.Text("",13);
 readonly C.TextBlock firewall=Easy.Text("检查中…"),providers=Easy.Text("检查中…"),engine=Easy.Text("检查中…");
 readonly C.StackPanel timeline=new();
 readonly W.Threading.DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(2)};
 string last;
 bool checking;
 public Action<string> Go;
 public Action<string[]> Rescan;
 public GuardCenter(GuardPage guard){
  MaxWidth=870;VerticalAlignment=W.VerticalAlignment.Center;
  live=Receive.Live??new Guardian();options=guard;
  var cap=Easy.Row();Easy.Banner(cap,heading,63);cap.Children.Add(heading);cap.Margin=new(0,0,0,9);Children.Add(cap);Children.Add(host);
  var banner=new C.StackPanel();banner.Children.Add(title);state.Margin=new(0,6,0,0);banner.Children.Add(state);
  stats.Margin=new(0,6,0,0);banner.Children.Add(stats);
  var actions=Easy.Row();actions.Margin=new(0,10,0,0);
  actions.Children.Add(Easy.Button("设置守护目录",()=>Go?.Invoke("guard-settings")));
  actions.Children.Add(Easy.Button("补扫接收目录",()=>{
   var paths=live.Paths;
   if(paths.Length==0){W.MessageBox.Show("还没选择过接收目录。请选择需要检查的位置。");Go?.Invoke("guard-settings");return;}
   var owner=W.Window.GetWindow(this);
   var window=new W.Window{Owner=owner,Title="选择要补扫的位置",Width=560,SizeToContent=W.SizeToContent.Height,WindowStartupLocation=W.WindowStartupLocation.CenterOwner,FontFamily=new("Microsoft YaHei UI"),FontSize=14};
   var panel=new C.StackPanel{Margin=new(18)};window.Content=panel;
   panel.Children.Add(Easy.Text("只检查选中目录的现有文件，不会自动处置。",14,true));
   var rows=new C.StackPanel{Margin=new(0,12,0,12)};
   panel.Children.Add(new C.ScrollViewer{Content=rows,MaxHeight=280,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto});
   foreach(string path in paths){
    var box=new C.CheckBox{Content=path,ToolTip=path,IsChecked=live.Settings.Enabled,Margin=new(0,5,0,5)};
    rows.Children.Add(box);
   }
   string[] selected=[];
   panel.Children.Add(Easy.Button("开始补扫",()=>{
    selected=rows.Children.OfType<C.CheckBox>().Where(x=>x.IsChecked==true).Select(x=>(string)x.Content).ToArray();
    if(selected.Length==0){W.MessageBox.Show("请先勾选目录。");return;}
    window.DialogResult=true;
   }));
   if(window.ShowDialog()==true)Rescan?.Invoke(selected);
  }));
  actions.Children.Add(Easy.Button("查看待处理",()=>{if(live.Pending.IsEmpty)W.MessageBox.Show("当前没有待处理提醒。");else GuardPage.Chat?.Invoke();}));
  actions.Children.Add(Easy.Button("刷新状态",()=>Refresh()));
  banner.Children.Add(actions);
  var hero=Easy.Card(banner);hero.Background=SectorArt.Header();title.Foreground=state.Foreground=stats.Foreground=M.Brushes.White;hero.Padding=new(20,15,20,15);hero.Margin=new(0,9,6,8);overview.Children.Add(hero);
  void Row(string caption,C.TextBlock value){
   var row=Easy.Row();var key=Easy.Text(caption,14,true);key.Width=170;value.Width=516;row.Children.Add(key);row.Children.Add(value);overview.Children.Add(Easy.Card(row));
  }
  Row("Windows 防火墙",firewall);Row("已登记的杀毒软件",providers);Row("本地文件检查",engine);
  var mode=new C.CheckBox{Content=GentleMode.Label,Width=154,FontWeight=W.FontWeights.SemiBold,ToolTip=GentleMode.Hint};
  var lineMode=Easy.Row();lineMode.Children.Add(mode);
  var guide=Easy.Text("减少重复弹窗，保留微软关键警报。悬停查看取舍。",13,false,"#BCCDE6");guide.Margin=new(18,0,0,0);guide.ToolTip=GentleMode.Hint;lineMode.Children.Add(guide);
  C.ToolTipService.SetShowDuration(mode,24000);C.ToolTipService.SetShowDuration(guide,24000);
  var boxMode=Easy.Card(lineMode);boxMode.Padding=new(13,0,8,0);overview.Children.Add(boxMode);
  void SyncMode(){mode.IsChecked=GentleMode.Active;mode.IsEnabled=!GentleMode.Busy;
   guide.Text=GentleMode.Active?"本次运行已开启  ·  微软保留关键警报，退出时恢复。":"减少重复弹窗，保留微软关键警报。悬停查看取舍。";}
  mode.Click+=(_,_)=>{SyncMode();GentleMode.Toggle();};
  overview.Loaded+=(_,_)=>{GentleMode.Changed+=SyncMode;SyncMode();};
  overview.Unloaded+=(_,_)=>GentleMode.Changed-=SyncMode;SyncMode();
  var note=Easy.Text("登记信息不能证明软件正在保护。系统防火墙仍由 Windows 执行。",13);
  note.Margin=new(4,4,0,10);overview.Children.Add(note);
  var header=Easy.Row();var label=Easy.Text("守护记录   ·   最近 7 天，最多 100 条",15,true);label.Width=586;header.Children.Add(label);
  header.Children.Add(Easy.Button("清空记录",()=>{
   if(W.MessageBox.Show("仅清空本页记录，待处理提醒和隔离文件会保留。","清空记录",W.MessageBoxButton.YesNo,W.MessageBoxImage.Question,W.MessageBoxResult.No)==W.MessageBoxResult.Yes){live.ClearEvents();last=null;Update();}
  }));
  overview.Children.Add(header);
  overview.Children.Add(new C.ScrollViewer{Content=timeline,Height=134,Margin=new(0,6,0,0),VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto});
  timer.Tick+=(_,_)=>Update();overview.Loaded+=(_,_)=>{timer.Start();Refresh();};overview.Unloaded+=(_,_)=>timer.Stop();
  Select(false);
 }
 static void Put(C.TextBlock t,string s){t.ToolTip=t.Text=s;}
 public void Select(bool settings,bool modelOnly=false){
  ((C.Panel)heading.Parent).Visibility=settings?W.Visibility.Visible:W.Visibility.Collapsed;
  heading.Text=modelOnly?"AI 设置":settings?"接收守护":"防护概览";
  if(settings)options.Display(modelOnly);
  host.Content=settings?options:overview;host.Height=double.NaN;Easy.Reveal(host,45);
  Update();
 }
 void Update(){
  Put(title,!live.Settings.Enabled?"接收守护已暂停":live.Online?"接收守护已连接":"接收守护未连接");
  Put(state,live.Settings.Enabled?live.State:"开启后会检查新收到的文件。已保存的提醒仍可查看。");
  Put(stats,$"已选目录  {live.Paths.Length}      本次检查  {live.Checked}      异常  {live.Errors}      待处理  {live.Pending.Count}");
  var events=live.Events();var key=events.Length+" "+events.FirstOrDefault()?.At.Ticks;
  if(key==last)return;last=key;timeline.Children.Clear();
  if(events.Length==0)timeline.Children.Add(Easy.Card(Easy.Text("暂无记录。这里只记录守护状态和提醒类型，不写入文件名或路径。",13)));
  foreach(var ev in events){
   var row=Easy.Row();var stamp=Easy.Text(ev.At.ToLocalTime().ToString("MM-dd  HH:mm:ss"),13,false,"#BCCDE6");stamp.Width=150;row.Children.Add(stamp);row.Children.Add(Easy.Text(ev.Message,13));timeline.Children.Add(Easy.Card(row));
  }
 }
 public static ProtectionReadout Read(){
  string fw="无法读取防火墙配置",av="无法读取安全中心",kit=EngineKit.Installed?"本地扫描已关闭":"尚未安装扫描组件";
  try{
   dynamic p=Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg.FwPolicy2",true));
   string Flag(int n)=>p.FirewallEnabled[n]?"开启":"关闭";
   fw=$"专用  {Flag(2)}       公用  {Flag(4)}       域网络  {Flag(1)}";
  }catch{}
  try{
   dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator",true));
   dynamic svc=locator.ConnectServer(".",@"root\SecurityCenter2");
   var names=new List<string>();foreach(dynamic item in svc.ExecQuery("SELECT displayName FROM AntiVirusProduct"))names.Add((string)item.Properties_.Item("displayName").Value);
   av=names.Count>0?string.Join("   ·   ",names.Distinct()):"未读取到登记项";
  }catch{
   try{
    var psi=new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe")){
     UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,StandardOutputEncoding=System.Text.Encoding.UTF8,
     ArgumentList={"-NoProfile","-NonInteractive","-Command",@"[Console]::OutputEncoding=[Text.Encoding]::UTF8; Get-CimInstance -Namespace root/SecurityCenter2 -ClassName AntiVirusProduct -ErrorAction Stop | Select-Object -ExpandProperty displayName"}
    };
    using var process=System.Diagnostics.Process.Start(psi);
    var output=process.StandardOutput.ReadToEndAsync();
    if(!process.WaitForExit(8000))process.Kill();
    else if(process.ExitCode==0)av=string.Join("   ·   ",output.GetAwaiter().GetResult().Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries).Distinct());
   }catch{}
  }
  try{if(EngineKit.Ready){Shield.CheckEngine();kit="引擎与规则校验通过   ·   ReversingLabs · e0a0be54";}}catch{kit="组件校验失败，需重新核对安装文件";}
  string state="未读到";
  try{
   dynamic locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator",true));
   dynamic svc=locator.ConnectServer(".",@"root\Microsoft\Windows\Defender");
   foreach(dynamic item in svc.ExecQuery("SELECT RealTimeProtectionEnabled FROM MSFT_MpComputerStatus"))state=(bool)item.Properties_.Item("RealTimeProtectionEnabled").Value?"开启":"关闭";
  }catch{}
  return new(fw,av+"    ·    Defender 实时防护 "+state,kit);
 }
 public void Apply(ProtectionReadout data){Put(firewall,data.Firewall);Put(providers,data.Av);Put(engine,data.Components);}
 async void Refresh(){
  Update();if(checking)return;checking=true;
  try{Apply(await Task.Run(Read));}finally{checking=false;}
 }
}
