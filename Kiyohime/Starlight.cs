using W=System.Windows;
using M=System.Windows.Media;
using A=System.Windows.Media.Animation;
using System.Globalization;

sealed partial class Nest {
    readonly W.Threading.DispatcherTimer typing=new();
    string signatureLine="";
    int[] letters=[];
    int typed;
    void Speak(string line){
        typing.Stop();signatureLine=line;
        if(Sea&&homeTalk!=null){scene=0;homeTalk.Tell(line);return;}
        W.Automation.AutomationProperties.SetName(greeting,line);
        if(!AnimateShell||!greeting.IsVisible||wardrobe.IsVisible||line.Length==0){
            greeting.Text=line;return;
        }
        letters=StringInfo.ParseCombiningCharacters(line);
        typed=0;greeting.Text="";typing.Interval=TimeSpan.FromMilliseconds(150);typing.Start();
    }
    void TypeNext(){
        if(typed>=letters.Length||!AnimateShell){
            typing.Stop();greeting.Text=signatureLine;return;
        }
        int end=++typed==letters.Length?signatureLine.Length:letters[typed];
        var text=signatureLine[..end];
        greeting.Text=text+"▏";
        int pause="，。？！…,.?!、；".Contains(text[^1])?240:0;
        typing.Interval=TimeSpan.FromMilliseconds(typed==letters.Length?420:92+typed*17%44+pause);
    }
    void Shimmer(){
        if(!AnimateShell)return;
        var pass=new M.TranslateTransform(-1,0);
        var glow=new M.LinearGradientBrush{StartPoint=new(0,0),EndPoint=new(1,.2),RelativeTransform=pass};
        foreach(var (p,c) in new[]{(0d,"#F6F8FF"),(.28,"#F6F8FF"),(.43,"#C3B6FF"),(.5,"#FFFFFF"),(.60,"#B7EDFF"),(.73,"#F6F8FF"),(1d,"#F6F8FF")})
            glow.GradientStops.Add(new(Brush(c).Color,p));
        coverText.Foreground=glow;
        pass.BeginAnimation(M.TranslateTransform.XProperty,new A.DoubleAnimation(-1,1,TimeSpan.FromMilliseconds(1850)){
            EasingFunction=new A.SineEase{EasingMode=A.EasingMode.EaseInOut}});
        coverText.BeginAnimation(W.UIElement.OpacityProperty,new A.DoubleAnimation(.25,1,TimeSpan.FromMilliseconds(540)));
    }
}
