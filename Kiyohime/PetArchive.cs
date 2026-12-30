using System.Buffers.Binary;
using System.IO.Compression;
using System.Text.Json;

// ZIPs are read as data only. No paths are extracted and no plug-ins/scripts are loaded.
sealed class PetArchive {
 public const string Gemini="builtin:gemini";
 public const string Extensions=".png;.lumipet;.zip";
 public static bool IsPackage(string path)=>path!=""&&path!=Gemini&&SkinBook.Local(path,".lumipet;.zip");
 static readonly string[] Sheets=["daily.png","book.png","cake.png","morning.png"];
 public readonly string Name;
 public readonly PetRoutine Routine;
 public readonly List<PetEntry> Entries;
 string signatures;
 int voice;
 public readonly bool Frames;
 public readonly int Layout;
 public readonly Dictionary<string,byte[]> Files=new(StringComparer.OrdinalIgnoreCase);
 public readonly byte[] Portrait;
 public int Allowed{get;private set;}=510;
 const int MiB=1024*1024;
 static string Field(JsonElement doc,string key,string fallback=null){
  if(doc.ValueKind==JsonValueKind.Object&&doc.TryGetProperty(key,out var prop)&&prop.ValueKind==JsonValueKind.String)return prop.GetString();
  return fallback??throw new InvalidDataException("pet.json 缺少 "+key+"。");
 }
 static string PathKey(string name){
  if(string.IsNullOrWhiteSpace(name)||name.Length>180||name.Contains('\\')||name.Contains(':')||name.Any(char.IsControl)
    ||name.Split('/').Any(s=>s is "" or "." or ".."||s.EndsWith('.')||s.EndsWith(' ')))throw new InvalidDataException("包内路径无效，请使用相对路径。");
  return name;
 }
 internal static void CheckPng(byte[] data,int size=0){
  if(data.Length<33||!data.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})||
    !data.AsSpan(12,4).SequenceEqual("IHDR"u8))throw new InvalidDataException("有素材不是 PNG 图片。");
  int w=BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(16)),h=BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(20));
  if(w<1||h<1||w>4096||h>4096||size>0&&(w!=size||h!=size))throw new InvalidDataException(size>0?"分层动作图集必须为 1254 × 1254。":"角色包内图片的长边需在 4096 像素以内。");
 }
 static byte[] Read(ZipArchiveEntry entry){
  int max=entry.Name.Equals("pet.json",StringComparison.OrdinalIgnoreCase)?256*1024:16*MiB;
  if(entry.Length<=0||entry.Length>max)throw new InvalidDataException("包内素材为空或过大。");
  using var stream=entry.Open();
  byte[] data=new byte[(int)entry.Length];
  stream.ReadExactly(data);
  if(stream.ReadByte()!=-1)throw new InvalidDataException("素材长度不符。");
  return data;
 }
 public PetArchive(string path,bool photoOnly=false){
  if(!IsPackage(path))throw new InvalidDataException("请选择 .lumipet 或 .zip 角色包。");
  using var input=File.OpenRead(path);
  if(input.Length>100*MiB)throw new InvalidDataException("角色包不能超过 100 MiB。");
  using var zip=new ZipArchive(input,ZipArchiveMode.Read);
  if(zip.Entries.Count>1200)throw new InvalidDataException("包内文件数量超过限制。");
  var entries=zip.Entries.Where(e=>e.Name!="").ToArray();
  if(entries.Any(e=>e.Name.Equals("theme.json",StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("这是主题包，请到「主题外观」导入。");
  var manifests=entries.Where(e=>e.Name.Equals("pet.json",StringComparison.OrdinalIgnoreCase)).ToArray();
  if(manifests.Length!=1)throw new InvalidDataException("需要一份 pet.json 动作清单。可先导出当前角色，或查看成品目录下的逐帧模板。");
  var manifest=manifests[0];
  string prefix=manifest.FullName[..^manifest.Name.Length];
  var map=new Dictionary<string,ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
  long total=0;
  foreach(var entry in entries){
   PathKey(entry.FullName);
   if(!entry.FullName.StartsWith(prefix,StringComparison.Ordinal))throw new InvalidDataException("请将素材都放在 pet.json 所在目录内。");
   string key=entry.FullName[prefix.Length..];
   if(!map.TryAdd(key,entry))throw new InvalidDataException("包内有重名文件。");
   if(entry.Length<0||entry.Length>16*MiB||(total+=entry.Length)>128*MiB)throw new InvalidDataException("解压后的素材过大。");
   if(!key.Equals("pet.json",StringComparison.OrdinalIgnoreCase)&&!key.EndsWith(".png",StringComparison.OrdinalIgnoreCase)
      &&key is not ("rig_idle.zip" or "rig_air.zip"))throw new InvalidDataException("角色包只接受动作清单、PNG 和分层素材。");
  }
  byte[] Part(string key)=>map.TryGetValue(key,out var e)?Read(e):throw new InvalidDataException("角色包缺少 "+key+"。");
  var json=Part("pet.json");
  using var doc=JsonDocument.Parse(json.AsMemory(json.AsSpan().StartsWith(System.Text.Encoding.UTF8.GetPreamble())?3:0),new(){MaxDepth=12});
  var root=doc.RootElement;
  if(root.ValueKind!=JsonValueKind.Object||!root.TryGetProperty("version",out var v)||v.ValueKind!=JsonValueKind.Number||!v.TryGetInt32(out int version)||version!=1)
   throw new InvalidDataException("需要版本 1 的 pet.json。");
  Name=Field(root,"name").Trim();
  if(Name.Length is 0 or >16||Name.Any(char.IsControl))throw new InvalidDataException("角色名称需要 1 到 16 个字符。");
  Frames=Field(root,"type") switch{"frames"=>true,"rig"=>false,_=>throw new InvalidDataException("暂不支持这种动作类型。")};
  Layout=Frames?0:Field(root,"layout") switch{"gemini"=>1,"lumi"=>0,_=>throw new InvalidDataException("未知的分层布局。")};
  string picture=PathKey(Field(root,"portrait","portrait.png"));
  if(!picture.EndsWith(".png",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("头像需要 PNG。");
  Portrait=Part(picture);CheckPng(Portrait);
  if(Frames&&root.TryGetProperty("actions",out var list)&&list.ValueKind==JsonValueKind.Object)Routine=new PetRoutine(root);
  if(Frames&&Routine==null)throw new InvalidDataException("需要 actions 动作表");
  Entries=PetEntry.Read(root,Frames,Layout);
  if(root.TryGetProperty("signatures",out var lines)&&lines.ValueKind==JsonValueKind.String){
   signatures=lines.GetString();
   if(signatures.Length>4000)throw new InvalidDataException("角色签名最多 4000 字。");
  }
  if(root.TryGetProperty("voice",out var tone)&&tone.ValueKind==JsonValueKind.Number&&tone.TryGetInt32(out var toneId)&&toneId is >=0 and <=2)voice=toneId;
  else if(Layout==1)voice=1;
  if(photoOnly)return;
  Files.Add(picture,Portrait);
  Files.Add("pet.json",JsonSerializer.SerializeToUtf8Bytes(root));
  if(Frames){
   foreach(var (key,entry) in map){
    if(Files.ContainsKey(key))continue;
    if(!key.EndsWith(".png",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("逐帧包仅支持 PNG 帧。");
    var bytes=Read(entry);CheckPng(bytes);Files.Add(key,bytes);
   }
  }else{
   foreach(var key in Sheets){
    var sheet=Part(key);CheckPng(sheet,1254);Files[key]=sheet;
   }
   foreach(var key in new[]{"rig_idle.zip","rig_air.zip"})Files[key]=Part(key);
   if(Layout==0&&Field(root,"cake","sheet")=="builtin-lumi")Files.Add("lumi-cake.enabled",[]);
  }
 }
 public CompanionSkin Inspect(string source){
  using var image=new ImportedPet(Portrait);
  int count=0; if(Frames){using var pet=new FramePet(Files);Allowed=pet.Allowed;count=pet.Labels.Count;}
  else Motion.ValidatePack(Layout,Files);
  var role=CompanionSkin.Imported(Name,source);
  return role with{Voice=voice,Lines=signatures??(Layout==1?CompanionSkin.Gemini().Lines:role.Lines),Style=Frames?"frames":Layout==1?"gemini":"lumi",Actions=Allowed,ClipCount=count};
 }
 public static void WriteBuiltin(Stream stream,int character,string name,CompanionSkin skin=null){
  bool gem=character==1;
  using var zip=new ZipArchive(stream,ZipArchiveMode.Create,true);
  using(var manifest=zip.CreateEntry("pet.json").Open())
   JsonSerializer.Serialize(manifest,new{version=1,name,signatures=skin?.Lines,voice=skin?.Voice,type="rig",layout=gem?"gemini":"lumi",portrait="portrait.png",cake=gem?"sheet":"builtin-lumi"},new JsonSerializerOptions{WriteIndented=true});
  void Asset(string key,string resource){
   using var data=typeof(PetArchive).Assembly.GetManifestResourceStream("Lumi."+resource)??throw new FileNotFoundException(resource);
   using var output=zip.CreateEntry(key,CompressionLevel.NoCompression).Open();
   data.CopyTo(output);
  }
  Asset("portrait.png",gem?"Assets.gemini_idle.png":"dragon.png");
  foreach(var key in Sheets)Asset(key,(gem?"Assets.gemini_":"")+key);
  foreach(var mode in new[]{"idle","air"})Asset("rig_"+mode+".zip","Assets.rig_"+(gem?"gemini":"lumi")+"_"+mode+".zip");
 }
 public static void Export(CompanionSkin skin,string output){
  if(string.Equals(output,skin.Avatar,StringComparison.OrdinalIgnoreCase))throw new IOException();
  string temp=output+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   if(skin.Avatar is "" or Gemini){
    using var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write);
    WriteBuiltin(file,skin.Avatar==Gemini?1:0,skin.Name,skin);
   }else if(IsPackage(skin.Avatar)){
    File.Copy(skin.Avatar,temp);
    using var archive=ZipFile.Open(temp,ZipArchiveMode.Update);
    var entry=archive.Entries.Single(e=>e.Name.Equals("pet.json",StringComparison.OrdinalIgnoreCase));
    System.Text.Json.Nodes.JsonNode meta;
    using(var input=entry.Open())meta=System.Text.Json.Nodes.JsonNode.Parse(input);
    meta["signatures"]=skin.Lines;meta["voice"]=skin.Voice;meta["name"]=skin.Name;
    var data=JsonSerializer.SerializeToUtf8Bytes(meta,new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping});
    if(data.Length>256*1024)throw new InvalidDataException("动作清单和签名合计超过 256 KiB。");
    using var outputStream=entry.Open();outputStream.SetLength(0);outputStream.Write(data);
   }else File.Copy(skin.Avatar,temp);
   File.Move(temp,output,true);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
}

