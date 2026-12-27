using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using static System.Math;

// The layered window expects premultiplied alpha. Keep one decoded portrait
// and resize only when the desktop pet size changes. No file stays locked.
sealed class ImportedPet : IDisposable {
 readonly Bitmap image;
 Bitmap sprite;
 double hover,last;

 public ImportedPet(string path):this(SkinBook.Portrait(path,Preferences.Sizes.Max())){}
 public ImportedPet(byte[] png):this(SkinBook.Portrait(png,Preferences.Sizes.Max())){}
 ImportedPet(System.Windows.Media.Imaging.BitmapSource source){
  var pixels=new System.Windows.Media.Imaging.FormatConvertedBitmap(
   source,System.Windows.Media.PixelFormats.Pbgra32,null,0);
  int w=pixels.PixelWidth,h=pixels.PixelHeight,stride=w*4;
  var data=new byte[stride*h];
  pixels.CopyPixels(data,stride,0);
  int alpha=3;
  while(alpha<data.Length && data[alpha]==0)alpha+=4;
  if(alpha>=data.Length)throw new InvalidDataException("角色图片完全透明。");
  image=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
  var bits=image.LockBits(new(0,0,w,h),ImageLockMode.WriteOnly,image.PixelFormat);
  try{Marshal.Copy(data,0,bits.Scan0,data.Length);}
  finally{image.UnlockBits(bits);}
 }

 public Bitmap FitSquare(int side){
  var result=new Bitmap(side,side,PixelFormat.Format32bppPArgb);
  using var g=Graphics.FromImage(result);
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  g.PixelOffsetMode=PixelOffsetMode.HighQuality;
  using var edges=new ImageAttributes();
  edges.SetWrapMode(WrapMode.TileFlipXY);
  double scale=(double)side/Max(image.Width,image.Height);
  int w=Max(1,(int)Round(image.Width*scale)),h=Max(1,(int)Round(image.Height*scale));
  g.DrawImage(image,new Rectangle((side-w)/2,(side-h)/2,w,h),0,0,image.Width,image.Height,GraphicsUnit.Pixel,edges);
  return result;
 }

 public void Draw(Bitmap frame,Life life,bool near){
  int width=frame.Width,side=(int)Round(width*.86);
  if(sprite?.Width!=side){
   sprite?.Dispose();
   sprite=FitSquare(side);
  }
  double dt=Clamp(life.T-last,0,.1);last=life.T;
  hover+=((near&&!life.dragging?1:0)-hover)*(1-Exp(-dt*9));
  // Move the whole portrait, preserving its proportions and transparent edges.
  double tap=life.PatAge;
  double pat=tap<.7 ? .028*Exp(-Pow((tap-.075)/.053,2))-.043*Exp(-Pow((tap-.26)/.105,2)):0;
  double x=.012*life.Look-.018*life.Swing+.009*life.Pout*Sin(life.T*21);
  double y=.014+.009*Sin(life.T*1.95)-.017*hover+pat-.015*life.Lift+.018*life.Land;
  int pad=(width-side)/2;
  using var g=Graphics.FromImage(frame);
  g.CompositingMode=CompositingMode.SourceCopy;
  g.Clear(Color.Transparent);
  g.DrawImageUnscaled(sprite,pad+(int)Round(width*x),pad+(int)Round(width*y));
 }

 public void Dispose(){sprite?.Dispose();image.Dispose();}
}
