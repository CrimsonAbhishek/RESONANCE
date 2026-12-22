using System.Diagnostics;
using System.Threading;
using System.Text.Json;
public partial class Player
{
    sealed class InterruptedProvider : IOnlineMusic
    {
        public bool Denied;
        public Task<BrowseResult> Page(string q,string k,string id,int offset,CancellationToken token)=>throw new NotSupportedException();
        public Task<Uri> Resolve(Listing t,CancellationToken token)=>Task.FromException<Uri>(Denied?new InvalidDataException():new System.Net.Http.HttpRequestException());
    }
    async Task PolarisChecks(){
        var parent=Preferences.Root;
        var dir=Path.Combine(parent,"LibraryTest");Directory.CreateDirectory(dir);Preferences.Root=dir;
        try{
            Library New()=>new(()=>{},_=>{});
            var music=Path.Combine(dir,"Music");
            var moved=Path.Combine(dir,"Relocated");
            Directory.CreateDirectory(music);Directory.CreateDirectory(moved);
            var clip=Path.Combine(music,"fixture.wav");
            File.Copy("../native/sample.wav",clip);
            File.Copy("../native/1.png",Path.Combine(music,"folder.png"));
            Check("folder cover",Tags.Read(clip,default).Image?.PixelWidth==300);
            var db=New();
            var sw=Stopwatch.StartNew();int heartbeats=0;
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};
            timer.Tick+=(_,_)=>heartbeats++;timer.Start();
            var scan=db.Import(Enumerable.Repeat(clip,20000));
            await scan;timer.Stop();Log($"20k path checks {sw.ElapsedMilliseconds} ms, dispatcher ticks {heartbeats}");
            Check("duplicate paths collapsed",db.Items.Count==1);
            using var cancelled=new CancellationTokenSource();
            IEnumerable<string> Cancel(){
                yield return clip;cancelled.Cancel();yield return clip;
            }
            try{await db.Import(Cancel(),cancelled.Token);Check("should cancel",false);}catch(OperationCanceledException){Check("scan cancelled without replacing index",db.Items.Count==1);}
            var original=db.Items[0];
            var app=New();
            var scanAtClose=app.Import(Enumerable.Repeat(clip,20000));
            app.Close();
            try{await scanAtClose;Check("shutdown cancelled scan",false);}catch(OperationCanceledException){Check("shutdown cancelled scan",!app.Indexing&&app.Items.Count==1);}
            var pending=New();
            var remote=new Listing("Aa","Bb","Day","Author","test","",20,"","Audius").Song();
            pending.Connect();pending.Enqueue(original,false);pending.Enqueue(remote,false);pending.Enqueue(original,false);
            pending.Disconnect();pending.Enqueue(remote,false);
            Check("revoke removes only streams, preserves local duplicates",pending.Queue.Count==2&&pending.Queue.All(x=>x.Song==original.Id));
            pending.Close();
            var fake=new InterruptedProvider();
            var disconnected=new Library(()=>{},_=>{},fake);
            disconnected.Connect();disconnected.Start(remote,[remote]);
            Check("network failure remains stopped",!disconnected.Playing&&disconnected.State.Contains("connection"));
            fake.Denied=true;disconnected.Command("play",0);
            Check("access withdrawal at resolution",!disconnected.Playing&&disconnected.State.Contains("access"));
            disconnected.Disconnect();disconnected.Close();
            File.WriteAllText("old-121.json","{\"Library\":true,\"Style\":2}");
            var imported=Preferences.Read("old-121.json");
            Check("migrate to isolated capture",imported.Library&&!imported.MixAudio&&imported.Style==2);
            db.Playlist(null,"A");db.Data.Lists["A"].Add(original.Id);
            db.Data.Stars.Add(original.Id);db.Playlist("A","B");
            db.Data.Restore=true;db.Volume=.24;
            File.Move(clip,Path.Combine(moved,"fixture.wav"));
            await db.CheckFiles();Check("missing file",db.Missing.Contains(original.Id));
            Check("non-destructive relocation",await db.Relocate(music,moved)==1&&db.Missing.Count==0);
            db.Enqueue(db.Items[0],false);db.Enqueue(db.Items[0],false);db.Enqueue(db.Items[0],true);
            db.Move(2,-1);var ids=db.Queue.ToArray();db.Mix();await db.Flush();
            var recovered=New();
            Check("playlist rename, stars and player preferences",recovered.Data.Lists["B"].Single()==original.Id&&recovered.Data.Stars.Contains(original.Id)&&recovered.Volume==.24&&recovered.Data.Restore);
            Check("queue order persisted",recovered.Queue.SequenceEqual(db.Queue));
            recovered.Mix();Check("shuffle restores duplicate entries by identity",recovered.Queue.SequenceEqual(ids));
            recovered.Move(1,0);Check("queue removal",recovered.Queue.Count==2);
            recovered.Data.Lists.Remove("B");recovered.Forget(recovered.Items[0]);await recovered.Flush();
            Check("forget leaves media on disk",File.Exists(Path.Combine(moved,"fixture.wav"))&&New().Items.Count==0);
            Check("repeat off, all, one, manual next",Library.Next(2,3,0,true)==-1&&Library.Next(2,3,1,true)==0&&Library.Next(2,3,2,true)==2&&Library.Next(2,3,2,false)==0);
            string index=Path.Combine(dir,"library.json");
            File.WriteAllText(index,"broken");Check("recover index backup",New().Items.Count==1);
            var many=Enumerable.Range(0,25000).Select(i=>new Song(Path.Combine(dir,i+".mp3"),"Track "+i,"Artist "+(i%127),"Volume "+(i%23),72)).ToList();
            File.WriteAllBytes(index,JsonSerializer.SerializeToUtf8Bytes(many));sw.Restart();var large=New();
            Log($"25k legacy migration and backup {sw.ElapsedMilliseconds} ms");
            sw.Restart();int matches=Workspace.Match(large.Items,"Artist 33").Count();
            Log($"25k artist filter {sw.Elapsed.TotalMilliseconds:F2} ms");
            Check("legacy list and artist search",matches>100&&large.Items.Count==25000&&New().Items[298].Id==large.Items[298].Id);
            using var limited=JsonDocument.Parse("{\"is_stream_gated\":true}");
            Check("restricted Audius item rejected",Audius.Parse(limited.RootElement)==null);
            Check("public identification",ArchiveArtwork.Identity=="https://github.com/CrimsonAbhishek/RESONANCE"&&ProviderRules.Metadata("LyricsClientContact")==ArchiveArtwork.Identity);
        }finally{Preferences.Root=parent;}
    }

    async Task Endurance(){
        SwitchProvider(true);library.Volume=.015;
        await library.Import(new[]{"1.mp3","2.mp3","3.flac","4.m4a"}.Select(x=>Path.GetFullPath("../native/"+x)));
        library.Data.Repeat=1;library.Start(library.Items[0],library.Items);
        int transitions=0;long revision=0;var proc=Process.GetCurrentProcess();var sw=Stopwatch.StartNew();
        int seconds=int.Parse(Environment.GetEnvironmentVariable("RESONANCE_DURATION")??"1800");
        var cpu=proc.TotalProcessorTime;
        int switches=0;
        for(int i=0;sw.Elapsed.TotalSeconds<seconds;i++){
            if(i%90==70&&seconds-sw.Elapsed.TotalSeconds>8){
                SwitchProvider(false);SwitchProvider(true);library.PlayAt((switches+1)%4);switches++;
            }
            await Task.Delay(1000);
            await Refresh();
            if(track!=null&&revision!=track.Revision){transitions++;revision=track.Revision;}
            if(i%60==5||sw.Elapsed.TotalSeconds>=seconds){
                proc.Refresh();Log($"{sw.Elapsed.TotalSeconds:F0}s changes {transitions}, handles {proc.HandleCount}, private {proc.PrivateMemorySize64/1048576} MiB, working {proc.WorkingSet64/1048576} MiB CPU {(proc.TotalProcessorTime-cpu).TotalSeconds/sw.Elapsed.TotalSeconds*100/Environment.ProcessorCount:F2}% switches {switches}");
            }
        }
        for(int i=0;i<20&&!library.Playing;i++)await Task.Delay(100);
        Check("endurance complete",transitions>=80&&switches>=15&&library.Playing);
    }
}
