using C=System.Windows.Controls;
using W=System.Windows;
using static Easy;

sealed class JournalView:C.StackPanel {
 readonly C.StackPanel lines=new();
 readonly C.TextBlock note=Text("",13,false,"#BCCDE6");
 readonly C.ComboBox filter=new(){ItemsSource=new[]{"全部记录","最近开机","系统异常","本地维护"},SelectedIndex=0,Width=150,Padding=new(10,6,10,6)};
 readonly C.Button copy;
 string shown="";
 MachineCheck snapshot;
 bool loading;
 public JournalView(){
  
  Width=786;filter.VerticalAlignment=W.VerticalAlignment.Center;var top=Row();Children.Add(top);
  var title=Text("系统日志",24,true);Easy.Banner(top,title);title.Width=397;top.Children.Add(title);
  top.Children.Add(filter);filter.Margin=new(0,0,12,0);
  top.Children.Add(copy=Button("复制当前记录",()=>{
   if(shown.Length==0)return;
   try{W.Clipboard.SetText(shown);note.Text="已复制当前筛选下的全部记录。";}
   catch(System.Runtime.InteropServices.ExternalException){note.Text="剪贴板正在使用，请稍后重试。";}
  }));
  top.Children.Add(Button("刷新",()=>Show(null)));
  note.Margin=new(0,14,0,18);Children.Add(note);
  Children.Add(new C.ScrollViewer{Content=lines,MaxHeight=410,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto});
  filter.SelectionChanged+=(_,_)=>Render();
 }
 public async void Show(MachineCheck data){
  if(loading)return;
  snapshot=data;
  if(snapshot==null){
   loading=true;Render();
   try{snapshot=await Wellness.Read();}catch{snapshot=null;}finally{loading=false;}
  }
  Render();
 }
 void Render(){
  Easy.Reveal(lines);lines.Children.Clear();var output=new List<string>();
  void Section(int index,string name,IEnumerable<string> items,string empty){
   if(filter.SelectedIndex!=0&&filter.SelectedIndex!=index)return;
   var entries=items.ToArray();
   var header=Text(name+"   ·   "+entries.Length,16,true,"#A8D4FF");
   header.Margin=new(0,8,0,10);lines.Children.Add(header);
   if(entries.Length>0)output.Add(name);
   foreach(var value in entries.DefaultIfEmpty(empty)){
    var label=Text(value,14);label.TextWrapping=W.TextWrapping.Wrap;
    lines.Children.Add(Card(label));if(entries.Length>0)output.Add(value);
   }
  }
  Section(1,"最近开机",(snapshot?.Boots??[]).Select(b=>$"{b.When}       启动 {b.Seconds:0.#} 秒       启动应用 {b.Apps} 个"),loading?"正在读取…":"未获取到开机记录。");
  Section(2,"近 30 天系统异常",(snapshot?.Events??[]).Select(e=>$"{e.When}       事件 {e.Id}       {(e.Id==41?"非正常重启":e.Id==6008?"意外关机":"系统崩溃报告")}"),loading?"正在读取…":snapshot?.Available==true?"没有匹配的异常事件。":"系统事件不可用。");
  Section(3,"本地维护",Maintenance.Recent(),"暂无维护记录。");
  shown=string.Join(Environment.NewLine,output);copy.IsEnabled=!loading&&shown.Length>0;
  note.Text=loading?"正在读取本机记录…":"同一次异常可能产生多个事件。复制前请核对所选范围。";
  if(lines.Parent is C.ScrollViewer viewer)viewer.ScrollToTop();
 }
}
