using System.Buffers.Binary;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text.Json;
using B=System.Windows.Media.Imaging;
using static System.Math;

// Frame packs contain PNGs and timing data only. Life and Adventure remain
// responsible for input, sleep, movement, and choosing autonomous activities.
sealed class FramePet : IDisposable {
 const int MaxSide=4096, MaxFrames=240;
 const long MaxPixels=64L*1024*1024;
 static readonly string[] Activities=Enum.GetNames<Act>().Select(x=>x.ToLowerInvariant()).ToArray();
 public readonly Dictionary<string,string> Labels=new(StringComparer.OrdinalIgnoreCase);
 public PetRoutine Routine{get;}
 public string CurrentClip=>current;
 public static string DefaultLabel(string key)=>key.ToLowerInvariant() switch{
  "idle"=>"待机","pat"=>"摸摸头","air" or "drag"=>"拎起来","sleep" or "sleep_loop"=>"安睡",
  "sleep_start"=>"入睡","sleep_end"=>"醒来","blink"=>"眨眼","land"=>"落地","pout"=>"生气",
  "read"=>"阅读","cake"=>"点心","walk"=>"散步","fly"=>"飞行","tail"=>"摇尾巴","stretch"=>"伸懒腰",
  "peek"=>"探头","visit"=>"来我旁边","heart"=>"比心","blush"=>"害羞","yandere"=>"展开折扇",_=>key
 };
 string manual,transition;
 double until,transitionEnd;
 bool repeat,sleeping;
 public bool Playing=>manual!=null||transition!=null;
 public void Cancel(){manual=transition=null;}
 public void Play(string key,double now,bool loop=false){
  Cancel();manual=key;repeat=loop;until=now+clips[key].Length/(double)fps;current=null;
 }
 readonly Dictionary<string,Bitmap[]> clips=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,Bitmap> pictures=new(StringComparer.Ordinal);
 readonly int fps=8;
 readonly bool facesRight=true;
 public int Allowed {get;}
 string current;
 double started;
 Bitmap sprite,source;
 int spriteSize;
 bool reversed;

 public static void Validate(IReadOnlyDictionary<string,byte[]> files){
  using var probe=new FramePet(files);
 }

 public FramePet(IReadOnlyDictionary<string,byte[]> files){
  if(!files.TryGetValue("pet.json",out var data))throw new InvalidDataException("找不到 pet.json。");
  using var manifest=JsonDocument.Parse(data.AsMemory(data.AsSpan().StartsWith("\uFEFF"u8)?3:0));
  var meta=manifest.RootElement;
  if(meta.ValueKind!=JsonValueKind.Object||!meta.TryGetProperty("actions",out var actions)||
     actions.ValueKind!=JsonValueKind.Object)throw new InvalidDataException("请在 actions 中列出动作和帧图片。");
  Routine=new PetRoutine(meta);
  if(meta.TryGetProperty("fps",out var rate)){
   if(rate.ValueKind!=JsonValueKind.Number||!rate.TryGetInt32(out int n)||n is <1 or >60)
    throw new InvalidDataException("帧率 fps 必须为 1 至 60 的整数。");
   fps=n;
  }
  if(meta.TryGetProperty("facesRight",out var right)){
   if(right.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
    throw new InvalidDataException("facesRight 必须为 true 或 false。");
   facesRight=right.GetBoolean();
  }

  // Check all headers and the aggregate pixel budget before the first decode.
  var dimensions=new Dictionary<string,(int W,int H)>(StringComparer.Ordinal);
  long total=0;
  string Inspect(JsonElement node){
   if(node.ValueKind!=JsonValueKind.String || node.GetString() is not string path ||
      !path.EndsWith(".png",StringComparison.OrdinalIgnoreCase) || !files.TryGetValue(path,out var bytes))
    throw new InvalidDataException("找不到角色图片，请检查 PNG 在包内的相对路径。");
   if(dimensions.ContainsKey(path))return path;
   if(bytes.Length<33 || BinaryPrimitives.ReadUInt64BigEndian(bytes)!=0x89504E470D0A1A0AUL ||
      BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(8))!=13 || !bytes.AsSpan(12,4).SequenceEqual("IHDR"u8))
    throw new InvalidDataException($"图片 {path} 不是有效的 PNG。");
   int w=BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16)),h=BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20));
   if(w is <1 or >MaxSide || h is <1 or >MaxSide)
    throw new InvalidDataException($"图片 {path} 宽高须在 1 到 {MaxSide} 像素之间。");
   total+=(long)w*h;
   if(total>MaxPixels)throw new InvalidDataException("角色帧总像素过多，请缩小图片尺寸或减少帧数。");
   dimensions.Add(path,(w,h));
   return path;
  }
  if(meta.TryGetProperty("portrait",out var portrait))Inspect(portrait);
  var plan=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase);
  foreach(var action in actions.EnumerateObject()){
   var id=action.Name;
   if(string.IsNullOrWhiteSpace(id)||id.Length>64||id.Any(char.IsControl))throw new InvalidDataException("动作名须为 1 到 64 个可见字符。");
   var label=DefaultLabel(id);
   if(meta.TryGetProperty("labels",out var labels)&&labels.ValueKind==JsonValueKind.Object&&labels.TryGetProperty(id,out var title)&&title.ValueKind==JsonValueKind.String)
    label=title.GetString();
   if(string.IsNullOrWhiteSpace(label)||label.Length>64||label.Any(char.IsControl))throw new InvalidDataException("请检查动作显示名称。");
   Labels[id]=label;
   if(action.Value.ValueKind!=JsonValueKind.Array || action.Value.GetArrayLength() is <1 or >MaxFrames)
    throw new InvalidDataException($"动作 {action.Name} 需要 1 到 {MaxFrames} 张 PNG 的路径数组。");
   if(!plan.TryAdd(action.Name,action.Value.EnumerateArray().Select(Inspect).ToArray()))
    throw new InvalidDataException($"动作 {action.Name} 重复定义。");
  }
  if(!plan.ContainsKey("idle"))throw new InvalidDataException("逐帧角色至少要有一组 idle 待机帧。");
  try{
   foreach(var (path,size) in dimensions)pictures[path]=Decode(path,files[path],size.W,size.H);
   foreach(var (key,paths) in plan)clips[key]=paths.Select(path=>pictures[path]).ToArray();
   int mask=0;
   for(int i=1;i<Activities.Length;i++)if(clips.ContainsKey(Activities[i]))mask|=1<<i;
   Allowed=mask;
  }catch{Dispose();throw;}
 }

 static Bitmap Decode(string path,byte[] bytes,int w,int h){
  using var stream=new MemoryStream(bytes,false);
  var image=new B.BitmapImage();
  try{
   image.BeginInit();
   image.StreamSource=stream;
   image.CacheOption=B.BitmapCacheOption.OnLoad;
   image.CreateOptions=B.BitmapCreateOptions.IgnoreColorProfile;
   double factor=Min(1,(double)Preferences.Sizes.Max()/Max(w,h));
   image.DecodePixelWidth=Max(1,(int)Round(w*factor));
   image.DecodePixelHeight=Max(1,(int)Round(h*factor));
   image.EndInit();
   image.Freeze();
  }catch(Exception e)when(e is IOException or FormatException or ArgumentException or InvalidOperationException or NotSupportedException or COMException){
   throw new InvalidDataException($"无法读取帧图片 {path}。",e);
  }
  var pixels=new B.FormatConvertedBitmap(image,System.Windows.Media.PixelFormats.Pbgra32,null,0);
  int width=pixels.PixelWidth,height=pixels.PixelHeight;
  if(width<1||height<1||Max(width,height)>Preferences.Sizes.Max())throw new InvalidDataException($"帧图片尺寸异常 {path}。");
  int stride=width*4;
  var raw=new byte[height*stride];
  pixels.CopyPixels(raw,stride,0);
  int alpha=3;
  while(alpha<raw.Length && raw[alpha]==0)alpha+=4;
  if(alpha>=raw.Length)throw new InvalidDataException($"帧图片 {path} 完全透明。");
  var result=new Bitmap(width,height,PixelFormat.Format32bppPArgb);
  try{
   var lockData=result.LockBits(new(0,0,width,height),ImageLockMode.WriteOnly,result.PixelFormat);
   try{Marshal.Copy(raw,0,lockData.Scan0,raw.Length);}
   finally{result.UnlockBits(lockData);}
   return result;
  }catch{result.Dispose();throw;}
 }

 string SelectClip(Life state){
  var activity=state.Fun;
  if(state.dragging||state.InAir){Cancel();sleeping=false;return clips.ContainsKey("air")?"air":clips.ContainsKey("drag")?"drag":"fly";}
  if(manual!=null){
   sleeping=state.Sleep>.45;
   if(repeat||state.T<until)return manual;
   manual=null;current=null;
  }
  bool asleep=state.Sleep>.45;
  if(activity.Busy){sleeping=false;transition=null;}
  else if(asleep!=sleeping){
   sleeping=asleep;
   transition=asleep?"sleep_start":"sleep_end";
   if(clips.TryGetValue(transition,out var segment))transitionEnd=state.T+segment.Length/(double)fps;
   else transition=null;
  }
  if(transition!=null){
   if(state.T<transitionEnd)return transition;
   transition=null;
  }
  if(activity.Busy){
   if(activity.GoingToEdge&&clips.ContainsKey("walk"))return "walk";
   if(activity.Descending && clips.ContainsKey("air"))return "air";
   if(activity.Mode==Act.Visit&&!clips.ContainsKey("visit"))return "fly";
   return Activities[(int)activity.Mode];
  }
  if(state.Land>.08&&clips.ContainsKey("land"))return "land";
  if(asleep)return clips.ContainsKey("sleep_loop")?"sleep_loop":"sleep";
  if(state.Pout>.15&&clips.ContainsKey("pout"))return "pout";
  if(state.Pout>.15&&clips.ContainsKey("yandere"))return "yandere";
  if(!clips.ContainsKey("pat")&&clips.TryGetValue("blush",out var blush)&&state.PatAge<(double)blush.Length/fps)return "blush";
  if(clips.TryGetValue("pat",out var pats)&&state.PatAge<Clamp((double)pats.Length/fps,.8,3))return "pat";
  if(state.Blink>.15&&clips.ContainsKey("blink"))return "blink";
  return "idle";
 }

 // Scale only at a frame or direction change, not on every desktop repaint.
 void Prepare(Bitmap image,int side,bool flip){
  if(source==image&&spriteSize==side&&reversed==flip)return;
  double scale=(double)side/Max(image.Width,image.Height);
  int w=Max(1,(int)Round(image.Width*scale)),h=Max(1,(int)Round(image.Height*scale));
  var next=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
  try{
   using var g=Graphics.FromImage(next);
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   if(flip){g.TranslateTransform(w,0);g.ScaleTransform(-1,1);}
   using var edges=new ImageAttributes();
   edges.SetWrapMode(WrapMode.TileFlipXY);
   g.DrawImage(image,new Rectangle(0,0,w,h),0,0,image.Width,image.Height,GraphicsUnit.Pixel,edges);
  }catch{next.Dispose();throw;}
  sprite?.Dispose();sprite=next;source=image;spriteSize=side;reversed=flip;
 }

 public void Draw(Bitmap frame,Life state){
  var key=SelectClip(state);
  if(!clips.TryGetValue(key,out var cycle)){key="idle";cycle=clips[key];}
  if(current!=key||started>state.T){current=key;started=state.T;}
  double age=manual==null&&(key=="pat"||key=="blush")?state.PatAge:state.T-started;
  int index=(int)(Floor(age*fps)%cycle.Length);
  var a=state.Fun;
  bool flip=a.Moves&&a.Right!=facesRight;
  int side=(int)Round(Min(frame.Width,frame.Height)*.91);
  Prepare(cycle[index],Max(1,side),flip);
  double dx=a.Mode==Act.Peek?a.PeekOffset:0,dy=0;
  if(key=="blush"&&manual!=null&&state.T-started<.43)dy-=.072*Sin(PI*(state.T-started)/.43);
  if(key=="idle"){
   dx+=.009*state.Look-.015*state.Swing;
   dy=.007*Sin(1.85*state.T)+.019*state.Land-.015*state.Lift;
   if(state.PatAge<.6)dy-=.032*Sin(PI*state.PatAge/.6);
  }
  using var g=Graphics.FromImage(frame);
  g.CompositingMode=CompositingMode.SourceCopy;
  g.Clear(Color.Transparent);
  g.DrawImageUnscaled(sprite,(frame.Width-sprite.Width)/2+(int)Round(frame.Width*dx),
                             (frame.Height-sprite.Height)/2+(int)Round(frame.Height*dy));
 }

 public void Dispose(){
  sprite?.Dispose();sprite=source=null;
  foreach(var image in pictures.Values)image.Dispose();
  pictures.Clear();clips.Clear();
 }
}

