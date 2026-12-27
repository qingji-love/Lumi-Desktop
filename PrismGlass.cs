using W=System.Windows;
using M=System.Windows.Media;
using B=System.Windows.Media.Imaging;
using static System.Math;
using static SectorArt;

static class PrismGlass{
 static B.BitmapImage Texture(string name,int width){
  using var stream=typeof(PrismGlass).Assembly.GetManifestResourceStream("Lumi."+name);
  var b=new B.BitmapImage();b.BeginInit();b.CacheOption=B.BitmapCacheOption.OnLoad;
  b.DecodePixelWidth=width;b.StreamSource=stream;b.EndInit();b.Freeze();return b;
 }
 static readonly B.BitmapImage disc=Texture("StarDisc",620);
 static readonly B.BitmapImage plate=Texture("Dial",2247);
 // Texture coordinates are in the supplied artwork's original 2247 x 1586 space.
 static M.ImageBrush Patch(double x,double y,double w,double h)=>new(plate){
   Viewbox=new(x/2247,y/1586,w/2247,h/1586),Stretch=M.Stretch.Fill};
 // Keep the supplied photo intact. Both layers use the same source coordinates.
 static readonly B.BitmapImage gem=Texture("IceGem",1024);
 static readonly M.MatrixTransform placement=new(.44,0,0,.44,374,77);
 static void Crystal(M.DrawingContext d){
  d.PushTransform(placement);
  d.PushClip(M.Geometry.Parse("M252 526 L275 435 335 354 416 295 511 268 609 275 694 317 753 389 776 483 758 579 700 664 611 728 510 756 406 744 323 696 268 616 Z"));
  d.DrawImage(gem,new(0,0,1024,1024));
  d.Pop();d.Pop();
 }
 static void Reflection(M.DrawingContext d){
  d.PushTransform(placement);
  var fade=new M.LinearGradientBrush(Color("#00FFFFFF"),Color("#00FFFFFF"),90);
  fade.GradientStops.Add(new(Color("#FFFFFFFF"),.30));
  fade.GradientStops.Add(new(Color("#F0FFFFFF"),.55));
  var edge=new M.LinearGradientBrush(Color("#00FFFFFF"),Color("#00FFFFFF"),0);
  edge.GradientStops.Add(new(Color("#FFFFFFFF"),.24));
  edge.GradientStops.Add(new(Color("#FFFFFFFF"),.76));
  d.PushOpacityMask(edge);d.PushOpacityMask(fade);
  d.DrawRectangle(new M.ImageBrush(gem){Viewbox=new(0,610d/1024,1,414d/1024),Stretch=M.Stretch.Fill},null,new(0,610,1024,414));
  d.Pop();d.Pop();d.Pop();
 }
 public static M.ImageSource Orbit()=>Draw(1200,700,d=>{
  var rng=new Random(328);
  for(int i=0;i<128;i++)d.DrawEllipse(Ink("#87B5D8EA"),null,new(rng.Next(1200),rng.Next(700)),.65,.65);
  d.DrawEllipse(null,Pen("#6294BBD9",.85),new(600,311),428,229);
  Glow(d,new(595,345),224,"#807AACE6",.61);
  Reflection(d);
 });
 internal static readonly M.ImageSource Stone=Draw(1200,700,Crystal);
 public static M.ImageSource Medal(bool lit)=>Draw(220,170,d=>{
  var p=new W.Point(110,64);
  var face=new M.EllipseGeometry(p,81,45);
  var cut=M.Geometry.Parse("M29,64 A81,45 0 0 1 191,64 L191,73 A81,45 0 0 1 29,73 Z");
  Glow(d,new(110,128),90,lit?"#8883CFFF":"#224678A3",.46);
  d.PushClip(new M.EllipseGeometry(new(110,131),72,36));
  d.PushOpacity(lit?.56:.38);
  d.DrawImage(disc,new(12,84,196,119));
  d.Pop();d.Pop();
  d.DrawEllipse(Ink("#5313253B"),Pen("#2962ABCB",.9),new(110,132),70,35);
  d.DrawRoundedRectangle(new M.LinearGradientBrush(Color("#2D7A83CE"),Color("#99D9E1FF"),0),null,new(106,108,8,23),3,3);
  if(lit)Glow(d,p,110,"#BD8ECDFF",.66);
  d.PushClip(cut);
  d.DrawRectangle(Patch(946,152,232,155),null,new(28,19,164,101));
  d.DrawEllipse(new M.LinearGradientBrush(Color("#263949"),Color("#0F182A"),70),null,p,79,43);
  d.Pop();
  d.DrawGeometry(new M.LinearGradientBrush(Color(lit?"#EACFF5FF":"#70467291"),Color(lit?"#B84988AF":"#321F3F56"),62),
      Pen(lit?"#F1F0FF":"#9982C1E4",lit?1.8:.85),face);
  d.PushClip(face);
  d.DrawGeometry(new M.LinearGradientBrush(Color("#33C2E4FF"),Color("#0095BBD6"),60),null,
   M.Geometry.Parse("M30 75 Q101 90 186 38 L183 10 35 12 Z"));
  d.Pop();
  d.DrawEllipse(null,Pen(lit?"#9FE6EFFF":"#39373F62",1),p,78,42);
  if(lit){
    d.DrawGeometry(null,Pen("#F2ECFF",1.7),M.Geometry.Parse("M35 17 H22 V28 M185 17 H198 V28 M22 102 V113 H35 M198 102 V113 H185"));
    Spark(d,new(54,31),8);Spark(d,new(180,87),7);
  }
 });
}

sealed class FacetLight:W.FrameworkElement{
 double t;
 internal void Step(double time){if(time-t<1d/40)return;t=time;InvalidateVisual();}
 static M.DrawingGroup Arc(bool front){
  var art=new M.DrawingGroup();
  using(var d=art.Open()){
   var light=new M.LinearGradientBrush(Color("#768CAFE5"),Color("#D7E5F8FF"),0);
   foreach(var (p,c) in new[]{(.05,"#526574B1"),(.13,"#B4B4CEFF"),(.17,"#FFFFFFFF"),(.22,"#F2E3FBFF"),(.26,"#875274AD"),(.44,"#766B8FC6"),(.62,"#FFF1FAFF"),(.71,"#FFFFFFFF"),(.76,"#9294A4DD"),(.87,"#504C659C")})
       light.GradientStops.Add(new(Color(c),p));
   if(!front)d.PushTransform(new M.ScaleTransform(1,-1));
   var g=new M.StreamGeometry();
   using(var c=g.Open()){
     c.BeginFigure(new(-242,0),true,true);
     for(int j=0;j<=240;j++){
       double a=PI*Min(j,240-j)/120;
       double r=j<=120?0:.55+5.6*Pow(Sin(2*a),4);
       c.LineTo(new(-(242-r)*Cos(a),(88-r)*Sin(a)),true,true);
     }
   }
   if(front){
     d.DrawGeometry(null,new M.Pen(light,1.1),M.Geometry.Parse("M-242 0 A242 88 0 0 0 242 0"));
     d.PushOpacity(.14);d.DrawGeometry(null,new M.Pen(light,4),g);d.Pop();
     d.DrawGeometry(light,Pen("#97D6F4FF",.55),g);
   }else{
     d.PushOpacity(.49);
     d.DrawGeometry(null,new M.Pen(light,1.2),M.Geometry.Parse("M-242 0 A242 88 0 0 0 242 0"));d.Pop();
   }
   if(!front)d.Pop();
  }
  art.Freeze();return art;
 }
 static readonly M.DrawingGroup near=Arc(true),far=Arc(false);
 void Ribbons(M.DrawingContext d,bool front){
  for(int i=0;i<2;i++){
   double angle=(i==0?36:-36)+t*360/(i==0?24:-37);
   d.PushTransform(new M.TranslateTransform(600,334));
   d.PushTransform(new M.ScaleTransform(1,.73));
   d.PushTransform(new M.RotateTransform(angle));
   d.PushTransform(new M.ScaleTransform(1,i==0?1.33:1.52));
   d.DrawDrawing(front?near:far);
   double p=(t/(i==0?5.6:8.3)+.45*i)%1*2*PI;
   if((p<PI)==front){
    var pt=new W.Point(242*Cos(p),88*Sin(p));Glow(d,pt,30,"#BB9ED9FF");Spark(d,pt,11);
   }
   d.Pop();d.Pop();d.Pop();d.Pop();
  }
 }
 protected override void OnRender(M.DrawingContext d){
  Ribbons(d,false);
  d.DrawImage(PrismGlass.Stone,new(0,0,1200,700));
  Ribbons(d,true);
  double wave=.5+.5*Sin(t*2.2);
  d.PushOpacity(.23+.6*wave);
  Glow(d,new(544,247),42,"#50C9EBFF");
  Glow(d,new(607,327),34,"#48D6CCFF");
  d.Pop();
  void Shine(double x,double y,double offset,double size){
   double power=Pow(.5+.5*Cos(t*2.5+offset),8);
   d.PushOpacity(.12+.87*power);
   Spark(d,new(x,y),size*(.42+.64*power));d.Pop();
  }
  Shine(557,207,1.1,10);Shine(495,268,3.5,7);Shine(642,397,5,8);Shine(603,307,2,6);
 }
}
