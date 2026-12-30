using W=System.Windows;
using C=System.Windows.Controls;
sealed partial class Processes:C.UserControl{
 const string Ui="""
 <StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Typography.NumeralAlignment="Tabular">
  <DockPanel Height="46" TextElement.Foreground="White"><Button VerticalAlignment="Center" Margin="0,0,14,0" DockPanel.Dock="Right" x:Name="stop" Content="结束选中进程…" Foreground="#FFD4DE" IsEnabled="False"/><TextBox DockPanel.Dock="Right" x:Name="filter" Width="172" Padding="7" Background="#260A1020" BorderBrush="#48DAEAFF" VerticalAlignment="Center" Foreground="#F1F6FF" Margin="10,0" ToolTip="按名称、文件名或 PID 搜索"/><TextBlock DockPanel.Dock="Right" Text="搜索" VerticalAlignment="Center"/><Button DockPanel.Dock="Right" x:Name="self" VerticalAlignment="Center" Content="只看小龙娘管家" Margin="0,0,20,0" Background="#1F8ECBFF" BorderBrush="#73B2DCFF" Foreground="#8ECBFF"/><TextBlock Text="进程与资源" Margin="0" VerticalAlignment="Center" FontSize="24" FontWeight="Bold"/></DockPanel>
  <UniformGrid x:Name="cards" Columns="5" Margin="0,6,0,4" Height="79"/>
  <Expander x:Name="physical" Header="物理磁盘详情" Foreground="#C6D7F0" FontSize="14" Margin="0,2,0,4">
   <Expander.Template><ControlTemplate TargetType="Expander">
    <StackPanel>
     <ToggleButton HorizontalAlignment="Left" Cursor="Hand" IsChecked="{Binding IsExpanded,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}">
      <ToggleButton.Template><ControlTemplate TargetType="ToggleButton">
       <StackPanel Orientation="Horizontal" Background="Transparent" Height="21">
        <Path x:Name="arrow" Data="M0 0 L4 4 L8 0" VerticalAlignment="Center" Stroke="#8ECBFF" RenderTransformOrigin=".5,.5" Margin="3,0,10,0"/>
        <TextBlock Text="物理磁盘详情" Foreground="#D7E8FF" VerticalAlignment="Center"/>
       </StackPanel>
       <ControlTemplate.Triggers><Trigger Property="IsChecked" Value="True"><Setter TargetName="arrow" Property="RenderTransform"><Setter.Value><RotateTransform Angle="180"/></Setter.Value></Setter></Trigger></ControlTemplate.Triggers>
      </ControlTemplate></ToggleButton.Template>
     </ToggleButton>
     <ContentPresenter x:Name="panel" Visibility="Collapsed"/>
    </StackPanel>
    <ControlTemplate.Triggers><Trigger Property="IsExpanded" Value="True"><Setter TargetName="panel" Property="Visibility" Value="Visible"/></Trigger></ControlTemplate.Triggers>
   </ControlTemplate></Expander.Template>
   <ScrollViewer Height="75" HorizontalScrollBarVisibility="Auto" VerticalScrollBarVisibility="Disabled"><StackPanel x:Name="rates" Orientation="Horizontal"/></ScrollViewer></Expander>
  <Border>
  <DataGrid RowBackground="Transparent" Foreground="#F1F6FF" x:Name="grid" ScrollViewer.HorizontalScrollBarVisibility="Disabled" IsReadOnly="True" CanUserAddRows="False" CanUserReorderColumns="False" SelectionMode="Single" HeadersVisibility="Column" Height="246" BorderThickness="0" GridLinesVisibility="None" HorizontalGridLinesBrush="#2EDAEAFF" RowHeight="31" ColumnHeaderHeight="34" Background="Transparent" AutoGenerateColumns="False" FontSize="14">
   <DataGrid.Resources>
   <Style TargetType="DataGridColumnHeader"><Setter Property="Background" Value="#148ECBFF"/><Setter Property="Foreground" Value="#BCCDE6"/><Setter Property="FontWeight" Value="SemiBold"/><Setter Property="Padding" Value="6,0"/></Style>
   <Style TargetType="ScrollBar"><Setter Property="Width" Value="7"/><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ScrollBar"><Track x:Name="PART_Track" Orientation="Vertical" IsDirectionReversed="True"><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType="Thumb"><Border Background="#5495CAFF" CornerRadius="3" Margin="1"/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></ControlTemplate></Setter.Value></Setter></Style>
   <Style TargetType="DataGridRow"><Setter Property="BorderThickness" Value="0,0,0,1"/><Setter Property="BorderBrush"><Setter.Value><LinearGradientBrush StartPoint="0,0" EndPoint="1,0"><GradientStop Color="#00DAEAFF"/><GradientStop Color="#2EDAEAFF" Offset=".12"/><GradientStop Color="#2EDAEAFF" Offset=".88"/><GradientStop Color="#00DAEAFF" Offset="1"/></LinearGradientBrush></Setter.Value></Setter><Setter Property="Foreground" Value="#F1F6FF"/><Style.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter Property="Background" Value="#1F8ECBFF"/></Trigger></Style.Triggers></Style><Style TargetType="DataGridCell"><Setter Property="Template"><Setter.Value><ControlTemplate TargetType="DataGridCell"><Border Padding="4,0" Background="{TemplateBinding Background}"><ContentPresenter VerticalAlignment="Center"/></Border><ControlTemplate.Triggers><Trigger Property="IsSelected" Value="True"><Setter Property="Background" Value="#328ECBFF"/><Setter Property="Foreground" Value="White"/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style></DataGrid.Resources>
  <DataGrid.Columns>
    <DataGridTemplateColumn Header="进程名称" Width="2.4*" SortMemberPath="Name"><DataGridTemplateColumn.CellTemplate><DataTemplate><StackPanel Orientation="Horizontal"><Image Source="{Binding Icon}" Width="18" Height="18" Margin="8,0"/><TextBlock VerticalAlignment="Center" MaxWidth="155" TextTrimming="CharacterEllipsis" Text="{Binding Name}" ToolTip="{Binding Name}"/></StackPanel></DataTemplate></DataGridTemplateColumn.CellTemplate></DataGridTemplateColumn>
    <DataGridTextColumn Header="PID" Binding="{Binding Id}" Width="0.7*"/>
    <DataGridTextColumn Header="CPU %" Binding="{Binding Cpu,StringFormat=N1}" Width="0.8*"/>
    <DataGridTextColumn Header="内存 MiB" Binding="{Binding Ram,StringFormat=N1}" Width="1.1*"/>
    <DataGridTextColumn Header="I/O MiB/s" Binding="{Binding IO,StringFormat=N2}" Width="1.1*"/>
    <DataGridTextColumn Header="GPU %" Binding="{Binding GPU,StringFormat=N1}" Width="0.8*"/>
    <DataGridTextColumn Header="显存 MiB" SortMemberPath="Video" Binding="{Binding VideoText}" Width="1.1*"/>
   </DataGrid.Columns>
  </DataGrid></Border>
  <TextBlock FontSize="14" Foreground="#BCCDE6" Margin="0,12,0,0" Text="点击上方指标或列名排序。进程 I/O 包含文件、设备和网络读写。顶部磁盘为最忙物理盘活动率与总吞吐，GPU 为最忙引擎，显存为专用显存。"/>
  <TextBlock FontSize="14" Foreground="#BCCDE6" Margin="0,5,0,0" Text="* 为专用计数异常时的本地显存参考值。空白表示暂无数据。系统目录、关键进程和管家自身受保护。"/>
 </StackPanel>
 """;
 record Line(TaskLoad Task){
  public string Name=>Task.DisplayName;public int Id=>Task.Id;public double? Cpu=>Task.Cpu;
  public double Ram=>Task.Memory/1048576d;public double? IO=>Task.Io/1048576;
  public double? GPU=>Task.Gpu;public string VideoText=>Video?.ToString("N1")+(Task.Local?" *":"");public double? Video=>Task.Vram/1048576d;
  public System.Windows.Media.ImageSource Icon=>Task.Icon;
 }
 readonly C.DataGrid grid;
 readonly C.TextBox filter;
 internal bool ShowsSelf=>grid.Items.OfType<Line>().Any(row=>row.Task.IsSelf);

 Reading last;int index=3;bool descending=true;
 string previousName=TaskLoad.ManagerName;
 public Action RefreshName;
 public Processes(){
  Content=W.Markup.XamlReader.Parse(Ui);var root=(C.StackPanel)Content;
  grid=(C.DataGrid)root.FindName("grid");rates=(C.StackPanel)root.FindName("rates");InitCards((C.Primitives.UniformGrid)root.FindName("cards"));filter=(C.TextBox)root.FindName("filter");
  var physical=(C.Expander)root.FindName("physical");
  void Fit(){grid.Height=Math.Max(124,ActualHeight-224-(physical.IsExpanded?75:0));}
  SizeChanged+=(_,_)=>Fit();physical.Expanded+=(_,_)=>Fit();physical.Collapsed+=(_,_)=>Fit();
  AddHeat();
  var self=(C.Button)root.FindName("self");
  var stop=(C.Button)root.FindName("stop");
  self.ToolTip=$"当前主进程 Lumi.exe · PID {Environment.ProcessId}，不合并其他进程";
  self.MaxWidth=206;
  void NameChanged(){
   if(filter.Text==previousName)filter.Text=TaskLoad.ManagerName;
   previousName=TaskLoad.ManagerName;
   self.Content=filter.Text==previousName?"查看全部进程":"只看"+previousName;
   self.ToolTip=previousName+" · Lumi.exe · PID "+Environment.ProcessId;
  }
  RefreshName=NameChanged;Loaded+=(_,_)=>NameChanged();
  self.Click+=(_,_)=>filter.Text=filter.Text==TaskLoad.ManagerName?"":TaskLoad.ManagerName;
  filter.TextChanged+=(_,_)=>{
   self.Content=filter.Text==TaskLoad.ManagerName?"查看全部进程":"只看"+TaskLoad.ManagerName;
   Draw();
   if(grid.Items.Count>0)grid.ScrollIntoView(grid.Items[0]);
  };
  grid.Sorting+=(_,e)=>{e.Handled=true;descending=index!=e.Column.DisplayIndex||!descending;index=e.Column.DisplayIndex;Draw();};
  stop.Click+=(_,_)=>{if(grid.SelectedItem is Line item)SafeTask.Stop(W.Window.GetWindow(this),item.Task);else W.MessageBox.Show("请先选择进程。");};
  var menu=new C.ContextMenu();
  var terminate=new C.MenuItem{Header="结束进程…",IsEnabled=false};
  menu.Items.Add(terminate);
  TaskLoad target=null;
  grid.PreviewMouseRightButtonDown+=(_,e)=>{
   var row=e.OriginalSource is W.DependencyObject element?C.ItemsControl.ContainerFromElement(grid,element) as C.DataGridRow:null;
   grid.SelectedItem=row?.Item;
   if(row!=null)row.Focus();
  };
  grid.ContextMenu=menu;
  grid.SelectionChanged+=(_,_)=>{
   if(menu.IsOpen)return;
   target=(grid.SelectedItem as Line)?.Task;
   stop.IsEnabled=terminate.IsEnabled=target!=null&&!target.IsSelf&&target.Id>4&&target.Birth!=0;
   terminate.Header=target?.IsSelf==true?"管家主进程受保护":"结束进程…";
   terminate.ToolTip=target==null?null:target.DisplayName+"   ·   PID "+target.Id;
  };
  grid.ContextMenuOpening+=(_,e)=>{if(target==null)e.Handled=true;};
  // Keep the clicked process identity as samples and sorting continue to change.
  terminate.Click+=(_,_)=>{if(target!=null&&!target.IsSelf)SafeTask.Stop(W.Window.GetWindow(this),target);};
 }
 public void Update(Reading r){
  last=r;Plot(r);
  if(IsVisible)Draw();
 }
 public void Draw(){
  if(last==null||grid.ContextMenu?.IsOpen==true||grid.IsMouseOver&&System.Windows.Input.Mouse.RightButton==System.Windows.Input.MouseButtonState.Pressed)return;
  Highlight();
  var old=grid.SelectedItem as Line;
  var term=filter.Text.Trim();
  var src=last.Tasks.Where(t=>term==TaskLoad.ManagerName?t.IsSelf:t.Matches(term)).Select(t=>new Line(t));
  object Key(Line l)=>index switch{0=>l.Name,1=>l.Id,2=>l.Cpu,3=>l.Ram,4=>l.IO,5=>l.GPU,_=>l.Video};
  var lines=(descending?src.OrderByDescending(Key):src.OrderBy(Key)).ToArray();
  var scroll=grid.Template?.FindName("DG_ScrollViewer",grid) as C.ScrollViewer;
  var offset=scroll?.VerticalOffset??0;
  grid.ItemsSource=lines;grid.SelectedItem=lines.FirstOrDefault(l=>l.Id==old?.Id&&l.Task.Birth==old.Task.Birth);
  if(offset>0)scroll?.ScrollToVerticalOffset(offset);
  foreach(var col in grid.Columns)col.SortDirection=col.DisplayIndex==index?(descending?System.ComponentModel.ListSortDirection.Descending:System.ComponentModel.ListSortDirection.Ascending):null;
 }
}
