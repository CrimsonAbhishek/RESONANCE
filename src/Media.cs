using System.Diagnostics;
using System.Text;
using System.Threading;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
using State = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;
using Entry = PlaybackCatalog<Windows.Media.Control.GlobalSystemMediaTransportControlsSession>.Entry;

record Track(string Title, string Artist, string Album, BitmapSource Art)
{
    // A repeated track can restart the presentation while retaining its imported lyrics.
    public long Revision { get; init; }
    public bool Video { get; init; }
    public int Tempo { get; init; }
    public Listing Stream { get; init; }
    public string LocalPath { get; init; }
    public bool HasTags { get; init; } = true;
    public string Origin { get; init; }
    public string EmbeddedLyrics { get; init; }
    public string Key => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
        Encoding.UTF8.GetBytes(Title + "\0" + Artist + "\0" + Album)));
}

sealed class Media : IDisposable
{
    readonly PlaybackCatalog<Session> catalog = new();
    readonly PlaybackClock clock = new();
    readonly PlaybackPoll polling = new();
    PlaybackCommands commands;
    Manager manager;
    Entry selected;
    MetadataWatch watch;
    string preference = "";
    bool disposed;
    double origin;
    long readVersion = -1, lastCheck, revision, lastLabels, lastStamp;
    double lastAbsolute;
    int decoded;
    string imageHash;
    BitmapSource lastArt;

    public string[] Sources = [];
    public string Source => selected?.Id ?? "";
    public bool Busy => polling.Busy;
    public bool Playing;
    public double Duration, Position, Rate = 1;
    public GlobalSystemMediaTransportControlsSessionPlaybackControls Controls;
    public Track Track;
    public string Error = "";
    public int DecodeSize = 1920;
    public static string PersistentSource(string id) => PlaybackCatalog<Session>.Persistent(id);
    public string FriendlySource(string id, bool detailed = false) => catalog.Name(id, detailed);

    // A separate listener means a late event from an old source cannot dirty the new one
    // or hold a reference to the current player after an unsubscribe failure.
    sealed class MetadataWatch
    {
        public long Version;
        public void Changed(Session sender, MediaPropertiesChangedEventArgs e) => Interlocked.Increment(ref Version);
    }

    static string Clean(string s)
    {
        var text = new StringBuilder();
        foreach (var rune in (s ?? "").EnumerateRunes())
        {
            if (text.Length + rune.Utf16SequenceLength > 350) break;
            if (!Rune.IsControl(rune)) text.Append(rune.ToString());
        }
        return text.ToString().Trim();
    }

    public static double Clock(double pos, double age, double rate, bool play, double end)
        => PlaybackClock.Advance(pos, age, rate, play, end);

    internal static double Timeline(double start, double end, double pos, double age, double rate, bool play)
        => Clock(pos - start, age < 0 || age > end - start ? 0 : age, rate, play, Math.Max(0, end - start));

    static bool Active(Entry item)
    {
        try { return item?.Session.GetPlaybackInfo()?.PlaybackStatus == State.Playing; }
        catch { return false; } // Closing tabs can vanish between GetSessions and GetPlaybackInfo.
    }

    Entry Pick(Session foreground)
    {
        var entries = catalog.Entries;
        var auto = Array.Find(entries, item => item.Session.Equals(foreground));
        var chosen = catalog.Find(preference);
        if (chosen != null) return chosen;
        // A saved app preference can have several live sessions after restart.
        if (preference.Length != 0 && preference == PersistentSource(preference))
        {
            bool Matches(Entry item) => item?.App == preference;
            if (Matches(selected) && entries.Contains(selected)) return selected;
            if (Matches(auto)) return auto;
            var match = Array.Find(entries, item => Matches(item) && Active(item))
                ?? Array.Find(entries, Matches);
            if (match != null) return match;
        }
        return Active(auto) ? auto : Array.Find(entries, Active) ?? auto ?? entries.FirstOrDefault();
    }

    void Detach()
    {
        commands?.Dispose();
        commands = null;
        if (selected != null && watch != null)
        {
            try { selected.Session.MediaPropertiesChanged -= watch.Changed; }
            catch { /* A disconnected WinRT source may no longer accept remove_Event. */ }
        }
        selected = null;
        watch = null;
        readVersion = -1;
        Track = null;
        Controls = null;
        Playing = false;
        Position = Duration = origin = 0;
        Rate = 1;
        clock.Reset();
    }

    public void Invalidate()
    {
        polling.Invalidate();
        Detach();
        Sources = [];
        catalog.Clear();
        lastArt = null;
        imageHash = null;
        manager = null;
        lastLabels = 0;
        Error = "";
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        Invalidate();
    }

    public void Select(string id)
    {
        id ??= "";
        if (disposed || preference == id) return;
        preference = id;
        polling.Invalidate();
        Detach();
    }

    public Task Poll(string preferred)
    {
        if (disposed) return Task.CompletedTask;
        Select(preferred);
        return polling.Run(Read, () =>
        {
            Invalidate();
            Error = "Windows media session unavailable. Retrying…";
        });
    }

    async Task Read(CancellationToken request)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(request);
        deadline.CancelAfter(TimeSpan.FromSeconds(7));
        var token = deadline.Token;
        if (manager == null)
        {
            var ready = await Manager.RequestAsync().AsTask(token).WaitAsync(token);
            token.ThrowIfCancellationRequested();
            manager = ready;
        }

        catalog.Update(manager.GetSessions(), s => s.SourceAppUserModelId);
        var next = Pick(manager.GetCurrentSession());
        Sources = catalog.Entries.Select(item => item.Id).ToArray();
        if (selected != next)
        {
            Detach();
            if (next != null)
            {
                selected = next;
                watch = new MetadataWatch();
                next.Session.MediaPropertiesChanged += watch.Changed;
            }
        }

        if (next == null) { Error = ""; return; }
        var source = next.Session;
        long version = Interlocked.Read(ref watch.Version);
        bool changed = version != readVersion;
        var incoming = Track;
        if (changed || Track == null || Environment.TickCount64 - lastCheck > (string.IsNullOrWhiteSpace(Track.Artist) || string.IsNullOrWhiteSpace(Track.Title) || string.IsNullOrWhiteSpace(Track.Album) ? 3000 : 15000) || lastArt != null && decoded != DecodeSize)
        {
            var info = await source.TryGetMediaPropertiesAsync().AsTask(token).WaitAsync(token);
            token.ThrowIfCancellationRequested();
            BitmapSource artwork = null;
            try { artwork = await Thumbnail(info.Thumbnail, token); }
            catch (Exception ex) when (!token.IsCancellationRequested) { Diagnostic.Event("media.thumbnail", ex); }
            token.ThrowIfCancellationRequested();
            if (Interlocked.Read(ref watch.Version) != version)
            {
                // A new media event superseded this async metadata read. Re-read on the next poll.
                Track = null;
                return;
            }
            if (!manager.GetSessions().Any(s => s.Equals(source))) { Detach(); return; }
            incoming = new Track(Clean(info.Title), Clean(string.IsNullOrWhiteSpace(info.Artist) ? info.AlbumArtist : info.Artist), Clean(info.AlbumTitle), artwork);
            lastCheck = Environment.TickCount64;
        }

        // Read the timeline *after* awaiting the artwork. A slow thumbnail cannot anchor
        // playback to the point at which the request started.
        var playback = source.GetPlaybackInfo();
        var time = source.GetTimelineProperties();
        token.ThrowIfCancellationRequested();
        bool playing = playback.PlaybackStatus == State.Playing;
        var rate = playback.PlaybackRate is > 0 and <= 8 ? playback.PlaybackRate.Value : 1;
        double start = time.StartTime.TotalSeconds;
        double end = time.EndTime.TotalSeconds;
        if (end <= start && time.MaxSeekTime.TotalSeconds > start && time.MaxSeekTime.TotalSeconds - start <= 3600)
            end = time.MaxSeekTime.TotalSeconds;
        double raw = time.Position.TotalSeconds;
        bool different = Track == null || !ReferenceEquals(incoming, Track) && incoming.Key != Track.Key;
        bool restarted = changed && !different && raw - start < 1.5 && Position > 2 &&
            (lastStamp != time.LastUpdatedTime.UtcTicks || Math.Abs(lastAbsolute - raw) > .05 ||
             Duration > 0 && Duration - Position < 1.25);
        lastStamp = time.LastUpdatedTime.UtcTicks;
        lastAbsolute = raw;
        if (different || restarted) revision++;
        if (!ReferenceEquals(incoming, Track)) incoming = incoming with { Revision = revision };
        Position = clock.Observe(start, end, raw, time.LastUpdatedTime.UtcTicks,
            (DateTimeOffset.UtcNow - time.LastUpdatedTime).TotalSeconds, rate, playing,
            Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency, different || restarted);
        origin = start;
        Duration = Math.Max(0, end - start);
        Playing = playing;
        Rate = rate;
        Controls = playback.Controls;
        Track = incoming;
        next.Title = incoming.Title;
        readVersion = version;
        Error = "";
        commands ??= new PlaybackCommands();
        if (Environment.TickCount64 - lastLabels > 12000 && catalog.Entries.Any(e => e.Multiple))
        {
            lastLabels = Environment.TickCount64;
            foreach (var item in catalog.Entries.Where(e => e.Multiple && e != next).Take(6))
                _ = Describe(item);
        }
    }

    async Task Describe(Entry item)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try
        {
            var props = await item.Session.TryGetMediaPropertiesAsync().AsTask(timeout.Token).WaitAsync(timeout.Token);
            if (catalog.Find(item.Id) == item && selected != item) item.Title = Clean(props.Title);
        }
        catch { /* The temporary ordinal alone is enough to select an unavailable label. */ }
    }

    public async Task<string> Send(string action, double value = 0)
    {
        var target = selected;
        var lane = commands;
        if (disposed || target == null || lane == null)
            return Error = "No ready playback source. Select a player first.";
        long atRevision = revision;
        var start = origin;
        var error = await lane.Run(async token =>
        {
            // A replacement session from the same application must never inherit a command.
            if (selected != target || !manager.GetSessions().Any(s => s.Equals(target.Session)))
                return "The selected player closed or changed.";
            var session = target.Session;
            var state = session.GetPlaybackInfo();
            var allowed = state.Controls;
            if (allowed == null) return "This player exposes no playback controls.";
            bool pause = state.PlaybackStatus == State.Playing;
            if ((action == "play" && pause) || (action == "pause" && state.PlaybackStatus == State.Paused)) return "";
            if (action == "seek")
            {
                if (!double.IsFinite(value) || Duration <= 0 || !allowed.IsPlaybackPositionEnabled)
                    return "Seeking is unavailable for this track.";
                if (revision != atRevision || start != origin || readVersion != Interlocked.Read(ref watch.Version))
                    return "The track changed. Seek again.";
                value = Math.Clamp(value, 0, Duration);
            }
            token.ThrowIfCancellationRequested();
            var operation = action switch
            {
                "prev" when allowed.IsPreviousEnabled => session.TrySkipPreviousAsync(),
                "next" when allowed.IsNextEnabled => session.TrySkipNextAsync(),
                "seek" => session.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(value + start).Ticks),
                "pause" when allowed.IsPauseEnabled => session.TryPauseAsync(),
                "play" when allowed.IsPlayEnabled => session.TryPlayAsync(),
                "toggle" when pause && allowed.IsPauseEnabled => session.TryPauseAsync(),
                "toggle" when !pause && allowed.IsPlayEnabled => session.TryPlayAsync(),
                "toggle" when allowed.IsPlayPauseToggleEnabled => session.TryTogglePlayPauseAsync(),
                _ => null
            };
            if (operation == null) return "This action is unavailable in the selected player.";
            return await operation.AsTask(token).WaitAsync(token) ? "" : "The player declined the command.";
        });
        if (commands == lane) Error = error;
        return error;
    }

    async Task<BitmapSource> Thumbnail(IRandomAccessStreamReference reference, CancellationToken token)
    {
        if (reference == null) return null;
        using var stream = await reference.OpenReadAsync().AsTask(token).WaitAsync(token);
        if (stream.Size is 0 or > 12582912) return null;
        using var reader = new DataReader(stream);
        uint length = (uint)stream.Size;
        uint count = await reader.LoadAsync(length).AsTask(token).WaitAsync(token);
        if (count != length) return null;
        var bytes = new byte[count];
        reader.ReadBytes(bytes);
        token.ThrowIfCancellationRequested();
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        int size = DecodeSize;
        if (hash == imageHash && decoded == size) return lastArt;
        var image = await Task.Run(() => DecodeImage(bytes, int.MaxValue), token).WaitAsync(token);
        token.ThrowIfCancellationRequested();
        imageHash = hash; decoded = size; lastArt = image;
        return image;
    }

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BitmapSource, System.Drawing.Size[]> imageSizes = new();
    internal static System.Drawing.Size SourceSize(BitmapSource image) => imageSizes.TryGetValue(image,out var size)?size[0]:new(image.PixelWidth,image.PixelHeight);
    internal static BitmapSource DecodeImage(byte[] bytes, int maxSide)
    {
        if (bytes is not { Length: >= 12 and <= 12582912 } || maxSide < 1) return null;
        bool supported = bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF ||
            bytes[0] == 0x89 && bytes.AsSpan(1, 7).SequenceEqual("PNG\r\n\x1a\n"u8) ||
            bytes.AsSpan(0, 3).SequenceEqual("GIF"u8) || bytes.AsSpan(0, 2).SequenceEqual("BM"u8) ||
            bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) && bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8);
        if (!supported) return null;
        try
        {
            using var data = new MemoryStream(bytes, false);
            var frame = BitmapFrame.Create(data, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            int w = frame.PixelWidth, h = frame.PixelHeight;
            if (w < 1 || h < 1 || (long)w * h > 32000000 || h > 8 * w || w > 8 * h) return null;
            data.Position = 0;
            var b = new BitmapImage();
            b.BeginInit(); b.StreamSource = data; b.CacheOption = BitmapCacheOption.OnLoad;
            int size = maxSide;
            if (Math.Max(w, h) > size)
            {
                if (w >= h) b.DecodePixelWidth = size; else b.DecodePixelHeight = size;
            }
            b.EndInit(); b.Freeze(); imageSizes.Add(b,[new(w,h)]);return b;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or
            NotSupportedException or FormatException or ArgumentException or COMException)
        { return null; }
    }
}
