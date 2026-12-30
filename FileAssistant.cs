using C=System.Windows.Controls;
using W=System.Windows;
using System.Diagnostics;
sealed partial class FileAssistant:C.StackPanel{
 readonly C.StackPanel content=new();readonly C.WrapPanel bar=new();
 readonly C.TextBlock status=Easy.Text("",13);
 readonly C.ScrollViewer scroll=new(){MaxHeight=710,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto};
 readonly string[] labels=["大文件","重复文件","软件缓存","微信与 QQ","搬家与恢复"];
 readonly C.Button cancel;
 CancellationTokenSource current;
 int page;
 internal int CurrentPage=>page;
 string root="",source="",parent="";
 List<SweepItem> rows=[];
 int skipped;
 public bool Busy=>current!=null;
 public Action<string,List<SweepItem>,int> Categories;
 public Action Vault,OpenMove;
 readonly C.TextBlock title=Easy.Text("空间与大文件",24,true);
 public void RefreshFiles(){if(!Busy)Show(page);}
 public void InvalidateScan(){rows=[];root="";matches=[];RefreshFiles();}
 public FileAssistant(){
  VerticalAlignment=W.VerticalAlignment.Center;
  var line=new C.DockPanel();line.Background=SectorArt.Header();line.Height=52;title.Foreground=W.Media.Brushes.White;title.Margin=new(20,0,0,0);
  line.Children.Add(cancel=Easy.Button("停止任务",()=>current?.Cancel()));C.DockPanel.SetDock(cancel,C.Dock.Right);line.Children.Add(title);cancel.IsEnabled=false;cancel.Visibility=W.Visibility.Hidden;Children.Add(line);
  bar.Margin=new(0,9,0,5);Children.Add(bar);status.Margin=new(0,9,0,9);Children.Add(status);scroll.Content=content;Children.Add(scroll);Show(0);
 }
 static string Pick(string title){
  var d=new Microsoft.Win32.OpenFolderDialog{Title=title};return d.ShowDialog()==true?d.FolderName:null;
 }
 static void Open(string path,bool file=false){
  Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe")){UseShellExecute=false,Arguments=(file?"/select,":"")+"\""+path+"\""});
 }
 void Say(string text){status.Text=text;status.ToolTip=text;}
 void Info(string title,string text){
  var pair=Easy.Pair(title,text,double.NaN);var desc=(C.TextBlock)pair.Children[1];desc.TextWrapping=W.TextWrapping.Wrap;desc.FontSize=15;desc.Foreground=ToolVisuals.B("#DBEEFF");content.Children.Add(Easy.Card(pair));
 }
 static bool Confirm(string s)=>W.MessageBox.Show(s,"请确认",W.MessageBoxButton.YesNo,W.MessageBoxImage.Question,W.MessageBoxResult.No)==W.MessageBoxResult.Yes;
 async void Work(Func<CancellationToken,Task> action){
  if(Busy)return;using var c=new CancellationTokenSource();current=c;cancel.Visibility=W.Visibility.Visible;cancel.IsEnabled=true;bar.IsEnabled=content.IsEnabled=false;
  try{await action(c.Token);}
  catch(OperationCanceledException){Say("已停止。复制中的目标文件会保留，请核对后再处理。");}
  catch(Exception e){Say("未完成，请核对文件和路径。");W.MessageBox.Show(e.Message+(page==4?"\n请查看搬家记录。若有未完成的副本，核对前请保留两处文件。":""),"龙龙提醒");}
  finally{current=null;cancel.Visibility=W.Visibility.Hidden;cancel.IsEnabled=false;bar.IsEnabled=content.IsEnabled=true;if(page==4)Moves();}
 }
 public void Show(int n){
  if(Busy)return;page=n;Easy.Reveal(content,50);title.Text=n==0?"空间与大文件":labels[n];scroll.ScrollToTop();bar.Children.Clear();content.Children.Clear();
  if(n==4){
   bar.Children.Add(Easy.Button("① 选原文件夹",()=>{source=Pick("选择个人资料文件夹")??source;Moves();}));
   bar.Children.Add(Easy.Button("② 选存放位置",()=>{parent=Pick("选择目标盘上的存放位置")??parent;Moves();}));
   bar.Children.Add(Easy.Button("③ 检查并搬家",Move));bar.Children.Add(Easy.Button("刷新记录",Moves));
   Say("先退出使用这些文件的软件。建议先用一小份资料试搬。");Moves();return;
  }

  if(root.Length>0)bar.Children.Add(Easy.Button("按类别整理",()=>Categories?.Invoke(root,rows,skipped)));
  var choose=Easy.Button("选择文件夹",()=>{if(Pick("选择要整理的文件夹或分区") is string dir)Scan(dir);});
  choose.Background=ToolVisuals.B("#258ECBFF");choose.Foreground=W.Media.Brushes.White;bar.Children.Add(choose);
  if(n==2)bar.Children.Add(Easy.Button("找本机应用缓存",()=>Scan(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))));
  if(n==3)bar.Children.Add(Easy.Button("查找文档里的聊天资料",()=>Scan(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments))));
  var pathText=Easy.Text(root.Length==0?"可选择分区或文件夹，不会自动清理。":root,13);pathText.MaxWidth=page is 2 or 3?215:390;bar.Children.Add(pathText);
  Results();
 }
 void Scan(string dir)=>Work(async ct=>{
  Say("正在统计文件大小和类型…");var engine=new SweepEngine{Gentle=true};
  var result=await Task.Run(()=>engine.Scan(dir,ct),ct);
  matches=[];root=dir;rows=result;skipped=engine.Skipped;
  current=null;Show(page);
 });
 public static string Chat(string p)=>Plain.Origin(p) switch{"微信目录"=>"微信","QQ 目录"=>"QQ",_=>null};
 public static bool Cache(SweepItem r)=>r.Group.Contains("缓存")||new[]{@"\Cache\",@"\Code Cache\",@"\GPUCache\",@"\CacheStorage\"}.Any(k=>r.File.Contains(k,StringComparison.OrdinalIgnoreCase));
 static string ChatKind(SweepItem r)=>Cache(r)?"缓存 · 确认后再清理":Path.GetExtension(r.File).ToLowerInvariant() switch{
  ".db" or ".db3" or ".sqlite" or ".dat"=>"聊天记录或加密数据 · 保留",
  ".mp4" or ".mov" or ".avi" or ".jpg" or ".png" or ".gif" or ".amr"=>"图片、语音和视频 · 先备份",
  _=>"附件与其他数据 · 先核对"};
 void Results(){
  content.Children.Clear();scroll.ScrollToTop();
  Say(root.Length==0?"一次扫描可查看大文件、重复文件、软件缓存和聊天资料。":$"已查看 {rows.Count:N0} 个文件   ·   跳过 {skipped:N0} 项   ·   下方按大小排序，右侧按钮可打开文件位置。");
  if(root.Length==0){
   Info("选择要扫描的位置",page switch{0=>"大文件按占用排序，显示 100 MiB 以上的前 200 项。",1=>"先按大小筛选，再核对内容。扫描不会自动删除文件。",2=>"可以扫描磁盘，或直接查找当前用户的应用缓存。",_=>"按类型查看聊天资料。备份和迁移聊天记录请使用原软件。"});
   var disks=new C.Primitives.UniformGrid{Columns=2};content.Children.Add(disks);foreach(var disk in DriveInfo.GetDrives())try{
    if(disk.DriveType!=DriveType.Fixed||!disk.IsReady)continue;
    long free=disk.AvailableFreeSpace,total=disk.TotalSize;
    var line=new C.DockPanel{LastChildFill=true};
    var symbol=ToolVisuals.Symbol("\uEDA2","#1BAACFFF","#A8D4FF",36);symbol.Margin=new(2,0,12,0);line.Children.Add(symbol);
    var name=Easy.Text(disk.Name[..2]+"  "+(disk.VolumeLabel.Length>0?disk.VolumeLabel:"本地磁盘"),16,true);
    var p=new C.StackPanel{Margin=new(0,7,8,7)};p.Children.Add(name);name.Margin=new(0,0,0,6);
    p.Children.Add(Easy.Text($"可用 {SweepItem.Format(free)}   /   总共 {SweepItem.Format(total)}",13));
    p.Children.Add(new C.ProgressBar{Height=3,Margin=new(0,6,0,0),Maximum=total,Value=total-free,Foreground=free<total/10?W.Media.Brushes.IndianRed:ToolVisuals.B("#A8D4FF"),Background=ToolVisuals.B("#24D3E6FF"),BorderThickness=new(0)});
    var scan=Easy.Button("扫描此盘",()=>Scan(disk.Name));C.DockPanel.SetDock(scan,C.Dock.Right);line.Children.Add(scan);line.Children.Add(p);disks.Children.Add(Easy.Card(line));
   }catch(IOException){}
   return;
  }
  if(page==0){
   Info("哪些文件最占地方？","列出至少 100 MiB 的前 200 个文件。想移动资料，请先看看「搬家与恢复」。");
   foreach(var r in rows.Where(x=>x.Bytes>=104857600).OrderByDescending(x=>x.Bytes).Take(200))Item(r,Plain.Explain(r).use);
  }else if(page==1){
   var candidates=rows.Where(x=>x.Eligible&&x.Bytes>0).GroupBy(x=>x.Bytes).Where(g=>g.Count()>1).SelectMany(g=>g).ToList();
   Info("同样大，不一定相同",$"有 {candidates.Count:N0} 个大小相同的候选文件。核对需读取约 {SweepItem.Format(candidates.Sum(x=>x.Bytes))}。会跳过使用中、多重硬链接和受保护的文件。");
   var b=Easy.Button("核对内容，找出完全相同的文件",()=>Compare(candidates));b.IsEnabled=candidates.Count>0;content.Children.Add(b);
  }else{
   bool chat=page==3;
   Info(chat?"聊天记录优先保留":"这些空间可能属于谁？",chat?"支持微信、QQ 常见目录。建议在聊天软件里备份、清理或迁移记录。自定义位置请选包含账号资料的文件夹。":"按常见目录和名称估计来源。缓存可能含离线内容，请先关闭软件，再逐项检查。");
   var groups=rows.Where(r=>chat?Chat(r.File)!=null:Cache(r)).GroupBy(r=>chat?Chat(r.File)+"  ·  "+ChatKind(r):Plain.Origin(r.File)).OrderByDescending(g=>g.Sum(x=>x.Bytes));
   foreach(var g in groups.Take(150)){
    var row=Easy.Row();row.Children.Add(Easy.Pair(g.Key+"    "+SweepItem.Format(g.Sum(x=>x.Bytes)),g.Count()+" 个文件    "+Path.GetDirectoryName(g.First().File),588));
    row.Children.Add(Easy.Button("查看文件",()=>{content.Children.Clear();scroll.ScrollToTop();content.Children.Add(Easy.Button("返回分类",Results));Say("按大小列出前 200 个文件。");foreach(var x in g.OrderByDescending(x=>x.Bytes).Take(200))Item(x,Plain.Explain(x).use);}));
    content.Children.Add(Easy.Card(row));
   }
  }
  if(root.Length>0&&content.Children.Count==1)Info("这个范围内没有匹配项","可尝试选择其他文件夹。");
 }
 void Item(SweepItem r,string note){
  var line=Easy.Row();line.Children.Add(Easy.Pair(r.Name+"   ·   "+r.Size,r.File,575));line.Children.Add(Easy.Button("位置",()=>Open(r.File,true)));
  if(page==2&&r.Eligible&&Chat(r.File)==null)line.Children.Add(Easy.Button("暂存",()=>{if(!Confirm($"关闭软件并确认不再需要这份缓存后，移入暂存区？\n{r.File}\n可能需要重新下载离线内容。"))return;new SweepEngine().Hold(r);Maintenance.Log("暂存缓存");rows.Remove(r);Results();Say("已暂存。可在文件小助手的清理暂存区恢复。");}));
  else if(r.Eligible&&Chat(r.File)==null)line.Children.Add(Easy.Button("搬所在目录",()=>{source=Path.GetDirectoryName(r.File);parent="";OpenMove?.Invoke();}));
  var stack=new C.StackPanel();stack.Children.Add(line);stack.Children.Add(Easy.Text(note,13,false,"#BCCDE6"));content.Children.Add(Easy.Card(stack));
 }
 public static List<List<SweepItem>> Duplicates(List<SweepItem> candidates,CancellationToken ct,out int misses){
  misses=0;var map=new Dictionary<string,List<SweepItem>>();
  foreach(var x in candidates){
   ct.ThrowIfCancellationRequested();
   try{SweepEngine.Validate(x);string key=Convert.ToHexString(Relocate.Digest(x.File,ct));SweepEngine.Validate(x);if(!map.ContainsKey(key))map[key]=[];map[key].Add(x);}
   catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){misses++;}
  }
  return map.Values.Select(g=>g.DistinctBy(x=>x.File,StringComparer.OrdinalIgnoreCase).OrderByDescending(x=>x.Modified).ThenBy(x=>x.File,StringComparer.OrdinalIgnoreCase).ToList()).Where(g=>g.Count>1).OrderByDescending(g=>g[0].Bytes).ToList();
 }
 List<List<SweepItem>> matches=[];
 void Compare(List<SweepItem> list)=>Work(async ct=>{
  Say("正在核对内容。机械盘可能较慢，可随时停止。");int misses=0;matches=await Task.Run(()=>Duplicates(list,ct,out misses),ct);DrawMatches(misses);
 });
 void DrawMatches(int misses){
  content.Children.Clear();scroll.ScrollToTop();
  if(matches.Count==0){Say($"没有发现相同内容，跳过 {misses} 项。");return;}
  var all=matches.SelectMany((g,i)=>g.Select(x=>(file:x,keep:g[0],group:i+1))).ToArray();
  var chosen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  var actions=Easy.Row();content.Children.Add(actions);
  int offset=0;
  var cleanup=Easy.Button("删除所选",()=>{
   var plan=all.Where(p=>chosen.Contains(p.file.File)&&p.file!=p.keep).ToArray();
   if(plan.Length==0||!Confirm($"将全部结果页中选中的 {plan.Length} 份副本移至清理暂存区？每组保留修改时间最新的一份。软件可能依赖原路径。可在暂存区恢复，清空后才释放空间。"))return;
   Work(async ct=>{
    var done=new List<SweepItem>();
    try{
     await Task.Run(()=>{
      var engine=new SweepEngine();
      foreach(var group in plan.GroupBy(p=>p.keep)){
       try{
        var keep=group.Key;SweepEngine.Validate(keep);
        using var guard=File.OpenRead(keep.File);
        var digest=Relocate.Digest(keep.File,ct);
        foreach(var p in group){
         try{
          SweepEngine.Validate(p.file);
          if(!digest.SequenceEqual(Relocate.Digest(p.file.File,ct)))continue;
          ct.ThrowIfCancellationRequested();engine.Hold(p.file);done.Add(p.file);
         }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){}
        }
       }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException){}
      }
     });
    }catch(OperationCanceledException){}
    finally{
     var moved=done.Select(x=>x.File).ToHashSet(StringComparer.OrdinalIgnoreCase);
     rows.RemoveAll(x=>moved.Contains(x.File));matches.Clear();Results();
     Say($"已暂存 {done.Count} 份，可在清理暂存区恢复。未处理 {plan.Length-done.Count} 份，已停止或文件变化、占用。");
     if(done.Count>0)Maintenance.Log("批量暂存重复文件");
    }
   });
  });
  void Summary(){
   Say($"共 {matches.Count} 组 · 跳过 {misses} 项 · 已选 {chosen.Count} 份 · 每组锁定最新修改的一份，取消勾选可额外保留。");
   cleanup.IsEnabled=chosen.Count>0;
  }
  C.Button prev=null,next=null;var counter=Easy.Text("",13);
  actions.Children.Add(Easy.Button("全选副本（所有页）",()=>{foreach(var p in all)if(p.file!=p.keep)chosen.Add(p.file.File);Draw();}));
  actions.Children.Add(Easy.Button("取消全选",()=>{chosen.Clear();Draw();}));
  actions.Children.Add(cleanup);
  prev=Easy.Button("上一页",()=>{offset-=100;Draw();});
  next=Easy.Button("下一页",()=>{offset+=100;Draw();});
  if(all.Length>100){actions.Children.Add(prev);actions.Children.Add(counter);actions.Children.Add(next);}
  void Draw(){
   scroll.ScrollToTop();content.Children.RemoveRange(1,content.Children.Count-1);
   prev.IsEnabled=offset>0;next.IsEnabled=offset+100<all.Length;counter.Text=$"{offset/100+1} / {(all.Length+99)/100}";
   foreach(var p in all.Skip(offset).Take(100)){
    var x=p.file;bool keep=x==p.keep;
    var row=Easy.Row();
    var box=new C.CheckBox{IsEnabled=!keep,IsChecked=chosen.Contains(x.File),VerticalAlignment=W.VerticalAlignment.Center,Margin=new(8,0,14,0)};
    box.Click+=(_,_)=>{if(box.IsChecked==true)chosen.Add(x.File);else chosen.Remove(x.File);Summary();};
    row.Children.Add(box);
    row.Children.Add(Easy.Pair($"第 {p.group} 组 · {(keep?"保留最新":"副本")} · {new DateTime(x.Modified,DateTimeKind.Utc).ToLocalTime():yyyy-MM-dd HH:mm:ss} · {x.Size} · {x.Name}",x.File,600));
    row.Children.Add(Easy.Button("位置",()=>Open(x.File,true)));content.Children.Add(Easy.Card(row));
   }
   Summary();
  }
  Draw();
 }
 void Move(){
  if(source==""||parent==""){Say("请先选好原文件夹和目标位置。");return;}
  Work(async ct=>{
   Say("正在检查空间、文件占用和目录兼容性…");var m=Relocate.Plan(source,parent);
   var size=await Task.Run(()=>Relocate.Estimate(m,ct));
   if(!Confirm($"{size}\n从  {m.Source}\n到  {m.Target}\n\n已退出使用该目录的软件，并确认目标盘可信？\n旧路径将转到新目录。原件保留，暂不腾出空间。部分软件不支持目录联接。")){Say("没有搬动文件。");return;}
   var progress=new Progress<string>(s=>{if(Busy)Say(s);});Say("正在复制，原件仍在…");
   await Task.Run(()=>Relocate.Run(m,ct,progress));Maintenance.Log("资料搬家");Say("搬家成功！请通过原软件打开并检查文件，确认后再处理旧备份。");source="";
  });
 }
 void Moves(){
  content.Children.Clear();scroll.ScrollToTop();
  Info("原文件夹",source==""?"例如游戏截图、视频素材、模型资料等个人数据。":source);
  Info("新位置",parent==""?"选长期在线的固定 NTFS 磁盘，龙龙会自动创建同名文件夹。":Path.Combine(parent,Path.GetFileName(source)));
  Info("搬完以后，软件还找得到吗？","会在旧位置留一个自动转到新目录的入口。请勿删除入口或改变目标盘符。安装目录、同步盘和聊天数据库建议用原软件迁移。");
  Info("原件会保留，验证后再腾空间","若新位置已有改动，自动撤销会停止。确认软件可用后，可点「定位备份」自行处理旧副本，删除后将无法自动撤销。");
  foreach(var m in Relocate.History()){
   var active=Relocate.Linked(m);var backup=Directory.Exists(m.Backup);
   Info(active?"已连接  ·  "+m.Source:backup?"中断待恢复  ·  "+m.Source:"请核对副本  ·  "+m.Source,"新位置  "+m.Target+"\n原备份  "+m.Backup);
   var line=Easy.Row();content.Children.Add(line);
   if(Directory.Exists(m.Target))line.Children.Add(Easy.Button("查看新目录",()=>Open(m.Target)));
   if(backup){
    line.Children.Add(Easy.Button("定位备份",()=>Open(m.Backup,true)));
    line.Children.Add(Easy.Button("恢复原位置",()=>{
     if(Confirm("请先退出相关软件。恢复原来的文件夹？新位置的副本会保留。\n"+m.Source))Work(async ct=>{Say("正在检查两处内容…");await Task.Run(()=>Relocate.Undo(m,ct));Maintenance.Log("恢复搬家");Say("已恢复，目标副本仍保留。");});
    }));
   }
  }
 }
}
