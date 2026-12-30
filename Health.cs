using W=System.Windows;
using C=System.Windows.Controls;
using M=System.Windows.Media;
using S=System.Windows.Shapes;
using System.Windows.Media.Imaging;
using System.Diagnostics;
sealed partial class Health:C.UserControl{
 const string Ink="#F1F6FF",Soft="#BCCDE6",Indigo="#A8D4FF",Mint="#8EF0D0",Blue="#CEBAFF",Pale="#00FFFFFF",Line="#26C6DFFF";
 static M.SolidColorBrush B(string s)=>(M.SolidColorBrush)new M.BrushConverter().ConvertFromString(s);
 static C.StackPanel Stack(bool across=false)=>new(){Orientation=across?C.Orientation.Horizontal:C.Orientation.Vertical};
 static T Add<T>(C.Panel panel,T child,double top=0,double left=0)where T:W.FrameworkElement{
  child.Margin=new W.Thickness(left,top,0,0);panel.Children.Add(child);return child;
 }
 static C.TextBlock Label(C.Panel p,string text,double size=14,string color=Ink,double top=0,bool bold=false,double width=double.NaN,double left=0)=>
  Add(p,new C.TextBlock{Text=text,FontSize=Math.Max(14,size),Width=width,Foreground=B(color),FontWeight=bold?W.FontWeights.Bold:W.FontWeights.Normal,TextTrimming=W.TextTrimming.CharacterEllipsis},top,left);
 static C.StackPanel Card(C.Panel p,double w,double h,double left=0){
  var s=Stack();Add(p,new C.Border{Width=w,Height=h,Padding=new W.Thickness(17,13,17,11),
   BorderBrush=SectorArt.Hairline(),BorderThickness=new W.Thickness(0,1,0,0),Background=M.Brushes.Transparent,Child=s},0,left);return s;
 }
 static C.StackPanel Heading(C.Panel p,string icon,string text,string color=Ink,double size=17){
  var row=Add(p,Stack(true));
  var mark=Add(row,OrbitIcons.Make(icon,size+3,B(color)));
  mark.VerticalAlignment=W.VerticalAlignment.Center;
  Label(row,text,size,color,0,true,double.NaN,8).VerticalAlignment=W.VerticalAlignment.Center;
  return row;
 }
 static C.Button Button(C.Panel p,string text,Action action,double left=0){
  var b=Add(p,new C.Button{Content=text,FontSize=13,Padding=new W.Thickness(10,5,10,5),Foreground=B(Indigo),Background=SectorArt.Ink("#08DEEDFF"),BorderBrush=B(Line),BorderThickness=new W.Thickness(1),Cursor=System.Windows.Input.Cursors.Hand},0,left);
  b.Click+=(_,_)=>action();return b;
 }
 readonly C.StackPanel root=Stack(),disks=Stack(),physical=Stack();
 readonly C.TextBlock advice,clock,status,updated;
 readonly C.Button hardware,refresh,log;
 internal IHardwareInventory Inventory{get;set;}=DiskLabels.Store;
 readonly List<(C.TextBlock Busy,C.TextBlock Speed)> live=new();
 string[] diskKeys=[];
 HardwareSnapshot shown;
 readonly C.TextBlock[] values=new C.TextBlock[3],notes=new C.TextBlock[3];
 readonly C.Canvas[] graphs=new C.Canvas[3];
 readonly List<Reading> history=new();
 readonly string[] colors={Indigo,Mint,Blue};
 bool logging;
 public Action Hardware,Well;public Processes Metrics;
 public Health(bool enabled,Func<bool,bool> save){
  logging=enabled;
  FontFamily=new M.FontFamily("Microsoft YaHei UI");

  Background=B(Pale);UseLayoutRounding=true;
  root.MaxWidth=824;Content=new C.Border{Background=B(Pale),Child=root,Padding=new W.Thickness(0,4,0,8)};

  var head=Add(root,Stack(true));
  head.Height=82;head.Background=SectorArt.Header();
  var title=Add(head,Stack(),12,20);title.Width=262;
  Label(title,"性能监控",24,"#FFFFFF",0,true);
  advice=Label(title,"正在读取这台电脑的状态…",13,"#CBDBFA",5);
  var badge=Add(head,Stack(),20);badge.Width=171;
  Heading(badge,"Activity","本机监控  /  只读","#ABF4E8",13);
  clock=Label(badge,"等待首次采样",12,"#DEE8FF",5);
  hardware=Button(head,"硬件概览  ›",()=>Hardware?.Invoke(),15);
  var well=Button(head,"健康体检  ›",()=>Well?.Invoke(),10);
  well.Background=well.BorderBrush=B("#268ECBFF");well.Foreground=M.Brushes.White;
  foreach(var b in new[]{hardware,well}){b.VerticalAlignment=W.VerticalAlignment.Center;b.Width=112;b.Height=35;}
  var cards=Add(root,new C.Primitives.UniformGrid{Columns=3},10);
  for(int i=0;i<3;i++){
   var box=Card(cards,double.NaN,163,i==0?0:13);
   Heading(box,new[]{"Cpu","MemoryStick","Globe"}[i],new[]{"处理器   CPU","物理内存","网络速率"}[i],colors[i],14);
   values[i]=Label(box,"—",27,Ink,3,true);
   values[i].FontFamily=new M.FontFamily("Segoe UI");
   notes[i]=Label(box,"正在采样",12,Soft,1);
   graphs[i]=Add(box,new C.Canvas{Width=228,Height=43,ClipToBounds=true,Background=M.Brushes.Transparent},8);
   graphs[i].ToolTip=i==2?"最近 30 次采样的接收速率，按峰值缩放。包含虚拟网卡，可能重复统计。":"最近 30 次采样，纵轴范围 0 至 100%";
  }
  var bottom=Add(root,new C.WrapPanel(),12);
  var drives=Card(bottom,324,316);
  Heading(drives,"LayoutGrid","本地分区").Height=30;
  var capacity=Add(drives,Stack(true),9);
  Label(capacity,"盘符",12,Soft,0,false,43);
  Label(capacity,"可用空间 / 总容量",12,Soft,0,false,175);
  Label(capacity,"已用",12,Soft,0,false,44).TextAlignment=W.TextAlignment.Right;
  Add(drives,new C.ScrollViewer{Content=disks,Height=222,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto},5);
  var driveCard=Card(bottom,486,316,8);var bar=Add(driveCard,Stack(true));
  Heading(bar,"HardDrive","物理磁盘").Width=112;
  updated=Label(bar,"正在读取设备信息…",12,Soft,6,false,249);
  refresh=Button(bar,"刷新硬盘",RefreshHardware);refresh.Width=89;refresh.Height=30;
  refresh.ToolTip="重新读取硬盘、分区和硬件概览。活动率和读写速度会自动更新。";
  var cols=Add(driveCard,Stack(true),9);
  Label(cols,"磁盘 / 盘符",12,Soft,0,false,111);
  Label(cols,"介质 / 型号",12,Soft,0,false,148);
  Label(cols,"活动率",12,Soft,0,false,72);
  Label(cols,"读写合计",12,Soft,0,false,96);
  Add(driveCard,new C.ScrollViewer{Content=physical,Height=222,
   VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=C.ScrollBarVisibility.Disabled},5);
  Label(physical,"等待系统性能计数器…",13,Soft,12);
  var foot=Add(root,Stack(true),14);
  log=Button(foot,LogText(),()=>{
   if(!save(!logging)){status.Text="保存失败，请检查权限";return;}
   logging=!logging;log.Content=LogText();status.Text=logging?"等待记录":"已停止新增记录";
  });log.Width=148;
  log.ToolTip="仅记录时间、CPU、物理内存及收发速率。点击开关，不上传。";
  status=Label(foot,"",12,Soft,6,false,151,12);
  Label(foot,"每 5 分钟一条   ·   保留 7 天   ·   不含进程名",12,Soft,6,false,300);
  var open=Button(foot,"打开日志目录",()=>{
   try{Directory.CreateDirectory(Journal.Folder);Process.Start(new ProcessStartInfo(Journal.Folder){UseShellExecute=true});}
   catch{status.Text="无法打开日志目录";}
  });
  open.Width=120;

 }
 W.FrameworkElement ContentAsElement()=>(W.FrameworkElement)Content;
 string LogText()=>logging?"本地日志  ·  已开启":"本地日志  ·  已关闭";
 static string Bytes(double n){
  int i=0;while(n>=1024&&i<4){n/=1024;i++;}return n.ToString("0.#")+" "+new[]{"B","KiB","MiB","GiB","TiB"}[i];
 }
 static string Speed(double? n)=>n.HasValue?Bytes(n.Value)+"/s":"—";
 static string Percent(double? n)=>n.HasValue?n.Value.ToString("0.0")+"%":"—";
 // Fixed time slots keep the three traces aligned. Gaps are unknown readings,
 // so neither the outline nor the fill connects across them.
 static void Trace(C.Canvas plot,double?[] data,double max,string color){
  plot.Children.Clear();
  double x0=4,w=plot.Width-8,y0=4,h=plot.Height-8;
  var ink=B(color);
  var guide=B(Line);
  for(int i=0;i<3;i++){
   double y=y0+h*i/2;
   plot.Children.Add(new S.Line{X1=0,X2=plot.Width,Y1=y,Y2=y,Stroke=guide,StrokeDashArray=i==2?null:new M.DoubleCollection{3,4}});
  }
  var wash=new M.LinearGradientBrush(ink.Color,M.Color.FromArgb(0,ink.Color.R,ink.Color.G,ink.Color.B),90);
  var points=new M.PointCollection();
  void DrawSegment(bool current){
   if(points.Count==0)return;
   var last=points[^1];
   if(points.Count>1){
    var fill=new M.PointCollection(points){new(last.X,y0+h),new(points[0].X,y0+h)};
    plot.Children.Add(new S.Polygon{Points=fill,Fill=wash,Opacity=.23});
    plot.Children.Add(new S.Polyline{Points=points,Stroke=ink,StrokeThickness=1.85,StrokeLineJoin=M.PenLineJoin.Round});
   }
   if(current||points.Count==1){
    var dot=new S.Ellipse{Width=7,Height=7,Fill=M.Brushes.White,Stroke=ink,StrokeThickness=2};
    C.Canvas.SetLeft(dot,last.X-3.5);C.Canvas.SetTop(dot,last.Y-3.5);plot.Children.Add(dot);
   }
   points=new();
  }
  for(int j=0;j<data.Length;j++){
   if(data[j] is not double v||!double.IsFinite(v)){DrawSegment(false);continue;}
   double x=x0+w*(30-data.Length+j)/29,y=y0+h*(1-Math.Clamp(v/max,0,1));
   points.Add(new W.Point(x,y));
  }
  DrawSegment(true);
 }
 public void Error(){advice.Text="读取遇到问题，保留上次数据，稍后重试。";clock.Text="等待重新采样";}
 public void Display(Reading r,string state){
  history.Add(r);if(history.Count>30)history.RemoveAt(0);
  status.Text=logging?state:"已停止新增记录";
  clock.Text=r.Time.ToString("HH:mm:ss")+"   ·   约 2 秒刷新";
  advice.Text=history.Count==1&&r.Cpu==null?"正在计算 CPU 和网速，稍等两秒哦。":r.Advice();
  values[0].Text=Percent(r.Cpu);notes[0].Text=Environment.ProcessorCount+" 个逻辑处理器";
  values[1].Text=Percent(r.Ram);notes[1].Text=r.Total>0?Bytes(r.Total-r.Free)+" / "+Bytes(r.Total):"暂时无法读取";
  values[2].Text="↓ "+Speed(r.Down);notes[2].Text="↑ "+Speed(r.Up)+"   ·   网卡合计";
  for(int i=0;i<3;i++){
   var data=history.Select(x=>i==0?x.Cpu:i==1?x.Ram:x.Down).ToArray();
   double max=i==2?Math.Max(1,data.Max()??0):100;
   Trace(graphs[i],data,max,colors[i]);
  }
  if(history.Count<2||r.Drives.Length==0||!history[^2].Drives.SequenceEqual(r.Drives)){
   disks.Children.Clear();
   if(r.Drives.Length==0)Label(disks,Inventory.Busy?"正在读取分区信息…":"没有可读的固定分区",13,Soft);
   foreach(var disk in r.Drives){
    var line=Add(disks,Stack(true),7);line.Height=22;Label(line,disk.Drive,14,Ink,0,true,43);
    string count=Bytes(disk.Free)+" / "+Bytes(disk.Total)+(disk.Live?"":" · 缓存");
    Label(line,count,12,Soft,1,false,175).ToolTip=count;
    string accent=disk.Used>=90?"#FFDAA8":Indigo;
    Label(line,disk.Used.ToString("0")+"%",12,accent,1,true,44).TextAlignment=W.TextAlignment.Right;
    var track=Add(disks,new C.Border{Width=262,Height=7,CornerRadius=new W.CornerRadius(3),HorizontalAlignment=W.HorizontalAlignment.Left,Background=B("#26C6DFFF")});
    track.Margin=new W.Thickness(0,4,0,5);
    track.Child=new C.Border{Width=Math.Clamp(disk.Used,0,100)*2.62,Background=B(accent),CornerRadius=new W.CornerRadius(3),HorizontalAlignment=W.HorizontalAlignment.Left};
    track.ToolTip="已用 "+Percent(disk.Used);
   }
  }
  ShowDisks(r);
  if(r.Tasks.Length>0)Metrics?.Update(r);
 }
 async void RefreshHardware(){
  refresh.IsEnabled=false;updated.Text="正在更新硬件信息…";
  var result=await Inventory.Get(true);
  Stamp(result);
 }
 void Stamp(HardwareResult result){
  var stamp=result.Snapshot?.Updated.LocalDateTime.ToString("MM-dd HH:mm");
  refresh.IsEnabled=!Inventory.Busy;
  updated.Text=!refresh.IsEnabled?"正在更新硬件信息…":result.Warning!=""?result.Warning:
   stamp!=null?stamp+"   ·   型号每周更新，性能实时":"等待设备信息";
  updated.ToolTip="型号和设备清单每 7 天更新一次。活动率、读写总速率约 2 秒更新一次。"+
   (stamp==null?"":"\n上次更新 "+stamp);
 }
 void ShowDisks(Reading r){
  Stamp(Inventory.Current);
  var entries=DiskLabels.Rows(r).ToArray();
  var keys=entries.Select(x=>x.Label).ToArray();
  if(!ReferenceEquals(shown,r.Hardware)||!diskKeys.SequenceEqual(keys)||live.Count==0){
   var scroll=physical.Parent as C.ScrollViewer;
   var offset=scroll?.VerticalOffset??0;
   diskKeys=keys;shown=r.Hardware;physical.Children.Clear();live.Clear();
   if(keys.Length==0)Label(physical,"暂未取得磁盘性能数据",13,Soft,12);
   foreach(var disk in entries){
    var info=DiskLabels.For(disk.Label,r.Hardware);
    var row=Stack(true);
    var plate=Add(physical,new C.Border{Child=row,Height=43,BorderBrush=B(Line),BorderThickness=new W.Thickness(0,0,0,1)});
    plate.ToolTip=$"磁盘 {disk.Label}   ·   {info.Medium}\n{info.Model}";
    var id=Add(row,Stack());id.Width=111;
    var parts=disk.Label.Split(' ',2);
    Label(id,"磁盘 "+parts[0],13,Ink,3,true,106);
    Label(id,parts.Length>1?parts[1]:"—",12,Soft,0,false,106);
    var model=Add(row,Stack());model.Width=148;
    Label(model,info.Medium,12,info.Medium=="SSD"?Mint:Indigo,3,true,145);
    Label(model,info.Model,12,Soft,0,false,145);
    live.Add((Label(row,"—",13,Ink,11,true,72),Label(row,"—",12,Ink,12,false,102)));
   }
   if(offset>0)scroll.ScrollToVerticalOffset(offset);
  }
  for(int i=0;i<entries.Length;i++){
   var d=entries[i];
   live[i].Busy.Text=Percent(d.Busy);
   live[i].Speed.Text=d.Rate.HasValue?d.Rate.Value.ToString("0.##")+" MiB/s":"—";
  }
 }
 internal C.Button HardwareButton=>hardware;
 internal void OpenHardwareForCheck()=>hardware.RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
 public static void Test(){
  File.WriteAllText("capacity-check.txt",GraphicsMemory.Capacity.ToString());
  string dir=Path.Combine(Path.GetTempPath(),"LumiHealth-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(dir);
  bool enabled=true;
  var h=new Health(true,v=>{enabled=v;return new Preferences{Logging=v}.Save(dir);});
  using var sampler=new Sampler();var j=new Journal(dir);
  var first=sampler.Poll(true);h.Display(first,"等待采样");
  Thread.Sleep(1200);var r=sampler.Poll(true);
  if(r.Cpu is null or <0 or >100||r.Ram is null or <=0 or >100||!r.Tasks.Any(t=>t.Cpu!=null))throw new Exception("missing metrics");
  j.Append(r with{Time=r.Time.AddDays(-8)});j.Append(r);
  var file=Directory.GetFiles(dir,"*.jsonl").Single();
  var json=File.ReadAllText(file);
  if(json.Contains("Tasks")||json.Contains("Name")||json.Contains("Drive"))throw new Exception("privacy");
  File.WriteAllText("metrics.txt",$"{r.Extra} perGPU={r.Tasks.Count(t=>t.Gpu!=null)} perDisk={r.Tasks.Count(t=>t.Io!=null)}");h.Display(r,"已记录 "+r.Time.ToString("HH:mm"));
  bool reached=false;h.Hardware=()=>reached=true;
  h.OpenHardwareForCheck();
  if(!reached)throw new Exception("Hardware route");
  h.log.RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
  if(enabled||Preferences.Read(dir).Logging)throw new Exception("opt out");
  var before=new FileInfo(file).Length;
  j.Append(r,Preferences.Read(dir).Logging);
  if(new FileInfo(file).Length!=before)throw new Exception("log disabled");
  h.log.RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
  if(sampler.Poll(true,includeTasks:false).Tasks.Length>0)throw new Exception("Unexpected process list");
  HardwareCacheCheck.Run(dir);
  var overview=new HardwareOverview();
  HardwareCacheCheck.UseSample(h,overview);
  overview.Read().GetAwaiter().GetResult();
  if(!overview.ShowingHardware)throw new Exception("Hardware overview");
  h.refresh.RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
  r=HardwareCacheCheck.Sample(r);
  h.Display(r,"已记录 "+r.Time.ToString("HH:mm"));
  if(h.diskKeys.Length!=2||h.diskKeys[0]!="0 C: D:"||h.live[0].Busy.Text!=Percent(7.5))throw new Exception("Disk activity");
  var ui=h.ContentAsElement();ui.Measure(new W.Size(900,700));ui.Arrange(new W.Rect(ui.DesiredSize));ui.UpdateLayout();
  var img=new RenderTargetBitmap((int)Math.Ceiling(ui.ActualWidth),(int)Math.Ceiling(ui.ActualHeight),96,96,M.PixelFormats.Pbgra32);img.Render(ui);
  var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));using var f=File.Create("体检室预览.png");enc.Save(f);
  File.WriteAllText("health-check.txt",$"PASS CPU={r.Cpu:F1}% RAM={r.Ram:F1}% drives={r.Drives.Length} processes={r.Tasks.Length} net={r.Down}/{r.Up} disk cache, hardware, retention, privacy, preferences");
 }
}




