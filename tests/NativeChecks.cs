public partial class Player
{
    async Task NativeCheck()
    {
        async Task Until(Func<bool> ok,string label){
            for(int i=0;i<70&&!ok();i++){await Task.Delay(100);await Refresh();}
            Log($"t={library.Position:F2} dur={media.Duration:F2} {track?.Title} {activeArt?.PixelWidth} {message.Text}");
            Check(label,ok());
        }
        SwitchProvider(true);
        library.Volume=.18;
        await library.Import(new[]{"1.mp3","2.mp3"}.Select(Path.GetFullPath));
        Check("persistent index",new Library(()=>{},_=>{}).Items.Count>=2);
        OpenLibrary();await Task.Delay(450);Shot((FrameworkElement)browser.Content,"Library");browser.Close();
        library.Start(library.Items[0],library.Items);
        await Until(()=>library.Position>.45 && media.Playing,"native play");
        Override(track,null);
        p.Light=true;p.Mode=4;Present(1);ToggleFull();Activate();await Task.Delay(1300);
        Log($"Full {root.ActualWidth} x {root.ActualHeight} loopback {sound.Meter.Rms:F5}");
        Shot(root,"Living");Check("small fallback",activeArt?.PixelWidth==300&&living.IsVisible&&!cinema.IsVisible);
        Command("play");await Until(()=>!media.Playing,"pause");var pause=library.Position;await Task.Delay(300);Check("pause stable",Math.Abs(library.Position-pause)<.1);
        Command("seek",6);await Until(()=>Math.Abs(library.Position-6)<.35,"seek");
        Command("play");await Until(()=>library.Position>6.4,"resume");
        Lyrics.StoreImport(track,"[00:00]Low tide\n[00:05]The water turns to gold",media.Duration);Discover(true);
        Present(2);await Task.Delay(850);Shot(root,"Words");Check("local lyric load",result?.Lines.Length==2);
        Present(1);Override(track,Path.GetFullPath("2.png"));CinemaMode(2);await Task.Delay(1150);Wake();await Task.Delay(250);Shot(root,"Fill");
        Check("manual fill",cinema.IsVisible&&activeArt?.PixelWidth==3200&&LoadOverride(track)?.PixelHeight==1800);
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
        Log("PASS native complete");
    }
}
