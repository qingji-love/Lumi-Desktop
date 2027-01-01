using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Drawing.Imaging;
using static System.Math;

sealed partial class Pet : Form {
 const string U="user32.dll",G="gdi32.dll";
 [DllImport(G)]static extern IntPtr CreateCompatibleDC(IntPtr a);
 [DllImport(G)]static extern IntPtr CreateDIBSection(IntPtr dc, int[] hdr,uint mode,out IntPtr bits,IntPtr section,uint offset);
 [DllImport(G)]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport(G)]static extern bool DeleteObject(IntPtr obj);
 [DllImport(G)]static extern bool DeleteDC(IntPtr dc);
 [DllImport(U)]static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dc, ref Point pt, ref Size size, IntPtr src, ref Point org,uint key,ref uint blend,uint flags);
 [DllImport(U)]static extern IntPtr GetForegroundWindow();
 [DllImport(U)]static extern bool GetWindowRect(IntPtr h,out Rectangle r);
 [DllImport(U)]static extern IntPtr GetShellWindow();
 [DllImport(U,CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder s,int n);
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x08080080;return p;}}
 protected override bool ShowWithoutActivation=>true;
 readonly Motion motion=new();
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly System.Windows.Forms.Timer timer=new(){Interval=16};
 readonly ContextMenuStrip menu=new();
 IntPtr dc,buf,old; Bitmap frame;
 Point down,origin;bool held,moved,paused,away;
 readonly Life life=new();
 double last,check=-1,pressedAt;
 int previousX;
 bool nearBefore,headPress;
 readonly bool verify=Environment.GetCommandLineArgs().Contains("--verify"); int frames; bool pushed; bool intro; bool reported; public Pet(){
  Text="小龙娘 · 龙龙的小窝 V1.1.1";FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
  ShowInTaskbar=false;TopMost=true;AutoScaleMode=AutoScaleMode.None;DoubleBuffered=false;
  PopupWatch.Start();InitNest();
  MouseDown+=(_,e)=>{if(e.Button==MouseButtons.Left){EndFun();secondPress=framePet!=null&&life.T-lastPress<.46;Capture=true;held=true;moved=false;down=Cursor.Position;origin=Location;previousX=down.X;pressedAt=life.T;headPress=e.Y<Height*.62;}};
  MouseMove+=(_,e)=>{if(!held)return;var cur=Cursor.Position;int dx=cur.X-down.X,dy=cur.Y-down.Y;
   if(!moved&&Abs(dx)+Abs(dy)>8){moved=true;falling=previewing=false;life.Grab();}if(moved)Location=new(origin.X+dx,origin.Y+dy);};
  MouseUp+=(_,e)=>{if(e.Button==MouseButtons.Right){menu.Show(Cursor.Position);return;}
    if(held&&moved)ReleasePet();else if(held&&(framePet!=null||headPress||life.Sleep>.35)&&life.T-pressedAt<.47){
     streak=life.T-lastPress<3?streak+1:1;
     if((secondPress||streak>=4)&&!paused&&framePet?.Labels.ContainsKey("yandere")==true){life.Wake();spokenClip=null;framePet.Play("yandere",life.T);lastPress=-10;streak=0;}
     else{Pat();lastPress=life.T;}
    }
    held=false;Capture=false;Fit();};
  MouseCaptureChanged+=(_,_)=>{if(held&&!Capture&&moved){ReleasePet();held=false;Fit();}};
  timer.Tick+=(_,_)=>TickFrame();Shown+=(_,_)=>{last=clock.Elapsed.TotalSeconds;TickFrame();timer.Start();};
 }
 int startY,travel;
 bool falling,previewing;
 void EndFun(){idleFan=spontaneousBlush=false;caughtPeek=false;framePet?.Routine.Delay();framePet?.Cancel();if(life.Fun.Busy){life.Fun.Stop();Fit();}}
 void Play(Act act){
  if(paused)return;
  EndFun();falling=previewing=false;
  life.Wake();life.Stretch=0;
  life.Fun.Begin(act,Screen.FromControl(this).WorkingArea,Location,Width,Cursor.Position);
  if(act==Act.Peek&&framePet!=null)BeginPeek();
 }
 void Demo(){
  EndFun();
  Fit();startY=Top;falling=false;previewing=true;
  travel=Min((int)(Height*Life.DemoHeight),Top-Screen.FromControl(this).WorkingArea.Top);
  life.Show();
 }
 void ReleasePet(){
  Fit();startY=Top;previewing=false;
  int gap=Max(0,Screen.FromControl(this).WorkingArea.Bottom-Height-startY);
  travel=Min(gap,(int)Round(Height*Life.DemoHeight*life.Lift));
  if(framePet!=null&&framePet.Labels.ContainsKey("drag")){travel=gap;wasDragging=true;}
  falling=!paused&&travel>0;
  life.Drop((double)travel/Height,framePet!=null&&travel>0);
  Remember(startY+(falling?travel:0));
 }
 void Fit(){var a=Screen.FromControl(this).WorkingArea;
  Location=new(Clamp(Left,a.Left,Max(a.Left,a.Right-Width)),Clamp(Top,a.Top,Max(a.Top,a.Bottom-Height)));}
 void Pat(){EndFun();if(!paused){spokenClip=null;life.Pet();}}
 void Free(){if(dc==0)return;frame.Dispose();SelectObject(dc,old);DeleteObject(buf);DeleteDC(dc);dc=0;}
 void ResizeSprite(int w){
  EndFun();falling=previewing=false;int delta=Width-w;Free();dc=CreateCompatibleDC(0);
  buf=CreateDIBSection(dc,new[]{40,w,-w,0x200001,0,0,0,0,0,0},0,out var bits,0,0);
  if(buf==0)throw new System.ComponentModel.Win32Exception();
  old=SelectObject(dc,buf);frame=new Bitmap(w,w,w*4,PixelFormat.Format32bppPArgb,bits);
  Size=new(w,w);if(Visible){Left+=delta/2;Top+=delta;Fit();PaintPet();}
 }
 bool Full(){
  var h=GetForegroundWindow();if(h==0||h==Handle||h==GetShellWindow()||!GetWindowRect(h,out var r))return false;
  var s=new System.Text.StringBuilder(128);GetClassName(h,s,128);
  if(s.ToString() is "Progman" or "WorkerW")return false;
  var a=Screen.FromControl(this).Bounds;
  return r.X<=a.Left&&r.Y<=a.Top&&r.Width>=a.Right&&r.Height>=a.Bottom;
 }
 void TickFrame(){
  double time=clock.Elapsed.TotalSeconds;
  if(time-check>.55){check=time;bool hide=options.Fullscreen&&Full();
   if(hide!=away){away=hide;if(away){caption?.Dismiss();EndFun();Hide();}else{Show();PaintPet();}}}
  if(verify && !reported && time>6){reported=true; File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"check.txt"),$"away={away} frames={frames} presented={pushed} lift={life.Lift} visible={Visible}");}
  if(!intro){intro=true;if(Environment.GetCommandLineArgs().Contains("--demo"))Demo();else if(Environment.GetCommandLineArgs().Contains("--cake"))Play(Act.Cake);else if(Environment.GetCommandLineArgs().Contains("--book"))Play(Act.Read);}
  if(alertBox!=null&&alertBox.IsVisible==away){if(away)alertBox.Hide();else{alertBox.Show();alertBox.Follow(this);}}
  if(alertBox==null&&speech!=null&&speech.IsVisible==away){if(away)speech.Hide();else speech.Show();}
  if(away||paused||menu.Visible){last=time;timer.Interval=200;return;}
  bool cake=life.Fun.Mode==Act.Cake&&life.Fun.UseLumiCake;
  timer.Interval=cake?9:16;
  if(life.Quiet&&time-last<.041)return;
  var pt=Cursor.Position;
  double dt=Min(.09,time-last);last=time;
  double gaze=(pt.X-Left-Width*.5)/Width;
  double gazeY=(pt.Y-Top-Height*.44)/Height;
  if(cake){
   double current=life.Fun.Time*CakeCel.Fps;
   double maxTime=(Math.Floor(current)+1.999)/CakeCel.Fps;
   dt=life.Fun.Time==0?0:Min(dt,maxTime-life.Fun.Time);
   if(life.Fun.Time==0)dt=.00001;
  }
  bool near=Abs(gaze)<.74&&Abs(pt.Y-Top-Height*.5)<Height*.72;
  double speed=moved&&held?(pt.X-previousX)/(Width*Max(.001,dt)*4):0;
  previousX=pt.X;
  if(!held&&!menu.Visible&&!previewing&&!falling&&!life.dragging){
   if(framePet!=null&&life.Fun.Mode==Act.Peek&&!life.Fun.GoingToEdge&&life.Fun.Time>.7&&near&&framePet.Labels.ContainsKey("blush")){
    EndFun();caughtPeek=true;framePet.Play("blush",life.T);
   }
   ChooseClip(dt,pt);
   var next=life.Fun.Step(dt,Location,Width,Screen.FromControl(this).WorkingArea,pt,
    framePet==null&&life.CanPlay&&alertBox==null&&speech==null&&nest==null&&options.Wander&&MouseButtons==MouseButtons.None);
   if(next!=Location)Location=next;
  }
  bool track=Abs(gaze)<1.45&&Abs(gazeY)<1.15&&!held;
  life.Step(dt,speed,track?gaze:0,near&&!nearBefore&&!held&&!menu.Visible,held&&!moved&&headPress&&life.T-pressedAt>.47,track?gazeY:0);
  if(previewing){
   if(life.Showing)Top=startY-(int)Round(travel*life.DemoRise);
   else previewing=false;
  }
  if(falling){
   Top=startY+(int)Round(travel*life.Down);
   if(life.AtRest)falling=false;
  }
  nearBefore=near;
  PaintPet();
 }
 readonly HashSet<int> seen=new();
 bool logged;
 void PaintPet(){
  if(framePet!=null){framePet.Draw(frame,life);UpdateLines();}
  else if(customPet!=null)customPet.Draw(frame,life,nearBefore);
  else motion.Draw(frame,life);
  Point p=Location,z=default;Size size=frame.Size;uint blend=0x01ff0000;
  frames++;pushed=UpdateLayeredWindow(Handle,0,ref p,ref size,dc,ref z,0,ref blend,2);
  if(verify&&pushed&&!logged){
   if(life.Fun.Mode==Act.Cake)seen.Add((int)(life.Fun.Time*CakeCel.Fps));
   else if(seen.Count>0){
    logged=true;File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"played.txt"),$"Displayed {seen.Count}/{CakeCel.Count}, elapsed {life.T:F2}s");
   }
  }
 }
 protected override void OnFormClosing(FormClosingEventArgs e){
  if(e.CloseReason==CloseReason.UserClosing&&nest?.Moving==true){e.Cancel=true;MessageBox.Show("当前任务仍在执行，请等待完成后再退出。");return;}
  try{Cooperate.EndProbe();if(Cooperate.Running||Cooperate.Pending)Cooperate.Stop();}catch{MessageBox.Show("未能恢复 Windows 专用网络提醒，请在防火墙设置中核对。");}
  base.OnFormClosing(e);
 }
 protected override void OnFormClosed(FormClosedEventArgs e){stopping=true;caption?.Dispose();GentleMode.Close();alertBox?.Close();dismiss.Dispose();ProtectionInbox.Stop();Receive.Live?.Dispose();speech?.Close();timer.Dispose();nest?.Close();tray.Dispose();trayIcon?.Dispose();customPet?.Dispose();framePet?.Dispose();motion.Dispose();menu.Dispose();Free();base.OnFormClosed(e);}

 internal void BringHome(){if(!stopping)OpenNest();}
}
static class Preview{
 public static void Make(){
  var m=new Motion();using var bmp=new Bitmap(336,336,PixelFormat.Format32bppPArgb);
  using var rgb=new Bitmap(290,290);using var g=Graphics.FromImage(rgb);
  using var gif=new BinaryWriter(File.Create("preview.gif"));
  var life=new Life();
  using var player=new CelPlayer();
  for(int i=0;i<CakeCel.Count;i++){
   player.Show(bmp,i);
   g.Clear(Color.FromArgb(253,246,240));g.DrawImageUnscaled(bmp,0,0);
   using var s=new MemoryStream();rgb.Save(s,ImageFormat.Gif);byte[] b=s.ToArray();
   int len=6<<(b[10]&7),pos=13+len;
   if(i==0){gif.Write("GIF89a"u8);gif.Write(b,6,pos-6);gif.Write(new byte[]{33,255,11});gif.Write("NETSCAPE2.0"u8);gif.Write(new byte[]{3,1,0,0,0});}
   while(b[pos]==33){pos+=2;while(b[pos]!=0)pos+=1+b[pos];pos++;}
   if(b[pos]!=44)throw new InvalidDataException();
   gif.Write(new byte[]{33,249,4,4,(byte)(i%3==1?4:3),0,0,0});gif.Write(b,pos,9);gif.Write((byte)(128|(b[10]&7)));gif.Write(b,13,len);gif.Write(b,pos+10,b.Length-pos-11);
  }gif.Write((byte)59);
 }
}






