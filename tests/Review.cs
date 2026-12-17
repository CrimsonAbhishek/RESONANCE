using System.Diagnostics;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
public partial class Player {
 [DllImport("user32")]static extern IntPtr WindowFromPoint(System.Drawing.Point p);
 [DllImport("user32")]static extern IntPtr GetForegroundWindow();
 static bool reviewing;
 void Check(string what,bool ok){
 File.AppendAllText("report.txt",(ok?"PASS ":"FAIL ")+what+"\n");
 if(!ok)throw new Exception(what);
 }
 static void Shot(FrameworkElement scene,string name,double scale=1){
 scene.UpdateLayout();
 var bmp=new RenderTargetBitmap((int)(scene.ActualWidth*scale),(int)(scene.ActualHeight*scale),96*scale,96*scale,PixelFormats.Pbgra32);
 bmp.Render(scene);
 PngBitmapEncoder png=new();png.Frames.Add(BitmapFrame.Create(bmp));using var f=File.Create(name+".png");png.Save(f);
 }
 async Task Review(){
 try{
 File.WriteAllText("report.txt","");
 poll.Stop();Check("idle boundaries",!CanIdle(0,99999,false)&&!CanIdle(1,59999,false)&&CanIdle(1,60000,false)&&!CanIdle(1,67000,true));
 p=new(){Reduce=false};Apply();
 var original=media.Track;
 Check("session discovery "+media.Sources.Length,media.Sources.Length>0);
 foreach(var id in media.Sources.ToArray()){
 p.Source=id;await Refresh();Check("switch "+id,media.Source==id);
 if(id.Contains("Spotify",StringComparison.OrdinalIgnoreCase)){
 UpdateTrack();Layout();await Task.Delay(850);Shot(root,"spotify");
 Check("Spotify metadata "+media.Playing+" artwork "+(track?.Art!=null)+" duration "+media.Duration,track?.Title.Length>0);
 }
 }
 Check("pause resume and seek",Media.Clock(10,3,1,false,50)==10&&Media.Clock(10,3,1,true,50)==13&&Media.Clock(42,14,1,true,50)==50);
 var lines=Lyrics.Parse("[offset:100]\n[00:01.00][00:08]Rise\n[00:03]<00:03>Find <00:03.7>the <00:04>sound\n[00:05]Across the room\n[00:09]Into the light");
 Check("enhanced LRC, repeat, offset, backwards seek",lines.Length==5&&lines[1].Words.Length==3&&Lyrics.Index(lines,4)==1&&Lyrics.Index(lines,1)==0);
 var client=Lyrics.Client;
 using(var offline=new System.Net.Http.HttpClient(new Offline())){
 Lyrics.Client=offline;
 try{await Lyrics.Fetch(new Track("fixture","artist","album",null),80,"https://example.invalid");Check("network",false);}
 catch(System.Net.Http.HttpRequestException){Check("simulated network failure",true);}
 finally{Lyrics.Client=client;}
 }
 Check("plain",double.IsNaN(Lyrics.Parse("plain")[0].At));
 var t=new Track("Test","Artist","Album",null);
 Lyrics.Store(t,"[00:01]Local");Check("offline lyrics",Lyrics.Load(t).Length==1);
 File.WriteAllBytes(Path.Combine(Preferences.Cache,t.Key+".lrc"),[0,0]);Check("bad cache",Lyrics.Load(t).Length==0);
 p.Save(Preferences.FileName);Check("settings",Preferences.Read(Preferences.FileName).Thickness==95);
 File.WriteAllText(Preferences.FileName,"{\"Style\":34}");try{Preferences.Read(Preferences.FileName);Check("invalid",false);}catch(FormatException){Check("invalid preferences rejected",true);}
 try{await Lyrics.Fetch(t,0,"");Check("contact",false);}catch(InvalidOperationException){Check("lookup gated",true);}
 var meter=new Analyzer();
 var sw=Stopwatch.StartNew();
 for(int i=0;i<48000;i++)meter.Feed((float)Math.Sin(i*2*Math.PI*94/48000)*.45f,48000,p);
 Check($"FFT 1s CPU wall {sw.Elapsed.TotalMilliseconds:F2}ms",meter.Bass>.8&&meter.High<.1&&meter.Rms>.3);
 for(int i=0;i<120000;i++)meter.Feed(0,48000,p);
 Check("silence",meter.Rms==0&&meter.Bass<.01);
 sound.Sync(p,true);
 using(var output=new WasapiOut()){
 var signal=new SignalGenerator(48000,2){Gain=.009,Frequency=330,Type=SignalGeneratorType.Sin};
 output.Init(signal);output.Play();await Task.Delay(550);
 File.AppendAllText("report.txt",$"loopback Live {sound.Meter.Live} rms {sound.Meter.Rms} mid {sound.Meter.Mid}\n");output.Stop();
 }
 sound.Sync(p,false);
 media=new Media();source.Content="Sources";play.IsEnabled=prev.IsEnabled=next.IsEnabled=false;seek.Maximum=1;seek.Opacity=.35;position=0;total.Text="0:00";UpdateTrack();await Task.Delay(650);Shot(root,"empty");
 media.Track=new("A very long title that needs careful handling across multiple lines and different widths","Studio test","Missing artwork",null);UpdateTrack();Layout();await Task.Delay(600);Shot(root,"long");
 Notice("Media session unavailable");Shot(root,"error");message.Visibility=Visibility.Collapsed;
 foreach(byte color in new byte[]{14,245}){
 var img=BitmapSource.Create(64,64,96,96,PixelFormats.Gray8,null,Enumerable.Repeat(color,4096).ToArray(),64);
 media.Track=t with{Art=img};UpdateTrack();Layout();await Task.Delay(600);Shot(root,"tone"+color,1.5);
 Check("palette "+color,(Palette.From(img).Item1.R>150)==(color>100));
 }
 p.Source="Spotify.exe";await Refresh();Switch();await Task.Delay(850);Shot(root,"wide");
 p.Lyrics=true;Layout();SetLyrics(lines);media.Playing=false;position=3.65;
 for(int i=0;i<10;i++){p.Style=i;SetLyrics(lines);await Task.Delay(110);Shot(root,"lyrics"+i,.7);}
 p.Lyrics=false;p.Light=true;p.Desktop=true;p.Suppress=false;p.Mode=1;Layout();
 var focus=GetForegroundWindow();Sync();await Task.Delay(500);
 Check("overlay created",halos.Count>0);var halo=halos.First();var hwnd=new WindowInteropHelper(halo).Handle;
 Check("overlay click through and focus",WindowFromPoint(new(300,2))!=hwnd&&GetForegroundWindow()==focus&&(Native.GetWindowLong(hwnd,-20)&32)!=0);
 halo.Edges.Background=new SolidColorBrush(Color.FromRgb(17,18,19));Shot(halo.Edges,"overlay",.6);halo.Edges.Background=null;
 var frames=new List<double>();double prior=Now;
 void Count(object s,EventArgs e){var time=Now;frames.Add((time-prior)*1000);prior=time;}
 var proc=Process.GetCurrentProcess();var cpu=proc.TotalProcessorTime;CompositionTarget.Rendering+=Count;
 await Task.Delay(4000);CompositionTarget.Rendering-=Count;
 frames.Sort();File.AppendAllText("report.txt",$"active CPU {(proc.TotalProcessorTime-cpu).TotalSeconds/4*100/Environment.ProcessorCount:F2}% WS {proc.WorkingSet64/1048576} MB frame count {frames.Count} p50 {frames[frames.Count/2]:F2} p95 {frames[(int)(frames.Count*.95)]:F2} ms\n");
 p.Light=false;Sync();Ambient(true);await RefreshClock();Shot(root,"ambient",.58);Check("ambient",fullscreen&&ambient);Ambient(false);await Task.Delay(200);Check("exit",!fullscreen&&!ambient);
 section="Ambient lighting";
 _=Dispatcher.InvokeAsync(async ()=>{await Task.Delay(400);Shot((FrameworkElement)prefs.Content,"settings");prefs.Close();});
 OpenSettings();
 await Transport();
 p.Light=true;p.Desktop=true;p.Mode=7;Sync();Check("reactive capture enabled",sound.Status.StartsWith("Listening"));
 proc.Refresh();File.AppendAllText("report.txt",$"soak start {GC.GetTotalMemory(true)} managed bytes {proc.HandleCount} handles\n");
 for(int i=0;i<60;i++){
 p.Mode=i%8; p.Style=i%10;SetLyrics(lines);if(i%10==0){p.Lyrics=!p.Lyrics;Layout();}
 await Task.Delay(1000);
 }
 proc.Refresh();
 File.AppendAllText("report.txt",$"soak end {GC.GetTotalMemory(true)} managed bytes {proc.HandleCount} handles\n");
 Check("review complete",true);
 }catch(Exception ex){File.AppendAllText("report.txt",ex.ToString());}
 Close();
 }
 class Offline:System.Net.Http.HttpMessageHandler{
 protected override Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage m,System.Threading.CancellationToken t)=>throw new System.Net.Http.HttpRequestException();
 }
 async Task Transport(){
 using var mp=new Windows.Media.Playback.MediaPlayer();
 mp.CommandManager.IsEnabled=false;
 var ctl=mp.SystemMediaTransportControls;
 ctl.IsEnabled=ctl.IsPlayEnabled=ctl.IsPauseEnabled=ctl.IsNextEnabled=ctl.IsPreviousEnabled=true;
 var display=ctl.DisplayUpdater;display.Type=Windows.Media.MediaPlaybackType.Music;
 var key=Guid.NewGuid().ToString();display.MusicProperties.Title=key;display.Update();
 var events=new System.Collections.Concurrent.ConcurrentQueue<string>();
 ctl.ButtonPressed+=(_,args)=>{events.Enqueue(args.Button.ToString());ctl.PlaybackStatus=args.Button==Windows.Media.SystemMediaTransportControlsButton.Play?Windows.Media.MediaPlaybackStatus.Playing:Windows.Media.MediaPlaybackStatus.Paused;};
 ctl.PlaybackPositionChangeRequested+=(_,args)=>events.Enqueue("seek"+args.RequestedPlaybackPosition.TotalSeconds);
 ctl.UpdateTimelineProperties(new Windows.Media.SystemMediaTransportControlsTimelineProperties{EndTime=TimeSpan.FromSeconds(60),MaxSeekTime=TimeSpan.FromSeconds(60)});
 ctl.PlaybackStatus=Windows.Media.MediaPlaybackStatus.Paused;
 await Task.Delay(800);
 var test=new Media();await test.Poll("");
 foreach(var id in test.Sources){
 await test.Poll(id);if(test.Track?.Title!=key)continue;
 foreach(var cmd in new[]{"play","play","next","prev","seek"}){
 await test.Poll(id);if(test.Track?.Title!=key)break;
 await test.Send(cmd,12);await Task.Delay(270);
 }
 break;
 }
 ctl.IsEnabled=false;
 Check("private transport",string.Join(",",events)=="Play,Pause,Next,Previous,seek12");
 File.AppendAllText("report.txt","private SMTC callbacks "+string.Join(",",events)+"\n");
 }
 async Task RefreshClock(){clock.Text=DateTime.Now.ToString("HH:mm");date.Text=DateTime.Now.ToString("dddd, d MMMM");await Task.Delay(580);}
}
