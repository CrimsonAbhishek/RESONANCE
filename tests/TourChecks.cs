public partial class Player
{
    static Button FindStamp(DependencyObject node)
    {
        if(node is Button b&&b.Content?.ToString()=="Stamp cue   F8")return b;
        for(int j=0;j<VisualTreeHelper.GetChildrenCount(node);j++)
            if(FindStamp(VisualTreeHelper.GetChild(node,j)) is Button child)return child;
        return null;
    }
    async Task Tour122()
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
        if(manual!=null){Override(track,null);await Wait(1200);}
        Check("native in app",library.Playing&&track?.Art?.PixelWidth==300);
        Shot(root,"Compact");
        var video=await Record("Compact",4);await End(video);
        OpenLibrary();await Wait(500);
        video=await Record("Library",8,browser);
        foreach(string destination in new[]{"Home","Albums","Artists","Queue"}){
            browser.Go(destination);await Wait(1500);
        }
        library.Data.Folders.Add(Path.GetFullPath("../native"));browser.Go("Folders");await Wait(450);Shot((FrameworkElement)browser.Content,"Folders");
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
        p.AmbientCanvas=false;p.AmbientLyrics=false;
        Ambient(true);await Wait(900);
        video=await Record("Ambient",7);await Wait(1100);
        Shot(root,"Ambient-3200");Check("ambient eligible",ambient&&cinema.IsVisible);
        Override(track,null);await Wait(1400);Shot(root,"Ambient-300");
        Check("ambient small art guarded",ambient&&!cinema.IsVisible&&living.IsVisible);
        await End(video);Ambient(false);CinemaMode(3);library.Command("seek",2);await Wait(650);
        Present(0);p.CanvasMode=0;
        video=await Record("Four-fields",18);
        int i=0;
        foreach(string name in new[]{"Liquid","Atmosphere","Chromatic","Nocturne"}){
            p.Direction=++i;
            Override(track,Native(new[]{"4.png","5.png","7.png","8.png"}[i-1]));
            Layout();Wake();await Wait(2100);Shot(root,name);
            Check(name+" album canvas",living.IsVisible&&!cinema.IsVisible);
            await Wait(1550);
        }
        await End(video);
        p.Direction=1;p.Style=11;p.LyricBackdrop=2;
        Present(2);library.Command("seek",0);await Wait(350);
        const string poem="[00:00]Low tide\r\n[00:03]At the edge, a silver thread\r\n[00:06]Break the stillness!\r\n[00:09]<00:09>All <00:09.36>the <00:09.8>colours <00:10.5>rise\r\n[00:12]Low tide\r\n[00:15]Into the open";
        OpenStudio();await Wait(450);
        script.Text=poem;script.CaretIndex=14;await Wait(650);
        video=await Record("Studio",6,studio);
        script.Focus();script.AppendText(" sky");
        await Wait(900);Shot((FrameworkElement)studio.Content,"Studio");
        script.Undo();await Wait(500);script.Redo();await Wait(500);
        Check("studio undo redo",script.Text.EndsWith("sky"));
        script.CaretIndex=0;
        var stamp=FindStamp(studio);
        double at=library.Position;
        stamp.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check("stamp follows native clock",Lyrics.Parse(script.Text).Any(x=>x.Text=="Low tide"&&Math.Abs(x.At-at)<.25));
        await Wait(450);script.Undo();await Wait(400);
        Check("stamp undo restores document",script.Text.StartsWith("[00:00]Low tide"));
        useStudio.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await End(video);studio.Close();
        await Wait(650);Check("studio saved enhanced lyrics",verses.Lines.Length==6&&verses.Lines[3].Words.Length==4);
        Check("theatre source guarded",!cinema.IsVisible&&living.IsVisible);
        library.Command("seek",0);await Wait(150);
        video=await Record("Director",15);
        for(int j=1;j<=5;j++){await Wait(j==1?1000:2750);Shot(root,"Director-"+j);}
        await End(video);
        library.Command("pause",0);library.Command("seek",3.7);await Wait(500);
        Check("backward seek to motif",verses.Current?.Index==1);
        var frozen=verses.Current;await Wait(350);
        Check("director pause",frozen==verses.Current&&!library.Playing);
        library.Command("play",0);
        OpenStudio();await Wait(450);Check("private draft reopened",script.Text.EndsWith("sky"));studio.Close();
        Present(0);p.Desktop=true;p.Suppress=false;p.Mode=6;p.Trail=.40;p.Core=3.1;p.Glow=1;p.Speed=1.8;p.Bloom=18;Sync();await Wait(700);
        var halo=halos.First();Shot(halo.Edges,"Desktop-alpha");
        video=await Record("Desktop-light",5,halo);await End(video);
        p.Desktop=false;p.Light=true;p.Mode=4;Sync();await Wait(700);
        ToggleFull();section="Artwork";
        var settings=new TaskCompletionSource();
        async Task Capture(){
            try{
                await Wait(850);Shot((FrameworkElement)prefs.Content,"Inspector");
                await End(await Record("Inspector",4,prefs));
                settings.SetResult();
            }catch(Exception ex){settings.SetException(ex);}finally{prefs?.Close();}
        }
        _=Capture();OpenSettings();await settings.Task;
        Check("tour122 complete",library.Playing);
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
