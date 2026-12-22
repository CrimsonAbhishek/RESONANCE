public partial class Player
{
    async Task Tour121()
    {
        string Native(string name)=>Path.GetFullPath("../native/"+name);
        await library.Import(Enumerable.Range(1,12).Select(n=>Native(n+(n==3?".flac":n==4?".m4a":".mp3"))));
        SwitchProvider(true);library.Volume=.08;library.Data.Repeat=2;
        library.Start(library.Items[0],library.Items);
        async Task Wait(int ms){
            for(int t=0;t<ms;t+=100){await Task.Delay(100);await Refresh();}
        }
        p.Mode=4;p.Light=true;Sync();
        await Wait(1600);
        Check("native in app",library.Playing&&track?.Art?.PixelWidth==300);
        Shot(root,"Compact");
        var video=await Record("Compact",4);await End(video);
        OpenLibrary();await Wait(500);
        video=await Record("Library",8,browser);
        foreach(string destination in new[]{"Home","Albums","Artists","Queue"}){
            browser.Go(destination);await Wait(1500);
        }
        await End(video);browser.Close();
        library.Command("seek",1);await Wait(350);
        p.Light=false;Present(1);CinemaMode(0);ToggleFull();Activate();await Wait(900);
        video=await Record("Cinema",12);
        foreach(int width in new[]{300,640,1200,3200}){
            Override(track,width==300?null:Native(width==3200?"2.png":width+".png"));
            Wake();await Wait(1150);
            Check("cinema "+width,activeArt?.PixelWidth==width&&cinema.IsVisible==(width==3200)&&living.IsVisible==(width!=3200));
            Shot(root,"Cinema-"+width);await Wait(850);
        }
        CinemaMode(1);Wake();await Wait(900);Shot(root,"Gallery");await End(video);
        Override(track,null);CinemaMode(3);library.Command("seek",2);await Wait(650);
        video=await Record("Living-Theatre",13);
        await Wait(3200);Present(2);p.Style=0;Layout();Wake();await Wait(1350);
        Shot(root,"Theatre");await End(video);
        Present(0);p.Desktop=true;p.Suppress=false;p.Mode=6;p.Trail=.40;p.Core=3.1;p.Glow=1;p.Speed=1.8;p.Bloom=18;Sync();await Wait(700);
        var halo=halos.First();Shot(halo.Edges,"Desktop-alpha");
        video=await Record("Desktop-light",5,halo);await End(video);
        p.Desktop=false;p.Light=true;p.Mode=4;Sync();await Wait(700);
        ToggleFull();section="Audio analysis";
        var settings=new TaskCompletionSource();
        async Task Capture(){
            try{
                await Wait(850);Shot((FrameworkElement)prefs.Content,"Isolation");
                await End(await Record("Audio-source",4,prefs));
                settings.SetResult();
            }catch(Exception ex){settings.SetException(ex);}finally{prefs?.Close();}
        }
        _=Capture();OpenSettings();await settings.Task;
        Check("tour121 complete",library.Playing);
    }
    async Task Isolation()
    {
        using var other=new Sound();
        var mix=new Preferences{Library=true,MixAudio=true};
        var own=new Preferences{Library=true,MixAudio=false};
        using var isolated=new Sound();
        File.WriteAllText("signal","start");
        double peak=0,spill=0,signal=0;
        for(int i=0;i<40;i++){
            other.Sync(mix,true);isolated.Sync(own,true);await Task.Delay(90);
            if(i<10)continue;
            peak=Math.Max(peak,other.Meter.Rms);spill=Math.Max(spill,isolated.Meter.Rms);
        }
        Log($"Separate process · Windows mix {peak:F6}, RESONANCE {spill:F6} · {isolated.Status}");
        Check("other process rejected",peak>.0001&&spill<peak*.03);
        SwitchProvider(true);library.Volume=.08;
        await library.Import([Path.GetFullPath("../native/1.mp3")]);library.Start(library.Items[0],library.Items);
        for(int i=0;i<24;i++){await Task.Delay(100);signal=Math.Max(signal,isolated.Meter.Rms);}
        Log($"Native process RMS peak {signal:F6}");
        Check("isolation positive control",signal>.0001&&library.Playing);
    }
}
