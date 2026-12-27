using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;

// Providers can only return advice. No handles, action callbacks or filesystem paths.
public record FileEvidence(string Extension,long Bytes,string Category,string[] Rules,ReadOnlyMemory<byte> ApprovedExcerpt);
public record FileAdvice(string Category,string Reason,string Impact,string RepairAdvice);
public interface IFileAdvisor{
 Task<FileAdvice> ClassifyAsync(FileEvidence evidence,CancellationToken token);
 Task<FileAdvice> AssessRiskAsync(FileEvidence evidence,CancellationToken token);
}
record RiskHit(SweepItem Row,string Hash,string Role,string Risk,string Impact,string Rules,string Id=null,byte[] Zone=null){
 public string File=>Row.File;
 public string Name=>Row.Name;
}
static class Shield{

 public static string Digest(string path){using var f=File.OpenRead(path);return Convert.ToHexString(SHA256.HashData(f));}
 static string Role(string name){
  var s=name.ToLowerInvariant();
  if(s.Contains("kmspico")||s.Contains("kmsauto")||s.Contains("系统激活")||s.Contains("windows激活")||s.Contains("hwidgen"))return "系统激活工具？";
  if(s.Contains("私服")||s.Contains("私服登录器")||s.Contains("private server")||s.Contains("传奇登录器"))return "私服客户端？";
  if(s.Contains("keygen")||s.Contains("activator")||s.Contains("激活器")||s.Contains("注册机")||s.Contains("crack"))return "软件激活工具？";
  return "";
 }
 static (string risk,string msg) Explain(string rules){
  string x=rules.ToLowerInvariant();
  if(x.Length==0)return ("用途提示","仅文件名提示。激活工具可能修改授权或系统设置，非官方客户端可能加载额外组件。请核对来源与签名。");
  if(x.Contains("ransom"))return ("高危疑似","勒索相关特征，可能加密文件并索要赎金。建议断网并核查备份。");
  if(x.Contains("steal")||x.Contains("keylog")||x.Contains("credential"))return ("高危疑似","窃密相关特征，可能读取账号、浏览器凭据或按键。请在可信设备检查登录记录。");
  if(x.Contains("backdoor")||x.Contains("_rat_")||x.Contains("trojan")||x.Contains("loader"))return ("高危疑似","远控、木马或载荷加载特征，可能执行其他代码或泄露资料。建议隔离并复查。");
  if(x.Contains("miner"))return ("风险疑似","挖矿特征，可能持续消耗 CPU、显卡和电力。核实是否为本人安装。");
  if(x.Contains("hacktool")||x.Contains("pua_")||x.Contains("riskware"))return ("双用途","工具类风险特征，可能修改程序或系统配置。合法用途和恶意行为可能并存。");
  return ("需复核","命中内容规则，可能与恶意样本共用代码。具体行为未知，先核对规则与发布者，勿直接运行。");
 }
 static string Rule(JsonElement rule){
  var id=rule.GetProperty("identifier").GetString();
  if(rule.TryGetProperty("meta",out var meta))foreach(var pair in meta.EnumerateArray())
   if(pair[0].GetString()=="description")return id+"  ("+pair[1].ToString()+")";
  return id;
 }
 static (string path,string rules) Parse(string line){
  using var doc=JsonDocument.Parse(line);var root=doc.RootElement;
  return (root.GetProperty("path").GetString(),string.Join(" • ",root.GetProperty("rules").EnumerateArray().Select(Rule)));
 }
 public record Report(List<RiskHit> Hits,int Errors,int Submitted,string Warning);
 static void CheckFiles(Stream binary,Stream data){
  if(Convert.ToHexString(SHA256.HashData(binary))!="0BCBC58048BEF61B7A6A37602D68FDF2D23780BC1CF35ABC25AAA3E4678979EC"||
     Convert.ToHexString(SHA256.HashData(data))!="A0191C98029740DE7CC95645B861C980859BA08D1205A86B77067220A7DF4087")throw new IOException("本地引擎或规则校验失败，请重新安装扫描组件。");
 }
 public static void CheckEngine(){
  var dir=Path.Combine(AppContext.BaseDirectory,"engine");
  using var binary=File.OpenRead(Path.Combine(dir,"yr.exe"));using var data=File.OpenRead(Path.Combine(dir,"rl.yar"));
  CheckFiles(binary,data);
 }
 public static async Task<Report> Scan(List<SweepItem> files,CancellationToken ct,IProgress<string> progress=null){
  var dir=Path.Combine(AppContext.BaseDirectory,"engine");
  if(!EngineKit.Ready)throw new IOException(EngineKit.Help);
  string exe=Path.Combine(dir,"yr.exe"),rules=Path.Combine(dir,"rl.yar");
  using var binary=File.OpenRead(exe);using var data=File.OpenRead(rules);
  CheckFiles(binary,data);
  var psi=new ProcessStartInfo(exe){WorkingDirectory=dir,UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardInputEncoding=new UTF8Encoding(false),StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
  foreach(string arg in new[]{"scan","--scan-list","--relaxed-re-syntax","-w","--disable-console-logs","-m","-p","3","-o","ndjson",Path.GetFileName(rules),"-"})psi.ArgumentList.Add(arg);
  using var proc=Process.Start(psi);
  void Stop(){try{if(!proc.HasExited)proc.Kill();}catch{}}
  using var reg=ct.Register(Stop);
  var found=new Dictionary<string,string>(StringComparer.Ordinal);
  int errors=0,n=0;string warning=null;
  async Task Output(){
   while(await proc.StandardOutput.ReadLineAsync() is string line){
    try{var r=Parse(line);found[r.path]=r.rules;}catch{errors++;warning="有扫描结果无法解析";}
   }
  }
  async Task Diagnostics(){
   while(await proc.StandardError.ReadLineAsync() is string s){Interlocked.Increment(ref errors);warning??=s;}
  }
  var read=Output();var diag=Diagnostics();
  try{
   proc.StandardInput.AutoFlush=false;
   foreach(var row in files){
    ct.ThrowIfCancellationRequested();
    if(row.File.IndexOfAny(['\r','\n'])>=0||row.File!=row.File.Trim()){Interlocked.Increment(ref errors);continue;}
    await proc.StandardInput.WriteLineAsync(row.File);
    if(++n%128==0)progress?.Report($"已提交 {n:N0} / {files.Count:N0} 项   ·   正在检查内容");
   }
   proc.StandardInput.Close();
   await Task.WhenAll(read,diag,proc.WaitForExitAsync());ct.ThrowIfCancellationRequested();
   if(proc.ExitCode!=0)throw new IOException(warning??"引擎异常退出，查杀未完成。");
  }catch{Stop();ct.ThrowIfCancellationRequested();throw;}
  var hits=new List<RiskHit>();
  foreach(var f in files){
   ct.ThrowIfCancellationRequested();
   string role=Role(f.Name);
   if(!found.Remove(f.File,out string match)&&role=="")continue;
   match??="";var (level,impact)=Explain(match);
   string hash="";
   try{if(new FileInfo(f.File).LastWriteTimeUtc.Ticks!=f.Modified)throw new IOException();hash=Digest(f.File);}catch{errors++;}
   hits.Add(new(f,hash,role==""?f.Group:role,level,impact,match));
  }
  errors+=found.Count;
  return new(hits.OrderByDescending(x=>x.Risk=="高危疑似").ThenByDescending(x=>x.Rules.Length>0).ToList(),errors,n,warning);
 }
 public static async Task Test(){
  var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"LumiQA-"+Guid.NewGuid().ToString("N"))).FullName;
  var a=Path.Combine(dir,"系统激活器.txt");var b=Path.Combine(dir,"私服.txt");
  File.WriteAllText(a,"plain QA text");File.WriteAllText(b,"QA");
  File.WriteAllText(a+":Zone.Identifier","[ZoneTransfer]\r\nZoneId=3");
  var e=new SweepEngine();var rows=e.ScanMany([a,b],default);var report=await Scan(rows,default);
  if(rows.Count!=2||report.Hits.Count!=2||report.Errors!=0||Parse("""{"path":"sample","rules":[{"identifier":"Ransom_Test"}]}""").rules!="Ransom_Test")throw new Exception("scan");
  var box=new SafeBox(Path.Combine(dir,"testbox"));var item=report.Hits.Single(x=>x.File==a);
  box.Trust(item);box.Remove(box.List(true).Single(),true);
  box.Hold(item);var held=box.List(false).Single();if(File.Exists(a))throw new Exception("hold");
  box.Restore(held);if(!File.ReadAllText(a+":Zone.Identifier").Contains("ZoneId=3")||File.ReadAllText(a)!="plain QA text")throw new Exception("restore");
  var backup=Directory.CreateDirectory(Path.Combine(dir,"source")).FullName;
  var src=Path.Combine(backup,Path.GetFileName(a));File.WriteAllText(src,"verified QA backup");
  var updated=item with{Row=e.Scan(a,default).Single()};
  await box.Repair(updated,src,default);
  if(File.ReadAllText(a)!="verified QA backup"||box.List(false).Count!=1)throw new Exception("repair");
  box.Remove(box.List(false).Single(),false);File.Delete(src);Directory.Delete(backup);
  try{await Scan(rows,new CancellationToken(true));throw new Exception("cancel");}catch(OperationCanceledException){}
  File.AppendAllText(a,"!");try{box.Hold(item);throw new Exception("changed");}catch(IOException){}
  File.Delete(a);File.Delete(b);Directory.Delete(box.Dir);Directory.Delete(dir);
  File.WriteAllText("security-check.txt","PASS UTF8, multiple targets, rule parser, offline scan, trust, quarantine, restore (including Zone.Identifier), backup repair, cancellation, changed file");
 }
}
