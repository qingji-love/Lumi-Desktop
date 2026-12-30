using C=System.Windows.Controls;
using W=System.Windows;
using System.Diagnostics;
sealed partial class Wall:C.StackPanel{
 readonly C.StackPanel main=new();
 public Action OpenIncoming,OpenOutgoing;
 public void ShowMain(){incoming.Visibility=W.Visibility.Collapsed;main.Visibility=W.Visibility.Visible;}
 public void ShowInbox(){main.Visibility=W.Visibility.Collapsed;incoming.Visibility=W.Visibility.Visible;Inbox();}
 const string Prefix="Lumi outbound ";
 readonly C.TextBlock profiles=new(){FontSize=17,FontWeight=W.FontWeights.Bold,Margin=new(0,4,0,12)};
 readonly C.TextBlock status=new(){TextWrapping=W.TextWrapping.Wrap,Margin=new(0,10,0,0)};
 readonly C.ListBox rules=new(){Height=102,Margin=new(0,12,0,4)};
 readonly C.StackPanel bar=new(){Orientation=C.Orientation.Horizontal};
 readonly C.TextBlock empty=new(){Text="尚未设置限制，选择程序即可管理它的出站连接",VerticalAlignment=W.VerticalAlignment.Center,HorizontalAlignment=W.HorizontalAlignment.Center,Opacity=.62,IsHitTestVisible=false};
 readonly C.StackPanel apps=new();
 readonly C.TextBox search=new(){Width=218,Padding=new(6,6,6,6),Margin=new(0,0,10,0)};
 string app;
 static dynamic Com(string key)=>Activator.CreateInstance(Type.GetTypeFromProgID("HNetCfg."+key,true));
 static dynamic Policy()=>Com("FwPolicy2");
 static bool Own(dynamic r)=>((string)r.Name).StartsWith(Prefix)&&Guid.TryParseExact(((string)r.Name)[Prefix.Length..],"N",out _)&&r.Grouping=="Lumi"&&r.Direction==2&&r.Action==0;
 record Entry(string Id,string App,string Label){public override string ToString()=>Label;}
 public Wall(){
  VerticalAlignment=W.VerticalAlignment.Center;
  Children.Add(main);Children.Add(incoming);incoming.Visibility=W.Visibility.Collapsed;
  var head=Easy.Row();var title=Easy.Text("网络权限",24,true);Easy.Banner(head,title);title.Width=467;head.Children.Add(title);head.Children.Add(Easy.Button("防火墙协作与入站提醒",()=>OpenIncoming?.Invoke()));main.Children.Add(head);
  main.Children.Add(profiles);
  main.Children.Add(new C.TextBlock{Text="Windows 防火墙   /   只管理程序联网。阻止出站会影响登录与更新，不能阻止本地读写或杀毒软件隔离。",FontSize=14,TextWrapping=W.TextWrapping.Wrap,Margin=new(0,0,0,18)});
  bar.Children.Add(Easy.Text("搜索  "));bar.Children.Add(search);
  search.TextChanged+=(_,_)=>DrawApps();
  main.Children.Add(Easy.Card(bar));
  main.Children.Add(new C.ScrollViewer{Content=apps,Height=219,Margin=new(0,10,0,0),VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto});
var box=new C.Grid();box.Children.Add(rules);box.Children.Add(empty);main.Children.Add(box);main.Children.Add(status);
  Add("找不到应用？浏览…" ,()=>{
   var d=new Microsoft.Win32.OpenFileDialog{Filter="应用程序|*.exe"};
   if(d.ShowDialog()==true){app=d.FileName;RefreshRules();search.Text=Path.GetFileName(app); }
  });


  Add("清除搜索",()=>{app=null;search.Clear();RefreshRules();});
  Add("高级设置",()=>Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"mmc.exe")){ArgumentList={Path.Combine(Environment.SystemDirectory,"wf.msc")},UseShellExecute=true}));
  Add("刷新",RefreshRules);
 }
 void Add(string label,Action action){
  var b=new C.Button{Content=label,Margin=new(0,0,6,0)};
  b.Click+=(_,_)=>{try{action();}catch(Exception e){status.Text="操作未完成，请核对管理员权限与系统策略。"+e.Message;}};bar.Children.Add(b);
 }
 readonly Dictionary<string,bool> paths=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> windows=new(StringComparer.OrdinalIgnoreCase);
 void DrawApps(){
  apps.Children.Clear();
  var own=rules.Items.Cast<Entry>().Where(x=>x.Id!=null).ToLookup(x=>x.App,StringComparer.OrdinalIgnoreCase);
  foreach(var pair in paths.OrderByDescending(x=>own.Contains(x.Key)).ThenByDescending(x=>windows.Contains(x.Key)).ThenByDescending(x=>x.Value).ThenBy(x=>Path.GetFileName(x.Key))){
   var file=pair.Key;var title=Path.GetFileNameWithoutExtension(file);
   try{var n=FileVersionInfo.GetVersionInfo(file).FileDescription;if(!string.IsNullOrWhiteSpace(n))title=n;}catch{}
   if(!(file+title).Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase))continue;
   var rule=own[file].FirstOrDefault();var row=Easy.Row();
   var image=new C.Image{Width=26,Height=26,Margin=new(0,0,12,0)};
   try{using var icon=System.Drawing.Icon.ExtractAssociatedIcon(file);if(icon!=null)image.Source=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(icon.Handle,W.Int32Rect.Empty,W.Media.Imaging.BitmapSizeOptions.FromWidthAndHeight(26,26));}catch{}
   row.Children.Add(image);row.Children.Add(Easy.Pair(title,file,402));
   var label=Easy.Text(rule!=null?"已有出站限制":pair.Value?"正在运行":"手动选择",13,true,rule!=null?"#FFACC0":"#A8D4FF");label.Width=112;row.Children.Add(label);
   row.Children.Add(Easy.Button(rule==null?"禁止联网":"恢复联网",()=>{app=file;rules.SelectedItem=rule;Change(rule!=null);}));
   apps.Children.Add(Easy.Card(row));
  }
  if(apps.Children.Count==0)apps.Children.Add(Easy.Text("没有匹配的程序，可以浏览选择 EXE 文件。"));
 }
 public void RefreshRules(){
  if(incoming.Visibility==W.Visibility.Visible){Inbox();return;}
  paths.Clear();windows.Clear();
  using var self=Process.GetCurrentProcess();int session=self.SessionId;
  foreach(var p in Process.GetProcesses()){
   using(p)try{
    if(p.SessionId!=session||p.Id==Environment.ProcessId)continue;
    var file=p.MainModule?.FileName;
    if(file==null||file.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+"\\",StringComparison.OrdinalIgnoreCase)||file.StartsWith(@"\\")||!file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))continue;
    paths[file]=true;if(p.MainWindowHandle!=IntPtr.Zero)windows.Add(file);
   }catch{}
  }
  if(app!=null)paths.TryAdd(app,false);
  rules.Items.Clear();profiles.Text="正在读取 Windows 防火墙";
  try{
   dynamic p=Policy();
   string State(int i)=>p.FirewallEnabled[i]?"开启":"关闭";
   profiles.Text=$"域网络  {State(1)}          专用网络  {State(2)}          公用网络  {State(4)}";
   foreach(dynamic r in p.Rules){
    string path=r.ApplicationName;
    bool own=Own(r);
    if(!own||string.IsNullOrEmpty(path)||path.StartsWith(@"\\"))continue;
    paths.TryAdd(path,false);
    rules.Items.Add(new Entry(own?r.Name:null,path,$"{(own?"龙龙":"其他")}   ·   {(r.Enabled?"启用":"停用")}   ·   {(r.Direction==2?"出站":"入站")} {(r.Action==0?"阻止":"允许")}    {path}    {r.Name}"));
   }
   DrawApps();
   empty.Visibility=rules.Items.Count==0?W.Visibility.Visible:W.Visibility.Hidden;
   empty.Text="暂无龙龙创建的限制。未列出的规则仍由系统执行。";
   if(app!=null)rules.SelectedItem=rules.Items.Cast<Entry>().FirstOrDefault(r=>r.Id!=null);
   status.Text="上方显示当前登录用户的可读应用进程。恢复联网只撤销龙龙的规则，其他限制仍然有效。";
  }catch(Exception e){status.Text="无法读取完整策略。"+e.Message;}
 }
 void Change(bool undo){
  var entry=rules.SelectedItem as Entry;
  if(undo?entry?.Id==null:app==null){status.Text=undo?"请先选中列表里龙龙创建的出站限制。":"请先选择需要阻止联网的程序。";return;}
  string file=undo?entry.App:app;
  if(!undo&&rules.Items.Cast<Entry>().Any(r=>r.Id!=null&&string.Equals(r.App,app,StringComparison.OrdinalIgnoreCase)))throw new IOException("已有限制，请先核对已有规则。");
  if(W.MessageBox.Show((undo?"撤销此出站限制，其他规则仍然有效。":"所有网络下阻止此路径的程序出站，可能导致掉线。")+"\n"+file,"修改 Windows 防火墙",W.MessageBoxButton.YesNo,W.MessageBoxImage.Warning,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
  dynamic list=Policy().Rules;
  if(undo){
   dynamic r=list.Item(entry.Id);if(!Own(r)||r.ApplicationName!=file)throw new IOException("规则已变化。");list.Remove(entry.Id);
  }else{
   if(!File.Exists(file)||!file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||file.Contains('%')||!SweepEngine.Safe(file))throw new IOException("请选择本地普通程序。");
   dynamic rule=Com("FWRule");rule.Name=Prefix+Guid.NewGuid().ToString("N");rule.Grouping="Lumi";rule.ApplicationName=file;rule.Direction=2;rule.Action=0;rule.Profiles=7;rule.Enabled=true;list.Add(rule);
  }
  RefreshRules();
 }
}
