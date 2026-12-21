public partial class Workspace
{
    internal async Task<Song> DiscoverForReview(){
        Go("Discover");consent=true;Find.Text="Nature Ambient Sounds";Search();
        for(int i=0;i<160&&online.Count==0;i++)await Task.Delay(100);
        return online.FirstOrDefault(t=>t.Remote.Key=="J55W3vk");
    }
}
public partial class Player
{
    async Task StreamCheck(){
        OpenLibrary();await Task.Delay(400);
        var song=await browser.DiscoverForReview();
        Check("Audius exact search ID",song!=null);
        SwitchProvider(true);library.Volume=.035;
        library.Start(song,[song]);
        var artist=await Audius.Instance.Browse("",song.Remote.ArtistId,default);
        Log("artist eligible tracks "+artist.Count);
        double max=0;
        for(int i=0;i<90;i++){
            await Task.Delay(500);await Refresh();
            if(i==8)Shot((FrameworkElement)browser.Content,"Discover");
            max=Math.Max(max,library.Position);
            if(i%8==0)Log($"{library.State} {max:F1}/{library.Duration:F1} seek={library.CanSeek} cover width={track?.Art?.PixelWidth}");
            if(max>=18&&!library.Playing)break;
        }
        Check("stream complete",max>=18&&library.State=="Paused");
        await library.Flush();
        Check("stream queue excluded from storage",new Library(()=>{},_=>{}).Queue.Count==0);
    }
}
