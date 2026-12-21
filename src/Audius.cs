using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Text.RegularExpressions;

record Listing(string Key, string ArtistId, string Title, string Artist, string Handle, string Link, int Seconds, string Cover, string Version)
{
    public Song Song() => new("", Title, Artist, Version, Seconds) { Remote = this };
}
interface IOnlineMusic
{
    Task<List<Listing>> Browse(string query, string artist, CancellationToken token);
    Task<Uri> Resolve(Listing track, CancellationToken token);
}
sealed class Audius : IOnlineMusic
{
    const string Api = "https://api.audius.co/v1/";
    static readonly HttpClient api = ProviderRules.Client(3 * 1024 * 1024, 12), images = ProviderRules.Client(5 * 1024 * 1024, 9);
    static readonly RequestLane lane = new(.4), pictures = new(.24);
    public static readonly Audius Instance = new();
    static bool Id(string s) => Regex.IsMatch(s, "^[a-zA-Z0-9]{2,24}$");
    static string Field(JsonElement e, string key) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString().Trim() : "";
    static bool Is(JsonElement e, string key, JsonValueKind value) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == value;
    public static Listing Parse(JsonElement t)
    {
        if (!Is(t, "is_available", JsonValueKind.True) || !Is(t, "is_streamable", JsonValueKind.True) ||
            !Is(t, "is_stream_gated", JsonValueKind.False) || !Is(t, "is_delete", JsonValueKind.False) ||
            !Is(t, "is_unlisted", JsonValueKind.False) || !Is(t, "is_scheduled_release", JsonValueKind.False) ||
            !Is(t, "allowed_api_keys", JsonValueKind.Null) || !Is(t, "stream_conditions", JsonValueKind.Null) ||
            !t.TryGetProperty("access", out var access) || !Is(access, "stream", JsonValueKind.True) ||
            !t.TryGetProperty("user", out var user) || !Is(t, "duration", JsonValueKind.Number) ||
            !t.GetProperty("duration").TryGetInt32(out int duration) || duration is < 1 or > 86400) return null;
        string id = Field(t, "id"), artist = Field(user, "id"), name = Field(user, "name"), handle = Field(user, "handle"),
            title = Field(t, "title"), url = Field(t, "permalink");
        if (!Id(id) || !Id(artist) || name.Length is 0 or > 180 || title.Length is 0 or > 300 ||
            !Regex.IsMatch(handle, @"^[\w.-]{1,64}$") || !url.StartsWith("/" + handle + "/", StringComparison.OrdinalIgnoreCase) ||
            url.Length > 512 || url.Contains("..") || url.Contains('\\') || (title + name + url).Any(char.IsControl)) return null;
        string version = Field(t, "cover_original_song_title") != "" ? "Cover" :
            Is(t, "remix_of", JsonValueKind.Object) && t.GetProperty("remix_of").TryGetProperty("tracks", out var refs) && refs.ValueKind == JsonValueKind.Array && refs.GetArrayLength() > 0 ? "Remix" : "Audius";
        if (Is(t, "is_ai_generated", JsonValueKind.True)) version += " · AI";
        return new(id, artist, title, name, handle, "https://audius.co" + url, duration,
            t.TryGetProperty("artwork", out var art) ? Field(art, "480x480") : "", version);
    }
    static async Task<JsonDocument> Get(string path, CancellationToken token)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, Api + path + (path.Contains('?') ? "&" : "?") + "app_name=RESONANCE");
        req.Headers.UserAgent.ParseAdd(ProviderRules.Application);
        using var response = await lane.Send(api, req, token);
        if ((int)response.StatusCode is 429 or 503) throw new InvalidDataException("Audius is busy. Retry later.");
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(token));
    }
    public async Task<List<Listing>> Browse(string query, string artist, CancellationToken token)
    {
        string path = artist != null && Id(artist) ? $"users/{artist}/tracks?limit=32" : string.IsNullOrWhiteSpace(query) ?
            "tracks/trending?limit=32" : "tracks/search?limit=32&query=" + Uri.EscapeDataString(query.Trim());
        using var doc = await Get(path, token);
        return doc.RootElement.GetProperty("data").EnumerateArray().Take(32).Select(Parse)
            .Where(t => t != null && (artist == null || artist == t.ArtistId)).DistinctBy(t => t.Key).ToList();
    }
    public async Task<Uri> Resolve(Listing track, CancellationToken token)
    {
        if (!Id(track.Key)) throw new InvalidDataException();
        using var doc = await Get("tracks/" + track.Key, token);
        var item = Parse(doc.RootElement.GetProperty("data"));
        if (item == null || item.Key != track.Key || item.ArtistId != track.ArtistId || item.Title != track.Title || item.Seconds != track.Seconds)
            throw new InvalidDataException("Track changed or unavailable");
        return new Uri(Api + "tracks/" + item.Key + "/stream?app_name=RESONANCE");
    }
    static readonly string[] nodes = [".figment.io", ".altego.net", ".theblueprint.xyz", ".audiusindex.org", ".open-audio-validator.com", ".staked.cloud", ".monophonic.digital", ".audius.co", ".audius-nodes.com"];
    public static async Task<BitmapSource> Image(Listing item, CancellationToken token)
    {
        try
        {
            if (!Uri.TryCreate(item.Cover, UriKind.Absolute, out var uri) || uri.Scheme != "https" || !uri.IsDefaultPort ||
               uri.UserInfo.Length != 0 || uri.Query.Length != 0 || !nodes.Any(n => uri.IdnHost.EndsWith(n, StringComparison.OrdinalIgnoreCase)) ||
               !Regex.IsMatch(uri.AbsolutePath, "^/content/[a-zA-Z0-9_-]{6,100}/480x480[.]jpg$")) return null;
            using var req = new HttpRequestMessage(HttpMethod.Get, uri);
            using var response = await pictures.Send(images, req, token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode || response.Content.Headers.ContentType?.MediaType != "image/jpeg") return null;
            return Media.DecodeImage(await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false), 480);
        }
        catch { return null; }
    }
}
