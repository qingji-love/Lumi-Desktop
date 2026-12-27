using System.Text.Json;
using System.Net.Http;
using Microsoft.Win32;
static class SimpleSetup{
 public static readonly string[] Services=["选择服务商","OpenAI","DeepSeek","本机 Ollama","自定义"];
 public static readonly string[] Bases=["","https://api.openai.com/v1","https://api.deepseek.com","http://127.0.0.1:11434/v1",""];
 public static string[] Models(byte[] bytes){
  using var doc=JsonDocument.Parse(bytes);
  int Score(string s)=>s.Contains("nano")?0:s.Contains("mini")||s.Contains("flash")?1:s.Contains("chat")?2:3;
  return doc.RootElement.GetProperty("data").EnumerateArray().Select(m=>m.GetProperty("id").GetString())
   .Where(s=>!string.IsNullOrWhiteSpace(s)&&s.Length<160&&!s.Any(char.IsControl)&&!new[]{"audio","tts","image","embedding","realtime","moderation","dall-e","whisper","transcribe","codex","search","sora","instruct","davinci","babbage","video","rerank","reasoner","computer-use"}.Any(t=>s.Contains(t,StringComparison.OrdinalIgnoreCase)))
   .Distinct().OrderBy(Score).ThenBy(x=>x.Length).ThenBy(x=>x).ToArray();
 }
 public static async Task<string[]> Discover(string address,string key){
  var endpoint=new ModelConfig(address,"lookup").Endpoint();
  var target=new Uri(endpoint.AbsoluteUri[..^"chat/completions".Length]+"models");
  using var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}){Timeout=TimeSpan.FromSeconds(15),MaxResponseContentBufferSize=2097152};
  if(key!="")client.DefaultRequestHeaders.Authorization=new("Bearer",key);
  using var res=await client.GetAsync(target);
  if(!res.IsSuccessStatusCode)throw new IOException($"未获取模型（HTTP {(int)res.StatusCode}），请检查服务商和密钥，或手填模型名。");
  return Models(await res.Content.ReadAsByteArrayAsync());
 }
 public static Dictionary<string,string> Folders(){
  var found=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  void Add(string name,string path){
   try{
    if(string.IsNullOrWhiteSpace(path)||!Path.IsPathFullyQualified(path)||path.StartsWith(@"\\")||!Receive.Valid(path))return;
    if(found.ContainsKey(path)){if(!found[path].Contains(name))found[path]+=" / "+name;}else found.Add(path,name);
   }catch{}
  }
  try{Add("系统下载",Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders","{374DE290-123F-4565-9164-39C4925E467B}",null) as string);}catch{}
  void Accounts(string title,string root,params string[] subs){
   try{
    if(!Path.IsPathFullyQualified(root)||root.StartsWith(@"\\")||!Receive.Valid(root))return;
    foreach(var account in Directory.EnumerateDirectories(root).Take(40))
     foreach(string sub in subs)Add(title,Path.Combine(account,sub));
   }catch{}
  }
  var downloads=found.Keys.FirstOrDefault();
  var docs=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
  foreach(var (name,dir) in new[]{("Chrome",@"Google\Chrome"),("Edge",@"Microsoft\Edge")})try{
   string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),dir,@"User Data\Default\Preferences");
   if(!File.Exists(file)||new FileInfo(file).Length>16777216)continue;
   using var j=JsonDocument.Parse(File.ReadAllBytes(file));
   if(j.RootElement.TryGetProperty("download",out var dl)&&dl.TryGetProperty("default_directory",out var d))Add(name,d.GetString());
   else if(downloads!=null)Add(name,downloads);
  }catch{}
  foreach(var (name,folder,sub) in new[]{("QQ","Tencent Files","FileRecv"),("微信","WeChat Files",@"FileStorage\File"),("微信","xwechat_files",@"msg\file")})try{
   string root=Path.Combine(docs,folder);if(!Receive.Valid(root))continue;
   foreach(var account in Directory.EnumerateDirectories(root).Take(40))Add(name,Path.Combine(account,sub));
  }catch{}
  Accounts("QQ",Path.Combine(docs,"Tencent Files"),@"nt_qq\nt_data\File");
  try{
   var ini=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments),@"Tencent\QQ\UserDataInfo.ini");
   System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
   foreach(var encoding in new[]{System.Text.Encoding.UTF8,System.Text.Encoding.GetEncoding(936)})
    foreach(var line in File.ReadLines(ini,encoding).Take(40))
     if(line.StartsWith("UserDataSavePath=",StringComparison.OrdinalIgnoreCase))Accounts("QQ",line.Split('=',2)[1].Trim(),"FileRecv",@"nt_qq\nt_data\File");
  }catch{}
  try{
   var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Tencent\xwechat\config");
   foreach(var ini in Directory.EnumerateFiles(dir,"*.ini").Take(12)){
    if(new FileInfo(ini).Length>4096)continue;
    string path=File.ReadLines(ini).FirstOrDefault()?.Trim();
    if(!string.IsNullOrEmpty(path)&&Path.IsPathFullyQualified(path))Accounts("微信",Path.Combine(path,"xwechat_files"),@"msg\file");
   }
  }catch{}
  Add("钉钉",Path.Combine(docs,"DingTalk Files"));

  return found;
 }
}
