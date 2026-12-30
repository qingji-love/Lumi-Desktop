using W=System.Windows;
using C=System.Windows.Controls;
using M=System.Windows.Media;
using static ToolVisuals;

static class ToolVisuals{
 internal static M.SolidColorBrush B(string s)=>(M.SolidColorBrush)new M.BrushConverter().ConvertFromString(s);
 internal static C.TextBlock Text(string s,int size=14,bool bold=false,string color="#F1F6FF")=>new(){Text=s,FontSize=Math.Max(size,14),FontWeight=bold?W.FontWeights.SemiBold:W.FontWeights.Normal,Foreground=B(color),TextTrimming=W.TextTrimming.CharacterEllipsis,VerticalAlignment=W.VerticalAlignment.Center};
 internal static C.Border Plate(W.UIElement child,string color="#19DEEDFF",int corner=14)=>new(){Child=child,Background=B(color),CornerRadius=new W.CornerRadius(corner)};
 internal static C.StackPanel Row()=>new(){Orientation=C.Orientation.Horizontal};
 internal static C.Border Symbol(string code,string bg="#12AACFFF",string fg="#A8D4FF",int size=38){
  var glyph=Text(code,18,false,fg);glyph.FontFamily=new M.FontFamily("Segoe MDL2 Assets");glyph.HorizontalAlignment=W.HorizontalAlignment.Center;
  var box=Plate(glyph,bg,11);box.Width=box.Height=size;box.VerticalAlignment=W.VerticalAlignment.Center;return box;
 }
}

sealed partial class ToolsPage{
 readonly C.StackPanel body=new(),bar=new(){Orientation=C.Orientation.Horizontal};
 internal void ArrangeList(double room){view.MaxHeight=Math.Max(186,room-148);}
 readonly C.ScrollViewer view=new(){MaxHeight=394,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=C.ScrollBarVisibility.Disabled};
 readonly C.TextBox search=new(){Width=152,Padding=new W.Thickness(8,6,8,6),BorderThickness=new W.Thickness(0),Background=M.Brushes.Transparent,FontSize=14};
 readonly C.TextBlock title=Text("",22,true),subtitle=Text("",13,false,"#BCCDE6");
 bool resetting;

 internal bool ShowingFiles=>page==2;
 void Setup(){
  Content=root;
  var head=Row();head.Height=74;head.Margin=new(0,0,0,12);head.Background=SectorArt.Header();title.Foreground=subtitle.Foreground=M.Brushes.White;
  var copy=new C.StackPanel{Width=282,Margin=new(19,0,0,0),VerticalAlignment=W.VerticalAlignment.Center};
  copy.Children.Add(title);subtitle.Margin=new W.Thickness(0,5,0,0);copy.Children.Add(subtitle);
  head.Children.Add(copy);head.Children.Add(bar);root.Children.Add(head);
  view.Content=body;
  var panel=Plate(view);panel.Padding=new W.Thickness(12,6,7,6);root.Children.Add(panel);
  status.FontSize=14;status.Foreground=B("#C6B8FF");status.Height=42;root.Children.Add(status);
  search.TextChanged+=(_,_)=>{if(!resetting){view.ScrollToTop();DrawItems();}};
  panel.AllowDrop=true;
  panel.DragOver+=(_,e)=>{e.Effects=page==2&&buttons.IsEnabled&&e.Data.GetDataPresent(W.DataFormats.FileDrop)?W.DragDropEffects.Copy:W.DragDropEffects.None;e.Handled=true;};
  panel.Drop+=(_,e)=>{
   if(page!=2||!buttons.IsEnabled)return;
   if(e.Data.GetData(W.DataFormats.FileDrop) is string[] paths&&paths.Length==1&&(File.Exists(paths[0])||Directory.Exists(paths[0]))){file=paths[0];Go(2);}
   else status.Text="请一次拖入一个文件或文件夹。";
  };

 }
 void ResetView(){
  resetting=true;search.Text="";resetting=false;
  view.ScrollToTop();bar.Children.Clear();body.Children.Clear();
 }
 void Fire(int index,Item item=null){
  if(!buttons.IsEnabled||buttons.Children.Count<=index)return;
  if(item!=null)list.SelectedItem=item;
  ((C.Button)buttons.Children[index]).RaiseEvent(new W.RoutedEventArgs(C.Button.ClickEvent));
 }
 C.Button Cmd(C.StackPanel line,string label,Action run,bool red=false){
  var b=Button(line,label,run);b.Margin=new W.Thickness(8,0,0,0);b.Padding=new W.Thickness(11,6,11,6);b.FontSize=14;b.VerticalAlignment=W.VerticalAlignment.Center;
  if(red){b.Foreground=B("#FFADC4");b.Background=B("#29FFB3BD");b.BorderBrush=B("#F6CFD6");}return b;
 }
 void PaintView(){
  bar.Children.Clear();bar.VerticalAlignment=W.VerticalAlignment.Center;
  title.Text=page switch{0=>"登录时启动",1=>"广告弹窗拦截",_=>"文件处理"};
  subtitle.Text=page switch{
   0=>$"共 {list.Items.Count} 项   ·   管家已暂停 {list.Items.Cast<Item>().Count(x=>x.Data is StartupItem{Saved:true})} 项",
   1=>$"本次拦截 {PopupWatch.Hits} 次   ·   已添加 {PopupWatch.Rules.Count} 条规则",
   _=>file==null?"先检查占用，再选择解锁或永久删除。":selection==null?"检查所选路径":$"{selection.Files.Length} 个文件   ·   {selection.Bytes/1048576d:F2} MiB   ·   {list.Items.Count} 个占用程序"};
  if(page==0){
   var holder=search.Parent as C.Panel;holder?.Children.Remove(search);
   var line=Row();line.Children.Add(Symbol("\uE721","#19DEEDFF","#BCCDE6",29));line.Children.Add(search);
   var pill=Plate(line,"#19DEEDFF",9);pill.Height=34;bar.Children.Add(pill);search.ToolTip="筛选名称或路径";
  }
  if(page==0)Cmd(bar,"系统启动应用",()=>Fire(2));
  if(page==1){Cmd(bar,"指向广告小窗",Locate);Cmd(bar,"全部恢复",()=>Fire(2));}
  if(page==2&&file!=null){Cmd(bar,"选文件",()=>Fire(1));Cmd(bar,"选文件夹",()=>Fire(5));Cmd(bar,"移除",()=>{file=null;Go(2);});}
  if(page!=2||file!=null)Cmd(bar,"刷新",()=>Go(page));
  if(status.Text=="")status.Text=page switch{
   0=>"仅可暂停当前用户的注册表启动项。实际启用状态以 Windows「启动应用」为准。",
   1=>"只最小化你确认过的匹配小窗，不结束进程。规则本次有效。取消后尝试恢复窗口。",
   _=>"解锁不会删除文件。粉碎会覆盖一次并跳过回收站，SSD 或备份中仍可能存在副本。"};
  DrawItems();
 }
 void DrawItems(){
  body.Children.Clear();if(page==2){FileView();return;}
  var entries=list.Items.Cast<Item>().Where(x=>x.Text.Contains(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)).ToList();
  string lastGroup=null;
  foreach(var item in entries){
   var lines=item.Text.Split('\n');string name=lines[0],path=lines.ElementAtOrDefault(1)?.Trim()??"";
   bool active=name.StartsWith("【已拦截】");
   string group=page==0?name.Split('】')[0].TrimStart('【'):active?"已拦截":"疑似广告 · 需确认";
   if(page==1&&!active)name=lines[0];
   if(group!=lastGroup){var t=Text(group,13,true,"#A8D4FF");t.Margin=new W.Thickness(12,9,0,5);body.Children.Add(t);lastGroup=group;}
   if(page==0||active)name=name[(name.IndexOf('】')+1)..].Trim();
   var row=Row();row.Height=64;row.Margin=new W.Thickness(10,0,0,0);
   string exe=Environment.ExpandEnvironmentVariables(path.TrimStart('"'));
   int end=exe.IndexOf(".exe",StringComparison.OrdinalIgnoreCase);
   var image=end>0&&end<255&&exe.Length>2&&exe[1]==':'?SafeTask.FromPath(exe[..(end+4)]):null;
   if(image!=null)row.Children.Add(new C.Image{Source=image,Width=24,Height=24,Margin=new W.Thickness(7,0,7,0)});
   else row.Children.Add(Symbol(page==0?"\uE8FC":active?"\uE72E":"\uE8A7",active?"#258ECBFF":"#12AACFFF",active?"#8EF0D0":"#A8D4FF"));
   var copy=new C.StackPanel{Width=page==0?335:498,Margin=new W.Thickness(13,0,0,0),VerticalAlignment=W.VerticalAlignment.Center};
   var primary=Text(System.Text.RegularExpressions.Regex.Replace(name,@"_[A-Fa-f0-9]{24,}$",""),14,true);primary.ToolTip=name;copy.Children.Add(primary);
   var desc=Text(path,12,false,"#BCCDE6");desc.Margin=new W.Thickness(0,4,0,0);desc.ToolTip=path;copy.Children.Add(desc);row.Children.Add(copy);
   if(page==0){
    string app=end>0?Path.GetFileName(exe[..(end+4)]).ToLowerInvariant():"";
    var advice=app switch{
     "securityhealthsystray.exe" or "msascuil.exe" or "rthdvcpl.exe"=>("建议开启","保留系统安全通知或音频设备管理。"),
     "chrome.exe" or "msedge.exe" when name.Contains("AutoLaunch",StringComparison.OrdinalIgnoreCase)=>("建议关闭","浏览器预加载可关闭，登录后手动打开即可。需要后台通知时保留。"),
     "dingtalk.exe" or "wechat.exe" or "weixin.exe" or "teams.exe" or "ms-teams.exe" or "wxwork.exe"=>("建议开启","如依赖即时消息提醒，建议随登录启动。"),
     "mumuplayerservice.exe" or "steam.exe" or "epicgameslauncher.exe" or "spotify.exe" or "battle.net.exe" or "wegame.exe"=>("建议关闭","游戏或媒体客户端可以按需打开，减少登录时的负担。"),
     "onedrive.exe" or "dropbox.exe" or "googledrivefs.exe"=>("建议开启","如需自动同步，请保持开启。"),
     _=>("按需开启","用途尚不明确，先核实来源。驱动、安全和备份程序请谨慎关闭。")};
    var hint=Text(advice.Item1,13,true,advice.Item1=="建议关闭"?"#FFDAA8":"#A8D4FF");
    hint.Width=134;hint.ToolTip=advice.Item2+" 仅按程序名建议，未验证发布者。";row.Children.Add(hint);
   }
   if(item.Data==null){var tag=Text("系统管理",13,false,"#BCCDE6");tag.Margin=new W.Thickness(24,0,0,0);row.Children.Add(tag);}
   else Cmd(row,page==0?item.Data is StartupItem{Saved:true}?"恢复启动":"暂停启动":active?"取消拦截":"添加拦截",()=>Fire(1,item));
   body.Children.Add(new C.Border{Child=row,BorderBrush=B("#12AACFFF"),BorderThickness=new W.Thickness(0,0,0,1)});
  }
  if(page==1&&entries.Count==0){Empty("当前没有发现疑似广告小窗","漏掉广告时，点「指向广告小窗」，再把鼠标移到广告上停留 4 秒。只识别有标题的独立小窗。");return;}
  if(entries.Count==0)Empty(search.Text.Length>0?"没有匹配项":"暂无可管理的项目","可以稍后刷新列表。");
 }
 void Empty(string heading,string info){
  var group=new C.StackPanel();var t=Text(heading,21,true,"#FFE0A2");t.Margin=new W.Thickness(0,0,0,10);group.Children.Add(t);
  var desc=Text(info,16,false,"#DEEEFF");desc.TextWrapping=W.TextWrapping.Wrap;desc.LineHeight=26;group.Children.Add(desc);var tile=Easy.Card(group);tile.Padding=new(26,30,26,30);body.Children.Add(tile);
 }
 void FileView(){
  if(file==null){
   var box=new C.StackPanel{HorizontalAlignment=W.HorizontalAlignment.Center,VerticalAlignment=W.VerticalAlignment.Center};
   box.Children.Add(Symbol("\uE8E5","#258ECBFF","#A8D4FF",60));
   var h=Text("拖入文件或文件夹，检查占用",20,true);h.Margin=new W.Thickness(0,18,0,8);h.HorizontalAlignment=W.HorizontalAlignment.Center;box.Children.Add(h);
   box.Children.Add(Text("检查后可单独解除占用，不需要删除文件。",14,false,"#BCCDE6"));
   var choices=Row();choices.HorizontalAlignment=W.HorizontalAlignment.Center;box.Children.Add(choices);
   var f=Button(choices,"选择文件夹",()=>Fire(5));f.Margin=new W.Thickness(0,22,10,0);
   var b=Button(choices,"选择文件",()=>Fire(1));b.HorizontalAlignment=W.HorizontalAlignment.Center;b.Margin=new W.Thickness(0,22,0,0);b.Background=B("#268ECBFF");b.Foreground=M.Brushes.White;b.Padding=new W.Thickness(29,10,29,10);
   var panel=Plate(box,"#12AACFFF");panel.Height=228;panel.Margin=new W.Thickness(8,10,12,0);panel.BorderBrush=B("#258ECBFF");panel.BorderThickness=new W.Thickness(1);body.Children.Add(panel);return;
  }
  var head=Row();head.Height=82;head.Children.Add(Symbol("\uE8A5"));
  var copy=new C.StackPanel{Width=355,Margin=new W.Thickness(12,0,0,0),VerticalAlignment=W.VerticalAlignment.Center};
  copy.Children.Add(Text(Path.GetFileName(file),15,true));var path=Text(file,12,false,"#BCCDE6");path.ToolTip=file;copy.Children.Add(path);head.Children.Add(copy);
  if(selection!=null)Cmd(head,selection.Folder?"粉碎文件夹…":"永久粉碎…",()=>Fire(4),true);body.Children.Add(head);
  if(selection==null){Empty(scanning?"正在检查占用…":"未完成检查",scanning?"包括文件夹内的子文件。":"请查看下方提示或重新选择。");return;}
  if(list.Items.Count==0){Empty("未列出占用程序","部分系统或受保护的占用者可能无法识别。");return;}
  foreach(Item item in list.Items){
   var row=Row();row.Height=57;var text=Text(item.Text);text.Width=400;row.Children.Add(text);Cmd(row,"解除占用",()=>Fire(2,item));Cmd(row,"结束进程…",()=>Fire(3,item),true);body.Children.Add(row);
  }
 }
}
