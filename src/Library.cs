using System.Text.Json;
using Windows.Storage;
using Windows.Media.Core;
using Engine = Windows.Media.Playback.MediaPlayer;

interface IPlaybackProvider
{
    double Position { get; }
    double Volume { get; set; }
    void Snapshot(Media state);
    void Command(string action, double seconds);
    void Stop();
}

record Song(string Path, string Title, string Artist, string Album, double Seconds)
{
    public override string ToString() => $"{Title}     ·     {Artist}     {Album}     {TimeSpan.FromSeconds(Seconds):m\\:ss}";
}
sealed class Library : IPlaybackProvider
{
    static string Index => Path.Combine(Preferences.Root,"library.json");
    public List<Song> Items = new(), Queue = new();
    public int Cursor = -1, Repeat;
    public bool Shuffle;
    public event Action Changed;
    readonly Action refresh;
    readonly Action<string> notice;
    readonly Dispatcher ui = Dispatcher.CurrentDispatcher;
    Engine engine;
    MediaSource source;
    Track current;
    int generation;
    double level=.65;
    public bool CanSeek => engine?.PlaybackSession.CanSeek==true;
    public double Position => engine?.PlaybackSession.Position.TotalSeconds ?? 0;
    public double Volume { get => level; set { level=Math.Clamp(value,0,1); if(engine!=null)engine.Volume=level; } }
    public Library(Action update,Action<string> report)
    {
        refresh=update;notice=report;
        try {
            if(File.Exists(Index)) Items=JsonSerializer.Deserialize<List<Song>>(File.ReadAllText(Index))
                .Where(s=>s!=null && Allowed(s.Path) && s.Seconds is >=0 and < 1e8).ToList();
        } catch { notice("Library index could not be loaded"); }
    }
    static bool Allowed(string file) => !string.IsNullOrEmpty(file) && Path.IsPathFullyQualified(file) &&
        file[1]==':' && Path.GetExtension(file).ToLowerInvariant() is ".mp3" or ".flac" or ".wav" or ".aac" or ".m4a";
    public async Task<int> Import(IEnumerable<string> files)
    {
        int skipped=0;
        var known=Items.Select(s=>s.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach(var path in files){
            if(!Allowed(path)){skipped++;continue;}
            if(!known.Add(path))continue;
            try {
                var file=await StorageFile.GetFileFromPathAsync(path);
                var info=await file.Properties.GetMusicPropertiesAsync();
                Items.Add(new(path,string.IsNullOrWhiteSpace(info.Title)?file.DisplayName:info.Title,info.Artist,info.Album,info.Duration.TotalSeconds));
            } catch {skipped++;}
        }
        Directory.CreateDirectory(Preferences.Root);
        File.WriteAllText(Index+".tmp",JsonSerializer.Serialize(Items));File.Move(Index+".tmp",Index,true);
        Changed?.Invoke(); refresh(); return skipped;
    }
    // Read only tagged image payloads near the file boundaries. Leave the original file untouched.
    static BitmapSource Picture(string file)
    {
        using var stream=File.OpenRead(file);
        var data=new byte[Math.Min(stream.Length,13*1024*1024)];
        foreach(long offset in new[]{0L,stream.Length-data.Length}.Distinct()){
            stream.Position=offset;stream.ReadExactly(data);
            int tries=0;
            for(int i=4;i<data.Length-12 && tries<12;i++){
                if(data[i]!=255 && data[i]!=137)continue;
                var tail=data.AsSpan(i);
                bool png=data[i]==137 && tail[1..].StartsWith("PNG\r\n\u001a\n"u8);
                if(!png && !(tail[0]==255&&tail[1]==216&&tail[2]==255))continue;
                var header=data.AsSpan(Math.Max(0,i-8192),Math.Min(i,8192));
                if(header.IndexOf("APIC"u8)<0 && header.IndexOf("image/"u8)<0 && header.IndexOf("covr"u8)<0)continue;
                tries++;
                int end=png?tail.IndexOf("IEND"u8):tail.IndexOf(new byte[]{255,217});
                if(end<0)continue;
                int count=Math.Min(tail.Length,end+(png?8:2));
                if(count>12582912)continue;
                // JPEG EXIF can itself contain a thumbnail with an earlier end marker.
                if(!png)count=Math.Min(tail.Length,12582912);
                var image=Media.DecodeImage(tail[..count].ToArray(),int.MaxValue);
                if(image!=null)return image;
            }
        }
        return null;
    }
    public void Snapshot(Media state)
    {
        var session=engine?.PlaybackSession;
        state.Position=Position;state.Duration=session?.NaturalDuration.TotalSeconds ?? 0;
        state.Playing=session?.PlaybackState==Windows.Media.Playback.MediaPlaybackState.Playing;
        state.Track=current;
    }
    public void Stop(){
        generation++;current=null;
        if(engine!=null){engine.Pause();engine.Source=null;engine.Dispose();engine=null;}
        source?.Dispose();source=null;
    }
    public void Start(Song song,IEnumerable<Song> order){
        Queue=order.ToList();Cursor=Queue.IndexOf(song);
        if(Shuffle){Queue.RemoveAt(Cursor);Queue.Insert(0,song);Cursor=0;Mix();}
        Play();
    }
    public void Mix(){
        if(Queue.Count==0)return;
        var upcoming=Queue.Skip(Cursor+1).ToArray();if(Shuffle)Random.Shared.Shuffle(upcoming);else upcoming=upcoming.OrderBy(s=>s.Title).ToArray();
        Queue=Queue.Take(Cursor+1).Concat(upcoming).ToList();Changed?.Invoke();
    }
    async void Play(){
        if(Cursor<0 || Cursor>=Queue.Count)return;
        Stop(); int id=generation;
        var song=Queue[Cursor];Changed?.Invoke();
        try{
            var file=await StorageFile.GetFileFromPathAsync(song.Path);
            var art=await Task.Run(()=>Picture(song.Path));
            if(id!=generation)return;
            current=new(song.Title,song.Artist,song.Album,art){Revision=-id};
            engine=new Engine{Volume=level,AutoPlay=false};
            engine.CommandManager.IsEnabled=false;
            engine.MediaEnded+=(_,_)=>ui.InvokeAsync(()=>{if(id==generation)Advance(1,true);});
            engine.MediaFailed+=(_,_)=>ui.InvokeAsync(()=>{if(id==generation)Failed();});
            engine.MediaOpened+=(_,_)=>ui.InvokeAsync(()=>{if(id==generation)refresh();});
            source=MediaSource.CreateFromStorageFile(file);engine.Source=source;engine.Play();refresh();
        }catch{if(id==generation)Failed();}
    }
    void Failed(){Stop();refresh();notice("File unavailable or unsupported by Windows. Try Next.");}
    void Advance(int delta,bool automatic=false){
        if(Queue.Count==0){if(Items.Count>0)Start(Items[Shuffle?Random.Shared.Next(Items.Count):0],Items);return;}
        int i=Cursor+(automatic&&Repeat==2?0:delta);
        if(i>=Queue.Count && automatic && Repeat==0){engine.Pause();engine.PlaybackSession.Position=TimeSpan.Zero;refresh();return;}
        Cursor=(i+Queue.Count)%Queue.Count;Play();
    }
    public void Command(string action,double seconds){
        if(action=="next"||action=="prev"){Advance(action=="next"?1:-1);return;}
        if(engine==null){if(Cursor>=0)Play();else Advance(1);return;}
        var session=engine.PlaybackSession;
        if(action=="seek"){if(session.CanSeek)session.Position=TimeSpan.FromSeconds(Math.Clamp(seconds,0,session.NaturalDuration.TotalSeconds));}
        else if(session.PlaybackState==Windows.Media.Playback.MediaPlaybackState.Playing)engine.Pause();else engine.Play();
    }
}
