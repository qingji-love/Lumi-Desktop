using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using H=System.Windows.HorizontalAlignment;
using V=System.Windows.VerticalAlignment;
using System.Windows.Input;
using System.Globalization;

sealed partial class Nest {
    public Action<CompanionSkin> SkinApplied;
    readonly U.TextBlock brandText=Type("小龙娘管家",18,White,true),songName=Type("银河余音",15,White,true);
    readonly U.TextBlock coverText=Type("LUMI",76,White,false,"Times New Roman");
    readonly U.Grid wardrobe=new(){Visibility=W.Visibility.Collapsed,Background=Brush("#17020308")};
    readonly U.TextBlock roleIndex=Type("",12,Dim),sourceNote=Type("",12,Dim);
    readonly U.Image portrait=new(){Width=53,Height=53,Stretch=M.Stretch.Uniform};
    readonly U.TextBox roleName=Edit(16),appName=Edit(24),headline=Edit(24),signs=Edit(4000,true);
    readonly U.TextBlock backdropLabel=Type("",13),musicLabel=Type("",13);
    readonly U.TextBlock signCount=Type("",12,Dim);
    readonly U.TextBlock packLabel=Type("",12,Dim);
    readonly U.TextBlock exportText=Type("导出动作包",13,Ice);
    U.Button restoreGem,previewRole;
    static readonly string[] Voices=["温柔","俏皮","沉静"];
    readonly U.TextBlock voice=Type("",13,Ice);
    U.Button skinButton,chatButton,removeRole,prevRole,nextRole,audition,clearMusic,clearArt;
    U.Border sheet;
    U.ScrollViewer skinScroll;
    SkinBook savedSkins,editing;
    CompanionSkin appearance=new();
    int signatureHour=-1;
    DateTime nextSignature;
    bool syncingSkin,savingSkin,wasMuted,wasPlaying;
    string skinFolder;
    static U.TextBox Edit(int length,bool multi=false){
        var box=new U.TextBox{
            MaxLength=length,Foreground=M.Brushes.White,CaretBrush=M.Brushes.White,Background=Brush("#B30B1428"),
            BorderThickness=new(0),SelectionBrush=Brush("#758DD6"),Padding=new(8,5,8,5),FontSize=14,
            AcceptsReturn=multi,TextWrapping=multi?W.TextWrapping.Wrap:W.TextWrapping.NoWrap,
            VerticalContentAlignment=multi?V.Top:V.Center,Height=multi?112:32,
            VerticalScrollBarVisibility=multi?U.ScrollBarVisibility.Auto:U.ScrollBarVisibility.Disabled
        };
        return box;
    }
    static U.Border Field(U.TextBox box,string name){
        W.Automation.AutomationProperties.SetName(box,name);
        var frame=new U.Border{CornerRadius=new(6),Background=box.Background,Child=box,BorderThickness=new(1),BorderBrush=Brush("#38677BAD")};
        box.Background=M.Brushes.Transparent;
        box.GotKeyboardFocus+=(_,_)=>frame.BorderBrush=Brush("#B0BCF4");
        box.LostKeyboardFocus+=(_,_)=>frame.BorderBrush=Brush("#38677BAD");
        return frame;
    }
    void BuildWardrobe(){
        frame.Children.Add(wardrobe);
        wardrobe.Resources[typeof(U.Primitives.ScrollBar)]=(W.Style)W.Markup.XamlReader.Parse("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ScrollBar">
          <Setter Property="Width" Value="11"/>
          <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ScrollBar">
            <Grid Background="Transparent" Margin="1,4">
              <Track x:Name="PART_Track" Orientation="Vertical" IsDirectionReversed="True">
                <Track.DecreaseRepeatButton><RepeatButton Opacity="0" Command="ScrollBar.PageUpCommand"/></Track.DecreaseRepeatButton>
                <Track.Thumb><Thumb Cursor="Hand"><Thumb.Template><ControlTemplate TargetType="Thumb">
                  <Border Margin="2,0" Background="#788FAEDC" CornerRadius="3"/>
                </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
                <Track.IncreaseRepeatButton><RepeatButton Opacity="0" Command="ScrollBar.PageDownCommand"/></Track.IncreaseRepeatButton>
              </Track>
            </Grid>
          </ControlTemplate></Setter.Value></Setter>
        </Style>
        """);
        KeyboardNavigation.SetTabNavigation(wardrobe,KeyboardNavigationMode.Cycle);
        var body=new U.Grid();
        sheet=Put(wardrobe,new U.Border{
            Width=428,MaxHeight=668,CornerRadius=new(18),Padding=new(23,17,22,18),
            BorderBrush=Brush("#626F87B3"),BorderThickness=new(1),Child=body,
            Background=Gradient("#FC192641","#FC0E162A",true),HorizontalAlignment=H.Right
        },0,19,23,19);
        body.RowDefinitions.Add(new(){Height=W.GridLength.Auto});
        body.RowDefinitions.Add(new(){Height=new(1,W.GridUnitType.Star)});
        body.RowDefinitions.Add(new(){Height=W.GridLength.Auto});
        var heading=Put(body,new U.Grid(),0,0,0,10);
        Put(heading,Type("换肤与角色",21,White,true));
        Put(heading,Symbol("取消  Esc","X",CancelWardrobe)).HorizontalAlignment=H.Right;
        var form=new U.StackPanel();
        skinScroll=Put(body,new U.ScrollViewer{Content=form,HorizontalScrollBarVisibility=U.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility=U.ScrollBarVisibility.Auto});
        U.Grid.SetRow(skinScroll,1);
        var pack=Put(form,Line(),0,0,0,8);
        Put(pack,KeyButton("导入主题，预览后保存",Type("导入主题",14,White,true),ImportTheme,102,34)).Background=Brush("#405995D0");
        Put(pack,KeyButton("仅导出外观和音乐，不含角色与签名",Type("导出主题",13,Ice),ExportTheme,99,34),6);
        Put(pack,KeyButton("配置表与主题包示例",Type("主题配置表 ↗",13,Ice),ThemeGuide,126,34),8);
        Put(form,Type("导出不含角色与签名。导入后点「保存并应用」。",12,Dim),0,0,0,10);
        if(KiyohimeRuntime.Installed)Put(form,KeyButton("切换清姬专属主题",Type("切换至清姬 · 专属主题",14,Ice),KiyohimeRuntime.Resume,212,34));
        Closed+=(_,_)=>ClearThemes();
        var roles=Put(form,new U.Grid());
        var meta=Put(roles,Line());meta.HorizontalAlignment=H.Left;
        Put(meta,Type("AI 伙伴",14,Ice,true));Put(meta,roleIndex,10);
        var actions=Put(roles,Line());actions.HorizontalAlignment=H.Right;
        removeRole=Put(actions,KeyButton("删除当前角色",Type("删除",13,"#FFB7BF"),DeleteRole,45,30));
        Put(actions,KeyButton("导出当前角色的动作和素材",exportText,ExportRole,83,30),1,0,6);
        var plus=Line();Put(plus,Ico("Plus",15));Put(plus,Type("导入角色",13,Ice),5);
        Put(actions,KeyButton("导入动作包（.lumipet 或 .zip）或单张 PNG",plus,ImportRole,96,30)).Background=Brush("#33557CC0");
        var profile=Put(form,new U.DockPanel(),0,5,0,2);
        U.Button Arrow(bool forward){
            var icon=Ico("ChevronRight",17);
            if(!forward){icon.RenderTransformOrigin=new(.5,.5);icon.RenderTransform=new M.RotateTransform(180);}
            return KeyButton(forward?"下一位角色":"上一位角色",icon,()=>ChangeRole(forward?1:-1),26,38);
        }
        prevRole=Put(profile,Arrow(false));Put(profile,portrait,3,0,3);nextRole=Put(profile,Arrow(true));
        var voiceBox=Put(profile,KeyButton("切换聊天语气",voice,CycleVoice,81,33),8);
        voiceBox.Background=Brush("#294D688E");U.DockPanel.SetDock(voiceBox,U.Dock.Right);
        Put(profile,Field(roleName,"AI 伙伴昵称"),4).VerticalAlignment=V.Center;
        var detail=Put(form,new U.DockPanel(),1,0,0,0);
        previewRole=Put(detail,KeyButton("在这里试播角色动作",Type("试动作  ›",13,Ice,true),TogglePetStage,74,29));
        U.DockPanel.SetDock(previewRole,U.Dock.Right);
        restoreGem=Put(detail,KeyButton("重新添加内置的 Gemini 娘",Type("找回哈基米",12,Ice),RestoreGemini,78,29));
        U.DockPanel.SetDock(restoreGem,U.Dock.Right);
        Put(detail,packLabel);
        Closed+=(_,_)=>ClosePetStage();
        void RuleLine()=>Put(form,new U.Border{Height=1,Background=Brush("#354E6691")},0,12,0,11);
        RuleLine();
        var titles=Put(form,new U.Primitives.UniformGrid{Columns=2});
        void Column(U.TextBox box,string label,bool right){
            var column=Put(titles,new U.StackPanel(),right?6:0,0,right?0:6);
            Put(column,Type(label,13,Dim),1,0,0,6);Put(column,Field(box,label));
        }
        Column(appName,"管家名称 · 含进程列表",false);
        appName.ToolTip="随当前角色保存。Windows 可执行文件名保持 Lumi.exe。";Column(headline,"首页大字",true);
        Put(form,Type("改名会同步窗口、托盘和管家内的进程列表。",12,Dim),1,7);
        Put(form,Type("Windows 任务管理器仍显示 Lumi.exe，以免影响自启动和卸载。",11,Dim),1,3);
        var sig=Put(form,new U.Grid(),0,10,0,5);
        var status=Put(sig,Line());status.HorizontalAlignment=H.Left;
        Put(status,Type("问候与签名",14,Ice,true));Put(status,signCount,9);
        Put(sig,KeyButton("预览下一句",Type("换一句",13,Ice),()=>UpdateGreeting(true),66,27)).HorizontalAlignment=H.Right;
        Put(form,Field(signs,"签名，每行一句"));
        Put(form,Type("每行一句，自动轮换。{问候} 会随时段改变。",12,Dim),1,6);
        RuleLine();
        void MediaRow(bool music,U.TextBlock label,out U.Button clear){
            var row=Put(form,new U.DockPanel(),0,0,0,5);
            string name=music?"背景音乐":"首页背景";
            Put(row,Ico(music?"Music2":"Image",17),1,0,9);
            Put(row,Type(name,13,Ice,true),0,0,8);
            clear=Put(row,Symbol(music?"移除音乐，使用视频原声":"还原内置动态壁纸","X",()=>Attach("",music),27));
            U.DockPanel.SetDock(clear,U.Dock.Right);
            var pick=Put(row,KeyButton("导入"+name,Type("导入",13,Ice),()=>ImportFile(music),51,30),4,0,2);
            pick.Background=Brush("#33557CC0");U.DockPanel.SetDock(pick,U.Dock.Right);
            label.TextTrimming=W.TextTrimming.CharacterEllipsis;
            row.Children.Add(label);
        }
        MediaRow(false,backdropLabel,out clearArt);
        MediaRow(true,musicLabel,out clearMusic);
        var bottom=Put(form,new U.DockPanel());
        audition=Put(bottom,Symbol("试听或静音","VolumeX",Audition,30));U.DockPanel.SetDock(audition,U.Dock.Right);
        var desc=Put(bottom,Type("背景支持图片或视频。导入音乐后替换视频原声。",12,Dim));
        desc.TextWrapping=W.TextWrapping.Wrap;
        var footer=Put(body,new U.StackPanel(),0,7);U.Grid.SetRow(footer,2);
        sourceNote.TextWrapping=W.TextWrapping.Wrap;Put(footer,sourceNote,0,0,0,10);
        var buttons=Put(footer,new U.Grid());
        Put(buttons,KeyButton("恢复当前角色的默认外观",Type("恢复默认",13,Dim),ResetAppearance,80,37)).HorizontalAlignment=H.Left;
        var end=Put(buttons,Line());end.HorizontalAlignment=H.Right;
        Put(end,KeyButton("取消",Type("取消",14,Ice),CancelWardrobe,66,37));
        var save=Put(end,KeyButton("保存并应用",Type("保存并应用",14,"#111B36",true),async()=>await SaveWardrobe(),117,37),7);
        save.Background=Gradient("#DFE5FF","#B7C8FF");
        wardrobe.MouseLeftButtonDown+=(_,e)=>{if(e.OriginalSource==wardrobe)CancelWardrobe();};
        foreach(var edit in new[]{roleName,headline,appName,signs})edit.TextChanged+=(_,_)=>EditChanged();
        skinFolder=Environment.GetCommandLineArgs().Contains("--orbit-check")?
            Path.Combine(Path.GetTempPath(),"LumiWardrobeCheck-"+Guid.NewGuid().ToString("N")):SkinBook.Root;
        savedSkins=SkinBook.Load(skinFolder);
        ApplyAppearance(savedSkins.Current,true);
    }

    readonly Queue<string> greetings=new();
    void UpdateGreeting(bool advance){
        var now=DateTime.Now;
        if(!advance&&now<nextSignature&&signatureHour==now.Hour)return;
        if(signatureHour!=now.Hour)greetings.Clear();
        if(greetings.Count==0){
            var pool=Enumerable.Range(0,Math.Max(1,appearance.Signatures().Length))
                .Select(i=>appearance.Signature(i,now.Hour)).Distinct().ToArray();
            Random.Shared.Shuffle(pool);
            if(pool.Length>1&&pool[0]==signatureLine)(pool[0],pool[1])=(pool[1],pool[0]);
            foreach(var value in pool)greetings.Enqueue(value);
        }
        var line=greetings.Dequeue();
        greeting.ToolTip=line;
        if(line!=signatureLine||advance)Speak(line);
        signatureHour=now.Hour;nextSignature=now.AddSeconds(45);
    }
    void ApplyAppearance(CompanionSkin person,bool sources){
        appearance=person;refreshHand?.Invoke();
        TaskLoad.ManagerName=person.Brand;processes?.RefreshName?.Invoke();
        brandText.Text=person.Brand;brandText.ToolTip=person.Brand;
        Title=person.Brand+" · "+(person.Title=="LUMI"?"银河余音":person.Title)+"  1.1.1";
        chatButton.ToolTip="和"+person.Name+"聊聊";
        W.Automation.AutomationProperties.SetName(chatButton,(string)chatButton.ToolTip);
        coverText.Text=person.Title;
        coverText.FontFamily=new M.FontFamily(person.Title.Any(c=>c>127)?"Microsoft YaHei UI":"Times New Roman");
        signatureHour=-1;UpdateGreeting(false);
        if(!sources)return;
        PaintTheme();
        sky.SetSources(person.Background,person.Music);
        songName.Text=person.Music!=""?SkinBook.Label(person.Music):person.Background!=""?SkinBook.Label(person.Background):"银河余音";
        songName.ToolTip=songName.Text;
        RefreshControls();
    }
    internal void ShowWardrobe(){if(!savingSkin)OpenWardrobe();}
    void OpenWardrobe(){
        if(wardrobe.IsVisible)return;
        CloseFinder();if(pure)Pure(false);
        if(!home)Navigate("home");
        wasMuted=sky.Muted;wasPlaying=sky.PlaybackRequested;
        editing=savedSkins.Draft();
        stripRight.Visibility=W.Visibility.Hidden;
        wardrobe.Visibility=W.Visibility.Visible;
        landing.IsEnabled=strip.IsEnabled=false;
        LoadFields();Fade(sheet);Settle(sheet,20,0,245);
        Keyboard.Focus(roleName);
    }
    void LoadFields(){
        ClosePetStage();
        var p=editing.Current;
        syncingSkin=true;
        roleName.Text=p.Name;appName.Text=p.Brand;headline.Text=p.Title;signs.Text=p.Lines;
        syncingSkin=false;
        roleIndex.Text=(editing.Index+1)+" / "+editing.People.Count;
        prevRole.IsEnabled=nextRole.IsEnabled=editing.People.Count>1;
        removeRole.Visibility=editing.Index>0?W.Visibility.Visible:W.Visibility.Collapsed;
        try{portrait.Source=SkinBook.Portrait(p.Avatar,130);}catch{portrait.Source=null;}
        portrait.ToolTip=p.Avatar switch{""=>"内置小龙娘",PetArchive.Gemini=>"内置 Gemini 娘",_=>SkinBook.Label(p.Avatar)};
        string mode=p.Style=="frames"?"PNG 逐帧":p.Layout==1?"Gemini 娘 · 分层":"Lumi · 分层";
        packLabel.Text=p.IsImage?"单张 PNG  ·  基础互动":mode+"  ·  "+System.Numerics.BitOperations.PopCount((uint)p.AvailableActions)+" 个自主动作";
        restoreGem.Visibility=editing.People.Any(role=>role.Avatar==PetArchive.Gemini)?W.Visibility.Collapsed:W.Visibility.Visible;
        exportText.Text=p.IsImage?"导出图片":"导出动作包";
        previewRole.IsEnabled=portrait.Source!=null;
        voice.Text=Voices[p.Voice]+"  ↻";
        signCount.Text=p.Signatures().Length+" 句";
        backdropLabel.Text=p.Background==""?"银河余音 · 动态":SkinBook.Label(p.Background);
        musicLabel.Text=p.Music==""?(p.Background!=""&&!SkinBook.Local(p.Background,".mp4;.wmv")?"未选择":"使用视频原声"):SkinBook.Label(p.Music);
        backdropLabel.ToolTip=backdropLabel.Text;musicLabel.ToolTip=musicLabel.Text;
        clearArt.IsEnabled=p.Background!="";clearMusic.IsEnabled=p.Music!="";
        ApplyAppearance(p,true);
    }
    void EditChanged(){
        if(syncingSkin||editing==null)return;
        var p=editing.Current with{Name=roleName.Text.Trim(),Brand=appName.Text.Trim(),Title=headline.Text.Trim(),Lines=signs.Text};
        editing.People[editing.Index]=p;
        ApplyAppearance(p,false);signCount.Text=p.Signatures().Length+" 句";
        if(signs.IsKeyboardFocused){
            int signatureIndex=signs.Text[..Math.Min(signs.CaretIndex,signs.Text.Length)].Count(c=>c=='\n');
            var preview=appearance.Signature(signatureIndex,DateTime.Now.Hour);greeting.ToolTip=preview;Speak(preview);
        }
    }
    void UpdateSourceState(){
        audition.IsEnabled=sky.HasSound;
        if(audition.Tag is not bool last||last!=sky.Muted){
            audition.Tag=sky.Muted;audition.Content=Ico(sky.Muted?"VolumeX":"Volume2",17);
        }
        bool error=sky.SourceError!=""||portrait.Source==null;
        sourceNote.Foreground=Brush(error?"#FFB7BF":Dim);
        sourceNote.Text=sky.SourceError!=""?sky.SourceError:portrait.Source==null?"找不到角色图片，请重新导入或删除。":
            "角色支持 .lumipet、含 pet.json 的 ZIP 和单张 PNG。";
    }
    void Audition(){
        if(!sky.PlaybackRequested)sky.RestorePlayback(true,false);
        else sky.ToggleMute();
        UpdateSourceState();
    }
    void CycleVoice(){
        int next=(editing.Current.Voice+1)%Voices.Length;
        editing.People[editing.Index]=editing.Current with{Voice=next};voice.Text=Voices[next]+"  ↻";
    }
    void ChangeRole(int step){
        int n=editing.People.Count;
        editing.Index=(editing.Index+n+step)%n;
        LoadFields();
    }
    void Attach(string file,bool music){
        editing.People[editing.Index]=music?editing.Current with{Music=file}:editing.Current with{Background=file};
        LoadFields();
    }
    string PickAsset(string title,string types){
        var mask="*"+types.Replace(";",";*");
        var open=new Microsoft.Win32.OpenFileDialog{Title=title,Filter=title+" ("+mask+")|"+mask,CheckFileExists=true};
        if(open.ShowDialog(this)!=true)return null;
        if(SkinBook.Local(open.FileName,types))return open.FileName;
        W.MessageBox.Show(this,"请选择支持的本机文件。",title);return null;
    }
    void ImportFile(bool music){
        var file=PickAsset(music?"导入背景音乐":"导入静态图片或动态壁纸",music?SkinBook.Audio:SkinBook.Pictures);
        if(file!=null)Attach(file,music);
    }
    static CompanionSkin ReadRole(string path){
        if(PetArchive.IsPackage(path))return new PetArchive(path).Inspect(path);
        using var probe=new ImportedPet(path);
        var name=Path.GetFileNameWithoutExtension(path).Trim();
        if(name.Length==0||name.Length>12)name="新伙伴";
        return CompanionSkin.Imported(name,path);
    }
    void AddRole(CompanionSkin role){
        editing.People.Add(role);
        editing.Index=editing.People.Count-1;LoadFields();
        roleName.Focus();roleName.SelectAll();
    }
    void RestoreGemini()=>AddRole(CompanionSkin.Gemini());
    async void ImportRole(){
        var pick=new Microsoft.Win32.OpenFileDialog{
           Title="导入角色 · 动作包或单张图片",
           Filter="全部支持的角色|*.lumipet;*.zip;*.png|完整动作包|*.lumipet;*.zip|单张图片|*.png",
           CheckFileExists=true
        };
        if(pick.ShowDialog(this)!=true)return;
        var path=pick.FileName;
        if(!SkinBook.Local(path,PetArchive.Extensions)){W.MessageBox.Show(this,"请选本机的 .lumipet、.zip 或 PNG。");return;}
        ClosePetStage();savingSkin=true;sheet.IsEnabled=false;sourceNote.Text="正在检查动作和角色素材…";
        try{
            var person=await Task.Run(()=>ReadRole(path));
            if(!IsLoaded)return;
            sheet.IsEnabled=true;
            AddRole(person);
        }catch(Exception error){
            if(IsLoaded)W.MessageBox.Show(this,error is InvalidDataException?error.Message:"请检查动作清单、素材格式和文件完整性。单张 PNG 的长边不能超过 8192 像素。","无法导入角色");
        }finally{sheet.IsEnabled=true;savingSkin=false;if(IsLoaded)UpdateSourceState();}
    }
    async void ExportRole(){
        var person=editing.Current;
        var name=new string(person.Name.Where(c=>!Path.GetInvalidFileNameChars().Contains(c)).ToArray());
        var save=new Microsoft.Win32.SaveFileDialog{Title="导出当前角色",FileName=name,
            DefaultExt=person.IsImage?".png":".lumipet",Filter=person.IsImage?"PNG 图片|*.png":"Lumi 动作包|*.lumipet|ZIP 动作包|*.zip"};
        if(save.ShowDialog(this)!=true)return;
        if(!SkinBook.Local(save.FileName,person.IsImage?".png":".lumipet;.zip")||string.IsNullOrWhiteSpace(name)
            ||save.FileName.StartsWith(skinFolder+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)){
            W.MessageBox.Show(this,"请填写角色昵称，并选择管家素材库外的本机路径。");return;
        }
        savingSkin=true;sheet.IsEnabled=false;sourceNote.Text="正在导出…";
        try{
            string output=save.FileName;
            await Task.Run(()=>PetArchive.Export(person,output));
            if(IsLoaded)W.MessageBox.Show(this,"已导出到 "+output+"。\n不包含首页壁纸、音乐或聊天记录。","导出完成");
        }catch(Exception){if(IsLoaded)W.MessageBox.Show(this,"请检查原文件是否可用，或另选一个保存位置。","导出失败");}
        finally{sheet.IsEnabled=true;savingSkin=false;if(IsLoaded)UpdateSourceState();}
    }
    void DeleteRole(){
        if(editing.Index==0)return;
        if(W.MessageBox.Show(this,"删除「"+editing.Current.Name+"」和它的换肤配置？保存后移除管家内不再使用的素材副本，原始文件会保留。"+(editing.Current.Avatar==PetArchive.Gemini?"\n之后可以点「找回哈基米」重新添加。":""),"删除角色",W.MessageBoxButton.YesNo,W.MessageBoxImage.Question,W.MessageBoxResult.No)!=W.MessageBoxResult.Yes)return;
        editing.Remove(editing.Index);LoadFields();
    }
    void ResetAppearance(){
        var current=editing.Current;
        editing.People[editing.Index]=current.Avatar switch{
            ""=>new(),PetArchive.Gemini=>CompanionSkin.Gemini(),
            _=>CompanionSkin.Imported(current.Name,current.Avatar) with{Style=current.Style,Actions=current.Actions}
        };
        LoadFields();
    }
    void CancelWardrobe(){
        if(savingSkin)return;
        sky.RestorePlayback(wasPlaying,wasMuted);
        CloseWardrobe();
    }
    void CloseWardrobe(){
        ClosePetStage();
        wardrobe.Visibility=W.Visibility.Collapsed;landing.IsEnabled=strip.IsEnabled=true;
        stripRight.Visibility=W.Visibility.Visible;
        editing=null;Keyboard.ClearFocus();
        ApplyAppearance(savedSkins.Current,true);
        ClearThemes();Shimmer();Speak(signatureLine);
    }
    async Task SaveWardrobe(){
        if(savingSkin||editing==null)return;
        int incomplete=editing.People.FindIndex(p=>string.IsNullOrWhiteSpace(p.Name)||string.IsNullOrWhiteSpace(p.Brand)||string.IsNullOrWhiteSpace(p.Title));
        if(incomplete>=0){
            editing.Index=incomplete;LoadFields();
            W.MessageBox.Show(this,"请填好伙伴昵称、管家名称和首页大字。","换肤与角色");return;
        }
        if(portrait.Source==null||sky.SourceError!=""){W.MessageBox.Show(this,"请先移除或替换不可用的素材。","换肤与角色");return;}
        savingSkin=true;sheet.IsEnabled=false;sourceNote.Text="正在保存本机素材…";
        try{
            var previous=savedSkins;
            var updated=await Task.Run(()=>editing.Store(skinFolder));
            savedSkins=updated;CloseWardrobe();
            Describe();SkinApplied?.Invoke(updated.Current);
            previous.PruneRemoved(updated,skinFolder);
        }catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException or System.Text.Json.JsonException){
            W.MessageBox.Show(this,"无法保存。请检查素材是否仍在原位置，以及本机可用空间。","换肤与角色");
        }finally{sheet.IsEnabled=true;savingSkin=false;}
    }
}
