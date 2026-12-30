using C=System.Windows.Controls;
using W=System.Windows;
sealed class GuardPage:C.StackPanel{
 readonly Guardian live;
 readonly C.StackPanel paths=new();
 readonly C.TextBlock state=new(){FontSize=14};
 readonly C.TextBox url=new();
 readonly C.ComboBox model=new(){IsEditable=true};
 readonly C.PasswordBox password=new();
 readonly C.TextBlock result=new(){FontSize=14,TextWrapping=W.TextWrapping.Wrap,MaxHeight=42};
 public static Action Chat,Demo;
 static C.StackPanel Bar(C.StackPanel box){var row=new C.StackPanel{Orientation=C.Orientation.Horizontal,Margin=new(0,8,0,8)};box.Children.Add(row);return row;}
 static C.Button Add(C.StackPanel row,string title,Action click){
  var b=new C.Button{Content=title,Margin=new(0,0,7,0)};
  b.Click+=(_,_)=>click();row.Children.Add(b);return b;
 }
 C.StackPanel Card(string title,string caption){
  var p=new C.StackPanel();
  Children.Add(new C.Border{Background=SectorArt.Ink("#08DEEDFF"),Padding=new(18,14,18,12),CornerRadius=new(16),Child=p,Margin=new(0,0,0,12)});
  p.Children.Add(new C.TextBlock{Text=title,FontSize=19,FontWeight=W.FontWeights.Bold});
  p.Children.Add(new C.TextBlock{Text=caption,FontSize=14,Margin=new(0,5,0,6)});
  return p;
 }
 public void Display(bool modelOnly){
  Children[0].Visibility=modelOnly?W.Visibility.Collapsed:W.Visibility.Visible;
  Children[1].Visibility=modelOnly?W.Visibility.Visible:W.Visibility.Collapsed;
 }
 public GuardPage(){
  MaxWidth=870;VerticalAlignment=W.VerticalAlignment.Center;live=Receive.Live??new Guardian();
  var p=Card("接收文件守护","本地查杀与接收守护共用扫描组件。开启后勾选下方目录，才会检查新收到的文件。");
  var kitPage=p;var components=Bar(p);
  C.Button toggle=null;
  void RenderKit(){
   toggle.Content=EngineKit.Ready?"本地扫描已开 · 关闭":EngineKit.Installed?"开启本地扫描":"从 GitHub 补装并开启";
  }
  toggle=Add(components,"",async()=>{
   try{
    kitPage.IsEnabled=false;
    if(EngineKit.Ready){
     if(W.MessageBox.Show("暂停接收守护并停止新查杀？已开始的扫描会继续，重新启用后需重新勾选目录。","关闭本地扫描",W.MessageBoxButton.YesNo)!=W.MessageBoxResult.Yes)return;
     if(live.Settings.Enabled)live.Configure(live.Paths,false,false);
     EngineKit.Enable(false);
    }else{
     if(!EngineKit.Installed){
      if(W.MessageBox.Show("从 GitHub 下载本版指定的 YARA-X 和 ReversingLabs 规则并校验 SHA-256？不上传本地文件。也可重新运行安装包勾选离线组件。","补装组件",W.MessageBoxButton.YesNo)!=W.MessageBoxResult.Yes)return;
      await EngineKit.Fetch(default);
     }
     EngineKit.Enable(true);
    }
   }catch(Exception e){Warn(e.Message);}finally{RenderKit();kitPage.IsEnabled=true;}
  });
  RenderKit();
  Add(components,"检查 GitHub 更新",async()=>{
   components.IsEnabled=false;
   try{W.MessageBox.Show(await EngineKit.Updates(),"扫描组件更新");}
   catch{Warn("未能连接 GitHub。离线可用新版安装包更新组件。");}finally{components.IsEnabled=true;}
  });
  components.Children.Add(new C.TextBlock{Text="YARA-X 1.25.0  ·  ReversingLabs e0a0be54",VerticalAlignment=W.VerticalAlignment.Center,FontSize=12});
  var known=SimpleSetup.Folders();
  foreach(var dir in live.Paths)known.TryAdd(dir,"我的目录");
  var selected=new HashSet<string>(live.Paths,StringComparer.OrdinalIgnoreCase);
  p.Children.Add(new C.ScrollViewer{Content=paths,Height=182,VerticalScrollBarVisibility=C.ScrollBarVisibility.Auto});
  var background=new C.CheckBox{Content="退出桌宠后继续守护   ·   可从盾牌托盘图标暂停，注销后停止",Width=447,Height=34,HorizontalAlignment=W.HorizontalAlignment.Left,IsChecked=live.Settings.Background};
  var options=Bar(p);options.Margin=new(0,4,0,0);
  options.Children.Add(background);
  var status=new C.TextBlock{Text="检查引擎与后台",Width=147,TextAlignment=W.TextAlignment.Right,VerticalAlignment=W.VerticalAlignment.Center,Margin=new(0,0,10,0),FontSize=14};
  options.Children.Add(status);
  Add(options,"守护自检",async()=>{
   if(!EngineKit.Ready){W.MessageBox.Show(EngineKit.Help);return;}
   options.IsEnabled=false;status.Text="正在检查…";
   try{await Task.Run(()=>AgentTest.Run(false));status.Text="自检通过";status.ToolTip="已验证后台监听、接收提示、重连和暂停。";}
   catch(Exception e){status.Text="未通过，悬停查看";status.ToolTip=e.Message;}
   finally{options.IsEnabled=true;}
  });
  var bar=Bar(p);
  void Refresh(){state.Text=$"{live.State}    ·    已检查 {live.Checked}    异常 {live.Errors}    待处理 {live.Pending.Count}";}
  var timer=new W.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};timer.Tick+=(_,_)=>Refresh();Loaded+=(_,_)=>timer.Start();Unloaded+=(_,_)=>timer.Stop();
  void Warn(string s)=>W.MessageBox.Show(s,"龙龙的提醒");
  async Task Apply(string[] dirs){
   var next=new HashSet<string>(selected,StringComparer.OrdinalIgnoreCase);
   if(dirs==null)next.Clear();else if(dirs.Any(selected.Contains))next.ExceptWith(dirs);else next.UnionWith(dirs);
   try{
    kitPage.IsEnabled=false;
    if(next.Count>0&&!EngineKit.Ready){
     throw new IOException(EngineKit.Help);

    }
    live.Configure(next.ToArray(),next.Count!=0,background.IsChecked==true);selected=next;Draw();Refresh();
   }catch(Exception e){Warn(e.Message);}finally{kitPage.IsEnabled=true;}
  }
  if(!live.Settings.Enabled)selected.Clear();
  void Draw(){
   paths.Children.Clear();
   void Line(string name,string[] dirs){
    var row=Easy.Row();row.Margin=new(0,0,0,5);
    var count=dirs?.Count(selected.Contains)??0;
    string desc=dirs==null?"未找到接收位置，请选软件设置中的下载目录":dirs.Length==1&&name!="QQ"&&name!="微信"?dirs[0]:$"{dirs.Length} 个接收目录 · 已开启 {count} 个 · 悬停查看路径";
    var badge=Easy.Text(count>0?"守护中":"未开启",12,true,count>0?"#8EF0D0":"#BCCDE6");
    badge.TextAlignment=W.TextAlignment.Center;
    row.Children.Add(new C.Border{Width=66,CornerRadius=new(12),Margin=new(0,0,14,0),Background=SectorArt.Ink(count>0?"#258ECBFF":"#12AACFFF"),Padding=new(0,5,0,5),Child=badge});
    var pair=Easy.Pair(name,desc,447);((C.TextBlock)pair.Children[1]).ToolTip=dirs==null?desc:string.Join("\n",dirs);row.Children.Add(pair);
    var action=Easy.Button(dirs==null?"定位目录…":count>0?"关闭守护":"开启守护",()=>{if(dirs==null)Pick(name);else _=Apply(dirs);});
    if(count>0)action.Background=SectorArt.Ink("#258ECBFF");
    row.Children.Add(action);var item=new C.Border{Child=row,Padding=new(6,7,0,3),BorderThickness=new(0,0,0,1),BorderBrush=SectorArt.Ink("#12AACFFF")};
    paths.Children.Add(item);if(paths.Children.Count<6)Easy.Reveal(item,paths.Children.Count*25);
   }
   foreach(var group in known.GroupBy(x=>x.Value).OrderByDescending(g=>g.Any(x=>selected.Contains(x.Key))).ThenByDescending(g=>g.Key=="QQ"||g.Key=="微信")){
    if(group.Key=="我的目录")foreach(var path in group)Line(group.Key,[path.Key]);else Line(group.Key,group.Select(x=>x.Key).ToArray());
   }
   foreach(var (proc,name) in new[]{("QQ","QQ"),("Weixin","微信"),("WeChat","微信"),("DingTalk","钉钉"),("chrome","Chrome"),("msedge","Edge")}){
    if(known.Values.Any(x=>x.Contains(name)))continue;
    var running=System.Diagnostics.Process.GetProcessesByName(proc);foreach(var r in running)r.Dispose();
    if(running.Length>0)Line(name,null);
   }
   if(paths.Children.Count==0)paths.Children.Add(Easy.Text("暂未找到常用目录，可以从下方选择。"));
  }
  void Pick(string name){
   var d=new Microsoft.Win32.OpenFolderDialog{Title="选择要守护的接收目录"};
   if(d.ShowDialog()!=true)return;
   if(!Receive.Valid(d.FolderName)){Warn("请选择固定磁盘中的普通文件夹。");return;}
   known[d.FolderName]=name;Draw();if(!selected.Contains(d.FolderName))_=Apply([d.FolderName]);
  }
  background.Click+=(_,_)=>{try{if(selected.Count>0)live.Configure(selected.ToArray(),true,background.IsChecked==true);}catch(Exception e){Warn(e.Message);background.IsChecked=live.Settings.Background;}};
  Add(bar,"其他目录…",()=>Pick("我的目录"));Add(bar,"全部关闭",async()=>await Apply(null));Add(bar,"查看提醒",()=>Chat?.Invoke());Add(bar,"预览提醒",()=>Demo?.Invoke());
  Draw();
  bool wasOn=live.Settings.Enabled;
  timer.Tick+=(_,_)=>{if((wasOn||selected.Count>0)&&!live.Settings.Enabled){selected.Clear();Draw();}wasOn=live.Settings.Enabled;};
  state.TextTrimming=W.TextTrimming.CharacterEllipsis;p.Children.Add(state);Refresh();
  p=Card("聊天与分析服务","选服务商，粘贴密钥，点自动配置。只向所选地址查询模型列表。测试和聊天可能计费。");
  void Input(string title,C.Control field){
   var r=Bar(p);r.Margin=new(0,8,0,8);r.Children.Add(new C.TextBlock{Text=title,Width=108,VerticalAlignment=W.VerticalAlignment.Center});field.Width=568;field.Padding=new(9,8,9,8);r.Children.Add(field);
  }
  var provider=new C.ComboBox{ItemsSource=SimpleSetup.Services,Width=158,Padding=new(6,5,6,5),Margin=new(0,0,8,0)};
  var row=Bar(p);row.Margin=new(0,3,0,3);row.Children.Add(provider);password.Padding=new(9,8,9,8);
  var keyRow=Bar(p);keyRow.Margin=new(0,5,0,5);
  Input("服务地址",url);Input("模型（可改）",model);
  var original=ModelConfig.Read();
  int idx=Array.IndexOf(SimpleSetup.Bases,original.Url);
  provider.SelectionChanged+=(_,_)=>{
   int i=provider.SelectedIndex;if(i<0)return;
   if(url.Text!=""||i==0)password.Clear();
   model.ItemsSource=null;model.Text="";url.IsReadOnly=i!=4;url.Text=SimpleSetup.Bases[i];
   ((C.StackPanel)url.Parent).Visibility=i==4?W.Visibility.Visible:W.Visibility.Collapsed;
  };
  provider.SelectedIndex=idx<0?4:idx;
  url.Text=original.Url;model.Text=original.Model;password.Password=original.Key;
  url.TextChanged+=(_,_)=>{if(!url.IsReadOnly)password.Clear();model.ItemsSource=null;model.Text="";};
  password.PasswordChanged+=(_,_)=>{if(provider.SelectedIndex==0&&password.Password.StartsWith("sk-proj-"))provider.SelectedIndex=1;};
  ModelConfig Data()=>new(url.Text.Trim(),model.Text.Trim(),password.Password.Trim());
  var buttons=Bar(p);
  var auto=Easy.Button("自动配置",async()=>{
   if(provider.SelectedIndex==0){result.Text="多个平台的密钥长得一样，请先选择提供密钥的平台。";return;}
   var data=Data();
   if(data.Key==""&&provider.SelectedIndex is 1 or 2){result.Text="请先输入 API 密钥。";return;}
   p.IsEnabled=false;result.Text="正在查询可用模型…";
   try{
    var names=await SimpleSetup.Discover(data.Url,data.Key);
    if(names.Length==0)throw new IOException("没有合适的模型，请手填聊天模型名称。");
    model.ItemsSource=names;model.SelectedIndex=0;model.Text=names[0];
    (data with{Model=names[0]}).Save();result.Text="已保存 "+names[0]+"。可点测试连接确认能否对话。";
   }catch(Exception e){result.Text=e.Message;}finally{p.IsEnabled=true;}
  });
  auto.Background=SectorArt.Ink("#258ECBFF");auto.Foreground=SectorArt.Ink("#A8D4FF");
  row.Children.Insert(0,Easy.Text("服务商"));((C.TextBlock)row.Children[0]).Width=108;
  provider.Width=258;row.Children.Add(Easy.Text("切换服务商后需要重新输入密钥",13,false,"#BCCDE6"));
  keyRow.Children.Add(Easy.Text("API 密钥"));((C.TextBlock)keyRow.Children[0]).Width=108;
  password.Width=438;password.Margin=new(0,0,9,0);keyRow.Children.Add(password);keyRow.Children.Add(auto);

  Add(buttons,"测试连接",async()=>{
   result.Text="正在发送简短测试消息…";buttons.IsEnabled=false;
   try{var reply=await new DragonApi(Data()).Reply("仅回复 连接成功",null,[],default);result.Text="收到回复  "+reply;}
   catch(Exception e){result.Text=e.Message;}finally{buttons.IsEnabled=true;}
  });
  var saveModel=Add(buttons,"保存配置",()=>{try{Data().Save();result.Text="已保存。新打开的气泡会使用此配置。";}catch(Exception e){result.Text=e.Message;}});
  Add(buttons,"和龙龙聊聊",()=>Chat?.Invoke());
  saveModel.Background=SectorArt.Ink("#268ECBFF");saveModel.Foreground=W.Media.Brushes.White;
  Add(buttons,"清除配置",()=>{try{new ModelConfig().Save();provider.SelectedIndex=0;model.Text="";password.Clear();result.Text="已清除本机配置。";}catch(Exception e){result.Text=e.Message;}});
  p.Children.Add(result);
  var note=Easy.Text("聊天和健康报告分析共用这套配置。接收守护使用本地扫描引擎，不需要配置模型。",13,false,"#BCCDE6");
  note.Margin=new(0,15,0,8);p.Children.Add(note);result.Text="密钥仅在本机加密保存。变更平台后需重新输入。";
 }
}
