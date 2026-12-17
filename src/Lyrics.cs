using System.Text.RegularExpressions;
using System.Net.Http;
using System.Text.Json;
using System.Globalization;

record Verse(double At, string Text, (double At, string Text)[] Words);
class Lyrics
{
    static Regex stamps = new(@"\[(\d{1,3}):([0-5]\d(?:\.\d{1,3})?)\]", RegexOptions.NonBacktracking);
    static Regex words = new(@"<(\d{1,3}):([0-5]\d(?:\.\d{1,3})?)>([^<]*)", RegexOptions.NonBacktracking);
    static double Time(Match m) => int.Parse(m.Groups[1].Value) * 60 + double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
    public static Verse[] Parse(string raw)
    {
        if (raw.Length > 262144 || raw.Contains('\0')) throw new FormatException();
        var result = new List<Verse>();
        var off = Regex.Match(raw, @"(?i)\[offset:([+-]?\d{1,6})\]");
        double shift = off.Success ? int.Parse(off.Groups[1].Value) / 1000d : 0;
        foreach (var l in raw.Split('\n'))
        {
            var line = l.Trim(); if (line.Length == 0 || Regex.IsMatch(line, @"^\[[a-zA-Z]+:")) continue;
            if (line.Length > 1024 || result.Count > 3000) throw new FormatException();
            var tags = stamps.Matches(line);
            string body = stamps.Replace(line, "").Trim();
            var w = words.Matches(body).Select(x => (At: Time(x) - shift, Text: x.Groups[3].Value)).Where(x => x.Text.Length > 0).ToArray();
            body = words.Replace(body, "$3");
            if (tags.Count == 0) result.Add(new(double.NaN, body, []));
            else foreach (Match tag in tags) result.Add(new(Time(tag) - shift, body, tags.Count == 1 && w.SequenceEqual(w.OrderBy(x => x.At)) ? w : []));
        }
        return result.OrderBy(v => v.At).ToArray();
    }
    public static int Index(Verse[] v, double t) => Array.FindLastIndex(v, x => x.At <= t);
    internal static HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(7), MaxResponseContentBufferSize = 524288 };
    static DateTime next;
    static bool busy;
    public static async Task<string> Fetch(Track t, double duration, string contact)
    {
        if (!Uri.TryCreate(contact, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.UserInfo != "" || contact.Any(c => c is '(' or ')' || char.IsWhiteSpace(c))) throw new InvalidOperationException("Set a project URL in Lyrics settings first");
        if (busy || DateTime.UtcNow < next) throw new InvalidOperationException("Please wait before trying again");
        busy = true; next = DateTime.UtcNow.AddSeconds(5);
        try
        {
            string Q(string s) => Uri.EscapeDataString(s);
            using var req = new HttpRequestMessage(HttpMethod.Get, $"https://lrclib.net/api/get?track_name={Q(t.Title)}&artist_name={Q(t.Artist)}&album_name={Q(t.Album)}&duration={(int)Math.Round(duration)}");
            req.Headers.UserAgent.ParseAdd($"RESONANCE/0.9 ({uri.AbsoluteUri})");
            using var res = await Client.SendAsync(req);
            if ((int)res.StatusCode == 429) next = res.Headers.RetryAfter?.Date?.UtcDateTime ?? DateTime.UtcNow + (res.Headers.RetryAfter?.Delta ?? TimeSpan.FromMinutes(1));
            res.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await res.Content.ReadAsByteArrayAsync());
            return json.RootElement.GetProperty("syncedLyrics").GetString() ?? json.RootElement.GetProperty("plainLyrics").GetString() ?? "";
        }
        finally { busy = false; }
    }
    static string Name(Track t) => Path.Combine(Preferences.Cache, t.Key + ".lrc");
    public static Verse[] Load(Track t)
    {
        try { var f = new FileInfo(Name(t)); if (f.Exists && f.Length <= 262144) return Parse(File.ReadAllText(f.FullName)); } catch { }
        return [];
    }
    public static void Store(Track t, string raw)
    {
        if (System.Text.Encoding.UTF8.GetByteCount(raw) > 262144 || Parse(raw).Length == 0) throw new FormatException();
        var dir = Directory.CreateDirectory(Preferences.Cache);
        File.WriteAllText(Name(t), raw);
        foreach (var file in dir.GetFiles("*.lrc").OrderByDescending(x => x.LastWriteTimeUtc).Skip(100)) file.Delete();
    }
}
