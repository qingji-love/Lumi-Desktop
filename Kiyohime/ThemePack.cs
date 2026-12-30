using System.IO.Compression;
using System.Text.Json;
using W=System.Windows;
using M=System.Windows.Media;
using U=System.Windows.Controls;

sealed partial class Nest {
 readonly List<string> themeCache=new();
 static readonly string[] slots=["night.jpg","night.jpeg","night.png","night.bmp","night.mp4","night.wmv","night-music.mp3","night-music.m4a","night-music.wav","night-music.wma","day-menu.mp4","night-menu.mp4","theme.json","pet.png","pet.lumipet","cover.png","cover.mp4","cover.jpg","cover.jpeg","cover.bmp","cover.wmv","music.mp3","music.wav","music.m4a","music.wma","menu.png","work.png","detail.png","chat.png"];
 static CompanionSkin ReadTheme(string file,string temp){
  if(!SkinBook.Local(file,".lumiskin;.zip"))throw new InvalidDataException("请选择本机主题包。");
  using var zip=ZipFile.OpenRead(file);
  var names=zip.Entries.Select(e=>e.FullName).ToHashSet(StringComparer.Ordinal);
  if(names.Any(n=>n.EndsWith("pet.json",StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("这是桌宠包，请到「AI 伙伴」导入。");
  if(new[]{"night.","night-music."}.Any(prefix=>names.Count(x=>x.StartsWith(prefix))>1)||zip.Entries.Count!=names.Count||names.Except(slots).Any()||!names.Contains("theme.json")||
    names.Contains("pet.png")&&names.Contains("pet.lumipet")||names.Count(x=>x.StartsWith("cover."))>1||names.Count(x=>x.StartsWith("music."))>1)
   throw new InvalidDataException("请把 theme.json 和素材直接放到 ZIP 根目录，封面只能选一种。");
  Directory.CreateDirectory(temp);
  long left=3L<<30;
  foreach(var e in zip.Entries){
   if(e.Name is "pet.png" or "pet.lumipet")continue;
   if(e.Length==0)throw new InvalidDataException("空文件 "+e.Name);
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
  var theme=new ThemeStyle{SeaScript=j.TryGetProperty("seaScript",out var script)?script.GetString()?.Replace("\r\n","\n"):"",Version=j.GetProperty("version").GetInt32(),Accent=Text("accent",7),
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
  foreach(var name in names.Where(x=>x!="pet.png"&&x.EndsWith(".png")))SkinBook.Portrait(Pick(name),128);

  string Slot(string prefix)=>Pick(names.FirstOrDefault(x=>x.StartsWith(prefix+"."))??"");
  double Start(string key)=>j.TryGetProperty(key,out var n)?n.GetDouble():0;
  var scenes=new SceneSet{Mode=j.TryGetProperty("sceneMode",out _)?Text("sceneMode",5):"auto",Night=Slot("night"),NightMusic=Slot("night-music"),
    DayFilm=Pick("day-menu.mp4"),NightFilm=Pick("night-menu.mp4"),DayLoop=Start("dayLoop"),NightLoop=Start("nightLoop"),
    NightFx=j.TryGetProperty("nightFx",out var fx)&&fx.GetBoolean(),Dawn=j.TryGetProperty("dawnTide",out var dawn)&&dawn.GetBoolean()};
  if(!scenes.Valid())throw new InvalidDataException("请检查昼夜模式、夜间壁纸和转场循环起点。");
  return new CompanionSkin{Scenes=scenes,Brand=Text("brand",24),Title=Text("title",24),
    Background=Pick(names.FirstOrDefault(x=>x.StartsWith("cover."))??""),Music=Pick(names.FirstOrDefault(x=>x.StartsWith("music."))??""),Theme=theme};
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
  var dialog=new Microsoft.Win32.OpenFileDialog{Title="导入主题 ZIP",Filter="主题包|*.lumiskin;*.zip"};
  if(dialog.ShowDialog(this)!=true)return;
  var temp=Path.Combine(Path.GetTempPath(),"LumiTheme-"+Guid.NewGuid().ToString("N"));
  themeCache.Add(temp);var file=dialog.FileName;
  ClosePetStage();savingSkin=true;sheet.IsEnabled=false;sourceNote.Text="正在检查主题素材…";
  try{
   if(await Task.Run(()=>KiyohimeRuntime.IsBundle(file))){W.MessageBox.Show("清姬专属主题已安装。可在主题外观中恢复默认。");return;}
   var role=await Task.Run(()=>ReadTheme(file,temp));
   if(!IsLoaded||editing==null)return;sheet.IsEnabled=true;editing.AddTheme(VisualTheme.From(role));LoadFields();
  }catch(Exception e){W.MessageBox.Show(this,(e is InvalidDataException?e.Message:"无法读取主题。")+" 请参考主题导入规则。","导入主题 ZIP");}
  finally{savingSkin=false;sheet.IsEnabled=true;UpdateSourceState();}
 }
 void ThemeGuide()=>OpenRules("主题");
 void OpenRules(string kind){
  try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"Themes",kind+"导入规则.html")){UseShellExecute=true});}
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
   if(t!=null)shade.Background=new M.SolidColorBrush(M.Color.FromArgb((byte)(255*t.Veil),10,(byte)(Sea?44:16),(byte)(Sea?68:32)));
  }
 }
}
