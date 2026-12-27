using C=System.Windows.Controls;
using W=System.Windows;
using M=System.Windows.Media;
sealed partial class Market{
 CancellationTokenSource lookup;
 List<Listing> online=[];
 string notice="";
 bool preview;
 void CancelLookup(){
  lookup?.Cancel();lookup=null;
 }
 async void FindOnline(bool now=false){
  CancelLookup();online=[];notice="";
  string term=query.Text.Trim();
  if(busy||page!=0||term.Length==0||preview)return;
  if(!Online.Valid(term)){Note("请输入软件名称，不要填写网址、路径或邮箱。");return;}
  using var session=new CancellationTokenSource();lookup=session;
  notice="正在查找 WinGet 软件…";Draw();
  try{
   if(!now)await Task.Delay(600,session.Token);
   var hits=await Online.Search(term,session.Token);
   if(lookup!=session||page!=0||term!=query.Text.Trim())return;
   online=hits;
   notice=hits.Count==0?"未找到更多结果，试试中文名或英文名。":$"WinGet 找到 {hits.Count} 项，已合并同款。安装前可查看发布者和下载地址。";
  }catch(OperationCanceledException){if(lookup==session)notice="查询超时，请重试。";}
  catch(Exception ex){if(lookup==session)notice="在线搜索未完成，本地目录仍可用。"+ex.Message;}
  finally{if(lookup==session){lookup=null;Draw();}}
 }
 void Results(string term){
  var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  void Row(App app,Listing info){
   var id=info?.Id??app.Id;if(!used.Add(id))return;
   var name=app?.Name??info.Name;
   var installedApp=installed.FirstOrDefault(x=>app==null?x.Name.Equals(name,StringComparison.OrdinalIgnoreCase):Match(x.Name,app));
   var row=Easy.Row();row.Children.Add(Badge(app,installedApp,name));
   var old=id is "Tencent.WeChat" or "Tencent.QQ";
   row.Children.Add(Easy.Pair(old?name+"  ·  旧版":name,app?.Hint??id,320));
   string state=installedApp!=null?"本机 "+(installedApp.Version==""?"已安装":installedApp.Version):app!=null?"龙龙精选":"WinGet";
   row.Children.Add(Easy.Pair(state,info==null?id:"可下载 "+info.Version,200));
   var entry=app??new App(name,id,"","","","","","");
   var source=Easy.Button(installedApp!=null?"查看来源":"查看并安装",()=>Operate(entry,null,null,info?.Version,installedApp!=null));
   if(!old)source.Background=Paint("#354D75");
   row.Children.Add(source);
   list.Children.Add(Easy.Card(row));
  }
  var curated=catalog.Where(a=>(a.Name+" "+a.Id+" "+a.Hint+" "+a.Match+" "+a.Group).Contains(term,StringComparison.OrdinalIgnoreCase)||online.Any(x=>x.Id==a.Id))
   .OrderByDescending(a=>a.Name.Equals(term,StringComparison.OrdinalIgnoreCase)).ThenByDescending(a=>online.Any(x=>x.Id==a.Id));
  foreach(var a in curated)Row(a,online.FirstOrDefault(x=>x.Id==a.Id));
  foreach(var x in online)Row(null,x);
  count.Text=$"“{term[..Math.Min(18,term.Length)]}”   ·   {used.Count} 项";
  if(used.Count==0)list.Children.Add(Easy.Text(lookup!=null?"正在查找，请稍等…":"没有匹配的软件。可以换个名字再试。"));
  Note(notice);
 }
 static C.StackPanel Details(string name,ReleaseInfo info,string action,bool installed,Action close,Action accept){
  var body=new C.StackPanel{Width=500,Margin=new(22)};
  body.Children.Add(Easy.Text(name,22,true));
  body.Children.Add(Easy.Text("版本 "+info.Version+"    ·    "+info.Id,13));
  var msg=info.Expected?"下载地址符合已知厂商域名或项目仓库":"尚未核实下载地址与厂商的关系";
  var hint=new C.StackPanel();hint.Children.Add(Easy.Text(msg,15,true,info.Expected?"#8EF0D0":"#FFDAA8"));
  var text=Easy.Text(info.Expected?"安装时仍请检查可选组件，取消不需要的推荐。":"请先到软件官网核对发布者与下载地址。不确定就取消。",13);
  text.TextWrapping=W.TextWrapping.Wrap;hint.Children.Add(text);
  var card=Easy.Card(hint);card.Margin=new(0,14,0,10);card.Background=Paint(info.Expected?"#224C53":"#514036");body.Children.Add(card);
  if(info.Downloader)body.Children.Add(Easy.Text("疑似在线安装器，可能另行下载组件，请优先使用完整安装包。",13,true,"#FFDAA8"));
  if(info.Preview)body.Children.Add(Easy.Text("名称或地址含测试版标记，建议优先选择稳定版。",13,true,"#FFDAA8"));
  void Pair(string title,string value){
   var r=Easy.Row();r.Margin=new(0,6,0,6);var key=Easy.Text(title,13,false,"#BCCDE6");key.Width=100;r.Children.Add(key);
   var v=Easy.Text(value,14,true);v.Width=390;v.TextWrapping=W.TextWrapping.Wrap;v.MaxHeight=62;r.Children.Add(v);body.Children.Add(r);
  }
  Pair("登记发布者",info.Publisher);Pair("下载站点",info.Url.IdnHost);
  var expand=new C.Expander{Header="完整下载地址和 SHA-256 校验值",Margin=new(0,7,0,9)};
  expand.Content=new C.TextBox{Text=info.Url.AbsoluteUri+"\n\n"+info.Sha,IsReadOnly=true,TextWrapping=W.TextWrapping.Wrap,FontSize=12,MaxHeight=108,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto};body.Children.Add(expand);
  var explain=Easy.Text(installed?"本机已检测到同名软件。需要更新请到「软件更新」查看。":"由 WinGet 下载并核对安装包。校验可检查文件是否匹配，无法保证无捆绑。",13);
  explain.TextWrapping=W.TextWrapping.Wrap;body.Children.Add(explain);
  var buttons=Easy.Row();buttons.HorizontalAlignment=W.HorizontalAlignment.Right;buttons.Margin=new(0,16,0,0);
  var cancel=Easy.Button(installed?"关闭":"取消",close);cancel.Padding=new(16,7,16,7);cancel.BorderThickness=new(0);cancel.Background=Paint("#354D75");cancel.IsCancel=true;buttons.Children.Add(cancel);
  if(!installed){
   var button=Easy.Button("确认"+action,accept);button.Padding=new(16,7,16,7);button.BorderThickness=new(0);Active(button,true);
   if(!info.Expected||info.Preview||info.Downloader){
    var ack=new C.CheckBox{Content="已核对来源与版本",VerticalAlignment=W.VerticalAlignment.Center,Margin=new(0,0,14,0)};
    button.IsEnabled=false;ack.Click+=(_,_)=>button.IsEnabled=ack.IsChecked==true;buttons.Children.Insert(0,ack);
   }
   buttons.Children.Add(button);
  }
  body.Children.Add(buttons);return body;
 }
 bool Confirm(string name,ReleaseInfo info,string action,bool installed){
  if(!IsLoaded)return false;
  var win=new W.Window{Title="下载来源  ·  "+TaskLoad.ManagerName,Owner=W.Window.GetWindow(this),WindowStartupLocation=W.WindowStartupLocation.CenterOwner,SizeToContent=W.SizeToContent.WidthAndHeight,ResizeMode=W.ResizeMode.NoResize,FontFamily=new M.FontFamily("Microsoft YaHei UI"),FontSize=14,Background=Paint("#14223B"),MaxHeight=W.SystemParameters.WorkArea.Height-30};
  win.Content=new C.ScrollViewer{Content=Details(name,info,action,installed,()=>win.DialogResult=false,()=>win.DialogResult=true),VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto};
  return win.ShowDialog()==true;
 }
 internal void SearchPreview(List<Listing> results,ReleaseInfo details,Action<string> snapshot){
  preview=true;query.Text="微信";online=results;notice="WinGet 搜索结果已与精选目录合并。安装前可查看发布者和下载地址。";Draw();snapshot("在线搜索.png");preview=false;
  var panel=Details("企业微信",details,"安装",false,()=>{},()=>{});
  var frame=new C.Border{Background=Paint("#14223B"),Child=panel};
  frame.Measure(new W.Size(544,900));frame.Arrange(new W.Rect(frame.DesiredSize));frame.UpdateLayout();
  var image=new M.Imaging.RenderTargetBitmap(544,(int)Math.Ceiling(frame.ActualHeight),96,96,M.PixelFormats.Pbgra32);image.Render(frame);
  var encoder=new M.Imaging.PngBitmapEncoder();encoder.Frames.Add(M.Imaging.BitmapFrame.Create(image));using var stream=File.Create("安装前确认.png");encoder.Save(stream);
 }
}
