using U=System.Windows.Controls;
using W=System.Windows;
using M=System.Windows.Media;
sealed partial class Nest {
 bool nightSea;
 U.TextBlock fanHeading;
 string SeaTitle=>nightSea&&Scenes.NightFilm!=""&&appearance.Title=="浮光海风"?"夜海花火":appearance.Title;
 static string SeaFile(string name)=>Path.Combine(KiyohimeRuntime.Root,"Sea",name);
 bool AtNight(){
   int h=DateTime.Now.Hour;
   if(Environment.GetCommandLineArgs().Contains("--sea-check")&&int.TryParse(Environment.GetEnvironmentVariable("SEA_HOUR"),out var test))h=test;
   return File.Exists(Scenes.Night)&&(Scenes.Mode=="night"||Scenes.Mode=="auto"&&(h>=18||h<6));
 }
 readonly W.Threading.DispatcherTimer seaClock=new(){Interval=TimeSpan.FromSeconds(15)};
 void WatchSky(){
   seaClock.Tick+=(_,_)=>CheckSky();Activated+=(_,_)=>CheckSky();
   StateChanged+=(_,_)=>{CheckSky();if(bloom!=null){if(WindowState==W.WindowState.Minimized)bloom.Pause();else bloom.Play();}};
   Closed+=(_,_)=>{seaClock.Stop();EndBloom();};seaClock.Start();
 }
 void CheckSky(){
     if(!IsLoaded||appearance==null||tiding||wardrobe.IsVisible)return;
     if(AtNight()!=nightSea){
       
       double position=sky.Fraction;ApplyAppearance(appearance,true);if(position>0&&string.IsNullOrEmpty(appearance.Music))sky.Seek(position);
       if(marineDesk)SetSeaZoom(nightSea?1.86:1.61);
       if(sectorOpen||shore==Shore.Near){SetNearZoom(DawnPass?1.485:1);if(HasFilm&&AnimateShell)StartMenuFilm(true);}
     }
   }

 void ChangeSky(){
   if(bloom!=null&&(!HasFilm||bloom.Source?.LocalPath!=FilmPath||wardrobe.IsVisible&&depth==2))EndBloom();
   if(inMarine&&depth==2)SetSeaZoom(1);
   sky.SetSources(ActiveWallpaper,ActiveMusic);
   SyncFireworks();
 }
 U.MediaElement bloom;
 void DropBloom(U.MediaElement p){
   if(p==null)return;
   p.Close();sky.Children.Remove(p);
 }
 void SyncFireworks()=>sky.SetEffects(nightSea&&Scenes.NightFx,bloom);
 void EndBloom(){var p=bloom;bloom=null;DropBloom(p);SyncFireworks();}

 TimeSpan MenuStart=>TimeSpan.FromSeconds(nightSea?Scenes.NightLoop:Scenes.DayLoop);
 int menuLoops;
 U.MediaElement StartMenuFilm(bool nearOnly){
   EndBloom();
   var p=new U.MediaElement{LoadedBehavior=U.MediaState.Manual,UnloadedBehavior=U.MediaState.Close,
      IsMuted=true,Opacity=0,Stretch=M.Stretch.UniformToFill,IsHitTestVisible=false};
   bloom=p;sky.Children.Add(p);SyncFireworks();
   p.MediaFailed+=(_,_)=>{if(bloom==p)EndBloom();};
   p.MediaOpened+=(_,_)=>{if(bloom!=p)return;if(p.NaturalDuration.HasTimeSpan&&MenuStart>=p.NaturalDuration.TimeSpan){EndBloom();return;}if(nearOnly){p.Position=MenuStart;p.Opacity=1;}};
   p.MediaEnded+=(_,_)=>{
     if(p!=bloom)return;
     ++menuLoops;p.Position=MenuStart;p.Play();
   };
   p.Source=new Uri(FilmPath);p.Play();
   return p;
 }
 async Task NightPass(bool reverse,int version){
   SetNearZoom(1);
   if(reverse){
     var old=bloom;if(old==null)return;
     var alpha=old.Opacity;
     for(double start=NowSea;version==tideVersion&&old==bloom;){
       double u=(NowSea-start)/.42;
       old.Opacity=alpha*(1-EaseSea(u));
       if(u>=1){EndBloom();break;}
       await Task.Delay(15);
     }
     return;
   }
   if(!HasFilm){await Task.Delay(225);return;}
   var p=StartMenuFilm(false);
   double ts=NowSea;
   while(IsLoaded&&version==tideVersion&&bloom==p){
     var pos=p.Position;
     if(WindowState==W.WindowState.Minimized)ts=NowSea;
     if(pos.TotalSeconds>0)p.Opacity=EaseSea(pos.TotalSeconds/.16);
     if(pos.TotalSeconds>0&&pos>=MenuStart){p.Opacity=1;break;}
     if(NowSea-ts>MenuStart.TotalSeconds+8){EndBloom();break;}
     await Task.Delay(16);
   }
 }
 async void FoldToNear(){
   shore=Shore.Near;nearHit.Visibility=W.Visibility.Visible;
   while(IsLoaded&&shore==Shore.Near&&NowSea-foldAt<.54){TickFan(0);await Task.Delay(16);}
 }
}
