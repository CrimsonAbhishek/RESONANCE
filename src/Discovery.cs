using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Reflection;

record LookupResult(Verse[] Lines, string Status, string Raw = null, bool Storable = false, bool Miss = false);
interface ILyricProvider
{
    Task<LookupResult> Find(Track track, double seconds, CancellationToken token);
}
sealed class LrcLib : ILyricProvider
{
    static readonly HttpClient client = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
        Timeout = TimeSpan.FromSeconds(9),
        MaxResponseContentBufferSize = 2097152
    };
    readonly HttpClient http;
    readonly string contact;
    static readonly SemaphoreSlim gate = new(1);
    static DateTime next;
    internal static string Identity => typeof(LrcLib).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "LyricsClientContact")?.Value ?? "";
    public LrcLib(HttpClient transport = null, string identity = null) { http = transport ?? client; contact = identity ?? Identity; }
    internal static string Canon(string s) => Regex.Replace((s ?? "").Normalize(NormalizationForm.FormKC).ToLowerInvariant(), @"[^\p{L}\p{N}\p{M}]", "");
    static string Field(JsonElement x, string name) => x.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";
    internal static int Score(JsonElement x, Track t, double seconds)
    {
        if (!x.TryGetProperty("duration", out var duration) || !duration.TryGetDouble(out var d) || Math.Abs(d - seconds) > 3) return -1;
        if (Canon(t.Title) != Canon(Field(x, "trackName")) || Canon(t.Artist) != Canon(Field(x, "artistName"))) return -1;
        bool album = t.Album.Length > 0 && Canon(t.Album) == Canon(Field(x, "albumName"));
        if (!album && Math.Abs(d - seconds) > 1.65) return -1;
        return 80 + (album ? 15 : 0) + (Field(x, "syncedLyrics").Length > 0 ? 4 : 0) - (int)Math.Round(Math.Abs(d - seconds));
    }
    static LookupResult Match(JsonElement root, Track track, double duration, bool cacheable)
    {
        var candidates = root.ValueKind == JsonValueKind.Array ? root.EnumerateArray().Take(20).ToArray() : new[] { root };
        var best = candidates.Select(x => (x, score: Score(x, track, duration))).OrderByDescending(v => v.score).FirstOrDefault();
        if (candidates.Length == 0) return new([], "No lyrics available", Miss: true);
        if (best.score < 0) return new([], "No reliable match for this version", Miss: true);
        if (best.x.TryGetProperty("instrumental", out var inst) && inst.ValueKind == JsonValueKind.True) return new([], "Instrumental recording", Miss: true);
        var raw = Field(best.x, "syncedLyrics"); if (string.IsNullOrWhiteSpace(raw)) raw = Field(best.x, "plainLyrics");
        var lines = Lyrics.Parse(raw);
        return lines.Length > 0 ? new(lines, "LRCLIB", raw, cacheable) : new([], "No lyrics available", Miss: true);
    }
    public async Task<LookupResult> Find(Track t, double seconds, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(contact) || contact.Any(c => char.IsControl(c) || c == '(' || c == ')')) return new([], "Provider not configured in this build");
        if (Canon(t.Title) == "" || Canon(t.Artist) == "" || seconds is < 1 or > 3600) return new([], "Waiting for artist, title and duration");
        string query = "track_name=" + Uri.EscapeDataString(t.Title) + "&artist_name=" + Uri.EscapeDataString(t.Artist);
        string album = t.Album.Length > 0 ? "&album_name=" + Uri.EscapeDataString(t.Album) : "";
        LookupResult last = new([], "No lyrics available", Miss: true);
        foreach (string path in new[] { "get?" + query + album + "&duration=" + (int)Math.Round(seconds), "search?" + query })
        {
            await gate.WaitAsync(token);
            try
            {
                var wait = next - DateTime.UtcNow;
                if (wait > TimeSpan.FromSeconds(4)) return new([], "LRCLIB is rate limiting requests · retry later");
                if (wait > TimeSpan.Zero) await Task.Delay(wait, token);
                using var req = new HttpRequestMessage(HttpMethod.Get, "https://lrclib.net/api/" + path);
                var version = typeof(LrcLib).Assembly.GetName().Version.ToString(3);
                req.Headers.UserAgent.ParseAdd($"RESONANCE/{version} ({contact})");
                using var res = await http.SendAsync(req, token);
                if ((int)res.StatusCode == 429)
                {
                    var retry = res.Headers.RetryAfter;
                    next = retry?.Date?.UtcDateTime ?? DateTime.UtcNow + (retry?.Delta ?? TimeSpan.FromMinutes(1));
                    return new([], "LRCLIB is rate limiting requests · retry later");
                }
                if ((int)res.StatusCode == 404) continue;
                if ((int)res.StatusCode is 401 or 403) return new([], "Provider access restricted");
                res.EnsureSuccessStatusCode();
                if (res.Content.Headers.ContentType?.MediaType != "application/json") return new([], "Unexpected response from LRCLIB");
                using var doc = JsonDocument.Parse(await res.Content.ReadAsByteArrayAsync(token));
                var cc = res.Headers.CacheControl;
                last = Match(doc.RootElement, t, seconds, cc?.NoStore != true && cc?.NoCache != true && cc?.MustRevalidate != true && cc?.MaxAge == null && res.Content.Headers.Expires == null);
                if (last.Lines.Length > 0 || last.Status == "Instrumental recording") return last;
            }
            finally
            {
                var floor = DateTime.UtcNow.AddSeconds(1.5); if (next < floor) next = floor;
                gate.Release();
            }
        }
        return last;
    }
}
// Called on the UI dispatcher. Only the latest request may deliver a result.
sealed class Discovery(ILyricProvider provider)
{
    CancellationTokenSource pending;
    string identity;
    readonly Dictionary<string, (DateTime expiry, LookupResult result)> memory = new();
    public void Stop() { pending?.Cancel(); pending?.Dispose(); pending = null; identity = null; }
    public void Clear() { Stop(); memory.Clear(); }
    public async Task Request(Track t, double duration, bool online, Action<LookupResult> set, bool retry = false)
    {
        string key = t?.Key + "-" + Math.Round(duration);
        string request = key + online;
        if (!retry && identity == request) return;
        Stop(); identity = request; pending = new(); var token = pending.Token;
        if (t == null) { set(new([], "Waiting for music")); return; }
        var local = Lyrics.Load(t);
        if (local.Length > 0) { set(new(local, "Local lyrics")); return; }
        var saved = Lyrics.Load(t, duration);
        if (saved.Length > 0) { set(new(saved, "LRCLIB · offline")); return; }
        if (!retry && memory.TryGetValue(key, out var cached) && cached.expiry > DateTime.UtcNow && (!cached.result.Miss || online)) { set(cached.result); return; }
        if (!online) { set(new([], "Offline · no local lyrics")); return; }
        if (duration <= 0) { set(new([], "Waiting for the track duration")); return; }
        set(new([], "Searching LRCLIB…"));
        try
        {
            await Task.Delay(320, token);
            var answer = await provider.Find(t, duration, token);
            if (token.IsCancellationRequested) return;
            if (answer.Miss || answer.Storable)
            {
                if (memory.Count >= 32) memory.Remove(memory.Keys.First());
                memory[key] = (DateTime.UtcNow.AddMinutes(answer.Miss ? 10 : 60), answer);
            }
            set(answer);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested) set(new([], ex is HttpRequestException or TaskCanceledException ? "Offline · check your connection" : "Lyrics could not be read"));
        }
    }
}
