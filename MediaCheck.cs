using System.IO;

// Called only by --orbit-check with a visible, active, muted home screen.
internal static class MediaCheck
{
    static void WriteSilence(string path)
    {
        const int rate=22050, bytes=rate*2*6;
        using var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write);
        using var wav=new BinaryWriter(file);
        wav.Write("RIFF"u8);wav.Write(36+bytes);wav.Write("WAVE"u8);
        wav.Write("fmt "u8);wav.Write(16);
        wav.Write((short)1);wav.Write((short)1); // PCM, mono
        wav.Write(rate);wav.Write(rate*2);wav.Write((short)2);wav.Write((short)16);
        wav.Write("data"u8);wav.Write(bytes);wav.Write(new byte[bytes]);
    }

    public static async Task Run(NocturneBackdrop sky)
    {
        var cover=Path.Combine(AppContext.BaseDirectory,"Nocturne-VI.png");
        var movie=Path.Combine(AppContext.BaseDirectory,"Nocturne-VI.mp4");
        var wav=Path.Combine(Path.GetTempPath(),"Lumi-"+Guid.NewGuid().ToString("N")+".wav");
        void Check(bool ok,string step){
            if(!ok)throw new InvalidOperationException($"Media check {step} · {sky.SourceError} {sky.ElapsedLabel} sound={sky.HasSound} playing={sky.Playing} muted={sky.Muted} t={sky.Fraction:F5}");
        }
        async Task WaitFor(Func<bool> ready,string step){
            for(int i=0;i<200 && sky.SourceError=="";i++){
                if(ready())return;
                await Task.Delay(40);
            }
            Check(false,step);
        }
        WriteSilence(wav);
        try{
            sky.SetSources(cover,"");
            Check(!sky.HasTimeline && !sky.HasSound && !sky.Playing && !sky.Failed && sky.SourceError=="","still");
            sky.SetSources(cover,wav);
            await WaitFor(()=>sky.HasSound && sky.Muted && sky.Playing && sky.Fraction>0,"music on still");
            sky.TogglePlay();
            Check(!sky.Playing,"pause music");
            sky.Seek(.42);
            await WaitFor(()=>sky.Fraction is >.36 and <.48,"seek music");
            sky.SetSources(movie,wav);
            Check(!sky.Playing && sky.Fraction is >.36 and <.48,"keep music on video change");
            sky.TogglePlay();
            await WaitFor(()=>sky.Playing && sky.Fraction>.43,"resume music");
            await WaitFor(()=>sky.VideoReady,"open video while playing music");
            sky.SetActive(false);
            Check(!sky.Playing,"muted wallpaper suspends");
            sky.SetForeground(true);sky.ToggleMute();
            var mark=sky.Fraction;
            await WaitFor(()=>sky.Playing&&sky.Fraction>mark+.02,"custom audio advances off home");
            sky.SetForeground(false);Check(!sky.Playing,"unfocused custom music paused");
            sky.SetForeground(true);Check(sky.Playing,"custom music resumed");
            sky.ToggleMute();
            sky.SetActive(true);
            sky.SetSources(movie,"");
            // WPF can report a transient playback position before the video clock settles.
            await WaitFor(()=>sky.Playing && sky.HasSound && sky.Muted && sky.Fraction>.0008,"video soundtrack");
            var elapsed=sky.Fraction;
            await WaitFor(()=>sky.Fraction>elapsed+.0008,"advancing video clock");

            sky.SetSources(cover,wav+".missing.wav");
            Check(!sky.HasTimeline && !sky.HasSound && sky.SourceError!="","missing music");
            sky.SetSources(wav+".missing.jpg","");
            Check(sky.HasTimeline && !sky.Failed && sky.SourceError!="","fallback");
            sky.SetSources(movie,wav);
            sky.SetSources(cover,"");
            await Task.Delay(80);
            Check(!sky.HasTimeline && !sky.Playing && sky.SourceError=="","rapid replacement");
        }finally{
            sky.SetActive(true);
            sky.SetSources("","");
            if(!sky.Muted)sky.ToggleMute();
            if(!sky.Playing)sky.TogglePlay();
            // The local decoder may release the file just after Close returns.
            for(int retry=0;;retry++){
                try{File.Delete(wav);break;}
                catch(IOException)when(retry<5){await Task.Delay(50);}
            }
        }
        await WaitFor(()=>sky.Playing && sky.Muted && sky.Fraction>0,"restore original");
    }
}
