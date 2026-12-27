using System.Drawing.Imaging;
using System.IO.Compression;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using static System.Math;

// A plain, editable frame pack rendered by the same engine as the desktop pet.
static class FrameTemplate {
 const int Side=224, Fps=8;
 public static void Write(string path){
  using var motion=new Motion{Character=0};
  using var frame=new Bitmap(Side,Side,PixelFormat.Format32bppPArgb);
  using var png=new MemoryStream();
  using var bundle=new MemoryStream();
  using(var zip=new ZipArchive(bundle,ZipArchiveMode.Create,true)){
   var actions=new Dictionary<string,List<string>>();
   void Clip(string name,int count,Func<int,Life> pose){
    var paths=actions[name]=new List<string>();
    for(int i=0;i<count;i++){
     motion.Draw(frame,pose(i));
     string key=$"{name}/{i+1:D2}.png";
     png.SetLength(0);
     frame.Save(png,ImageFormat.Png);
     using var target=zip.CreateEntry(key,CompressionLevel.NoCompression).Open();
     png.WriteTo(target);
     paths.Add(key);
    }
   }
   // Sample at a higher physics rate than the PNG playback rate.
   static void Step(Life pet,int ticks){
    for(int i=0;i<ticks;i++)pet.Step(1.0/64);
   }
   var idle=new Life();
   Clip("idle",13,i=>{if(i>0)Step(idle,8);return idle;});
   // Reuse the middle frames in reverse order for a seamless 3-second loop.
   for(int i=11;i>=1;i--)actions["idle"].Add(actions["idle"][i]);
   Clip("blink",2,i=>new Life{Blink=i==0?1:.48});

   var pat=new Life();
   pat.Pet();
   Clip("pat",19,i=>{Step(pat,i==0?3:8);return pat;});
   var air=new Life();
   air.Grab();Step(air,44);
   Clip("air",11,i=>{
    // One sway and three wing beats per loop.
    double phase=2*PI*i/11;
    air.T=.6875+3*phase/13.5;
    air.Swing=.35*Sin(phase);
    return air;
   });
   var sleep=new Life();
   sleep.Nap();Step(sleep,220);
   Clip("sleep",18,i=>{
    // Keep the rising sleep bubbles in phase over the loop boundary.
    sleep.T=3.4375+i/(.37*18);
    return sleep;
   });

   static Life Travel(Act mode){
    var pet=new Life();
    pet.Fun.Begin(mode,new(0,0,1600,900),new(200,900-Side),Side,new(1100,450));
    pet.Fun.Blend=1; // Capture the action itself without the idle transition.
    return pet;
   }
   var walk=Travel(Act.Walk);
   Clip("walk",8,i=>{
    walk.T=walk.Fun.Time=1+i/(double)Fps;
    walk.Fun.Phase=2*PI*i/8;
    return walk;
   });
   var fly=Travel(Act.Fly);
   Clip("fly",5,i=>{
    fly.T=fly.Fun.Time=.48+2*PI*i/(10.8*5);
    return fly;
   });
   var manifest=new{
    version=1,name="龙龙练习版",type="frames",portrait=actions["idle"][0],
    fps=Fps,facesRight=true,actions
   };
   using var json=zip.CreateEntry("pet.json").Open();
   JsonSerializer.Serialize(json,manifest,new JsonSerializerOptions{
    WriteIndented=true,
    Encoder=JavaScriptEncoder.Create(UnicodeRanges.BasicLatin,UnicodeRanges.CjkUnifiedIdeographs)
   });
  }
  using var output=File.Create(path);
  bundle.WriteTo(output);
 }
}
