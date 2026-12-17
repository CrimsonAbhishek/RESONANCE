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
    static async Task<BitmapSource> Decode(IRandomAccessStreamReference r)
    {
        if (r == null) return null;
        using var stream = await r.OpenReadAsync();
        if (stream.Size is 0 or > 12582912) return null;
        using var rd = new DataReader(stream); uint n = await rd.LoadAsync((uint)stream.Size);
        var bytes = new byte[n]; rd.ReadBytes(bytes);
        return await Task.Run<BitmapSource>(() =>
        {
            using var data = new MemoryStream(bytes);
            var frame = BitmapFrame.Create(data, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            if (frame.PixelWidth < 1 || frame.PixelHeight < 1 || (long)frame.PixelWidth * frame.PixelHeight > 32000000 || frame.PixelHeight > 4 * frame.PixelWidth) return null;
            data.Position = 0;
            var b = new BitmapImage(); b.BeginInit(); b.StreamSource = data; b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 900; b.EndInit();
            if (b.PixelHeight > 3600) return null; b.Freeze(); return b;
        });
    }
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
            Duration = Math.Max(0, time.EndTime.TotalSeconds);
            Rate = info.PlaybackRate ?? 1;
            var age = (DateTimeOffset.UtcNow - time.LastUpdatedTime).TotalSeconds;
            Position = Clock(time.Position.TotalSeconds, age > Duration ? 0 : age, Rate, Playing, Duration);
            if (dirty)
            {
                dirty = false;
                var p = await current.TryGetMediaPropertiesAsync();
                BitmapSource art = null;
                try { art = await Decode(p.Thumbnail); } catch { }
                Track = new(Clean(p.Title), Clean(p.Artist), Clean(p.AlbumTitle), art);
            }
        }
        catch { manager = null; dirty = true; Controls = null; Playing = false; Error = "Media session unavailable"; }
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
                "seek" => await s.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(value).Ticks),
                _ => Playing ? await s.TryPauseAsync() : await s.TryPlayAsync()
            };
            if (!ok) Error = "Player declined control";
        }
        catch { Error = "Control unavailable"; }
    }
}
