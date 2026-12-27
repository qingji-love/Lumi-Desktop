using System.IO.Pipes;
using System.Diagnostics;
using System.Text.Json;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Collections.Concurrent;

record GuardSettings(string[] Paths,bool Enabled,bool Background=false,int Owner=0,long Started=0,Guid Generation=default);
record GuardStatus(Guid Generation,string State,int Checked,int Errors,int Pid,bool Running);
sealed partial class Guardian:IDisposable{
 readonly string home,pipe;
 readonly Guid test;
 string Config=>Path.Combine(home,"receive.json");
 string Inbox=>Path.Combine(home,"Inbox");
 readonly CancellationTokenSource end=new();
 public readonly ConcurrentQueue<RiskHit> Pending=new();
 public Action<RiskHit> Alert;
 public GuardSettings Settings{get;private set;}=new([],false);
 public string[] Paths=>Settings.Paths;
 public volatile string State="未启用";
 public int Checked,Errors;
 public bool Online;
 public Guardian(Guid sandbox=default){
  test=sandbox;
  home=test==default?Preferences.Folder:Path.Combine(Path.GetTempPath(),"LumiAgent-"+test.ToString("N"));
  pipe="Lumi011-"+WindowsIdentity.GetCurrent().User.Value+"-"+Process.GetCurrentProcess().SessionId+"-"+test.ToString("N");
  try{Settings=Read();}catch{State="无法读取设置，请检查配置。";}
 }
 GuardSettings Read()=>File.Exists(Config)?JsonSerializer.Deserialize<GuardSettings>(File.ReadAllBytes(Config))??throw new IOException():new([],false);
 static void Write(string path,byte[] bytes){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){f.Write(bytes);f.Flush(true);}
  File.Move(tmp,path,true);
 }
 void Save(GuardSettings next){
  Write(Config,JsonSerializer.SerializeToUtf8Bytes(next));Settings=next;
 }
 internal bool Running(){
  if(!Mutex.TryOpenExisting(@"Local\"+pipe,out var handle))return false;
  handle.Dispose();return true;
 }
 public void Configure(string[] paths,bool enable,bool background){
  paths=paths.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
  if(enable&&(!EngineKit.Ready||paths.Length==0||paths.Any(p=>!Receive.Valid(p))))throw new IOException("请检查目录与扫描组件。");
  using var current=Process.GetCurrentProcess();
  Save(new(paths,enable,background,current.Id,current.StartTime.ToUniversalTime().Ticks,Guid.NewGuid()));
  State=enable?"正在连接守护进程…":"正在暂停…";Online=false;
  if(enable&&!Running())Launch();
 }
 void Launch(){
   var p=new ProcessStartInfo(Environment.ProcessPath){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=AppContext.BaseDirectory};
   p.ArgumentList.Add("--receive-agent");if(test!=default)p.ArgumentList.Add(test.ToString("N"));
   Process.Start(p)?.Dispose();
 }
 public void Start(){
  try{if(Settings.Enabled)Configure(Paths,true,Settings.Background);}catch(Exception e){State=e.Message;}
  _=Task.Run(Poll);
 }
 public void Dispose(){end.Cancel();}
 readonly object sync=new();
 public void Resolve(RiskHit hit){lock(sync){
  if(!Pending.TryPeek(out var next)||!ReferenceEquals(next,hit))return;
  if(Guid.TryParseExact(hit.Id,"N",out _))File.Delete(Path.Combine(Inbox,hit.Id+".notice"));
  Pending.TryDequeue(out _);Record("提醒已处理");
 }}
 void Store(RiskHit h){
  var id=Guid.NewGuid().ToString("N");
  if(Directory.Exists(Inbox)&&Directory.EnumerateFiles(Inbox,"*.notice").Take(200).Count()>=200)throw new IOException();
  var data=JsonSerializer.SerializeToUtf8Bytes(h with{Id=id});
  Write(Path.Combine(Inbox,id+".notice"),ProtectedData.Protect(data,null,DataProtectionScope.CurrentUser));
 }
 void Load(){
  if(!Directory.Exists(Inbox))return;
  var known=Pending.Select(h=>h.Id).ToHashSet();
  foreach(var file in new DirectoryInfo(Inbox).EnumerateFiles("*.notice").Take(200).OrderBy(f=>f.CreationTimeUtc)){
   string id=Path.GetFileNameWithoutExtension(file.Name);
   if(known.Contains(id)||!Guid.TryParseExact(id,"N",out _)||file.Length>1048576)continue;
   try{
    var hit=JsonSerializer.Deserialize<RiskHit>(ProtectedData.Unprotect(File.ReadAllBytes(file.FullName),null,DataProtectionScope.CurrentUser));
    if(hit?.Id!=id||hit.Row==null)continue;
    Pending.Enqueue(hit);Record(hit.Rules.Length==0?"收到一条用途提示":"文件命中规则，请复核");Alert?.Invoke(hit);
   }catch{State="提醒记录读取失败，请手动复查。";}
  }
 }
 async Task Poll(){
  var ct=end.Token;bool? lastEnabled=null;int lastErrors=0;bool connected=false;Guid observed=default;
  while(!ct.IsCancellationRequested){
   try{
    lock(sync)Load();var config=Read();Settings=config;
    if(config.Enabled!=lastEnabled){
     if(config.Enabled||lastEnabled!=null)Record(config.Enabled?"已请求开启接收守护":"用户已暂停守护");
     lastEnabled=config.Enabled;
    }
    if(observed!=config.Generation){observed=config.Generation;connected=false;lastErrors=0;misses=0;attempts.Clear();Online=false;}
    if(!config.Enabled){State="已暂停";Online=false;}
    else{
     using var client=new NamedPipeClientStream(".",pipe,PipeDirection.In,System.IO.Pipes.PipeOptions.Asynchronous|System.IO.Pipes.PipeOptions.CurrentUserOnly);
     using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(2500);
     await client.ConnectAsync(1200,timeout.Token);
     var status=await JsonSerializer.DeserializeAsync<GuardStatus>(client,cancellationToken:timeout.Token);
     if(status.Generation==Settings.Generation){
      if(!connected||Online!=status.Running)Record(status.Running?"已连接后台守护":"后台已连接，目录监听异常");
      if(status.Errors>lastErrors)Record("监听或检查出现异常，建议补扫");
      lastErrors=status.Errors;connected=true;misses=0;
      Checked=status.Checked;Errors=status.Errors;Online=status.Running;
      State=$"后台 {status.Pid}  ·  {status.State}";
     }
    }
   }catch{
    if(ct.IsCancellationRequested)return;
    if(connected)Record("守护连接中断，期间可能漏检");
    connected=false;Online=false;
    try{Recover(observed);}catch{State="无法恢复守护，请检查目录与权限。";}
   }
   try{await Task.Delay(1300,ct);}catch{return;}
  }
 }
 static bool Alive(GuardSettings c){
  if(c.Background)return true;
  try{using var owner=Process.GetProcessById(c.Owner);return !owner.HasExited&&owner.StartTime.ToUniversalTime().Ticks==c.Started;}catch{return false;}
 }
 async Task Report(Receive scan){
  while(!end.IsCancellationRequested){
   try{
    using var server=new NamedPipeServerStream(pipe,PipeDirection.Out,1,PipeTransmissionMode.Byte,System.IO.Pipes.PipeOptions.Asynchronous|System.IO.Pipes.PipeOptions.CurrentUserOnly);
    await server.WaitForConnectionAsync(end.Token);
    var s=new GuardStatus(Settings.Generation,scan.State,scan.Checked,scan.Errors,Environment.ProcessId,scan.Enabled);
    using var limit=CancellationTokenSource.CreateLinkedTokenSource(end.Token);limit.CancelAfter(1500);
    await JsonSerializer.SerializeAsync(server,s,cancellationToken:limit.Token);
    await server.FlushAsync(limit.Token);
   }catch{if(end.IsCancellationRequested)return;await Task.Delay(250);}
  }
 }
 public void Run(){
  using var mutex=new Mutex(true,@"Local\"+pipe,out bool first);if(!first)return;
  using var scan=new Receive(true);
  using var menu=new ContextMenuStrip();
  using var tray=new NotifyIcon{Text="小龙娘 · 接收文件守护",Icon=SystemIcons.Shield,ContextMenuStrip=menu,Visible=test==default};
  using var tick=new System.Windows.Forms.Timer{Interval=750};

  menu.Items.Add("暂停守护并退出后台",null,(_,_)=>{
   try{Save(Settings with{Enabled=false,Generation=Guid.NewGuid()});Application.ExitThread();}
   catch(Exception e){MessageBox.Show(e.Message);}
  });
  int notify=0;
  scan.Alert=h=>{
   try{
    Store(h);
    if(test==default&&!Alive(Settings with{Background=false}))Interlocked.Exchange(ref notify,1);
   }catch{Interlocked.Increment(ref scan.Errors);scan.State="无法保存提醒，请手动复查。";}
   finally{scan.Pending.TryDequeue(out _);}
  };
  long retry=0;
  bool Apply(bool initial){
   try{
    var next=Read();if(!next.Enabled||!Alive(next))return false;
    bool check=Environment.TickCount64>=retry;
    if(check)retry=Environment.TickCount64+15000;
    bool repair=check&&!initial&&!scan.Healthy(next.Paths);
    if(initial||repair||next.Generation!=Settings.Generation){
     if(test!=default&&next.Paths.Any(p=>p!=Path.Combine(home,"files")))return false;
     if(initial||repair||!scan.Enabled||!next.Paths.SequenceEqual(Settings.Paths,StringComparer.OrdinalIgnoreCase))scan.Configure(next.Paths,true,false);
     if(repair){Interlocked.Increment(ref scan.Errors);scan.State+=" · 重连期间请补扫";}
     Settings=next;
    }
    return true;
   }catch{return false;}
  }
  if(!Apply(true))return;
  _=Task.Run(()=>Report(scan));
  tick.Tick+=(_,_)=>{if(test!=default&&File.Exists(Path.Combine(home,"disconnect.qa"))){File.Delete(Path.Combine(home,"disconnect.qa"));Application.ExitThread();return;}if(!Apply(false))Application.ExitThread();else if(Interlocked.Exchange(ref notify,0)==1)tray.ShowBalloonTip(3500,"龙龙的接收守护","有新的文件提示，打开管家查看。",ToolTipIcon.Info);};
  tick.Start();Application.Run();end.Cancel();tray.Visible=false;
 }
}
