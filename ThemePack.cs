using System.IO.Compression;
using System.Text.Json;
using W=System.Windows;
using M=System.Windows.Media;
using U=System.Windows.Controls;

sealed partial class Nest {
 readonly List<string> themeCache=new();
 static readonly string[] slots=["theme.json","pet.png","pet.lumipet","cover.png","cover.mp4","cover.jpg","cover.jpeg","cover.bmp","cover.wmv","music.mp3","music.wav","music.m4a","music.wma","menu.png","work.png","detail.png","chat.png"];
 static CompanionSkin ReadTheme(string file,string temp,CompanionSkin current=null){
  if(!SkinBook.Local(file,".lumiskin;.zip"))throw new InvalidDataException("请选择本机主题包。");
  using var zip=ZipFile.OpenRead(file);
  var names=zip.Entries.Select(e=>e.FullName).ToHashSet(StringComparer.Ordinal);
  if(names.Any(n=>n.EndsWith("pet.json",StringComparison.OrdinalIgnoreCase)))throw new InvalidDataException("这是桌宠包，请到「AI 伙伴」导入。");
  if(zip.Entries.Count!=names.Count||names.Except(slots).Any()||!names.Contains("theme.json")||
    names.Contains("pet.png")&&names.Contains("pet.lumipet")||names.Count(x=>x.StartsWith("cover."))>1||names.Count(x=>x.StartsWith("music."))>1)
   throw new InvalidDataException("请把 theme.json 和素材直接放到 ZIP 根目录，封面只能选一种。");
  Directory.CreateDirectory(temp);
  long left=1024L*1024*1024;
  foreach(var e in zip.Entries){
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
  var role=current??new CompanionSkin();
  if(names.Contains("pet.png")||names.Contains("pet.lumipet")){
   role=ReadRole(Pick(names.Contains("pet.png")?"pet.png":"pet.lumipet")) with{Name=Text("name",16),Lines=Text("lines",4000)};
  }
  return role with{Brand=Text("brand",24),Title=Text("title",24),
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
 bool CanContinueThemeImport=>IsLoaded&&editing!=null&&!OtherTaskRunning;
 async void ImportTheme(){
  if(Moving)return;
  var dialog=new Microsoft.Win32.OpenFileDialog{Title="整套换肤",Filter="主题包|*.lumiskin;*.zip"};
  if(dialog.ShowDialog(this)!=true)return;
  var temp=Path.Combine(Path.GetTempPath(),"LumiTheme-"+Guid.NewGuid().ToString("N"));
  themeCache.Add(temp);var file=dialog.FileName;
  ClosePetStage();savingSkin=true;sheet.IsEnabled=false;sourceNote.Text="正在检查主题素材…";
  try{
   if(await Task.Run(()=>KiyohimeRuntime.IsBundle(file))){
    if(!CanContinueThemeImport)return;
    if(W.MessageBox.Show("清姬主题专属定制 · 包含昼夜壁纸、折扇、语音与互动桌宠。应用后管家将自动重启，当前未保存的预览会关闭。可随时切回原主题。","清姬 · 浮光海风",W.MessageBoxButton.OKCancel)!=W.MessageBoxResult.OK)return;
    sourceNote.Text="正在校验并安装清姬专属资源…";
    await Task.Run(()=>KiyohimeRuntime.Install(file));
    if(IsLoaded&&editing!=null)KiyohimeRuntime.Activate();
    return;
   }
   var current=editing.Current;
   var role=await Task.Run(()=>ReadTheme(file,temp,current));
   if(!IsLoaded||editing==null)return;
   sheet.IsEnabled=true;
   if(role.Avatar==current.Avatar){editing.People[editing.Index]=role;LoadFields();}
   else AddRole(role);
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
 static void WriteLook(CompanionSkin look,string output){
   var t=look.Theme??new ThemeStyle();
   if(!t.Valid()||string.IsNullOrWhiteSpace(look.Title)||string.IsNullOrWhiteSpace(look.Brand))throw new InvalidDataException("请先填写界面名称。");
   string tmp=output+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    using(var zip=ZipFile.Open(tmp,ZipArchiveMode.Create)){
     using(var stream=zip.CreateEntry("theme.json").Open())
      JsonSerializer.Serialize(stream,new{version=1,brand=look.Brand,title=look.Title,accent=t.Accent,orbitSpeed=t.OrbitSpeed,veil=t.Veil,chatPanel=t.Tint,chatText=t.Ink,chatFont=t.Font,chatSize=t.Size,chatRadius=t.Round,chatOpacity=t.Glass,chatMotion=t.Motion},new JsonSerializerOptions{WriteIndented=true,Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping});
     long total=32768;
     void Media(string slot,string path){
       if(path=="")return;
       string name=slot+Path.GetExtension(path).ToLowerInvariant();
       long length=new FileInfo(path).Length;
       if(!slots.Contains(name)||length<=0||length>(name.EndsWith(".png")?32L<<20:768L<<20)||(total+=length)>1L<<30)throw new InvalidDataException("请检查素材大小和格式 "+name);
       zip.CreateEntryFromFile(path,name,CompressionLevel.NoCompression);
     }
     Media("cover",look.Background);Media("music",look.Music);Media("menu",t.Menu);Media("work",t.Work);Media("detail",t.Detail);Media("chat",t.Chat);
    }
    File.Move(tmp,output,true);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 async void ExportTheme(){
   var look=editing.Current;
   var dialog=new Microsoft.Win32.SaveFileDialog{Title="导出独立主题包",Filter="主题 ZIP|*.zip",FileName=new string(look.Title.Where(c=>!Path.GetInvalidFileNameChars().Contains(c)).ToArray())+"_主题",DefaultExt=".zip"};
   if(dialog.ShowDialog(this)!=true)return;
   string path=dialog.FileName;
   if(!SkinBook.Local(path,".zip")||path.StartsWith(skinFolder+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||editing.People.Any(p=>string.Equals(p.Avatar,path,StringComparison.OrdinalIgnoreCase))){W.MessageBox.Show(this,"请另选本机路径，避免覆盖桌宠或素材库。");return;}
   savingSkin=true;sheet.IsEnabled=false;sourceNote.Text="正在打包主题…";
   try{await Task.Run(()=>WriteLook(look,path));W.MessageBox.Show(this,"主题已导出到 "+path,"导出完成");}
   catch(Exception ex){W.MessageBox.Show(this,ex.Message,"导出失败");}
   finally{savingSkin=false;sheet.IsEnabled=true;UpdateSourceState();}
 }
}
