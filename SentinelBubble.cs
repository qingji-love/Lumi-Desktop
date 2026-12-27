using W=System.Windows;
using C=System.Windows.Controls;
using M=System.Windows.Media;
using System.Diagnostics.Eventing.Reader;
using System.Xml.Linq;
record DragonNotice(int Id,string Key,string Name,string ActionName="",bool Demo=false){
 public bool Network=>Id is 2011 or 5031;
 public bool Done=>Id==1117;
 public int Priority=>Id is 1118 or 1119 or 5001 or 5010 or 0?3:Id==1116?2:Done?0:1;
 public static DragonNotice Read(EventRecord record){
  if(record==null)return new(0,"broken","");
  int id=record.Id;
  var fields=XDocument.Parse(record.ToXml()).Descendants().Where(d=>d.Name.LocalName=="Data");
  string Get(string name)=>fields.FirstOrDefault(d=>(string)d.Attribute("Name")==name)?.Value.Trim()??"";
  var key=Get("Detection ID");var name=Get("Threat Name");
  if(id is 5031 or 2011){name=Path.GetFileName(Get(id==5031?"Application":"ApplicationPath"));key="fw:"+name;}
  if(key=="")key=id is >=1116 and <=1119?$"event:{record.RecordId}":"status:"+id;
  return new(id,key,name,Get("Action Name"));
 }
 public string Title=>Id switch{
  1116=>"等一下，先别打开它！",
  1117 when ActionName=="隔离"=>"呼，已经隔离好啦。",
  1117 when ActionName=="删除"=>"威胁文件已移除。",
  1117=>"处理结果出来啦。",
  1118 or 1119=>"没处理成功，需要你看看。",
  2011 or 5031=>"有个连接被挡住啦。",
  5001 or 5010=>"防护状态有变化。",
  2001=>"病毒库更新遇到了问题。",
  _=>"安全提醒暂时中断了。"};
 public string Hint=>Id switch{
  1116=>"Defender 发现了威胁。先不要运行文件，我会留意处理结果。",
  1117 when ActionName=="隔离"=>"文件已移到 Defender 隔离区。除非确认是误报，否则请别还原。",
  1117=>"Defender 已执行操作，请核对保护历史。"+(ActionName==""?"":"本次操作为「"+ActionName+"」。"),
  2011 or 5031=>"防火墙阻止了传入连接。如果不认识这个程序，保持阻止就好。",
  _=>ProtectionInbox.Describe(Id)+"。"};
}
sealed class SentinelBubble:W.Window{
 const string Ui="""
 <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Background="Transparent" TextElement.Foreground="#392945">
  <Grid.Resources>
   <Style TargetType="Button">
    <Setter Property="Cursor" Value="Hand"/><Setter Property="Padding" Value="14,7"/>
    <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
     <Border x:Name="pill" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}" CornerRadius="13">
      <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
     </Border>
     <ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="pill" Property="Opacity" Value=".8"/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
   </Style>
  </Grid.Resources>
  <Border Margin="10,9,10,20" CornerRadius="23" BorderBrush="#DFD1F7" BorderThickness="1.3" Padding="18,15,18,15">
   <Border.Background><LinearGradientBrush StartPoint="0,0" EndPoint=".7,1"><GradientStop Color="#FFF9FC" Offset="0"/><GradientStop Color="#FFFFFF" Offset=".58"/><GradientStop Color="#F5F0FF" Offset="1"/></LinearGradientBrush></Border.Background>
   <Border.Effect><DropShadowEffect BlurRadius="12" ShadowDepth="3" Color="#452960" Opacity=".21"/></Border.Effect>
   <StackPanel>
    <DockPanel>
     <TextBlock x:Name="count" DockPanel.Dock="Right" FontSize="12" VerticalAlignment="Center" Foreground="#78658F"/>
     <TextBlock x:Name="tag" FontWeight="Bold" FontSize="13"/>
    </DockPanel>
    <TextBlock x:Name="title" FontSize="19" FontWeight="Bold" Margin="0,5,0,5"/>
    <TextBlock x:Name="name" FontSize="13" TextTrimming="CharacterEllipsis" Foreground="#7956A3" Margin="0,0,0,4"/>
    <TextBlock x:Name="hint" FontSize="14" Foreground="#655670" TextWrapping="Wrap" LineHeight="22"/>
    <StackPanel Orientation="Horizontal" HorizontalAlignment="Right" Margin="0,12,0,0">
     <Button x:Name="later" Background="#EFE8FB" Foreground="#6A4D93" Margin="0,0,8,0"/>
     <Button x:Name="more" Background="#7650AB" Foreground="White"/>
    </StackPanel>
   </StackPanel>
  </Border>
  <Path x:Name="tail" Fill="#F6F1FF" Stroke="#DFD1F7" StrokeThickness="1.2" Data="M0 0 Q10 14 15 14 Q20 14 30 0" HorizontalAlignment="Left" VerticalAlignment="Bottom" Margin="180,0,0,7"/>
 </Grid>
 """;
 T At<T>(string n)=>(T)((W.FrameworkElement)Content).FindName(n);
 public SentinelBubble(Action next,Action more){
  Title="龙龙 · 头顶安全提醒";Width=378;SizeToContent=W.SizeToContent.Height;WindowStyle=W.WindowStyle.None;
  AllowsTransparency=true;Background=M.Brushes.Transparent;ShowInTaskbar=false;Topmost=true;ShowActivated=false;ResizeMode=W.ResizeMode.NoResize;
  FontFamily=new("Microsoft YaHei UI");FontSize=14;Content=W.Markup.XamlReader.Parse(Ui);
  At<C.Button>("later").Click+=(_,_)=>next();At<C.Button>("more").Click+=(_,_)=>more();
 }
 public void Paint(DragonNotice n,int total){
  var tag=At<C.TextBlock>("tag");tag.Text=(n.Demo?"✦  演示  ·  ":"✦  龙龙  ·  ")+(n.Network?"网络守护":"安全提醒");
  tag.Foreground=(M.Brush)new M.BrushConverter().ConvertFromString(n.Priority>=2?"#A53963":n.Done?"#147267":"#7650AB");
  At<C.TextBlock>("count").Text=total>1?$"还有 {total-1} 条":DateTime.Now.ToString("HH:mm");
  At<C.TextBlock>("title").Text=n.Title;
  var text=At<C.TextBlock>("name");text.Text=n.Name;text.ToolTip=n.Name;text.Visibility=n.Name==""?W.Visibility.Collapsed:W.Visibility.Visible;
  At<C.TextBlock>("hint").Text=n.Demo?(n.Done?"演示结束。没有隔离或修改任何真实文件。":"这是模拟警报。等几秒，我会在这里更新处理结果。"):n.Hint;
  At<C.Button>("later").Content=total>1?"下一条":"知道啦";At<C.Button>("more").Content=n.Network?"查看连接":"查看记录";
  UpdateLayout();
 }
 internal static void Preview(){
  var view=new SentinelBubble(()=>{},()=>{});
  if(Environment.GetCommandLineArgs().Contains("--verify-detection")){
   using var reader=new EventLogReader(new EventLogQuery("Microsoft-Windows-Windows Defender/Operational",PathType.LogName,"*[System[(EventID=1116 or EventID=1117)]]"){ReverseDirection=true});
   var history=new List<DragonNotice>();
   for(int i=0;i<50;i++){
    using var rec=reader.ReadEvent();if(rec==null)break;
    var notice=DragonNotice.Read(rec);
    if(notice.Name.Contains("EICAR",StringComparison.OrdinalIgnoreCase))history.Add(notice);
   }
   var pair=history.GroupBy(x=>x.Key).First(g=>g.Any(x=>x.Id==1116)&&g.Any(x=>x.Id==1117&&x.ActionName=="隔离"));
   view.Paint(pair.First(x=>x.Id==1116),1);
   if(view.At<C.TextBlock>("title").Text!="等一下，先别打开它！")throw new InvalidOperationException();
   view.Paint(pair.First(x=>x.Id==1117),1);
   if(view.At<C.TextBlock>("title").Text!="呼，已经隔离好啦。")throw new InvalidOperationException();
   File.WriteAllText("提醒复测.txt","同一检测编号，已在同一对话框回放 EICAR 检出和隔离两条历史记录。");
  }
  var root=(W.FrameworkElement)view.Content;
  var data=new DragonNotice(1116,"example","示例文件.zip","",true);
  foreach(var n in new[]{data,data with{Id=1117,ActionName="隔离"},new DragonNotice(2011,"app","示例应用.exe","",true)}){
   view.Paint(n,1);root.Measure(new W.Size(378,double.PositiveInfinity));root.Arrange(new W.Rect(0,0,378,root.DesiredSize.Height));root.UpdateLayout();
   var bmp=new M.Imaging.RenderTargetBitmap(378,(int)Math.Ceiling(root.ActualHeight),96,96,M.PixelFormats.Pbgra32);
   bmp.Render(root);var enc=new M.Imaging.PngBitmapEncoder();enc.Frames.Add(M.Imaging.BitmapFrame.Create(bmp));
   using var file=File.Create($"龙龙提醒-{n.Id}.png");enc.Save(file);
  }
  view.Close();
 }
 public void Follow(Pet pet){
  var area=Screen.FromControl(pet).WorkingArea;var dpi=M.VisualTreeHelper.GetDpi(this);
  double x=dpi.DpiScaleX,y=dpi.DpiScaleY,c=(pet.Left+pet.Width/2)/x;
  Left=Math.Clamp(c-Width/2,area.Left/x,Math.Max(area.Left/x,area.Right/x-Width));
  var top=pet.Top/y-ActualHeight+18;
  Top=top>=area.Top/y?top:Math.Max(area.Top/y,Math.Min(pet.Bottom/y-10,area.Bottom/y-ActualHeight));
  var tail=At<System.Windows.Shapes.Path>("tail");tail.Visibility=top>=area.Top/y?W.Visibility.Visible:W.Visibility.Hidden;
  tail.Margin=new(Math.Clamp(c-Left-15,34,Width-64),0,0,7);
 }
}
sealed partial class Pet{
 readonly List<DragonNotice> notices=[];
 SentinelBubble alertBox;
 internal event Action<int> SecurityReaction;
 readonly System.Windows.Forms.Timer dismiss=new(){Interval=14000};
 bool resumeSpeech;
 void InitNotices(){
  dismiss.Tick+=(_,_)=>{if(away||alertBox?.IsMouseOver==true)return;NextNotice();};
  LocationChanged+=(_,_)=>alertBox?.Follow(this);
 }
 void NextNotice(){
  dismiss.Stop();if(notices.Count>0)notices.RemoveAt(0);
  if(notices.Count>0){DrawNotice();return;}
  alertBox?.Close();
 }
 void PostNotice(DragonNotice n){
  if(stopping)return;
  int i=notices.FindIndex(x=>x.Key==n.Key);
  if(i>=0){
   if(n.Id==1116&&notices[i].Id is 1117 or 1118 or 1119)return;
   notices[i]=n;
  }else{
   if(!n.Demo)notices.RemoveAll(x=>x.Demo);
   if(notices.Count==0||n.Priority>notices[0].Priority)notices.Insert(0,n);else notices.Add(n);
  }
  if(notices.Count>32)notices.RemoveAt(notices.Count-1);
  if(n.Priority>=2)SecurityReaction?.Invoke(n.Id);
  DrawNotice();
 }
 void DrawNotice(){
  if(stopping||notices.Count==0)return;
  if(speech!=null){resumeSpeech=true;speech.Hide();}
  if(alertBox==null){
   var box=new SentinelBubble(NextNotice,()=>{
    if(notices.Count==0)return;
    bool network=notices[0].Network;notices.Clear();NextNotice();
    if(network)OpenNest("inbox");else ProtectionInbox.Show();
   });
   alertBox=box;box.Closed+=(_,_)=>{dismiss.Stop();alertBox=null;notices.Clear();if(!away&&!stopping&&resumeSpeech){if(speech!=null)speech.Show();else BeginInvoke(new Action(()=>Talk(true)));}resumeSpeech=false;};
   System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(box);
   box.Opacity=0;box.Show();
  }
  alertBox.Paint(notices[0],notices.Count);alertBox.Follow(this);
  alertBox.Opacity=1;if(away)alertBox.Hide();
  dismiss.Stop();if(notices[0].Priority<2)dismiss.Start();
 }
 async void DemoNotice(){
  if(notices.Count!=0)return;
  var n=new DragonNotice(1116,"demo","示例文件.zip","",true);PostNotice(n);
  await Task.Delay(5000);
  if(!stopping&&notices.Any(x=>x.Demo))PostNotice(n with{Id=1117,ActionName="隔离"});
 }
}
