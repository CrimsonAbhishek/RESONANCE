using System.Threading;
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

sealed partial class Library : IPlaybackProvider
{
    readonly Action refresh;
    readonly Action<string> notice;
    readonly Dispatcher ui = Dispatcher.CurrentDispatcher;
    Engine engine;
    Action detach;
    MediaSource source;
    Track current;
    int generation;
    double resume;
    long savedAt;
    CancellationTokenSource work;
    List<Slot> queue = [];
    readonly List<Guid> history = [];
    readonly Stack<Guid> forward = new();
    public IReadOnlyList<Slot> Queue => queue;
    public int Cursor { get; private set; } = -1;
    Slot Selected => Cursor >= 0 && Cursor < queue.Count ? queue[Cursor] : null;
    public Song CurrentSong => Selected is Slot entry ? ById.GetValueOrDefault(entry.Song) : null;
    public string State { get; private set; } = "Ready";
    public bool CanSeek => engine?.PlaybackSession.CanSeek == true;
    public double Position => engine?.PlaybackSession.Position.TotalSeconds ?? 0;
    public double Duration => engine?.PlaybackSession.NaturalDuration.TotalSeconds ?? 0;
    public bool Playing => engine?.PlaybackSession.PlaybackState == Windows.Media.Playback.MediaPlaybackState.Playing;
    public double Volume { get => Data.Volume; set { Data.Volume = Math.Clamp(value, 0, 1); if (engine != null) engine.Volume = Data.Volume; Edit(false); } }
    public Library(Action update, Action<string> report)
    {
        refresh = update; notice = report;
        saveTimer.Tick += (_, _) => Persist();
        ReadShelf();
    }
    public void Snapshot(Media state)
    {
        state.Position = Position; state.Duration = Duration; state.Playing = Playing; state.Track = current;
        if (Data.Restore && Playing && Environment.TickCount64 - savedAt > 15000) SavePoint();
    }
    void SavePoint()
    {
        if (CurrentSong?.Remote == null && Data.Restore && Selected != null && engine != null)
        {
            savedAt = Environment.TickCount64; resume = Position;
            _ = Write("bookmark", new Bookmark(Selected.Id, resume));
        }
    }
    public void Stop()
    {
        SavePoint(); Release(); State = "Ready";
    }
    void Release()
    {
        ++generation; current = null; work?.Cancel(); work?.Dispose(); work = null;
        if (engine != null) { detach?.Invoke(); detach = null; engine.Pause(); engine.Source = null; engine.Dispose(); engine = null; }
        source?.Dispose(); source = null;
    }
    public void Start(Song song, IEnumerable<Song> order)
    {
        var rows = order.Take(Capacity).Select(s => { Register(s); return new Slot(Guid.NewGuid(), s.Id); }).ToList();
        int index = rows.FindIndex(x => x.Song == song.Id); if (index < 0) return;
        Data.Order = rows; queue = [.. rows]; Reindex(); history.Clear(); forward.Clear();
        if (Data.Shuffle)
        {
            var entry = queue[index]; queue.RemoveAt(index);
            Random.Shared.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(queue));
            queue.Insert(0, entry); index = 0;
        }
        PlayAt(index, false);
    }
    public void Mix()
    {
        var currentEntry = Selected; Data.Shuffle = !Data.Shuffle;
        if (!Data.Shuffle) queue = [.. Data.Order];
        else Random.Shared.Shuffle(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(queue)[(Cursor + 1)..]);
        Cursor = queue.IndexOf(currentEntry); forward.Clear(); Edit();
    }
    public void Enqueue(Song song, bool next)
    {
        if (queue.Count >= Capacity) { notice("Queue limit reached"); return; }
        Register(song); var entry = new Slot(Guid.NewGuid(), song.Id);
        Data.Order.Insert(next ? Data.Order.IndexOf(Selected) + 1 : Data.Order.Count, entry);
        queue.Insert(next ? Cursor + 1 : queue.Count, entry); forward.Clear(); Edit();
    }
    public void Move(int index, int delta)
    {
        if (index < 0 || index >= queue.Count) return;
        var hold = Selected; var row = queue[index];
        if (delta == 0)
        {
            if (hold == row) Stop();
            queue.RemoveAt(index); Data.Order.Remove(row);
        }
        else
        {
            var target = index + delta; if (target < 0 || target >= queue.Count) return;
            var neighbor = queue[target]; queue.RemoveAt(index); queue.Insert(target, row);
            Data.Order.Remove(row); Data.Order.Insert(Data.Order.IndexOf(neighbor) + (delta > 0 ? 1 : 0), row);
        }
        Cursor = queue.IndexOf(hold); forward.Clear(); Edit(); refresh();
    }
    public void PlayAt(int index, bool remember = true)
    {
        forward.Clear();
        if (remember && Selected != null && index != Cursor) Remember();
        Open(index, 0);
    }
    void Remember() { history.Add(Selected.Id); if (history.Count > 2000) history.RemoveAt(0); }
    void Notify(int id, Action action) => ui.InvokeAsync(() => { if (id == generation) action(); });
    async void Open(int index, double start)
    {
        if (index < 0 || index >= queue.Count) return;
        Release(); int id = generation; work = new(); var token = work.Token;
        Cursor = index; resume = 0;
        var song = CurrentSong;
        State = "Loading"; Edit(); refresh();
        try
        {
            var remote = song.Remote;
            var link = remote == null ? null : await Audius.Instance.Resolve(remote, token);
            var file = remote != null ? null : await StorageFile.GetFileFromPathAsync(song.Path).AsTask(token);
            if (id != generation) return;
            current = new(song.Title, song.Artist, song.Album, null) { Revision = -id, LocalPath = remote == null ? song.Path : null, HasTags = song.Named, Stream = remote };
            engine = new Engine { Volume = Volume, AutoPlay = false };
            engine.CommandManager.IsEnabled = false;
            void Ended(Engine sender, object args) => Notify(id, () => Advance(1, true));
            void Error(Engine sender, Windows.Media.Playback.MediaPlayerFailedEventArgs args) => Notify(id, Failed);
            void StateChange(Windows.Media.Playback.MediaPlaybackSession session, object args) => Notify(id, () =>
            {
                State = engine.PlaybackSession.PlaybackState.ToString();
                if (remote == null && Playing && Data.Recent.FirstOrDefault() != song.Id)
                {
                    Data.Recent.Remove(song.Id); Data.Recent.Insert(0, song.Id);
                    if (Data.Recent.Count > 100) Data.Recent.RemoveAt(100);
                    Edit();
                }
                refresh();
            });
            void Ready(Engine sender, object args) => Notify(id, () =>
            {
                if (start > 0 && start < Duration - 1 && CanSeek) engine.PlaybackSession.Position = TimeSpan.FromSeconds(start);
                refresh();
            });
            var playback = engine.PlaybackSession;
            engine.MediaEnded += Ended; engine.MediaFailed += Error; engine.MediaOpened += Ready;
            playback.PlaybackStateChanged += StateChange;
            detach = () =>
            {
                engine.MediaEnded -= Ended; engine.MediaFailed -= Error; engine.MediaOpened -= Ready;
                playback.PlaybackStateChanged -= StateChange;
            };
            source = link == null ? MediaSource.CreateFromStorageFile(file) : MediaSource.CreateFromUri(link);
            engine.Source = source; engine.Play(); refresh();
            if (remote != null)
            {
                _ = WatchOpening(id, token);
                var image = await Audius.Image(remote, token);
                if (id == generation) { current = current with { Origin = "Audius", Art = image }; refresh(); }
                return;
            }
            var pic = await Task.Run(() => Tags.Read(song.Path, token), token);
            if (id != generation) return;
            current = current with { Art = pic.Image, Origin = pic.Origin, EmbeddedLyrics = pic.Words }; refresh();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch { if (id == generation) Failed(); }
    }
    async Task WatchOpening(int id, CancellationToken token)
    {
        try
        {
            await Task.Delay(25000, token);
            if (id == generation && !Playing && Position == 0 && State is "Opening" or "Loading" or "Buffering") Failed();
        }
        catch (OperationCanceledException) { }
    }
    void Failed() { Release(); State = CurrentSong?.Remote == null ? "Cannot play · check file or codec" : "Audius unavailable · check access or retry later"; refresh(); notice(State); }
    internal static int Next(int cursor, int count, int repeat, bool automatic) =>
        automatic && repeat == 2 ? cursor : automatic && repeat == 0 && cursor == count - 1 ? -1 : (cursor + 1) % count;
    void Advance(int delta, bool automatic = false)
    {
        if (queue.Count == 0) { if (Items.Count > 0) Start(Items[Data.Shuffle ? Random.Shared.Next(Items.Count) : 0], Items); return; }
        if (delta < 0)
        {
            while (history.Count > 0)
            {
                var prev = history[^1]; history.RemoveAt(history.Count - 1);
                int i = queue.FindIndex(x => x.Id == prev); if (i < 0) continue;
                if (Selected != null) forward.Push(Selected.Id);
                Open(i, 0); return;
            }
            Open(Math.Max(0, Cursor - 1), 0); return;
        }
        var index = Next(Cursor, queue.Count, Data.Repeat, automatic);
        if (!(automatic && Data.Repeat == 2) && forward.TryPop(out var future))
        {
            int next = queue.FindIndex(x => x.Id == future); if (next >= 0) index = next;
        }
        if (index < 0) { engine.Pause(); if (CanSeek) engine.PlaybackSession.Position = TimeSpan.Zero; refresh(); return; }
        if (index != Cursor && Selected != null) Remember();
        Open(index, 0);
    }
    public void Command(string action, double seconds)
    {
        if (action == "next" || action == "prev") { Advance(action == "next" ? 1 : -1); return; }
        if (engine == null) { if (action == "seek") return; if (Cursor >= 0) Open(Cursor, Data.Restore ? resume : 0); else Advance(1); return; }
        if (action == "seek") { if (CanSeek) engine.PlaybackSession.Position = TimeSpan.FromSeconds(Math.Clamp(seconds, 0, Duration)); }
        else if (Playing) { engine.Pause(); SavePoint(); } else engine.Play();
    }
}
