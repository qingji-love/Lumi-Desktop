using System.Text.RegularExpressions;
using System.Diagnostics;
record Listing(string Name,string Id,string Version);
record ReleaseInfo(string Id,string Version,string Publisher,Uri Url,string Sha,string Type){
 public bool Expected=>Online.Expected(Id,Url);
 public bool Downloader=>Regex.IsMatch(Url.AbsolutePath,@"(?i)(websetup|webinstaller|stubinstaller|downloadmanager|downloader|onlineinstaller|bundleinstaller)");
 public bool Preview=>Regex.IsMatch(Version+" "+Url.AbsolutePath+" "+Id,@"(?i)(^|[-./ ])(beta|preview|nightly|insiders|alpha|canary|dev)([-./ 0-9]|$)");
}
static class Online{
 static readonly Dictionary<string,string> aliases=new(StringComparer.OrdinalIgnoreCase){
  ["微信"]="WeChat",["谷歌浏览器"]="Google Chrome",["谷歌"]="Google Chrome",["火狐"]="Firefox",["火狐浏览器"]="Firefox",
  ["钉钉"]="DingTalk",["腾讯会议"]="Tencent Meeting",["飞书"]="Feishu",["剪映"]="Jianying",["网易云音乐"]="CloudMusic",
  ["搜狗输入法"]="Sogou",["百度网盘"]="BaiduNetdisk",["QQ音乐"]="QQ Music",["企业微信"]="WeCom",
  ["向日葵"]="Sunlogin",["远程桌面"]="Remote Desktop",["vscode"]="Visual Studio Code",["7zip"]="7-Zip",["雷电模拟器"]="LDPlayer"
 };
 static readonly Dictionary<string,string> origins=new(StringComparer.OrdinalIgnoreCase){
  ["Tencent.WeChat.Universal"]="dldir1v6.qq.com",["Tencent.WeChat"]="dldir1.qq.com",["Tencent.WeCom"]="dldir1v6.qq.com",
  ["Tencent.WeixinDevTools"]="dldir1v6.qq.com",["Tencent.WeType"]="download.z.weixin.qq.com",["Tencent.QQ.NT"]="qqdl.gtimg.cn",["Tencent.QQ"]="down.qq.com",
  ["Google.Chrome"]="dl.google.com",["Microsoft.VisualStudioCode"]="vscode.download.prss.microsoft.com",
  ["voidtools.Everything"]="www.voidtools.com",["VideoLAN.VLC"]="download.videolan.org",["7zip.7zip"]="github.com/ip7z/7zip/releases/download/",
  ["Microsoft.PowerToys"]="github.com/microsoft/PowerToys/releases/download/",["Notepad++.Notepad++"]="github.com/notepad-plus-plus/notepad-plus-plus/releases/download/",
  ["OBSProject.OBSStudio"]="github.com/obsproject/obs-studio/releases/download/",["LocalSend.LocalSend"]="github.com/localsend/localsend/releases/download/",
  ["Mozilla.Firefox"]="download-installer.cdn.mozilla.net",["Git.Git"]="github.com/git-for-windows/git/releases/download/",
  ["Valve.Steam"]="cdn.akamai.steamstatic.com",["Python.Python.3.13"]="www.python.org",["OpenJS.NodeJS.LTS"]="nodejs.org",
  ["Discord.Discord"]="stable.dl2.discordapp.net",["Obsidian.Obsidian"]="github.com/obsidianmd/obsidian-releases/releases/download/",
  ["BlenderFoundation.Blender"]="download.blender.org",["TheDocumentFoundation.LibreOffice"]="download.documentfoundation.org"
 };
 public static bool Expected(string id,Uri url){
  if(!origins.TryGetValue(id,out var source)||url.Scheme!="https"||!url.IsDefaultPort||url.UserInfo!="")return false;
  var bits=source.Split('/',2);
  return url.IdnHost.Equals(bits[0],StringComparison.OrdinalIgnoreCase)&&(bits.Length==1||url.AbsolutePath.StartsWith("/"+bits[1],StringComparison.OrdinalIgnoreCase));
 }
 public static bool Valid(string text)=>text.Length is >0 and <=80&&!text.StartsWith('-')&&!text.Any(char.IsControl)&&!text.Contains("://")&&!text.Contains('\\')&&!text.Contains('@');
 static bool SafeId(string id)=>Regex.IsMatch(id,@"^[A-Za-z0-9_+][A-Za-z0-9_+-]*(?:\.[A-Za-z0-9_+-]+)+$");
 static bool SafeVersion(string s)=>Regex.IsMatch(s,@"^[a-zA-Z0-9][a-zA-Z0-9._+~-]{0,95}$");
 static async Task<string> Read(string[] args,CancellationToken token){
  token.ThrowIfCancellationRequested();
  using var proc=Process.Start(Packages.Command([..args,"--source","winget","--disable-interactivity","--output-locale","en-US"],true));
  using var limit=CancellationTokenSource.CreateLinkedTokenSource(token);limit.CancelAfter(25000);
  try{
   string text=await proc.StandardOutput.ReadToEndAsync(limit.Token);await proc.WaitForExitAsync(limit.Token);
   if(proc.ExitCode==unchecked((int)0x8A150014))return "";
   if(proc.ExitCode!=0)throw new IOException($"WinGet 查询失败（{proc.ExitCode:X8}），请检查网络并更新应用安装程序。");
   return text;
  }catch(OperationCanceledException){
   try{if(!proc.HasExited)proc.Kill();}catch{}
   token.ThrowIfCancellationRequested();throw new IOException("查询超时，请稍后重试。");
  }
 }
 static IEnumerable<Listing> Parse(string output){
  foreach(var raw in output.Split('\n')){
   var line=raw.Trim();if(line.Length>800||line.Contains('…')||line.Any(char.IsControl))continue;
   var match=Regex.Match(line,@"^(.+?) +([\w.+-]+\.[\w.+-]+) +(\S+)(?: +(?:Tag|Moniker|ProductCode|Command|Url|PackageFamilyName):.*)?$");
   if(!match.Success)continue;
   string name=match.Groups[1].Value,id=match.Groups[2].Value,v=match.Groups[3].Value;
   if(SafeId(id)&&SafeVersion(v))yield return new(name,id,v);
  }
 }
 public static async Task<List<Listing>> Search(string term,CancellationToken ct){
  if(!Valid(term))throw new IOException("请输入软件名称，例如微信、Chrome 或 7-Zip。");
  if(!await Market.Source(Market.Winget))throw new IOException("未能验证 Windows 默认软件源，已保留本地结果。");
  var terms=new List<string>{term};if(aliases.TryGetValue(term,out var alias))terms.Add(alias);
  var results=new List<Listing>();
  foreach(var key in terms)results.AddRange(Parse(await Read(["search","--name",key,"--count","50"],ct)));
  if(results.Count==0)results.AddRange(Parse(await Read(["search","--query",term,"--count","50"],ct)));
  int Rank(Listing x){
   if(x.Id is "Tencent.WeChat" or "Tencent.QQ")return 6;
   if(terms.Any(t=>t.Equals(x.Name,StringComparison.OrdinalIgnoreCase))||x.Id.Equals(term,StringComparison.OrdinalIgnoreCase))return 0;
   if(terms.Any(t=>x.Name.StartsWith(t,StringComparison.OrdinalIgnoreCase)))return 1;
   return 2;
  }
  return results.DistinctBy(x=>x.Id,StringComparer.OrdinalIgnoreCase).OrderBy(Rank).ThenBy(x=>x.Name.Length).Take(50).ToList();
 }
 public static async Task<ReleaseInfo> Inspect(string id,string version,CancellationToken ct){
  if(!SafeId(id)||version!=null&&!SafeVersion(version))throw new IOException("无法确认软件标识或版本。");
  string[] args=["show","--id",id,"--exact"];if(version!=null)args=[..args,"--version",version];
  string[] lines=(await Read(args,ct)).Split('\n').Select(x=>x.TrimEnd()).ToArray();
  string One(string key){
   var found=lines.Where(l=>l.StartsWith(key+": ",StringComparison.OrdinalIgnoreCase)).ToArray();
   return found.Length==1?found[0][(key.Length+2)..].Trim():"";
  }
  var ver=One("Version");var hash=One("  Installer SHA256");var pub=One("Publisher");
  if(!SafeVersion(ver)||version!=null&&version!=ver||!lines.Any(l=>l.EndsWith("["+id+"]",StringComparison.OrdinalIgnoreCase))||pub==""||
     !Uri.TryCreate(One("  Installer Url"),UriKind.Absolute,out var url)||url.Scheme!="https"||url.UserInfo!=""||!url.IsDefaultPort||!Regex.IsMatch(hash,"^[a-fA-F0-9]{64}$"))
    throw new IOException("未能确认版本、发布者、HTTPS 地址或校验值，已停止。可尝试软件官网。");
  return new(id,ver,pub,url,hash,One("  Installer Type"));
 }
 public static async Task<(List<Listing> hits,ReleaseInfo info)> Test(){
  if(Expected("Google.Chrome",new Uri("https://dl.google.com.invalid/a"))||Expected("7zip.7zip",new Uri("https://github.com/other/7zip/releases/download/file"))||Valid("--source"))throw new Exception("origin");
  var wx=await Search("微信",default);
  if(!wx.Any(a=>a.Id=="Tencent.WeChat.Universal")||!wx.Any(a=>a.Id=="Tencent.WeCom"))throw new Exception("Chinese");
  var other=await Search("Visual Studio Code",default);
  if(!other.Any(a=>a.Id=="Microsoft.VisualStudioCode"))throw new Exception("spaces");
  var selected=wx.First(x=>x.Id=="Tencent.WeCom");
  var details=await Inspect(selected.Id,selected.Version,default);
  if(!details.Expected)throw new Exception("publisher domain");
  var zip=await Inspect("7zip.7zip",null,default);if(!zip.Expected)throw new Exception("repository");
  if((await Search("LumiNoSuchAppQa8465",default)).Count!=0)throw new Exception("empty");
  File.WriteAllText("online-check.txt",$"PASS Chinese, aliases, English spaces, no result, source, HTTPS, version pin, hash metadata, lookalike domains, repository check. WeChat results {wx.Count}");return (wx,details);
 }
}
