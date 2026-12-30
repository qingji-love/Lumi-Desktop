using W=System.Windows;
using M=System.Windows.Media;
using static System.Math;
sealed partial class Nest{
 M.Imaging.BitmapImage[] waterSea;
 enum Shore { Cover, Near, Fan, Settings, Skins }
 Shore shore;
 double tideClock;
 int tideVersion;
 readonly System.Windows.Controls.Grid nearHit=new(){Background=M.Brushes.Transparent,Visibility=W.Visibility.Collapsed};
 void ReadyShore(){
    WatchSky();frame.Children.Add(nearHit);
    nearHit.MouseLeftButtonUp+=(_,e)=>{e.Handled=true;if(!tiding&&shore==Shore.Near)OpenSectors();};
    nearHit.MouseRightButtonUp+=(_,e)=>{e.Handled=true;ReturnSea();};
 }
 void SetNearZoom(double scale){
    sky.BeginAnimation(RenderTransformOriginProperty,null);
    sky.RenderTransformOrigin=new(.4625,.053);SetSeaZoom(scale);
 }
 void ResetShore(){
    EndBloom();++tideVersion;tiding=false;shore=Shore.Cover;nearHit.Visibility=W.Visibility.Collapsed;
    ShowLayer(strip,true,180);ShowLayer(hud,true,225);fx.InvalidateVisual();
 }
 void ReturnSea(){
    if(shore!=Shore.Cover||tiding)StartTide(Shore.Cover);
 }
 async void StartTide(Shore target=Shore.Near){
  bool reverse=target==Shore.Cover;
  if(tiding&&(!reverse||shore==Shore.Cover))return;
  if(DawnPass)waterSea??=new[]{"12_breaker","10_knee_foam","11_high_foam"}.Select(n=>{
    var img=new M.Imaging.BitmapImage();img.BeginInit();img.UriSource=new Uri(Path.Combine(KiyohimeRuntime.Root,"Sea",n+".png"));img.DecodePixelWidth=840;img.CacheOption=M.Imaging.BitmapCacheOption.OnLoad;img.EndInit();img.Freeze();return img;
  }).ToArray();
  int version=++tideVersion;
  double start=reverse?Clamp((crop.ScaleX-1)/.485,0,1):0;
  shore=target;tiding=true;tideStart=NowSea;
  sky.SetActive(true);
  nearHit.Visibility=W.Visibility.Visible;
  ShowLayer(hud,false,reverse?0:240);ShowLayer(strip,false,reverse?0:220);
  if(!DawnPass)await NightPass(reverse,version);else while(IsLoaded&&version==tideVersion){
    if(reverse&&NowSea-foldAt<.54)TickFan(0);
    double u=AnimateShell?Clamp((NowSea-tideStart)/Max(.25,reverse?1.48*start:1.64),0,1):1;
    double k=reverse?start*(1-u):u;
    tideClock=1.64*k;
    double f=Clamp(k*1.19,0,1);
    SetNearZoom(1+.485*f*f*f*(10+f*(-15+6*f))+.013*Exp(-Pow((k-.74)/.098,2))*Sin(k*PI));
    fx.InvalidateVisual();
    if(u>=1)break;
    await Task.Delay(15);
  }
  if(version!=tideVersion||!IsLoaded)return;
  tiding=false;SetNearZoom(reverse||!DawnPass?1:1.485);
  if(reverse){ResetShore();return;}
  if(target!=Shore.Near){
    nearHit.Visibility=W.Visibility.Collapsed;
    PresentWardrobe();Fade(wardrobe);
  }
  fx.InvalidateVisual();
 }
 void NearLights(M.DrawingContext d){
   double t=NowSea-tideStart;
   d.PushTransform(new M.ScaleTransform(frame.ActualWidth/1920,frame.ActualHeight/1080));
   for(int i=0;i<34;i++){
    double v=(t*(.082+.011*(i%7))+i*.38196)%1;
    double x=440+i*193%1360+32*Sin(.86*t+i),y=1010-580*v;
    d.PushOpacity(.63*Sin(PI*v)*(.62+.38*Cos(t*1.7+i)));
    Shine(d,new(x,y),3+(i%6));d.Pop();
   }
   d.Pop();
 }
 void DrawTide(M.DrawingContext d){
   double t=tideClock-.065;
   if(t<=0)return;
   d.PushTransform(new M.ScaleTransform(frame.ActualWidth/1920,frame.ActualHeight/1080));
   d.PushOpacity(.48*Exp(-Pow((t-.72)/.23,2)));d.DrawEllipse(new M.RadialGradientBrush(Brush("#FFF3BD").Color,M.Colors.Transparent),null,new(988,788),490,410);d.Pop();
   for(int j=0;j<3;j++){
    double u=Clamp((t-.06*j)/1.13,0,1),h=Pow(Sin(PI*u),1.6);
    d.PushOpacity(EaseSea(u/.26)*EaseSea((1-u)/.47)*.81);
    if(j==1)d.PushTransform(new M.ScaleTransform(-1,1,960,0));
    if(j<2)d.DrawImage(waterSea[0],new(990-u*140,1065-(j==1?305:470)*h,1210,690));
    else{double x=140+340*u,y=1130-215*h;d.PushTransform(new M.RotateTransform(-12,x,y));d.DrawImage(waterSea[1],new(x,y,740,380));}
    if(j!=0)d.Pop();d.Pop();
   }
   Random rand=new(4081);
   for(int i=0;i<215;i++){
    double a=rand.NextDouble(),b=rand.NextDouble(),c=rand.NextDouble(),u=t-.095-.48*rand.NextDouble();
    double x=1920*a+(a-.5)*u*505+105*u*(rand.NextDouble()-.5),y=1098-4*u*(1.04-u)*(165+565*b*b)-u*124;
    if(u<0||u>1.26||y>1110)continue;
    double r=(1.4+8*Pow(c,4))*(1+u*1.85);
    d.PushOpacity(.87*EaseSea(u/.115)*EaseSea((1.26-u)/.42));
    if(i%6==1)d.DrawImage(waterSea[2],new(x-2*r,y-4*r,4*r,8*r));
    else if(c>.87)Shine(d,new(x,y),r*1.5,"#E6FAFF");
    else d.DrawEllipse(M.Brushes.Ivory,null,new(x,y),r*.54,r*1.19);
    d.Pop();
   }
   d.Pop();
 }
}
