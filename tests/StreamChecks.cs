public partial class Workspace
{
    internal async Task<Song> DiscoverForReview(){
        Go("Discover");consent=true;Find.Text="ambient";Search();
        Find.Text="Nature Ambient Sounds";Search();
        for(int i=0;i<160&&online.Count==0;i++)await Task.Delay(100);
        return online.FirstOrDefault(t=>t.Remote.Key=="J55W3vk");
    }
}
public partial class Player
{
    async Task StreamCheck(){
        OpenLibrary();await Task.Delay(400);
        var capture=await Record("Discovery",8,browser);
        var song=await browser.DiscoverForReview();
        Check("Audius exact search ID",song!=null);
        SwitchProvider(true);library.Volume=.035;
        library.Start(song,[song]);
        var artist=(await Audius.Instance.Page("","artist",song.Remote.ArtistId,0,default)).Tracks;
        Log("artist eligible tracks "+artist.Count);
        double max=0;
        for(int i=0;i<90;i++){
            await Task.Delay(500);await Refresh();
            if(i==8)Shot((FrameworkElement)browser.Content,"Discover");
            max=Math.Max(max,library.Position);
            if(i%8==0)Log($"{library.State} {max:F1}/{library.Duration:F1} seek={library.CanSeek} cover width={track?.Art?.PixelWidth}");
            if(max>=18&&!library.Playing)break;
        }
        await End(capture);
        Check("stream complete",max>=18&&library.State=="Paused");
        await library.Flush();
        Check("stream queue excluded from storage",new Library(()=>{},_=>{}).Queue.Count==0);
        var more=await Audius.Instance.Page("ambient","songs","",32,default);
        Check("next page available",more.Tracks.Count>0);
        Check("related available",(await Audius.Instance.Page("","related",song.Remote.Key,0,default)).Tracks.Count>0);
        var albums=await Audius.Instance.Collections("ambient",true,default);
        Check("public album result",albums.Count>0);
        Check("album contents",(await Audius.Instance.Page("","album",albums[0].Id,0,default)).Fetched>0);
        Check("artist matches",(await Audius.Instance.Collections("ambient",false,default)).Count>0);
        await library.Import([Path.GetFullPath("../native/1.mp3")]);
        var local=library.Items[0];
        library.Start(local,[local,song,local]);
        async Task WaitFor(Func<bool> ready,string label){
            for(int i=0;i<200&&!ready();i++){await Task.Delay(120);await Refresh();}
            Check(label,ready());
        }
        await WaitFor(()=>library.Playing&&library.Cursor==0,"mixed queue local start");
        library.Command("seek",17);
        await WaitFor(()=>library.Cursor==1&&library.Playing&&track?.Stream!=null,"local to stream auto advance");
        Check("stream analysis and lyric guard",sound.Status=="Off"&&result?.Status=="Audius · lyrics unavailable");
        library.Command("pause",0);await WaitFor(()=>!library.Playing,"stream pause");
        library.Command("play",0);await WaitFor(()=>library.Playing,"stream resume");
        library.Command("next",0);
        await WaitFor(()=>library.Cursor==2&&library.Playing&&track?.LocalPath!=null,"stream to local next");
        library.Command("prev",0);browser.Disconnect();await Task.Delay(1100);
        Check("stream revoke during resolution",!library.Connected&&!library.Playing&&library.Queue.Count==2&&library.Queue.All(s=>s.Song==local.Id));
    }
}
