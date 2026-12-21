using Windows.Media;
using Windows.Storage.Streams;

public partial class Player {
    // A second process running the actual, unmodified portable program consumes
    // this private test publication through the same Windows API as any player.
    async Task PublishStudy(){
        Hide();
        using var publisher=new Windows.Media.Playback.MediaPlayer();
        publisher.CommandManager.IsEnabled=false;
        var controls=publisher.SystemMediaTransportControls;
        controls.IsEnabled=controls.IsPlayEnabled=controls.IsPauseEnabled=controls.IsNextEnabled=controls.IsPreviousEnabled=true;
        var updater=controls.DisplayUpdater;
        updater.Type=MediaPlaybackType.Music;
        updater.MusicProperties.Title="One More Hour";
        updater.MusicProperties.Artist="Tame Impala";
        updater.MusicProperties.AlbumTitle="The Slow Rush";
        using var stream=new InMemoryRandomAccessStream();
        var image=Archived("../../spotify.png",32,65,357);
        if(image!=null){
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
            using var temp=new MemoryStream();encoder.Save(temp);
            using var writer=new DataWriter(stream);
            writer.WriteBytes(temp.ToArray());await writer.StoreAsync();await writer.FlushAsync();writer.DetachStream();stream.Seek(0);
            updater.Thumbnail=RandomAccessStreamReference.CreateFromStream(stream);
        }
        updater.Update();
        controls.PlaybackStatus=MediaPlaybackStatus.Paused;
        controls.UpdateTimelineProperties(new SystemMediaTransportControlsTimelineProperties{Position=TimeSpan.FromSeconds(98),EndTime=TimeSpan.FromSeconds(432),MaxSeekTime=TimeSpan.FromSeconds(432)});
        await Task.Delay(1100);
        using var reader=new Media();await reader.Poll("");
        foreach(var id in reader.Sources){
            await reader.Poll(id);
            if(reader.Track?.Title=="One More Hour"&&reader.Track.Artist=="Tame Impala"&&reader.Track.Art?.PixelWidth==357){
                File.WriteAllText("study.json",System.Text.Json.JsonSerializer.Serialize(new {Schema=11,Source=Media.PersistentSource(reader.Source),Online=false,OnlineArtwork=false,Reduce=false}));
                Log("PASS external test publisher with 357 px thumbnail");
                for(int i=0;i<600&&!File.Exists("done.flag");i++)await Task.Delay(200);
                controls.IsEnabled=false;Log("PASS publisher");return;
            }
        }
        controls.IsEnabled=false;throw new Exception("Test media publication not found");
    }
}
