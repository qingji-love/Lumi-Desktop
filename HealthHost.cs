sealed partial class Pet{

 bool stopping,healthVerified;
 string logState="等待采样";
 DateTimeOffset loggedAt=DateTimeOffset.MinValue;
 async Task Collect(){
  using var sampler=new Sampler();var journal=new Journal(Journal.Folder);
  Nest OverviewWindow()=>nest?.WantsOverview==true?nest:null;
  Health ActiveView()=>nest is {IsVisible:true} && nest.WindowState!=System.Windows.WindowState.Minimized?nest.ActiveHealth:null;
  while(!stopping){
   var view=ActiveView();
   bool processes=view?.Metrics?.IsVisible==true;
   var home=OverviewWindow();
   try{
    if(view!=null||home!=null||options.Logging){
     if(view!=null)_=view.Inventory.Get();
     var row=await Task.Run(()=>sampler.Poll(view!=null,home!=null,processes));
     if(stopping)return;
     if(options.Logging&&row.Cpu!=null&&(row.Time-loggedAt).TotalSeconds>=300){
      loggedAt=row.Time;
      try{await Task.Run(()=>journal.Append(row,options.Logging));logState="已记录 "+row.Time.ToString("HH:mm");}
      catch(Exception){logState="写入失败，请检查权限或容量";}
     }
     if(home!=null&&home==OverviewWindow())home.Overview(row);
     if(view!=null&&view==ActiveView()&&processes==(view.Metrics?.IsVisible==true)){
      view.Display(row,logState);
      if(verify&&!healthVerified&&row.Cpu!=null&&row.Tasks.Any(p=>p.Cpu!=null)){
       File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"monitor.txt"),$"UI updated, drives={row.Drives.Length}, processes={row.Tasks.Length}, log={logState}");
       healthVerified=true;
      }
     }
    }else sampler.EndOverview();
   }catch(Exception){
    if(home!=null&&home==OverviewWindow())home.Overview(null);
    if(view!=null&&view==ActiveView())view.Error();
   }
   for(int i=0;i<(view!=null||home!=null||loggedAt==DateTimeOffset.MinValue?2:30)&&view==ActiveView()&&
    processes==(view?.Metrics?.IsVisible==true)&&home==OverviewWindow()&&!stopping;i++)await Task.Delay(1000);
  }
 }
}


