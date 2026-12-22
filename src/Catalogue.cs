using System.Text.Json;
using System.Threading;
using Windows.Storage;

record Song(string Path, string Title, string Artist, string Album, double Seconds)
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public long Stamp { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public Listing Remote { get; init; }
    public bool Named { get; init; }
    public override string ToString() => $"{Title}   {Artist}   {Album}";
}

record Slot(Guid Id, Guid Song);
sealed class Shelf
{
    public int Schema { get; set; } = 1;
    public bool Watch { get; set; }
    public List<string> Ignored { get; set; } = [];
    public List<string> Folders { get; set; } = [];
    public Dictionary<string, List<Guid>> Lists { get; set; } = new();
    public HashSet<Guid> Stars { get; set; } = [];
    public List<Guid> Recent { get; set; } = [];
    public List<Slot> Order { get; set; } = [];
    public List<Guid> Sequence { get; set; } = [];
    public Guid Selected { get; set; }
    public bool Shuffle { get; set; }
    public int Repeat { get; set; }
    public double Volume { get; set; } = .65;
    public bool Restore { get; set; }
    public Dictionary<string, double> Offsets { get; set; } = new();
}
record Catalogue(int Schema, List<Song> Songs);
record Bookmark(Guid Entry, double Position);
sealed partial class Library
{
    const int Capacity = 50000;
    const int MaxBytes = 64 * 1024 * 1024;
    readonly string root = Preferences.Root;
    readonly HashSet<string> damaged = [];
    public List<Song> Items { get; private set; } = [];
    public Shelf Data { get; private set; } = new();
    public Dictionary<Guid, Song> ById { get; private set; } = new();
    public HashSet<Guid> Missing { get; private set; } = [];
    public bool Indexing { get; private set; }
    public event Action Changed;
    string FileFor(string name) => Path.Combine(root, name + ".json");

    T Load<T>(string name, Func<byte[], T> read, T empty)
    {
        var file = FileFor(name);
        foreach (var path in new[] { file, file + ".bak" })
        {
            if (!File.Exists(path)) continue;
            try
            {
                if (new FileInfo(path).Length > MaxBytes) throw new InvalidDataException();
                return read(File.ReadAllBytes(path)) ?? throw new InvalidDataException();
            }
            catch { damaged.Add(file); notice("Library recovery · check " + name + " backup"); }
        }
        return empty;
    }
    static bool Allowed(string path) => !string.IsNullOrEmpty(path) && path.Length >= 3 && path[1] == ':' && Path.IsPathFullyQualified(path) &&
        Path.GetExtension(path).ToLowerInvariant() is ".mp3" or ".wav" or ".flac" or ".m4a" or ".aac";
    void ReadShelf()
    {
        bool migrate = false;
        Items = Load<List<Song>>("library", bytes =>
        {
            using var doc = JsonDocument.Parse(bytes);
            migrate = doc.RootElement.ValueKind == JsonValueKind.Array;
            var songs = migrate ? doc.RootElement.Deserialize<List<Song>>() :
                doc.RootElement.Deserialize<Catalogue>() is { Schema: 1 } db ? db.Songs : throw new InvalidDataException();
            if (songs.Count > Capacity || songs.Any(s => s == null || !Allowed(s.Path) || s.Title == null || s.Artist == null || s.Album == null || s.Seconds is < 0 or > 1e8)) throw new InvalidDataException();
            return songs.DistinctBy(s => s.Path, StringComparer.OrdinalIgnoreCase).DistinctBy(s => s.Id).ToList();
        }, []);
        Reindex();
        Data = Load("shelf", bytes =>
        {
            var d = JsonSerializer.Deserialize<Shelf>(bytes);
            if (d.Schema != 1 || d.Lists == null || d.Lists.Values.Any(v => v == null) || d.Offsets == null || d.Stars == null || d.Recent == null ||
                d.Ignored==null || d.Ignored.Count>Capacity || d.Ignored.Any(string.IsNullOrEmpty) || d.Folders == null || d.Folders.Any(string.IsNullOrEmpty) || d.Order == null || d.Sequence == null ||
                d.Order.Any(x => x == null) || d.Order.Count > Capacity || d.Repeat is < 0 or > 2 || d.Volume is < 0 or > 1) throw new InvalidDataException();
            return d;
        }, new Shelf());
        Data.Recent = Data.Recent.Where(ById.ContainsKey).Distinct().Take(100).ToList();
        Data.Order = Data.Order.Where(s => ById.ContainsKey(s.Song)).DistinctBy(s => s.Id).ToList();
        var slots = Data.Order.ToDictionary(s => s.Id);
        queue = Data.Sequence.Distinct().Where(slots.ContainsKey).Select(x => slots[x]).ToList();
        if (queue.Count != slots.Count) queue = [.. Data.Order];
        Cursor = queue.FindIndex(s => s.Id == Data.Selected);
        var point = Load<Bookmark>("bookmark", b => JsonSerializer.Deserialize<Bookmark>(b), null);
        if (Data.Restore && point != null && point.Entry == Data.Selected && point.Position is > 0 and < 1e8) resume = point.Position;
        if (migrate) SaveIndex().GetAwaiter().GetResult();
    }
    void Reindex()
    {
        var old = ById; ById = Items.ToDictionary(s => s.Id);
        foreach (var slot in queue) if (old.TryGetValue(slot.Song, out var song) && song.Remote != null) ById[slot.Song] = song;
    }
    void Register(Song s) { if (s.Remote != null) ById[s.Id] = s; }
    Task pending = Task.CompletedTask;
    Task Write<T>(string name, T snapshot)
    {
        var file = FileFor(name);
        var old = pending;
        return pending = Task.Run(async () =>
        {
            await old.ConfigureAwait(false);
            var tmp = file + "." + Guid.NewGuid() + ".tmp";
            try
            {
                Directory.CreateDirectory(root);
                var bytes = JsonSerializer.SerializeToUtf8Bytes(snapshot);
                if (bytes.Length > MaxBytes) throw new InvalidDataException();
                File.WriteAllBytes(tmp, bytes);
                if (File.Exists(file)) File.Replace(tmp, file, damaged.Remove(file) ? file + ".damaged" : file + ".bak");
                else File.Move(tmp, file);
            }
            catch { _ = ui.InvokeAsync(() => notice("Could not save " + name + ". Check disk space and permissions.")); }
            finally { try { File.Delete(tmp); } catch { } }
        });
    }
    Task SaveIndex() => Write("library", new Catalogue(1, [.. Items]));
    readonly DispatcherTimer saveTimer = new() { Interval = TimeSpan.FromMilliseconds(450) };
    void Persist()
    {
        saveTimer.Stop();
        Data.Sequence = queue.Select(x => x.Id).ToList(); Data.Selected = CurrentSong?.Remote == null ? Selected?.Id ?? Guid.Empty : Guid.Empty;
        // Freeze the small mutable collections before background serialization.
        _ = Write("shelf", new Shelf
        {
            Folders = [.. Data.Folders], Watch=Data.Watch, Ignored=[.. Data.Ignored],
            Stars = [.. Data.Stars],
            Recent = [.. Data.Recent],
            Order = Data.Order.Where(x => ById[x.Song].Remote == null).ToList(),
            Sequence = queue.Where(x => ById[x.Song].Remote == null).Select(x => x.Id).ToList(),
            Selected = Data.Selected,
            Shuffle = Data.Shuffle,
            Repeat = Data.Repeat,
            Volume = Data.Volume,
            Restore = Data.Restore,
            Offsets = new(Data.Offsets),
            Lists = Data.Lists.ToDictionary(x => x.Key, x => x.Value.ToList())
        });
    }
    public void Edit(bool redraw = true) { if (lifetime.IsCancellationRequested) return; SyncFolders(); saveTimer.Stop(); saveTimer.Start(); if (redraw) Changed?.Invoke(); }
    public Task Flush() { if (saveTimer.IsEnabled) Persist(); return pending; }
    readonly CancellationTokenSource lifetime = new();
    public void Close() { if (lifetime.IsCancellationRequested) return; lifetime.Cancel(); StopFolders(); Stop(); Flush().GetAwaiter().GetResult(); }
    public bool Playlist(string oldName, string name)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 90 || Data.Lists.ContainsKey(name)) return false;
        Data.Lists[name] = oldName == null ? [] : Data.Lists[oldName];
        if (oldName != null) Data.Lists.Remove(oldName);
        Edit(); return true;
    }
    public void Forget(Song song)
    {
        if (Indexing) { notice("Wait for the current scan to finish."); return; }
        if (CurrentSong?.Id == song.Id) Stop();
        var playing = Selected;
        if(Data.Ignored.Count<Capacity)Data.Ignored.Add(song.Path);
        Items.Remove(song); ById.Remove(song.Id); Missing.Remove(song.Id);
        queue.RemoveAll(x => x.Song == song.Id); Data.Order.RemoveAll(x => x.Song == song.Id); Cursor = queue.IndexOf(playing);
        Data.Stars.Remove(song.Id); Data.Recent.Remove(song.Id);
        foreach (var list in Data.Lists.Values) list.RemoveAll(x => x == song.Id);
        _ = SaveIndex(); Edit(); refresh();
    }
    int checkVersion;
    public Task CheckFiles()=>CheckAffected(null,lifetime.Token);
    async Task CheckAffected(HashSet<string> paths,CancellationToken token)
    {
        int version=++checkVersion;
        var songs=Items.ToArray();
        var state=await Task.Run(()=>{
            var tested=new HashSet<Guid>();
            var absent=new HashSet<Guid>();
            foreach(var song in songs){
                if(token.IsCancellationRequested)break;
                if(paths!=null&&!paths.Contains(song.Path))continue;
                tested.Add(song.Id);
                if(!File.Exists(song.Path))absent.Add(song.Id);
            }
            return (tested,absent);
        });
        if(token.IsCancellationRequested||version!=checkVersion)return;
        if(paths==null)Missing=state.absent;
        else{Missing.ExceptWith(state.tested);Missing.UnionWith(state.absent);}
        Changed?.Invoke();
    }
    public async Task<int> Relocate(string oldFolder, string dest)
    {
        if (Indexing) return 0;
        Indexing = true;
        try
        {
            var snapshot = Items.ToArray();
            var moved = await Task.Run(() =>
            {
                var paths = snapshot.Select(x => x.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var changes = new Dictionary<Guid, string>();
                foreach (var song in snapshot)
                {
                    var relative = Path.GetRelativePath(oldFolder, song.Path);
                    if (Path.IsPathRooted(relative) || relative.StartsWith("..") || File.Exists(song.Path)) continue;
                    var target = Path.Combine(dest, relative);
                    if (Allowed(target) && File.Exists(target) && paths.Add(target)) changes.Add(song.Id, target);
                }
                return changes;
            });
            if (lifetime.IsCancellationRequested) return 0;
            if (moved.Count != 0)
            {
                Items = Items.Select(s => moved.TryGetValue(s.Id, out var path) ? s with { Path = path, Stamp = 0 } : s).ToList();
                Reindex(); Missing.ExceptWith(moved.Keys);
                if (!Data.Folders.Contains(dest)) Data.Folders.Add(dest);
                await SaveIndex(); Edit();
            }
            return moved.Count;
        }
        finally { Indexing = false; }
    }
    public static IEnumerable<string> Files(string folder) => Directory.EnumerateFiles(folder, "*", new EnumerationOptions
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = System.IO.FileAttributes.ReparsePoint,
        MaxRecursionDepth = 64
    }).Where(Allowed);
    public async Task<int> Import(IEnumerable<string> files, CancellationToken token = default, IProgress<int> progress = null, bool automatic=false, HashSet<string> affected=null)
    {
        if (Indexing) throw new InvalidOperationException("Busy");
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, lifetime.Token);
        token = linked.Token; token.ThrowIfCancellationRequested();
        Indexing = true;
        try
        {
            var snapshot = Items.ToArray();
            var result = await Task.Run(async () =>
            {
                var ignored=Data.Ignored.ToHashSet(StringComparer.OrdinalIgnoreCase);
                var songs = snapshot.ToDictionary(x => x.Path, StringComparer.OrdinalIgnoreCase);
                int count = 0, skipped = 0;
                bool modified=false;
                foreach (var input in files)
                {
                    token.ThrowIfCancellationRequested();
                    if (++count % 32 == 0) progress?.Report(count);
                    if (!Allowed(input)) { skipped++; continue; }
                    try
                    {
                        var path = Path.GetFullPath(input);
                        if(automatic&&ignored.Contains(path))continue;
                        var stamp = File.GetLastWriteTimeUtc(path).Ticks;
                        songs.TryGetValue(path, out var old);
                        if (old?.Stamp == stamp) continue;
                        if (old == null && songs.Count >= Capacity) { skipped++; continue; }
                        var file = await StorageFile.GetFileFromPathAsync(path).AsTask(token);
                        var m = await file.Properties.GetMusicPropertiesAsync().AsTask(token);
                        bool named = !string.IsNullOrWhiteSpace(m.Title) && m.Title != file.DisplayName;
                        modified=true;
                        songs[path] = new(path, named ? m.Title : file.DisplayName, m.Artist ?? "", m.Album ?? "", m.Duration.TotalSeconds)
                        {
                            Named = named,
                            Stamp = stamp,
                            Id = old?.Id ?? Guid.NewGuid()
                        };
                    }
                    catch (OperationCanceledException) { throw; }
                    catch { skipped++; }
                }
                return (songs: modified||!automatic?songs.Values.ToList():null, skipped);
            }, token);
            token.ThrowIfCancellationRequested();
            if(result.songs==null){await CheckAffected(affected,token);return result.skipped;}
            Items = result.songs;
            if(!automatic&&Data.Ignored.Count>0){var known=Items.Select(x=>x.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);Data.Ignored.RemoveAll(known.Contains);Edit(false);}
            Reindex(); await SaveIndex(); token.ThrowIfCancellationRequested(); await CheckAffected(affected,token); token.ThrowIfCancellationRequested(); refresh(); return result.skipped;
        }
        finally { Indexing = false; }
    }
}
