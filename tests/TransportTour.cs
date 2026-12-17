using System.Diagnostics;
using Windows.Media;
using Windows.Media.Playback;
public partial class Player {
    async Task DemoTransport() {
        using var player=new Windows.Media.Playback.MediaPlayer();
        player.CommandManager.IsEnabled=false;
        var ctl=player.SystemMediaTransportControls;
        ctl.IsEnabled=ctl.IsPlayEnabled=ctl.IsPauseEnabled=ctl.IsNextEnabled=ctl.IsPreviousEnabled=true;
        var display=ctl.DisplayUpdater;display.Type=MediaPlaybackType.Music;
        string[] songs={"Morning at the waterline","Shadows turn to gold"};
        string artist="RESONANCE Studio";int index=0;
        var clock=new Stopwatch();
        double offset=8;
        void Publish(){
            display.MusicProperties.Title=songs[index];display.MusicProperties.Artist=artist;display.MusicProperties.AlbumTitle="Transport study";display.Update();
            ctl.PlaybackStatus=clock.IsRunning?MediaPlaybackStatus.Playing:MediaPlaybackStatus.Paused;
            ctl.UpdateTimelineProperties(new SystemMediaTransportControlsTimelineProperties{Position=TimeSpan.FromSeconds(offset+clock.Elapsed.TotalSeconds),EndTime=TimeSpan.FromSeconds(60),MaxSeekTime=TimeSpan.FromSeconds(60)});
        }
        var log=new List<string>();
        ctl.ButtonPressed+=(_,args)=>Dispatcher.InvokeAsync(()=>{
            log.Add(args.Button.ToString());
            if(args.Button==SystemMediaTransportControlsButton.Play)clock.Start();
            else if(args.Button==SystemMediaTransportControlsButton.Pause)clock.Stop();
            else{index=1-index;offset=0;if(clock.IsRunning)clock.Restart();else clock.Reset();}
            Publish();
        });
        ctl.PlaybackPositionChangeRequested+=(_,args)=>Dispatcher.InvokeAsync(()=>{
            offset=args.RequestedPlaybackPosition.TotalSeconds;log.Add("seek"+offset);
            if(clock.IsRunning)clock.Restart();else clock.Reset();Publish();
        });
        Publish();await Task.Delay(870);
        media=new Media();await media.Poll("");
        foreach(var id in media.Sources){await media.Poll(id);if(media.Track?.Artist==artist&&media.Track.Title==songs[index])break;}
        Check("private SMTC test session selected",media.Track?.Artist==artist&&media.Track?.Title==songs[index]);
        p.Source=media.Source;await Refresh();await Task.Delay(730);
        var video=await Record("06-Transport",13);
        foreach(var command in new[]{"play","play","seek","next","prev","play","play"}){
            await Task.Delay(1440);
            Check("private session still selected",media.Source==p.Source&&media.Track?.Artist==artist);
            if(command=="seek")Command("seek",34);
            else (command=="play"?play:command=="prev"?prev:next).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Task.Delay(260);await Refresh();
        }
        await End(video);ctl.IsEnabled=false;Log(string.Join(", ",log));
        Check("transport capture",string.Join(",",log)=="Play,Pause,seek34,Next,Previous,Play,Pause");
        Shot(root,"Missing-art");
        media=new Media();await RefreshEmpty();
        async Task RefreshEmpty(){
            media.Track=null;media.Duration=0;position=0;SetSource();prev.IsEnabled=next.IsEnabled=play.IsEnabled=seek.IsEnabled=false;total.Text="0:00";UpdateTrack();
            await Task.Delay(750);Shot(root,"Empty-player");ImportLyrics();await Task.Delay(230);Shot(root,"Error-state");
            media.Track=new(songs[0],artist,"Transport study",null);UpdateTrack();Present(2);
            SetLyrics(Lyrics.Parse("The last train disappears\nShadows turn to gold\nA quiet kind of light\nMorning at the waterline\nBefore the city wakes"));
            message.Visibility=Visibility.Collapsed;
            await Task.Delay(650);Shot(root,"Plain-text");
            Present(0);await Task.Delay(500);compactMode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Task.Delay(300);Shot((FrameworkElement)popup.Child,"Mode-popover");popup.IsOpen=false;
            await Task.Delay(200);VolumePopup();await Task.Delay(220);Shot((FrameworkElement)popup.Child,"Volume-popover");popup.IsOpen=false;
        }
        Log("PASS transport");
    }
}
