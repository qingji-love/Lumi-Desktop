using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

// Only the dedicated data bundle enables this renderer. Ordinary themes stay in Lumi.
public static class KiyohimeRuntime {
 const string Digest="C322ECE0E2822AA03885C464348F197F61E62B838CC2D1127FE8196EF0071676";
 static string testFolder;
 public static void Check(string zip){
  testFolder=Directory.CreateTempSubdirectory("LumiTheme-").FullName;
  try{
   if(!IsBundle(zip))throw new InvalidDataException("manifest");
   Install(zip);
   if(!Installed||Active)throw new Exception("activation");
   File.WriteAllText(Marker,Digest);
   var book=SkinBook.Load();
   if(!Active||book.Current.Name!="清姬"||book.Current.Scenes.NightLoop!=121d/24)throw new Exception("profile");
   book.Store();
   if(SkinBook.Load().Current.Title!="浮光海风")throw new Exception("reload");
   FramePetCheck.Run();
   OrbitCheck.Run();
   File.Delete(Marker);
   if(Active)throw new Exception("return");
  }finally{
   try{Directory.Delete(testFolder,true);}catch(IOException){}
  }
 }
 static string Parent=>testFolder??Path.Combine(Preferences.Folder,"Kiyohime");
 internal static string Root=>Path.Combine(Parent,Digest[..16]);
 static string Marker=>Path.Combine(Parent,"active");
 public static bool Installed=>File.Exists(Path.Combine(Root,"ready"))&&Files.All(n=>File.Exists(Path.Combine(Root,n)));
 public static bool Active=>File.Exists(Marker)&&Installed;
 public static Form Host{private get;set;}
 public static bool Switching{get;private set;}
 static Pet sea;
 public static Form Create()=>sea=new Pet();
 public static void ShowHome()=>sea?.BringHome();
 static readonly string[] Files=new[]{"theme.json","pet.lumipet","cover.mp4","night.mp4","night.m4a","menu23.mp4","still.jpg","night.jpg","10_knee_foam.png","11_high_foam.png","12_breaker.png","bloom.mp4","raise.mp4","lower.mp4"}
   .Select(n=>"Sea/"+n).Concat(Enumerable.Range(0,20).Select(i=>$"SeaVoice/{i:D2}.wav")).ToArray();
 public static bool IsBundle(string path){
  using var zip=ZipFile.OpenRead(path);
  var title=zip.GetEntry("theme.json");
  if(title==null||title.Length>32768||zip.GetEntry("Sea/pet.lumipet")==null)return false;
  using var input=title.Open();
  using var doc=JsonDocument.Parse(input);
  return doc.RootElement.TryGetProperty("edition",out var id)&&id.GetString()=="kiyohime-1.1.0";
 }
 public static void Install(string path){
  using var stream=File.OpenRead(path);
  if(stream.Length!=815332872||Convert.ToHexString(SHA256.HashData(stream))!=Digest)
   throw new InvalidDataException("清姬完整包校验失败，请重新下载原始 ZIP。");
  if(Installed)return;
  stream.Position=0;
  using var zip=new ZipArchive(stream,ZipArchiveMode.Read);
  Directory.CreateDirectory(Parent);
  var stage=Path.Combine(Parent,Guid.NewGuid().ToString("N"));
  try{
   Directory.CreateDirectory(Path.Combine(stage,"Sea"));
   Directory.CreateDirectory(Path.Combine(stage,"SeaVoice"));
   foreach(var name in Files){
    var item=zip.GetEntry(name=="Sea/theme.json"?"theme.json":name);
    if(item==null)throw new InvalidDataException("清姬主题素材不完整。");
    item.ExtractToFile(Path.Combine(stage,name));
   }
   var pet=Path.Combine(stage,"Sea","pet.lumipet");
   new PetArchive(pet).Inspect(pet);
   File.WriteAllText(Path.Combine(stage,"ready"),Digest);
   if(Directory.Exists(Root))Directory.Move(Root,stage+".previous");
   Directory.Move(stage,Root);
  }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
 }
 public static void Activate()=>Switch(true);
 public static void Resume(){
  if(MessageBox.Show("将自动重启管家并切换至清姬专属主题。继续吗？","换肤与角色",MessageBoxButtons.OKCancel)==DialogResult.OK)Activate();
 }
 internal static void Return(){
  if(MessageBox.Show("将自动重启管家，恢复使用清姬前的主题和桌宠。继续吗？","切回银河余音",MessageBoxButtons.OKCancel)==DialogResult.OK)Switch(false);
 }
 static void Switch(bool enabled){
  if(Host==null||Host.IsDisposed||Switching)return;
  Host.BeginInvoke(new Action(()=>{
   if(Switching||Host.IsDisposed)return;
   try{
    if(enabled){
     if(!Installed)throw new IOException();
     File.WriteAllText(Marker,Digest);
    }else File.Delete(Marker);
    Switching=true;
    Host.Close();
    if(!Host.IsDisposed){
     Switching=false;
     if(enabled)File.Delete(Marker);else File.WriteAllText(Marker,Digest);
    }
   }catch(Exception e)when(e is IOException or UnauthorizedAccessException){
    MessageBox.Show("无法切换，请检查主题文件和本机存储权限。");
   }
  }));
 }
}
