using W=System.Windows;
using C=System.Windows.Controls;
using static ToolVisuals;
using M=System.Windows.Media;
using Bmp=System.Windows.Media.Imaging;

// This is a separate health page. It never opens the startup list or other tools.
sealed class HardwareOverview:C.UserControl{
 readonly C.StackPanel body=new();
 readonly C.TextBlock subtitle=Text("",13,false,"#BCCDE6"),status=Text("",13,false,"#C6B8FF");
 readonly C.Button picture=new(){Content="复制整图",IsEnabled=false},save=new(){Content="保存 PNG",IsEnabled=false};
 readonly C.Button refresh=new(){Content="刷新硬件"},copy=new(){Content="复制文字",IsEnabled=false};
 readonly C.ScrollViewer view=new(){Height=532,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=C.ScrollBarVisibility.Disabled};
 string[] entries=[];
 bool reading;
 internal IHardwareInventory Inventory{get;set;}=DiskLabels.Store;
 internal bool ShowingHardware=>!reading&&entries.Length>0;
 public HardwareOverview(){
  Width=794;
  var root=new C.StackPanel();Content=root;
  var head=new C.DockPanel{Height=86};root.Children.Add(head);
  var actions=Row();actions.VerticalAlignment=W.VerticalAlignment.Center;
  C.DockPanel.SetDock(actions,C.Dock.Right);head.Children.Add(actions);
  foreach(var b in new[]{refresh,copy,picture,save}){b.Margin=new(9,0,0,0);actions.Children.Add(b);}
  picture.Background=B("#5058AB");picture.Foreground=M.Brushes.White;
  picture.Click+=(_,_)=>Export(false);save.Click+=(_,_)=>Export(true);
  var label=new C.StackPanel{VerticalAlignment=W.VerticalAlignment.Center};head.Children.Add(label);
  label.Children.Add(Text("硬件概览",22,true));label.Children.Add(subtitle);subtitle.Margin=new W.Thickness(0,5,0,0);
  view.Content=body;
  root.Children.Add(view);
  status.Margin=new W.Thickness(0,14,0,0);status.TextWrapping=W.TextWrapping.Wrap;root.Children.Add(status);
  Loaded+=async(_,_)=>await Read();
  refresh.Click+=async(_,_)=>await Read(true);
  copy.Click+=(_,_)=>{
   try{W.Clipboard.SetText(string.Join("\n",entries));status.Text="已复制硬件信息。";}
   catch(System.Runtime.InteropServices.ExternalException){status.Text="剪贴板正在使用，请稍后重试。";}
  };
 }
 internal async Task Read(bool force=false){
  if(reading)return;
  reading=true;refresh.IsEnabled=picture.IsEnabled=save.IsEnabled=copy.IsEnabled=false;refresh.Content="读取中…";
  subtitle.Text=force?"正在更新硬件信息…":"正在读取硬件信息…";
  status.Text="";
  if(entries.Length==0)Message("正在读取硬件信息…");
  try{
   var result=await Inventory.Get(force);
   var snapshot=result.Snapshot;
   subtitle.Text=snapshot==null?"暂时无法读取硬件信息":$"{snapshot.Updated.LocalDateTime:yyyy-MM-dd HH:mm} 更新   ·   缓存 7 天，到期后打开时刷新";
   status.Text=string.IsNullOrEmpty(result.Warning)?"刷新会同步更新体检室中的设备信息。磁盘健康状态为 Windows 在更新时的报告。":result.Warning;
   entries=snapshot?.Specs??[];Render();
  }finally{
   reading=false;refresh.Content="刷新硬件";refresh.IsEnabled=true;picture.IsEnabled=save.IsEnabled=copy.IsEnabled=entries.Length>0;
  }
 }
 internal void DemoSpecs(string info){
  entries=info.Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
  subtitle.Text="硬件概览预览";Render();
 }
 void Message(string label){
  body.Children.Clear();var message=Text(label,15,true);message.Margin=new W.Thickness(24,48,0,0);body.Children.Add(message);
 }
 void Render(){
  body.Children.Clear();view.ScrollToTop();
  if(entries.Length==0){Message("没有可显示的硬件信息，请检查 Windows 管理服务后重试。");return;}
  body.Children.Add(Sheet(772));
 }
 C.Border Sheet(double paperWidth=1008){
  var sheet=new C.StackPanel{Width=paperWidth};
  var sky=new C.Grid{Height=100,ClipToBounds=true,Background=B("#152341")};
  sky.Children.Add(new C.Image{Source=SectorArt.Survey(),Stretch=M.Stretch.UniformToFill});
  sky.Children.Add(new C.Image{Source=SectorTerrain.Draw(0),Height=140,Margin=new(0,-20,26,-20),HorizontalAlignment=W.HorizontalAlignment.Right});
  var stamp=new C.StackPanel{VerticalAlignment=W.VerticalAlignment.Center,Margin=new(28,0,0,0)};
  stamp.Children.Add(Text("L U M I     /     S Y S T E M    P R O F I L E",11,true,"#BCCBFF"));
  var title=Text("整机配置",24,true,"#FFFFFF");title.Margin=new(0,6,0,0);stamp.Children.Add(title);
  sky.Children.Add(stamp);sheet.Children.Add(sky);
  var columns=new C.Primitives.UniformGrid{Columns=2,Rows=1,Margin=new(14,10,14,16)};
  var left=new C.StackPanel();var right=new C.StackPanel();columns.Children.Add(left);columns.Children.Add(right);
  sheet.Children.Add(columns);
  string[] order=["处理器","显卡","内存","磁盘","主板","固件","系统","网卡"];
  foreach(var group in entries.GroupBy(x=>x.Split("    ")[0]).OrderBy(x=>Array.IndexOf(order,x.Key))){
   string key=group.Key;
   var col=key is "处理器" or "内存" or "主板" or "系统"?left:right;
   var box=new C.Grid{Margin=new(12,0,12,0)};
   box.ColumnDefinitions.Add(new C.ColumnDefinition{Width=new(44)});box.ColumnDefinitions.Add(new C.ColumnDefinition());
   var badge=Symbol(key switch{"磁盘"=>"\uEDA2","系统"=>"\uE80F","网卡"=>"\uE839","显卡"=>"\uE7F4","处理器"=>"\uE950","内存"=>"\uE964","主板"=>"\uE977",_=>"\uE946"},"#EBEFFF","#475BA5",34);
   badge.VerticalAlignment=W.VerticalAlignment.Top;badge.Margin=new(0,16,0,0);box.Children.Add(badge);
   var lines=new C.StackPanel{Margin=new(4,12,0,12)};
   lines.Children.Add(Text(key+(group.Count()>1?"  × "+group.Count():""),14,true,"#354883"));
   foreach(string item in group){
    var detail=Text(item[key.Length..].Trim().Replace("    ","  ·  "),14,false,"#1C2943");
    detail.TextWrapping=W.TextWrapping.Wrap;detail.TextTrimming=W.TextTrimming.None;detail.Margin=new(0,4,0,0);lines.Children.Add(detail);
   }
   C.Grid.SetColumn(lines,1);box.Children.Add(lines);
   col.Children.Add(new C.Border{Child=box,BorderBrush=B("#E2E8F6"),BorderThickness=new(0,0,0,1)});
  }
  return new C.Border{Child=sheet,Background=M.Brushes.White,Width=paperWidth};
 }
 internal Bmp.BitmapSource Picture(){
  var page=Sheet();
  page.Measure(new W.Size(1008,double.PositiveInfinity));
  double height=Math.Ceiling(page.DesiredSize.Height);
  page.Arrange(new W.Rect(0,0,1008,height));page.UpdateLayout();
  var bitmap=new Bmp.RenderTargetBitmap(2016,checked((int)height*2),192,192,M.PixelFormats.Pbgra32);
  bitmap.Render(page);bitmap.Freeze();return bitmap;
 }
 void Export(bool toFile){
  try{
   if(!toFile){W.Clipboard.SetImage(Picture());status.Text="完整配置图已复制，可直接粘贴。";return;}
   var dialog=new Microsoft.Win32.SaveFileDialog{Filter="PNG 图片|*.png",FileName="整机配置-"+DateTime.Now.ToString("yyyyMMdd"),DefaultExt=".png"};
   if(dialog.ShowDialog(W.Window.GetWindow(this))!=true)return;
   var enc=new Bmp.PngBitmapEncoder();enc.Frames.Add(Bmp.BitmapFrame.Create(Picture()));
   using var output=dialog.OpenFile();enc.Save(output);status.Text="整机配置图已保存。";
  }catch(Exception ex){status.Text="导出失败，请检查保存路径或剪贴板。"+ex.Message;}
 }
}
