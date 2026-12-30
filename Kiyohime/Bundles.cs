using System.IO.Compression;
using System.Text.Json;
using U=System.Windows.Controls;
using W=System.Windows;
sealed partial class Nest{
 readonly U.TextBlock themeName=new(){VerticalAlignment=W.VerticalAlignment.Center,FontSize=17,Foreground=Brush(Sand),TextTrimming=W.TextTrimming.CharacterEllipsis};
 void ChangeTheme(int step){
   editing.ThemeIndex=(editing.ThemeIndex+editing.Themes.Count+step)%editing.Themes.Count;
   LoadFields();
 }
 static void WriteLook(VisualTheme look,string output){
   var t=look.Theme??new ThemeStyle();var s=look.Scenes??new SceneSet();if(!s.Valid())throw new InvalidDataException("请检查昼夜壁纸配置。");
   if(!t.Valid()||string.IsNullOrWhiteSpace(look.Title)||string.IsNullOrWhiteSpace(look.Brand))throw new InvalidDataException("请先填写界面名称。");
   string tmp=output+"."+Guid.NewGuid().ToString("N")+".tmp";
   try{
    using(var zip=ZipFile.Open(tmp,ZipArchiveMode.Create)){
     using(var stream=zip.CreateEntry("theme.json").Open())
      JsonSerializer.Serialize(stream,new{version=1,sceneMode=s.Mode,nightFx=s.NightFx,dawnTide=s.Dawn,dayLoop=s.DayLoop,nightLoop=s.NightLoop,brand=look.Brand,title=look.Title,accent=t.Accent,orbitSpeed=t.OrbitSpeed,veil=t.Veil,chatPanel=t.Tint,chatText=t.Ink,chatFont=t.Font,chatSize=t.Size,chatRadius=t.Round,chatOpacity=t.Glass,chatMotion=t.Motion,seaScript=t.SeaScript==""&&t.Accent=="#FFDA94"&&t.OrbitSpeed==0?defaultSeaLines.Value:t.SeaScript},new JsonSerializerOptions{WriteIndented=true,Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping});
     long total=32768;
     void Media(string slot,string path){
       if(path=="")return;
       string name=slot+Path.GetExtension(path).ToLowerInvariant();
       long length=new FileInfo(path).Length;
       if(!slots.Contains(name)||length<=0||length>(name.EndsWith(".png")?32L<<20:768L<<20)||(total+=length)>3L<<30)throw new InvalidDataException("请检查素材大小和格式 "+name);
       zip.CreateEntryFromFile(path,name,CompressionLevel.NoCompression);
     }
     Media("cover",look.Background);Media("night",s.Night);Media("night-music",s.NightMusic);Media("day-menu",s.DayFilm);Media("night-menu",s.NightFilm);Media("music",look.Music);Media("menu",t.Menu);Media("work",t.Work);Media("detail",t.Detail);Media("chat",t.Chat);
    }
    File.Move(tmp,output,true);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
 async void ExportTheme(){
   var look=editing.Look;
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
