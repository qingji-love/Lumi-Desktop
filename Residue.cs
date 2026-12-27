using W=System.Windows;
using C=System.Windows.Controls;
using System.Text.RegularExpressions;
static class Residue{
 public static IEnumerable<string> Names(string display){
  var baseName=Regex.Replace(display,@"(?i)\s+(?:v?\d+[\d.]*.*|version\s.*|\((?:x64|x86|64-bit|32-bit)\))$","").Trim();
  foreach(string s in new[]{display,baseName}.Distinct(StringComparer.OrdinalIgnoreCase)){
   if(s.Length<3||s.Length>100||s!=s.Trim()||s.Contains("..")||s.EndsWith('.')||s.IndexOfAny(Path.GetInvalidFileNameChars())>=0||s.Contains('~'))continue;
   if(new[]{"Microsoft","Windows","Google","Adobe","Apple","Mozilla","Tencent","NVIDIA","AMD","Intel","Programs","Temp","Packages","Users","Common","Application Data","LumiPet","Cache","Logs","DiscordCanaryUpdater","System","Local","Roaming","Documents","Downloads","Public","Data"}.Contains(s,StringComparer.OrdinalIgnoreCase))continue;
   yield return s;
  }
 }
 public static List<SweepItem> Find(string name,string[] roots,CancellationToken token){
  var result=new Dictionary<string,SweepItem>(StringComparer.OrdinalIgnoreCase);var engine=new SweepEngine();
  foreach(var root in roots.Where(r=>!string.IsNullOrWhiteSpace(r)))
   foreach(var n in Names(name)){
    var folder=Path.Combine(root,n);
    if(!Directory.Exists(folder)||!SweepEngine.Safe(folder))continue;
    var todo=new Stack<string>();todo.Push(folder);
    while(todo.TryPop(out var dir)){
     token.ThrowIfCancellationRequested();
     try{
      foreach(var p in Directory.EnumerateFileSystemEntries(dir)){
       token.ThrowIfCancellationRequested();
       var attr=File.GetAttributes(p);
       if((attr&(FileAttributes.System|FileAttributes.ReparsePoint|FileAttributes.Offline))!=0)continue;
       if((attr&FileAttributes.Directory)!=0){
        if(!Regex.IsMatch(Path.GetFileName(p),@"(?i)^(?:user data|profiles?|backup[s]?|saves?|downloads?|documents?|files?|projects?|history|storage|passwords?|plugins?|userdata|bookmarks|extensions|messages?)$"))todo.Push(p);
        continue;
       }
       var ext=Path.GetExtension(p).ToLowerInvariant();
       bool cache=Regex.IsMatch(Path.GetRelativePath(folder,p),@"(?i)(^|\\)(cache|gpuCache|code cache|caches|temp|tmp|crashpad|crashdumps|logs)\\");
       if(!(cache&&ext is ".log" or ".tmp" or ".cache" or ".dmp" or ".etl" or ".temp" ||dir==folder&&ext is ".log" or ".tmp" or ".cache"))continue;
       var row=engine.Scan(p,token).SingleOrDefault();if(row?.Eligible==true)result[p]=row;
      }
     }catch(Exception ex)when(ex is UnauthorizedAccessException or IOException){}
    }
   }
  return result.Values.OrderByDescending(x=>x.Bytes).ToList();
 }
 internal static void Preview(){
  Review(null,"示例软件",[new(@"C:\示例软件\Cache\preview.cache","示例",234567,0,false),new(@"C:\示例软件\Logs\app.log","示例",34567,0,false)],true);
 }
 public static void Review(W.Window owner,string name,List<SweepItem> files,bool preview=false){
  var win=new W.Window{Owner=owner,Title="卸载后检查",WindowStartupLocation=W.WindowStartupLocation.CenterOwner,Width=760,Height=520,MinWidth=580,MinHeight=380,Background=System.Windows.Media.Brushes.GhostWhite,FontFamily=new("Microsoft YaHei UI"),FontSize=14};
  foreach(var f in files)f.Picked=false;
  var panel=new C.DockPanel{Background=System.Windows.Media.Brushes.GhostWhite,Margin=new(20)};win.Content=panel;
  var head=new C.StackPanel();C.DockPanel.SetDock(head,C.Dock.Top);panel.Children.Add(head);
  head.Children.Add(Easy.Text(name+"  ·  可能的残留",20,true));
  head.Children.Add(Easy.Text("按目录和后缀推测。请核对路径，其他版本可能仍在使用这些文件。",13));
  var bottom=Easy.Row();bottom.Margin=new(0,10,0,0);C.DockPanel.SetDock(bottom,C.Dock.Bottom);panel.Children.Add(bottom);
  var list=new C.ListBox{ItemsSource=files,SelectionMode=C.SelectionMode.Single,Margin=new(0,12,0,0)};
  panel.Children.Add(list);
  var status=Easy.Text("");status.Width=310;
  var commit=Easy.Button("移入清理暂存区",()=>{});
  void Count(){
   var picked=files.Where(x=>x.Picked).ToList();
   status.Text=$"{files.Count} 项   ·   已选 {picked.Count} 项   {SweepItem.Format(picked.Sum(x=>x.Bytes))}";
   commit.IsEnabled=picked.Count>0;
  }
  list.ItemTemplate=(W.DataTemplate)W.Markup.XamlReader.Parse("""
   <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
    <CheckBox IsChecked="{Binding Picked, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}" Margin="6" VerticalContentAlignment="Center">
     <StackPanel Margin="6,0"><StackPanel Orientation="Horizontal"><TextBlock Text="{Binding Name}" FontWeight="SemiBold"/><TextBlock Text="{Binding Size}" Margin="18,0" Foreground="#674692"/></StackPanel><TextBlock Text="{Binding File}" Foreground="#716584" FontSize="12"/></StackPanel>
    </CheckBox>
   </DataTemplate>
   """);
  list.AddHandler(C.Primitives.ButtonBase.ClickEvent,new W.RoutedEventHandler((_,_)=>win.Dispatcher.InvokeAsync(Count)),true);
  bottom.Children.Add(Easy.Button("全选 / 取消",()=>{bool set=files.Any(x=>!x.Picked);foreach(var x in files)x.Picked=set;list.Items.Refresh();Count();}));
  bottom.Children.Add(status);bottom.Children.Add(commit);bottom.Children.Add(Easy.Button("跳过",()=>win.Close()));Count();
  bool moving=false;win.Closing+=(_,e)=>e.Cancel=moving;
  commit.Click+=async(_,_)=>{
   var chosen=files.Where(x=>x.Picked).ToList();
   if(chosen.Count==0||W.MessageBox.Show(win,$"确认移动所选 {chosen.Count} 个文件？\n可在文件小助手 → 清理暂存区恢复。永久删除后才能释放空间。","确认清理",W.MessageBoxButton.YesNo,W.MessageBoxImage.Warning,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
   moving=true;panel.IsEnabled=false;
   var moved=await Task.Run(()=>{var done=new List<SweepItem>();var engine=new SweepEngine();foreach(var f in chosen)try{engine.Hold(f);done.Add(f);}catch{}return done;});
   Maintenance.Log("卸载残留移入暂存区",moved.Count);
   moving=false;panel.IsEnabled=true;
   W.MessageBox.Show(win,$"已暂存 {moved.Count} 项，跳过 {chosen.Count-moved.Count} 项。占用、路径或内容变化可能导致跳过。");
   foreach(var x in moved)files.Remove(x);list.Items.Refresh();Count();if(files.Count==0)win.Close();
  };
  foreach(C.Button b in bottom.Children.OfType<C.Button>()){b.Padding=new(12,6,12,6);b.Background=System.Windows.Media.Brushes.Lavender;b.BorderThickness=new(0);}
  if(preview){
   panel.Width=700;panel.Height=420;panel.Measure(new W.Size(740,460));panel.Arrange(new W.Rect(0,0,740,460));panel.UpdateLayout();
   var img=new W.Media.Imaging.RenderTargetBitmap(740,460,96,96,W.Media.PixelFormats.Pbgra32);img.Render(panel);
   var enc=new W.Media.Imaging.PngBitmapEncoder();enc.Frames.Add(W.Media.Imaging.BitmapFrame.Create(img));using var f=File.Create("卸载残留.png");enc.Save(f);
   if(commit.IsEnabled)throw new Exception("default selection");
   ((C.Button)bottom.Children[0]).RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
   if(!commit.IsEnabled||files.Any(x=>!x.Picked))throw new Exception("select leftovers");
   win.Close();return;
  }
  win.ShowDialog();
 }
}
