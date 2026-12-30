using W=System.Windows;
using U=System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Media;
sealed partial class Nest:W.Window{
 const string Ui="""
<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Background="Transparent" TextElement.FontSize="15" TextElement.Foreground="#F1F6FF">
<Grid.Resources>
 <Style TargetType="TextBox">
  <Setter Property="Foreground" Value="#F1F6FF"/><Setter Property="Background" Value="#BF16233C"/>
  <Setter Property="BorderBrush" Value="#477F9FCA"/><Setter Property="CaretBrush" Value="White"/>
 </Style>
 <Style TargetType="UserControl"><Setter Property="Foreground" Value="#F1F6FF"/></Style>
 <Style TargetType="ScrollBar">
  <Style.Triggers><Trigger Property="Orientation" Value="Vertical">
   <Setter Property="Width" Value="9"/><Setter Property="Template"><Setter.Value>
   <ControlTemplate TargetType="ScrollBar">
    <Track x:Name="PART_Track" Orientation="Vertical" IsDirectionReversed="True">
     <Track.DecreaseRepeatButton><RepeatButton Opacity="0" Command="ScrollBar.PageUpCommand"/></Track.DecreaseRepeatButton>
     <Track.IncreaseRepeatButton><RepeatButton Opacity="0" Command="ScrollBar.PageDownCommand"/></Track.IncreaseRepeatButton>
     <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType="Thumb">
      <Border Background="#609ED7FF" CornerRadius="3" Margin="2,0"/>
     </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
    </Track>
   </ControlTemplate></Setter.Value></Setter>
  </Trigger></Style.Triggers>
 </Style>
 <Style TargetType="ListBox">
  <Setter Property="Background" Value="#BD172841"/><Setter Property="Foreground" Value="#F1F6FF"/>
  <Setter Property="BorderBrush" Value="#36B5D8FF"/>
 </Style>
 <Style TargetType="CheckBox">
  <Setter Property="Foreground" Value="#F1F6FF"/>
  <Setter Property="Cursor" Value="Hand"/><Setter Property="Height" Value="37"/>
  <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="CheckBox">
   <Grid Background="Transparent">
    <ContentPresenter VerticalAlignment="Center"/>
    <Border x:Name="track" Background="#536581" CornerRadius="11" HorizontalAlignment="Right" Width="39" Height="22">
     <Ellipse x:Name="knob" Width="16" Height="16" Fill="White" HorizontalAlignment="Left" Margin="3"><Ellipse.RenderTransform><TranslateTransform/></Ellipse.RenderTransform></Ellipse></Border>
   </Grid>
   <ControlTemplate.Triggers><Trigger Property="IsChecked" Value="True"><Setter TargetName="track" Property="Background" Value="#517EAE"/><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName="knob" Storyboard.TargetProperty="(UIElement.RenderTransform).(TranslateTransform.X)" To="17" Duration="0:0:0.16" DecelerationRatio="1"/></Storyboard></BeginStoryboard></Trigger.EnterActions>
    <Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName="knob" Storyboard.TargetProperty="(UIElement.RenderTransform).(TranslateTransform.X)" To="0" Duration="0:0:0.16" DecelerationRatio="1"/></Storyboard></BeginStoryboard></Trigger.ExitActions></Trigger>
    <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="track" Property="BorderBrush" Value="#C6B8FF"/><Setter TargetName="track" Property="BorderThickness" Value="1"/></Trigger>
    <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".45"/></Trigger></ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style x:Key="sub" TargetType="TextBlock"><Setter Property="Foreground" Value="#BCCDE6"/><Setter Property="FontSize" Value="14"/><Setter Property="TextWrapping" Value="Wrap"/></Style>
 <Style x:Key="label" TargetType="TextBlock"><Setter Property="FontWeight" Value="SemiBold"/><Setter Property="Margin" Value="0,14,0,8"/></Style>
</Grid.Resources>
<Grid x:Name="rail" Visibility="Collapsed"/>
<Grid x:Name="pageBody" Margin="0,6,12,14"><Border x:Name="aurora" BorderThickness="1" BorderBrush="#2ADCEBFF" CornerRadius="23">
 <Border.Background><LinearGradientBrush StartPoint="0,0" EndPoint=".22,1">
 <GradientStop Color="#65152344" Offset="0"/><GradientStop Color="#50111C36" Offset=".32"/><GradientStop Color="#660E1831" Offset=".86"/><GradientStop Color="#66362B54" Offset="1"/>
 </LinearGradientBrush></Border.Background></Border>
<Canvas IsHitTestVisible="False" ClipToBounds="True">
 <Ellipse Width="820" Height="185" Canvas.Top="-132" Canvas.Left="134" Stroke="#25B5DEFF" StrokeThickness="1.3"/>
 <Ellipse Width="940" Height="229" Canvas.Top="-165" Canvas.Left="92" Stroke="#19B5DEFF"/>
 <Path Fill="White" Data="M331 33 Q332 44 342 45 Q332 46 331 57 Q330 46 320 45 Q330 44 331 33"/>
 <Path Stroke="#13B5DEFF" Data="M-10 598 Q420 737 1040 522 M-10 605 Q480 726 1010 548"/>
</Canvas>
<ContentControl x:Name="host" Background="Transparent" HorizontalContentAlignment="Center" VerticalContentAlignment="Center"/>
<Grid x:Name="settings" MaxWidth="804" MaxHeight="626" Margin="38,21,38,21">
 <Grid.RowDefinitions><RowDefinition/><RowDefinition Height="Auto"/></Grid.RowDefinitions>
 <StackPanel x:Name="page">
  <Border Background="Transparent" Height="88" CornerRadius="17" Margin="0,0,0,8">
   <Grid>
    <Image x:Name="profileSky" Stretch="UniformToFill" Margin="6" Opacity=".08"/>
    <StackPanel VerticalAlignment="Center" Margin="26,0,130,0">
     <TextBlock Text="陪伴设置" Foreground="White" FontSize="23" FontWeight="Bold"/>
     <TextBlock x:Name="profileText" Foreground="#D9E1FF" FontSize="14" Margin="0,7,0,0" TextTrimming="CharacterEllipsis"/>
    </StackPanel>
    <Image x:Name="profilePet" Height="84" Width="115" HorizontalAlignment="Right" Margin="0,0,35,0"/>
   </Grid>
  </Border>
  <TextBlock Text="陪伴性格" Style="{StaticResource label}"/><UniformGrid x:Name="traits" Columns="3" Height="38"/>
  <TextBlock x:Name="hint" Style="{StaticResource sub}" Margin="0,8,0,1"/>
  <TextBlock Text="桌宠大小  ·  像素" Style="{StaticResource label}"/><UniformGrid x:Name="sizes" Columns="5" Height="36"/>
  <TextBlock Text="空闲多久后打盹" Style="{StaticResource label}"/><UniformGrid x:Name="times" Columns="5" Height="36"/>
  <Border Margin="0,11,0,4" CornerRadius="15" Padding="18,4" Background="#08DEEDFF"><StackPanel>
  <CheckBox x:Name="login" Content="开机自启动　·　登录 Windows 后启动桌宠和托盘" ToolTip="仅当前用户，保存后生效。不会自动打开管家主窗口。"/>
  <CheckBox x:Name="musicOnOpen" Content="打开管家时播放背景音乐" ToolTip="关闭后默认静音，动态壁纸仍会播放。失焦或最小化自动暂停。"/>
  <CheckBox x:Name="onTop" Content="显示在其他窗口上方"/>
  <CheckBox x:Name="hide" Content="游戏或视频全屏时隐藏"/>
  <CheckBox x:Name="anchor" Content="记住上次拖放的位置"/></StackPanel></Border>
 </StackPanel>
 <StackPanel x:Name="other" Visibility="Collapsed">
  <Border x:Name="actionBanner" Height="78" Padding="20,0"><TextBlock Text="自主动作" FontSize="23" FontWeight="Bold" Foreground="White" VerticalAlignment="Center"/></Border>
  <TextBlock x:Name="explain" Margin="0,8,0,9" Style="{StaticResource sub}"/>
  <CheckBox x:Name="wander" Content="允许龙龙自己找点事做" FontWeight="SemiBold" Margin="18,0"/>
  <CheckBox x:Name="petDialogue" Content="显示角色的动作台词" Margin="18,0" Visibility="Collapsed"/>
  <TextBlock Text="可随机播放的动作" Style="{StaticResource label}"/>
  <Border Background="#08DEEDFF" Padding="18,10" CornerRadius="16" Margin="0,6,0,0"><ScrollViewer MaxHeight="240" VerticalScrollBarVisibility="Auto"><StackPanel x:Name="options"/></ScrollViewer></Border>
  <TextBlock Margin="0,11,0,0" Style="{StaticResource sub}" Text="关闭后仍可右键点播。睡眠和摸头单独保留。"/>
 </StackPanel>
 <Grid Grid.Row="1"><StackPanel>
  <TextBlock x:Name="status" FontSize="14" Foreground="#A8D4FF" Margin="0,0,0,8" TextWrapping="Wrap"/>
  <DockPanel LastChildFill="False">
   <Button x:Name="restore" Content="恢复默认" DockPanel.Dock="Left"/>
   <Button x:Name="done" Content="保存并返回" Background="#1F8ECBFF" BorderBrush="#73B2DCFF" Foreground="White" Padding="19,8" DockPanel.Dock="Right"/>
   <Button x:Name="cancel" Content="取消" DockPanel.Dock="Right" Margin="0,0,9,0"/>
  </DockPanel>
 </StackPanel></Grid>
</Grid></Grid></Grid>
""";
 W.FrameworkElement root;
 Preferences draft;
 readonly Func<Preferences,bool> commit;
 T At<T>(string id)where T:W.FrameworkElement=>(T)root.FindName(id);
 static SolidColorBrush Brush(string hex)=>(SolidColorBrush)new BrushConverter().ConvertFromString(hex);
 static void Mark(U.Button b,bool yes){
  b.Background=Brush(yes?"#258ECBFF":"#19DEEDFF");b.Foreground=Brush(yes?"#A8D4FF":"#BCCDE6");b.BorderBrush=Brush(yes?"#7D8DE7":"#26C6DFFF");
  b.FontWeight=yes?W.FontWeights.Bold:W.FontWeights.Normal;
 }
 public Nest(Preferences config,Func<Preferences,bool> apply, Func<bool,bool> logging=null){

  commit=apply;draft=config;FontFamily=new System.Windows.Media.FontFamily("Microsoft YaHei UI");FontSize=14;
  root=(W.FrameworkElement)W.Markup.XamlReader.Parse(Ui);
  root.Width=1126;root.Height=704;
  SetupShell();
  sky.RestorePlayback(true,!config.MusicOnOpen);
  At<U.Image>("profileSky").Source=SectorArt.Survey();
  clean.ManageScan=()=>Navigate("guard-settings");
  guard.Go=id=>{if(id=="scan"){if(!EngineKit.Ready)Navigate("guard-settings");else if(clean.OpenScan([]))Navigate("clean");else W.MessageBox.Show("请等待当前扫描完成。");}else Navigate(id);};
  guard.Rescan=paths=>{if(!EngineKit.Ready)Navigate("guard-settings");else if(clean.OpenScan(paths)){Navigate("clean");Receive.Live?.Record($"已发起补扫，共 {paths.Length} 个目录");}else W.MessageBox.Show("请等待当前扫描完成。");};
  health=new Health(config.Logging,logging??(_=>true));
  filing.ReturnToFiles=()=>Navigate("files");
  filing.Restored=files.InvalidateScan;
  files.Categories=(dir,items,skipped)=>{filing.Categories(dir,items,skipped);Navigate("categories");};
  files.Vault=()=>Navigate("vault");
  wellness=new Wellness(Navigate);health.Well=()=>Navigate("well");
  health.Metrics=processes;health.Hardware=()=>Navigate("hardware");
  var proxy=new WindowsProxy();
#if MENU_FILM
  aid=new Aid(proxy,Preferences.Folder,false);
#else
  aid=new Aid(proxy,Preferences.Folder);
#endif
  BuildSamples();
  repair=new RepairPage(proxy,Preferences.Folder,()=>Navigate("aid"));
  aid.OpenRepair=(nic,proxySelected)=>{repair.FromDiagnosis(nic,proxySelected);Navigate("repair");};
  Closing+=(_,e)=>{if(Moving){e.Cancel=true;W.MessageBox.Show(savingSkin?"请等待素材导入完成。":repair.Working?"网络修复仍在执行，请等待结果后再关闭。":"文件任务执行中，请先等待完成或在文件小助手中停止。");}};
  Closed+=(_,_)=>{aid.Close();clean.Cancel();};
  files.OpenMove=()=>Navigate("move");
  market.OpenManagement=()=>Navigate("uninstall");
  permissions.OpenIncoming=()=>Navigate("inbox");permissions.OpenOutgoing=()=>Navigate("netperm");
  committed=config;
  var login=At<U.CheckBox>("login");bool initial=false;
  try{initial=LoginLaunch.Enabled;login.IsChecked=initial;}
  catch(Exception){login.IsEnabled=false;login.Content="开机自启动不可用，请检查系统权限";}
  At<U.Button>("cancel").Click+=(_,_)=>{
   draft=committed;login.IsChecked=initial;RefreshAll();At<U.TextBlock>("status").Text="";
   Navigate("home");
  };
  At<U.Button>("restore").Click+=(_,_)=>{login.IsChecked=false;draft=new(){Logging=committed.Logging,ExtraSettings=committed.ExtraSettings};RefreshAll();At<U.TextBlock>("status").Text="已选默认值，保存后生效。";};
  At<U.Button>("done").Click+=(_,_)=>{
   var status=At<U.TextBlock>("status");
   bool enabled=login.IsChecked==true,changed=login.IsEnabled&&initial!=enabled;
   try{
    if(changed)LoginLaunch.Set(enabled);
    if(commit(draft)){
     if(committed.MusicOnOpen!=draft.MusicOnOpen)sky.RestorePlayback(true,!draft.MusicOnOpen);
     committed=draft;initial=enabled;status.Text="";Navigate("home");return;
    }
    if(changed)LoginLaunch.Set(initial);
    status.Text="无法写入本地配置，请检查文件夹权限。";
   }catch(Exception){status.Text="保存未完成，请检查系统启动项权限和本地配置。";}
  };
  PreviewKeyDown+=ShellKeys;
  At<U.Border>("actionBanner").Background=SectorArt.Header();
  RefreshAll();Page(false);current=null;
 }
 public void Page(bool second)=>Navigate(second?"actions":"general");
 readonly string[] tabs={"health","procs","files","clean","guard","netperm","market","tools","aid","drivers","general","actions"};
 readonly Processes processes=new();
 readonly ToolsPage tools=new();
 readonly HardwareOverview hardware=new();
 readonly Health health;
 readonly Wellness wellness;
 readonly JournalView journal=new();
 readonly Aid aid;
 readonly RepairPage repair;
 readonly FileAssistant files=new();
 readonly Sweep clean=new(),filing=new(true);
 readonly Market market=new();
 readonly GuardCenter guard=new(new GuardPage());
 readonly Wall permissions=new();
 public bool ShowRisk(RiskHit hit){if(!clean.Import(hit))return false;Navigate("clean");return true;}
 readonly Rescue drivers=new();
 public Health ActiveHealth=>!home && At<U.ContentControl>("host").Content is Health or Processes?health:null;
 public bool Moving=>files.Busy||filing.Working||repair.Working||savingSkin;
 public void Navigate(string id){
  if(detailLayer!=null){
   if(current==id)return;
   var original=ParentPage(current);
   HideDetail();
   if(id==original)return;
  }
  if(ParentPage(id) is string parent){
   CloseFinder();
   if(current!=parent)Navigate(parent);
   if(current==parent)ShowDetail(id);
   return;
  }
  if(id=="files"&&files.Busy){id=FileIds[files.CurrentPage];ShowSurface(id);At<U.ContentControl>("host").Content=files;
   At<U.Grid>("settings").Visibility=W.Visibility.Collapsed;MarkRail(id);return;}
  if(filing.Working && id=="files"){
   ShowSurface("categories");At<U.ContentControl>("host").Content=filing;
   At<U.Grid>("settings").Visibility=W.Visibility.Collapsed;MarkRail("categories");return;
  }
  if(id=="home"){ShowSurface("home");return;}
  var destination=id;
  if(id=="inbox"){permissions.ShowInbox();id="netperm";}
  else if(id=="netperm")permissions.ShowMain();
  if(id is "vault" or "categories" or "files"){
   if(filing.Working||files.Busy&&id!="files"){W.MessageBox.Show("请先等待文件任务完成。");return;}
   if(id=="vault"){filing.ShowHeld();id="categories";}
   if(id=="files"&&!files.Busy)files.Show(0);
  }
  if(id is "guard-settings" or "model"){guard.Select(true,id=="model");id="guard";}else if(id=="guard")guard.Select(false);
  if(id is "market" or "updates" or "uninstall"){
   if(!market.OpenPage(id=="market"?0:id=="updates"?1:2)){
    if(Area(current)==5){W.MessageBox.Show("请等待当前软件任务完成。");return;}
    destination=market.CurrentRoute;
   }
   id="market";
  }
  int tool=Array.IndexOf(ToolIds,id);
  int file=Array.IndexOf(FileIds,id);
  if(id=="tools")tool=0;
  if(tool>=0)id="tools";
  if(file>=0){
   if(filing.Working||files.Busy){W.MessageBox.Show("请先等待文件任务完成。");return;}
   files.Show(file);id="files";
  }
  ShowSurface(destination);
  var host=At<U.ContentControl>("host");

  if(id=="netperm")permissions.RefreshRules();
  if(id=="actions")Easy.Reveal(At<U.StackPanel>("options"),60);

  if(id=="clean")clean.RefreshScan();
  host.Content=id switch{"categories"=>filing,"files"=>files,"well"=>wellness,"market"=>market,"guard"=>guard,"netperm"=>permissions,"clean"=>clean,"tools"=>tools,"procs"=>processes,"health"=>health,"aid"=>aid,"drivers"=>drivers,_=>null};
  if(id=="categories")id="files";
  if(id=="well"){wellness.Refresh();id="health";}
  if(tool>=0)tools.OpenPage(tool);
  if(id=="procs")processes.Draw();
  At<U.Grid>("settings").Visibility=host.Content==null?W.Visibility.Visible:W.Visibility.Collapsed;
  MarkRail(destination);
  if(id=="general"){
   var person=savedSkins?.Current??new CompanionSkin();
   try{At<U.Image>("profilePet").Source=SkinBook.Portrait(person.Avatar,240);}catch{At<U.Image>("profilePet").Source=null;}
   At<U.TextBlock>("profileText").Text=person.Name+"   ·   "+person.Signature(0,DateTime.Now.Hour);
  }
  bool second=id=="actions";
  At<U.StackPanel>("page").Visibility=second?W.Visibility.Collapsed:W.Visibility.Visible;
  At<U.StackPanel>("other").Visibility=!second?W.Visibility.Collapsed:W.Visibility.Visible;

 }
 void Group(string id,string[] labels,int selected,Action<int> act){
  var panel=At<U.Panel>(id);panel.Children.Clear();
  for(int j=0;j<labels.Length;j++){
   int i=j;var b=new U.Button{Content=labels[i],Margin=new W.Thickness(0,0,5,0),Padding=new W.Thickness(2),FontSize=13};
   Mark(b,i==selected);panel.Children.Add(b);
   b.Click+=(_,_)=>{act(i);foreach(U.Button button in panel.Children)Mark(button,button==b);Describe();};
  }
 }
 Preferences committed;
 internal void SyncWalkOptions(string path,bool follow,bool walking){
  committed=committed.Follow(path,follow).SetClip(path,"walk",walking);
  draft=draft.Follow(path,follow).SetClip(path,"walk",walking);
  Describe();
 }
 void Describe(){
  At<U.TextBlock>("hint").Text=new[]{"喜欢留在原地，偶尔读书、伸个懒腰。","喜欢走走停停，偶尔飞一圈或探头。","鼠标停下来时，偶尔飞到旁边陪你。"}[draft.Trait];
  mood.Text=Adventure.Traits[draft.Trait]+"   /   "+draft.Width+" px";
  var active=savedSkins?.Current??new CompanionSkin();
  At<U.TextBlock>("explain").Text=active.Name+"  ·  "+Adventure.Traits[draft.Trait]+"，可选以下随机动作。";
  var panel=At<U.StackPanel>("options");panel.Children.Clear();panel.IsEnabled=draft.Wander;
  At<U.CheckBox>("wander").Content="允许"+active.Name+"自己找点事做";
  At<U.CheckBox>("petDialogue").Visibility=W.Visibility.Collapsed;
  if(active.Style=="frames"){
   At<U.TextBlock>("hint").Text=new[]{"偏爱原地互动，偶尔走动。","更常走动和探头。","偏爱比心、害羞和靠近你。"}[draft.Trait];
   try{
    var routine=new PetArchive(active.Avatar,true).Routine;
    if(routine==null)return;
    if(routine.Speaks)At<U.CheckBox>("petDialogue").Visibility=W.Visibility.Visible;
    if(routine.Weights.ContainsKey("walk")){
     var follow=new U.CheckBox{Content="黏人跟随鼠标",Height=38,IsChecked=draft.Follows(active.Avatar)};
     follow.Click+=(_,_)=>draft=draft.Follow(active.Avatar,follow.IsChecked==true);
     panel.Children.Add(follow);
    }
    foreach(var (key,label) in routine.Names){
     var box=new U.CheckBox{Content=label,ToolTip=key,Height=38,IsChecked=!draft.MutedClips(active.Avatar).Contains(key,StringComparer.OrdinalIgnoreCase)};
     box.Click+=(_,_)=>draft=draft.SetClip(active.Avatar,key,box.IsChecked==true);
     panel.Children.Add(box);
    }
   }catch(Exception){At<U.TextBlock>("explain").Text="无法读取角色包，请重新导入。";return;}
  }else foreach(Act mode in Enum.GetValues<Act>().Where(m=>Adventure.Available(draft.Trait,m)&&(active.AvailableActions&(1<<(int)m))!=0)){
   int flag=1<<(int)mode;var box=new U.CheckBox{Content=active.ActionNames[(int)mode],IsChecked=(draft.Actions&flag)!=0,Height=40};
   box.Click+=(_,_)=>draft=draft with{Actions=box.IsChecked==true?draft.Actions|flag:draft.Actions&~flag};panel.Children.Add(box);
  }
  if(panel.IsLoaded)Easy.Reveal(panel);
  if(panel.Children.Count==0)At<U.TextBlock>("explain").Text=active.IsImage?"单张图片只支持轻互动。导入动作包可以解锁更多动作。":"这个角色在当前性格下没有随机动作。";
 }
 void RefreshAll(){
  Group("traits",Adventure.Traits,draft.Trait,i=>draft=draft with{Trait=i});
  Group("sizes",Preferences.Sizes.Select(x=>x.ToString()).ToArray(),Array.IndexOf(Preferences.Sizes,draft.Width),i=>draft=draft with{Width=Preferences.Sizes[i]});
  Group("times",new[]{"不开启","1 分钟","3 分钟","5 分钟","15 分钟"},Array.IndexOf(Preferences.Times,draft.Sleep),i=>draft=draft with{Sleep=Preferences.Times[i]});
  void Link(string id,bool value,Action<bool> set){var c=At<U.CheckBox>(id);c.IsChecked=value;if(c.Tag==null){c.Tag=true;c.Click+=(_,_)=>{set(c.IsChecked==true);Describe();};}}
  Link("musicOnOpen",draft.MusicOnOpen,v=>draft=draft with{MusicOnOpen=v});
  Link("petDialogue",draft.PetDialogue,v=>draft=draft with{PetDialogue=v});
  Link("onTop",draft.OnTop,v=>draft=draft with{OnTop=v});Link("hide",draft.Fullscreen,v=>draft=draft with{Fullscreen=v});Link("anchor",draft.Anchor,v=>draft=draft with{Anchor=v});Link("wander",draft.Wander,v=>draft=draft with{Wander=v});Describe();
 }
 public static void TestPanel(){
  Preferences saved=null;
  var n=new Nest(new(),x=>{saved=x;return true;});
  void Click(U.Button b)=>b.RaiseEvent(new W.RoutedEventArgs(U.Button.ClickEvent));
  void Pick(string id,int i)=>Click((U.Button)n.At<U.Panel>(id).Children[i]);
  Pick("traits",1);Pick("sizes",3);Pick("times",2);
  n.Page(true);
  var list=n.At<U.StackPanel>("options");
  if(list.Children.Count!=7)throw new Exception("active options");
  var cake=list.Children.Cast<U.CheckBox>().Single(c=>c.Content.ToString()==Adventure.Titles[2]);
  if(cake.IsChecked!=false)throw new Exception("cake default");
  cake.IsChecked=true;cake.RaiseEvent(new W.RoutedEventArgs(U.Button.ClickEvent));
  Click(n.At<U.Button>("done"));
  if(saved!=new Preferences{Trait=1,Width=360,Sleep=180,Actions=510})throw new Exception("apply changes");
  n=new Nest(saved with{MusicOnOpen=false},x=>throw new Exception("cancel committed"));
  if(!n.sky.Muted)throw new Exception("music opt out");
  Click(n.At<U.Button>("restore"));Click(n.At<U.Button>("cancel"));
 }
 public void ToolTest(Reading r,string info){
  Navigate("procs");health.Display(r,"测试");processes.Draw();Snapshot("进程预览.png");
  Navigate("health");Snapshot("体检预览.png");
  Navigate("hardware");hardware.DemoSpecs(info);Snapshot("硬件预览.png");
  Navigate("tools");tools.Go(0);Snapshot("启动项预览.png");tools.Go(1);Snapshot("弹窗预览.png");tools.Go(2);Snapshot("工具预览.png");
 }
 public void SweepPreview(){
  Navigate("categories");filing.Preview();Snapshot("文件分类.png");filing.DetailTest();Snapshot("分类明细.png");filing.CheckOne();Navigate("vault");Snapshot("清理暂存区.png");
 }
 public void OnlinePreview((List<Listing> hits,ReleaseInfo info) data){Navigate("market");market.SearchPreview(data.hits,data.info,Snapshot);}
 public void StorePreview(List<Offer> items){Navigate("market");Snapshot("商店.png");market.Preview(items,Snapshot);Residue.Preview();}
 public void WellnessPreview(MachineCheck data){Navigate("health");At<U.ContentControl>("host").Content=wellness;At<U.Grid>("settings").Visibility=W.Visibility.Collapsed;wellness.Render(data);Snapshot("健康管理.png");}
 public void FilesPreview(){Navigate("files");Snapshot("文件小助手.png");files.Show(4);Snapshot("资料搬家.png");}
 public void SecurityPreview(){Navigate("clean");clean.Tab(1);Snapshot("查杀.png");Navigate("netperm");Snapshot("网络权限.png");permissions.ShowInbox();Snapshot("防火墙协作.png");Navigate("guard");guard.Apply(GuardCenter.Read());Snapshot("守护.png");Navigate("guard-settings");Snapshot("接收设置.png");Navigate("market");Snapshot("商店.png");}
 public void Snapshot(string file){
  if(file=="统一窗口.png")aid.ShowReport(new Report([new LinkInfo("以太网",[System.Net.IPAddress.Parse("192.0.2.2")],[System.Net.IPAddress.Parse("192.0.2.1")],[System.Net.IPAddress.Parse("192.0.2.1")])],new ProxyState(3,"127.0.0.1:7890",false,false)){Devices=[new("以太网",false,true)]},"模拟故障   ·   演示数据，未调整网络配置");
  if(file=="离线驱动.png")drivers.Preview();
  root.Measure(new W.Size(1094,664));root.Arrange(new W.Rect(0,0,root.DesiredSize.Width,root.DesiredSize.Height));root.UpdateLayout();
  var img=new RenderTargetBitmap(1094,664,96,96,PixelFormats.Pbgra32);img.Render(root);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));using var f=File.Create(file);enc.Save(f);
 }
}
