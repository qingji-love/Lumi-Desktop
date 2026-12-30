using W=System.Windows;
using U=System.Windows.Controls;
using B=System.Windows.Media.Imaging;
using M=System.Windows.Media;
sealed partial class Market {internal void LayoutFixture(){offers=[new Offer("测试软件","Test.Layout","1.1","1.2")];}}
sealed partial class Nest {
 internal async Task CheckPages(){
  market.LayoutFixture();HardwareCacheCheck.UseSample(health,hardware);
  sky.RestorePlayback(true,true);sky.SetActive(true);
  string path=Environment.GetEnvironmentVariable("SEA_QA")??"qa";Directory.CreateDirectory(path);
  foreach(var width in new[]{1600,960,1280}){
    Width=width;Height=width==1600?900:width==1280?752:582;
    foreach(var id in new[]{"health","hardware","well","journal","procs","files","repeat","cache","wechat","move","vault","tools","popup","unlock","guard","guard-settings","clean","netperm","inbox","aid","repair","drivers","market","updates","uninstall","general","actions","model"}){
      if(path=="details" && id is not ("health" or "hardware" or "well" or "journal" or "aid" or "repair"))continue;
      File.WriteAllText("progress.txt",width+" "+id);
      Navigate(id);
      if(id=="procs")processes.Draw();
      if(id=="health"){using var sampler=new Sampler();health.Display(HardwareCacheCheck.Sample(await Task.Run(()=>sampler.Poll(true,false,false))),"");}
      await Task.Delay(id=="well"?650:395);frame.UpdateLayout();
      if(current!=id||!marineDesk)throw new Exception("route "+id+" "+current);
      void Audit(W.DependencyObject element){
       if(element is W.UIElement u&&!u.IsVisible)return;
       if(element is U.Button btn&&btn.ActualWidth>0){
        var pt=btn.TranslatePoint(new W.Point(),root);
        if(pt.X+btn.ActualWidth>root.ActualWidth+2||pt.X< -2)File.AppendAllText(Path.Combine(path,"overflow.txt"),width+" "+id+" "+btn.Content?.ToString()?.Split(" ").FirstOrDefault()?.Length+" "+pt.X+" "+btn.ActualWidth+"\n");
       }
       for(int i=0;i<M.VisualTreeHelper.GetChildrenCount(element);i++)Audit(M.VisualTreeHelper.GetChild(element,i));
      }
      Audit(root);
      if(id=="clean"&&width==1280){var alerts=ProtectionInbox.RecordsWindow();alerts.ShowActivated=false;alerts.ShowInTaskbar=false;alerts.WindowStartupLocation=W.WindowStartupLocation.Manual;alerts.Left=-4000;alerts.Show();await Task.Delay(180);alerts.UpdateLayout();var bmp=new B.RenderTargetBitmap(710,534,96,96,M.PixelFormats.Pbgra32);bmp.Render((W.Media.Visual)alerts.Content);var encoder=new B.PngBitmapEncoder();encoder.Frames.Add(B.BitmapFrame.Create(bmp));using var output=File.Create(Path.Combine(path,"alerts.png"));encoder.Save(output);alerts.Close();}
      var bitmap=new B.RenderTargetBitmap((int)frame.ActualWidth,(int)frame.ActualHeight,96,96,M.PixelFormats.Pbgra32);bitmap.Render(frame);
      var enc=new B.PngBitmapEncoder();enc.Frames.Add(B.BitmapFrame.Create(bitmap));using var stream=File.Create(Path.Combine(path,width+"-"+id+".png"));enc.Save(stream);
    }
  }
 }
}
