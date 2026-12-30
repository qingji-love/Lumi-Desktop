using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using K=System.Windows.Input;
using static System.Math;
sealed partial class Nest {
 readonly U.TextBlock seaHeading=Type("S Y S T E M   O N L I N E",11.5,Ice,true,"Segoe UI");
 
 bool Sea=>appearance.Theme?.Accent=="#FFDA94"&&appearance.Theme.OrbitSpeed==0;
 readonly int[] seaOrder=[0,3,4,5,2,1];
 readonly U.Canvas fanCanvas=new(){Width=1600,Height=900,Background=M.Brushes.Transparent};
 readonly U.Viewbox seaBox=new(){Stretch=M.Stretch.Uniform};
 readonly List<U.StackPanel> tags=new();
 sealed class PaintLayer:W.FrameworkElement {
   public Action<M.DrawingContext> Draw;
   protected override void OnRender(M.DrawingContext c)=>Draw?.Invoke(c);
 }
 readonly PaintLayer fx=new(){IsHitTestVisible=false},paper=new(){Width=1600,Height=900,IsHitTestVisible=false};
 readonly W.Threading.DispatcherTimer seaTimer=new(){Interval=TimeSpan.FromMilliseconds(33)};
 static double NowSea=>Environment.TickCount64*.001;
 double foldAt=-100,foldFrom;
 double FanAge=>sectorOpen?NowSea-launch:Max(0,foldFrom-(NowSea-foldAt)*1.75);
 double launch,turn=-100,clickTime=-100,lastGlow=-100;
 W.Point clickAt;
 int highlighted=-1;
 static W.Point Polar(double a,double r){a*=PI/180;return new(334+Sin(a)*r,782-Cos(a)*r);}
 int FanHit(W.Point p){
  var v=p-new W.Point(334,782);int j=(int)Floor((Atan2(v.X,-v.Y)*180/PI+48)/22);
  return j<0||j>5||v.Length<177||v.Length>399?-1:seaOrder[j];
 }
 W.Point SeaPoint()=>fanCanvas.TranslatePoint(Polar(-37+22*Array.IndexOf(seaOrder,sectorIndex),289),frame);
 void StyleSea(){
   if(brandMark?.Parent is U.StackPanel logo){
    if(logo.Children.Count==2)logo.Children.Insert(1,SunBadge());
    logo.Children[1].Visibility=Sea?W.Visibility.Visible:W.Visibility.Collapsed;
    brandMark.Visibility=Sea?W.Visibility.Collapsed:W.Visibility.Visible;brandText.FontFamily=new M.FontFamily(Sea?"KaiTi":"Microsoft YaHei UI");
   }
   if(fanHeading!=null)fanHeading.Text=nightSea?"清姬 · 花火扇语    SUMMER NIGHT":"清姬 · 晨海扇语    SUMMER FAN";seaHeading.Text=nightSea?"S U M M E R    N I G H T":Sea?"S U M M E R    D A W N":"S Y S T E M   O N L I N E";
   
   SyncDialogue();if(Sea)coverText.FontFamily=new M.FontFamily("KaiTi");
   if(seaBox.Child==null)return;
   if(Sea&&IsVisible)seaTimer.Start();else seaTimer.Stop();
   fx.InvalidateVisual();
 }
 void BuildSea(){
   seaBox.Child=fanCanvas;sectorLayer.Children.Insert(2,seaBox);seaBox.Visibility=W.Visibility.Collapsed;
   fanCanvas.Children.Add(paper);paper.Draw=DrawFan;
   for(int j=0;j<6;j++){
     var s=sectors[seaOrder[j]];var p=Polar(-37+22*j,289);
     var tag=new U.StackPanel{Width=105,IsHitTestVisible=false,Effect=new M.Effects.DropShadowEffect{ShadowDepth=1,BlurRadius=5}};
     fanCanvas.Children.Add(tag);tags.Add(tag);U.Canvas.SetLeft(tag,p.X-52.5);U.Canvas.SetTop(tag,p.Y-36);
     var icon=Ico(Find(s.Id).Icon,34,"#FFF8DE");icon.HorizontalAlignment=W.HorizontalAlignment.Center;tag.Children.Add(icon);
     var text=Type(s.Name,19,White,true);text.HorizontalAlignment=W.HorizontalAlignment.Center;text.Margin=new(0,8,0,0);tag.Children.Add(text);
   }
   void Label(string s,int x,int y,double size){
     var label=Type(s,size,White,true);if(y==35)fanHeading=label;label.Effect=new M.Effects.DropShadowEffect{ShadowDepth=1,BlurRadius=5};fanCanvas.Children.Add(label);U.Canvas.SetLeft(label,x);U.Canvas.SetTop(label,y);
   }
   Label("清姬 · 晨海扇语    SUMMER FAN",40,35,23);Label("滚轮切换      1 – 6  进入      Esc  返回",36,848,16);
   fanCanvas.MouseMove+=(_,e)=>{int k=FanHit(e.GetPosition(fanCanvas));fanCanvas.Cursor=k<0?K.Cursors.Arrow:K.Cursors.Hand;if(k>=0)SelectSector(k);};
   BuildMarine();BuildDialogue();ReadyShore();frame.Children.Add(fx);fx.Draw=SeaOverlay;
   frame.PreviewMouseLeftButtonDown+=(_,e)=>{if(Sea&&AnimateShell){clickAt=e.GetPosition(frame);clickTime=NowSea;}};
   seaTimer.Tick+=(_,_)=>{if(Sea&&AnimateShell&&WindowState!=W.WindowState.Minimized&&(marineDesk||tiding||(home&&!sectorOpen&&!pure)||NowSea-turn<1||NowSea-clickTime<1||clean.SeaScanning))fx.InvalidateVisual();};
   IsVisibleChanged+=(_,_)=>StyleSea();Closed+=(_,_)=>seaTimer.Stop();StyleSea();
 }
 void SeaStart(){
   seaBox.Visibility=Sea?W.Visibility.Visible:W.Visibility.Collapsed;
   display.Opacity=Sea?0:1;display.IsHitTestVisible=!Sea;
   launch=NowSea;highlighted=-1;
 }
 static double EaseSea(double x){x=Clamp(x,0,1);return x*x*(3-2*x);}
 void TickFan(double dt){
   display.Visibility=W.Visibility.Collapsed;
   if(highlighted!=sectorIndex){FanLine();lastGlow=NowSea;highlighted=sectorIndex;}
   double age=AnimateShell?FanAge:10;
   for(int j=0;j<6;j++)tags[j].Opacity=EaseSea((age-.09*(5-j)-.14)/.3);
   paper.InvalidateVisual();
 }
 static M.StreamGeometry ShapeSea(params W.Point[] pts){
   var g=new M.StreamGeometry();using(var a=g.Open()){a.BeginFigure(pts[0],true,true);for(int i=1;i<pts.Length;i++)a.LineTo(pts[i],true,false);}g.Freeze();return g;
 }
 static M.Geometry Leaf(double a,double b){
   var v=new List<W.Point>();for(int i=0;i<=48;i++)v.Add(Polar(a+(b-a)*i/48,396));
   for(int i=48;i>=0;i--)v.Add(Polar(a+(b-a)*i/48,181));return ShapeSea(v.ToArray());
 }
 static void Shine(M.DrawingContext d,W.Point p,double size,string color="#FFEBAD"){
   if(size<=0)return;var m=new M.RadialGradientBrush(Brush(color).Color,M.Colors.Transparent);
   d.DrawEllipse(m,null,p,size,size);d.DrawEllipse(M.Brushes.Ivory,null,p,size*.16,size*.16);
 }
 void DrawFan(M.DrawingContext d){
   double t=AnimateShell?FanAge:10,front=84-132*EaseSea(t/.84);
   var edge=new M.Pen(Brush("#B5FCE8BE"),1.45);
   for(int j=0;j<=12;j++){
     var a=84-(132-j*11)*EaseSea((t-j*.012)/.69);
     d.DrawLine(new M.Pen(Brush("#E8DFCAA6"),3.6),Polar(a,-28),Polar(a,182));
   }
   d.DrawEllipse(Brush("#FFE5A6"),null,Polar(0,0),5,5);
   if(t<=.01)return;
   var sheet=Leaf(front,84);
   d.DrawGeometry(Gradient("#9E3B6584","#BE103351",true),edge,sheet);
   for(int j=0;j<6;j++){
     double a=-48+22*j;if(a+22<front)continue;
     if(seaOrder[j]==sectorIndex)d.DrawGeometry(Gradient("#BCF5C36D","#BBBA8243",true),edge,Leaf(Max(a,front),a+22));
     if(a>front)d.DrawLine(edge,Polar(a,181),Polar(a,396));
   }
   if(!AnimateShell||!sectorOpen)return;
   double edgePhase=t%5.9;
   double pos=84-132*EaseSea(edgePhase/5.3);
   if(edgePhase<5.3){
      d.PushOpacity(EaseSea(edgePhase/.36)*EaseSea((5.3-edgePhase)/.53));
      for(int i=22;i>=1;i--)if(pos+i*.58<84)Shine(d,Polar(pos+i*.58,396),9-i*.35);
      Shine(d,Polar(pos,396),25);
      Shine(d,Polar(pos,396),9,"#FFF8D1");d.Pop();
   }
   double u=((NowSea-lastGlow+.06)%4.7)/3.85;
   if(u>0&&u<1){
    d.PushClip(sheet);
    var pen=new M.Pen(Brush("#FFF0B4"),1.3);
    double cx=Polar(-37+22*Array.IndexOf(seaOrder,sectorIndex),294).X+302*(u-.5);
    for(int j=0;j<21;j++)for(int i=-5;i<=5;i++){
     double x=Round(cx/29)*29+i*29+j%2*14.5,y=379+20*j;
     d.PushOpacity(.75*Exp(-Pow((cx-x)/66,2))*Pow(Sin(PI*u),.7));
     d.DrawLine(pen,new(x-14.5,y),new(x,y+18));d.DrawLine(pen,new(x+14.5,y),new(x,y+18));d.Pop();
    }d.Pop();
   }
   double phase=t%12-1.1;
   foreach(var (start,duration,x,y,span,h) in new[]{(0d,.66,60,807,155,88),(.84,.89,215,807,238,129),(1.88,.54,453,807,146,64),(1.12,.48,128,833,126,59),(1.77,.74,254,833,203,94)}){
     double q=(phase-start)/duration;
     if(q>0&&q<1){
      double vy=-4*h*(1-2*q);d.PushOpacity(Min(1,Min(q,1-q)*9)*.9);
      d.PushTransform(new M.TranslateTransform(x+q*span,y-4*h*q*(1-q)));d.PushTransform(new M.RotateTransform(Atan2(vy,span)*180/PI));
      var ink=Brush(y==807?"#FFDF8F":"#B6EFFF");d.DrawEllipse(ink,null,new(),15,5);
      double f=3*Sin(18*q);d.DrawGeometry(ink,null,ShapeSea(new(-10,0),new(-23,f-6),new(-21,f),new(-23,f+6)));
      d.DrawEllipse(Brush("#184259"),null,new(9,-1),1,1);d.Pop();d.Pop();d.Pop();
     }
     double r=(phase-start-duration)/.43;
     if(r>=0&&r<1){d.PushOpacity(1-r);d.DrawEllipse(null,edge,new(x+span,y),34*r,6*r);for(int i=-2;i<=2;i++)d.DrawEllipse(M.Brushes.AliceBlue,null,new(x+span+i*r*16,y-(21+i*3)*4*r*(1-r)),1.6,2.4);d.Pop();}
   }
 }
 void SeaPass(){turn=NowSea;}
 void SeaOverlay(M.DrawingContext d){
  if(!Sea||!AnimateShell||pure||finder.IsVisible||wardrobe.IsVisible||detailLayer!=null)return;
  double w=frame.ActualWidth,h=frame.ActualHeight,t=NowSea;
  double a=(t-clickTime)/.48;
  if(a<1){d.PushOpacity(.34*(1-a));d.DrawEllipse(null,new M.Pen(Brush("#FFEAC0"),1.4),clickAt,46*a,22*a);d.Pop();}
  if(!DawnPass&&(tiding||shore==Shore.Near))return;if(tiding){DrawTide(d);return;}if(shore==Shore.Near){NearLights(d);return;}
  if(home){
   if(!sectorOpen&&coverText.IsVisible&&coverText.ActualWidth>0){
    var loc=coverText.TranslatePoint(new(0,coverText.ActualHeight),frame);
    var lettering=new M.FormattedText(coverText.Text,System.Globalization.CultureInfo.CurrentCulture,W.FlowDirection.LeftToRight,new M.Typeface("KaiTi"),coverText.FontSize,Brush("#FFDFAB"),1);
    var right=coverText.TranslatePoint(new(coverText.ActualWidth,0),frame);
    double ratio=(right.X-loc.X)/Max(1,lettering.Width);
    for(int j=0;j<6;j++){
      d.PushOpacity(.18*(1-j/6d));d.PushClip(new M.RectangleGeometry(new(loc.X-5,loc.Y+j*2-4,right.X-loc.X+10,2)));
      d.PushTransform(new M.TranslateTransform(loc.X+Sin(j*2+t*4)*2,loc.Y+9));d.PushTransform(new M.ScaleTransform(ratio,-.19*ratio));
      d.DrawText(lettering,new());d.Pop();d.Pop();d.Pop();
    }
    double u=(t%8)/2.4;
    if(u<=1){var p=coverText.TranslatePoint(new(coverText.ActualWidth*u,coverText.ActualHeight*.62),frame);Shine(d,p,18*Sin(u*PI));}
   }
   return;
  }
  if(!marineDesk||pad.ActualWidth<1)return;
  var left=pad.TranslatePoint(new(0,62),frame);
  var lowerRight=pad.TranslatePoint(new(pad.ActualWidth,pad.ActualHeight),frame);
  double span=lowerRight.X-left.X;
  if(span<1||lowerRight.Y<=left.Y)return;
  for(int i=0;i<3;i++){
    double phase=(t/(i==0?15.8:i==1?21.6:27.9)+i*.31)%1;
    d.PushOpacity(.96*EaseSea(phase/.055)*EaseSea((1-phase)/.055));
    var p=new W.Point(left.X+span*phase,left.Y);
    Shine(d,p,17-i*2,"#FFD171");Shine(d,p,7-i,"#FFF5CA");d.Pop();
  }
  if(current=="clean"&&(clean.SeaScanning||t-turn<3.6)){
    double u=clean.SeaScanning?(t%2.9)/2.9:Clamp((t-turn-.28)/3.28,0,1);
    double sx=left.X+24,sw=span-48,sy=left.Y+60+(lowerRight.Y-left.Y-90)*u;
    d.PushOpacity(EaseSea(u/.12)*EaseSea((1-u)/.16));
    d.DrawRectangle(Gradient("#0008DDFF","#650AD9FF",true),null,new(sx,sy-56,sw,56));
    d.DrawLine(new M.Pen(Brush("#CA86FFFF"),1.6),new(sx,sy),new(sx+sw,sy));
    for(int i=0;i<62;i++){
      double v=(u*2+i*.381966)%1;
      d.PushOpacity(1-v);Shine(d,new(sx+sw*((i*.618034)%1),sy-43*v),2+i%4,"#7FFFFF");d.Pop();
    }
    d.Pop();
  }
  double z=(t-turn)/.68;
  if(z<1){
    d.PushClip(new M.RectangleGeometry(new(left,lowerRight)));double x=left.X-82+(span+252)*z;d.PushOpacity(.28*Sin(z*PI));d.DrawGeometry(Gradient("#00FFFFFF","#A2E9FFFF"),null,ShapeSea(new(x,h*.2),new(x+72,h*.2),new(x-80,h*.83),new(x-152,h*.83)));d.Pop();d.Pop();
  }
 }
 internal async Task CheckSea(){
    var source=Environment.GetEnvironmentVariable("LUMI_SKIN_TEST");
    if(source!=null){var role=ReadTheme(source,System.IO.Path.Combine(AppContext.BaseDirectory,"Verify"));if(role.Title!="浮光海风")throw new Exception();}
    async Task Save(string file){
     await Task.Delay(file=="SeaTide"?705:920);frame.UpdateLayout();var b=new M.Imaging.RenderTargetBitmap((int)frame.ActualWidth,(int)frame.ActualHeight,96,96,M.PixelFormats.Pbgra32);b.Render(frame);
     var enc=new M.Imaging.PngBitmapEncoder();enc.Frames.Add(M.Imaging.BitmapFrame.Create(b));using var stream=File.Create(file+".png");enc.Save(stream);
    }
    if(!Sea)throw new Exception("theme not active");sky.RestorePlayback(true,true);sky.SetActive(true);for(int i=0;i<60&&!sky.VideoReady;i++)await Task.Delay(100);if(!sky.VideoReady)throw new Exception("video "+sky.SourceError);sky.SetActive(true);var record=Environment.GetEnvironmentVariable("TIDE_PREVIEW");
    var timer=new W.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(32)};
    double first=NowSea;
    if(record!=null){
      Directory.CreateDirectory(record);
      timer.Tick+=(_,_)=>{
        if(NowSea-first>17.4){timer.Stop();return;}
        var bitmap=new M.Imaging.RenderTargetBitmap((int)frame.ActualWidth,(int)frame.ActualHeight,96,96,M.PixelFormats.Pbgra32);
        bitmap.Render(frame);var jpeg=new M.Imaging.JpegBitmapEncoder{QualityLevel=94};jpeg.Frames.Add(M.Imaging.BitmapFrame.Create(bitmap));
        using var f=File.Create(Path.Combine(record,((int)((NowSea-first)*1000)).ToString("D6")+".jpg"));jpeg.Save(f);
      };timer.Start();
    }
    void Confirm(bool condition,string s){
      File.AppendAllText("tide-check.txt",s+" "+shore+" "+sky.ElapsedLabel+" "+crop.ScaleX+" "+condition+"\n");
      if(!condition)throw new Exception(s);
    }
    File.WriteAllText("tide-check.txt","");
    await Save("SeaHome");
    sky.SetForeground(true);voiceEnabled=true;
    for(int i=0;i<20;i++)Confirm(Quote(i)==voicedLines[i]&&File.Exists(Path.Combine(KiyohimeRuntime.Root,"SeaVoice",i.ToString("D2")+".wav")),"voice "+i);
    VoiceLine(Quote(0));
    if(seaVoice!=null)seaVoice.IsMuted=true;
    for(int n=0;n<50&&!levelTimer.IsEnabled;n++)await Task.Delay(100);
    Confirm(seaVoice?.HasAudio==true&&levelTimer.IsEnabled,"voice playback");
    StopSeaVoice();
    if(nightSea&&Scenes.NightFx){
      sky.Volume=0;sky.SetForeground(true);sky.RestorePlayback(true,false);
      Confirm(sky.CoverAudible,"cover fx");
    }
    sky.Seek(.99);
    WakePrism();await Save("SeaTide");await Task.Delay(nightSea?5150:1420);
    Confirm((!nightSea||bloom?.NaturalVideoWidth>0)&&!sectorOpen&&shore==Shore.Near&&nearHit.IsVisible&&sky.Playing,"near");
    if(nightSea&&Scenes.NightFx){
      Confirm(!sky.CoverAudible&&bloom.HasAudio&&!bloom.IsMuted,"menu fx");
      sky.RestorePlayback(true,true);Confirm(bloom.IsMuted,"menu mute");sky.RestorePlayback(true,false);
    }
    await Save("Near");
    Confirm(sky.Fraction<.15,"loop");
    WakePrism();Confirm(sectorOpen,"fan");SelectSector(3);
    await Save("SeaFan");await Task.Delay(5370);await Save("FanLoop");
    OpenFinder(false);await Save("Search");CloseFinder();
    var active=bloom;
    if(nightSea)Confirm(menuLoops>0&&bloom.Position>=MenuStart,"loop03");
    Back();await Save("Reverse");
    if(nightSea){Confirm(shore==Shore.Near&&bloom==active&&bloom.Position>=MenuStart,"stay03");ReturnSea();}await Task.Delay(820);
    Confirm(!sectorOpen&&!tiding&&hud.IsHitTestVisible&&crop.ScaleX==1,"return");
    if(nightSea&&Scenes.NightFx)Confirm(sky.CoverAudible,"restore fx");
    RequestDress(false);await Task.Delay(nightSea?5800:1740);await Save("SeaSettings");Confirm(inMarine&&depth==0,"gear");
    SettingsBack();await Task.Delay(1640);Confirm(!inMarine&&crop.ScaleX==1,"gear return");
    OpenWardrobe();await Task.Delay(nightSea?5800:1790);await Save("SeaRoles");Confirm(inMarine&&depth==1,"shirt");
    SettingsBack();await Task.Delay(1720);Confirm(!inMarine&&hud.IsHitTestVisible&&crop.ScaleX==1,"shirt return");
    WakePrism();await Task.Delay(nightSea?5800:1880);WakePrism();SectorKey(K.Key.D2);await Task.Delay(870);
    Confirm(current=="guard","route");Navigate("clean");await Task.Delay(650);await Save("Scan");await Task.Delay(2700);await Save("Dots");
    Back();Confirm(sectorOpen,"work back");CloseSectors();if(nightSea)ReturnSea();await Task.Delay(1700);
    Confirm(!tiding&&hud.IsHitTestVisible&&crop.ScaleX==1,"complete");timer.Stop();
    foreach(int hour in new[]{5,6,17,18}){
      Environment.SetEnvironmentVariable("SEA_HOUR",hour.ToString());CheckSky();
      await Task.Delay(1000);
      Confirm(nightSea==(hour<6||hour>=18)&&sky.VideoReady&&sky.HasSound&&sky.SourceError=="","clock "+hour);
    }
 }
}
