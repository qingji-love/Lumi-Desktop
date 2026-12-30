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
  Manifest("""{"idle":["a.png"],"new_dance":["b.png","c.png"],"sleep_start":["b.png"],"sleep_loop":["c.png"],"sleep_end":["b.png"]}""");
  using var added=new FramePet(files);
  state=new Life();
  void Verify(Color color){
   added.Draw(canvas,state);
   if(canvas.GetPixel(32,32).ToArgb()!=color.ToArgb())throw new Exception("Unexpected custom frame");
  }
  for(int trait=0;trait<3;trait++){
   if(added.Routine.Next(60,trait,[],true)!="new_dance"||added.Routine.Next(60,trait,["new_dance"],true)!=null)
    throw new Exception("Dynamic autonomous actions");
  }
  var settings=new Preferences().SetClip("first","wave",false);
  if(settings.MutedClips("second").Length!=0||settings.MutedClips("first").Length!=1)throw new Exception("Per-pet choices");
  added.Play("new_dance",0);Verify(Color.Lime);
  state.T=.25;Verify(Color.Blue);
  state.T=.5;Verify(Color.Red);
  state.Sleep=1;Verify(Color.Lime);
  state.T=1;Verify(Color.Blue);
  state.Sleep=0;Verify(Color.Lime);
  state.T=1.5;Verify(Color.Red);
  using(var m=System.Text.Json.JsonDocument.Parse("""{"actions":{"idle":[],"dance":[],"wave":[]},"labels":{"dance":"跳舞"},"menu":["dance",{"action":"wave","label":"挥手","group":"互动"}]}""")){
   var entries=PetEntry.Read(m.RootElement,true,0);
   using var menu=new System.Windows.Forms.ContextMenuStrip();
   string hit=null;Pet.FillMenu(menu.Items,entries,x=>hit=x);
   ((System.Windows.Forms.ToolStripMenuItem)menu.Items[1]).DropDownItems[0].PerformClick();
   if(hit!="wave"||menu.Items.Count!=2||menu.Items[0].Text!="跳舞"||menu.Items[1].Text!="互动")throw new Exception("Menu mapping");
  }
  var petFile=Path.Combine(KiyohimeRuntime.Root,"Sea","pet.lumipet");
  if(File.Exists(petFile)&&new PetArchive(petFile,true).Name=="清姬"){
   var pack=new PetArchive(petFile);
   using var kiyo=new FramePet(pack.Files);
   var routine=kiyo.Routine;
   if(!routine.Weights.Keys.ToHashSet().SetEquals(new[]{"walk","peek","blush","heart","yandere"}))throw new Exception("Kiyo pool");
   for(int trait=0;trait<3;trait++){
    var seen=new HashSet<string>();string prev=null;
    for(int i=0;i<40;i++){
     var id=routine.Next(14,trait,[],true);
     if(id==null||id==prev||routine.Line(id)==null)throw new Exception("random action/dialogue");
     seen.Add(prev=id);
    }
    if(seen.Count!=5)throw new Exception("starvation");
   }
   if(routine.Line("idle_blush")==null||routine.Line("fan")==null||routine.StageLine("peek",1)==null||routine.Line("caught")==null)throw new Exception("missing stage");
   var petLife=new Life();var bounds=new Rectangle(0,0,1280,720);var pos=new Point(930,656);
   var fun=petLife.Fun;fun.Begin(Act.Peek,bounds,pos,64,Point.Empty,false);fun.ApproachEdge();
   kiyo.Draw(canvas,petLife);if(kiyo.CurrentClip!="walk")throw new Exception("approach");
   for(int i=0;i<120;i++){pos=fun.Step(.05,pos,64,bounds,Point.Empty,false);petLife.Step(.05);}
   kiyo.Draw(canvas,petLife);if(kiyo.CurrentClip!="peek"||pos.X!=1216)throw new Exception("edge");
   fun.Stop();kiyo.Play("blush",petLife.T);kiyo.Draw(canvas,petLife);
   if(kiyo.CurrentClip!="blush")throw new Exception("catch");
   petLife.Nap();if(petLife.AutoNapping)throw new Exception("manual nap");
   File.WriteAllText("kiyo-test.txt","PASS 120 choices, 5 actions, dialogue, walk / peek / blush, manual sleep");
  }
 }
}

