using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Win32;
record Installed(string Name,string Version,string Maker,string Icon,string Key,bool Removable);
record Offer(string Name,string Id,string Version,string New);
static class Packages{
 public static List<Installed> Read(){
  var result=new List<Installed>();
  foreach(var root in new[]{Registry.CurrentUser,Registry.LocalMachine})
   foreach(string node in new[]{@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",@"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"}){
    try{using var k=root.OpenSubKey(node);if(k==null)continue;
     foreach(string id in k.GetSubKeyNames())try{using var sub=k.OpenSubKey(id);
      string V(string key)=>sub.GetValue(key)?.ToString()?.Trim()??"";
      string name=V("DisplayName");
      if(name==""||V("SystemComponent")=="1"||V("ParentKeyName")!="")continue;
      result.Add(new(name,V("DisplayVersion"),V("Publisher"),V("DisplayIcon"),sub.Name,V("NoRemove")!="1"&&V("UninstallString")!=""));
     }catch{}
    }catch{}
   }
  return result.OrderBy(x=>x.Name).ToList();
 }
 public static ProcessStartInfo Command(string[] args,bool quiet=false){
  var psi=new ProcessStartInfo(Market.Winget){UseShellExecute=false,WorkingDirectory=Environment.SystemDirectory,RedirectStandardOutput=quiet,CreateNoWindow=quiet};
  if(quiet)psi.StandardOutputEncoding=System.Text.Encoding.UTF8;
  foreach(string arg in args)psi.ArgumentList.Add(arg);return psi;
 }
 public static string[] Remove(Installed a){
  if(!a.Removable||a.Name.StartsWith('-')||a.Name.Any(char.IsControl)||a.Version.StartsWith('-')||a.Version.Any(char.IsControl))throw new IOException("该项不支持直接卸载。");
  var args=new List<string>{"uninstall","--name",a.Name,"--exact","--source","winget","--interactive"};
  if(a.Version!="")args.AddRange(["--version",a.Version]);
  return args.ToArray();
 }
 public static List<Offer> Parse(string output){
  var offers=new List<Offer>();
  foreach(var line in output.Split('\n')){
   var m=Regex.Match(line.Trim(),@"^(.+?) +([A-Za-z0-9_+][A-Za-z0-9_+-]*(?:\.[A-Za-z0-9_+-]+)+) +((?:[<>] *)?[^ ]+) +([^ ]+)$");
   if(!m.Success||line.Contains('…'))continue;
   offers.Add(new(m.Groups[1].Value,m.Groups[2].Value,m.Groups[3].Value,m.Groups[4].Value));
  }
  return offers.DistinctBy(x=>x.Id).ToList();
 }
 public static async Task<List<Offer>> Updates(){
  using var p=Process.Start(Command(["list","--upgrade-available","--source","winget","--disable-interactivity","--output-locale","en-US"],true));
  using var timeout=new CancellationTokenSource(90000);
  try{
   var raw=await p.StandardOutput.ReadToEndAsync(timeout.Token);await p.WaitForExitAsync(timeout.Token);
   if(p.ExitCode!=0&&p.ExitCode!=unchecked((int)0x8A150014))throw new IOException($"检查失败（{p.ExitCode:X8}），请确认网络和 WinGet 版本。");
   var results=Parse(raw);
   if(results.Count==0&&raw.Contains("Available")&&raw.Contains("---"))throw new IOException("有更新信息无法识别，请更新 WinGet 后再试。");
   return results;
  }catch(OperationCanceledException){if(!p.HasExited)p.Kill();throw new IOException("检查超时，稍后再试。");}
 }
 public static async Task<List<Offer>> Test(){
  var group=Parse("Example suite   Example.Editor   1.0  2.0\n测试  Foo.Bar  < 2.0  2.0\n2 upgrades available.");
  if(group.Count!=2||group[1].Version!="< 2.0")throw new Exception("parse");
  var fake=new Installed("Sample App","1.0","sample","","fake",true);
  if(!Remove(fake).Contains("Sample App")||!Remove(fake).Contains("--exact"))throw new Exception("command");
  var root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"StoreQA-"+Guid.NewGuid().ToString("N"))).FullName;
  var folder=Directory.CreateDirectory(Path.Combine(root,"Sample App")).FullName;
  var log=Path.Combine(folder,"trial.log");var doc=Path.Combine(folder,"notes.docx");
  File.WriteAllText(log,"QA");File.WriteAllText(doc,"test");
  var files=Residue.Find(fake.Name,[root],default);
  if(files.Count!=1||files[0].File!=log||files[0].Picked||Residue.Names(@"..\bad").Any())throw new Exception("residue");
  var bin=Path.Combine(root,"bin");var engine=new SweepEngine(bin);engine.Hold(files[0]);engine.Finish(engine.Held().Single(),false);
  if(!File.Exists(log)||!File.Exists(doc))throw new Exception("restore");
  File.Delete(log);File.Delete(doc);Directory.Delete(bin);Directory.Delete(folder);Directory.Delete(root);
  if(!await Market.Source(Market.Winget))throw new Exception("source");
  var offers=await Updates();
  File.WriteAllText("store-check.txt",$"PASS parsed offers, exact uninstall arguments, unselected leftovers, keep documents, move and recover, verified source, live updates {offers.Count}, inventory {Read().Count}");return offers;
 }
}
