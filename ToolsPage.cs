using W=System.Windows;
using C=System.Windows.Controls;
using M=System.Windows.Media;
using System.Diagnostics;
using Microsoft.Win32;
using System.Runtime.InteropServices;
sealed partial class ToolsPage:C.UserControl{
 readonly C.StackPanel root=new(),buttons=new(){Orientation=C.Orientation.Horizontal};
 readonly C.ListBox list=new(){Height=360,FontSize=14,BorderThickness=new W.Thickness(0),Padding=new W.Thickness(9)};
 readonly C.TextBlock status=new(){TextWrapping=W.TextWrapping.Wrap,Margin=new W.Thickness(0,14,0,0)};

 int page;
 int revision;
 string file;
 record Item(string Text,object Data){public override string ToString()=>Text;}
 public ToolsPage(){
  Setup();
  Loaded+=(_,_)=>Go(page);
 }
 C.Button Button(C.StackPanel panel,string text,Action click){
  var b=new C.Button{Content=text,Margin=new W.Thickness(0,0,9,0),Padding=new W.Thickness(14,9,14,9)};
  b.Click+=(_,_)=>{try{click();}catch(Exception e){status.Text=e.Message;}};panel.Children.Add(b);return b;
 }
 void Add(string text,object data=null)=>list.Items.Add(new Item(text,data));
 T Pick<T>()=>list.SelectedItem is Item{Data:T value}?value:throw new IOException("请先选择一项。");
 bool Ask(string text)=>W.MessageBox.Show(W.Window.GetWindow(this),text,"请确认操作",W.MessageBoxButton.YesNo,W.MessageBoxImage.Warning,W.MessageBoxResult.No)==W.MessageBoxResult.Yes;
 void ActionButton(string text,Action act)=>Button(buttons,text,act);
 public void OpenPage(int index){
  if(IsLoaded)Go(index);
  else page=index;
 }
 public void Go(int index){
  revision++;page=index;ResetView();buttons.Children.Clear();list.Items.Clear();status.Text="";
  ActionButton("刷新",()=>Go(page));
  switch(index){
   case 0:Startup();break;
   case 1:Popups();break;
   case 2:Files();break;
  }
  PaintView();
 }
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run",Saved=@"Software\LumiPet\DisabledRun";
 record StartupItem(string Name,string Command,bool Saved,RegistryValueKind Kind);
 void Startup(){
  foreach(var entry in new[]{(Registry.CurrentUser,RunKey,"当前用户"),(Registry.LocalMachine,RunKey,"系统"),(Registry.CurrentUser,Saved,"已暂停")}){
   using var k=entry.Item1.OpenSubKey(entry.Item2);if(k==null)continue;
   foreach(var name in k.GetValueNames()){
    if(entry.Item1==Registry.CurrentUser&&name==LoginLaunch.Name)continue;
    if(name==""||k.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames) is not string cmd)continue;
    Add($"【{entry.Item3}】  {name}\n    {cmd}\n",entry.Item3=="系统"?null:new StartupItem(name,cmd,entry.Item2==Saved,k.GetValueKind(name)));
   }
  }
  ActionButton("暂停 / 恢复选中项",()=>{
   var v=Pick<StartupItem>();
   if(!Ask((v.Saved?"恢复下次登录时的启动项？":"暂停该启动项？")+"\n"+v.Name+"\n"+v.Command))return;
   using var from=Registry.CurrentUser.OpenSubKey(v.Saved?Saved:RunKey,true);
   using var to=Registry.CurrentUser.CreateSubKey(v.Saved?RunKey:Saved);
   if(from?.GetValue(v.Name,null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string!=v.Command||to.GetValueNames().Contains(v.Name,StringComparer.OrdinalIgnoreCase))throw new IOException("条目已变化或同名，请刷新。");
   to.SetValue(v.Name,v.Command,v.Kind);to.Flush();from.DeleteValue(v.Name);Maintenance.Log(v.Saved?"恢复启动项":"暂停启动项");Go(0);
  });
  ActionButton("系统启动应用",()=>Process.Start(new ProcessStartInfo("ms-settings:startupapps"){UseShellExecute=true}));
 }
 void Popups(){
  var found=PopupWatch.Visible();
  foreach(var rule in PopupWatch.Rules)Add("【已拦截】 "+rule.Title+"\n"+rule.Path,rule);
  foreach(var win in found)if(!PopupWatch.Rules.Contains(win))Add(win.Title+"\n"+win.Path,win);
  ActionButton("拦截 / 恢复",()=>ChangeRule(Pick<AdRule>()));
  ActionButton("停止全部",()=>{PopupWatch.Clear();Go(1);});
 }
 void ChangeRule(AdRule rule){
  if(PopupWatch.Rules.Contains(rule))PopupWatch.Remove(rule);
  else if(Ask($"确认这是广告弹窗？将最小化与下列程序、标题、窗口类及尺寸匹配的小窗。\n{rule.Title}\n{rule.Path}\n{rule.Class}    {rule.Width} × {rule.Height}\n不会结束程序。可取消规则恢复窗口。")){
   PopupWatch.Rules.Add(rule);PopupWatch.Visible(true);
  }
  Go(1);
 }
 async void Locate(){
  int rev=revision;
  for(int i=4;i>0;i--){
   status.Text=$"将鼠标移到广告小窗上，无需点击。{i} 秒后识别，切换工具可取消。";
   await Task.Delay(1000);if(rev!=revision||!IsVisible)return;
  }
  try{
   var rule=PopupWatch.UnderCursor();
   if(rule==null)status.Text="未匹配到可处理的独立小窗。系统窗口、常规主窗口和对话框已排除。";
   else ChangeRule(rule);
  }catch{status.Text="无法定位窗口，请重试。";}
 }
 FileSet selection;
 bool scanning;
 void Files(){
  selection=null;scanning=false;
  ActionButton("选择文件",()=>{
   var picker=new Microsoft.Win32.OpenFileDialog{CheckFileExists=true};
   if(picker.ShowDialog()==true){file=picker.FileName;Go(2);}
  });
  ActionButton("解除占用",()=>Release(Pick<TaskLoad>()));
  ActionButton("结束占用进程…",async ()=>{
   var set=selection;
   try{
    var t=Pick<TaskLoad>();if(set==null)return;
    if(await Task.Run(()=>FileCare.Owners(set.Files).Any(o=>o.Id==t.Id&&o.Birth==t.Birth))&&set==selection)SafeTask.Stop(W.Window.GetWindow(this),t);
    if(selection==set)Go(2);
   }catch(Exception ex){status.Text=ex.Message;}
  });
  ActionButton("粉碎…",async ()=>{
   var set=selection;if(set==null)return;
   try{
    IsEnabled=false;buttons.IsEnabled=false;status.Text="正在锁定并核对目标…";
    bool erased=await Task.Run(()=>FileCare.Destroy(set,msg=>Dispatcher.Invoke(()=>IsVisible&&Ask(msg))));
    if(erased){file=null;Go(2);status.Text="已完成删除。";}else status.Text="已取消，未删除。";
   }catch(Exception ex){status.Text=ex.Message;}finally{IsEnabled=true;buttons.IsEnabled=true;}
  });
  ActionButton("选择文件夹",()=>{
   var picker=new Microsoft.Win32.OpenFolderDialog();
   if(picker.ShowDialog()==true){file=picker.FolderName;Go(2);}
  });
  if(file!=null)LoadLocks(file,revision);
 }
 async void LoadLocks(string path,int ticket){
  scanning=true;
  try{
   var set=await Task.Run(()=>FileCare.Scan(path));
   if(ticket!=revision)return;
   var owners=await Task.Run(()=>FileCare.Owners(set.Files));
   if(ticket!=revision)return;
   selection=set;
   foreach(var t in owners)Add(t.Name+"    PID "+t.Id,t);
   status.Text=owners.Length==0?"未检测到文件占用。仅锁定目录本身的句柄可能无法识别。":"解除占用将请求应用正常关闭，请先保存工作。";
  }catch(Exception ex){if(ticket==revision)status.Text=ex.Message;}
  finally{if(ticket==revision){scanning=false;PaintView();}}
 }
 async void Release(TaskLoad t){
  var set=selection;if(set==null)return;
  try{
   if(!await Task.Run(()=>FileCare.Owners(set.Files).Any(o=>o.Id==t.Id&&o.Birth==t.Birth))){if(set==selection)Go(2);return;}
   if(set!=selection||!IsVisible)return;
   using var p=SafeTask.Check(t.Id,t.Birth);
   if(!Ask($"请求正常关闭 {p.ProcessName}（PID {t.Id}）以解除占用？请保存工作。不会粉碎文件或强制结束进程。"))return;
   if(!p.CloseMainWindow()){status.Text="程序没有可正常关闭的主窗口，请手动释放文件。";return;}
   status.Text="已请求正常关闭，正在复查占用…";await Task.Delay(1600);if(selection==set)Go(2);
  }catch(Exception ex){status.Text=ex.Message;}
 }
}

