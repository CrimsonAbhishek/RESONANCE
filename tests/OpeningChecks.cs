using System.Threading;
sealed partial class Library
{
    sealed class Hold : IOnlineMusic
    {
        internal TaskCompletionSource<Uri> Pending = new();
        public Task<Uri> Resolve(Listing song,CancellationToken t)=>Pending.Task;
        public Task<BrowseResult> Page(string q,string k,string id,int offset,CancellationToken token)=>throw new NotSupportedException();
    }
    internal static async Task Probe(Action<string,bool> check)
    {
        var gate=new Hold();
        var db=new Library(()=>{},_=>{},gate);
        db.timeoutMs=300;
        var remote=new Listing("Aa","Bb","Day","Author","test","",20,"","Audius").Song();
        db.Connect();db.Start(remote,[remote,remote]);
        db.Command("pause",0);db.Command("pause",0);
        await Task.Delay(450);
        check("paused opening preserved",db.work!=null&&!db.wantsPlay);
        db.Command("play",0);db.Command("play",0);
        await Task.Delay(650);
        bool expired=db.work==null;
        db.Disconnect();gate.Pending.TrySetException(new IOException());
        await Task.Delay(80);
        check("stale error after revoke",!db.Playing&&db.State=="Ready");
        var second=remote with{Id=Guid.NewGuid(),Title="Second"};
        db.timeoutMs=4000;
        gate.Pending=new();
        db.Connect();db.Start(remote,[remote,second]);
        int original=db.generation;
        db.OnPlaybackError(original,true,false);
        await Task.Delay(80);
        check("one bounded reconnect",db.State=="Reconnecting"&&db.generation!=original);
        int retry=db.generation;
        db.Move(0,1);
        check("queue reorder keeps retry identity",db.CurrentSong.Id==remote.Id&&db.Cursor==1);
        db.PlayAt(0);db.Command("pause",0);
        db.OnPlaybackError(retry,true,true);
        await Task.Delay(120);
        check("late reconnect failure cannot stop next entry",db.CurrentSong.Id==second.Id&&db.work!=null&&db.Status=="Paused");
        db.Disconnect();
        gate.Pending.TrySetResult(new Uri("https://invalid.invalid/"));
        await Task.Delay(100);
        check("late provider completion cannot restore access",!db.Playing&&db.work==null&&db.engine==null&&!db.Connected&&db.Queue.Count==0);
        db.Close();
        check("resumed opening timeout",expired);
        for(int i=0;i<8;i++){
            var session=new ProcessMeter(new());
            if(i%2==0)await Task.Delay(60);
            session.Dispose();session.Dispose();
            await session.Finished.WaitAsync(TimeSpan.FromSeconds(3));
        }
        check("eight capture shutdowns during activation and capture",true);
        string dir=Path.GetFullPath("monitor-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string path=Path.Combine(dir,"track.wav"), dest=Path.Combine(dir,"moved.wav");
        var watch=new Library(()=>{},_=>{});
        watch.Data.Folders.Clear();watch.Data.Folders.Add(dir);watch.Data.Watch=true;watch.Edit();
        async Task Until(string name,Func<bool> done){
            for(int i=0;i<85;i++){
                await Task.Delay(100);
                if(!watch.Indexing&&done()){check(name,true);return;}
            }
            check(name,false);
        }
        await Until("watcher active",()=>watch.watchers.Count==1);
        File.Copy(Path.GetFullPath("../native/sample.wav"),path);
        await Until("debounced creation",()=>watch.Items.Count(x=>x.Path==path)==1);
        var song=watch.Items.Single(x=>x.Path==path);
        watch.Data.Stars.Add(song.Id);watch.Data.Lists["Studio"]=[song.Id];watch.Enqueue(song,false);
        File.Move(path,dest);
        await Until("rename retained favourite playlist and queue",()=>watch.ById[song.Id].Path==dest&&watch.Data.Stars.Contains(song.Id)&&watch.Data.Lists["Studio"].Contains(song.Id)&&watch.Queue.Any(x=>x.Song==song.Id));
        long old=watch.ById[song.Id].Stamp;
        File.SetLastWriteTimeUtc(dest,DateTime.UtcNow.AddSeconds(3));
        await Until("metadata refresh",()=>watch.ById[song.Id].Stamp!=old&&watch.ById[song.Id].Stamp!=0);
        File.Move(dest,Path.Combine(dir,"offline.bin"));
        await Until("offline retains identity",()=>watch.Missing.Contains(song.Id)&&watch.Data.Stars.Contains(song.Id));
        File.Move(Path.Combine(dir,"offline.bin"),dest);
        await Until("returning file restores availability",()=>!watch.Missing.Contains(song.Id));
        watch.Forget(watch.ById[song.Id]);
        File.SetLastWriteTimeUtc(dest,DateTime.UtcNow.AddSeconds(7));
        await Task.Delay(2000);
        check("forgotten file stays on disk and out of the index",!watch.Items.Any(x=>x.Path==dest)&&File.Exists(dest));
        watch.Data.Watch=false;watch.Edit();watch.Close();
        check("monitor disabled",watch.watchers.Count==0&&!watch.monitor.IsEnabled);
    }
}
