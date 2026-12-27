using System.Drawing.Imaging;
using System.IO.Compression;
using System.Runtime.InteropServices;

static class RigCheck {
 static byte[] Embedded(string name) {
  using var stream = typeof(Motion).Assembly.GetManifestResourceStream(name) ?? throw new FileNotFoundException(name);
  using var copy = new MemoryStream();
  stream.CopyTo(copy);
  return copy.ToArray();
 }

 static int[] Pixels(Bitmap image) {
  var result = new int[image.Width*image.Height];
  var data = image.LockBits(new(0,0,image.Width,image.Height), ImageLockMode.ReadOnly, image.PixelFormat);
  try { Marshal.Copy(data.Scan0,result,0,result.Length); }
  finally { image.UnlockBits(data); }
  return result;
 }

 static void Reject(Action load) {
  try { load(); } catch (InvalidDataException) { return; }
  throw new InvalidOperationException("Invalid action pack accepted");
 }

 public static void Run() {
  using var stock = new Motion();
  using var imported = new Motion();
  foreach (int character in new[]{0,1}) {
   bool gem = character==1;
   string id = gem ? "gemini" : "lumi";
   var files = new Dictionary<string,byte[]>();
   foreach (string file in new[]{"daily.png","cake.png","book.png","morning.png"})
    files[file] = Embedded((gem ? "Lumi.Assets.gemini_" : "Lumi.")+file);
   foreach (string pose in new[]{"idle","air"})
    files["rig_"+pose+".zip"] = Embedded($"Lumi.Assets.rig_{id}_{pose}.zip");
   stock.SetPack(character);
   imported.SetPack(character,files);
   if (imported.UsesLumiCake) throw new InvalidOperationException("Unexpected embedded cake");
   if (!gem) {
    files["lumi-cake.enabled"] = [];
    imported.SetPack(character,files);
   }
   using (var wrong = new MemoryStream()) {
    using (var zip = new ZipArchive(wrong, ZipArchiveMode.Create, true)) {
     using var bad = zip.CreateEntry("rig.json").Open();
     bad.Write(new byte[65537]);
    }
    var malformed = new Dictionary<string,byte[]>(files) { ["rig_idle.zip"]=wrong.ToArray() };
    Reject(()=>imported.SetPack(1-character, malformed));
   }
   var mismatched = new Dictionary<string,byte[]>(files) { ["daily.png"]=files["rig_air.zip"] };
   Reject(()=>Motion.ValidatePack(character, mismatched));
   if (imported.Character!=character || imported.UsesLumiCake!=stock.UsesLumiCake)
    throw new InvalidOperationException("Invalid replacement disturbed previous pack");
   DrawSheet(stock,imported,character,id);
   imported.SetPack(0);
  }
 }

 static void DrawSheet(Motion stock, Motion imported, int role, string id) {
  const int size=260, gap=14, row=size+36, pad=22, width=pad*2+4*size+3*gap;
  const double dt=1.0/60;
  bool gem=role==1;
  using var sheet=new Bitmap(width,pad+62+4*row+gap);
  using var g=Graphics.FromImage(sheet);
  g.Clear(Color.FromArgb(13,20,38));
  using var title=new Font("Microsoft YaHei UI",21,FontStyle.Bold,GraphicsUnit.Pixel);
  using var text=new Font("Microsoft YaHei UI",15,GraphicsUnit.Pixel);
  using var dim=new SolidBrush(Color.FromArgb(168,183,211));
  using var accent=new SolidBrush(gem ? Color.FromArgb(156,216,254) : Color.FromArgb(249,196,229));
  using var tile=new SolidBrush(Color.FromArgb(23,33,57));
  g.DrawString(gem?"哈基米  /  GEMINI":"小龙娘  /  LUMI",title,accent,pad,20);
  g.DrawString("分层角色     ·     动作预览",text,dim,width-205,25);
  using var a=new Bitmap(size,size,PixelFormat.Format32bppPArgb);
  using var b=new Bitmap(size,size,PixelFormat.Format32bppPArgb);
  int idx=0;
  void Snap(string label,Action<Life> prepare) {
   var state=new Life();
   state.Fun.Character=role;
   state.Fun.UseLumiCake=stock.UsesLumiCake;
   prepare(state);
   stock.Draw(a,state);
   imported.Draw(b,state);
   var expected=Pixels(a);
   if (!expected.Any(c=>(uint)c>>24>32)||!expected.SequenceEqual(Pixels(b)))
    throw new InvalidOperationException($"Inconsistent rendering in {id}: {label}");
   // At this point of the right-edge peek, no ears, eyes or wings belong on the left.
   if (state.Fun.Mode==Act.Peek && expected.Where((_,i)=>i%size<size*.32).Any(c=>(uint)c>>24>32))
    throw new InvalidOperationException($"Detached layers during peek in {id}");
   int x=pad+(idx%4)*(size+gap),y=68+(idx/4)*row;
   g.FillRectangle(tile,x,y,size,size);
   g.DrawImageUnscaled(b,x,y);
   g.DrawString($"{++idx:00}    {label}",text,dim,x,y+size+5);
  }
  void ActionFrame(Act mode,int ticks) {
   Snap(Adventure.TitlesFor(role)[(int)mode],l=>{
    Rectangle screen=new(0,0,1600,900);
    Point at=new(800,600), cursor=new(100,100);
    l.Fun.Begin(mode,screen,at,size,cursor);
    for(int i=0;i<ticks;i++){at=l.Fun.Step(dt,at,size,screen,cursor,false);l.Step(dt);}
   });
  }
  Snap("向右看",l=>{for(int i=0;i<35;i++)l.Step(dt,0,.85,true,false,-.2);});
  Snap("向左看",l=>{for(int i=0;i<35;i++)l.Step(dt,0,-.85,true,false,.25);});
  Snap("眨眼",l=>l.Blink=.65);
  Snap("摸头",l=>{l.Pet();for(int i=0;i<34;i++)l.Step(dt);});
  Snap("连续摸头",l=>{for(int i=0;i<4;i++){l.Pet();l.Step(.08);}for(int i=0;i<22;i++)l.Step(dt);});
  Snap("打盹",l=>{l.Nap();for(int i=0;i<210;i++)l.Step(dt);});
  Snap("轻轻提起",l=>{l.Grab();for(int i=0;i<16;i++)l.Step(dt,.4);});
  Snap("空中摇摆",l=>{l.Grab();for(int i=0;i<40;i++)l.Step(dt,.85);});
  ActionFrame(Act.Walk,80);
  ActionFrame(Act.Fly,75);
  ActionFrame(Act.Read,290);
  ActionFrame(Act.Cake,115);
  ActionFrame(Act.Tail,147);
  ActionFrame(Act.Stretch,135);
  ActionFrame(Act.Peek,160);
  ActionFrame(Act.Visit,77);
  sheet.Save("audit_"+id+".png",ImageFormat.Png);
 }
}
