using System.Diagnostics;
using System.Net.Http;
static class ToolCheck{
 sealed class Local:HttpMessageHandler{
  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){
   int size=request.RequestUri.Query=="?bytes=10000000"?10000000:0;
   if(request.Method==HttpMethod.Post&&(await request.Content.ReadAsByteArrayAsync(ct)).Length!=2000000)throw new IOException();
   return new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new ByteArrayContent(new byte[size])};
  }
 }
 public static void Run(){
  var labels=DiskLabels.Query();
  using var sampler=new Sampler();sampler.Poll(true);
  var spec=DiskLabels.Store.Get();Thread.Sleep(1100);
  var n=new Nest(new(),_=>true);
  if(Environment.GetCommandLineArgs().Contains("--history")){
   n.Navigate("procs");
   for(int i=0;i<29;i++){n.ActiveHealth.Display(sampler.Poll(true),"测试");Thread.Sleep(800);}
  }
  File.WriteAllText("disk-check.txt",string.Join("\n",labels.GetAwaiter().GetResult()));
  var info=string.Join("\n",spec.GetAwaiter().GetResult().Snapshot?.Specs??[]);
  n.ToolTest(sampler.Poll(true),info);n.Close();
  string msg=Aid.Transfer(new Local(),CancellationToken.None).GetAwaiter().GetResult();
  if(!Rescue.Connectivity(new Local()).GetAwaiter().GetResult().Contains("可达"))throw new IOException();
  if(!msg.Contains("Mbps"))throw new IOException();
  if(!PopupWatch.Suggest("今日特惠")||PopupWatch.Suggest("会议记录"))throw new Exception("candidate test");
  string dir=Path.Combine(Path.GetTempPath(),"LumiFolder"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(Path.Combine(dir,"sub"));
  string file=Path.Combine(dir,"sub","test.tmp");
  File.WriteAllText(Path.Combine(dir,"test.txt"),"two");
  File.WriteAllText(file,"Test");
  using var helper=Process.Start(new ProcessStartInfo(Environment.ProcessPath){UseShellExecute=false,CreateNoWindow=true,ArgumentList={"--hold-test",file}});
  try{
   TaskLoad item=null;
   for(int i=0;i<8&&item==null;i++){Thread.Sleep(500);item=FileCare.Owners(FileCare.Scan(dir).Files).FirstOrDefault(t=>t.Id==helper.Id);}
   if(item==null)throw new Exception("lock not found");
   using var target=SafeTask.Check(item.Id,item.Birth);target.Kill();helper.WaitForExit(3000);
  }finally{if(!helper.HasExited)helper.Kill();}
  FileCare.Shred(file,_=>false);if(File.ReadAllText(file)!="Test")throw new IOException();
  FileCare.Shred(file,_=>true);if(File.Exists(file))throw new IOException();
  var set=FileCare.Scan(dir);
  if(FileCare.Destroy(set,_=>false)||!Directory.Exists(dir))throw new IOException("cancel folder");
  File.WriteAllText(file,"changed");
  try{FileCare.Destroy(set,_=>true);throw new Exception("new file not protected");}catch(IOException){}
  if(!File.Exists(file)||!FileCare.Destroy(FileCare.Scan(dir),_=>true)||Directory.Exists(dir))throw new IOException("folder test");
  if(!info.Contains("处理器"))throw new Exception("no inventory");
  File.WriteAllText("tool-ok.txt","PASS ad candidates, folder scan, cancellation, changed folder, folder erase, tabs, simulated transfer, lock query, helper termination, cancel, overwrite/delete, inventory lines="+info.Split('\n').Length);
 }
}
