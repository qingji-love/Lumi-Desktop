using C=System.Windows.Controls;
using W=System.Windows;
using M=System.Windows.Media;
using I=System.Windows.Media.Imaging;
using F=System.Windows.Forms;
using D=System.Drawing;

sealed partial class Whisper{
 readonly List<I.BitmapSource> pictures=[];
 C.StackPanel Strip=>At<C.StackPanel>("pictures");
 static string Encode(I.BitmapSource src){
  // Flatten edits and drop source metadata, including paths and geotags.
  var rgb=new I.FormatConvertedBitmap(src,M.PixelFormats.Bgr24,null,0);
  int w=rgb.PixelWidth,h=rgb.PixelHeight;
  var pixels=new byte[w*h*3];rgb.CopyPixels(pixels,w*3,0);
  var image=I.BitmapSource.Create(w,h,96,96,M.PixelFormats.Bgr24,null,pixels,w*3);
  var enc=new I.JpegBitmapEncoder{QualityLevel=90};enc.Frames.Add(I.BitmapFrame.Create(image));
  using var ms=new MemoryStream();enc.Save(ms);
  return "data:image/jpeg;base64,"+Convert.ToBase64String(ms.ToArray());
 }
 static I.BitmapSource Decode(Stream s){
  var f=I.BitmapFrame.Create(s,I.BitmapCreateOptions.DelayCreation,I.BitmapCacheOption.None);
  if(f.Decoder is not (I.PngBitmapDecoder or I.JpegBitmapDecoder or I.BmpBitmapDecoder)||f.PixelWidth*(long)f.PixelHeight>48000000)throw new InvalidDataException();
  s.Position=0;
  var result=new I.BitmapImage();result.BeginInit();result.CacheOption=I.BitmapCacheOption.OnLoad;
  if(Math.Max(f.PixelWidth,f.PixelHeight)>2048){
   if(f.PixelWidth>=f.PixelHeight)result.DecodePixelWidth=2048;else result.DecodePixelHeight=2048;
  }
  result.StreamSource=s;result.EndInit();result.Freeze();return result;
 }
 void Attach(Func<I.BitmapSource> get){
  if(busy)return;
  if(pictures.Count>=4){W.MessageBox.Show(this,"单次最多 4 张图片。");return;}
  try{
   var src=get();if(src==null)return;
   if(Math.Max(src.PixelWidth,src.PixelHeight)>2048){
    var scale=2048d/Math.Max(src.PixelWidth,src.PixelHeight);
    src=new I.TransformedBitmap(src,new M.ScaleTransform(scale,scale));
   }
   if(!src.IsFrozen){src=src.Clone();src.Freeze();}
   pictures.Add(src);RenderPictures();
  }catch{W.MessageBox.Show(this,"无法读取图片。请选择本机 PNG、JPEG 或 BMP，单张不超过 20 MB、4800 万像素。");}
 }
 void Files(string[] paths){
  foreach(string file in paths){
   Attach(()=>{
    if(!SkinBook.Local(file,".png;.jpg;.jpeg;.bmp")||new FileInfo(file).Length>20*1024*1024)throw new InvalidDataException();
    using var s=File.OpenRead(file);return Decode(s);
   });
   if(pictures.Count==4)break;
  }
 }
 internal void CheckPictures(){
  var src=SkinBook.Portrait("",120);
  var cut=Modify(src,new(8,8,90,90),true);
  var safe=Modify(cut,new(0,0,45,45),false);
  byte[] pixel=new byte[4];safe.CopyPixels(new W.Int32Rect(4,4,1,1),pixel,4,0);
  if(pixel.Take(3).Any(x=>x!=0)||safe.PixelWidth!=90)throw new Exception("redaction");
  Attach(()=>safe);
  var encoded=Task.Run(()=>Encode(pictures[0])).GetAwaiter().GetResult();
  using var stream=new MemoryStream(Convert.FromBase64String(encoded.Split(',')[1]));
  if(Decode(stream).PixelWidth!=90)throw new Exception("image");
 }
 void SetupImages(){
  B("pick").Click+=(_,_)=>{
   var d=new Microsoft.Win32.OpenFileDialog{Multiselect=true,Filter="图片|*.png;*.jpg;*.jpeg;*.bmp"};
   if(d.ShowDialog(this)==true)Files(d.FileNames);
  };
  B("snip").Click+=(_,_)=>Attach(Snip);
  AllowDrop=true;
  PreviewDragOver+=(_,e)=>{if(e.Data.GetDataPresent(W.DataFormats.FileDrop)){e.Effects=busy?W.DragDropEffects.None:W.DragDropEffects.Copy;e.Handled=true;}};
  PreviewDrop+=(_,e)=>{if(e.Data.GetData(W.DataFormats.FileDrop) is string[] paths){e.Handled=true;if(!busy)Files(paths);}};
  PreviewKeyDown+=(_,e)=>{
   if(e.Key!=System.Windows.Input.Key.V||System.Windows.Input.Keyboard.Modifiers!=System.Windows.Input.ModifierKeys.Control)return;
   try{
    if(W.Clipboard.ContainsImage()){e.Handled=true;Attach(W.Clipboard.GetImage);}
    else if(W.Clipboard.ContainsFileDropList()){e.Handled=true;Files(W.Clipboard.GetFileDropList().Cast<string>().ToArray());}
   }catch{W.MessageBox.Show(this,"剪贴板忙，请重试。");}
  };
 }
 void RenderPictures(){
  Strip.Children.Clear();
  for(int k=0;k<pictures.Count;k++){
   int index=k;
   var view=new C.Button{Content=new C.Image{Source=pictures[k],Width=58,Height=43},ToolTip="预览、裁剪或遮挡",Padding=new(2)};
   view.Click+=(_,_)=>EditImage(index);
   var remove=new C.Button{Content="×",ToolTip="移除图片",Padding=new(5,3,5,3)};
   remove.Click+=(_,_)=>{pictures.RemoveAt(index);RenderPictures();};
   Strip.Children.Add(view);Strip.Children.Add(remove);
  }
  B("pick").Content=pictures.Count>0?$"图片 {pictures.Count}/4":"＋ 图片";
 }
 static D.Rectangle Rect(D.Point a,D.Point b)=>D.Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));
 I.BitmapSource Snip(){
  var screen=F.SystemInformation.VirtualScreen;
  using var form=new F.Form{StartPosition=F.FormStartPosition.Manual,FormBorderStyle=F.FormBorderStyle.None,Bounds=screen,TopMost=true,ShowInTaskbar=false,BackColor=D.Color.Black,Opacity=.25,Cursor=F.Cursors.Cross,KeyPreview=true,AutoScaleMode=F.AutoScaleMode.None};
  D.Point? from=null;D.Rectangle area=default;
  form.KeyDown+=(_,e)=>{if(e.KeyCode==F.Keys.Escape)form.Close();};
  form.MouseDown+=(_,e)=>{if(e.Button==F.MouseButtons.Left)from=e.Location;else form.Close();};
  form.MouseMove+=(_,e)=>{if(from.HasValue){area=Rect(from.Value,e.Location);form.Invalidate();}};
  form.Paint+=(_,e)=>{e.Graphics.FillRectangle(D.Brushes.White,area);e.Graphics.DrawRectangle(D.Pens.Cyan,area);};
  form.MouseUp+=(_,e)=>{if(from.HasValue){area=Rect(from.Value,e.Location);form.DialogResult=F.DialogResult.OK;}};
  double opacity=1;BeginAnimation(OpacityProperty,null);Opacity=0;
  try{
   if(form.ShowDialog()!=F.DialogResult.OK||area.Width<3||area.Height<3)return null;
   area.Offset(screen.Location);area.Intersect(screen);if((long)area.Width*area.Height>48000000)throw new InvalidDataException();
   using var bmp=new D.Bitmap(area.Width,area.Height);
   System.Runtime.InteropServices.Marshal.ThrowExceptionForHR(DwmFlush());
   using(var g=D.Graphics.FromImage(bmp))g.CopyFromScreen(area.Location,D.Point.Empty,area.Size);
   using var s=new MemoryStream();bmp.Save(s,D.Imaging.ImageFormat.Png);s.Position=0;return Decode(s);
  }finally{Opacity=opacity;Activate();}
 }
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmFlush();
 static I.BitmapSource Modify(I.BitmapSource src,W.Int32Rect rect,bool crop){
  if(crop)return new I.CroppedBitmap(src,rect);
  var dst=new I.WriteableBitmap(new I.FormatConvertedBitmap(src,M.PixelFormats.Bgr32,null,0));
  dst.WritePixels(rect,new byte[rect.Width*rect.Height*4],rect.Width*4,0);return dst;
 }
 void EditImage(int index){
  var src=pictures[index];
  var win=new W.Window{Title="拖动框选后裁剪或遮挡 · 关闭放弃编辑",Owner=this,Topmost=true,Width=Math.Min(930,W.SystemParameters.WorkArea.Width),Height=Math.Min(680,W.SystemParameters.WorkArea.Height),WindowStartupLocation=W.WindowStartupLocation.CenterScreen,Background=PanelBrush()};
  var root=new C.DockPanel{Margin=new(14)};win.Content=root;
  var buttons=new C.StackPanel{Orientation=C.Orientation.Horizontal,HorizontalAlignment=W.HorizontalAlignment.Center,Margin=new(0,10,0,0)};
  C.DockPanel.SetDock(buttons,C.Dock.Bottom);root.Children.Add(buttons);
  var canvas=new C.Canvas();var img=new C.Image{Stretch=M.Stretch.Fill};canvas.Children.Add(img);
  var frame=new W.Shapes.Rectangle{Stroke=M.Brushes.DeepSkyBlue,Fill=new M.SolidColorBrush(M.Color.FromArgb(48,80,155,255)),IsHitTestVisible=false};
  canvas.Children.Add(frame);root.Children.Add(new C.Viewbox{Child=canvas});
  void Refresh(){img.Source=src;canvas.Width=img.Width=src.PixelWidth;canvas.Height=img.Height=src.PixelHeight;frame.Width=frame.Height=0;frame.StrokeThickness=Math.Max(1,src.PixelWidth/400d);}
  Refresh();W.Point start=default;
  canvas.MouseLeftButtonDown+=(_,e)=>{start=e.GetPosition(canvas);canvas.CaptureMouse();frame.Width=frame.Height=0;};
  canvas.MouseMove+=(_,e)=>{
   if(!canvas.IsMouseCaptured)return;
   var p=e.GetPosition(canvas);double x=Math.Clamp(p.X,0,canvas.Width),y=Math.Clamp(p.Y,0,canvas.Height);
   C.Canvas.SetLeft(frame,Math.Min(start.X,x));C.Canvas.SetTop(frame,Math.Min(start.Y,y));frame.Width=Math.Abs(start.X-x);frame.Height=Math.Abs(start.Y-y);
  };
  canvas.MouseLeftButtonUp+=(_,_)=>canvas.ReleaseMouseCapture();
  void Act(string label,Action a){var b=new C.Button{Content=label,Margin=new(5),Padding=new(12,6,12,6)};b.Click+=(_,_)=>a();buttons.Children.Add(b);}
  void Change(bool crop){
   if(frame.Width<1||frame.Height<1){W.MessageBox.Show(win,"请先在图片上拖动框选。");return;}
   int x=(int)C.Canvas.GetLeft(frame),y=(int)C.Canvas.GetTop(frame);
   src=Modify(src,new(x,y,Math.Min(src.PixelWidth-x,(int)Math.Ceiling(frame.Width)+1),Math.Min(src.PixelHeight-y,(int)Math.Ceiling(frame.Height)+1)),crop);Refresh();
  }
  Act("裁剪",()=>Change(true));Act("黑块遮挡",()=>Change(false));Act("重置",()=>{src=pictures[index];Refresh();});Act("完成",()=>win.DialogResult=true);
  if(win.ShowDialog()==true){src.Freeze();pictures[index]=src;RenderPictures();}
 }
}
