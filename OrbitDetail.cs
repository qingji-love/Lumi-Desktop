using W=System.Windows;
using U=System.Windows.Controls;
using M=System.Windows.Media;
using System.Windows.Input;

sealed partial class Nest {
    U.Grid detailLayer;
    U.ScrollViewer detailFit;
    W.IInputElement detailReturn;
    string originalCrumb;
    void ShowDetail(string id){
        detailReturn=Keyboard.FocusedElement;
        originalCrumb=crumb.Text;
        crumb.Text=LocalLabel(current)+"   ›   "+Find(id).Name;
        current=id;
        if(id=="journal")journal.Show(wellness.Snapshot);
        var veil=detailLayer=new U.Grid{Background=Brush("#87030B19")};
        if(appearance.Theme is {} t)veil.Children.Add(new U.Border{Background=ThemeImage(t.Detail),Opacity=.5,IsHitTestVisible=false});
        veil.Resources=root.Resources;
        KeyboardNavigation.SetTabNavigation(veil,KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetControlTabNavigation(veil,KeyboardNavigationMode.Cycle);
        var fit=detailFit=Put(veil,new U.ScrollViewer{VerticalScrollBarVisibility=U.ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=U.ScrollBarVisibility.Auto,HorizontalContentAlignment=W.HorizontalAlignment.Center,VerticalContentAlignment=W.VerticalAlignment.Center,FontSize=15},34,52,34,32);
        var glass=new U.Border{
            Background=Gradient("#F1213850","#F50C1729",true),CornerRadius=new(21),
            BorderBrush=Gradient(appearance.Theme?.Accent??"#ACD5F4FF","#33628FBD",true),BorderThickness=new(1),
            Padding=new(30,12,30,24)};
        fit.Content=glass;
        var stack=new U.StackPanel();glass.Child=stack;
        var bar=Put(stack,new U.Grid(),0,0,0,14);
        var title=Put(bar,Line());
        title.HorizontalAlignment=W.HorizontalAlignment.Left;
        Put(title,Ico("Sparkles",15,Ice));
        Put(title,Type(LocalLabel(ParentPage(id))+"    /    "+Find(id).Name,13,Ice),10);
        var close=Put(bar,Symbol("关闭浮窗   Esc","X",Back));
        close.HorizontalAlignment=W.HorizontalAlignment.Right;
        Put(stack,new U.Border{Height=1,Background=Gradient("#668ECBFF","#128ECBFF")},0,0,0,18);
        stack.Children.Add(id switch{"journal"=>journal,"hardware"=>hardware,_=>repair});
        veil.MouseLeftButtonDown+=(_,e)=>{if(e.OriginalSource==veil){e.Handled=true;Back();}};
        frame.Children.Insert(frame.Children.IndexOf(musicPill)+1,veil);
        Blend(veil,1,205,start:0);Settle(fit,0,15,295);
        if(IsActive)close.Focus();
    }
    void HideDetail(){
        current=ParentPage(current);crumb.Text=originalCrumb;
        var stack=(U.StackPanel)((U.Border)detailFit.Content).Child;
        stack.Children.RemoveAt(stack.Children.Count-1);
        frame.Children.Remove(detailLayer);detailLayer=null;detailFit=null;
        if(IsActive&&detailReturn is W.UIElement item&&item.IsVisible)item.Focus();
        detailReturn=null;
    }
}
