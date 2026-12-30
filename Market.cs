using C=System.Windows.Controls;
using W=System.Windows;
using M=System.Windows.Media;
using Microsoft.Win32;
using System.Diagnostics;
static class Easy{
 public static void Banner(C.Panel row,C.TextBlock title,double height=68){
  row.Height=height;row.Background=SectorArt.Header();
  title.Foreground=M.Brushes.White;title.Margin=new(19,0,0,0);
 }
 public static void Reveal(W.UIElement panel,int delay=0){
  if(!W.SystemParameters.ClientAreaAnimation)return;
  var shift=new M.TranslateTransform();panel.RenderTransform=shift;
  var motion=new System.Windows.Media.Animation.DoubleAnimation(12,0,TimeSpan.FromMilliseconds(245)){
   BeginTime=TimeSpan.FromMilliseconds(delay),FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop,
   EasingFunction=new System.Windows.Media.Animation.CubicEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut}
  };
  shift.BeginAnimation(M.TranslateTransform.YProperty,motion);
  panel.BeginAnimation(W.UIElement.OpacityProperty,new System.Windows.Media.Animation.DoubleAnimationUsingKeyFrames{
   FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop,KeyFrames={
    new System.Windows.Media.Animation.LinearDoubleKeyFrame(0,TimeSpan.Zero),
    new System.Windows.Media.Animation.LinearDoubleKeyFrame(0,TimeSpan.FromMilliseconds(delay+1)),
    new System.Windows.Media.Animation.LinearDoubleKeyFrame(1,TimeSpan.FromMilliseconds(delay+195))}});
 }

 public static C.TextBlock Text(string s,double size=14,bool bold=false,string color="#F1F6FF")=>new(){Text=s,FontSize=Math.Max(14,size),FontWeight=bold?W.FontWeights.Bold:W.FontWeights.Normal,Foreground=(M.Brush)new M.BrushConverter().ConvertFromString(color),VerticalAlignment=W.VerticalAlignment.Center,TextTrimming=W.TextTrimming.CharacterEllipsis,ToolTip=s};
 public static C.Button Button(string s,Action action){
  var b=new C.Button{Content=s,Margin=new(0,0,7,0),VerticalAlignment=W.VerticalAlignment.Center};
  b.Click+=(_,_)=>{try{action();}catch(Exception e){W.MessageBox.Show(e.Message,"操作未完成");}};return b;
 }
 public static C.StackPanel Row()=>new(){Orientation=C.Orientation.Horizontal,VerticalAlignment=W.VerticalAlignment.Center};
 public static C.Border Card(W.UIElement body)=>new(){Background=SectorArt.Ink("#28072035"),CornerRadius=new(8),BorderBrush=SectorArt.Hairline(),BorderThickness=new(0,0,0,1),Padding=new(13,9,8,9),Child=body,Margin=new(0,0,6,7)};
 public static C.StackPanel Pair(string name,string detail,double width){
  var p=new C.StackPanel{Width=width,VerticalAlignment=W.VerticalAlignment.Center};
  p.Children.Add(Text(name,16,true));var desc=Text(detail,12,false,"#D6E8F8");desc.Margin=new(0,3,0,0);p.Children.Add(desc);return p;
 }
}
sealed partial class Market:C.StackPanel{
 record App(string Name,string Id,string Hint,string Match,string Site,string Group,string Color,string Path);
 static readonly App[] catalog=ReadCatalog();
 static App[] ReadCatalog(){
  using var f=typeof(Market).Assembly.GetManifestResourceStream("Lumi.catalog.json");
  return System.Text.Json.JsonSerializer.Deserialize<App[]>(f);
 }
 readonly C.StackPanel list=new();readonly C.WrapPanel filters=new();
 readonly C.ScrollViewer scroll=new(){MaxHeight=362,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto};
 readonly C.TextBox query=new(){Width=435,Padding=new(8,6,8,6),Margin=new(0,0,8,0)};
 readonly C.TextBlock status=Easy.Text("选择软件开始",13);
 readonly C.TextBlock count=Easy.Text("",13,true,"#A8D4FF");
 internal string CurrentRoute=>page switch{1=>"updates",2=>"uninstall",_=>"market"};
 readonly Dictionary<string,M.ImageSource> cache=new(StringComparer.OrdinalIgnoreCase);
 List<Installed> installed=[];
 List<Offer> offers;
 List<SweepItem> remaining=[];
 string lastApp;
 bool busy;int page;string category="全部";
 static bool Match(string name,App a)=>a!=null&&(a.Name+"|"+a.Match.Replace(',','|')).Split('|',StringSplitOptions.RemoveEmptyEntries).Any(m=>name.Equals(m,StringComparison.OrdinalIgnoreCase)||name.StartsWith(m+" ",StringComparison.OrdinalIgnoreCase));
 static App Known(string name)=>catalog.OrderByDescending(a=>a.Name.Length).FirstOrDefault(a=>Match(name,a));
 static M.Brush Paint(string color)=>(M.Brush)new M.BrushConverter().ConvertFromString(color);
 static void Active(C.Button b,bool on){b.Background=on?Paint("#268ECBFF"):SectorArt.Ink("#18DDEBFF");b.Foreground=on?M.Brushes.White:Paint("#D6E8F8");}
 public Action OpenManagement;
 readonly C.TextBlock heading=Easy.Text("找软件",24,true);
 public bool OpenPage(int index){
  if(busy)return page==index;
  Refresh();Switch(index);return true;
 }
 internal void ArrangeList(double room){scroll.MaxHeight=Math.Max(180,room-204);}
 public Market(){
  VerticalAlignment=W.VerticalAlignment.Center;
  var title=Easy.Row();title.Background=SectorArt.Header();title.Height=52;heading.Margin=new(20,0,0,0);heading.Foreground=count.Foreground=M.Brushes.White;title.Children.Add(heading);count.Margin=new(18,5,0,0);title.Children.Add(count);Children.Add(title);
  var row=Easy.Row();row.Margin=new(0,13,0,10);
  var box=new C.Grid();box.Children.Add(query);var placeholder=Easy.Text("  输入软件名，如微信",13,false,"#D6E8F8");placeholder.IsHitTestVisible=false;box.Children.Add(placeholder);row.Children.Add(box);
  query.MaxLength=80;query.ToolTip="输入软件名自动查询 WinGet，按回车立即查找";
  query.TextChanged+=(_,_)=>{placeholder.Visibility=query.Text==""?W.Visibility.Visible:W.Visibility.Hidden;FindOnline();Draw();};
  query.KeyDown+=(_,e)=>{if(e.Key==W.Input.Key.Enter&&page==0){e.Handled=true;FindOnline(true);}};
  var go=Easy.Button("搜索",()=>{if(page!=0)Draw();else if(query.Text.Trim()=="")query.Focus();else FindOnline(true);});Active(go,true);row.Children.Add(go);
  Unloaded+=(_,_)=>CancelLookup();
  Loaded+=(_,_)=>{if(page==0&&query.Text.Trim()!="")FindOnline(true);};
  row.Children.Add(Easy.Button("清空",()=>query.Clear()));
  row.Children.Add(Easy.Button("刷新",()=>{if(page==1)Check();else Refresh();}));
  Children.Add(row);filters.MinHeight=42;Children.Add(filters);
  scroll.Content=list;Children.Add(scroll);status.Margin=new(0,6,0,0);Children.Add(status);
 }
 void Note(string text){status.Text=text;status.ToolTip=text;}
 void Switch(int index){
  if(busy)return;page=index;heading.Text=new[]{"找软件","软件更新","卸载管理"}[index];query.Clear();Draw();Easy.Reveal(scroll,45);
  if(page==1&&offers==null)Check();
 }
 public void Refresh(){installed=Packages.Read();cache.Clear();Draw();}
 W.UIElement Badge(App a,Installed local,string name){
  var b=new C.Border{Height=42,Width=42,CornerRadius=new(12),Margin=new(0,0,13,0),Background=Paint("#F0E9FC")};
  if(local!=null&&local.Icon!="")try{
   string file=System.Text.RegularExpressions.Regex.Replace(local.Icon,@",\s*-?\d+$","").Trim('"');
   if(file.Length>3&&file[1]==':'&&file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&SweepEngine.Safe(file)){
    if(!cache.TryGetValue(file,out var source)){
     using var icon=System.Drawing.Icon.ExtractAssociatedIcon(file);
     source=System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(icon.Handle,W.Int32Rect.Empty,W.Media.Imaging.BitmapSizeOptions.FromWidthAndHeight(32,32));source.Freeze();cache[file]=source;
    }
    b.Background=M.Brushes.White;b.Child=new C.Image{Source=source,Width=32,Height=32};return b;
   }
  }catch{}
  if(!string.IsNullOrEmpty(a?.Path))try{
   var color=(M.SolidColorBrush)Paint("#"+a.Color);
   b.Background=new M.SolidColorBrush(M.Color.FromArgb(25,color.Color.R,color.Color.G,color.Color.B));
   b.Child=new System.Windows.Shapes.Path{Data=M.Geometry.Parse(a.Path),Fill=color.Color.R+color.Color.G+color.Color.B>660?Paint("#645483"):color,Stretch=M.Stretch.Uniform,Width=26,Height=26};return b;
  }catch{}
  var symbol=Easy.Text(a?.Name switch{"Everything"=>"⌕","Snipaste"=>"✂","腾讯会议"=>"◉","VS Code"=>"〈〉","钉钉"=>"⚡","PowerToys"=>"⚙","Sumatra PDF"=>"PDF",_=>System.Globalization.StringInfo.GetNextTextElement(name).ToUpperInvariant()},a?.Name=="Sumatra PDF"?13:18,true,"#69438F");symbol.HorizontalAlignment=W.HorizontalAlignment.Center;b.Child=symbol;return b;
 }
 void Draw(){
  if(busy)return;
  list.Children.Clear();filters.Children.Clear();scroll.ScrollToTop();
  var term=query.Text.Trim();
    if(page==1)heading.Text=offers==null?"软件更新":$"软件更新  ·  {offers.Count}";
  if(page==0&&term!=""){
   filters.Children.Add(Easy.Text("按名称搜索  ·  本地精选和 WinGet 结果合并显示，旧版单独标注。",13));
   Results(term);return;
  }
  if(page==0)foreach(var group in new[]{"全部","精选"}.Concat(catalog.Select(a=>a.Group).Distinct())){
   var b=Easy.Button(group,()=>{category=group;query.Clear();Draw();});b.Padding=new(10,5,10,5);Active(b,group==category&&term=="");filters.Children.Add(b);
  }
  else if(page==2&&remaining.Count>0){
   filters.Children.Add(Easy.Button("继续检查残留",()=>{Residue.Review(W.Window.GetWindow(this),lastApp,remaining);Draw();}));
   filters.Children.Add(Easy.Text(lastApp+"  ·  "+remaining.Count+" 项待核对",13));
  }
  else filters.Children.Add(Easy.Text(page==1?"按需更新，先保存正在编辑的文件。版本信息来自 WinGet。":"点击卸载后仍需确认。成功移除后，龙龙会自动检查可能的残留。",13));
  bool Has(string s)=>s.Contains(term,StringComparison.OrdinalIgnoreCase);
  void Line(App a,Installed item,Offer offer,string name,string detail,string meta,string sub){
   var row=Easy.Row();row.Children.Add(Badge(a,item,name));row.Children.Add(Easy.Pair(name,detail,265));row.Children.Add(Easy.Pair(meta,sub,181));
   if(page==0&&a.Site!="")row.Children.Add(Easy.Button("官网",()=>Process.Start(new ProcessStartInfo("https://"+a.Site+"/"){UseShellExecute=true})));
   if(offer!=null&&page!=2)row.Children.Add(Easy.Button("更新",()=>Operate(null,offer,null)));
   if(item!=null){
    if(page==0&&offer==null)row.Children.Add(Easy.Button("管理",()=>{if(OpenManagement!=null)OpenManagement();else Switch(2);query.Text=item.Name;}));
    if(page==2&&item.Removable)row.Children.Add(Easy.Button("卸载",()=>Operate(null,null,item)));
    else if(page==2)row.Children.Add(Easy.Text("仅查看",13));
   }else if(offer==null)row.Children.Add(Easy.Button("安装",()=>Operate(a,null,null)));
   list.Children.Add(Easy.Card(row));
  }
  if(page==0){
   var featured=new[]{"微信","QQ","Chrome","7-Zip","Everything","VLC","LibreOffice","Sumatra PDF","OBS Studio","Snipaste","VS Code","Notepad++"};
   var selection=term!=""?catalog.Where(a=>Has(a.Name+" "+a.Id+" "+a.Group+" "+a.Hint+" "+a.Match)):category=="精选"?featured.Select(n=>catalog.Single(a=>a.Name==n)):catalog.Where(a=>category=="全部"||a.Group==category).OrderBy(a=>category=="全部"&&featured.Contains(a.Name)?Array.IndexOf(featured,a.Name):100);
   foreach(var a in selection){
    var x=installed.FirstOrDefault(i=>Match(i.Name,a));
    var u=offers?.FirstOrDefault(o=>o.Id==a.Id);
    Line(a,x,u,a.Name,a.Hint,x==null?a.Group:"已安装",u!=null?"新版 "+u.New:x?.Version??"可安装");
   }
  }else if(page==1){
   foreach(var u in (offers??[]).Where(u=>Has(u.Name+" "+u.Id))){
    var a=catalog.FirstOrDefault(a=>a.Id==u.Id);var x=installed.FirstOrDefault(x=>x.Name==u.Name);
    Line(a,x,u,u.Name,a?.Hint??u.Id,"新版 "+u.New,"当前 "+u.Version);
   }
  }else foreach(var x in installed.Where(x=>Has(x.Name+" "+x.Maker))){
   var u=offers?.FirstOrDefault(o=>o.Name==x.Name);
   Line(Known(x.Name),x,u,x.Name,x.Maker,x.Version==""?"未登记版本":x.Version,u==null?"本机软件":"可更新到 "+u.New);
  }
  count.Text=$"当前 {list.Children.Count} 款";
  if(list.Children.Count==0)list.Children.Add(Easy.Text(page==1&&term==""?(offers==null?"点「刷新」获取可用版本。":"本次未找到可识别的更新。"):"未找到匹配项，请换个关键词。"));
  Note(page==0?"输入软件名可自动搜索 WinGet。安装前先查看发布者与下载地址。":page==2?"只展示登记的桌面软件。部分软件会打开自己的卸载向导。":"从 WinGet 默认源获取安装包，安装前请核对发布者和附加选项。");
 }
 void Lock(bool on){busy=on;IsEnabled=!on;}
 async void Check(){
  if(busy)return;
  CancelLookup();page=1;query.Clear();Draw();Lock(true);Note("正在核对软件源并检查更新…");
  try{
   if(!await Source(Winget))throw new IOException("无法确认 WinGet 默认源。");
   offers=await Packages.Updates();Lock(false);Refresh();Note($"发现 {offers.Count} 项可识别更新，未自动安装。");
  }catch(Exception ex){Note("检查未完成。"+ex.Message);}
  finally{Lock(false);}
 }
 async void Operate(App add,Offer update,Installed remove,string version=null,bool installedAlready=false){
  if(busy)return;
  string verb=add!=null?"安装":update!=null?"更新":"卸载";
  string name=add?.Name??update?.Name??remove.Name;
  var detail=remove!=null?$"{remove.Maker}   {remove.Version}\n卸载可能移除本地数据。完成后仅扫描残留，不自动清理。":update!=null?$"{update.Version} → {update.New}\n{update.Id}\n请保存工作，更新可能关闭软件。":add.Id+"\n请检查安装向导的发布者及附加选项。";
  if(remove!=null&&W.MessageBox.Show(W.Window.GetWindow(this),$"确定{verb}「{name}」？\n{detail}","确认"+verb,W.MessageBoxButton.YesNo,W.MessageBoxImage.Warning,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
  CancelLookup();Lock(true);Note("正在核对软件源…");
  try{
   if(!await Source(Winget))throw new IOException("无法确认默认软件源，请检查 Windows 应用安装程序。");
   if(remove==null){
    Note("正在核对 "+name+" 的版本、发布者和下载地址…");
    var info=await Online.Inspect(add?.Id??update.Id,version??update?.New,default);
    version=info.Version;
    if(!Confirm(name,info,verb,installedAlready)||installedAlready){Note("未进行安装或更新。");return;}
    if(!await Source(Winget))throw new IOException("软件源发生变化，已取消。");
   }
   if(remove!=null){
    var fresh=Packages.Read();
    if(!fresh.Contains(remove)||fresh.Count(i=>i.Name.Equals(name,StringComparison.OrdinalIgnoreCase))!=1)throw new IOException("登记信息变更或存在同名软件，未卸载。请刷新。");
   }
   string[] args=remove!=null?Packages.Remove(remove):update!=null?["upgrade","--source","winget","--id",update.Id,"--exact","--version",update.New,"--interactive"]:["install","--source","winget","--id",add.Id,"--exact","--version",version,"--interactive","--no-upgrade"];
   Note($"正在{verb} {name}，请查看软件自己的向导。");
   using var proc=Process.Start(Packages.Command(args));await proc.WaitForExitAsync();
   if(proc.ExitCode!=0)throw new IOException($"已取消、无法匹配或操作失败（{proc.ExitCode:X8}），没有清理文件。");
   offers?.RemoveAll(u=>u.Id==update?.Id||u.Name==name);
   if(remove==null){Maintenance.Log(verb+"程序报告完成");Note(verb+"完成，请刷新核对版本。");return;}
   var after=Packages.Read();
   if(after.Any(x=>x.Key==remove.Key||x.Name==name||Residue.Names(x.Name).Intersect(Residue.Names(name),StringComparer.OrdinalIgnoreCase).Any())){Note("仍有相同软件登记，已跳过残留清理。");return;}
   Maintenance.Log("软件卸载");Note("卸载已完成，正在检查缓存与日志…");
   using var timeout=new CancellationTokenSource(30000);
   string[] roots=[Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),Path.GetTempPath()];
   var files=await Task.Run(()=>Residue.Find(name,roots,timeout.Token));
   Note(files.Count==0?"已卸载，在可访问的同名目录中未发现可清理的缓存与日志。":"卸载完成，残留文件由你选择处理。");
   if(files.Count>0){
    remaining=files;lastApp=name;
    if(IsLoaded)Residue.Review(W.Window.GetWindow(this),name,files);
    Note(files.Count==0?"所选文件已暂存，可从文件小助手恢复。":"尚有 "+files.Count+" 项未处理，可在「卸载管理」继续检查。");
   }
  }catch(OperationCanceledException){Note("卸载后扫描超时，未清理任何残留。");}
  catch(Exception e){Note(e.Message);}
  finally{var note=status.Text;Lock(false);Refresh();Note(note);}
 }
 internal void Preview(List<Offer> latest,Action<string> snapshot){
  if(catalog.Length!=66||catalog.Select(a=>a.Id).Distinct().Count()!=66||list.Children.Count!=66)throw new Exception("catalog");
  foreach(var group in catalog.Select(a=>a.Group).Distinct()){category=group;Draw();if(list.Children.Count==0)throw new Exception("category");}
  offers=latest;Switch(1);snapshot("版本更新.png");Switch(2);snapshot("卸载管理.png");
 }
 internal static async Task<bool> Source(string exe){
  var psi=new ProcessStartInfo(exe){UseShellExecute=false,WorkingDirectory=Environment.SystemDirectory,RedirectStandardOutput=true,CreateNoWindow=true,ArgumentList={"source","export","winget"}};
  using var proc=Process.Start(psi);
  using var cancel=new CancellationTokenSource(15000);
  var text=await proc.StandardOutput.ReadToEndAsync(cancel.Token);
  await proc.WaitForExitAsync(cancel.Token);
  if(proc.ExitCode!=0)return false;
  using var json=System.Text.Json.JsonDocument.Parse(text.Trim());
  var src=json.RootElement;
  return src.GetProperty("Arg").GetString()?.TrimEnd('/')=="https://cdn.winget.microsoft.com/cache"&&src.GetProperty("Identifier").GetString()=="Microsoft.Winget.Source_8wekyb3d8bbwe";
 }
 public static string Winget=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Microsoft\WindowsApps\winget.exe");
}
