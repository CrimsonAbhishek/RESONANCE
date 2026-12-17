using Windows.Media.Control;
using Windows.Storage.Streams;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;
record Track(string Title, string Artist, string Album, BitmapSource Art)
{
    public string Key => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Title + "\0" + Artist + "\0" + Album)));
}
class Media
{
    Manager manager;
    Session current;
    volatile bool dirty = true;
    public string[] Sources = [];
    public string Source => current?.SourceAppUserModelId ?? "";
    public bool Playing, Busy;
    public double Duration, Position, Rate = 1;
    public GlobalSystemMediaTransportControlsSessionPlaybackControls Controls;
    public Track Track;
    public string Error = "";
    static string Clean(string s) => new((s ?? "").Where(c => !char.IsControl(c)).Take(350).ToArray());
    public static double Clock(double pos, double age, double rate, bool play, double end) => Math.Clamp(pos + (play ? Math.Max(0, age) * rate : 0), 0, end);
    double start;
    Session lastSource;
    double lastPosition, lastEnd;
    long pinnedSince;
    bool extrapolating;
    double ReadClock(Session source, double end, double raw, double age)
    {
        long ticks = Environment.TickCount64;
        bool unusable = Playing && (age < 0 || age > end - start);
        if (!unusable || !extrapolating || lastSource != source || lastPosition != raw || lastEnd != end)
            pinnedSince = ticks;
        lastSource = source; lastPosition = raw; lastEnd = end; extrapolating = unusable;
        return Timeline(start, end, raw, unusable ? (ticks - pinnedSince) / 1000d : age, Rate, Playing);
    }
    public int DecodeSize = 1920;
    int decoded;
    long lastCheck;
    string imageHash;
    BitmapSource lastArt;
    async Task<BitmapSource> Decode(IRandomAccessStreamReference r)
    {
        if (r == null) return null;
        using var stream = await r.OpenReadAsync();
        if (stream.Size is 0 or > 12582912) return null;
        using var rd = new DataReader(stream); uint n = await rd.LoadAsync((uint)stream.Size);
        var bytes = new byte[n]; rd.ReadBytes(bytes);
        var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        if (hash == imageHash && decoded == DecodeSize) return lastArt;
        int size = DecodeSize;
        var image = await Task.Run<BitmapSource>(() =>
        {
            using var data = new MemoryStream(bytes);
            var frame = BitmapFrame.Create(data, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            if (frame.PixelWidth < 1 || frame.PixelHeight < 1 || (long)frame.PixelWidth * frame.PixelHeight > 32000000 || frame.PixelHeight > 4 * frame.PixelWidth) return null;
            data.Position = 0;
            var b = new BitmapImage(); b.BeginInit(); b.StreamSource = data; b.CacheOption = BitmapCacheOption.OnLoad; int largest = Math.Max(frame.PixelWidth, frame.PixelHeight);
            if (largest > size) { if (frame.PixelWidth >= frame.PixelHeight) b.DecodePixelWidth = size; else b.DecodePixelHeight = size; }
            b.EndInit();
            b.Freeze(); return b;
        });
        imageHash = hash; decoded = size; lastArt = image;
        return image;
    }
    internal static double Timeline(double start, double end, double pos, double age, double rate, bool play)
        => Clock(pos - start, age < 0 || age > end - start ? 0 : age, rate, play, Math.Max(0, end - start));
    void Changed(Session s, MediaPropertiesChangedEventArgs e) => dirty = true;
    public async Task Poll(string preferred)
    {
        if (Busy) return; Busy = true;
        try
        {
            manager ??= await Manager.RequestAsync();
            var list = manager.GetSessions();
            Sources = list.Select(s => s.SourceAppUserModelId).Distinct().ToArray();
            var auto = manager.GetCurrentSession();
            bool Active(Session s) => s?.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            var next = list.FirstOrDefault(s => s.SourceAppUserModelId == preferred) ?? (Active(auto) ? auto : list.FirstOrDefault(Active) ?? auto ?? list.FirstOrDefault());
            if (next != current)
            {
                if (current != null) current.MediaPropertiesChanged -= Changed;
                current = next; Track = null; dirty = true;
                if (current != null) current.MediaPropertiesChanged += Changed;
            }
            Error = "";
            if (current == null) { Playing = false; Controls = null; Duration = Position = 0; return; }
            var info = current.GetPlaybackInfo(); Controls = info.Controls;
            Playing = info.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            var time = current.GetTimelineProperties();
            start = time.StartTime.TotalSeconds; Duration = Math.Max(0, time.EndTime.TotalSeconds - start);
            Rate = info.PlaybackRate is > 0 and <= 8 ? info.PlaybackRate.Value : 1;
            var age = (DateTimeOffset.UtcNow - time.LastUpdatedTime).TotalSeconds;
            Position = ReadClock(current, time.EndTime.TotalSeconds, time.Position.TotalSeconds, age);
            if (dirty || Environment.TickCount64 - lastCheck > 15000 || lastArt != null && decoded != DecodeSize)
            {
                dirty = false; lastCheck = Environment.TickCount64;
                var p = await current.TryGetMediaPropertiesAsync();
                BitmapSource art = null;
                try { art = await Decode(p.Thumbnail); } catch { }
                var fresh = new Track(Clean(p.Title), Clean(p.Artist), Clean(p.AlbumTitle), art);
                if (extrapolating && fresh.Key != Track?.Key) { pinnedSince = Environment.TickCount64; Position = Timeline(start, time.EndTime.TotalSeconds, time.Position.TotalSeconds, 0, Rate, Playing); }
                Track = fresh;
            }
        }
        catch { Track = null; Duration = Position = 0; manager = null; dirty = true; Controls = null; Playing = false; Error = "Media session unavailable"; }
        finally { Busy = false; }
    }
    public async Task Send(string action, double value = 0)
    {
        var s = current; if (s == null || Busy) return;
        try
        {
            bool ok = action switch
            {
                "prev" => await s.TrySkipPreviousAsync(),
                "next" => await s.TrySkipNextAsync(),
                "seek" => await s.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(value + start).Ticks),
                _ => Playing ? await s.TryPauseAsync() : await s.TryPlayAsync()
            };
            if (!ok) Error = "Player declined control";
        }
        catch { Error = "Control unavailable"; }
    }
}
