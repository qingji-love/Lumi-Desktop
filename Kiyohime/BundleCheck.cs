using B=System.Windows.Media.Imaging;
using System.IO.Compression;
sealed partial class Nest {
 internal async Task CheckBundles(){
   Directory.CreateDirectory("Themes");
   string theme=Path.GetFullPath("Themes/浮光海风_主题.zip"),pet=Path.GetFullPath("Themes/小龙娘_桌宠.zip");
   void Check(bool ok,string step){if(!ok)throw new Exception(step);File.AppendAllText("bundle-log.txt",step+Environment.NewLine);}
   File.WriteAllText("bundle-log.txt","");
   async Task Shot(string name){
    await Task.Delay(560);frame.UpdateLayout();
    var bitmap=new B.RenderTargetBitmap((int)frame.ActualWidth,(int)frame.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
    bitmap.Render(frame);var enc=new B.PngBitmapEncoder();enc.Frames.Add(B.BitmapFrame.Create(bitmap));
    using var stream=File.Create(name+".png");enc.Save(stream);
   }
   Width=1280;Height=752;sky.RestorePlayback(true,true);
   var original=savedSkins.Current;
   var initial=savedSkins.Look;
   var legacy=Path.Combine(skinFolder,"legacy");Directory.CreateDirectory(legacy);
   File.WriteAllText(Path.Combine(legacy,"appearance.json"),System.Text.Json.JsonSerializer.Serialize(new{People=new CompanionSkin[]{new(),CompanionSkin.Gemini(),original},Index=2,GeminiAdded=true}));
   var upgraded=SkinBook.Load(legacy);upgraded.Index=1;
   Check(upgraded.Current.Avatar==PetArchive.Gemini&&upgraded.Look==initial,"legacy migration");
   var template=Path.GetFullPath("Themes/逐帧桌宠_最小模板.zip");if(File.Exists(template))Check(ReadRole(template).Style=="frames","frame template");

   await Task.Run(()=>{WriteLook(initial,theme);PetArchive.Export(original,pet);});
   using(var package=ZipFile.OpenRead(theme))Check(!package.Entries.Any(e=>e.Name.StartsWith("pet.")),"independent zip");
   OpenWardrobe();await Task.Delay(nightSea?5750:2040);SettingsPage(2);await Shot("Look");
   Check(Scenes.Night!=""&&autoSun.IsEnabled,"dual available");
   bool startNight=nightSea;
   Check(nightSea==true||Environment.GetEnvironmentVariable("SEA_HOUR")!="23","night schedule");
   flipSun.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));Check(nightSea!=startNight&&Scenes.Mode!="auto","manual");
   var manual=editing.Look;
   var dir=Path.Combine(skinFolder,"manual");
   var testBook=new SkinBook{Themes=[manual]};
   testBook.Store(dir);Check(SkinBook.Load(dir).Look.Scenes.Mode==manual.Scenes.Mode,"manual persisted");
   autoSun.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));Check(nightSea==startNight&&Scenes.Mode=="auto","auto");
   SetSingle(SeaFile("night.jpg"));await Task.Delay(500);await Shot("Single");
   Check(!autoSun.IsEnabled&&!HasFilm&&!DawnPass&&sky.SourceError==""&&!sky.VideoReady,"single static");
   WriteLook(editing.Look,"single.zip");
   Check(ReadTheme(Path.GetFullPath("single.zip"),Path.Combine(skinFolder,"one")).Scenes.Night=="","single roundtrip");
   SetSingle(SeaFile("night.mp4"));await Task.Delay(1000);
   Check(!HasFilm&&!DawnPass&&sky.VideoReady&&sky.SourceError=="","single video");
   SetNight(SeaFile("still.jpg"));SwitchTime(false);
   Check(autoSun.IsEnabled&&Scenes.Mode!="auto","custom pair");
   editing.Look=initial;LoadFields();
   SettingsPage(3);await Shot("CurrentPet");ChangeRole(1);await Shot("Pet");Check(editing.Look==initial&&appearance.Avatar!=original.Avatar&&Sea,"same theme");
   var role=await Task.Run(()=>ReadRole(pet));AddRole(role);
   Check(editing.Look==initial&&appearance.Avatar==pet,"pet import");
   SettingsPage(2);ChangeTheme(1);Check(appearance.Avatar==pet&&editing.Look!=initial,"switch look");
   string cache=Path.Combine(skinFolder,"preview");themeCache.Add(cache);
   var loaded=await Task.Run(()=>ReadTheme(theme,cache));editing.AddTheme(VisualTheme.From(loaded));LoadFields();
   Check(appearance.Avatar==pet&&Sea&&appearance.Background==Path.Combine(cache,"cover.mp4"),"theme import");
   try{ReadTheme(pet,cache);throw new Exception("accepted pet as theme");}catch(InvalidDataException){}
   try{ReadRole(theme);throw new Exception("accepted theme as pet");}catch(InvalidDataException){}
   Check(true,"wrong packages rejected");
   await Task.Delay(1300);Check(sky.SourceError==""&&portrait.Source!=null,"preview source");
   await SaveWardrobe();
   var again=SkinBook.Load(skinFolder);Check(again.Index==3&&again.Themes.Count==3&&again.Current.Theme==loaded.Theme&&loaded.Theme==(initial.Theme with{SeaScript=defaultSeaLines.Value})&&File.Exists(again.Current.Background)&&File.Exists(again.Current.Avatar),"reload");
   Check(again.Look.Scenes.NightFx&&File.Exists(again.Look.Scenes.Night)&&File.Exists(again.Look.Scenes.NightFilm)&&File.Exists(again.Look.Scenes.NightMusic)&&again.Look.Scenes.NightLoop>5,"dual media stored");
   var look=again.Look;again.Index=0;Check(again.Look==look&&again.Current.Avatar=="","reload independence");
   await Task.Delay(1800);OpenWardrobe();await Task.Delay(nightSea?5750:1970);SettingsPage(2);ChangeTheme(1);CancelWardrobe();
   Check(appearance==again.Look.Apply(savedSkins.People[3]),"cancel");
 }
}
