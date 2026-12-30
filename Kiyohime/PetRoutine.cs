using System.Text.Json;

// The package supplies data only. Motion and input remain under the host's control.
sealed class PetRoutine {
 static readonly HashSet<string> Events=new(StringComparer.OrdinalIgnoreCase){
  "idle","pat","air","drag","sleep","sleep_start","sleep_loop","sleep_end","blink","land","pout","wake","drop"
 };
 public readonly Dictionary<string,int> Weights=new(StringComparer.OrdinalIgnoreCase);
 public readonly Dictionary<string,string> Names=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,string[]> lines=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,string> recent=new(StringComparer.OrdinalIgnoreCase);
 double wait=Random.Shared.Next(6,11);
 string last;
 readonly Dictionary<string,int> skipped=new(StringComparer.OrdinalIgnoreCase);
 public string StageLine(string key,int stage)=>lines.TryGetValue(key,out var pool)&&stage<pool.Length?pool[stage]:null;
 public bool Speaks=>lines.Count!=0;
 public PetRoutine(JsonElement root){
  var actions=root.GetProperty("actions");
  bool named=root.TryGetProperty("labels",out var names)&&names.ValueKind==JsonValueKind.Object;
  bool custom=root.TryGetProperty("autoplay",out var auto);
  if(custom&&auto.ValueKind!=JsonValueKind.Object)throw new InvalidDataException("autoplay 需要按动作名设置权重。");
  foreach(var item in actions.EnumerateObject()){
   var key=item.Name;
   if(Events.Contains(key))continue;
   int weight=1;
   if(custom){
    if(!auto.TryGetProperty(key,out var entry))continue;
    if(entry.ValueKind!=JsonValueKind.Number||!entry.TryGetInt32(out weight)||weight<0||weight>100)
     throw new InvalidDataException("自主动作权重须为 0 到 100 的整数。");
    if(weight==0)continue;
   }
   Weights[key]=weight;
   Names[key]=named&&names.TryGetProperty(key,out var title)&&title.ValueKind==JsonValueKind.String?title.GetString():FramePet.DefaultLabel(key);
  }
  if(root.TryGetProperty("menu",out _)){
   var order=PetEntry.Read(root,true,0);
   var before=Names.ToArray();Names.Clear();
   foreach(var e in order)if(Weights.ContainsKey(e.Key))Names.TryAdd(e.Key,e.Text);
   foreach(var e in before)Names.TryAdd(e.Key,e.Value);
  }
  if(!root.TryGetProperty("dialogue",out var talk))return;
  if(talk.ValueKind!=JsonValueKind.Object)throw new InvalidDataException("dialogue 需要按动作名设置台词。");
  foreach(var item in talk.EnumerateObject()){
   if(item.Value.ValueKind!=JsonValueKind.Array||item.Value.GetArrayLength()>100)throw new InvalidDataException("每组台词最多 100 句。");
   var pool=item.Value.EnumerateArray().Select(v=>v.ValueKind==JsonValueKind.String?v.GetString():null).ToArray();
   if(pool.Any(x=>string.IsNullOrWhiteSpace(x)||x.Length>100||x.Any(char.IsControl)))throw new InvalidDataException("动作台词须为 1 至 100 字的单行文本。");
   if(pool.Length>0)lines[item.Name]=pool;
   if(item.Name=="blush"&&pool.Length==5&&pool[0].Contains("突然摸头")&&!talk.TryGetProperty("idle_blush",out _))
    lines["idle_blush"]=["唔……御主一直在看着清姬吗？","只要待在御主身边，脸颊就有点发烫呢……","御主……清姬刚刚在想您哦。"];
   // V8 bundled the four click responses and three idle fan lines together.
   if(item.Name=="yandere"&&pool.Length==7&&pool[4].StartsWith("呼……风好凉快")&&!talk.TryGetProperty("fan",out _)){
    lines["fan"]=pool[4..];lines["yandere"]=pool[..4];
   }
  }
 }
 public string Line(string key){
  if(key==null||!lines.TryGetValue(key,out var pool))return null;
  if(recent.TryGetValue(key,out var previous)&&pool.Any(x=>x!=previous))pool=pool.Where(x=>x!=previous).ToArray();
  return recent[key]=pool[Random.Shared.Next(pool.Length)];
 }
 public void Delay()=>wait=Random.Shared.Next(6,12);
 public string Next(double dt,int trait,string[] disabled,bool canVisit,bool underMouse=false){
  wait-=dt;if(wait>0)return null;
  var choices=new List<(string key,int weight)>();
  foreach(var (key,weight) in Weights){
   if(disabled.Contains(key,StringComparer.OrdinalIgnoreCase))continue;
   string id=key.ToLowerInvariant();
   if(id=="visit"&&!canVisit)continue;
   if(underMouse&&id is ("walk" or "fly" or "visit"))continue;
   bool move=id is "walk" or "fly" or "peek" or "visit";
   bool preferred=trait switch{0=>!move,1=>move,_=>id is "heart" or "visit" or "blush"};
   choices.Add((key,weight*(preferred?3:1)));
  }
  if(choices.Count==0){wait=3;return null;}
  if(choices.Count>1)choices.RemoveAll(x=>x.key==last);
  wait=Random.Shared.Next(6,13);
  // Give a rarely selected clip a turn without discarding pack weights.
  var due=choices.Max(x=>skipped.GetValueOrDefault(x.key));
  if(due>=choices.Count+2)choices.RemoveAll(x=>skipped.GetValueOrDefault(x.key)<due);
  foreach(var c in choices)skipped[c.key]=skipped.GetValueOrDefault(c.key)+1;
  int ticket=Random.Shared.Next(choices.Sum(x=>x.weight));
  foreach(var c in choices)if((ticket-=c.weight)<0){skipped[c.key]=0;return last=c.key;}
  return null;
 }
}

sealed class PetCaption:Form {
 protected override bool ShowWithoutActivation=>true;
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08080080|0x20|0x80000;return p;}}
 readonly System.Windows.Forms.Timer timeout=new(){Interval=3800};
 public PetCaption(){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
  Font=new Font("Microsoft YaHei UI",10);BackColor=Color.FromArgb(21,44,64);ForeColor=Color.White;
  DoubleBuffered=true;Opacity=.96;timeout.Tick+=(_,_)=>Dismiss();
 }
 const TextFormatFlags Flags=TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter;
 public void Say(Form owner,string text){
  if(string.IsNullOrEmpty(text))return;
  timeout.Stop();Text=text;TopMost=owner.TopMost;
  int pad=DeviceDpi/7;
  var size=TextRenderer.MeasureText(text,Font,new(280*DeviceDpi/96,1000),Flags);
  ClientSize=new(size.Width+pad*2,size.Height+pad);
  using var path=new System.Drawing.Drawing2D.GraphicsPath();
  int d=Math.Min(Height,2*pad);
  path.AddArc(0,0,d,d,180,90);path.AddArc(Width-d,0,d,d,270,90);
  path.AddArc(Width-d,Height-d,d,d,0,90);path.AddArc(0,Height-d,d,d,90,90);path.CloseFigure();
  Region=new Region(path);Follow(owner);Invalidate();if(!Visible)Show(owner);timeout.Start();
 }
 public void Follow(Form pet){
  var area=Screen.FromControl(pet).WorkingArea;
  int y=pet.Top-Height+pet.Height/10;
  Location=new(Math.Clamp(pet.Left+(pet.Width-Width)/2,area.Left,Math.Max(area.Left,area.Right-Width)),
   Math.Clamp(y<area.Top?pet.Bottom:y,area.Top,Math.Max(area.Top,area.Bottom-Height)));
 }
 protected override void OnPaint(PaintEventArgs e)=>TextRenderer.DrawText(e.Graphics,Text,Font,Rectangle.Inflate(ClientRectangle,-DeviceDpi/9,0),ForeColor,Flags);
 public void Dismiss(){timeout.Stop();Hide();}
 protected override void Dispose(bool disposing){if(disposing)timeout.Dispose();base.Dispose(disposing);}
}

sealed partial class Pet {
 PetCaption caption;
 string spokenClip;
 bool wasDragging,caughtPeek;
 double lastPress=-10;
 bool secondPress;
 int streak;
 double napping,followDelay;
 bool idleFan,spontaneousBlush;
 void UpdateFollow(bool follow,bool walking){
  var next=options.Follow(petSkin.Avatar,follow).SetClip(petSkin.Avatar,"walk",walking);
  if(!ApplyChanges(next))return;
  nest?.SyncWalkOptions(petSkin.Avatar,follow,walking);
  if(!paused)life.Wake();
  if(petSkin.Name=="清姬"&&options.PetDialogue&&!paused&&!away&&Visible&&speech==null&&alertBox==null)
   (caption??=new PetCaption()).Say(this,follow?"Master 去哪里，清姬就跟到哪里哦♡":walking?"那清姬去附近散步啦♪":"好呀，清姬就乖乖守在您身边~");
 }
 void BeginPeek(){
  if(!framePet.Labels.ContainsKey("walk"))return;
  life.Fun.ApproachEdge();spokenClip="walk";SayClip("peek",0);
 }
 void SayClip(string key,int stage=-1){
  if(!options.PetDialogue||paused||away||speech!=null||alertBox!=null||!Visible)return;
  var text=stage<0?framePet?.Routine.Line(key):framePet?.Routine.StageLine(key,stage);
  if(text!=null)(caption??=new PetCaption()).Say(this,text);
 }
 void UpdateLines(){
  if(framePet==null)return;
  if(caption?.Visible==true){
   if(speech!=null||alertBox!=null||away||paused)caption.Dismiss();
   else caption.Follow(this);
  }
  string key=framePet.CurrentClip;
  if(wasDragging&&!life.dragging&&!life.InAir&&(!falling||life.Down>.96)){wasDragging=false;SayClip("land");}
  if(life.dragging)wasDragging=true;
  if(key=="blush"&&caughtPeek){caughtPeek=false;spokenClip=key;SayClip("caught");}
  if(key=="peek"&&life.Fun.EdgeGame&&key!=spokenClip){spokenClip=key;SayClip("peek",1);}
  if(key!=spokenClip){
   spokenClip=key;
   var alternate=idleFan&&key=="yandere"?"fan":spontaneousBlush&&key=="blush"?"idle_blush":null;
   SayClip(alternate!=null&&framePet.Routine.StageLine(alternate,0)!=null?alternate:key);
   spontaneousBlush=false;
   idleFan=false;
  }
 }
 void ChooseClip(double dt,Point cursor){
  if(framePet==null)return;
  if(life.AutoNapping&&life.Quiet&&options.Wander&&framePet.Routine.Weights.Count>0){
   napping+=dt;
   if(napping>=22){life.Wake();framePet.Routine.Delay();napping=0;}
  }else napping=0;
  if(life.Fun.Busy||framePet.Playing||!life.CanPlay||!options.Wander||
     speech!=null||alertBox!=null||MouseButtons!=MouseButtons.None)return;
  var area=Screen.FromControl(this).WorkingArea;
  string key=framePet.Routine.Next(dt,options.Trait,options.MutedClips(petSkin.Avatar),area.Contains(cursor),Bounds.Contains(cursor));
  followDelay-=dt;

  if(key==null&&followDelay<=0&&options.Follows(petSkin.Avatar)&&area.Contains(cursor)&&
     framePet.Labels.ContainsKey("walk")&&Math.Abs(cursor.X-Left-Width/2)>Width*1.12){
    followDelay=2;key="walk";
  }
  if(key==null)return;
  var mode=Enum.GetValues<Act>().FirstOrDefault(a=>a.ToString().Equals(key,StringComparison.OrdinalIgnoreCase));
  if(mode is Act.Walk or Act.Fly or Act.Visit or Act.Peek){
   life.Fun.Begin(mode,area,Location,Width,cursor,false);
   if(mode==Act.Peek)BeginPeek();
   if(mode==Act.Walk&&(options.Trait==2||options.Follows(petSkin.Avatar)))life.Fun.WalkTowards(cursor);
  }
  else {
   idleFan=key=="yandere";spontaneousBlush=key=="blush";spokenClip=null;
   framePet.Play(key,life.T);
  }
 }
}

