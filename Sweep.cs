using W=System.Windows;
using C=System.Windows.Controls;
using M=System.Windows.Media;
using System.Diagnostics;
sealed partial class Sweep:C.UserControl{
 const string Ui="""
 <StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"  TextElement.Foreground="#F1F6FF">
  <StackPanel.Resources>
   <Style x:Key="quiet" TargetType="TextBlock"><Setter Property="Foreground" Value="#BCCDE6"/><Setter Property="FontSize" Value="13"/><Setter Property="VerticalAlignment" Value="Center"/><Setter Property="TextTrimming" Value="CharacterEllipsis"/></Style>
  </StackPanel.Resources>
  <DockPanel Height="40">
   <Button DockPanel.Dock="Right" x:Name="vault" Content="清理暂存区"/>
   <StackPanel x:Name="tabs" Orientation="Horizontal"/>
  </DockPanel>
  <Border x:Name="range" Background="#08DEEDFF" CornerRadius="14" Padding="12,11" Margin="0,12">
   <DockPanel Height="36">
    <Button x:Name="scan" DockPanel.Dock="Right" Background="#1F8ECBFF" BorderBrush="#73B2DCFF" Foreground="White" Content="开始扫描" Width="109"/>
    <ComboBox x:Name="drives" DockPanel.Dock="Left" Width="151" VerticalContentAlignment="Center" Padding="9,4"/>
    <Button DockPanel.Dock="Left" x:Name="multi" Content="多选盘符" Margin="7,0"/>
    <Button DockPanel.Dock="Left" x:Name="browse" Content="文件夹…"/>
    <Button DockPanel.Dock="Left" x:Name="pick" Content="文件…" Margin="7,0"/>
    <TextBlock x:Name="path" Style="{StaticResource quiet}" Margin="4,0,12,0"/>
   </DockPanel>
  </Border>
  <StackPanel x:Name="security" Visibility="Collapsed" Height="442"/>
  <StackPanel x:Name="intro">
   <Border Background="#258ECBFF" CornerRadius="16" Padding="24,20" Margin="0,4,0,15">
    <StackPanel>
     <TextBlock Text="先看空间花在哪儿，再决定清理什么" FontWeight="Bold" FontSize="20" Foreground="#A8D4FF"/>
     <TextBlock Text="选择全盘、多个分区、文件夹或文件，按用途整理文件，查看占用、时间和处理建议。" Margin="0,8,0,0"/>
    </StackPanel>
   </Border>
   <Border Background="#08DEEDFF" CornerRadius="16" Padding="24,21">
    <StackPanel>
     <TextBlock Text="01    按类型看占用" FontSize="16" FontWeight="Bold"/>
     <TextBlock Text="区分项目工程、设计素材、视频、AI 模型和临时缓存，按大小列出各类文件。" Style="{StaticResource quiet}" Margin="33,6,0,22"/>
     <TextBlock Text="02    点开分类看明细" FontSize="16" FontWeight="Bold"/>
     <TextBlock Text="查看文件名、原路径、创建日期和距上次访问的时间，按名称或目录筛选。" Style="{StaticResource quiet}" Margin="33,6,0,22"/>
     <TextBlock Text="03    勾选后移入清理暂存区" FontSize="16" FontWeight="Bold"/>
     <TextBlock Text="默认不勾选。暂存后能还原，确认不需要再永久删除。系统与应用组件仅统计。" Style="{StaticResource quiet}" Margin="33,6,0,0"/>
    </StackPanel>
   </Border>
  </StackPanel>
  <StackPanel x:Name="overview" Visibility="Collapsed">
   <Border Background="#258ECBFF" CornerRadius="12" Padding="15,12">
    <StackPanel>
     <TextBlock x:Name="headline" FontSize="16" FontWeight="Bold" Foreground="#A8D4FF"/>
     <TextBlock x:Name="analysis" Style="{StaticResource quiet}" Margin="0,5,0,0"/>
    </StackPanel>
   </Border>
   <DockPanel Height="41"><TextBlock Text="先看可清理项   ·   点击查看文件  ›" Style="{StaticResource quiet}" DockPanel.Dock="Right"/><TextBlock x:Name="scope" FontSize="14" FontWeight="SemiBold" TextTrimming="CharacterEllipsis" VerticalAlignment="Center"/></DockPanel>
   <ScrollViewer x:Name="scroll" VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled" Height="333"><StackPanel x:Name="groups"/></ScrollViewer>
  </StackPanel>
  <StackPanel x:Name="detail" Visibility="Collapsed">
   <DockPanel Height="36">
    <Button x:Name="back" DockPanel.Dock="Left" Content="‹  返回" Padding="11,5"/>
    <Button x:Name="all" DockPanel.Dock="Right" Padding="10,4" Content="全选本类"/>
    <TextBox x:Name="search" DockPanel.Dock="Right" Width="170" Padding="8,5" Margin="8,1" ToolTip="筛选文件名或完整路径"/>
    <TextBlock DockPanel.Dock="Right" Text="查找" Style="{StaticResource quiet}"/>
    <TextBlock x:Name="section" FontSize="16" FontWeight="Bold" Margin="10,0" VerticalAlignment="Center"/>
   </DockPanel>
   <TextBlock x:Name="reason" Style="{StaticResource quiet}" Margin="0,9,0,9"/>
   <DataGrid RowBackground="Transparent" Foreground="#F1F6FF" x:Name="files" Height="194" HeadersVisibility="Column" IsReadOnly="True" SelectionMode="Single" AutoGenerateColumns="False" CanUserAddRows="False" CanUserReorderColumns="False" EnableRowVirtualization="True" Background="#08DEEDFF" BorderThickness="0" ColumnHeaderHeight="32" RowHeight="49" GridLinesVisibility="Horizontal" HorizontalGridLinesBrush="#26C6DFFF" FontSize="14">
    <DataGrid.Resources>
     <Style TargetType="DataGridColumnHeader"><Setter Property="Foreground" Value="#BCCDE6"/><Setter Property="Background" Value="#1E8ECBFF"/><Setter Property="Padding" Value="6,0"/></Style>
     <Style TargetType="CheckBox"><Setter Property="VerticalAlignment" Value="Center"/><Setter Property="HorizontalAlignment" Value="Center"/></Style>
     <Style TargetType="DataGridCell"><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="DataGridCell"><Border Background="{TemplateBinding Background}" Padding="5,0"><ContentPresenter VerticalAlignment="Center"/></Border></ControlTemplate></Setter.Value></Setter></Style>
     <Style TargetType="DataGridRow"><Setter Property="ToolTip" Value="{Binding File}"/></Style>
    </DataGrid.Resources>
    <DataGrid.Columns>
     <DataGridTemplateColumn Header="选" Width="40"><DataGridTemplateColumn.CellTemplate><DataTemplate><CheckBox IsEnabled="{Binding Eligible}" IsChecked="{Binding Picked,Mode=TwoWay,UpdateSourceTrigger=PropertyChanged}"/></DataTemplate></DataGridTemplateColumn.CellTemplate></DataGridTemplateColumn>
     <DataGridTemplateColumn Header="文件名 / 完整路径" SortMemberPath="Name" Width="*"><DataGridTemplateColumn.CellTemplate><DataTemplate><StackPanel><TextBlock Text="{Binding Name}" FontWeight="SemiBold" TextTrimming="CharacterEllipsis"/><TextBlock Text="{Binding File}" Opacity="0.74" FontSize="12" TextTrimming="CharacterEllipsis"/></StackPanel></DataTemplate></DataGridTemplateColumn.CellTemplate></DataGridTemplateColumn>
     <DataGridTextColumn Header="大小" Binding="{Binding Size}" SortMemberPath="Bytes" Width="100"/>
     <DataGridTextColumn Header="创建日期" Binding="{Binding Born}" SortMemberPath="Created" Width="106"/>
     <DataGridTextColumn Header="修改日期" Binding="{Binding Changed}" SortMemberPath="Modified" Width="106"/>
     <DataGridTextColumn Header="上次访问" Binding="{Binding Age}" SortMemberPath="Access" Width="94"/>
    </DataGrid.Columns>
   </DataGrid>
   <Border Padding="12,8" Background="#08DEEDFF" CornerRadius="9" Height="112" Margin="0,7,0,7">
    <DockPanel>
     <Button x:Name="askAI" DockPanel.Dock="Right" Content="问 AI" Margin="6,0,0,0" Padding="9,4" VerticalAlignment="Center" ToolTip="发送扩展名、大小和本地分类，可能计费"/>
     <Button x:Name="open" DockPanel.Dock="Right" Content="打开位置" Padding="9,4" VerticalAlignment="Center"/>
     <StackPanel>
      <TextBlock x:Name="purpose" FontSize="14" FontWeight="SemiBold" TextTrimming="CharacterEllipsis"/>
      <TextBlock x:Name="effect" FontSize="14" Foreground="#FFDAA8" Margin="0,3" TextTrimming="CharacterEllipsis"/>
      <TextBox x:Name="where" Height="35" Padding="0" IsReadOnly="True" Background="Transparent" BorderThickness="0" TextWrapping="Wrap" VerticalScrollBarVisibility="Auto" FontSize="14"/>
      <TextBlock x:Name="times" Style="{StaticResource quiet}" Margin="0,2,0,0"/>
     </StackPanel>
    </DockPanel>
   </Border>
   <DockPanel Height="37">
    <Button x:Name="commit" DockPanel.Dock="Right" Background="#1F8ECBFF" BorderBrush="#73B2DCFF" Foreground="White" Content="暂存所选…"/>
    <Button x:Name="restore" DockPanel.Dock="Right" Margin="0,0,8,0" Content="恢复原位"/>
    <TextBlock x:Name="count" VerticalAlignment="Center" FontWeight="SemiBold"/>
   </DockPanel>
  </StackPanel>
  <TextBlock x:Name="message" Margin="0,9,0,0" Style="{StaticResource quiet}"/>
  <TextBlock x:Name="hint" Margin="0,4,0,0" Style="{StaticResource quiet}"/>
 </StackPanel>
 """;
 readonly SweepEngine engine=new();
 readonly C.DataGrid grid;
 readonly C.ComboBox drives;
 readonly C.TextBox search;
 readonly List<string> roots=[];
 List<SweepItem> results=[],active=[],shown=[];
 string folder,scanned;
 public void ShowHeld(){if(!busy){Btn("vault").RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));}}
 bool busy,inVault;
 CancellationTokenSource token;
 int selected;
 long bytes;
 T At<T>(string name) where T:class=>(T)((C.StackPanel)Content).FindName(name);
 C.Button Btn(string key)=>At<C.Button>(key);
 void Say(string name,string value){var t=At<C.TextBlock>(name);t.Text=value;t.ToolTip=value;}
 void Page(string name){
  if(tab==0){lastPage=name;Easy.Reveal(At<C.StackPanel>(name));}
  foreach(var v in new[]{"overview","detail","intro","security"})At<C.StackPanel>(v).Visibility=v==name?W.Visibility.Visible:W.Visibility.Collapsed;
 }
 readonly bool filing;
 public Action ReturnToFiles;
 public Action Restored;
 public bool Working=>busy;
 int ignored;
 public void Categories(string path,List<SweepItem> rows,int skipped){results=rows;scanned=folder=path;ignored=skipped;Overview();}
 public Sweep(bool filesOnly=false){
  filing=filesOnly;
  Content=W.Markup.XamlReader.Parse(Ui);
  grid=At<C.DataGrid>("files");search=At<C.TextBox>("search");drives=At<C.ComboBox>("drives");
  foreach(var disk in DriveInfo.GetDrives()){
   try{if(disk.DriveType!=DriveType.Fixed||!disk.IsReady)continue;
    roots.Add(disk.Name);drives.Items.Add(disk.Name[..2]+"   "+SweepItem.Format(disk.TotalSize));
   }catch(Exception){}
  }
  InitSecurity();
  drives.Items.Add("全盘 · 固定磁盘");
  drives.SelectionChanged+=(_,_)=>{int i=drives.SelectedIndex;if(i>=0)Choose(i==roots.Count?roots.ToArray():[roots[i]]);};
  if(!filing&&roots.Count>0)drives.SelectedIndex=0;
  Btn("browse").Click+=(_,_)=>{
   var d=new Microsoft.Win32.OpenFolderDialog{Title="选择分析范围"};
   if(d.ShowDialog()==true){Choose([d.FolderName],true);}
  };
  Btn("scan").Click+=async(_,_)=>{if(busy)Cancel();else if(tab==1)await Hunt();};
  Btn("vault").Click+=(_,_)=>{try{Detail(engine.Held(),true);}catch(Exception ex){Say("message",ex.Message);}};
  Btn("back").Click+=(_,_)=>{if(inVault||scanned==null)ReturnToFiles?.Invoke();else Overview();};
  Btn("restore").Click+=async(_,_)=>await Apply(true);
  Btn("commit").Click+=async(_,_)=>await Apply(false);
  Btn("askAI").Click+=async(_,_)=>{if(grid.SelectedItem is SweepItem row)await Advise(row);};
  Btn("open").Click+=(_,_)=>{
   try{if(grid.SelectedItem is SweepItem x)Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe")){UseShellExecute=false,Arguments="/select,\""+(inVault?engine.HeldPath(x):x.File)+"\""});}
   catch{Say("message","目录不可用。");}
  };
  grid.SelectionChanged+=(_,_)=>Explain();
  grid.AddHandler(C.Primitives.ButtonBase.ClickEvent,new W.RoutedEventHandler((_,ev)=>{
   if(ev.OriginalSource is C.CheckBox b&&b.DataContext is SweepItem row){
    grid.SelectedItem=row;row.Picked=b.IsChecked==true;
    selected+=row.Picked?1:-1;bytes+=row.Picked?row.Bytes:-row.Bytes;Tally();
   }
  }),true);
  search.TextChanged+=(_,_)=>Filter();
  Btn("all").Click+=(_,_)=>{
   bool set=shown.Any(x=>x.Eligible&&!x.Picked);
   foreach(var x in shown)x.Picked=x.Eligible&&set;
   grid.Items.Refresh();Recount();
  };
  if(!filing)Say("hint","查杀会读取文件内容。未命中规则不能证明安全。");
 }
 void Target(string path){
  folder=path;Say("path",path);
  if(!busy&&tab==0){Page("intro");Say("hint","按路径、文件类型和系统时间在本机判断，不上传文件内容。");}
 }
 public void Cancel()=>token?.Cancel();
 internal bool SeaScanning{get;private set;}
 void Busy(bool value,bool scan=false){ SeaScanning=value&&scan;
  busy=value;At<C.StackPanel>("tabs").IsEnabled=Btn("pick").IsEnabled=Btn("multi").IsEnabled=At<C.StackPanel>("security").IsEnabled=!value;drives.IsEnabled=Btn("vault").IsEnabled=Btn("browse").IsEnabled=At<C.StackPanel>("detail").IsEnabled=At<C.StackPanel>("overview").IsEnabled=!value;
  Btn("scan").IsEnabled=!value||scan;
  Btn("scan").Content=value&&scan?"取消扫描":"开始扫描";
 }
 static M.SolidColorBrush B(string s)=>(M.SolidColorBrush)new M.BrushConverter().ConvertFromString(s);
 static C.TextBlock Label(string value,int size,string color,bool bold=false)=>new(){Text=value,FontSize=size,Foreground=B(color),FontWeight=bold?W.FontWeights.SemiBold:W.FontWeights.Normal,TextTrimming=W.TextTrimming.CharacterEllipsis,ToolTip=value};
 static string Size(long value)=>SweepItem.Format(value);
 static long Total(IEnumerable<SweepItem> rows)=>rows.Sum(x=>x.Bytes);
 void Overview(){
  Btn("vault").Visibility=W.Visibility.Visible;inVault=false;grid.ItemsSource=null;shown=[];active=[];
  var shell=At<C.StackPanel>("groups");shell.Children.Clear();
  if(scanned==null||folder!=scanned){Page("intro");Target(folder);return;}
  Page("overview");At<C.ScrollViewer>("scroll").ScrollToTop();
  var groups=results.GroupBy(x=>x.Group).Select(g=>(rule:Library.Get(g.Key),items:g.ToList(),size:Total(g))).OrderBy(g=>g.rule.Risk).ThenByDescending(g=>g.size).ToList();
  string Stat(int risk)=>Size(groups.Where(g=>g.rule.Risk==risk).Sum(g=>g.size));
  Say("headline",$"共 {results.Count:N0} 个文件   /   {Size(Total(results))}   ·   {groups.Count} 类");
  Say("analysis",$"先看旧缓存 {Stat(0)}      要核对 {Stat(1)}      建议保留 {Stat(2)}      仅统计 {Stat(3)}");
  Say("scope",scanned);
  var colors=new[]{"#8EF0D0","#FFDAA8","#A8D4FF","#BCCDE6"};
  var bg=new[]{"#258ECBFF","#26FFD4A0","#12AACFFF","#12AACFFF"};
  foreach(var g in groups){
   var rule=g.rule;int risk=rule.Risk;
   var row=new C.StackPanel{Orientation=C.Orientation.Horizontal,Width=685,Height=88};
   var left=new C.StackPanel{Width=197,VerticalAlignment=W.VerticalAlignment.Center};
   left.Children.Add(Label(rule.Name,15,"#F1F6FF",true));
   var stats=Label($"{Size(g.size)}   ·   {g.items.Count:N0} 项",13,"#BCCDE6");stats.Margin=new W.Thickness(0,6,0,0);left.Children.Add(stats);
   var mid=new C.StackPanel{Width=692,VerticalAlignment=W.VerticalAlignment.Center};
   var example=g.items.MaxBy(x=>x.Bytes);
   mid.Children.Add(Label(rule.Purpose,13,"#F1F6FF"));
   var spot=Label("最大文件  "+example.Name+"  ·  "+example.Size,12,"#C6B8FF",true);spot.Margin=new(0,4,0,0);spot.ToolTip=example.File;mid.Children.Add(spot);
   var advice=Label("位置  "+Path.GetDirectoryName(example.File),12,"#BCCDE6");advice.Margin=new W.Thickness(0,6,0,0);mid.Children.Add(advice);mid.Width=383;advice.Width=368;spot.Width=368;
   row.Children.Add(left);row.Children.Add(mid);
   var tag=Label(rule.Badge,12,colors[risk],true);tag.HorizontalAlignment=W.HorizontalAlignment.Center;
   row.Children.Add(new C.Border{Child=tag,Width=90,Padding=new W.Thickness(2,5,2,5),Background=B(bg[risk]),CornerRadius=new W.CornerRadius(10),VerticalAlignment=W.VerticalAlignment.Center});
   var arrow=Label("›",23,"#9B82BD");arrow.Margin=new W.Thickness(17,0,0,0);arrow.VerticalAlignment=W.VerticalAlignment.Center;row.Children.Add(arrow);
   var button=new C.Button{Content=row,Margin=new W.Thickness(0,0,6,7),Padding=new W.Thickness(4,0,4,0)};
   button.Click+=(_,_)=>Detail(g.items,false);shell.Children.Add(button);
  }
  Say("message",$"跳过 {ignored:N0} 个不可读或特殊项目。按逻辑大小汇总，硬链接可能重复，实际可释放空间会有差异。");
  Say("hint","根据路径和扩展名推断用途。建议仅供筛选，项目源文件与个人资料请先核对备份。");
 }
 void Detail(List<SweepItem> items,bool held){
  inVault=held;Btn("vault").Visibility=Btn("back").Visibility=held?W.Visibility.Collapsed:W.Visibility.Visible;Page("detail");
  active=items.OrderByDescending(x=>x.Bytes).ToList();foreach(var x in active)x.Picked=false;
  var g=Library.Get(items.FirstOrDefault()?.Group??"");
  Say("section",held?"清理暂存区":g.Name+"   ·   "+g.Badge);
  Say("reason",held?"只显示已暂存的清理文件。恢复不会覆盖原目录中的同名文件。":g.Purpose+"  "+g.Advice);
  Btn("restore").Visibility=held?W.Visibility.Visible:W.Visibility.Collapsed;
  Btn("commit").Content=held?"永久删除所选…":"暂存所选…";
  Btn("commit").Background=B(held?"#AD4057":"#268ECBFF");
  search.Clear();Filter();
  Say("message",held?"永久删除会跳过回收站。":"上次访问可能由后台程序触发，也可能未更新，不能据此断定实际闲置时长。");
  Say("hint",held?"按原路径恢复。原目录已移走或同名文件存在时会跳过。":"只操作已勾选项。暂存后仍占用空间，只有从清理暂存区永久删除才释放空间。");
 }
 void Filter(){
  string text=search.Text.Trim();
  foreach(var x in active)x.Picked=false;
  shown=text.Length==0?active:active.Where(x=>x.File.Contains(text,StringComparison.OrdinalIgnoreCase)).ToList();
  grid.ItemsSource=shown;grid.SelectedIndex=shown.Count>0?0:-1;
  if(shown.Count>0)grid.ScrollIntoView(shown[0]);
  Btn("all").IsEnabled=shown.Any(x=>x.Eligible);Explain();Recount();
 }
 void Explain(){
  Btn("askAI").IsEnabled=Btn("open").IsEnabled=grid.SelectedItem!=null;
  Say("effect","");At<C.TextBox>("where").Text="";
  if(shown.Count==0||grid.SelectedItem is not SweepItem x||!shown.Contains(x)){Btn("askAI").IsEnabled=Btn("open").IsEnabled=false;At<C.TextBox>("where").ToolTip=null;Say("purpose",active.Count==0?"暂无文件":"选择一行查看用途与路径");Say("times","");return;}
  var note=Plain.Explain(x);
  Say("purpose",Plain.Origin(x.File)+"  ·  "+note.use);
  Say("effect",x.Eligible?note.effect:"系统或安装目录，仅统计。请用软件商店管理，勿单独删除。");
  var where=At<C.TextBox>("where");where.Text=x.File;where.ToolTip=x.File;where.ScrollToHome();
  Say("times",$"创建 {x.Born}    修改 {x.Changed}    上次访问 {x.Last}    {x.Size}");
 }
 void Recount(){selected=0;bytes=0;foreach(var x in shown)if(x.Picked){selected++;bytes+=x.Bytes;}Tally();}
 void Tally(){
  Say("count",$"显示 {shown.Count:N0} 项    ·    勾选 {selected:N0} 项   /   {Size(bytes)}");
  Btn("all").Content=selected==shown.Count&&selected>0?"取消全选":search.Text.Length>0?"全选筛选项":"全选本类";
  foreach(string id in new[]{"commit","restore"}){Btn(id).IsEnabled=selected>0;Btn(id).Opacity=selected>0?1:.48;}
 }
 async Task Apply(bool restore){
  var chosen=shown.Where(x=>x.Eligible&&x.Picked).ToArray();if(chosen.Length==0||busy)return;
  bool held=inVault;
  var verb=held?(restore?"恢复到原位置，跳过同名文件":"永久删除，无法撤销"):"移动到同盘清理暂存区，原位置将不再有这些文件";
  string caution=!held&&chosen.Any(x=>Library.Get(x.Group).Risk>=2)?"含建议保留或用途不明的文件。请先确认备份，移动后项目或软件可能无法打开。\n":"";
  var message=$"{caution}{chosen.Length:N0} 项，共 {Size(Total(chosen))}。\n{verb}。\n\n"+string.Join("\n",chosen.Take(4).Select(x=>x.File))+(chosen.Length>4?"\n…":"");
  if(W.MessageBox.Show(W.Window.GetWindow(this),message,"核对所选文件",W.MessageBoxButton.YesNo,W.MessageBoxImage.Warning,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
  Busy(true);Say("message","正在逐项核对文件…");
  try{
   var ok=await Task.Run(()=>{
    var done=new HashSet<SweepItem>();
    foreach(var row in chosen)try{if(held)engine.Finish(row,!restore);else engine.Hold(row);done.Add(row);}catch(Exception){}
    return done;
   });
   Maintenance.Log(!held?"文件移入暂存区":restore?"还原暂存文件":"永久删除暂存文件",ok.Count);
   if(held){
    if(restore){results=[];scanned=null;Restored?.Invoke();}
    Detail(engine.Held(),true);
   }else{
    results.RemoveAll(ok.Contains);active.RemoveAll(ok.Contains);
    if(active.Count==0)Overview();else Detail(active,false);
   }
   Say("message",$"已处理 {ok.Count:N0} 项，跳过 {chosen.Length-ok.Count:N0} 项。变化、占用、路径或权限限制会导致跳过。");
  }catch(Exception ex){Say("message",ex.Message);}
  finally{Busy(false);}
 }
 public void Preview(){
  results=[];scanned=folder="示例工程与下载目录（演示数据）";Say("path",folder);
  var names=new[]{"Harbour.umap","Hero_Material.uasset","Forest.umap","Scene.blend","Character.fbx","Props.uasset","Game.uproject","Setup.exe","Data.zip","Movie.mp4","Material.psd","notes.docx","build.tmp","weights.safetensors"};
  for(int i=0;i<names.Length;i++){
   string f=@"X:\示例目录\"+(i<7?@"工作区\场景\":@"归档\")+names[i];
   long modified=DateTime.UtcNow.AddDays(-25-i*3).Ticks;
   var g=Library.Classify(f,Path.GetExtension(f),modified,false);
   results.Add(new(f,g.Name,((long)(i+2)*147+3)*1048576,modified,true,null,DateTime.UtcNow.AddDays(-125-i).Ticks,DateTime.UtcNow.AddDays(-17-i).Ticks));
  }
  Overview();
 }
 public void CheckOne(){
  C.CheckBox Locate(W.DependencyObject node){
   if(node is C.CheckBox box)return box;
   for(int i=0;i<M.VisualTreeHelper.GetChildrenCount(node);i++){
    var b=Locate(M.VisualTreeHelper.GetChild(node,i));if(b!=null)return b;
   }
   return null;
  }
  var cb=Locate(grid);
  if(cb==null)throw new IOException("no box");
  cb.IsChecked=true;cb.RaiseEvent(new W.RoutedEventArgs(C.Primitives.ButtonBase.ClickEvent));
  if(selected!=1||shown.Count(x=>x.Picked)!=1||bytes!=((SweepItem)cb.DataContext).Bytes)throw new Exception("single selection");
 }
 public void DetailTest(){
  Detail(results.Where(x=>x.Group=="游戏与三维工程").ToList(),false);
  Btn("all").RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
  if(selected!=7)throw new Exception("select all");
  search.Text="umap";if(selected!=0||shown.Count!=2)throw new Exception("filter");
  search.Clear();if(shown.Count!=7)throw new Exception("category");
 }
}
