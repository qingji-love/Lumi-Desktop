using U=System.Windows.Controls;
using W=System.Windows;
sealed record SceneSet {
 public string Mode{get;init;}="auto";
 public string Night{get;init;}="";
 public string NightMusic{get;init;}="";
 public string DayFilm{get;init;}="";
 public string NightFilm{get;init;}="";
 public double DayLoop{get;init;}
 public double NightLoop{get;init;}
 public bool NightFx{get;init;}
 public bool Dawn{get;init;}
 public bool Valid()=>Mode is "auto" or "day" or "night" && (Night==""||SkinBook.Local(Night,SkinBook.Pictures)) &&
  (NightMusic==""||SkinBook.Local(NightMusic,SkinBook.Audio)) &&
  (Night!=""||NightFilm==""&&NightMusic==""&&Mode!="night") &&
  Clip(DayFilm,DayLoop)&&Clip(NightFilm,NightLoop);
 static bool Clip(string path,double start)=>path==""?start==0:SkinBook.Local(path,".mp4")&&start>=0&&start<=120;
 public static SceneSet BuiltIn()=>new(){Dawn=true,NightFx=true,Night=Path.Combine(KiyohimeRuntime.Root,"Sea","night.mp4"),NightMusic=Path.Combine(KiyohimeRuntime.Root,"Sea","night.m4a"),NightFilm=Path.Combine(KiyohimeRuntime.Root,"Sea","menu23.mp4"),NightLoop=121d/24};
 public static VisualTheme Upgrade(VisualTheme t){
   if(t.Scenes is {} saved){
     var stock=BuiltIn();
     return saved.Night==stock.Night&&saved.NightFilm==stock.NightFilm ? t with{Scenes=saved with{NightFx=true}} : t;
   }
   var file=t.Background;
   if(t.Theme?.Accent=="#FFDA94"&&t.Theme.OrbitSpeed==0&&Path.GetFileName(file)=="cover.mp4"&&
     string.Equals(Path.GetFileName(Path.GetDirectoryName(file)),"Sea",StringComparison.OrdinalIgnoreCase)&&File.Exists(SkinBook.DefaultSea().Background))
     return t with{Background=SkinBook.DefaultSea().Background,Scenes=BuiltIn()};
   return t with{Scenes=new()};
 }
}
sealed partial class Nest {
 SceneSet Scenes=>appearance.Scenes??new();
 bool DawnPass=>Sea&&!nightSea&&Scenes.Dawn&&Scenes.DayFilm=="";
 string FilmPath=>nightSea?Scenes.NightFilm:Scenes.DayFilm;
 bool HasFilm=>Sea&&FilmPath!=""&&File.Exists(FilmPath);
 string ActiveWallpaper=>nightSea?Scenes.Night:appearance.Background;
 string ActiveMusic=>appearance.Music!=""?appearance.Music:nightSea&&File.Exists(Scenes.NightMusic)?Scenes.NightMusic:"";
 U.Button autoSun,flipSun,clearNight;
 U.TextBlock sunNote,nightFile;
 void BuildCycle(U.StackPanel form){
   var panel=Put(form,new U.StackPanel(),0,1,0,8);
   var row=Put(panel,Line());
   autoSun=Put(row,KeyButton("按本地时间在日夜之间切换",Type("",14),()=>SwitchTime(true),163,36));
   flipSun=Put(row,KeyButton("手动切换并锁定时段",Type("",14),()=>SwitchTime(false),157,36),8);
   sunNote=Put(panel,Type("",12,Dim),1,6);
   sunNote.TextWrapping=W.TextWrapping.Wrap;
   var quick=Put(panel,Line(),0,7,0,8);
   Put(quick,KeyButton("选择一份图片或视频，同时替换日夜壁纸与过场",Type("单壁纸",13,Sand,true),()=>{var f=PickAsset("全天壁纸",SkinBook.Pictures);if(f!=null)SetSingle(f);},88,30)).Background=Brush("#66467690");
   Put(quick,Type("全天共用，同步替换转场",12,Dim),10);
   }
 void BuildNightRow(U.StackPanel panel){
   var night=Put(panel,new U.DockPanel(),0,0,0,5);
   Put(night,Ico("Image",17),1,0,9);Put(night,Type("夜间壁纸",13,Ice,true),0,0,8);
   clearNight=Put(night,Symbol("移除夜景，全天共用日间壁纸","X",()=>SetNight(""),27));U.DockPanel.SetDock(clearNight,U.Dock.Right);
   var pick=Put(night,KeyButton("选择夜间图片或视频",Type("导入",13,Ice),()=>{var f=PickAsset("夜间壁纸",SkinBook.Pictures);if(f!=null)SetNight(f);},51,30),4,0,2);
   pick.Background=Brush("#33557CC0");U.DockPanel.SetDock(pick,U.Dock.Right);
   nightFile=Put(night,Type("",13,White));nightFile.TextTrimming=W.TextTrimming.CharacterEllipsis;
 }
 void SwitchTime(bool automatic){
   var s=editing.Look.Scenes??new SceneSet();
   if(s.Night=="")return;
   string mode=automatic?(s.Mode=="auto"?(nightSea?"night":"day"):"auto"):(nightSea?"day":"night");
   editing.Look=editing.Look with{Scenes=s with{Mode=mode}};LoadFields();
 }
 void SetSingle(string file){
   editing.Look=editing.Look with{Background=file,Scenes=new SceneSet{Mode="day"}};
   LoadFields();
 }
 void SetNight(string file){
   var s=editing.Look.Scenes??new SceneSet();
   editing.Look=editing.Look with{Scenes=s with{Night=file,NightFx=false,NightMusic="",NightFilm="",NightLoop=0,Mode=file==""?"day":"auto"}};
   LoadFields();
 }
 void RefreshCycle(){
   var s=Scenes;bool dual=s.Night!="",auto=dual&&s.Mode=="auto";
   autoSun.IsEnabled=flipSun.IsEnabled=dual;clearNight.IsEnabled=dual;
   autoSun.Content=Type("自动切换夜晚  "+(auto?"开":"关"),14,auto?Sand:White,true);
   autoSun.Background=Brush(auto?"#A7376780":"#63365A76");
   flipSun.Content=Type(nightSea?"切换到白天":"切换到夜晚",14,White);
   flipSun.Background=Brush("#70365A76");
   autoSun.Opacity=flipSun.Opacity=dual?1:.55;
   sunNote.Text=!dual?"单壁纸模式 · 导入夜间壁纸后可切换时段":(nightSea?"当前夜晚":"当前白天")+(auto?"  ·  06:00 日间    18:00 夜间":"  ·  手动固定，开启自动后恢复按时切换");
   nightFile.Text=dual?SkinBook.Label(s.Night):"沿用日间壁纸";nightFile.ToolTip=s.Night;
   if(ActiveMusic!="")musicLabel.Text=SkinBook.Label(ActiveMusic);
   else musicLabel.Text=ActiveWallpaper==""||SkinBook.Local(ActiveWallpaper,".mp4;.wmv")?"使用视频原声":"未选择";
   musicLabel.ToolTip=musicLabel.Text;
 }
}
