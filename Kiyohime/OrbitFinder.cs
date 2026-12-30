using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using System.Windows.Input;
using KeyEventArgs=System.Windows.Input.KeyEventArgs;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;

sealed partial class Nest {
    sealed record Entry(string Id,string Name,string Icon,string Terms);
    static readonly Entry[] Entries=[
        new("health","电脑体检室","Activity","实时 监控 cpu ram 内存 磁盘 网络 日志 占用"),
        new("well","健康管理","ScanLine","一键体检 系统报告 温度 蓝屏 诊断 系统日志 维护记录"),
        new("procs","进程与资源","Cpu","任务管理 cpu gpu 显卡 占用 显存 内存 小龙娘管家 lumi.exe"),
        new("files","文件小助手","Folder","文件助手 分类 整理 清理"),
        new("market","软件商店","Package","安装 更新 卸载 应用"),
        new("tools","系统工具箱","LayoutGrid","工具 系统管理"),
        new("guard","安全守护","ShieldCheck","防护 安全 接收 守护中心"),
        new("clean","病毒查杀","Shield","扫描 隔离区 信任 安全 杀毒 备份修复"),
        new("netperm","网络权限","Globe","防火墙 联网 出站 拦截"),
        new("inbox","入站提醒","Bell","网络 防火墙 协作"),
        new("aid","网络急救箱","Wifi","代理 测速 诊断 断网 Ping 路由器 百度"),
        new("repair","网络修复","RotateCcw","网络急救箱 断网 代理管理 清除 DNS 缓存 DHCP 续租 IP 重启网卡 本机代理 还原 Winsock TCP/IP 重置"),
        new("drivers","离线驱动","HardDrive","网卡 救援"),
        new("large","大文件","Folder","文件小助手 文件清理 占用"),
        new("repeat","重复文件","Folder","文件小助手 查重 去重"),
        new("cache","软件缓存","HardDrive","文件小助手 临时文件 清理"),
        new("wechat","微信与 QQ","MessageCircle","文件小助手 聊天资料"),
        new("move","搬家与恢复","ArrowUpRight","文件小助手 迁移 目录"),
        new("vault","清理暂存区","RotateCcw","文件小助手 还原 恢复"),
        new("startup","开机启动项","Monitor","系统工具箱 开机加速 自启"),
        new("popup","广告弹窗拦截","X","系统工具箱 弹窗管理"),
        new("journal","系统日志","Monitor","历史 开机 异常 维护 蓝屏 系统事件"),
        new("hardware","硬件概览","Cpu","电脑体检室 硬件检测 设备 配置 硬件信息"),
        new("unlock","文件粉碎与解锁","SlidersHorizontal","系统工具箱 文件占用 删除"),
        new("general","陪伴设置","Settings","性格 桌宠 大小 打盹 隐藏 开机自启动 登录启动"),
        new("actions","自主动作","Heart","龙龙 桌宠 陪伴 漫游"),
        new("guard-settings","接收守护","SlidersHorizontal","实时 目录 后台"),
        new("model","AI 设置","MessageCircle","API 模型 接口 聊天 服务商"),
        new("updates","软件更新","RotateCcw","升级 应用版本"),
        new("uninstall","卸载管理","Package","卸载 残留"),
        new("chat","和龙龙聊聊","MessageCircle","聊天 对话 问答 AI"),
        new("alerts","系统安全提醒","Bell","消息 通知 Windows 日志"),
        new("gentle","贴心守护模式","Moon","安全 提醒 通知"),
        new("light","点击星辉","Sparkles","水波 光晕 点击动效 特效 壁纸"),
        new("skins","换肤与角色","Wardrobe","背景 动态壁纸 背景音乐 BGM AI娘 签名 昵称 桌宠 导入")
    ];
    static Entry Find(string key)=>Entries.First(e=>e.Id==key);
    readonly U.Grid finder=new(){Visibility=W.Visibility.Collapsed,Background=Brush("#66030A17")};
    readonly U.TextBlock finderTitle=Type("全部功能",21,White,true);
    readonly U.TextBox query=new(){
        BorderThickness=new(0),Padding=new(0),Background=M.Brushes.Transparent,
        Foreground=M.Brushes.White,CaretBrush=M.Brushes.White,FontSize=15,
        VerticalContentAlignment=V.Center,MaxLength=50
    };
    readonly U.StackPanel rows=new();
    readonly U.ScrollViewer results=new(){VerticalScrollBarVisibility=U.ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=U.ScrollBarVisibility.Disabled};
    readonly List<(U.Button button,Entry entry)> matches=[];
    readonly U.TextBlock guide=Type("",12,Dim);
    U.Border inputBox,drawer;
    bool alerts;
    int selection;
    void BuildFinder(){
        frame.Children.Add(finder);
        results.Resources.Add(typeof(U.Primitives.ScrollBar),W.Markup.XamlReader.Parse("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ScrollBar">
          <Setter Property="Width" Value="9"/><Setter Property="Template"><Setter.Value>
            <ControlTemplate TargetType="ScrollBar">
              <Track x:Name="PART_Track" IsDirectionReversed="True" Orientation="Vertical">
                <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType="Thumb">
                  <Border Margin="2,0" CornerRadius="3" Background="#708DA5D8"/>
                </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
              </Track>
            </ControlTemplate>
          </Setter.Value></Setter>
        </Style>
        """));
        KeyboardNavigation.SetTabNavigation(finder,KeyboardNavigationMode.Cycle);
        finder.MouseLeftButtonDown+=(_,e)=>{if(e.OriginalSource==finder)CloseFinder();};
        var surface=new U.Grid();
        drawer=new U.Border{
            Width=512,Margin=new(0,32,36,32),MaxHeight=638,HorizontalAlignment=H.Right,VerticalAlignment=V.Center,
            BorderBrush=Brush("#505A74AE"),BorderThickness=new(1),CornerRadius=new(17),
            Background=Gradient("#FC1C2842","#FC0D1426",true),Padding=new(24,20,22,17),Child=surface
        };
        finder.Children.Add(drawer);
        surface.RowDefinitions.Add(new(){Height=W.GridLength.Auto});
        surface.RowDefinitions.Add(new(){Height=new(1,W.GridUnitType.Star)});
        surface.RowDefinitions.Add(new(){Height=W.GridLength.Auto});
        var top=Put(surface,new U.StackPanel());
        var head=Put(top,new U.Grid());
        Put(head,finderTitle,5);
        Put(head,Symbol("关闭  Esc","X",CloseFinder)).HorizontalAlignment=H.Right;
        var field=new U.Grid();
        Put(field,Ico("Search",18),14).HorizontalAlignment=H.Left;
        var placeholder=Put(field,Type("搜索功能，例如「启动项」",14,"#9BAACA"),44);
        Put(field,query,44,0,10);
        W.Automation.AutomationProperties.SetName(query,"搜索功能");
        query.TextChanged+=(_,_)=>{
            placeholder.Visibility=query.Text.Length==0?W.Visibility.Visible:W.Visibility.Collapsed;
            if(finder.IsVisible)FillResults();
        };
        inputBox=Put(top,new U.Border{Background=Brush("#60050B1D"),BorderBrush=Brush("#466480AF"),BorderThickness=new(1),Height=43,CornerRadius=new(9),Child=field},0,14,0,4);
        results.Content=rows;Put(surface,results,0,6);U.Grid.SetRow(results,1);
        Put(surface,guide,5,14);U.Grid.SetRow(guide,2);
    }
    void OpenFinder(bool messages){
        if(pure)Pure(false);
        drawer.Background=Sea?Gradient("#EB123D59","#EB04223C",true):Gradient("#FC1C2842","#FC0D1426",true);
        drawer.BorderBrush=Brush(Sea?"#8F9ECFDC":"#505A74AE");
        finderTitle.Foreground=Brush(Sea?Sand:White);finderTitle.FontFamily=new M.FontFamily(Sea?"KaiTi":"Microsoft YaHei UI");finderTitle.FontSize=Sea?28:21;
        inputBox.Background=Brush(Sea?"#77032035":"#60050B1D");
        inputBox.BorderBrush=Brush(Sea?"#649BD6DB":"#466480AF");
        guide.Foreground=Brush(Sea?"#CDEBF8":Dim);
        alerts=messages;
        finderTitle.Text=alerts?"消息与提醒":"全部功能";
        inputBox.Visibility=alerts?W.Visibility.Collapsed:W.Visibility.Visible;
        query.Clear();
        finder.Visibility=W.Visibility.Visible;
        sectorLayer.IsEnabled=landing.IsEnabled=workspace.IsEnabled=strip.IsEnabled=false;
        drawer.Height=alerts?340:Math.Min(638,Math.Max(395,frame.ActualHeight-66));
        FillResults();Fade(drawer);
        if(W.SystemParameters.ClientAreaAnimation){
            var slide=new M.TranslateTransform();drawer.RenderTransform=slide;
            slide.BeginAnimation(M.TranslateTransform.XProperty,new M.Animation.DoubleAnimation(28,0,TimeSpan.FromMilliseconds(260)){
                EasingFunction=new M.Animation.CubicEase{EasingMode=M.Animation.EasingMode.EaseOut}
            });
        }
        if(!alerts)query.Focus();
        else matches[0].button.Focus();
    }
    void CloseFinder(){
        if(finder.Visibility==W.Visibility.Collapsed)return;
        finder.Visibility=W.Visibility.Collapsed;
        sectorLayer.IsEnabled=landing.IsEnabled=workspace.IsEnabled=strip.IsEnabled=true;
        Keyboard.ClearFocus();
        if(sectorOpen)sectorLayer.Focus();
    }
    void FillResults(){
        rows.Children.Clear();matches.Clear();results.ScrollToHome();selection=-1;
        var term=query.Text.Trim();
        void Group(string title,IEnumerable<Entry> items){
            if(!items.Any())return;
            if(Sea){
                var band=Put(rows,new U.DockPanel(),6,15,8,5);
                var heading=Put(band,Type("✦   "+title,15,Sand,true));
                Put(band,new U.Border{Height=1,Background=Gradient("#93FFDD94","#00FFDD94")},12);
            }else Put(rows,Type(title,12,"#ABBDE5",true),6,10,0,4);
            var grid=Put(rows,new U.Primitives.UniformGrid{Columns=alerts?1:2});
            foreach(var info in items){
                string label=info.Id switch{
                    "hardware" or "repair" or "journal"=>LocalLabel(ParentPage(info.Id))+" › "+info.Name,
                    "tools" or "files" or "market" or "health" or "procs" or "well" or "guard" or "aid" or "netperm" or "drivers" when term.Length==0=>LocalLabel(info.Id),
                    "chat" when !alerts=>"和"+appearance.Name+"聊聊",
                    "gentle"=>info.Name+(GentleMode.Active?" · 开":" · 关"),
                    "light"=>info.Name+(lights?" · 开":" · 关"),
                    "chat" when alerts=>"待处理文件　"+(Receive.Live?.Pending.Count??0),
                    _=>info.Name};
                var line=Caption(info.Icon,label,Sea?15:14);
                var b=Put(grid,KeyButton(label,line,()=>RunEntry(info),double.NaN,39),1,1,2,1);
                b.HorizontalContentAlignment=H.Left;b.Padding=new(9,0,0,0);
                int index=matches.Count;
                b.GotKeyboardFocus+=(_,_)=>Highlight(index);
                matches.Add((b,info));
            }
        }
        if(alerts){
            Group("本机提醒",new[]{"chat","alerts","inbox","gentle"}.Select(Find));
            guide.Text="系统记录和管家的文件提醒分别查看";
        }else if(term.Length>0){
            var words=term.Split(' ',StringSplitOptions.RemoveEmptyEntries);
            var entries=Entries.Where(e=>words.All(word=>(e.Name+" "+e.Terms+" "+e.Id+" "+LocalLabel(e.Id)).Contains(word,StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(e=>e.Name.StartsWith(term,StringComparison.OrdinalIgnoreCase)).ToList();
            Group("搜索结果",entries);
            if(entries.Count==0)Put(rows,Type("没有匹配的功能，试试「文件」或「网络」。",14,Dim),6,24);
        }else{
            Group("最近使用",recent.Where(id=>ParentPage(id)==null).Select(Find));
            for(int i=0;i<modules.Length;i++){
                var routes=modules[i].Pages;
                Group(modules[i].Title,routes.Where(x=>ParentPage(x)==null).Select(Find));
            }
            Group("消息与偏好",new[]{"chat","gentle","light"}.Select(Find));
        }
        if(!alerts)guide.Text="↑ ↓ 选择　　Enter 打开　　Esc 返回";
        if(matches.Count>0)Highlight(0);
    }
    void Highlight(int index){
        if(matches.Count==0)return;
        if(selection>=0)matches[selection].button.Background=M.Brushes.Transparent;
        selection=Math.Clamp(index,0,matches.Count-1);
        var item=matches[selection].button;
        item.Background=Sea?Gradient("#8F487E95","#2B88CAED"):Brush("#554F679F");
        if(item.IsLoaded)item.BringIntoView();
    }
    void FinderKeys(KeyEventArgs e){
        if(matches.Count==0)return;
        if(e.Key==Key.Up||e.Key==Key.Down){
            Highlight(selection+(e.Key==Key.Up?-1:1));
            if(!query.IsKeyboardFocused)matches[selection].button.Focus();
        }else if(e.Key==Key.Enter && query.IsKeyboardFocused)RunEntry(matches[selection].entry);
        else return;
        e.Handled=true;
    }
    void RunEntry(Entry item){
        if(item.Id=="light"){
            lights=!lights;
            var button=matches.First(m=>m.entry.Id==item.Id).button;
            button.Content=Caption(item.Icon,item.Name+(lights?" · 开":" · 关"));return;
        }
        var source=matches.FirstOrDefault(m=>m.entry==item).button?.Content as U.StackPanel;
        W.Point? point=source?.Children.Count>0?CenterOf((W.FrameworkElement)source.Children[0]):null;
        CloseFinder();
        if(sectorOpen&&item.Id is "chat" or "alerts" or "gentle")CloseSectors();
        switch(item.Id){
            case "skins":OpenWardrobe();break;
            case "chat":Chat();break;
            case "alerts":ProtectionInbox.Show();break;
            case "gentle":if(!GentleMode.Busy)GentleMode.Toggle();break;
            default:EnterTool(item.Id,point);break;
        }
    }
}
