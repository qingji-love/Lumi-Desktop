using W=System.Windows;
using C=System.Windows.Controls;
using M=System.Windows.Media;
sealed partial class Sweep{
 int tab;
 string lastPage="intro",summary="尚未扫描   ·   选择范围后开始检查";
 string[] targets=[];
 readonly SafeBox box=new();

 readonly C.TextBlock empty=new(){VerticalAlignment=W.VerticalAlignment.Center,HorizontalAlignment=W.HorizontalAlignment.Center,TextAlignment=W.TextAlignment.Center,LineHeight=29,FontSize=15,Foreground=B("#BCCDE6"),IsHitTestVisible=false};
 readonly C.ListBox hits=new(){Height=178,BorderThickness=new(0),Background=SectorArt.Ink("#08DEEDFF"),HorizontalContentAlignment=W.HorizontalAlignment.Stretch};
 readonly C.TextBlock info=new(){TextWrapping=W.TextWrapping.Wrap,FontSize=13,LineHeight=21};
 readonly C.StackPanel actions=new(){Orientation=C.Orientation.Horizontal};
 List<RiskHit> findings=[];
 readonly C.StackPanel report=new();
 C.Button Link(C.StackPanel parent,string text,Action click){
  var b=new C.Button{Content=text,Padding=new(12,7,12,7),Margin=new(0,0,6,0)};
  b.Click+=(_,_)=>click();parent.Children.Add(b);return b;
 }
 void InitSecurity(){
  var tabs=At<C.StackPanel>("tabs");
  var dock=(C.DockPanel)tabs.Parent;
  dock.Background=SectorArt.Header();dock.Height=58;
  tabs.Margin=new(12,10,0,10);Btn("vault").Margin=new(0,10,12,10);
  At<C.Border>("range").Margin=new(0,7,0,7);
  if(filing){
   Link(tabs,"‹  文件小助手",()=>ReturnToFiles?.Invoke());
   At<C.Border>("range").Visibility=W.Visibility.Collapsed;return;
  }
  Btn("vault").Visibility=W.Visibility.Collapsed;
  foreach(var title in new[]{"病毒查杀","隔离区","信任区"}){
   int index=tabs.Children.Count+1;Link(tabs,title,()=>Tab(index));
  }
  Btn("pick").Click+=(_,_)=>{var d=new Microsoft.Win32.OpenFileDialog();if(d.ShowDialog()==true)Choose([d.FileName],true);};
  Btn("multi").Click+=(_,_)=>{
   var list=new C.StackPanel{Margin=new(18)};
   var win=new W.Window{Owner=W.Window.GetWindow(this),Title="选择扫描分区",Width=320,SizeToContent=W.SizeToContent.Height,WindowStartupLocation=W.WindowStartupLocation.CenterOwner,Content=new C.ScrollViewer{Content=list,MaxHeight=490,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto}};
   var boxes=roots.Select((r,i)=>new C.CheckBox{Content=drives.Items[i],Tag=r,IsChecked=targets.Contains(r),Margin=new(0,7,0,7),FontSize=15}).ToArray();
   foreach(var b in boxes)list.Children.Add(b);
   Link(list,"确定",()=>{var a=boxes.Where(x=>x.IsChecked==true).Select(x=>(string)x.Tag).ToArray();if(a.Length>0){Choose(a,true);win.DialogResult=true;}});
   win.ShowDialog();
  };
  report.Children.Add(Label("本地文件检查     /     YARA-X     ·     ReversingLabs  e0a0be54",17,"#A8D4FF",true));
  report.Children.Add(new C.TextBlock{Text="内容命中需复核，名称仅提示用途。信任只标注相同路径和内容，不跳过检查。",Margin=new(0,6,0,12),Foreground=B("#BCCDE6")});
  var board=new C.Grid();board.Children.Add(hits);board.Children.Add(empty);report.Children.Add(new C.Border{Child=board,Background=SectorArt.Ink("#08DEEDFF"),CornerRadius=new(14),Padding=new(9,5,9,5)});
  report.Children.Add(new C.Border{Background=B("#258ECBFF"),CornerRadius=new(12),Padding=new(14,9,14,9),Margin=new(0,10,0,10),Height=112,Child=new C.ScrollViewer{Content=info,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto}});
  report.Children.Add(actions);
  hits.SelectionChanged+=(_,_)=>DescribeHit();
  Tab(1);
 }
 void Choose(string[] paths,bool clear=false){
  if(clear)drives.SelectedIndex=-1;
  targets=paths;lastPage="intro";Target(string.Join("  ",paths));findings=[];summary="尚未扫描   ·   选择范围后开始检查";
  if(tab==1)ShowHits();
 }
 public Action ManageScan;
 bool lastReady;
 public void RefreshScan(){if(!busy&&tab==1&&lastReady!=EngineKit.Ready)Tab(1);}
 public bool OpenScan(string[] paths){
  if(busy)return false;
  Tab(1);

  if(!EngineKit.Ready)return false;

  if(paths.Length>0){Choose(paths,true);_=Hunt();}
  return true;
 }
 public void Tab(int next){
  tab=next;hits.Height=tab==1?178:226;At<C.StackPanel>("security").Height=tab==1?433:482;
  int i=1;foreach(C.Button b in At<C.StackPanel>("tabs").Children){
   b.Background=i==next?B("#268ECBFF"):SectorArt.Ink("#18DDEBFF");b.Foreground=i++==next?M.Brushes.White:B("#BCCDE6");
  }
  var panel=At<C.StackPanel>("security");panel.Children.Clear();
  At<C.Border>("range").Visibility=tab<=1?W.Visibility.Visible:W.Visibility.Collapsed;
  panel.Margin=new(0,tab>1?25:0,0,0);
  Page("security");Say("message","");Say("hint","");


  lastReady=EngineKit.Ready;
  if(tab==1&&!lastReady){
   At<C.Border>("range").Visibility=W.Visibility.Collapsed;
   panel.Height=double.NaN;
   var note=new C.StackPanel();
   panel.Children.Add(new C.Border{Child=note,Padding=new(26,26,26,26),Margin=new(0,22,0,12),Background=B("#65052340"),CornerRadius=new(12)});
   note.Children.Add(Label("本地扫描未开启",22,"#FFE0A2",true));
   note.Children.Add(new C.TextBlock{FontSize=16,LineHeight=27,Text=EngineKit.Help+" 也可重新运行安装包，勾选离线扫描组件。",TextWrapping=W.TextWrapping.Wrap,Margin=new(0,16,0,22),Foreground=B("#D4EBFF")});
   var options=new C.StackPanel{Orientation=C.Orientation.Horizontal};note.Children.Add(options);
   var setup=Link(options,"管理本地扫描与接收守护",()=>ManageScan?.Invoke());setup.Background=B("#FFDE9E");setup.Foreground=B("#122E43");
   Link(options,"打开 Windows 安全中心",()=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("windowsdefender://threat"){UseShellExecute=true});}catch{Say("message","请在开始菜单中打开 Windows 安全中心。");}});
   return;
  }

  panel.Children.Add(report);Easy.Reveal(report);
  ((C.TextBlock)report.Children[0]).Text=tab switch{2=>"病毒隔离区   /   本机当前 Windows 用户",3=>"信任区   /   按路径与 SHA-256 记录",_=>"本地文件检查     /     YARA-X     ·     ReversingLabs  e0a0be54"};
  ((C.TextBlock)report.Children[1]).Text=tab switch{2=>"加密保存原件。还原后程序可以再次读取，误判确认前请保留隔离。",3=>"只标注内容相同的文件。变更后需重新判断，不会添加其他安全软件的排除项。",_=>"内容命中需复核，名称仅提示用途。信任只标注相同路径和内容，不跳过检查。"};
  ShowHits();
 }
 public bool Import(RiskHit h){
  if(busy)return false;
  if(!findings.Contains(h))findings.Insert(0,h);
  summary="含接收目录提醒，请核对所选文件路径。";Tab(1);
  foreach(C.ListBoxItem row in hits.Items)if(ReferenceEquals(row.Tag,h)){hits.SelectedItem=row;break;}
  return true;
 }
 void ShowHits(){
  hits.Items.Clear();actions.Children.Clear();
  try{
   var trusted=box.List(true);
   var rows=tab==1?findings:tab==2?box.List(false):trusted;
   foreach(var h in rows){
    var line=new C.StackPanel{Orientation=C.Orientation.Horizontal,Margin=new(6,6,0,6)};
    void Field(string text,int width,string color,bool strong=false){var l=Label(text,13,color,strong);l.Width=width;line.Children.Add(l);}
    Field(h.Risk,88,h.Rules.Length==0?"#BCCDE6":"#FFADC4",true);
    Field(h.Name,238,"#F1F6FF",true);Field(h.Role,150,"#C6B8FF");
    Field(trusted.Any(t=>t.Hash==h.Hash&&t.File==h.File)?"已标记":"",70,"#8EF0D0");
    Field(h.File,470,"#BCCDE6");
    hits.Items.Add(new C.ListBoxItem{Tag=h,Content=line,ToolTip=h.File});
   }
   string[] labels=tab switch{1=>["隔离","查杀删除","备份修复","本次放任","标记信任"],2=>["还原原件","永久删除"],_=>["撤销信任"]};
   foreach(var text in labels)Link(actions,text,async()=>await Act(text));
   empty.Text=tab switch{2=>"隔离区为空",3=>"暂未标记信任文件",_=>summary.StartsWith("尚未")?"选择上方的磁盘、文件夹或文件\n扫描后，在这里对照用途和内容风险":summary.StartsWith("提交")?"没有可列出的提示，请核对下方检查范围和异常数":summary.Split('。')[0]};
   empty.Visibility=rows.Count==0?W.Visibility.Visible:W.Visibility.Collapsed;
   if(tab==1)Link(actions,"问 AI",async()=>{if(Current is RiskHit h)await Advise(h.Row,h);});
   actions.Opacity=rows.Count>0?1:.52;
   actions.IsEnabled=rows.Count>0;
   hits.SelectedIndex=rows.Count>0?0:-1;DescribeHit();
   Say("message",tab==1?summary:$"共 {rows.Count} 条本地记录");
   Say("hint",tab==1?"扫描不主动处置。其他安全软件可能在读取时介入。系统和安装目录仅报告，不自动解包或检查内存。":"仅管理龙龙的记录。其他安全软件的隔离与恢复需在对应软件中操作。");
  }catch(Exception e){Say("message",e.Message);}
 }
 RiskHit Current=>(hits.SelectedItem as C.ListBoxItem)?.Tag as RiskHit;
 void DescribeHit(){
  var h=Current;
  info.Text=h==null?tab switch{1=>"隔离会移走原件，查杀会永久删除。修复需另备可信同名文件。\n放任只关闭本次提示，风险仍在。信任不会放行执行。\n规则未命中也不能保证文件安全。",2=>"暂无可读取的病毒隔离记录。清理文件请到文件小助手的清理暂存区查看。",_=>"暂无信任记录。可在查杀结果中选择文件进行标记。"}:
  h.Impact+"\n"+h.File+"\n"+(h.Rules.Length>0?"规则  "+h.Rules:"仅名称匹配，无内容命中")+"\nSHA-256  "+(h.Hash==""?"校验不可用，需复扫":h.Hash);
  if(info.Parent is C.ScrollViewer sv)sv.ScrollToHome();

 }
 async Task Advise(SweepItem row,RiskHit h=null){
  var provider=new DragonApi(ModelConfig.Read());
  var ev=new FileEvidence(Path.GetExtension(row.File),row.Bytes,row.Group,h?.Rules.Split(" • ").Take(5).Select(v=>v.Split(' ')[0]).ToArray()??[],ReadOnlyMemory<byte>.Empty);
  try{
   if(h==null){
    var a=await provider.ClassifyAsync(ev,default);
    W.MessageBox.Show(a.Reason,"AI 用途建议");
   }else{
    var a=await provider.AssessRiskAsync(ev,default);
    if(Current==h)info.Text+="\nAI 参考  "+a.Impact+"  "+a.RepairAdvice;
   }
  }catch(Exception e){Say("hint","请在实时守护与 AI 配置模型。"+e.Message);}
 }
 async Task Act(string text){
  var h=Current;if(h==null||busy)return;
  var meaning=text switch{
   "隔离"=>"移走原件并加密保存，原程序可能无法运行。支持 64 MiB 以内的普通文件。",
   "备份修复"=>"选用其他目录中可信的同名原版替换，原件先隔离。未命中规则也不代表备份可信。",
   "本次放任"=>"保留原件，只移除此条提示。潜在风险仍然存在。",
   "标记信任"=>"只记下当前内容和路径。不会禁用检查，也不能证明文件安全。",
   "撤销信任"=>"删除这条信任记录，不影响原文件。",
   "还原原件"=>"恢复到原位置，可能重新引入风险。请确保已核实误报。仅恢复文件内容。",
   _=>"永久删除文件，跳过回收站，可能造成数据丢失或软件损坏。"};
  if((text is "查杀删除" or "备份修复")&&h.Rules.Length==0){Say("message","仅文件名提示，不足以判毒，不执行查杀或替换。");return;}
  string source=null;
  if(tab==1&&!h.Row.Eligible&&text is ("隔离" or "查杀删除" or "备份修复")){Say("message","受保护文件只报告风险，请使用系统安全软件处理。");return;}
  if(text=="备份修复"){var d=new Microsoft.Win32.OpenFileDialog{Title="选择已验证来源的同名备份"};if(d.ShowDialog()!=true)return;source=d.FileName;}
  if(W.MessageBox.Show(W.Window.GetWindow(this),meaning+"\n\n"+h.File+"\n"+source,text,W.MessageBoxButton.YesNo,W.MessageBoxImage.Warning,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
  Busy(true);token=new();Say("message","正在校验文件…");
  try{
   await Task.Run(async()=>{
    switch(text){
     case "隔离":box.Hold(h);break;
     case "查杀删除":box.Delete(h);break;
     case "标记信任":box.Trust(h);break;
     case "备份修复":await box.Repair(h,source,token.Token);break;
     case "还原原件":box.Restore(h);break;
     case "永久删除":case "撤销信任":box.Remove(h,tab==3);break;
    }
   });
   if(text!="标记信任")findings.Remove(h);
   Pet.Resolve(h);
   ShowHits();Say("message",text+"完成。文件发生变化后请重新扫描。");
  }catch(Exception e){Say("message","处理未完成。"+e.Message);}
  finally{token.Dispose();token=null;Busy(false);}
 }
 async Task Hunt(){
  if(targets.Length==0)return;
  token=new();Busy(true,true);findings=[];summary="正在枚举文件…";ShowHits();
  try{
   var scanner=new SweepEngine();
   var rows=await Task.Run(()=>scanner.ScanMany(targets,token.Token));
   await CheckRows(rows,scanner.Skipped,token);
  }catch(OperationCanceledException){Say("message","已取消查杀。");}
  catch(Exception e){Say("message",e.Message);}
  finally{token.Dispose();token=null;Busy(false);}
 }
 async Task CheckRows(List<SweepItem> rows,int skipped,CancellationTokenSource current){
  findings=[];summary="正在加载本地规则…";ShowHits();
  try{
   var progress=new Progress<string>(s=>{if(current==token)Say("message",s);});
   if(!EngineKit.Ready){
     throw new IOException(EngineKit.Help);

   }
   var r=await Task.Run(()=>Shield.Scan(rows,current.Token,progress));
   findings=r.Hits;
   summary=$"提交 {r.Submitted:N0} 项   ·   内容命中 {findings.Count(x=>x.Rules.Length>0)}   ·   用途提示 {findings.Count(x=>x.Rules.Length==0)}   ·   跳过 {skipped}   ·   异常 {r.Errors}"+(skipped+r.Errors>0?"  检查不完整 "+r.Warning:"");
  }catch(OperationCanceledException){summary="已取消，查杀未完成。";}
  catch(Exception e){summary="查杀未完成。"+e.Message;}
  ShowHits();
 }
}
