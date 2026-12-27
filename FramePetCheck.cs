using System.Buffers.Binary;
using System.Drawing.Imaging;
using System.Text;

// In-memory fixtures. No desktop window, imported user media, or preferences.
static class FramePetCheck {
 static byte[] Png(Color color){
  using var bm=new Bitmap(16,16,PixelFormat.Format32bppArgb);
  using(var g=Graphics.FromImage(bm))g.Clear(color);
  using var buffer=new MemoryStream();
  bm.Save(buffer,ImageFormat.Png);
  return buffer.ToArray();
 }
 public static void Run(){
  var files=new Dictionary<string,byte[]>{
   ["a.png"]=Png(Color.Red),["b.png"]=Png(Color.Lime),["c.png"]=Png(Color.Blue),
   ["empty.png"]=Png(Color.Transparent)
  };
  void Manifest(string actions,int fps=4)=>files["pet.json"]=Encoding.UTF8.GetBytes(
   $$"""{"version":1,"name":"测试","type":"frames","portrait":"a.png","fps":{{fps}},"actions":{{actions}}}""");
  void Invalid(string actions,int fps=4){
   Manifest(actions,fps);
   try{FramePet.Validate(files);}
   catch(InvalidDataException){return;}
   throw new InvalidOperationException("Expected invalid frame pack "+actions);
  }
  const string idle="""{"idle":["a.png"]}""";
  Invalid(idle,0);Invalid(idle,61);
  Invalid("""{"sleep":["a.png"]}""");
  Invalid("""{"idle":[]}""");
  Invalid("""{"idle":["missing.png"]}""");
  Invalid("""{"idle":["empty.png"]}""");
  Invalid("""{"idle":["a.png"],"idle":["b.png"]}""");
  files["large.png"]=(byte[])files["a.png"].Clone();
  BinaryPrimitives.WriteInt32BigEndian(files["large.png"].AsSpan(16),4097);
  Invalid("""{"idle":["large.png"]}""");
  Manifest("""{"idle":["a.png","b.png"],"pat":["c.png"],"walk":["b.png"],"sleep":["c.png"]}""");
  using var pet=new FramePet(files);
  if(pet.Allowed!=(1<<(int)Act.Walk))throw new InvalidOperationException("Frame pack mask");
  var state=new Life();
  using var canvas=new Bitmap(64,64,PixelFormat.Format32bppPArgb);
  void Expect(Color color){
   pet.Draw(canvas,state);
   if(canvas.GetPixel(32,32).ToArgb()!=color.ToArgb())throw new InvalidOperationException("Frame playback "+color.Name);
  }
  Expect(Color.Red);
  state.T=.25;Expect(Color.Lime);
  state.T=.5;Expect(Color.Red);
  state.Pet();Expect(Color.Blue);
  state.Grab();Expect(Color.Red); // Missing air and fly fall back to idle.
  state=new Life{Sleep=1};Expect(Color.Blue);
  state=new Life();
  state.Fun.Begin(Act.Walk,new(0,0,500,500),new(360,436),64,new(120,80));
  Expect(Color.Lime);
 }
}
