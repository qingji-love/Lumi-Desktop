static class AssistantCheck{
 public static void Run(){
  var root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"LumiMove-"+Guid.NewGuid().ToString("N"))).FullName;
  string sub=Directory.CreateDirectory(Path.Combine(root,"样例 数据")).FullName,b=Directory.CreateDirectory(Path.Combine(root,"目的")).FullName;
  string one=Path.Combine(sub,"a.txt"),two=Path.Combine(sub,"b.txt"),three=Path.Combine(sub,"c.txt");
  File.WriteAllText(one,"123");File.WriteAllText(two,"123");File.WriteAllText(three,"456");
  File.SetLastWriteTimeUtc(one,DateTime.UtcNow.AddDays(-2));
  var items=new SweepEngine().Scan(root,default);
  if(FileAssistant.Duplicates(items,default,out _).Single().Count!=2)throw new Exception("duplicate");
  if(FileAssistant.Duplicates(items,default,out _).Single()[0].File!=two)throw new Exception("newest");
  var plan=Relocate.Plan(sub,b);
  using(var f=File.OpenRead(one)){
   try{Relocate.Estimate(plan,default);throw new Exception("lock");}catch(IOException){}
  }
  Relocate.Estimate(plan,default);
  Relocate.Run(plan,default,null);
  if(File.ReadAllText(one)!="123"||!Relocate.Linked(plan))throw new Exception("link");
  var extra=Path.Combine(sub,"new.txt");File.WriteAllText(extra,"new");
  if(File.ReadAllText(Path.Combine(plan.Target,"new.txt"))!="new")throw new Exception("write");
  try{Relocate.Undo(plan,default);throw new Exception("stale backup");}catch(IOException){}
  File.Delete(extra);Relocate.Undo(plan,default);
  if(File.ReadAllText(one)!="123"||Relocate.Linked(plan))throw new Exception("undo");
  foreach(var p in new[]{plan.Target,sub}){
   foreach(var name in new[]{"a.txt","b.txt","c.txt"})File.Delete(Path.Combine(p,name));Directory.Delete(p);
  }
  Directory.Delete(b);Directory.Delete(root);
  Cooperate.CheckReaders();
  File.WriteAllText("files-check.txt","PASS duplicate, lock, read/write, changed destination, rollback, firewall readers");
 }
}
