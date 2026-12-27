using System.IO.Compression;
using System.Text.Json;
using W=System.Windows;
using M=System.Windows.Media;
using U=System.Windows.Controls;

sealed partial class Nest {
 readonly List<string> themeCache=new();
 static readonly string[] slots=["theme.json","pet.png","pet.lumipet","cover.png","cover.mp4","music.mp3","menu.png","work.png","detail.png","chat.png"];
 static CompanionSkin ReadTheme(string file,string temp){
  if(!SkinBook.Local(file,".lumiskin;.zip"))throw new InvalidDataException("请选择本机主题包。");
  using var zip=ZipFile.OpenRead(file);
  var names=zip.Entries.Select(e=>e.FullName).ToHashSet(StringComparer.Ordinal);
  if(zip.Entries.Count!=names.Count||names.Except(slots).Any()||!names.Contains("theme.json")||
    names.Contains("pet.png")==names.Contains("pet.lumipet")||names.Contains("cover.png")&&names.Contains("cover.mp4"))
   throw new InvalidDataException("请核对根目录文件名、角色和封面格式。");
  Directory.CreateDirectory(temp);
  long left=1024L*1024*1024;
  foreach(var e in zip.Entries){
   long limit=e.Name=="theme.json"?32768:e.Name.EndsWith(".png")?32L<<20:768L<<20;
   using var src=e.Open();
   using var dest=File.Create(Path.Combine(temp,e.Name));
   byte[] buf=new byte[65536];int n;
   while((n=src.Read(buf))>0){
    if((left-=n)<0||(limit-=n)<0)throw new InvalidDataException("素材过大。");
    dest.Write(buf,0,n);
   }
  }
  string Pick(string name)=>names.Contains(name)?Path.Combine(temp,name):"";
  using var doc=JsonDocument.Parse(File.ReadAllText(Pick("theme.json")));
  var j=doc.RootElement;
  string Text(string key,int max){
   var v=j.GetProperty(key).GetString()?.Trim();
   if(string.IsNullOrEmpty(v)||v.Length>max)throw new InvalidDataException("请检查字段 "+key);
   return v;
  }
  var theme=new ThemeStyle{Version=j.GetProperty("version").GetInt32(),Accent=Text("accent",7),
   OrbitSpeed=j.GetProperty("orbitSpeed").GetDouble(),Veil=j.GetProperty("veil").GetDouble(),
   Menu=Pick("menu.png"),Work=Pick("work.png"),Detail=Pick("detail.png")};
  theme=theme with{Chat=Pick("chat.png"),
   Tint=j.TryGetProperty("chatPanel",out _)?Text("chatPanel",7):theme.Tint,
   Ink=j.TryGetProperty("chatText",out _)?Text("chatText",7):theme.Ink,
   Font=j.TryGetProperty("chatFont",out _)?Text("chatFont",32):theme.Font,
   Size=j.TryGetProperty("chatSize",out var size)?size.GetInt32():theme.Size,
   Round=j.TryGetProperty("chatRadius",out var radius)?radius.GetInt32():theme.Round,
   Glass=j.TryGetProperty("chatOpacity",out var opacity)?opacity.GetDouble():theme.Glass,
   Motion=!j.TryGetProperty("chatMotion",out var motion)||motion.GetBoolean()};
  if(!theme.Valid())throw new InvalidDataException("主题版本或参数不受支持。");
  foreach(var name in names.Where(x=>x.EndsWith(".png")))SkinBook.Portrait(Pick(name),128);
  var role=ReadRole(Pick(names.Contains("pet.png")?"pet.png":"pet.lumipet"));
  return role with{Name=Text("name",16),Brand=Text("brand",24),Title=Text("title",24),Lines=Text("lines",4000),
    Background=Pick(names.Contains("cover.png")?"cover.png":"cover.mp4"),Music=Pick("music.mp3"),Theme=theme};
 }
 void ClearThemes(){
  foreach(var dir in themeCache){
   try{
    if(!Directory.Exists(dir))continue;
    foreach(var name in slots)File.Delete(Path.Combine(dir,name));
    Directory.Delete(dir);
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
  themeCache.Clear();
 }
 async void ImportTheme(){
  var dialog=new Microsoft.Win32.OpenFileDialog{Title="整套换肤",Filter="主题包|*.lumiskin;*.zip"};
  if(dialog.ShowDialog(this)!=true)return;
  var temp=Path.Combine(Path.GetTempPath(),"LumiTheme-"+Guid.NewGuid().ToString("N"));
  themeCache.Add(temp);var file=dialog.FileName;
  ClosePetStage();savingSkin=true;sheet.IsEnabled=false;sourceNote.Text="正在检查主题素材…";
  try{
   var role=await Task.Run(()=>ReadTheme(file,temp));
   sheet.IsEnabled=true;AddRole(role);
  }catch(Exception e){W.MessageBox.Show(this,(e is InvalidDataException?e.Message:"无法读取主题。")+" 请参考主题配置表。","整套换肤");}
  finally{savingSkin=false;sheet.IsEnabled=true;UpdateSourceState();}
 }
 void ThemeGuide(){
  try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"Themes","主题配置表.html")){UseShellExecute=true});}
  catch{W.MessageBox.Show(this,"请查看安装目录下的 Themes 文件夹。");}
 }
 static M.Brush ThemeImage(string path){
  if(string.IsNullOrEmpty(path))return null;
  try{return new M.ImageBrush(SkinBook.Portrait(path,1920)){Stretch=M.Stretch.UniformToFill};}
  catch{return null;}
 }
 readonly U.Border menuArt=new(),workC=new(),workD=new();
 void PaintTheme(){
  var t=appearance?.Theme;
  menuArt.Background=ThemeImage(t?.Menu);
  workC.Background=workD.Background=ThemeImage(t?.Work);
  menuArt.Opacity=.65;workC.Opacity=workD.Opacity=.55;
  if(sampleC.Children.Count<4)return;
  foreach(var layer in new[]{sampleC,sampleD}){
   var shade=(U.Border)layer.Children[2];
   shade.Background=Brush(layer==sampleC?"#520A1020":"#610A1020");
   if(t!=null)shade.Background=new M.SolidColorBrush(M.Color.FromArgb((byte)(255*t.Veil),10,16,32));
  }
 }
}
