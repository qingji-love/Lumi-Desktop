using W=System.Windows;
using C=System.Windows.Controls;
using M=System.Windows.Media;
sealed partial class Whisper:W.Window{
 const string Ui="""
 <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TextElement.Foreground="#EAF4FF">
  <Grid.Resources>
   <Style TargetType="Button">
    <Setter Property="Background" Value="#208ECBFF"/><Setter Property="Foreground" Value="#DAEEFF"/><Setter Property="Padding" Value="10,6"/><Setter Property="Margin" Value="0,0,5,0"/><Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button"><Border Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}" CornerRadius="9"><ContentPresenter HorizontalAlignment="Center"/></Border><ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter Property="Opacity" Value=".77"/></Trigger><Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".45"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
   </Style>
  </Grid.Resources>
  <Border x:Name="card" Background="#EF101D35" BorderBrush="#7BADDCFF" BorderThickness="1.5" CornerRadius="21" Padding="16,13" Margin="0,0,0,12">
   <StackPanel>
    <DockPanel><Image x:Name="face" Width="42" Height="42" Margin="0,0,8,0"/><Button x:Name="close" DockPanel.Dock="Right" Content="稍后"/><Button x:Name="config" DockPanel.Dock="Right" Content="设置"/><TextBlock x:Name="title" FontSize="16" Foreground="#A4D9FF" FontWeight="Bold" VerticalAlignment="Center"/></DockPanel>
    <TextBlock x:Name="name" TextTrimming="CharacterEllipsis" FontWeight="Bold" Margin="0,9,0,3"/>
    <TextBox x:Name="log" Background="Transparent" BorderThickness="0" Padding="8" Height="152" Foreground="#EAF4FF" IsReadOnly="True" VerticalScrollBarVisibility="Auto" TextWrapping="Wrap"/>
    <StackPanel x:Name="decisions" Orientation="Horizontal" Margin="0,9,0,0">
     <Button x:Name="hold" Content="隔离"/><Button x:Name="keep" Content="本次放任"/><Button x:Name="trust" Content="标记信任"/><Button x:Name="more" Content="更多处理"/>
    </StackPanel>
    <TextBlock x:Name="privacy" FontSize="12" Foreground="#BDCCE3" Margin="0,8,0,7" TextWrapping="Wrap"/>
    <StackPanel Orientation="Horizontal" Margin="0,0,0,7">
     <Button x:Name="pick" Content="＋ 图片" ToolTip="最多四张，支持拖入或 Ctrl + V"/>
     <Button x:Name="snip" Content="框选截图" ToolTip="拖动框选，Esc 取消"/>
     <TextBlock x:Name="tip" Text="Ctrl + V 粘贴 · 点缩略图编辑" VerticalAlignment="Center" FontSize="12" Margin="6,0,0,0"/>
    </StackPanel>
    <StackPanel x:Name="pictures" Orientation="Horizontal" Margin="0,0,0,5"/>
    <DockPanel Height="38"><Button x:Name="send" DockPanel.Dock="Right" Content="发送" Background="#365F94" Foreground="White" Margin="6,0,0,0" Padding="14,7"/><TextBox x:Name="ask" Padding="6,4" MaxLength="1800" VerticalContentAlignment="Center" Background="#40050E1D" Foreground="#F0F8FF" CaretBrush="White" BorderBrush="#668ECBFF" ToolTip="输入问题，按回车发送"/></DockPanel>
   </StackPanel>
  </Border>
  <Path x:Name="tail" Fill="White" Stroke="#7BADDCFF" StrokeThickness="1.5" Data="M0 0 L13 12 L26 0" HorizontalAlignment="Left" VerticalAlignment="Bottom" Margin="190,0,0,1"/>
 </Grid>
 """;
 readonly List<(string ask,string reply)> history=[];
 CancellationTokenSource pendingReply;
 readonly string initialLog;
 string beforeReply;
 readonly RiskHit hit;
 readonly Action done;
 readonly ModelConfig config;
 CompanionSkin persona=SkinBook.Load().Current;
 bool busy;
 T At<T>(string n)=>(T)((W.FrameworkElement)Content).FindName(n);
 C.Button B(string n)=>At<C.Button>(n);
 C.TextBox Log=>At<C.TextBox>("log");
 public static RiskHit Example()=>new(new SweepItem("示例游戏登录器.exe","游戏客户端",2048000,0,false),"","私服客户端？","演示提醒","文件名提示它可能是非官方登录器，未命中内容规则。需要核对来源和发布者。你可以问我该怎么判断。","");
 public Whisper(RiskHit h,Action settings,Action more,Action complete,bool demo=false){
  hit=h;done=complete;config=ModelConfig.Read();
  Width=468;SizeToContent=W.SizeToContent.Height;WindowStyle=W.WindowStyle.None;AllowsTransparency=true;Background=M.Brushes.Transparent;ShowInTaskbar=false;Topmost=true;ShowActivated=false;ResizeMode=W.ResizeMode.NoResize;FontFamily=new M.FontFamily("Microsoft YaHei UI");FontSize=14;
  Content=W.Markup.XamlReader.Parse(Ui);
  At<C.TextBlock>("title").Text=demo?"✦  演示提醒 · 不处理文件":h==null?"✦  和"+persona.Name+"聊聊":"✦  "+h.Risk+"  ·  待看 "+Receive.Live.Pending.Count;
  var name=At<C.TextBlock>("name");name.Text=h==null?"今天有什么想问我的呀？":h.Name+"  ·  "+h.Role;name.ToolTip=h?.File;
  initialLog=Log.Text=h==null?"在下方输入问题。可以先在设置里测试模型连接。":h.Impact+"\n"+h.File+"\n"+h.Rules;
  if(h==null)At<C.StackPanel>("decisions").Visibility=W.Visibility.Collapsed;
  else B("hold").IsEnabled=h.Row.Eligible;
  At<C.TextBlock>("privacy").Text=config.Model==""?"尚未配置模型，点设置接入。处理文件无需联网。":"发送至 "+config.Model+" · 最近 4 轮文字"+(h==null?"":"和风险摘要")+"，不自动发路径或文件";
  if(demo){B("hold").IsEnabled=B("trust").IsEnabled=B("more").IsEnabled=false;At<C.TextBox>("ask").Text="这个提示意味着什么，应该怎么处理？";}
  B("config").Click+=(_,_)=>{Close();settings();};
  B("close").Click+=async(_,_)=>{
   CancelReply();if(Motion){IsEnabled=false;BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(1,0,TimeSpan.FromMilliseconds(140)));await Task.Delay(145);}
   if(IsLoaded)Close();
  };
  B("more").Click+=(_,_)=>{Close();more();};
  foreach(var id in new[]{"hold","keep","trust"})B(id).Click+=async(_,_)=>await Decide(id);
  B("send").Click+=async(_,_)=>await Send();
  At<C.TextBox>("ask").KeyDown+=async(_,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;await Send();}};
  Paint();SetupImages();
  thinking.Tick+=(_,_)=>At<C.TextBlock>("tip").Text="思考中"+new string('·',1+dots++%3);
  Loaded+=(_,_)=>{if(Motion)BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(.1,1,TimeSpan.FromMilliseconds(190)){FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop});};
  Closed+=(_,_)=>CancelReply();
 }
 ThemeStyle StyleData=>persona.Theme??new();
 bool Motion=>StyleData.Motion&&W.SystemParameters.ClientAreaAnimation;
 static M.SolidColorBrush ColorBrush(string hex,double opacity=1)=>new((M.Color)M.ColorConverter.ConvertFromString(hex)){Opacity=opacity};
 M.SolidColorBrush PanelBrush()=>ColorBrush(StyleData.Tint,StyleData.Glass);
 void Paint(){
  var s=StyleData;var accent=ColorBrush(s.Accent);var ink=ColorBrush(s.Ink);
  var card=At<C.Border>("card");card.Background=PanelBrush();card.BorderBrush=ColorBrush(s.Accent,.58);card.CornerRadius=new(s.Round);
  var tail=At<W.Shapes.Path>("tail");tail.Fill=PanelBrush();tail.Stroke=card.BorderBrush;
  At<C.TextBlock>("title").Foreground=accent;
  foreach(var id in new[]{"name","privacy","tip"})At<C.TextBlock>(id).Foreground=ink;
  foreach(var id in new[]{"send","pick","snip","config","close","more","hold","keep","trust"}){
   B(id).Foreground=ink;B(id).Background=ColorBrush(s.Accent,id=="send"?.38:.14);
  }
  Log.Foreground=ink;Log.FontSize=s.Size;Log.FontFamily=new M.FontFamily(s.Font);
  Log.Background=M.Brushes.Transparent;
  try{
   At<C.Image>("face").Source=SkinBook.Portrait(persona.Avatar,96);
   if(s.Chat!="")Log.Background=new M.ImageBrush(SkinBook.Portrait(s.Chat,960)){Stretch=M.Stretch.UniformToFill,Opacity=.21};
  }catch{}
 }
 readonly W.Threading.DispatcherTimer thinking=new(){Interval=TimeSpan.FromMilliseconds(330)};
 int dots;
 void CancelReply(){
  thinking.Stop();
  var previous=pendingReply;
  pendingReply=null;
  previous?.Cancel();
 }
 public void ApplyCompanion(CompanionSkin skin){
  bool switched=skin.Avatar!=persona.Avatar;
  if(skin==persona)return;
  persona=skin;Paint();
  if(hit==null)At<C.TextBlock>("title").Text="✦  和"+persona.Name+"聊聊";
  // Keep the input box and risk decision intact. Only an AI reply can be cancelled here.
  if(pendingReply!=null){
   CancelReply();Log.Text=beforeReply;Lock(false);
  }
  if(switched){pictures.Clear();RenderPictures();history.Clear();Log.Text=initialLog;}
 }
 void Lock(bool value){
  Strip.IsEnabled=B("pick").IsEnabled=B("snip").IsEnabled=!value;
  At<C.TextBlock>("tip").Text=value?"正在处理…":"Ctrl + V 粘贴 · 点缩略图编辑";
  busy=value;foreach(var n in new[]{"send","more","config","close"})B(n).IsEnabled=!value;
  At<C.StackPanel>("decisions").IsEnabled=!value;
 }
 async Task Send(){
  var box=At<C.TextBox>("ask");string q=box.Text.Trim();if(busy||q==""&&pictures.Count==0)return;
  var original=q;
  if(pictures.Count>0){
   string host;
   try{host=config.Endpoint().Host;}catch{W.MessageBox.Show(this,"请先在设置中配置支持图片的模型。");return;}
   if(W.MessageBox.Show(this,$"将当前 {pictures.Count} 张预览图发送给 {host} 的 {config.Model}。\n请确认已遮挡隐私信息。图片不会在后续轮次自动重发。","确认发送图片",W.MessageBoxButton.YesNo,W.MessageBoxImage.Question,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
   if(q=="")q="请描述图片，并解释可能的问题和处理建议。";
  }
  using var request=new CancellationTokenSource();
  pendingReply=request;beforeReply=Log.Text;
  Lock(true);if(Motion)thinking.Start();B("close").IsEnabled=true;Log.AppendText("\n你  "+q+"\n"+persona.Name+"  ");Log.ScrollToEnd();
  try{
   var list=pictures.ToArray();
   var images=await Task.Run(()=>list.Select(Encode).ToArray(),request.Token);
   bool streamed=false;
   void Part(string part){
    if(request!=pendingReply)return;
    thinking.Stop();streamed=true;At<C.TextBlock>("tip").Text="正在回复…";Log.AppendText(part);Log.ScrollToEnd();
   }
   string s=await new DragonApi(config,persona).Reply(q,hit,history,request.Token,images,Part);
   if(pendingReply!=request)return;
   history.Add((q,s));if(history.Count>4)history.RemoveAt(0);
   thinking.Stop();
   if(!streamed&&Motion){
    int span=Math.Max(1,s.Length/65);
    for(int pos=0;pos<s.Length;){
     if(request!=pendingReply)return;
     int end=Math.Min(s.Length,pos+span);
     if(end<s.Length&&char.IsHighSurrogate(s[end-1]))end++;
     Part(s[pos..end]);pos=end;
     if(pos<s.Length)await Task.Delay(18,request.Token);
    }
   }else if(!streamed)Log.AppendText(s);
   pictures.Clear();RenderPictures();if(box.Text.Trim()==original)box.Clear();
  }catch(Exception e){if(pendingReply==request)Log.AppendText(e is OperationCanceledException?"请求超时或已取消。":e.Message);}
  finally{if(pendingReply==request){pendingReply=null;thinking.Stop();Lock(false);Log.ScrollToEnd();}}
 }
 async Task Decide(string id){
  if(busy)return;
  if(id!="keep"&&W.MessageBox.Show(this,(id=="trust"?"只标记当前内容，仍会检查。":"移走文件并加密保存，可能影响软件。")+"\n"+hit.File,"确认操作",W.MessageBoxButton.YesNo,W.MessageBoxImage.Warning,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
  Lock(true);
  try{
   await Task.Run(()=>{var box=new SafeBox();if(id=="hold")box.Hold(hit);if(id=="trust")box.Trust(hit);});
   Close();done();
  }catch(Exception e){Lock(false);Log.AppendText("\n未完成。"+e.Message);Log.ScrollToEnd();}
 }
 public void Follow(Pet pet){
  var area=Screen.FromControl(pet).WorkingArea;var dpi=M.VisualTreeHelper.GetDpi(this);
  double x=dpi.DpiScaleX,y=dpi.DpiScaleY,c=(pet.Left+pet.Width/2)/x;
  Left=Math.Clamp(c-Width/2,area.Left/x,Math.Max(area.Left/x,area.Right/x-Width));
  var above=pet.Top/y-ActualHeight+10;
  Top=above>=area.Top/y?above:Math.Max(area.Top/y,Math.Min(pet.Bottom/y,area.Bottom/y-ActualHeight));
  var tail=At<System.Windows.Shapes.Path>("tail");tail.Visibility=above>=area.Top/y?W.Visibility.Visible:W.Visibility.Hidden;
  tail.Margin=new(Math.Clamp(c-Left-13,22,Width-50),0,0,1);
 }
}
