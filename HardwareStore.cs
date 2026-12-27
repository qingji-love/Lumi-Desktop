using System.Text.Json;

record HardwareSnapshot(DateTimeOffset Updated,Dictionary<int,DiskLabel> Labels,string[] Specs,Volume[] Drives);
record HardwareResult(HardwareSnapshot Snapshot,string Warning="");
interface IHardwareInventory{
 HardwareResult Current{get;}
 bool Busy{get;}
 Task<HardwareResult> Get(bool refresh=false);
}

// One request serves all three views. The sampler only reads memory and performance counters.
sealed class HardwareStore(string path,Func<Task<HardwareSnapshot>> read,Func<DateTimeOffset> now):IHardwareInventory{
 static readonly TimeSpan Week=TimeSpan.FromDays(7);
 readonly object gate=new();
 Task<HardwareResult> pending;
 DateTimeOffset next;
 volatile HardwareResult current=new(null);
 public HardwareResult Current=>current;
 public bool Busy{get{lock(gate)return pending is {IsCompleted:false};}}
 public Task<HardwareResult> Get(bool refresh=false){
  lock(gate){
   if(pending is {IsCompleted:false})return pending;
   if(!refresh&&now()<next)return Task.FromResult(current);
   return pending=Task.Run(()=>Load(refresh));
  }
 }
 bool Valid(HardwareSnapshot s)=>s is {Labels:not null,Specs:{Length:>0},Drives:not null}
  &&s.Updated>default(DateTimeOffset)&&s.Updated<=now()
  &&s.Labels.All(x=>x.Key>=0&&x.Value is {Model:not null,Medium:not null})
  &&s.Specs.All(x=>!string.IsNullOrWhiteSpace(x))
  &&s.Drives.All(d=>d is {Drive:not null,Total:>0,Free:>=0}&&d.Free<=d.Total);
 async Task<HardwareResult> Load(bool refresh){
  if(current.Snapshot==null){
   try{
    if(File.Exists(path)){
     var saved=JsonSerializer.Deserialize<HardwareSnapshot>(File.ReadAllBytes(path));
     if(Valid(saved)){
      current=new(saved);
      next=saved.Updated+Week;
      if(!refresh&&now()<next)return current;
     }
    }
   }catch(Exception e)when(e is IOException or UnauthorizedAccessException or JsonException){}
  }
  HardwareSnapshot fresh;
  try{
   fresh=await read();
   if(!Valid(fresh)||fresh.Labels.Count==0&&current.Snapshot?.Labels.Count>0
    ||fresh.Drives.Length==0&&current.Snapshot?.Drives.Length>0)throw new IOException();
  }catch(Exception){
   // The performance timer must not keep retrying a failed hardware query.
   next=now()+Week;
   return current=new(current.Snapshot,current.Snapshot==null?"硬件读取失败，请手动重试。":"刷新失败，保留上次硬件信息。");
  }
  next=fresh.Updated+Week;
  string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   File.WriteAllBytes(temp,JsonSerializer.SerializeToUtf8Bytes(fresh));
   File.Move(temp,path,true);
   return current=new(fresh);
  }catch(Exception e)when(e is IOException or UnauthorizedAccessException){
   try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}
   return current=new(fresh,"缓存写入失败，本次运行仍可使用。");
  }
 }
}
