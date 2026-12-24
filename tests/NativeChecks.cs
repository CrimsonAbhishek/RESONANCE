public partial class Player
{
    async Task NativeCheck()
    {
        async Task Until(Func<bool> ok,string label){
            for(int i=0;i<70&&!ok();i++){await Task.Delay(100);await Refresh();}
            Log($"t={library.Position:F2} dur={media.Duration:F2} {track?.Title} {activeArt?.PixelWidth} {message.Text}");
            Check(label,ok());
        }
        Check("native test has no Windows session",media.Source=="");
        var files=Enumerable.Range(1,12).Select(n=>Path.GetFullPath(n+(n==3?".flac":n==4?".m4a":".mp3"))).ToList();
        await library.Import(files);
        foreach(int i in new[]{0,2,3}){
            var tags=Tags.Read(files[i],default);
            Check("embedded "+Path.GetExtension(files[i])+" "+tags.Origin,tags.Image?.PixelWidth==(i==0?300:800));
        }
        OpenLibrary();await Task.Delay(420);Check("browsing preserves external source",!p.Library);
        SwitchProvider(true);
        library.Volume=.18;
        await library.Import(new[]{"1.mp3","2.mp3"}.Select(Path.GetFullPath));
        Check("persistent index",new Library(()=>{},_=>{}).Items.Count>=2);
        Check("duplicate import",library.Items.Count==12);
        library.Data.Lists["After hours"]=library.Items.Take(7).Select(s=>s.Id).ToList();
        library.Data.Lists["Slow mornings"]=library.Items.Skip(2).Take(4).Select(s=>s.Id).ToList();
        library.Data.Lists["Night drive"]=library.Items.Skip(5).Select(s=>s.Id).ToList();
        foreach(var item in library.Items.Take(3))library.Data.Stars.Add(item.Id);
        var sw=System.Diagnostics.Stopwatch.StartNew();library.Start(library.Items[0],library.Items);
        await Until(()=>library.Position>.45 && media.Playing,"native play");
        Log("clock >450ms observed after "+sw.ElapsedMilliseconds+"ms");
        await Until(()=>result?.Status.Contains("beside file")==true,"automatic LRC sidecar");
        foreach(var name in new[]{"Home","Albums","Artists","Songs","Queue","Playlists"}){
            browser.Go(name);await Task.Delay(640);Shot((FrameworkElement)browser.Content,name);
        }
        browser.Width=770;browser.Height=565;browser.Go("Songs");await Task.Delay(400);Shot((FrameworkElement)browser.Content,"Narrow");
        browser.Close();Override(track,null);
        p.Light=true;p.Mode=4;Present(1);ToggleFull();Activate();await Task.Delay(1300);
        Log($"Capture {sound.Status}");Log($"Full {root.ActualWidth} x {root.ActualHeight} loopback {sound.Meter.Rms:F5}");
        Shot(root,"Living");Check("small fallback",activeArt?.PixelWidth==300&&living.IsVisible&&!cinema.IsVisible);
        Command("pause");Command("pause");await Until(()=>!media.Playing,"pause");var pause=library.Position;await Task.Delay(300);Check("pause stable",Math.Abs(library.Position-pause)<.1);
        Command("seek",6);await Until(()=>Math.Abs(library.Position-6)<.35,"seek");
        Command("play");Command("play");await Until(()=>library.Position>6.4,"resume");
        Lyrics.StoreImport(track,"[00:00]Low tide\n[00:05]The water turns to gold",media.Duration);Discover(true);
        Present(2);await Task.Delay(850);Shot(root,"Words");Check("local lyric load",result?.Lines.Length==2);
        Present(1);Override(track,Path.GetFullPath("2.png"));CinemaMode(2);await Task.Delay(1150);Wake();await Task.Delay(250);Shot(root,"Fill");
        Check("manual fill",cinema.IsVisible&&activeArt?.PixelWidth==3200&&LoadOverride(track)?.PixelHeight==1800);
        Override(track,Path.GetFullPath("2.png"));Override(track,null);
        await Task.Delay(300);Check("manual decode cancelled",manual==null&&activeArt?.PixelWidth==300);
        Override(track,Path.GetFullPath("2.png"));await Until(()=>manual?.PixelWidth==3200,"reselected override");
        CinemaMode(1);await Task.Delay(750);Shot(root,"Original");Override(track,null);CinemaMode(0);
        Command("next");await Until(()=>library.Cursor==1&&track?.Art?.PixelWidth==3200&&media.Playing,"next embedded");
        await Task.Delay(1100);Shot(root,"Embedded");Command("prev");await Until(()=>library.Cursor==0&&track?.Art?.PixelWidth==300&&media.Playing,"previous");
        Command("seek",17);await Until(()=>library.Cursor==1&&media.Playing&&track?.Art?.PixelWidth==3200,"automatic next");
        library.Stop();
        foreach(var path in Directory.GetFiles(Environment.CurrentDirectory,"sample.*")){
            await library.Import([path]);var song=library.Items.Find(x=>x.Path==path);
            if(song==null){Log("Unsupported import "+Path.GetExtension(path));continue;}
            library.Start(song,[song]);
            for(int j=0;j<32 && library.Position<.25;j++)await Task.Delay(100);
            Log((library.Position>=.25?"PASS clock ":"No progression ")+Path.GetExtension(path));
            library.Stop();
        }
        var latency=System.Diagnostics.Stopwatch.StartNew();
        library.Start(library.Items[1],library.Items.Take(12));library.PlayAt(0);library.PlayAt(2);library.PlayAt(1);library.PlayAt(0);
        await Until(()=>library.Playing&&track?.Art?.PixelWidth==300&&track.Title==library.Items[0].Title,"rapid switching rejects stale events");
        Log("5 switches through final playing with artwork "+latency.ElapsedMilliseconds+" ms");
        library.Data.Restore=true;
        library.Command("seek",8);await Task.Delay(450);library.Stop();library.Edit();await library.Flush();
        library=new Library(()=>{},Notice);
        library.Command("play",0);await Until(()=>library.Playing&&library.Position>7,"opt-in bookmark restored");
        library.Command("toggle",0);await Until(()=>!library.Playing,"toggle pauses");
        library.Command("toggle",0);await Until(()=>library.Playing,"toggle resumes");
        library.Stop();
        var broken=Path.Combine(Preferences.Root,"bad.mp3");File.WriteAllBytes(broken,[1,2,3,4,5,6]);
        var bad=new Song(broken,"Invalid","Fixture","",0);
        library.Items.Add(bad);library.ById[bad.Id]=bad;
        library.Start(bad,[bad]);await Until(()=>library.State.StartsWith("Cannot play"),"damaged audio fails safely");
        File.Delete(broken);
        library.PlayAt(0);await Until(()=>library.State.StartsWith("Cannot play"),"missing track fails safely");
        library.Start(library.Items[0],library.Items);SwitchProvider(false);SwitchProvider(true);
        await Task.Delay(400);Check("source switch cancels pending playback",!library.Playing);
        library.PlayAt(0);await Until(()=>library.Playing,"recovered after source switch");
        Log("PASS native complete");
    }
}
