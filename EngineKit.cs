using System.Net.Http;
using System.IO.Compression;
using System.Security.Cryptography;
static class EngineKit{
 static string Dir=>Path.Combine(AppContext.BaseDirectory,"engine");
 const string Repo="reversinglabs/reversinglabs-yara-rules";
 const string Revision="e0a0be54aa1e11ccfd6854e4f19e9476f328fd84";
 static string Flag=>Path.Combine(Preferences.Folder,"scanner.disabled");
 public static bool Enabled=>!File.Exists(Flag);
 public static bool Installed=>File.Exists(Path.Combine(Dir,"yr.exe"))&&File.Exists(Path.Combine(Dir,"rl.yar"));
 public static bool Ready=>Enabled&&Installed;
 public const string Help="请到安全守护 → 接收守护设置启用或补装本地扫描组件。";
 public static void Enable(bool on){
  Directory.CreateDirectory(Preferences.Folder);
  if(on){Shield.CheckEngine();File.Delete(Flag);}else File.WriteAllText(Flag,"disabled");
 }
 public static async Task<string> Updates(){
  using var h=new HttpClient{Timeout=TimeSpan.FromSeconds(15)};
  h.DefaultRequestHeaders.UserAgent.ParseAdd("Lumi/1.00.1");
  async Task<string> Read(string endpoint,string key){
   using var j=System.Text.Json.JsonDocument.Parse(await h.GetStringAsync("https://api.github.com/repos/"+endpoint));
   return j.RootElement.GetProperty(key).GetString();
  }
  var rules=await Read(Repo+"/commits/develop","sha");
  var engine=await Read("VirusTotal/yara-x/releases/latest","tag_name");
  return "本版支持 YARA-X 1.25.0 · ReversingLabs e0a0be54。\nGitHub 最新 "+engine+" · "+rules[..8]+"。\n"+
   (rules==Revision&&engine=="v1.25.0"?"与本版一致。":"上游已变更，请使用新版管家安装包更新，避免替换未经校验的文件。");
 }
 public static async Task Fetch(CancellationToken token){
  try{
   await InstallComponents(token);
   token.ThrowIfCancellationRequested();
   Shield.CheckEngine();
  }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){
   throw new IOException("扫描组件安装或校验未完成。请检查安全软件的保护历史和目录权限，使用新目录安装。无需关闭防护。"+ex.Message,ex);
  }
 }
 static async Task InstallComponents(CancellationToken token){
  using var client=new HttpClient{Timeout=TimeSpan.FromMinutes(3),MaxResponseContentBufferSize=24000000};
  Directory.CreateDirectory(Dir);
  async Task Install(string file,string url,string hash,Func<ZipArchive,byte[]> extract){
   var path=Path.Combine(Dir,file);
   if(File.Exists(path))return;
   var bytes=await client.GetByteArrayAsync(url,token);
   if(Convert.ToHexString(SHA256.HashData(bytes))!=hash)throw new IOException("下载包校验失败。");
   using var zip=new ZipArchive(new MemoryStream(bytes));
   string temp=Path.Combine(Dir,Guid.NewGuid().ToString("N")+".tmp");
   try{await File.WriteAllBytesAsync(temp,extract(zip),token);File.Move(temp,path);}finally{File.Delete(temp);}
  }
  await Install("yr.exe","https://github.com/VirusTotal/yara-x/releases/download/v1.25.0/yara-x-v1.25.0-x86_64-pc-windows-msvc.zip","9798C3BCB81652DF005F00B9B72E92732C998E925A2973DBD2558AD6F5CCC0EA",z=>{
   using var s=z.Entries.Single(e=>e.Name=="yr.exe").Open();using var ms=new MemoryStream();s.CopyTo(ms);return ms.ToArray();
  });
  await Install("rl.yar","https://codeload.github.com/"+Repo+"/zip/"+Revision,"8572F9EFC8F5B196E8343A9BB74A5DA2C403665670A891F1B0AC7D3FA54EEFD0",z=>{
   var files=z.Entries.Where(e=>e.FullName.Contains("/yara/")&&e.Name.EndsWith(".yara")).OrderBy(e=>e.FullName,StringComparer.Ordinal);
   return System.Text.Encoding.UTF8.GetBytes(string.Join("\n",files.Select(e=>{using var reader=new StreamReader(e.Open());return reader.ReadToEnd();})));
  });
 }

}
