using System.Text.Json;
using System.Diagnostics;
record GuardEvent(DateTimeOffset At,string Message);
sealed partial class Guardian{
 readonly object logLock=new();
 readonly Queue<long> attempts=new();
 int misses;
 string LogFile=>Path.Combine(home,"guard-events.json");
 public GuardEvent[] Events(){
  lock(logLock){
   try{
    if(!File.Exists(LogFile)||new FileInfo(LogFile).Length>131072)return [];
    return JsonSerializer.Deserialize<GuardEvent[]>(File.ReadAllBytes(LogFile))
      .Where(x=>x.At>DateTimeOffset.UtcNow.AddDays(-7)).Take(100).ToArray();
   }catch{return [];}
  }
 }
 public void ClearEvents(){lock(logLock)File.Delete(LogFile);}
 public void Record(string text){
  lock(logLock)try{
   var items=Events().Prepend(new GuardEvent(DateTimeOffset.UtcNow,text)).Take(100).ToArray();
   Write(LogFile,JsonSerializer.SerializeToUtf8Bytes(items));
  }catch{}
 }
 void Recover(Guid generation){
  State="连接中断，正在复核后台状态。";
  if(++misses<2||end.IsCancellationRequested)return;
  var current=Read();
  if(!current.Enabled||current.Generation!=generation||current.Owner!=Environment.ProcessId||!Alive(current with{Background=false}))return;
  if(Running()){State="后台未响应，请稍后复查并补扫。";return;}
  var now=Environment.TickCount64;
  while(attempts.Count>0&&now-attempts.Peek()>300000)attempts.Dequeue();
  if(attempts.Count>=2){State="多次中断，已暂停自动重试。请手动检查。";return;}
  if(!EngineKit.Ready||!current.Paths.Any(Receive.Valid)){State="组件或接收目录不可用，请重新设置。";return;}
  if(end.IsCancellationRequested||!SameRequest(current))return;
  attempts.Enqueue(now);misses=0;
  Record("后台意外退出，尝试恢复监听，请补扫中断期间的文件");
  State="正在重启守护进程…";Launch();
 }
 bool SameRequest(GuardSettings expected){
  var current=Read();
  return current.Enabled&&current.Generation==expected.Generation&&current.Owner==Environment.ProcessId;
 }
}
