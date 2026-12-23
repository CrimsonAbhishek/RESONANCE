using System.Diagnostics;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
public partial class Player {
 [DllImport("user32")]static extern IntPtr WindowFromPoint(System.Drawing.Point p);
 [DllImport("user32")]static extern IntPtr GetForegroundWindow();
 static bool reviewing;
 Action frameObserved;
 bool compareRate;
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

 static void Log(string v)=>File.AppendAllText("report.txt",v+"\n");
 static BitmapSource Archived(string file,int left,int top,int size){
 var path=Path.GetFullPath(file);if(!File.Exists(path))return null;
 var img=new BitmapImage(new Uri(path));var crop=new CroppedBitmap(img,new Int32Rect(left,top,size,size));crop.Freeze();return crop;
 }
 async Task Review(){
 try{
 File.WriteAllText("report.txt","");poll.Stop();p=new(){Reduce=false,Quality=1};Apply();
 var mode=Environment.GetEnvironmentVariable("RESONANCE_RUN")??"visual";
 Log($"WPF tier {RenderCapability.Tier>>16}, monitors {Screen.AllScreens.Length}");
 if(mode=="motion"){
 LyricMotionChecks();
 var cover=Tags.Read(Path.GetFullPath("../native/1.mp3"),default).Image;
 media.Track=new Track("Motion study","Studio","",cover);media.Duration=120;media.Playing=true;
 p.Light=false;p.CanvasAudio=0;p.Motion=false;p.AmbientCanvas=true;p.AmbientLyrics=true;
 UpdateTrack();Present(2);ToggleFull();
 byte[] Grab(FrameworkElement element){
 var bmp=new RenderTargetBitmap(480,270,96*480/element.ActualWidth,96*270/element.ActualHeight,PixelFormats.Pbgra32);
 bmp.Render(element);var bytes=new byte[480*270*4];bmp.CopyPixels(bytes,1920,0);return bytes;
 }
 foreach(bool clockMode in new[]{false,true}){
 p.Style=clockMode?2:0;
 if(clockMode)Ambient(true);
 SetLyrics(Lyrics.Parse("[00:00]Along the silver coastline\n[00:16]A quiet wave"));
 position=0;positionAt=Now;Layout();Sync();await Task.Delay(4700);
 var view=Grab(root);var type=Grab(verses);await Task.Delay(450);
 var nextView=Grab(root);var nextType=Grab(verses);
 int changes=0;
 for(int j=0;j<270;j++)for(int i=0;i<26;i++){
 int k=(j*480+i)*4;
 if(Math.Abs(view[k+1]-nextView[k+1])>2)changes++;
 }
 Log($"ambient={ambient}, hidden={hidden}, moved background pixels={changes}");
 Check("fullscreen field after idle",hidden&&ambient==clockMode&&changes>100);
 Check("active phrase still moving",!type.SequenceEqual(nextType));
 media.Playing=false;position=5.25;await Task.Delay(200);
 var paused=Grab(verses);await Task.Delay(260);
 Check("paused phrase holds",paused.SequenceEqual(Grab(verses)));
 media.Playing=true;positionAt=Now;
 }
 SetLyrics([]);await Task.Delay(600);
 var silent=Grab(living);await Task.Delay(450);
 Check("field moves without lyrics",!silent.SequenceEqual(Grab(living)));
 p.Reduce=true;await Task.Delay(500);
 var still=Grab(living);await Task.Delay(350);
 Check("reduced motion holds field",still.SequenceEqual(Grab(living)));

 Log("PASS motion");return;}
 if(mode=="hotfix"){
 await media.Poll("Spotify.exe");
 var spot=media.Source.Contains("Spotify",StringComparison.OrdinalIgnoreCase);
 Log($"Spotify={spot} playing={media.Playing} seconds={media.Duration}");
 if(spot&&media.Track is Track song){
 p.Source=media.Source;p.Online=true;p.CanvasAudio=0;p.Light=false;
 UpdateTrack();Present(2);Sync();
 for(int i=0;i<80&&verses.Lines.Length==0;i++){await Task.Delay(240);await Refresh();}
 Log($"lookup {result?.Status}, lines {verses.Lines.Length}, timed {verses.Lines.Count(x=>double.IsFinite(x.At))}");
 await Task.Delay(600);
 Log($"lyric index {verses.Current?.Index}, position {media.Position}");
 byte[] Pixels(){
 var img=new RenderTargetBitmap(160,200,96*160/living.ActualWidth,96*200/living.ActualHeight,PixelFormats.Pbgra32);
 img.Render(living);byte[] buf=new byte[160*200*4];img.CopyPixels(buf,640,0);return buf;
 }
 var u=updates;var start=Pixels();var prevFrame=start;
 int moving=0;
 for(int i=0;i<12;i++){
 await Task.Delay(90);var currentFrame=Pixels();
 if(!currentFrame.SequenceEqual(prevFrame))moving++;
 prevFrame=currentFrame;
 }
 Log($"updates={updates-u} reduce={p.Reduce} flow={p.Flow} visible={living.IsVisible} shader={living.Effect!=null} playing={media.Playing} range={prevFrame.Min()}..{prevFrame.Max()}");
 Log($"changed samples {moving}/12, changed bytes {start.Zip(prevFrame).Count(pair=>pair.First!=pair.Second)}");
 Check("external background evolves without audio analysis",moving>=10);
 for(int direction=0;direction<=4;direction++){
 p.Direction=direction;await Task.Delay(1150);
 var a=Pixels();await Task.Delay(160);var b=Pixels();
 Check("direction "+direction+" moves",!a.SequenceEqual(b));
 }
 p.Online=false;discovery.Clear();
 }
 Log("PASS hotfix");return;}
 if(mode=="probe"){await Library.Probe(Check);Log("PASS probe");return;}
 if(mode=="performance"){
 var art=Tags.Read(Path.GetFullPath("../native/1.mp3"),default).Image;
 media.Track=new Track("Tidal Study","Meridian Lab","Low Water",art);media.Duration=180;UpdateTrack();await Task.Delay(700);await Profile();return;
 }
 if(mode=="tour122"){await Tour122();return;}
 if(mode=="isolation"){await Isolation();return;}
 if(mode=="endurance"){await Endurance();return;}
 if(mode=="stream"){await StreamCheck();return;}
 if(mode=="native"){await NativeCheck();return;}
 await media.Poll("Spotify.exe");Log($"Windows sessions {media.Sources.Length}, Spotify={media.Source.Contains("Spotify")}, native decode={media.Track?.Art?.PixelWidth}x{media.Track?.Art?.PixelHeight}");
 if(mode=="publisher"){await PublishStudy();return;}
 if(mode=="transport"){await DemoTransport();return;}
 if(mode=="tests"){await Regression();await SymphonyChecks();await PolarisChecks();Log("PASS tests complete");return;}
 if(mode=="visual"&&media.Source.Contains("Spotify")&&media.Track?.Art!=null&&(media.Track.Artist=="Tame Impala"||media.Track.Title=="Notion")){
 p.Source=media.Source;await Refresh();await Task.Delay(850);Shot(root,"Session");p.Online=true;Discover(true);for(int i=0;i<150&&result.Status.StartsWith("Searching");i++)await Task.Delay(120);Log($"Spotify active · {result.Status} · lines={result.Lines.Length} · timed={result.Lines.Count(x=>!double.IsNaN(x.At))}");p.Online=false;discovery.Clear();
 }
 var red=Archived("../../spotify.png",32,65,357);
 var mono=Archived("../../../REVIEW_PACKAGE/PNG/01-Compact.png",32,65,357);
 var slow=new Track("One More Hour","Tame Impala","The Slow Rush",red);
 var loser=new Track("Loser","Tame Impala","Deadbeat",mono);
 if(track?.Artist=="Tame Impala"&&track.Art!=null){
 if(track.Title=="Loser")loser=track;if(track.Title=="One More Hour")slow=track;
 }
 p.Source="";media.Dispose();media=new Media();sourceLabel.Text="Session";play.IsEnabled=prev.IsEnabled=next.IsEnabled=seek.IsEnabled=true;
 void Set(Track t,double duration,double pos){
 media.Track=t;media.Duration=duration;media.Position=position=pos;media.Playing=false;
 positionAt=Now;seek.Maximum=duration;seek.Opacity=1;total.Text=TimeText(duration);PlaybackIcon(false,iconScale);UpdateTrack();Wake();
 }
 Set(slow,432.56,86);await Task.Delay(1320);
 if(mode=="gallery"){await Gallery(slow,loser);return;}
 if(mode=="soak"){await Soak(slow,loser);return;}

 if(mode=="record"){await Videos(slow,loser);return;}
 Shot(root,"01-Compact");Switch();await Task.Delay(720);Shot(root,"02-Floating");await Task.Delay(380);Shot(root,"02-Flow");
 Present(1);await Task.Delay(810);Shot(root,"03-Cinema");
 p.Fill=false;Layout();await Task.Delay(480);Shot(root,"04-Preserved");
 p.Fill=true;Layout();p.Light=true;Sync();await Task.Delay(450);Shot(root,"05-Perimeter");
 p.Style=1;Present(2);await Task.Delay(600);Shot(root,"06-Offline");
 if(mode=="visual"){
 p.Online=true;Discover(true);
 for(int i=0;i<130&&result.Status.StartsWith("Searching");i++)await Task.Delay(120);
 Log($"One More Hour · {result.Status} · {result.Lines.Length} lines");
 if(result.Lines.Length>1){
 position=result.Lines.First(v=>v.At>5&&v.Text.Length>2).At+.72;
 await Task.Delay(250);Shot(root,"Private-online-check");
 }
 Set(loser,223,30);for(int i=0;i<160&&result.Status.StartsWith("Searching");i++)await Task.Delay(120);
 Log($"Loser · {result.Status} · {result.Lines.Length} lines");
 p.Online=false;discovery.Stop();
 }
 Set(loser,223,34);p.MonoAccent=false;Present(1);await Task.Delay(720);Shot(root,"07-Mono");Present(0);await Task.Delay(1150);Shot(root,"Canvas-Mono");
 Set(slow,432.56,86);Present(2);
 var v=Study();
 for(int i=0;i<11;i++){
 p.Style=i;SetLyrics(v);position=i==1?3.18:2.35;Wake();await Task.Delay(i==0?700:130);Shot(root,$"Type-{i+1:D2}");
 }
 var study=Lyrics.Parse("[00:00]The streetlights flicker\n[00:02]Hold the last light, before it disappears\n[00:06]Dawn is on its way");
 for(int i=0;i<11;i++){p.Style=i;SetLyrics(study);position=2.74;Wake();await Task.Delay(120);Shot(root,$"Phrase-{i+1:D2}");}
 p.Style=0;p.Split=true;Layout();await Task.Delay(230);Shot(root,"08-Split");
 p.Split=false;p.LyricBackdrop=1;Layout();await Task.Delay(1200);Shot(root,"Canvas-Silver");
 p.LyricBackdrop=2;Layout();await Task.Delay(300);Shot(root,"Canvas-Image");
 p.LyricBackdrop=0;Layout();p.Reduce=true;p.Style=1;SetLyrics(v);Layout();await Task.Delay(210);Shot(root,"09-Reduced");
 SetLyrics(Lyrics.Parse("[00:01]"+string.Concat(Enumerable.Repeat("Morning lumière नमस्ते 日本語 · ",19))));await Task.Delay(230);Shot(root,"10-Unicode");
 p.Reduce=false;Present(0);
 Set(new("A very long title that crosses the line and needs space to breathe while the music plays","Studio test","Missing cover",null),234,16);await Task.Delay(720);Shot(root,"11-Long-title");
 foreach(byte color in new byte[]{15,245}){
 var img=BitmapSource.Create(64,64,96,96,PixelFormats.Gray8,null,Enumerable.Repeat(color,4096).ToArray(),64);
 Set(new("Exposure study","Studio test","Neutral field",img),123,26);await Task.Delay(700);Shot(root,"Exposure-"+color,1.25);
 }
 Set(slow,432.56,85);p.Light=false;Apply();await Task.Delay(1150);
 section="Ambient lighting";await SettingsShots();
 Activate();Topmost=true;p.Light=false;p.Mode=1;p.Trail=.25;p.Suppress=false;p.Desktop=true;Sync();await Task.Delay(720);
 var halo=halos.First();Shot(halo.Edges,"Desktop-alpha");
 ToggleFull();Activate();await Task.Delay(700);Wake();await Task.Delay(230);Shot(root,"12-Fullscreen");
 var own=new WindowInteropHelper(this).Handle;
 var monitor=Screen.PrimaryScreen.Bounds;
 bool safe=WindowFromPoint(new(monitor.Width/2,monitor.Height/2))==own&&WindowFromPoint(new(5,5))==own&&WindowFromPoint(new(monitor.Width-5,monitor.Height-5))==own;
 Log($"Desktop capture guard={safe}, foreground={GetForegroundWindow()==own}, size={ActualWidth}×{ActualHeight}");
 if(safe&&monitor.Width==(int)ActualWidth){
 var bounds=Screen.PrimaryScreen.Bounds;
 using var bitmap=new System.Drawing.Bitmap(bounds.Width,bounds.Height);
 using var graphics=System.Drawing.Graphics.FromImage(bitmap);
 graphics.CopyFromScreen(bounds.Location,System.Drawing.Point.Empty,bounds.Size,System.Drawing.CopyPixelOperation.SourceCopy);
 bitmap.Save("Private-desktop.png",System.Drawing.Imaging.ImageFormat.Png);
 }
 Topmost=false;p.Light=true;p.Desktop=false;Sync();p.Mode=8;Sync();await Task.Delay(300);
 using(var output=new WasapiOut()){
 var signal=new SignalGenerator(48000,2){Gain=.013,Frequency=110,Type=SignalGeneratorType.Sin};output.Init(signal);output.Play();await Task.Delay(450);
 Log($"Reactive loopback {sound.Format} live={sound.Meter.Live} RMS={sound.Meter.Rms:F5}");Shot(root,"13-Reactive");output.Stop();
 }
 p.Mode=0;p.Light=false;Sync();Ambient(true);await Task.Delay(670);Shot(root,"14-Ambient");p.AmbientLyrics=true;Layout();SetLyrics(v);position=3;await Task.Delay(350);Shot(root,"15-Ambient-lyrics");
 Ambient(false);Log("PASS visual complete");
 }catch(Exception e){Log("FAIL "+e.ToString());Environment.ExitCode=1;}
 finally{Close();}
 }
 static Verse[] Study()=>Lyrics.Parse("[00:00]The last train disappears\n[00:01]Shadows turn to gold\n[00:02]<00:02>A <00:02.4>quiet <00:03>kind <00:03.3>of <00:03.6>light\n[00:04]Morning at the waterline\n[00:06]Before the city wakes");
 async Task SettingsShots(){
 var pending=new TaskCompletionSource();
 _=Dispatcher.InvokeAsync(async ()=>{
 try{
 await Task.Delay(500);
 var layout=(DockPanel)((Border)prefs.Content).Child;
 var nav=(StackPanel)((ScrollViewer)((Border)layout.Children[1]).Child).Content;
 var scroll=(ScrollViewer)layout.Children[2];int i=0;
 foreach(var btn in nav.Children.OfType<Button>()){
 btn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));await Task.Delay(205);
 string name=$"Settings-{++i:D2}";Shot((FrameworkElement)prefs.Content,name);
 int part=0;
 while(scroll.VerticalOffset+1<scroll.ScrollableHeight&&part<5){scroll.ScrollToVerticalOffset(scroll.VerticalOffset+scroll.ViewportHeight*.85);await Task.Delay(140);Shot((FrameworkElement)prefs.Content,name+"-"+(++part));}
 }
 pending.SetResult();
 }catch(Exception e){pending.SetException(e);}finally{prefs.Close();}
 });
 OpenSettings();await pending.Task;
 }
 sealed class Fake:ILyricProvider{
 public int Calls;
 public async Task<LookupResult> Find(Track track,double duration,System.Threading.CancellationToken token){
 Calls++;await Task.Delay(track.Title=="first"?500:35);
 if(track.Title=="absent")return new([],"unavailable",Miss:true);
 return new(Lyrics.Parse("[00:01]"+track.Title),"fixture",null,true);
 }
 }
 async Task Regression(){
 Check("idle conditions",!CanIdle(0,90000,false)&&!CanIdle(1,59999,false)&&CanIdle(1,60000,false)&&!CanIdle(1,75000,true));
 Check("timeline start, pause, stale and rate",Media.Timeline(10,130,28,5,2,true)==28&&Media.Timeline(10,130,28,5,2,false)==18&&Media.Timeline(10,130,28,42000,1,true)==18&&Media.Timeline(10,130,135,0,1,true)==120);
 Check("mixed timing, repeated, Unicode and backwards seek",Lyrics.Parse("[00:01][00:08]Été\nunmarked\n[00:03]秋").Length==3&&Lyrics.Index(Study(),2.4)==2&&Lyrics.Index(Study(),1)==1);
 var e=Lyrics.Parse("[offset:100]\n[00:03]<00:03>Find <00:03.7>the <00:04>sound")[0];
 Check("enhanced LRC explicit words",e.Text=="Find the sound"&&e.Words.Length==3&&Math.Abs(e.At-2.9)<.001);
 Check("reject unsupported timing",Lyrics.Parse("[00:01]prefix <00:01.4>word")[0].Words.Length==0&&Lyrics.Parse("[00:01]<00:02>A <00:01>B")[0].Words.Length==0);
 Check("plain",double.IsNaN(Lyrics.Parse("plain")[0].At));
 var t=new Track("first","Artist","Album",null);
 Lyrics.Store(t,"[00:01]Local");Check("offline read",Lyrics.Load(t).Length==1);
 File.WriteAllBytes(Path.Combine(Preferences.Cache,t.Key+".lrc"),[0,0]);Check("corrupt cache",Lyrics.Load(t).Length==0);
 var offlineTrack=t with{Title="Version"};
 Lyrics.Store(offlineTrack,"[00:02]permitted",60);
 LookupResult cached=null;await new Discovery(new Fake()).Request(offlineTrack,60,false,x=>cached=x);
 Check("permitted offline copy survives restart and rejects other durations",cached.Lines.Length==1&&Lyrics.Load(offlineTrack,82).Length==0);
 var fake=new Fake();var search=new Discovery(fake);string state="";
 void ReceiveResult(LookupResult r)=>state=r.Lines.FirstOrDefault()?.Text??r.Status;
 var first=search.Request(t,60,true,ReceiveResult);await Task.Delay(400);
 var second=t with{Title="second"};await search.Request(second,60,true,ReceiveResult);await first;
 Check("stale response discarded",state=="second");
 await search.Request(second,60,true,ReceiveResult);await search.Request(second,60,false,ReceiveResult);
 Check("deduplicated and offline reuse",fake.Calls==2&&state=="second");
 var absent=t with{Title="absent"};
 await search.Request(absent,60,true,ReceiveResult);search.Stop();await search.Request(absent,60,true,ReceiveResult);
 Check("negative caching",fake.Calls==3);
 using(var offline=new System.Net.Http.HttpClient(new Offline())){
 await new Discovery(new LrcLib(offline,"test.invalid")).Request(t,60,true,ReceiveResult);
 Check("network failure handled",state.StartsWith("Offline"));
 }
 Check("contact required",(await new LrcLib(null,"").Find(t,60,default)).Status.Contains("configured"));
 using(var doc=System.Text.Json.JsonDocument.Parse("{\"artistName\":\"artist\",\"trackName\":\"First!\",\"duration\":60,\"albumName\":\"Album\"}")){
 Check("normalization and version mismatch",LrcLib.Score(doc.RootElement,t,60)>90&&LrcLib.Score(doc.RootElement,t,73)<0);
 }
 p.Save(Preferences.FileName);Check("preferences persisted",Preferences.Read(Preferences.FileName).Core==1.35);
 File.WriteAllText("legacy.json","{\"Thickness\":95,\"Light\":true,\"Desktop\":true,\"Mode\":7}");
 var m=Preferences.Read("legacy.json");Check("0.9 settings migration",m.Mode==8&&m.Desktop&&!m.Light&&m.Core<2);
 File.WriteAllText("invalid.json","{\"Core\":300}");try{Preferences.Read("invalid.json");Check("invalid",false);}catch(FormatException){Check("invalid settings rejected",true);}
 p.Save(Preferences.FileName);File.WriteAllText(Preferences.FileName,"{");Check("backup restored",Preferences.Start().Core==1.35);
 var area=new System.Drawing.Rectangle(-1440,-180,1440,2560);
 Check("portrait negative coordinates, maximized and borderless",Native.Covers(area,area,false,false)&&!Native.Covers(area,area,true,true)&&!Native.Covers(new(-1440,0,1370,2100),area,false,false));
 var meter=new Analyzer();var sw=Stopwatch.StartNew();
 for(int i=0;i<48000;i++)meter.Feed((float)Math.Sin(i*2*Math.PI*94/48000)*.45f,48000,p);
 Check($"FFT processing 1s in {sw.Elapsed.TotalMilliseconds:F2}ms",meter.Bass>.8&&meter.High<.1&&meter.Rms>.3);
 for(int i=0;i<120000;i++)meter.Feed(0,48000,p);
 Check("silence",meter.Rms==0&&meter.Bass<.01);
 using(var client=new System.Net.Http.HttpClient(new Limited())){
 var lp=new LrcLib(client,"test.invalid");
 Check("rate limit response",(await lp.Find(t,60,default)).Status.Contains("rate limiting"));
 Check("Retry-After prevents another call",(await lp.Find(t,60,default)).Status.Contains("rate limiting")&&Limited.calls==1);
 }
 await Transport();
 p.Light=false;p.Desktop=true;p.Suppress=false;
 var focus=GetForegroundWindow();Sync();await Task.Delay(400);var halo=halos.First();
 var handle=new WindowInteropHelper(halo).Handle;
 Check("click-through, no activation and independent mode",WindowFromPoint(new(250,4))!=handle&&focus==GetForegroundWindow()&&(Native.GetWindowLong(handle,-20)&0x08000020)==0x08000020&&edges.Visibility==Visibility.Collapsed);
 p.Desktop=false;p.Light=true;Sync();Check("player-only mode",halos.Count==0&&edges.IsVisible);
 p.Light=false;Activate();WindowState=WindowState.Maximized;await Task.Delay(350);Log($"Maximized foreground={GetForegroundWindow()==new WindowInteropHelper(this).Handle} style={Native.GetWindowLong(new WindowInteropHelper(this).Handle,-16):X}");Check("maximized window remains distinct",!Native.FullWindow(new WindowInteropHelper(this).Handle));WindowState=WindowState.Normal;await Task.Delay(420);
 Activate();ToggleFull();await Task.Delay(550);Log($"Borderless foreground={GetForegroundWindow()==new WindowInteropHelper(this).Handle}, style={Native.GetWindowLong(new WindowInteropHelper(this).Handle,-16):X} window={Left} {Top} {ActualWidth}×{ActualHeight}");Check("actual borderless window bounds",fullscreen&&Native.FullWindow(new WindowInteropHelper(this).Handle));p.Suppress=true;p.Desktop=true;Sync();if(GetForegroundWindow()==new WindowInteropHelper(this).Handle)Check("overlay suppressed",halos.Count==0);else Log("Foreground belonged to another app. Actual foreground suppression skipped.");
 ToggleFull();p.Desktop=false;Sync();Ambient(true);await Task.Delay(300);Check("ambient entered",ambient&&fullscreen);
 locked=true;Sync();Check("simulated lock cleanup",!ambient&&!fullscreen&&halos.Count==0);
 locked=false;Sync();suspended=true;Sync();Check("simulated suspend",halos.Count==0);suspended=false;Sync();
 }

 async Task<Process> Record(string name,int seconds,Window win=null){
 if(File.Exists(name+".ready"))File.Delete(name+".ready");
 var h=new WindowInteropHelper(win??this).Handle;
 var proc=Process.Start(new ProcessStartInfo("python",$"record.py {h.ToInt64()} {name} {seconds}"){UseShellExecute=false,CreateNoWindow=true});
 for(int i=0;i<120&&!File.Exists(name+".ready");i++)await Task.Delay(40);
 if(proc.HasExited)throw new Exception("Recorder failed "+name);
 return proc;
 }
 async Task End(Process v){await v.WaitForExitAsync();if(v.ExitCode!=0)throw new Exception("Video error");}
 async Task Videos(Track first,Track second){
 Switch();Topmost=true;p.Light=true;media.Playing=true;positionAt=Now;PlaybackIcon(true,iconScale);Sync();
 await Task.Delay(800);var video=await Record("01-Player",13);
 await Task.Delay(1680);Present(1);await Task.Delay(2400);
 p.Fill=false;Layout();await Task.Delay(2000);p.Fill=true;Layout();Wake();
 await Task.Delay(1000);media.Track=second;media.Duration=223;total.Text=TimeText(223);seek.Maximum=223;position=28;positionAt=Now;UpdateTrack();
 await Task.Delay(2600);media.Track=first;media.Duration=432.56;total.Text=TimeText(432.56);seek.Maximum=432.56;positionAt=Now;position=80;UpdateTrack();Wake();await End(video);
 Present(2);var lines=Study();position=0;positionAt=Now;SetLyrics(lines);await Task.Delay(500);
 video=await Record("02-Theatre",40);
 for(int i=0;i<11;i++){
 p.Style=i;position=1.4;positionAt=Now;SetLyrics(lines);await Task.Delay(3540);
 }
 await End(video);
 Present(0);p.Mode=0;p.Light=true;position=86;positionAt=Now;Sync();await Task.Delay(720);
 sound.Sync(p,false);
 var beat=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(43)};
 beat.Tick+=(_,_)=>{
 double time=Now;
 double amplitude=.8*Math.Exp(-(time%.53)*9);
 double f=new double[]{90,730,5000}[(int)(time/.53)%3];
 for(int i=0;i<2048;i++)sound.Meter.Feed((float)(amplitude*Math.Sin(Math.Tau*f*i/48000)),48000,p);
 };
 beat.Start();video=await Record("03-Lighting",22);
 for(int i=0;i<9;i++){
 p.Mode=i;await Task.Delay(960);Shot(root,$"Light-{i+1:D2}");await Task.Delay(1280);
 }
 await End(video);beat.Stop();
 p.Mode=6;p.Trail=.38;p.Light=false;p.Desktop=true;p.Suppress=false;Sync();
 await Task.Delay(450);var halo=halos.First();
 video=await Record("04-Meteor",7,halo);await End(video);
 p.Desktop=false;p.Mode=0;p.AmbientLyrics=true;p.Style=2;Sync();Ambient(true);SetLyrics(lines);positionAt=Now;position=0;await Task.Delay(240);video=await Record("05-Ambient",9);await End(video);
 Log("Ambient remained active="+ambient);Ambient(false);Present(0);await Task.Delay(650);
 video=await Record("08-Living-Canvas",20);await Task.Delay(10000);
 media.Track=second;media.Duration=223;total.Text=TimeText(223);seek.Maximum=223;position=48;positionAt=Now;UpdateTrack();Wake();await Task.Delay(5400);
 media.Track=first;media.Duration=432.56;total.Text=TimeText(432.56);seek.Maximum=432.56;positionAt=Now;position=128;UpdateTrack();Wake();await End(video);Log("PASS record");
 }
 async Task Soak(Track first,Track second){
 var proc=Process.GetCurrentProcess();
 Switch();p.Light=true;media.Playing=true;Sync();
 for(int i=0;i<=120;i++){
 if(i%10==0){
 proc.Refresh();Log($"{i} cycles · handles {proc.HandleCount} · private {proc.PrivateMemorySize64/1048576} MiB · working {proc.WorkingSet64/1048576} MiB · managed {GC.GetTotalMemory(false)/1048576} MiB · overlays {halos.Count}");
 }
 p.Mode=i%9;p.Style=i%11;p.Desktop=i%12>=6;p.Light=!p.Desktop;
 media.Track=i%2==0?first:second;UpdateTrack();Present(i%3);
 if(p.Lyrics){SetLyrics(Study());positionAt=Now;position=1.7;}
 await Task.Delay(1000);
 }
 Log("PASS soak");
 }
 async Task Profile(){
 var process=Process.GetCurrentProcess();
 async Task SampleFrames(string name,int ms){
 await Task.Delay(900);var spans=new List<double>(2000);var acceptedIntervals=new List<double>(1000);var last=Now;var acted=Now;
        frameObserved=()=>{acceptedIntervals.Add((Now-acted)*1000);acted=Now;};
 void FrameTime(object s,EventArgs e){var time=Now;spans.Add((time-last)*1000);last=time;}
 var timing=Dwm();long input=inputs,applied=updates;int gc=GC.CollectionCount(0);var begin=Now;var cpu=process.TotalProcessorTime;long memory=GC.GetAllocatedBytesForCurrentThread();
 CompositionTarget.Rendering+=FrameTime;
 await Task.Delay(ms);
 CompositionTarget.Rendering-=FrameTime;
        frameObserved=null;acceptedIntervals.Sort();
        if(spans.Count==0||acceptedIntervals.Count==0)throw new InvalidOperationException("No frames observed");
        Log($"Accepted intervals p50={acceptedIntervals[acceptedIntervals.Count/2]:F2} p95={acceptedIntervals[(int)(acceptedIntervals.Count*.95)]:F2} ms");
 process.Refresh();double interval=Now-begin;spans.Sort();var end=Dwm();
 Log($"{name} {ActualWidth:F0}x{ActualHeight:F0} {spans.Count} callbacks p50={spans[spans.Count/2]:F2} p95={spans[(int)(spans.Count*.95)]:F2} p99={spans[(int)(spans.Count*.99)]:F2}ms CPU={(process.TotalProcessorTime-cpu).TotalSeconds/interval*100/Environment.ProcessorCount:F2}% working={process.WorkingSet64/1048576}MiB dispatcher-alloc={(GC.GetAllocatedBytesForCurrentThread()-memory)/1024/interval:F0}KiB/s");
 Log($"  render inputs={inputs-input}, accepted={updates-applied}, gen0={GC.CollectionCount(0)-gc}, desktop DWM frames={end.frame-timing.frame}, refreshes={end.refresh-timing.refresh}, late={end.late-timing.late}, rate={end.rate}/{end.denominator}");
 }
 Topmost=true;Activate();await SampleFrames("Compact paused",3200);media.Playing=true;positionAt=Now;await SampleFrames("Compact active",3400);
 media.Playing=true;positionAt=Now;
 Switch();Sync();if(Environment.GetEnvironmentVariable("RESONANCE_COMPARE_CLOCKS")=="1"){Atmosphere(false);compareRate=true;try{await CompareClocks(SampleFrames);}finally{compareRate=false;Sync();}}
 await SampleFrames("Signature balanced",4800);p.Quality=2;Sync();await SampleFrames("Signature quality",3500);p.Quality=1;Sync();p.Desktop=true;p.Mode=0;p.Suppress=false;Sync();Log($"Overlay count {halos.Count}");await SampleFrames("Desktop overlay",5200);
 p.Desktop=false;p.Light=true;Sync();ToggleFull();Present(0);await SampleFrames("Full living canvas",4500);Present(1);
 await SampleFrames("Live cinema + Aurora",6500);
 Present(2);SetLyrics(Study());positionAt=Now;position=0;p.Style=7;
 await SampleFrames("Live theatre",4700);
 Present(1);
 foreach(var (w,h) in new[]{(1920,1080),(2560,1440),(3840,2160)}){
 double factor=w/ActualWidth;
 var bmp=new RenderTargetBitmap(w,h,96*factor,96*factor,PixelFormats.Pbgra32);
 var samples=new List<double>();
 for(int i=0;i<12;i++){edges.Paint(p,local,a,b,sound.Meter,Now+i*.1);double before=Now;bmp.Render(root);samples.Add((Now-before)*1000);await Task.Delay(10);}
 samples.Sort();Log($"Offscreen WPF render {w}x{h} p50={samples[6]:F2} max={samples[^1]:F2}ms n=12");
 }
 ToggleFull();Switch();Log("PASS profile");
 }
 class Limited:System.Net.Http.HttpMessageHandler{
 internal static int calls;
 protected override Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage m,System.Threading.CancellationToken t){
 calls++;
 var response=new System.Net.Http.HttpResponseMessage(System.Net.HttpStatusCode.TooManyRequests);
 response.Headers.RetryAfter=new(TimeSpan.FromSeconds(30));return Task.FromResult(response);
 }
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
 foreach(var cmd in new[]{"play","play","pause","pause","toggle","toggle","next","prev","seek"}){
 await test.Poll(id);if(test.Track?.Title!=key)break;
 var reason=await test.Send(cmd,12);if(reason!="")Log(cmd+" "+reason);await Task.Delay(360);
 }
 break;
 }
 ctl.IsEnabled=false;
 Log("private SMTC callbacks "+string.Join(",",events));test.Dispose();
 Check("private transport",string.Join(",",events)=="Play,Pause,Play,Pause,Next,Previous,seek12");
 }
}
