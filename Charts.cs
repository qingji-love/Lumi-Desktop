using W=System.Windows;
using C=System.Windows.Controls;
using M=System.Windows.Media;
using S=System.Windows.Shapes;
sealed partial class Processes{
 readonly List<Reading> samples=new();
 readonly string[] tones={"#8ECBFF","#C6DEFF","#90CFFF","#A4D6FF","#BAD9FF"};
 readonly int[] columns={2,3,4,5,6};
 readonly C.TextBlock[] numbers=new C.TextBlock[5],details=new C.TextBlock[5];
 readonly C.Canvas[] plots=new C.Canvas[5];
 readonly C.Border[] plates=new C.Border[5];
 static M.SolidColorBrush Ink(string value)=>(M.SolidColorBrush)new M.BrushConverter().ConvertFromString(value);
 sealed class Heat(int column):System.Windows.Data.IValueConverter{
  public object Convert(object value,Type type,object parameter,System.Globalization.CultureInfo culture){
   if(value is not double n||n<=0)return M.Brushes.Transparent;
   double max=column switch{2=>30,3=>1800,4=>30,5=>50,_=>3500};
   byte a=(byte)(8+Math.Sqrt(Math.Min(1,n/max))*43);
   var brush=new M.SolidColorBrush(M.Color.FromArgb(a,142,203,255));brush.Freeze();return brush;
  }
  public object ConvertBack(object v,Type type,object p,System.Globalization.CultureInfo c)=>throw new NotSupportedException();
 }
 void AddHeat(){
  for(int i=2;i<=6;i++){
   var style=new W.Style(typeof(C.DataGridCell),(W.Style)grid.Resources[typeof(C.DataGridCell)]);
   var key=new[]{"","","Cpu","Ram","IO","GPU","Video"}[i];
   style.Setters.Add(new W.Setter(C.Control.BackgroundProperty,new System.Windows.Data.Binding(key){Converter=new Heat(i)}));
   grid.Columns[i].CellStyle=style;
  }
 }
 void InitCards(C.Primitives.UniformGrid row){
  for(int i=0;i<5;i++){
   int j=i;var stack=new C.StackPanel();
   var content=new C.Grid();content.Children.Add(stack);
   var tile=plates[i]=new C.Border{Background=M.Brushes.Transparent,BorderThickness=new W.Thickness(0,0,0,1),Padding=new W.Thickness(6,5,6,6),Child=content,Cursor=System.Windows.Input.Cursors.Hand};
   row.Children.Add(tile);
   C.TextBlock Text(string label,int size,string color){
    var t=new C.TextBlock{Text=label,Foreground=Ink(color),FontSize=size,FontWeight=size>12?W.FontWeights.SemiBold:W.FontWeights.Normal};
    stack.Children.Add(t);return t;
   }
   Text(new[]{"✦  CPU","✦  内存","✦  磁盘","✦  GPU","✦  专用显存"}[i],13,tones[i]);
   numbers[i]=Text("—",22,"#F1F6FF");details[i]=Text("正在采样",12,"#BCCDE6");
   var c=plots[i]=new C.Canvas{Width=130,Height=42,ClipToBounds=true,Margin=new W.Thickness(0,7,0,0)};content.Children.Add(new C.Viewbox{Child=c,Width=78,HorizontalAlignment=W.HorizontalAlignment.Right,VerticalAlignment=W.VerticalAlignment.Center});
   tile.ToolTip="最近 30 次采样 · "+(i==4?"按总容量缩放，未知时按峰值":"纵轴 0–100%")+" · 点击按"+new[]{"CPU","内存","进程 I/O","GPU","显存"}[i]+"降序排列";
   tile.MouseLeftButtonUp+=(_,_)=>{index=columns[j];descending=true;Draw();};
  }
  Highlight();
 }
 void Highlight(){
  for(int i=0;i<5;i++)plates[i].BorderBrush=index==columns[i]?Ink("#8ECBFF"):Ink("#2EDAEAFF");
 }
 C.StackPanel rates;
 void Plot(Reading r){
  rates.Children.Clear();
  foreach(var disk in DiskLabels.Rows(r)){
   var line=new C.StackPanel();
   var info=DiskLabels.For(disk.Label,r.Hardware);
   var name=new C.TextBlock{Text=$"磁盘 {disk.Label}   {info.Medium}",FontWeight=W.FontWeights.SemiBold,FontSize=12,Foreground=Ink("#8ECBFF")};
   line.Children.Add(name);
   line.Children.Add(new C.Viewbox{Width=138,Height=16,HorizontalAlignment=W.HorizontalAlignment.Left,Stretch=M.Stretch.Uniform,StretchDirection=C.StretchDirection.DownOnly,Child=new C.TextBlock{Text=info.Model,FontSize=11,Foreground=Ink("#BCCDE6")}});
   line.Children.Add(new C.TextBlock{Text=(disk.Busy?.ToString("F1")??"—")+"%  ·  "+(disk.Rate?.ToString("F2")??"—")+" MiB/s",FontSize=12,Foreground=Ink("#BCCDE6")});
   var cell=new C.Border{Background=M.Brushes.Transparent,Padding=new W.Thickness(8,4,8,4),CornerRadius=new W.CornerRadius(10),Width=156,Height=62,VerticalAlignment=W.VerticalAlignment.Top,Margin=new W.Thickness(3,0,5,0),Child=line,ToolTip=$"磁盘 {disk.Label} · {info.Medium}\n{info.Model}\n活动率 · 读写总速率"};
   rates.Children.Add(cell);
  }
  if(samples.Count>0&&(r.Time-samples[^1].Time).TotalSeconds>8)samples.Clear();
  samples.Add(r);if(samples.Count>30)samples.RemoveAt(0);
  double? Metric(Reading s,int i)=>i switch{0=>s.Cpu,1=>s.Ram,2=>s.Extra.Active,3=>s.Extra.Gpu,_=>s.Extra.Vram/1073741824d};
  for(int i=0;i<5;i++){
   var val=Metric(r,i);var area=plots[i];area.Children.Clear();
   numbers[i].Text=val.HasValue?val.Value.ToString(i==4?"0.00":"0.0")+(i==4?" GiB":"%"):"—";
   details[i].Text=i switch{0=>Environment.ProcessorCount+" 个逻辑处理器",1=>$"{(r.Total-r.Free)/1073741824d:F1} / {r.Total/1073741824d:F1} GiB",2=>r.Extra.Disk is double d?$"{d/1048576:F1} MiB/s":"等待读写计数",3=>"最忙引擎",_=>GraphicsMemory.Capacity>0?$"总容量 {GraphicsMemory.Capacity/1073741824d:0.#} GiB":"总容量未知"};
   var pen=Ink(tones[i]);
   for(int y=0;y<=40;y+=10)area.Children.Add(new S.Line{X1=0,X2=130,Y1=y,Y2=y,Stroke=pen,Opacity=.12});
   var max=i==4?GraphicsMemory.Capacity>0?GraphicsMemory.Capacity/1073741824d:Math.Max(1,(samples.Max(x=>Metric(x,i))??0)*1.18):100;
   var points=new M.PointCollection();
   void Segment(){
    if(points.Count==0)return;
    var fill=new M.PointCollection(points){new W.Point(points[^1].X,41),new W.Point(points[0].X,41)};
    area.Children.Add(new S.Polygon{Points=fill,Fill=pen,Opacity=.14});
    area.Children.Add(new S.Polyline{Points=points,Stroke=pen,StrokeThickness=1.8,StrokeLineJoin=M.PenLineJoin.Round});
    points=new();
   }
   for(int k=0;k<samples.Count;k++){
    var n=Metric(samples[k],i);if(n==null){Segment();continue;}
    points.Add(new W.Point(127-(samples.Count-k-1)*4.29,39-36*Math.Clamp(n.Value/max,0,1)));
   }
   if(points.Count>0){var dot=new S.Ellipse{Width=5,Height=5,Fill=pen};C.Canvas.SetLeft(dot,points[^1].X-2.5);C.Canvas.SetTop(dot,points[^1].Y-2.5);area.Children.Add(dot);}
   Segment();
  }
 }
}
