using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using static System.MathF;
using P=System.Drawing.PointF;

// Offline cel renderer. Coordinates are in the 627px design space.
// The body has no deformation fields. Each drawing is composited back to front.
sealed class CakeCel:IDisposable{
 public const int Fps=30, Count=198, Size=432;
 readonly Bitmap art;
 public CakeCel(){
  using var s=typeof(CakeCel).Assembly.GetManifestResourceStream("Lumi.cake.png");
  using var image=new Bitmap(s);
  art=new Bitmap(image.Width,image.Height,PixelFormat.Format32bppPArgb);
  using var g=Graphics.FromImage(art);g.DrawImageUnscaled(image,0,0);
 }
 public void Dispose()=>art.Dispose();
 Graphics g;
 float t;
 static Color C(string hex)=>ColorTranslator.FromHtml("#"+hex);
 static GraphicsPath Path(P first,params P[] points){
  var p=new GraphicsPath();for(int i=0;i<points.Length;i+=3){
   p.AddBezier(first,points[i],points[i+1],points[i+2]);first=points[i+2];
  }return p;
 }
 void Paint(GraphicsPath p,string color,string border=null,float width=2){
  using var b=new SolidBrush(C(color));g.FillPath(b,p);
  if(border!=null){using var pen=new Pen(C(border),width){LineJoin=LineJoin.Round};g.DrawPath(pen,p);}
 }
 void Dot(Color c,float x,float y,float rx,float ry){
  using var b=new SolidBrush(c);g.FillEllipse(b,x-rx,y-ry,rx*2,ry*2);
 }
 void Line(string c,float w,P a,P b,P d,P e){
  using var pen=new Pen(C(c),w){StartCap=LineCap.Round,EndCap=LineCap.Round};g.DrawBezier(pen,a,b,d,e);
 }
 void Layer(GraphicsPath p,int sx=0,int sy=0){
  var st=g.Save();g.SetClip(p,CombineMode.Intersect);
  g.DrawImage(art,new Rectangle(0,0,627,627),new Rectangle(sx,sy,627,627),GraphicsUnit.Pixel);
  g.Restore(st);
 }
 float E(float a,float b){float u=Clamp01((t-a)/(b-a));return u*u*(3-2*u);}
 static float Clamp01(float u)=>Math.Clamp(u,0,1);
 float H(float a,float b,float c,float d)=>E(a,b)*(1-E(c,d));
 float B(float a,float span)=>Exp(-Pow((t-a)/span,2));
 void Body(){
  // Wings, back hair, tail, dress hem and shoes stay registered to one fixed exposure.
  using var p=Path(new(0,237),new(100,237),new(129,241),new(149,246),
   new(170,252),new(168,306),new(192,307),new(215,310),new(233,288),new(310,277),new(419,271),new(462,247),new(466,255),new(481,258),new(490,258),new(493,255),new(499,246),new(502,236),new(510,232),
   new(532,233),new(564,234),new(627,234),new(627,390),new(627,556),new(627,620),
   new(454,620),new(130,620),new(0,620),new(0,511),new(0,392),new(0,298));
  Layer(p);
  using var curl=Path(new(451,217),new(472,210),new(491,249),new(511,273),
    new(481,266),new(475,262),new(454,255),new(454,230),new(453,220),new(451,217));
  Paint(curl,"CEAFE1","89548C",1.7f);
  Line("F7DBEF",4,new(476,236),new(486,255),new(491,259),new(504,268));

  using var collar=Path(new(286,327),new(304,303),new(377,304),new(397,331),
    new(379,356),new(367,398),new(396,443),new(374,463),new(348,454),new(338,437),
    new(318,458),new(292,455),new(281,442),new(299,397),new(303,363),new(286,327));
  using var silk=new LinearGradientBrush(new P(290,395),new P(394,395),C("CAB3E2"),C("FFF5FA"));
  silk.InterpolationColors=new ColorBlend{Colors=new[]{C("BFA1D8"),C("FAE8F4"),C("FFFBF8"),C("C4A0D5")},Positions=new[]{0f,.3f,.67f,1}};
  g.FillPath(silk,collar);using var seam=new Pen(C("744065"),2);g.DrawPath(seam,collar);
  Line("BF91D6",2,new(337,327),new(336,359),new(337,406),new(338,437));
  for(int i=0;i<5;i++){
   float y=341+i*19;
   foreach(int d in new[]{-1,1}){
    Line("7B4A82",5,new(337,y),new(337+19*d,y-14),new(337+21*d,y+14),new(337,y));
    Line("F6C786",1.8f,new(337,y),new(337+19*d,y-14),new(337+21*d,y+14),new(337,y));
   }
   Dot(C("CE8056"),337,y,4,4);Dot(C("FFF4BA"),336,y-1,2,2);
  }
 }
 void Eye(bool right,float shut,float glance,float down,float happy){
  var save=g.Save();
  g.TranslateTransform(right?380:297,right?263:279);g.RotateTransform(right?-8:-12);
  // Paint each lid as an arc; only the aperture changes, never the eyeball's scale.
  using var skin=Path(new(-33,-11),new(-25,-31),new(28,-32),new(39,-15),
    new(38,-4),new(25,16),new(15,19),new(1,22),new(-17,21),new(-26,14),new(-31,5),new(-31,0),new(-33,-11));
  if(!right){g.ScaleTransform(-1,1);}
  Paint(skin,"FFE9EB");
  float outer=-9+shut*18,inner=-3+shut*11,arc=-31+shut*(43-23*happy);
  using var opening=Path(new(-24,inner),new(-19,arc),new(15,arc-2),new(33,outer),
    new(23,19-shut*10),new(10,19-shut*10),new(-8,17-shut*10),new(-17,16-shut*10),new(-21,11-shut*7),new(-24,inner));
  if(shut<.83f){
   var clip=g.Save();g.SetClip(opening,CombineMode.Intersect);g.FillPath(Brushes.White,opening);
   float x=(right?1:-1)*(glance+(right?-2:2)),y=1+down;
   using var iris=new LinearGradientBrush(new P(x,y-20),new P(x,y+19),C("503170"),C("FFBAF9"));
   g.FillEllipse(iris,x-19,y-20,38,40);
   Dot(Color.FromArgb(135,95,49,154),x,y-3,9,12);
   Dot(C("FCDEFE"),x+10,y-9,3.6f,3);
   Dot(C("FFE5FF"),x-9,y+10,5,2.4f);
   g.FillPolygon(Brushes.LemonChiffon,new P[]{new(x,y-9),new(x+2,y-2),new(x+8,y),new(x+2,y+2),new(x,y+9),new(x-2,y+2),new(x-8,y),new(x-2,y-2)});
   g.Restore(clip);
  }
  using var lash=Path(new(-26,inner+1),new(-19,arc-6),new(12,arc-7),new(33,outer-2),
   new(36,outer),new(40,outer-2),new(43,outer-5),new(41,outer+2),new(34,outer+6),new(31,outer+5),
   new(9,arc+4),new(-11,arc+3),new(-26,inner+1));
  Paint(lash,"4E2447");g.Restore(save);
 }
 void Head(float chew,float lift,float joy){
  var save=g.Save();
  float tilt=2.5f*H(.27f,.9f,1.13f,1.69f)-2.4f*H(2.6f,3.1f,3.6f,4.0f)-3.2f*joy+1.8f*B(4.63f,.23f);
  float nod=5*H(.28f,.91f,1.1f,1.6f)+6*B(1.97f,.23f)+chew*3.5f-5*B(4.17f,.22f)-4*joy+1.3f*Sin(t*1.68f);
  g.TranslateTransform(337-1*lift,316+nod);g.RotateTransform(tilt);g.TranslateTransform(-337,-316);
  using var head=Path(new(0,0),new(235,0),new(477,0),new(627,0),new(627,140),new(598,190),new(511,245),
   new(492,250),new(479,246),new(469,258),new(458,283),new(466,301),new(448,302),
   new(417,307),new(421,296),new(417,281),new(379,334),new(298,348),new(253,302),
   new(241,334),new(225,312),new(218,307),new(188,305),new(170,296),new(149,278),
   new(54,269),new(7,193),new(0,0));
  Layer(head);
  Line("794261",1.9f,new(279,318),new(308,338),new(377,332),new(400,303));
  using var left=Path(new(239,263),new(264,254),new(282,230),new(317,251),
     new(324,259),new(324,287),new(308,294),new(271,305),new(263,291),new(239,263));
  using var right=Path(new(349,250),new(356,222),new(374,208),new(427,234),
     new(416,263),new(397,282),new(369,283),new(357,276),new(350,264),new(349,250));
  Paint(left,"FFE9EB");Paint(right,"FFE9EB");
  Line("FFE9EB",5,new(248,267),new(270,259),new(281,237),new(312,251));
  Line("CA7978",2,new(268,247),new(277,242),new(289,240),new(301,243));
  Line("CA7978",2,new(361,226),new(372,219),new(386,219),new(396,224));
  float blink=Max(B(.35f,.085f),Max(B(3.82f,.075f),B(6.14f,.075f)));
  float shut=Max(blink,Max(H(1.61f,1.82f,2.25f,2.59f),H(4.17f,4.49f,5.78f,6.02f)));
  float look=-5*H(2.67f,2.82f,3.54f,3.77f)+3*H(3.83f,3.94f,4.04f,4.19f);
  Eye(false,shut,look,3-3*lift,Max(joy,lift));Eye(true,shut,look,5-4*lift,Max(joy,lift));
  Dot(C("FFEAE8"),345,306,10,7);
  float open=3+8*H(1.32f,1.76f,1.91f,2.16f),puff=H(2.13f,2.38f,3.9f,4.18f);
  if(t<2.14f||t>5.98f){
   if(t>5.98f)open=2.4f*E(5.98f,6.30f);
   Dot(C("AC4560"),344,305,open*.9f+1,open+1);Dot(C("FF9AA3"),344,306,open*.8f,open*.76f);
  }else{
   float y=304+chew*2;
   foreach(int d in new[]{-1,1})Line("AE4E65",2,new(344,y),new(344+d*4,y+4*joy+chew*2),new(344+d*10,y+4*joy),new(344+d*(11+3*joy),y-3*joy-3*puff-chew*2));
   float cream=E(2.13f,2.32f)*(1-E(5.8f,5.98f));
   foreach(int d in new[]{-1,1}){
    Dot(Color.FromArgb((int)(52*(joy+puff)),255,87,112),344+d*45,292+chew,15+3*chew,6+3*chew);
   }
   Dot(C("F7BFC7"),374,291,8*cream,7*cream);Dot(Color.White,374,290,7*cream,6*cream);Dot(Color.White,370,287,4*cream,4*cream);
  }
  g.Restore(save);
 }


 void Sleeve(int side,float dx,float height){
  var save=g.Save();g.TranslateTransform(338,0);g.ScaleTransform(side,1);
  float wrist=65+dx*side,y=419-height;
  float k=height/61, lag=B(2.76f,.15f)*7-B(1.77f,.13f)*5;
  float x=155+7*k,bottom=469-14*k+lag;
  // Redraw the bell sleeve around a fixed shoulder, moving wrist and a weighted hem.
  using var robe=Path(new(52,356),new(88,343),new(98+19*k,399-30*k),new(x-10,bottom-31),
   new(x+2,bottom-20),new(x+9,bottom-9),new(x,bottom),new(x-12,bottom+7),new(123,bottom+25),new(99,bottom+17),
   new(86,bottom+15),new(60,bottom+7),new(43,438),new(38,402),new(50,372),new(52,356));
  using var fabric=new LinearGradientBrush(new P(43,390),new P(155,445),C("BA98D2"),C("FFF9F6"));
  fabric.InterpolationColors=new ColorBlend{Colors=new[]{C("A37BAD"),C("E9CEF2"),C("FFFAF5"),C("F9EBFA"),C("E3C5EB")},Positions=new[]{0f,.24f,.42f,.79f,1}};
  g.FillPath(fabric,robe);using var border=new Pen(C("63395E"),2.1f);g.DrawPath(border,robe);
  using var fold=Path(new(wrist-16,y-15),new(wrist+11,y-26),new(wrist+24,y+7),new(100,bottom+11),
    new(64,bottom-5),new(59,y+22),new(wrist-16,y+20),new(wrist-29,y+8),new(wrist-29,y-7),new(wrist-16,y-15));
  Paint(fold,"D6ACD4","85547D",1.8f);
  using var cuff=Path(new(wrist+2,y-18),new(wrist+25,y-25),new(115+16*k,bottom-52),new(x,bottom-8),
    new(130,bottom-12),new(124,bottom+9),new(102,bottom+10),new(86,bottom-1),new(wrist+24,y+5),new(wrist+2,y-18));
  Paint(cuff,"FFF4F7","C296CB",2);
  Line("DBB3E5",3,new(wrist+16,y-9),new(109,y+22),new(96,bottom-6),new(111,bottom-2));
  Line("D3A8DF",2.5f,new(110,bottom-2),new(125,bottom-5),new(126,bottom-21),new(144,bottom-15));
  for(int j=0;j<4;j++)Dot(C("DAAFE4"),122+4*Cos(PI*j/2),bottom-15+4*Sin(PI*j/2),2.3f,2.3f);
  g.Restore(save);
 }
 void Tray(float x,float height){
  var save=g.Save();g.TranslateTransform(x,-height);
  using var cake=Path(new(290,405),new(289,391),new(288,370),new(297,365),
   new(303,350),new(357,352),new(377,364),new(387,367),new(387,393),new(385,408),
   new(396,397),new(411,400),new(411,418),new(410,434),new(397,449),new(379,430),
   new(360,437),new(316,437),new(297,430),new(273,450),new(260,431),new(266,413),
   new(270,400),new(277,398),new(290,405));
  Layer(cake,0,627);
  float bite=E(1.89f,2.22f);
  if(bite<1){
   var berrySave=g.Save();g.TranslateTransform(340,368);g.RotateTransform(-7*B(1.8f,.16f)+6*B(2.06f,.10f));g.TranslateTransform(-340,-368);
   using var berry=Path(new(318,369),new(320,349),new(328,338),new(341,337),new(344,337),new(346,337),new(350,339),
    new(354,333),new(362,330),new(361,341),new(370,340),new(373,345),new(362,350),
    new(367,353),new(370,357),new(360,358),new(361,364),new(360,367),new(359,369),
    new(348,364),new(338,376),new(318,369));
   float cut=329+46*bite;
   using var mask=Path(new(313,cut),new(325,cut+6),new(337,cut+4),new(340,cut-1),
    new(353,cut+6),new(361,cut+5),new(376,cut-3),new(376,388),new(312,388),new(313,cut));
   g.SetClip(mask,CombineMode.Intersect);Layer(berry);g.Restore(berrySave);
  }
  g.Restore(save);
 }
 public void Render(Bitmap dst,int frame){
  t=frame/(float)Fps;
  using var graphics=Graphics.FromImage(dst);g=graphics;
  g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;
  g.PixelOffsetMode=PixelOffsetMode.HighQuality;
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  g.ScaleTransform(dst.Width/735f,dst.Height/735f);g.TranslateTransform(54,86);
  float lift=H(1.06f,1.91f,2.18f,2.97f),joy=H(4.12f,4.78f,5.45f,6.3f);
  float chew=B(2.63f,.104f)+.87f*B(3.02f,.11f)+.68f*B(3.48f,.14f);
  float x=3*lift-3*B(2.54f,.3f)+1.2f*joy;
  float height=46*lift-4*B(1.04f,.19f)+2*B(1.85f,.12f)-3*B(2.98f,.18f)+1.4f*B(3.26f,.18f)+2*joy;
  Body();Head(chew,lift,joy);Sleeve(-1,x,height);Sleeve(1,x,height);Tray(x,height);
  if(joy>0){
   for(int j=0;j<2;j++){
    float u=Clamp01((t-4.38f-j*.38f)/1.18f);
    if(u<=0||u>=1)continue;
    var state=g.Save();g.TranslateTransform(j==0?505+u*36:147-40*u,222-u*98);
    g.RotateTransform((j==0?1:-1)*18);g.ScaleTransform(.46f,.46f);
    using var heart=Path(new(0,27),new(-53,-9),new(-12,-41),new(0,-18),new(14,-41),new(53,-9),new(0,27));
    using var b=new SolidBrush(Color.FromArgb((int)(227*Sin(PI*u)),255,121,149));g.FillPath(b,heart);g.Restore(state);
   }
  }
 }
 public static void Export(bool samples){
  using var renderer=new CakeCel();using var canvas=new Bitmap(Size,Size,PixelFormat.Format32bppPArgb);
  Directory.CreateDirectory("cels");
  for(int i=0;i<Count;i++){
   if(samples&&i is not (0 or 28 or 45 or 56 or 61 or 68 or 76 or 89 or 112 or 146 or 187))continue;
   renderer.Render(canvas,i);
   canvas.Save($"cels/{i:000}.png",ImageFormat.Png);
   if(samples){
    using var opaque=new Bitmap(Size,Size);
    using var bg=Graphics.FromImage(opaque);bg.Clear(C("473C62"));bg.DrawImageUnscaled(canvas,0,0);
    opaque.Save($"test{i}.png",ImageFormat.Png);
   }
  }
 }
}






