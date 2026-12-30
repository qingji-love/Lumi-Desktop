using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using K=System.Windows.Input;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
using static System.Math;
sealed partial class Nest{
 const string Sand="#FFDB92";
 readonly U.StackPanel marineForm=new(),settingsList=new();
 W.FrameworkElement brandMark;U.Button dressSave;
 readonly U.Grid marineHeading=new();
 readonly U.Canvas stageSea=new(){Width=1600,Height=900},pageSea=new(){Width=1600,Height=900};
 readonly U.Border pad=new(){CornerRadius=new(16),BorderBrush=Brush("#76BDDEE9"),BorderThickness=new(1)};
 readonly U.Viewbox marineBase=new(){Stretch=M.Stretch.Fill,Visibility=W.Visibility.Collapsed,IsHitTestVisible=false},marineFront=new(){Stretch=M.Stretch.Fill,Visibility=W.Visibility.Collapsed};
 readonly U.Viewbox dress=new(){Stretch=M.Stretch.Uniform};
 readonly M.Brush mist=Brush("#C1072944");
 bool marineDesk,inMarine,tiding;
 double opacitySea=.54,tideStart;
 int depth;
 static T AtSea<T>(U.Canvas c,T e,double x,double y)where T:W.FrameworkElement{c.Children.Add(e);U.Canvas.SetLeft(e,x);U.Canvas.SetTop(e,y);return e;}
 void BuildMarine(){
  marineBase.Child=stageSea;marineFront.Child=pageSea;desk.Children.Insert(0,marineBase);desk.Children.Add(marineFront);
  AtSea(stageSea,new U.Border{Width=1600,Height=900,Background=Gradient("#94052341","#0003284B")},0,0);
  pad.Width=922;pad.Height=577;AtSea(stageSea,pad,282,133);
  desk.SizeChanged+=(_,_)=>{if(marineDesk)FitDesk();};
  dress.Child=settingsList;dress.Visibility=W.Visibility.Collapsed;wardrobe.Children.Add(dress);
  dress.HorizontalAlignment=H.Left;dress.StretchDirection=U.StretchDirection.DownOnly;
  dress.Margin=new(0,15,0,15);
  frame.SizeChanged+=(_,_)=>{if(inMarine)AlignSettings();};
  Closed+=(_,_)=>{tiding=false;++tideVersion;};
 }
 double PanelSpan=>Math.Clamp(895*1600/Math.Max(1,desk.ActualWidth),940,1300);
 void MarinePage(string route){
  links.Clear();pad.Width=PanelSpan;pad.Height=632;U.Canvas.SetTop(pad,103);

  pageSea.Children.Clear();
  int area=Area(route);
  int[] order=[3,0,2,1,4,5];
  AtSea(pageSea,Type("✦   S E L E C T   A C T I O N",14,Sand,true,"Georgia"),34,242);
  for(int i=0;i<6;i++){
    int j=order[i];var s=sectors[j];bool on=area==j;
    var color=on?Sand:White;var row=Line();Put(row,Type("0"+(i+1),14,color,false,"Georgia"));Put(row,Ico(Find(s.Id).Icon,20,color),14);Put(row,Type(s.Name,19,color,on),13);
    if(on)Put(row,Type("›",20,Sand),18);
    var b=KeyButton(s.Name,row,()=>Navigate(s.Id),216,51);b.Background=Brush(on?"#BD316080":"#AB052341");b.HorizontalContentAlignment=H.Left;b.Padding=new(17,0,0,0);
    AtSea(pageSea,b,on?36:25,277+i*62);
    if(on)AtSea(pageSea,new U.Border{Width=211,Height=1,Background=Brush(Sand)},38,327+i*62);
  }
  var tabs=modules[area].Pages;double width=(PanelSpan-2)/tabs.Length;
  AtSea(pageSea,new U.Border{Background=Brush("#6E021F38"),Width=PanelSpan-2,Height=62,CornerRadius=new(16,16,0,0)},283,104);
  AtSea(pageSea,new U.Border{Background=Brush("#51C9EBFF"),Width=PanelSpan-2,Height=1},283,165);
  for(int j=0;j<tabs.Length;j++){
    string key=tabs[j],text=LocalLabel(key);bool on=key==LocalId(route);
    var item=KeyButton(text,Type(text,Math.Clamp(16*1600/Math.Max(1,desk.ActualWidth),18,24),on?Sand:White,on),()=>{if(key=="alerts")ProtectionInbox.Show();else if(key=="skins")OpenWardrobe();else if(key!=current)Navigate(key);},width,60);
    links[key]=item;AtSea(pageSea,item,283+j*width,105);
    if(on)AtSea(pageSea,new U.Border{Width=98,Height=2,Background=Brush(Sand)},283+(j+.5)*width-49,165);
  }
  AtSea(pageSea,workTalk,272,746);
  WorkLine(route,area);
  AtSea(pageSea,KeyButton("返回",Type("Esc　返回",16),Back,95),27,816);AtSea(pageSea,KeyButton("看海",Type("H　看海",16),()=>{Navigate("home");Pure(true);},93),135,816);
  var panel=Line();Put(panel,Type("面板不透明度",15));var slider=Put(panel,new U.Slider{Minimum=25,Maximum=90,Value=opacitySea*100,Width=103},13);var value=Put(panel,Type("",16,Sand,true),10);
  void Update(){opacitySea=slider.Value/100;value.Text=Round(slider.Value)+"%";pad.Background=new M.SolidColorBrush(M.Color.FromArgb((byte)(255*opacitySea),4,34,56));}
  slider.ValueChanged+=(_,_)=>Update();Update();
  AtSea(pageSea,new U.Border{CornerRadius=new(22),Background=mist,Padding=new(17,10,17,10),Child=panel},1260,745);
 }
 static W.FrameworkElement SunBadge()=>new W.Shapes.Path{Stroke=Brush(Sand),StrokeThickness=1.5,Width=34,Height=30,Stretch=M.Stretch.Uniform,Data=M.Geometry.Parse("M6,17 A11,11 0 0 1 28,17 M0,18 Q8,15 17,18 T34,18 M4,23 Q9,21 17,23 T30,23 M9,28 Q12,26 17,28 T25,28 M17,0 L17,3 M2,6 L5,9 M32,6 L29,9")};
 void AlignSettings(){
   double left=frame.ActualWidth*.077;
   dress.Margin=new(left,22,0,22);
   sheet.Margin=new(left,12,0,12);
   sheet.Width=Min(450,Max(380,frame.ActualWidth*.34));
 }
 void MarineOpen(){
   inMarine=true;AlignSettings();
   hud.Visibility=strip.Visibility=W.Visibility.Collapsed;
   sky.RenderTransformOrigin=new(.4625,.053);
   SetSeaZoom(DawnPass?1.485:1);
   var dark=Gradient("#FC032443","#00032946");
   dark.GradientStops.Add(new(Brush("#E5032A4E").Color,.235));dark.GradientStops.Add(new(Brush("#00042749").Color,.49));wardrobe.Background=dark;
   dressSave.Background=Gradient("#FFF2C9","#FFDA94");
   sheet.HorizontalAlignment=H.Left;sheet.Background=M.Brushes.Transparent;sheet.BorderThickness=new(0);
   sheet.Padding=new(0,10,0,10);sheet.VerticalAlignment=V.Center;
   marineHeading.Children[0].Visibility=marineHeading.Children[1].Visibility=W.Visibility.Collapsed;
   SettingsPage(shore==Shore.Skins?1:0);
 }
 void SettingsPage(int n){
   if(savingSkin)return;
   depth=n;if(n==2){EndBloom();SetSeaZoom(1);RefreshCycle();}ClosePetStage();sourceNote.Visibility=n is 2 or 3?W.Visibility.Visible:W.Visibility.Collapsed;
   sheet.Visibility=n<2?W.Visibility.Collapsed:W.Visibility.Visible;dress.Visibility=n<2?W.Visibility.Visible:W.Visibility.Collapsed;
   settingsList.Children.Clear();
   var menu=n<2?settingsList:new U.StackPanel();
   menu.Width=385;menu.HorizontalAlignment=H.Left;
   while(marineHeading.Children.Count>2)marineHeading.Children.RemoveAt(2);
   if(n>=2)marineHeading.Children.Add(menu);
   if(wardrobe.Background is M.LinearGradientBrush dark){var shade=Gradient("#FC032443","#00032946");shade.GradientStops.Add(new(Brush("#DC052D4F").Color,n<2?.22:Min(.47,.077+sheet.Width/Max(940,frame.ActualWidth))));shade.GradientStops.Add(new(Brush("#00042749").Color,n<2?.46:.58));wardrobe.Background=shade;}
   if(n==0){var crest=Put(menu,Line());Put(crest,SunBadge());Put(crest,Type("K I Y O H I M E",13,Sand,true,"Georgia"),16);}
   else {var back=Put(menu,KeyButton("返回",Type(n==1?(shore==Shore.Skins?"←　回到海边":"←　设置"):"←　换肤与角色",16,Sand),SettingsBack,158,38));back.HorizontalContentAlignment=back.HorizontalAlignment=H.Left;}
   string[] titles={SeaTitle,"换肤与角色","主题外观","AI 伙伴","界面名称","问候与签名"};
   Put(menu,Type(titles[n],n==0?59:43,White,false,"KaiTi"),0,16);
   Put(menu,new U.Border{Width=n==0?251:228,Height=1,Background=Gradient("#FFEDCF90","#55EDCF90"),HorizontalAlignment=H.Left},0,13,0,25);
   void Option(string icon,string name,Action action,string hint="",bool hot=false){
    var line=Line();var color=hot?Sand:White;Put(line,Ico(icon,21,color));var words=Put(line,new U.StackPanel(),20);Put(words,Type(name,24,color,false,"KaiTi"));
    if(hint!="")Put(words,Type(hint,14,"#C4DDEB"),0,5);
    var b=Put(menu,KeyButton(name,line,action,350,hint==""?58:79));b.HorizontalContentAlignment=b.HorizontalAlignment=H.Left;
   }
   if(n==0){
    Option("ArrowLeft","回到海边",CancelWardrobe,"",true);
    Option("Wardrobe","换肤与角色",()=>SettingsPage(1));
    Option(sky.Muted?"VolumeX":"Volume2",sky.Muted?"开启音乐":"关闭音乐",()=>{ToggleMusic();wasMuted=sky.Muted;SettingsPage(0);});
    Option("LayoutGrid",full?"退出全屏":"进入全屏",()=>{FullScreen();SettingsPage(0);});
    Option("Settings","管家设置",()=>{CancelWardrobe();Navigate("general");});
   }else if(n==1){
    Option("Image","主题外观",()=>SettingsPage(2),"主题 ZIP · 壁纸、菜单与音乐",true);
    Option("MessageCircle","AI 伙伴",()=>SettingsPage(3),"桌宠 ZIP · 角色、语气与动作");
    Option("LayoutGrid","界面名称",()=>SettingsPage(4),"管家名称 · 首页标题");
    Option("Bell","问候与签名",()=>SettingsPage(5),"编辑台词 · 预览轮换");
    Option("ArrowLeft","切回银河余音",KiyohimeRuntime.Return,"恢复之前的主题和桌宠");
   }else{
    for(int i=0;i<marineForm.Children.Count;i++){
      int page=i switch{<2=>2,<5=>3,5=>-1,<9=>4,<12=>5,12=>-1,_=>2};
      marineForm.Children[i].Visibility=page==n?W.Visibility.Visible:W.Visibility.Collapsed;
    }
    UpdateSourceState();skinScroll.ScrollToTop();Fade(sheet);
   }
   menu.FocusVisualStyle=null;menu.Focusable=true;menu.Focus();
 }
 void SettingsBack(){if(depth==0||depth==1&&shore==Shore.Skins)CancelWardrobe();else SettingsPage(depth==1?0:1);}
 void MarineClose(){
  dressSave.Background=Gradient("#DFE5FF","#B7C8FF");sourceNote.Visibility=W.Visibility.Visible;inMarine=false;dress.Visibility=W.Visibility.Collapsed;
  while(marineHeading.Children.Count>2)marineHeading.Children.RemoveAt(2);
  foreach(W.UIElement e in marineHeading.Children)e.Visibility=W.Visibility.Visible;
  foreach(W.UIElement e in marineForm.Children)e.Visibility=W.Visibility.Visible;
  sheet.HorizontalAlignment=H.Right;sheet.VerticalAlignment=V.Stretch;sheet.Background=Gradient("#FC192641","#FC0E162A",true);sheet.BorderThickness=new(1);sheet.Padding=new(23,17,22,18);sheet.Width=428;sheet.Margin=new(0,19,23,19);sheet.Visibility=W.Visibility.Visible;
  wardrobe.Background=Brush("#17020308");
 }
 void SetSeaZoom(double v){
  crop.BeginAnimation(M.ScaleTransform.ScaleXProperty,null);crop.BeginAnimation(M.ScaleTransform.ScaleYProperty,null);crop.ScaleX=crop.ScaleY=v;
 }
}
