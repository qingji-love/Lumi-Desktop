using W=System.Windows;

sealed partial class Nest {
    internal async Task CheckSectors(Action<bool,string> require,Func<string,int,Task> capture){
        var savedWidth=Width;
        var savedHeight=Height;
        var savedRecent=recent.ToArray();
        int savedIndex=sectorIndex;
        try{
            double start=sky.Fraction;
            WakePrism();await capture("raise",1550);
            require(sky.Playing&&sky.Fraction>start,"Soundtrack advances during hand lift");
            require(sectorOpen&&(!AnimateShell||awake&&still.Source!=null),"Hand lift");
            await capture("ready",2340);
            require(!playing&&still.Source!=null,"Crystal ready");
            var phase=pulse.Phase;var pos=idlePosition;
            await capture("glow",965);
            require(!AnimateShell||pulse.Phase>phase&&idlePosition!=pos&&coreButton.IsVisible&&coreButton.ToolTip==null,"Animated prism without prompt");
            Back();await Task.Delay(380);
            require(retracting&&handFrame<handFrames.Count-2&&handFrame>0,"Reverse from idle");
            await capture("return",125);await Task.Delay(3700);
            require(!sectorOpen&&!retracting&&handFrame==0,"Retract to first frame");
            WakePrism();await Task.Delay(3970);
            coreButton.RaiseEvent(new W.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            await capture("prism",970);
            require(!shimmer.IsVisible&&!awake,"Stone opens orbit and stops idle");
            require(sky.Playing&&sky.Fraction>start,"Soundtrack continues in orbit");
            musicPill.RaiseEvent(new W.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));require(sky.Muted&&musicPill.IsVisible,"Mute from menu");double a=angle,at=sky.Fraction;
            double dialStart=dials.Clock;
            int count=0;void Count(object sender,EventArgs e)=>count++;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            System.Windows.Media.CompositionTarget.Rendering+=Count;
            await Task.Delay(1250);
            System.Windows.Media.CompositionTarget.Rendering-=Count;
            double seconds=timer.Elapsed.TotalSeconds,rate=(angle-a)*180/Math.PI/seconds;
            require(!AnimateShell||Math.Abs(rate-3.3)<.5,$"Rotation {rate:F2} deg/s, {count/seconds:F1} callbacks/s");
            require(!AnimateShell||dials.Clock>dialStart&&dials.ActiveIndex==sectorIndex,"Independent dial timing and label");
            require(sky.Playing&&sky.Fraction>at&&orbitFog.Opacity>.99&&still.Source==null,"Live muted wallpaper");
            ToggleMusic();
            CycleSector(1);await Task.Delay(500);require(!AnimateShell||angle<a-.8,"Wheel glide");
            CycleSector(-1);await Task.Delay(550);
            for(int i=0;i<6;i++){
                SelectSector(i);await Task.Delay(100);
                var pt=CenterOf(bladeButtons[i]).Value;
                require(new W.Rect(frame.RenderSize).Contains(pt)&&bladeButtons[i].IsHitTestVisible,"Visible disk "+i);
            }
            OpenFinder(false);require(finder.IsVisible,"Search from menu");Back();
            require(sectorOpen,"Return from search");
            SectorKey(System.Windows.Input.Key.D5);await capture("extract",280);await Task.Delay(620);
            require(current=="aid","Selected module");
            var atPage=sky.Fraction;await Task.Delay(550);
            require(sky.Playing&&sky.Fraction>atPage,"Soundtrack advances inside module");
            sky.SetForeground(false);await Task.Delay(180);var stopped=sky.Fraction;await Task.Delay(440);
            require(!sky.Playing&&sky.PlaybackRequested&&Math.Abs(sky.Fraction-stopped)<.001,"Unfocused module suspends soundtrack");
            sky.SetForeground(true);await Task.Delay(540);
            require(sky.Playing&&sky.Fraction>stopped,"Resume on module focus");
            sky.TogglePlay();sky.SetForeground(false);sky.SetForeground(true);
            require(!sky.Playing,"Manual music pause in module");
            Back();await Task.Delay(540);require(sectorOpen&&sectorIndex==4,"Up to selected disk");
            require(!sky.Playing&&!sky.PlaybackRequested,"Pause preserved on return");sky.TogglePlay();
            Width=960;Height=568;await capture("compact-prism",540);
            for(int i=0;i<6;i++)require(new W.Rect(frame.RenderSize).Contains(CenterOf(bladeButtons[i]).Value),"Compact "+i);
            SelectSector(0);CommitSector();CloseSectors();await Task.Delay(490);
            require(home&&!sectorOpen,"Cancel pull");
            WakePrism();await Task.Delay(330);Back();await Task.Delay(520);
            require(!playing&&!sectorOpen&&!renderingOrbit,"Cancel wake");
        }finally{
            if(!home)Navigate("home");
            if(sectorOpen)CloseSectors();
            Width=savedWidth;Height=savedHeight;
            recent.Clear();recent.AddRange(savedRecent);
            await Task.Delay(420);
            sectorIndex=savedIndex;
            frame.UpdateLayout();
        }
        require(home&&!sectorOpen&&landing.IsHitTestVisible&&hud.IsHitTestVisible&&sky.Playing,"Sector checks restore home");
    }
}
