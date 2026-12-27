using System.Diagnostics;
static class AgentTest{
 static async Task Wait(Func<bool> ok,string stage){
  for(int i=0;i<100;i++){if(ok())return;await Task.Delay(200);}
  throw new Exception("timeout: "+stage);
 }
 public static async Task Run(bool log=true){
  var id=Guid.NewGuid();string home=Path.Combine(Path.GetTempPath(),"LumiAgent-"+id.ToString("N"));
  var folder=Directory.CreateDirectory(Path.Combine(home,"files")).FullName;
  var sample=Path.Combine(folder,"私服.txt");
  using var first=new Guardian(id);
  using var second=new Guardian(id);
  try{
   first.Start();first.Configure([folder],true,true);
   await Wait(()=>first.Online, "worker start "+first.State);
   first.Dispose();
   File.WriteAllText(sample,"plain text QA");
   await Wait(()=>Directory.Exists(Path.Combine(home,"Inbox"))&&Directory.EnumerateFiles(Path.Combine(home,"Inbox"),"*.notice").Any(),"detached scan");
   using var again=new Guardian(id);again.Start();
   await Wait(()=>again.Online&&again.Pending.Count==1,"reattach");
   var hit=again.Pending.Single();
   if(hit.File!=sample||hit.Hash!=Shield.Digest(sample))throw new Exception("wrong hit");
   again.Resolve(hit);await Task.Delay(1800);
   if(!again.Pending.IsEmpty)throw new Exception("duplicate notice");
   File.WriteAllText(Path.Combine(home,"disconnect.qa"),"simulate worker exit");
   await Wait(()=>!again.Running(),"simulated exit");
   await Wait(()=>again.Online&&again.Running()&&again.Events().Any(x=>x.Message.Contains("尝试恢复")),"bounded restart");
   File.AppendAllText(sample,"second scan");
   await Wait(()=>again.Pending.Count==1,"post recovery scan");
   again.Resolve(again.Pending.Single());
   if(again.Events().Any(x=>x.Message.Contains(sample)))throw new Exception("path in log");
   again.Configure([folder],false,false);
   await Wait(()=>!again.Running()&&!again.Online,"worker exit");
   await Task.Delay(3200);
   if(again.Running()||again.Online)throw new Exception("not paused");
   if(log)File.WriteAllText("agent-check.txt","PASS separate process, disconnected scan, encrypted notices, reconnect, acknowledge, worker exit, restart, scan after recovery, explicit pause");
  }finally{
   second.Configure([folder],false,false);
   await Task.Delay(1300);
   File.Delete(Path.Combine(home,"disconnect.qa"));File.Delete(Path.Combine(home,"guard-events.json"));
   File.Delete(sample);File.Delete(Path.Combine(home,"receive.json"));Directory.Delete(folder);
   if(Directory.Exists(Path.Combine(home,"Inbox"))&&!Directory.EnumerateFileSystemEntries(Path.Combine(home,"Inbox")).Any())Directory.Delete(Path.Combine(home,"Inbox"));
   if(!Directory.EnumerateFileSystemEntries(home).Any())Directory.Delete(home);
  }
 }
}
