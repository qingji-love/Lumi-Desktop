using System.Collections.Concurrent;

sealed class Receive:IDisposable{
 public static Guardian Live;
 public volatile bool Enabled;
 public volatile string State="未启用";
 public Action<RiskHit> Alert;
 public int Checked,Errors;
 public readonly ConcurrentQueue<RiskHit> Pending=new();
 readonly List<FileSystemWatcher> watchers=[];
 readonly ConcurrentDictionary<string,long> work=new(StringComparer.OrdinalIgnoreCase);
 CancellationTokenSource token;
 public Receive(bool testing=true){}
 public void Dispose(){
  token?.Cancel();foreach(var w in watchers)w.Dispose();watchers.Clear();work.Clear();Enabled=false;
 }
 public static bool Valid(string dir)=>Directory.Exists(dir)&&SweepEngine.Safe(dir)&&Path.GetFullPath(dir)==dir&&dir.Length>3&&!dir.StartsWith(Preferences.Folder,StringComparison.OrdinalIgnoreCase);
 public bool Healthy(string[] paths){
  try{return Enabled&&watchers.Count==paths.Length&&watchers.All(w=>w.EnableRaisingEvents&&Valid(w.Path));}catch{return false;}
 }
 public void Configure(string[] paths,bool on,bool save=true){
  if(on&&(paths.Length==0||!EngineKit.Ready))throw new IOException("请先选择目录并安装本地扫描组件。");
  Dispose();State="已暂停";
  if(!on)return;
  token=new();var ct=token.Token;
  foreach(var path in paths){
   try{
    if(!Valid(path))throw new IOException();
    var w=new FileSystemWatcher(path){IncludeSubdirectories=true,InternalBufferSize=32768,NotifyFilter=NotifyFilters.FileName|NotifyFilters.LastWrite|NotifyFilters.Size};
    void Queue(object sender,FileSystemEventArgs e){
     if(ct.IsCancellationRequested||e.FullPath.StartsWith(Preferences.Folder+"\\",StringComparison.OrdinalIgnoreCase))return;
     var ext=Path.GetExtension(e.FullPath).ToLowerInvariant();
     if(ext is ".tmp" or ".part" or ".crdownload" or ".download" or ".td" or ".partial" or ".opdownload")return;
     if(work.Count>=4096){Fail("队列已满，可能漏检，请手动扫描。");return;}
     work[e.FullPath]=Environment.TickCount64;
    }
    w.Created+=Queue;w.Changed+=Queue;w.Renamed+=Queue;w.Error+=(_,_)=>{if(!ct.IsCancellationRequested){Enabled=false;Fail("目录监听中断，等待重连，请手动补扫。");}};
    w.EnableRaisingEvents=true;watchers.Add(w);
   }catch{Fail("部分目录不可用，请检查设置。");}
  }
  Enabled=watchers.Any(w=>w.EnableRaisingEvents);
  State=$"正在监听 {watchers.Count(w=>w.EnableRaisingEvents)} / {paths.Length} 个目录"+(watchers.Count<paths.Length?"，将自动重试":"");
  if(Enabled)_=Task.Run(()=>Loop(ct));
 }
 void Fail(string why){Interlocked.Increment(ref Errors);State=why;}
 async Task Loop(CancellationToken ct){
  var scanner=new SweepEngine();var retries=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);

  while(!ct.IsCancellationRequested){
   try{
    await Task.Delay(500,ct);var batch=new List<SweepItem>();
    foreach(var pair in work.Where(p=>Environment.TickCount64-p.Value>=2000).Take(48)){
     ct.ThrowIfCancellationRequested();
     if(!((ICollection<KeyValuePair<string,long>>)work).Remove(pair))continue;
     var path=pair.Key;
     if(!File.Exists(path))continue;
     try{
      var row=scanner.Scan(path,ct).Single();
      using var handle=File.OpenRead(path);
      batch.Add(row);retries.Remove(path);
     }catch(OperationCanceledException){throw;}catch{
      if(retries.GetValueOrDefault(path)<8){retries[path]=retries.GetValueOrDefault(path)+1;work.TryAdd(path,Environment.TickCount64);}
      else{retries.Remove(path);Fail("文件被占用或不可读取，请手动复查。");}
     }
    }
    if(batch.Count==0)continue;
    State=$"正在检查 {batch.Count} 个文件";
    var report=await Shield.Scan(batch,ct);ct.ThrowIfCancellationRequested();
    if(report.Errors>0){Fail("部分文件未完成检查，请手动复查。");}

    foreach(var row in batch){
     ct.ThrowIfCancellationRequested();var f=new FileInfo(row.File);
     if(!f.Exists)continue;
     if(f.Length!=row.Bytes||f.LastWriteTimeUtc.Ticks!=row.Modified){work[row.File]=Environment.TickCount64;continue;}
     if(report.Errors==0){Interlocked.Increment(ref Checked);}
     foreach(var h in report.Hits.Where(h=>h.File==row.File)){
      if(Pending.Count>=200){Fail("待处理提示已满，请手动复查。");break;}
      Pending.Enqueue(h);Alert?.Invoke(h);
     }
    }
    if(report.Errors==0)State="监听中  ·  上次检查 "+DateTime.Now.ToString("HH:mm:ss");
   }catch(OperationCanceledException){return;}catch(Exception){if(!ct.IsCancellationRequested)Fail("扫描未完成，请检查引擎和文件权限并手动复查。");}
  }
 }
}
