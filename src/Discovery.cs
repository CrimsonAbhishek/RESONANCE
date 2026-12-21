using System.Net.Http;
using System.Text.Json;
using System.Threading;

record LookupResult(Verse[] Lines, string Status, string Raw = null, bool Storable = false, bool Miss = false,
    bool Cacheable = true, TimeSpan? RetryAfter = null);

interface ILyricProvider
{
    Task<LookupResult> Find(Track track, double seconds, CancellationToken token);
}

sealed class LrcLib : ILyricProvider
{
    static readonly HttpClient Client = ProviderRules.Client(2097152);
    static readonly RequestLane SharedLane = new(1.5);
    readonly RequestLane lane;
    readonly HttpClient http;
    readonly string contact;
    internal static string Identity => ProviderRules.Metadata("LyricsClientContact");
    public LrcLib(HttpClient transport = null, string identity = null)
    {
        http = transport ?? Client;
        contact = identity ?? Identity;
        lane = transport == null ? SharedLane : new(0);
    }

    internal static string Canon(string s) => ProviderRules.Canon(s);
    static string Field(JsonElement x, string name) => x.ValueKind == JsonValueKind.Object &&
        x.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : "";

    internal static int Score(JsonElement x, Track t, double seconds)
    {
        if (x.ValueKind != JsonValueKind.Object || !double.IsFinite(seconds) ||
            !x.TryGetProperty("duration", out var duration) || duration.ValueKind != JsonValueKind.Number ||
            !duration.TryGetDouble(out var d) || !double.IsFinite(d) || d <= 0 || Math.Abs(d - seconds) > 3) return -1;
        string title = Canon(t.Title);
        if (title == "" || title != Canon(Field(x, "trackName")) || !ProviderRules.Artists(t.Artist, Field(x, "artistName"))) return -1;
        var album = Canon(t.Album);
        var other = Canon(Field(x, "albumName"));
        // Reject a different known release, including remasters, live takes and deluxe versions.
        if (album.Length > 0 && other.Length > 0 && album != other) return -1;
        bool confirmed = album.Length > 0 && album == other;
        if (!confirmed && Math.Abs(d - seconds) > 1.65) return -1;
        return 80 + (confirmed ? 15 : 0) + (Field(x, "syncedLyrics").Length > 0 ? 4 : 0) - (int)Math.Round(Math.Abs(d - seconds));
    }

    internal static LookupResult Match(JsonElement root, Track track, double duration, bool cacheable)
    {
        var candidates = root.ValueKind == JsonValueKind.Array ? root.EnumerateArray().Take(20).ToArray() : new[] { root };
        var ranked = candidates.Select(x => (x, score: Score(x, track, duration))).Where(v => v.score >= 0)
            .OrderByDescending(v => v.score).ToArray();
        LookupResult Miss(string status) => new([], status, Miss: true, Cacheable: cacheable);
        if (candidates.Length == 0) return Miss("No lyrics available");
        if (ranked.Length == 0) return Miss("No reliable match for this version");
        var best = ranked[0];
        if (ranked.Skip(1).Any(v => Canon(Field(v.x, "albumName")) != Canon(Field(best.x, "albumName")) &&
                (Canon(track.Album).Length == 0 || v.score == best.score) ||
                v.score == best.score && (Field(v.x, "syncedLyrics") != Field(best.x, "syncedLyrics") ||
                                         Field(v.x, "plainLyrics") != Field(best.x, "plainLyrics"))))
            return Miss("Multiple versions found · import matching lyrics");
        if (best.x.TryGetProperty("instrumental", out var inst) && inst.ValueKind == JsonValueKind.True)
            return Miss("Instrumental recording");
        var raw = Field(best.x, "syncedLyrics");
        if (string.IsNullOrWhiteSpace(raw)) raw = Field(best.x, "plainLyrics");
        var lines = Lyrics.Parse(raw);
        return lines.Any(v => !string.IsNullOrWhiteSpace(v.Text))
            ? new(lines, "LRCLIB", cacheable ? raw : null, cacheable, Cacheable: cacheable)
            : Miss("No lyrics available");
    }

    public async Task<LookupResult> Find(Track t, double seconds, CancellationToken token)
    {
        if (!ProviderRules.Identified(contact)) return new([], "Provider not configured in this build");
        if (Canon(t.Title) == "" || Canon(t.Artist) == "" || !double.IsFinite(seconds) || seconds is < 1 or > 3600)
            return new([], "Waiting for artist, title and duration");
        string query = "track_name=" + Uri.EscapeDataString(t.Title) + "&artist_name=" + Uri.EscapeDataString(t.Artist);
        string album = !string.IsNullOrWhiteSpace(t.Album) ? "&album_name=" + Uri.EscapeDataString(t.Album) : "";
        string[] paths = album.Length > 0
            ? ["get?" + query + album + "&duration=" + (int)Math.Round(seconds), "search?" + query]
            : ["search?" + query];
        LookupResult last = new([], "No lyrics available", Miss: true);
        foreach (string path in paths)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "https://lrclib.net/api/" + path);
            req.Headers.UserAgent.ParseAdd($"{ProviderRules.Application} ({contact})");
            using var res = await lane.Send(http, req, token).ConfigureAwait(false);
            if ((int)res.StatusCode is 429 or 503)
                return new([], "LRCLIB is rate limiting requests · retry later", RetryAfter: lane.Remaining);
            bool canSave = ProviderRules.MayCache(res);
            if ((int)res.StatusCode == 404)
            {
                last = last with { Cacheable = last.Cacheable && canSave };
                continue;
            }
            if ((int)res.StatusCode is 401 or 403) return new([], "Provider access restricted");
            res.EnsureSuccessStatusCode();
            if (res.Content.Headers.ContentType?.MediaType != "application/json")
                return new([], "Unexpected response from LRCLIB", RetryAfter: TimeSpan.FromMinutes(2));
            using var doc = JsonDocument.Parse(await res.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false));
            token.ThrowIfCancellationRequested();
            last = Match(doc.RootElement, t, seconds, canSave);
            if (last.Lines.Length > 0 || last.Status == "Instrumental recording") return last;
        }
        return last;
    }
}

// Entered and resumed on the dispatcher. Each transition cancels the previous
// generation. Matching track names alone cannot resurrect an old completion.
sealed class Discovery(ILyricProvider provider, TimeProvider time = null)
{
    readonly TimeProvider clock = time ?? TimeProvider.System;
    CancellationTokenSource pending;
    string identity;
    double anchor;
    int failures;
    DateTimeOffset recheck;
    sealed record Entry(string Key, double Seconds, DateTimeOffset Expiry, LookupResult Result);
    readonly List<Entry> memory = new(32);

    public void Stop()
    {
        var previous = pending;
        pending = null;
        identity = null;
        failures = 0;
        previous?.Cancel();
        previous?.Dispose();
    }
    public void Clear() { Stop(); memory.Clear(); }

    public async Task Request(Track t, double duration, bool online, Action<LookupResult> set, bool retry = false, string source = "")
    {
        if (!double.IsFinite(duration) || duration < 0) duration = 0;
        var key = t?.Key;
        string request = key + "|" + online + "|" + source + "|" + (t?.EmbeddedLyrics != null) + "|" + t?.Revision;
        var now = clock.GetUtcNow();
        bool same = identity == request && ProviderRules.SameLength(anchor, duration);
        if (!retry && same && now < recheck) return;
        int previousErrors = same && !retry ? failures : 0;
        Stop();
        identity = request;
        anchor = duration;
        recheck = DateTimeOffset.MaxValue;
        failures = previousErrors;
        pending = new();
        var token = pending.Token;
        if (t == null) { set(new([], "Waiting for music")); return; }
        var imported = Lyrics.LoadImport(t, duration);
        if (imported.Length > 0) { set(new(imported, "Local lyrics")); return; }
        if (t.LocalPath != null)
        {
            var local = await Task.Run(() =>
            {
                try
                {
                    string path = Path.ChangeExtension(t.LocalPath, ".lrc");
                    if (File.Exists(path) && new FileInfo(path).Length <= 262144)
                    {
                        var lines = Lyrics.Parse(File.ReadAllText(path));
                        if (lines.Length > 0) return new LookupResult(lines, "LRC · beside file");
                    }
                }
                catch { }
                if (!string.IsNullOrWhiteSpace(t.EmbeddedLyrics))
                {
                    try { var words = Lyrics.Parse(t.EmbeddedLyrics); if (words.Length > 0) return new LookupResult(words, "Embedded lyrics"); } catch { }
                }
                return null;
            });
            if (token.IsCancellationRequested) return;
            if (local != null) { set(local); return; }
        }
        var saved = Lyrics.Load(t, duration);
        if (saved.Length > 0) { set(new(saved, "LRCLIB · offline")); return; }
        bool Matches(Entry e) => e.Key == key && ProviderRules.SameLength(e.Seconds, duration);
        memory.RemoveAll(e => e.Expiry <= now || retry && Matches(e));
        var cached = memory.FirstOrDefault(Matches);
        if (cached != null && (!cached.Result.Miss || online))
        {
            if (cached.Result.Miss) recheck = cached.Expiry;
            set(cached.Result);
            return;
        }
        if (!online) { set(new([], "Offline · no local lyrics")); return; }
        if (duration <= 0) { set(new([], "Waiting for the track duration")); return; }
        set(new([], "Searching LRCLIB…"));
        LookupResult answer;
        try
        {
            await Task.Delay(320, token);
            answer = await provider.Find(t, duration, token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { return; }
        catch (Exception ex)
        {
            string problem = ex is HttpRequestException or TaskCanceledException
                ? "Offline · check your connection" : "Lyrics could not be read";
            answer = new([], problem, RetryAfter: TimeSpan.FromSeconds(30));
        }
        if (token.IsCancellationRequested) return;
        now = clock.GetUtcNow();
        if (answer.RetryAfter is TimeSpan wait)
        {
            // At most two automatic recovery attempts. Manual requests still honor the service lane.
            if (++failures <= 2)
            {
                double delay = Math.Max(failures == 1 ? 30 : 120, wait.TotalSeconds);
                if (delay < (DateTimeOffset.MaxValue - now).TotalSeconds - 1) recheck = now.AddSeconds(delay);
            }
        }
        else if (answer.Cacheable && (answer.Miss || answer.Storable))
        {
            var expiry = now.AddMinutes(answer.Miss ? 10 : 60);
            if (answer.Miss) recheck = expiry;
            memory.RemoveAll(Matches);
            if (memory.Count >= 32) memory.RemoveAt(0);
            memory.Add(new(key, duration, expiry, answer));
        }
        set(answer);
    }
}
