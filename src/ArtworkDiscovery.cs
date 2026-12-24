using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading;

record ArtworkResult(BitmapSource Art, string Status, bool Remote = false, string ReleaseId = "", bool Cacheable = false);
interface IArtworkProvider
{
    Task<ArtworkResult> Find(Track track, double seconds, int pixels, CancellationToken token);
}

// MusicBrainz provides release identities. The public Cover Art Archive supplies
// one verified front image. Never pass the developer contact through an image redirect.
sealed class ArchiveArtwork : IArtworkProvider
{
    const int Limit = 6 * 1024 * 1024;
    static readonly HttpClient MetadataClient = ProviderRules.Client(1536 * 1024, 16);
    static readonly HttpClient Images = ProviderRules.Client(Limit);
    static readonly RequestLane MusicBrainz = new(1.2);
    static readonly RequestLane Archive = new(1.2);
    readonly HttpClient metadata, images;
    readonly RequestLane searchLane, coverLane;
    readonly string contact;
    internal static string Identity => ProviderRules.Metadata("ArtworkClientContact");

    public ArchiveArtwork(HttpClient transport = null, string identity = null)
    {
        contact = identity ?? Identity;
        metadata = transport ?? MetadataClient;
        images = transport ?? Images;
        searchLane = transport == null ? MusicBrainz : new(0);
        coverLane = transport == null ? Archive : new(0);
    }

    static string Property(JsonElement row, string name) =>
        row.ValueKind == JsonValueKind.Object && row.TryGetProperty(name, out var field) && field.ValueKind == JsonValueKind.String ? field.GetString() : "";
    static double Number(JsonElement row, string name)
    {
        if (!row.TryGetProperty(name, out var value)) return 0;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var d) && double.IsFinite(d)) return d;
        return value.ValueKind == JsonValueKind.String &&
            double.TryParse(value.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out var n) && double.IsFinite(n) ? n : 0;
    }
    static string Artists(JsonElement row)
    {
        if (!row.TryGetProperty("artist-credit", out var credits) || credits.ValueKind != JsonValueKind.Array || credits.GetArrayLength() > 20) return "";
        return string.Concat(credits.EnumerateArray().Select(credit =>
        {
            string name = Property(credit, "name");
            if (name.Length == 0 && credit.TryGetProperty("artist", out var artist)) name = Property(artist, "name");
            return name + Property(credit, "joinphrase");
        }));
    }
    internal static string Release(JsonElement doc, Track track, double seconds)
    {
        if (doc.ValueKind != JsonValueKind.Object || !doc.TryGetProperty("recordings", out var songs) || songs.ValueKind != JsonValueKind.Array) return null;
        string album = ProviderRules.Canon(track.Album), title = ProviderRules.Canon(track.Title);
        if (album == "" || title == "" || !double.IsFinite(seconds) || seconds <= 0) return null;
        var candidates = new List<(Guid Id, Guid Group, double Score)>();
        foreach (var item in songs.EnumerateArray().Take(12))
        {
            if (item.ValueKind != JsonValueKind.Object || Number(item, "score") < 90 ||
                ProviderRules.Canon(Property(item, "title")) != title || !ProviderRules.Artists(track.Artist, Artists(item))) continue;
            double length = Number(item, "length") / 1000;
            double difference = Math.Abs(length - seconds);
            if (length <= 0 || difference > 2 || !item.TryGetProperty("releases", out var releases) || releases.ValueKind != JsonValueKind.Array) continue;
            foreach (var release in releases.EnumerateArray().Take(32))
            {
                if (!Guid.TryParseExact(Property(release, "id"), "D", out var id) || id == Guid.Empty ||
                    Property(release, "status") != "Official" || ProviderRules.Canon(Property(release, "title")) != album) continue;
                // Recording search usually omits release-level credits. A missing
                // credit needs BOTH the release's track listing and a session image
                // to corroborate the exact recording artist and album title.
                string credited = Artists(release);
                if (credited.Length > 0 && !ProviderRules.Artists(track.Artist, credited)) continue;
                if (!release.TryGetProperty("release-group", out var group) ||
                    !Guid.TryParseExact(Property(group, "id"), "D", out var groupId) || groupId == Guid.Empty ||
                    Property(group, "primary-type") is not ("Album" or "Single" or "EP")) continue;
                if (group.TryGetProperty("secondary-types", out var types) && types.ValueKind == JsonValueKind.Array &&
                    types.GetArrayLength() > 0) continue;
                if (Property(group, "title") is { Length: > 0 } groupName && ProviderRules.Canon(groupName) != album) continue;
                bool listed = release.TryGetProperty("media", out var media) && media.ValueKind == JsonValueKind.Array;
                bool match = listed && media.EnumerateArray().Any(m =>
                    m.TryGetProperty("track", out var tracks) && tracks.ValueKind == JsonValueKind.Array &&
                    tracks.EnumerateArray().Any(song => ProviderRules.Canon(Property(song, "title")) == title &&
                        Math.Abs(Number(song, "length") / 1000 - seconds) <= 2));
                if (listed && !match || credited.Length == 0 && (!match || track.Art == null)) continue;
                bool digital = listed && media.EnumerateArray().Any(m => Property(m, "format") == "Digital Media");
                candidates.Add((id, groupId, Number(item, "score") - difference * 3 + (digital ? 2 : 0)));
            }
        }
        // An album and single of the same name are distinct releases. No guessing.
        if (candidates.Count == 0 || candidates.Any(c => c.Group != candidates[0].Group)) return null;
        if (track.Art == null && candidates.Select(c => c.Id).Distinct().Count() != 1) return null;
        var best = candidates.Max(c => c.Score);
        if (candidates.Where(c => best - c.Score < .01).Select(c => c.Id).Distinct().Count() != 1) return null;
        return candidates.OrderByDescending(c => c.Score).ThenBy(c => c.Id).First().Id.ToString("D");
    }

    static Uri SearchUri(Track t, double seconds)
    {
        static string Quoted(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        int ms = (int)Math.Round(seconds * 1000);
        string query = $"recording:{Quoted(t.Title)} AND artist:{Quoted(t.Artist)} AND release:{Quoted(t.Album)} AND dur:[{ms - 2000} TO {ms + 2000}]";
        return new Uri("https://musicbrainz.org/ws/2/recording?fmt=json&limit=12&query=" + Uri.EscapeDataString(query));
    }
    internal static Uri ImageLocation(Uri current, Uri location, string release)
    {
        if (location == null || !Uri.TryCreate(current, location, out var next) || !next.IsDefaultPort ||
            next.UserInfo.Length > 0 || next.Fragment.Length > 0 || next.Scheme is not ("http" or "https")) return null;
        string host = next.IdnHost;
        if (!(host == "coverartarchive.org" || host == "archive.org" || host.EndsWith(".archive.org", StringComparison.OrdinalIgnoreCase))) return null;
        if (!next.AbsolutePath.Contains(release, StringComparison.OrdinalIgnoreCase)) return null;
        // Some catalogue redirects are still described as HTTP. Only make HTTPS requests.
        return next.Scheme == "https" ? next : new UriBuilder(next) { Scheme = "https", Port = -1 }.Uri;
    }
    internal static BitmapSource Decode(byte[] bytes, string mime, int maxSize)
    {
        if (bytes == null || bytes.Length is < 32 or > Limit) return null;
        bool jpeg = mime == "image/jpeg" && bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255;
        bool png = mime == "image/png" && bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        if (!jpeg && !png) return null;
        var decoded = Media.DecodeImage(bytes, maxSize > 1200 ? int.MaxValue : Math.Clamp(maxSize, 256, 1200));
        if (decoded == null || !decoded.IsFrozen || Math.Min(decoded.PixelWidth, decoded.PixelHeight) < 256 ||
            Math.Abs((double)decoded.PixelWidth / decoded.PixelHeight - 1) > .14) return null;
        return decoded;
    }

    // Compare low-frequency colour and placement to the original artwork. A high
    // text match is insufficient to swap an alternate cover or different edition.
    internal static bool Agrees(BitmapSource original, BitmapSource candidate)
    {
        if (candidate == null) return false;
        if (original == null) return true;
        if (Math.Abs((double)original.PixelWidth / original.PixelHeight - 1) > .15) return false;
        static byte[] Sample(BitmapSource art)
        {
            var small = new TransformedBitmap(art, new ScaleTransform(12d / art.PixelWidth, 12d / art.PixelHeight));
            var pixels = new FormatConvertedBitmap(small, PixelFormats.Bgra32, null, 0);
            byte[] data = new byte[12 * 12 * 4];
            pixels.CopyPixels(data, 12 * 4, 0);
            return data;
        }
        var a = Sample(original);
        var b = Sample(candidate);
        int total = 0, far = 0;
        for (int i = 0; i < a.Length; i += 4)
        {
            int delta = Math.Abs(a[i] - b[i]) + Math.Abs(a[i + 1] - b[i + 1]) + Math.Abs(a[i + 2] - b[i + 2]);
            total += delta;
            if (delta > 3 * 50) far++;
        }
        return total <= 12 * 12 * 3 * 18 && far <= 12;
    }

    // A busy mirror occasionally responds 503 with Retry-After: 1. One retry
    // within the same lookup budget is sufficient. Longer cooldowns keep the
    // original cover without polling an unavailable service.
    async Task<HttpResponseMessage> Get(Uri uri, bool search, CancellationToken token)
    {
        var lane = search ? searchLane : coverLane;
        for (int attempt = 0; ; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.UserAgent.ParseAdd(search ? $"{ProviderRules.Application} ({contact})" : ProviderRules.Application);
            HttpResponseMessage reply;
            try { reply = await lane.Send(search ? metadata : images, request, token).ConfigureAwait(false); }
            catch (Exception e) when (!token.IsCancellationRequested)
            {
                Diagnostic.Event((search ? "musicbrainz." : "archive.") + (e is HttpRequestException h ? h.HttpRequestError.ToString() : "connection"), e.InnerException ?? e); throw;
            }
            if (attempt > 0 || (int)reply.StatusCode is not (429 or 503) || lane.Remaining > TimeSpan.FromSeconds(4))
                return reply;
            reply.Dispose();
            await Task.Delay(TimeSpan.FromMilliseconds(Math.Max(1200, lane.Remaining.TotalMilliseconds) + Random.Shared.Next(150, 420)), token).ConfigureAwait(false);
        }
    }

    public async Task<ArtworkResult> Find(Track t, double seconds, int pixels, CancellationToken token)
    {
        ArtworkResult Local(string status) => new(t.Art, status);
        if (!ProviderRules.Identified(contact)) return Local("Artwork provider awaiting developer contact");
        if (ProviderRules.Canon(t.Album) == "" || ProviderRules.Canon(t.Title) == "" ||
            ProviderRules.Canon(t.Artist) == "" || !double.IsFinite(seconds) || seconds is < 2 or > 3600)
            return Local("Artwork needs title, artist, album and duration");
        int width = Math.Max(t.Art?.PixelWidth ?? 0, t.Art?.PixelHeight ?? 0);
        if (width >= pixels) return Local("Windows artwork · original resolution");

        using var reply = await Get(SearchUri(t, seconds), true, token).ConfigureAwait(false);
        if ((int)reply.StatusCode is 429 or 503) return Local("Artwork service busy · keeping original");
        if (!reply.IsSuccessStatusCode || reply.Content.Headers.ContentType?.MediaType != "application/json")
            return Local("MusicBrainz unavailable · keeping original");
        using var doc = JsonDocument.Parse(await reply.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false));
        string release = Release(doc.RootElement, t, seconds);
        if (release == null) return Local("No unique release · keeping original");
        bool cacheable = ProviderRules.MayCache(reply);
        var uri = new Uri($"https://coverartarchive.org/release/{release}/front");
        for (int hop = 0; hop <= 4; hop++)
        {
            token.ThrowIfCancellationRequested();
            using var response = await Get(uri, false, token).ConfigureAwait(false);
            cacheable &= ProviderRules.MayCache(response);
            if ((int)response.StatusCode is 301 or 302 or 303 or 307 or 308)
            {
                uri = ImageLocation(uri, response.Headers.Location, release);
                if (uri == null) break;
                continue;
            }
            if ((int)response.StatusCode is 429 or 503) return Local("Artwork service busy · keeping original");
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > Limit) break;
            byte[] data = await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
            string mime = response.Content.Headers.ContentType?.MediaType;
            var verified = await Task.Run(() =>
            {
                var art = Decode(data, mime, int.MaxValue);
                token.ThrowIfCancellationRequested();
                if (art == null || Math.Min(art.PixelWidth, art.PixelHeight) <= width || !Agrees(t.Art, art)) return null;
                return art;
            }, token).ConfigureAwait(false);
            if (verified == null) return Local("Cover unverified or smaller · keeping original");
            return new(verified, $"Cover Art Archive · {verified.PixelWidth} × {verified.PixelHeight}", true, release, cacheable);
        }
        return Local("No verified front cover · keeping original");
    }
}

// UI-thread coordinator. No encoded images, queries, release history or links
// are written to disk. A request identity is tied to the session thumbnail.
sealed class ArtworkDiscovery(IArtworkProvider service = null)
{
    readonly IArtworkProvider provider = service ?? new ArchiveArtwork();
    readonly HashSet<string> originals = new();
    sealed record Entry(string Key, double Duration, int Size, DateTimeOffset Until, ArtworkResult Result);
    readonly List<Entry> recent = new(4);
    string identity;
    double anchor;
    BitmapSource thumbnail;
    CancellationTokenSource pending;

    public void Stop()
    {
        var old = pending;
        pending = null;
        identity = null;
        thumbnail = null;
        old?.Cancel();
        old?.Dispose();
    }
    public void Clear()
    {
        Stop();
        recent.Clear();
        originals.Clear();
    }
    public void UseOriginal(Track track, Action<ArtworkResult> set)
    {
        if (track == null) return;
        Stop();
        if (originals.Count >= 64) originals.Remove(originals.First());
        originals.Add(track.Key);
        recent.RemoveAll(x => x.Key == track.Key);
        set(new(track.Art, "Windows artwork · original selected"));
    }

    public async Task Request(Track track, double duration, int pixels, bool online, Action<ArtworkResult> set, bool force = false, string source = "")
    {
        string key = track?.Key;
        int size = Math.Clamp(pixels, 256, 3840);
        if (!double.IsFinite(duration)) duration = 0;
        string request = key + "|" + online + "|" + source + "|" + size;
        if (!force && identity == request && ReferenceEquals(thumbnail, track?.Art) && ProviderRules.SameLength(anchor, duration)) return;
        Stop();
        identity = request;
        anchor = duration;
        thumbnail = track?.Art;
        if (!online) recent.Clear();
        if (force && online && key != null) originals.Remove(key);
        if (track == null || !online || originals.Contains(key))
        {
            set(new(thumbnail, thumbnail == null ? "No session artwork" : "Windows artwork"));
            return;
        }
        recent.RemoveAll(e => e.Until <= DateTimeOffset.UtcNow);
        var cached = recent.Find(e => e.Key == key && e.Size == size && ProviderRules.SameLength(e.Duration, duration));
        if (!force && cached != null && ArchiveArtwork.Agrees(thumbnail, cached.Result.Art))
        {
            set(cached.Result);
            return;
        }
        pending = new();
        var token = pending.Token;
        set(new(thumbnail, "Checking cover…"));
        ArtworkResult answer;
        try
        {
            await Task.Delay(360, token);
            using var cutoff = CancellationTokenSource.CreateLinkedTokenSource(token);
            cutoff.CancelAfter(TimeSpan.FromSeconds(20));
            answer = await provider.Find(track, duration, size, cutoff.Token);
            cutoff.Token.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { return; }
        catch (Exception ex)
        {
            answer = new(track.Art, ex is OperationCanceledException ? "Artwork lookup timed out · keeping original" : ex is HttpRequestException
                ? "Artwork offline · keeping original" : "Artwork unavailable · keeping original");
        }
        if (token.IsCancellationRequested) return;
        if (answer.Remote && answer.Cacheable && answer.Art != null && (long)answer.Art.PixelWidth * answer.Art.PixelHeight <= 20000000)
        {
            recent.RemoveAll(e => e.Key == key);
            long Cost(BitmapSource image) => (long)image.PixelWidth * image.PixelHeight * 4;
            while (recent.Count != 0 && (recent.Count >= 4 || recent.Sum(e => Cost(e.Result.Art)) + Cost(answer.Art) > 80L * 1024 * 1024)) recent.RemoveAt(0);
            recent.Add(new(key, duration, size, DateTimeOffset.UtcNow.AddMinutes(30), answer));
        }
        set(answer);
    }
}
