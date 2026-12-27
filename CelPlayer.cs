using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO.Compression;
using System.Runtime.InteropServices;

// Only changed horizontal spans are stored. The desktop player copies premultiplied pixels, without bone or warp passes.
sealed class CelPlayer:IDisposable{
 BinaryReader r;
 Bitmap image;
 int index=-1;
 const int N=CakeCel.Size;
 byte[] row=new byte[N*4];
 public void Dispose(){r?.Dispose();r=null;image?.Dispose();image=null;index=-1;}
 public static void Pack(){
  using var f=File.Create("strawberry.anim");
  using var z=new DeflateStream(f,CompressionLevel.Fastest);
  using var output=new BinaryWriter(z);
  var prior=new int[N*N];var next=new int[N*N];
  using var cel=new Bitmap(N,N,PixelFormat.Format32bppPArgb);
  for(int i=0;i<CakeCel.Count;i++){
   using var loaded=new Bitmap($"cels/{i:000}.png");
   using(var g=Graphics.FromImage(cel)){g.CompositingMode=CompositingMode.SourceCopy;g.DrawImageUnscaled(loaded,0,0);}
   var d=cel.LockBits(new(0,0,N,N),ImageLockMode.ReadOnly,cel.PixelFormat);
   Marshal.Copy(d.Scan0,next,0,N*N);cel.UnlockBits(d);
   for(int y=0;y<N;y++){
    int p=y*N,end=p+N;
    while(p<end){
     while(p<end&&next[p]==prior[p])p++;
     if(p==end)break;
     int a=p++;
     while(p<end&&next[p]!=prior[p])p++;
     output.Write(a);output.Write((ushort)(p-a));
     output.Write(MemoryMarshal.AsBytes(next.AsSpan(a,p-a)));
    }
   }
   output.Write(-1);
   (next,prior)=(prior,next);
  }
 }
 public void Show(Bitmap frame,int target){
  if(target<index)Dispose();
  if(r==null){
   var stream=typeof(CelPlayer).Assembly.GetManifestResourceStream("Lumi.strawberry.anim")??File.OpenRead("strawberry.anim");
   r=new(new BufferedStream(new DeflateStream(stream,CompressionMode.Decompress),65536));image=new Bitmap(N,N,PixelFormat.Format32bppPArgb);
  }
  if(index<target){
   var d=image.LockBits(new(0,0,N,N),ImageLockMode.ReadWrite,image.PixelFormat);
   try{while(index<target){
    for(int p=r.ReadInt32();p>=0;p=r.ReadInt32()){
     int n=r.ReadUInt16()*4;
     if(n>row.Length||p>=N*N||p%N+n/4>N)throw new InvalidDataException();
     r.BaseStream.ReadExactly(row.AsSpan(0,n));Marshal.Copy(row,0,d.Scan0+p*4,n);
    }
    index++;
   }}finally{image.UnlockBits(d);}
  }
  using var g=Graphics.FromImage(frame);g.CompositingMode=CompositingMode.SourceCopy;
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
  if(frame.Width==N)g.DrawImageUnscaled(image,0,0);
  else g.DrawImage(image,new Rectangle(0,0,frame.Width,frame.Height));
 }
 public static void Verify(){
  using var player=new CelPlayer();using var dst=new Bitmap(N,N,PixelFormat.Format32bppPArgb);
  using var expected=new Bitmap(N,N,PixelFormat.Format32bppPArgb);
  int[] Pixels(Bitmap b){var ar=new int[N*N];var d=b.LockBits(new(0,0,N,N),ImageLockMode.ReadOnly,b.PixelFormat);
   Marshal.Copy(d.Scan0,ar,0,ar.Length);b.UnlockBits(d);return ar;}
  int[] prev=null;int changes=0;
  foreach(var i in Enumerable.Range(0,CakeCel.Count).Append(0)){
   player.Show(dst,i);
   using var source=new Bitmap($"cels/{i:000}.png");
   using(var g=Graphics.FromImage(expected)){g.CompositingMode=CompositingMode.SourceCopy;g.DrawImageUnscaled(source,0,0);}
   var px=Pixels(dst);if(!px.SequenceEqual(Pixels(expected)))throw new InvalidDataException($"frame {i}");
   if(prev!=null&&i>0){
    if(!prev.SequenceEqual(px))changes++;
    for(int y=0;y<N;y++)for(int x=0;x<N;x++)
     if((y>=347||(y>=244&&(x<121||x>331)))&&px[y*N+x]!=prev[y*N+x])throw new InvalidDataException($"rear {i} {x} {y}");
   }
   prev=px;
  }
  if(changes!=CakeCel.Count-1)throw new InvalidDataException("duplicate drawings");
  File.WriteAllText("cel-check.txt",$"PASS {CakeCel.Count} frames, {changes} changed intervals, wrap, shoes and lower side silhouette fixed");
 }
}




