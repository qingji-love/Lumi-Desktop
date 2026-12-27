using System.Text.Json;
using System.Text.Json.Serialization;
using B=System.Windows.Media.Imaging;

sealed record CompanionSkin {
 public ThemeStyle Theme{get;init;}
 public string Name{get;init;}="龙龙";
 public string Brand{get;init;}="小龙娘管家";
 public string Title{get;init;}="LUMI";
 public string Avatar{get;init;}="";
 public string Style{get;init;}="";
 public int Actions{get;init;}=510;
 [JsonIgnore] public bool IsImage=>Avatar!=""&&Avatar!=PetArchive.Gemini&&!PetArchive.IsPackage(Avatar);
 [JsonIgnore] public int Layout=>Avatar==PetArchive.Gemini||Style=="gemini"?1:0;
 [JsonIgnore] public int AvailableActions=>IsImage?0:Actions&510;
 [JsonIgnore] public string[] ActionNames=>Style=="frames"?["休息一下","阅读","点心","散步","飞行","尾巴","伸懒腰","探头","来我旁边"]:Adventure.TitlesFor(Layout);
 public static CompanionSkin Gemini()=>new(){
  Avatar=PetArchive.Gemini,Name="哈基米",Title="GEMINI",Brand="哈基米管家",Voice=1,Style="gemini",
  Lines="{问候}，主人\n你来啦，星图刚刚展开。\n这颗马卡龙，有半个银河那么甜。\n星星的轨道算好了，下一站是你。\n等一下，尾巴压住键盘啦。\n你敲键盘，我数星星。\n今天这班夜巡，交给我吧。\n别关窗，月亮还没进来呢。"
 };
 public string Background{get;init;}="";
 public string Music{get;init;}="";
 public string Lines{get;init;}=DragonLines;
 public int Voice{get;init;}
 public const string DragonLines="""
{问候}，主人
我的尾巴暖好了，分你一半。
今天的第一颗星，留给你。
翅膀借你挡会儿风吧。
我守着星星，你慢慢写。
嘘，刚刚有颗流星路过。
靠过来点，听听这段琴声。
尾巴绕一圈，烦恼少一点。
我数到第七颗星，等到你啦。
地球转了一圈，你回来啦。
我的小金库里，藏着一片银河。
累了就歇歇，我替你看一会儿。
龙角上落了点星光，想摸吗？
这里有个位置，一直给你留着。
今天也想听你讲讲地球的事。
刚才打了个盹，梦见你带我飞。
慢一点也好，星星又不会跑。
今天的云很软，要去坐坐吗？
你忙你的，我在旁边趴一会儿。
星星睡了，还有我亮着呢。
""";
 public static CompanionSkin Imported(string name,string file)=>new(){
  Name=name,Brand=name+"管家",Title=name,Avatar=file,Lines="{问候}，主人\n欢迎回来。\n今天想做点什么呢？"};
 public string[] Signatures()=>Lines.Split(['\r','\n'],StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
 public string Signature(int index,int hour){
  var lines=Signatures();
  var line=lines.Length==0?"{问候}，主人":lines[Math.Abs(index%lines.Length)];
  return line.Replace("{问候}",hour<5?"夜深了":hour<11?"早上好":hour<14?"中午好":hour<18?"下午好":"晚上好");
 }
 [JsonIgnore] public string Identity {
  get{
   string tone=Voice switch{1=>"语气俏皮活泼",2=>"语气沉静干练",_=>"语气温柔自然"};
   string role=Avatar==""?"小龙娘":Avatar==PetArchive.Gemini?"星空猫娘 Gemini":"桌面伙伴";
   string nick=new(Name.Where(c=>char.IsLetterOrDigit(c)).Take(12).ToArray());
   return $"你是{role}，昵称为「{nick}」，{tone}，用简短中文协助用户。";
  }
 }
}

// Preferences keep a single selected index. Only the built-in entry has no portrait file.
sealed class SkinBook {
 public List<CompanionSkin> People{get;init;}=[new()];
 public bool GeminiAdded{get;set;}
 public int Index{get;set;}
 [JsonIgnore] public CompanionSkin Current=>People[Index];
 public SkinBook Draft()=>new(){People=[..People],Index=Index,GeminiAdded=GeminiAdded};
 public const string Pictures=".jpg;.jpeg;.png;.bmp;.wmv;.mp4",Audio=".wav;.mp3;.m4a;.wma";
 public static string Root=>Path.Combine(Preferences.Folder,"Skins");
 static string Config(string folder)=>Path.Combine(folder,"appearance.json");
 public static bool Local(string file,string types)=>!string.IsNullOrWhiteSpace(file)&&
  Path.IsPathFullyQualified(file)&&!file.StartsWith(@"\\")&&
  Uri.TryCreate(file,UriKind.Absolute,out var u)&&u.IsFile&&!u.IsUnc&&
  types.Split(';').Contains(Path.GetExtension(file),StringComparer.OrdinalIgnoreCase);
 static bool Valid(CompanionSkin p,int i)=>p!=null&&(p.Theme==null||p.Theme.Valid())&&p.Name is {Length:>0 and <=16}&&p.Brand is {Length:>0 and <=24}&&
  p.Title is {Length:>0 and <=24}&&p.Lines is {Length:<=4000}&&p.Voice is >=0 and <=2&&
  (i==0?p.Avatar=="":p.Avatar==PetArchive.Gemini||Local(p.Avatar,PetArchive.Extensions))&&(p.Background==""||Local(p.Background,Pictures))&&(p.Music==""||Local(p.Music,Audio));
 static SkinBook Upgrade(SkinBook doc){
  if(!doc.GeminiAdded&&!doc.People.Any(p=>p.Avatar==PetArchive.Gemini))doc.People.Add(CompanionSkin.Gemini());
  doc.GeminiAdded=true;
  return doc;
 }
 public static SkinBook Load(string folder=null){
  try{
   var doc=JsonSerializer.Deserialize<SkinBook>(File.ReadAllText(Config(folder??Root)));
   if(doc?.People?.Count>0&&doc.People.Select(Valid).All(x=>x)){
    if(doc.Index<0||doc.Index>=doc.People.Count||doc.Index>0&&doc.Current.Avatar!=PetArchive.Gemini&&!File.Exists(doc.Current.Avatar))doc.Index=0;
    return Upgrade(doc);
   }
  }catch(Exception e)when(e is IOException or UnauthorizedAccessException or JsonException or ArgumentException){}
  return Upgrade(new());
 }
 public static B.BitmapSource Portrait(string file,int pixels=72){
  if(PetArchive.IsPackage(file))return Portrait(new PetArchive(file,true).Portrait,pixels);
  if(file is not ("" or PetArchive.Gemini)&&!Local(file,".png"))throw new InvalidDataException();
  using var stream=file switch{
   ""=>typeof(SkinBook).Assembly.GetManifestResourceStream("Lumi.dragon.png"),
   PetArchive.Gemini=>typeof(SkinBook).Assembly.GetManifestResourceStream("Lumi.Assets.gemini_idle.png"),
   _=>File.OpenRead(file)
  };
  return ReadPortrait(stream,pixels);
 }
 public static B.BitmapSource Portrait(byte[] png,int pixels){
  using var data=new MemoryStream(png,false);return ReadPortrait(data,pixels);
 }
 static B.BitmapSource ReadPortrait(Stream stream,int pixels){
  var frame=B.BitmapFrame.Create(stream,B.BitmapCreateOptions.DelayCreation,B.BitmapCacheOption.None);
  if(frame.Decoder is not B.PngBitmapDecoder||frame.PixelWidth<1||frame.PixelHeight<1||
     Math.Max(frame.PixelWidth,frame.PixelHeight)>8192)throw new InvalidDataException();
  stream.Position=0;
  var bmp=new B.BitmapImage();
  bmp.BeginInit();bmp.CacheOption=B.BitmapCacheOption.OnLoad;
  if(frame.PixelWidth>=frame.PixelHeight)bmp.DecodePixelWidth=pixels;else bmp.DecodePixelHeight=pixels;
  bmp.StreamSource=stream;bmp.EndInit();bmp.Freeze();return bmp;
 }
 public void Remove(int i){
  if(i<=0||i>=People.Count)return;
  People.RemoveAt(i);
  Index=Index==i?0:Index>i?Index-1:Index;
 }
 public static string Label(string path){
  var file=Path.GetFileName(path);
  return file.Length>33&&file[32]=='_'&&Guid.TryParseExact(file[..32],"N",out _)?file[33..]:file;
 }
 static bool Owned(string path,string dir)=>path!=""&&string.Equals(Path.GetDirectoryName(path),dir,StringComparison.OrdinalIgnoreCase)&&
  Label(path)!=Path.GetFileName(path);
 IEnumerable<string> Paths()=>People.SelectMany(p=>new[]{p.Avatar,p.Background,p.Music,p.Theme?.Menu??"",p.Theme?.Work??"",p.Theme?.Detail??"",p.Theme?.Chat??""}).Where(x=>x!="");
 public SkinBook Store(string folder=null){
  folder??=Root;
  if(People.Count==0||!People.Select(Valid).All(x=>x))throw new InvalidDataException();
  var dest=Path.Combine(folder,"Media");
  Directory.CreateDirectory(dest);
  var added=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  string Import(string path){
   if(path is "" or PetArchive.Gemini||Owned(path,dest))return path;
   if(added.TryGetValue(path,out var copy))return copy;
   copy=Path.Combine(dest,Guid.NewGuid().ToString("N")+"_"+Path.GetFileName(path));
   File.Copy(path,copy,false);added[path]=copy;
   return copy;
  }
  try{
   var stored=new SkinBook{Index=Index,GeminiAdded=true,People=People.Select(p=>p with{
    Theme=p.Theme is {} t?t with{Menu=Import(t.Menu),Work=Import(t.Work),Detail=Import(t.Detail),Chat=Import(t.Chat)}:null,
    Avatar=Import(p.Avatar),Background=Import(p.Background),Music=Import(p.Music)}).ToList()};
   foreach(var path in added.Values.Where(PetArchive.IsPackage))new PetArchive(path).Inspect(path);
   var f=Config(folder);
   File.WriteAllText(f+".new",JsonSerializer.Serialize(stored));
   File.Move(f+".new",f,true);
   return stored;
  }catch{
   foreach(var copy in added.Values)TryRemove(copy);
   throw;
  }
 }
 static void TryRemove(string file){
  try{File.Delete(file);}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 public void PruneRemoved(SkinBook updated,string folder=null){
  var dest=Path.Combine(folder??Root,"Media");
  foreach(var old in Paths().Except(updated.Paths(),StringComparer.OrdinalIgnoreCase))
   if(Owned(old,dest))TryRemove(old);
 }
}
