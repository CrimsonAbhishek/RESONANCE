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
            if (line.Length > 4096 || result.Count > 3000) throw new FormatException();
            var tags = stamps.Matches(line);
            if (tags.Count > 40) throw new FormatException();
            string body = stamps.Replace(line, "").Trim();
            var w = words.Matches(body).Select(x => (At: Time(x) - shift, Text: x.Groups[3].Value)).Where(x => x.Text.Length > 0).ToArray();
            body = words.Replace(body, "$3");
            if (string.Concat(w.Select(x => x.Text)) != body) w = [];
            if (tags.Count == 0) result.Add(new(double.NaN, body, []));
            else foreach (Match tag in tags) result.Add(new(Time(tag) - shift, body, tags.Count == 1 && w.SequenceEqual(w.OrderBy(x => x.At)) ? w : []));
        }
        if (result.All(v => double.IsNaN(v.At))) return result.ToArray();
        // Untimed annotations must never disable the timed track or acquire invented timestamps.
        return result.Where(v => !double.IsNaN(v.At)).OrderBy(v => v.At).GroupBy(v => v.At).Select(g => g.Count() == 1 ? g.First() : new Verse(g.Key, string.Join("\n", g.Select(x => x.Text).Distinct()), [])).ToArray();
    }
    public static int Index(Verse[] v, double t) => Array.FindLastIndex(v, x => x.At <= t);
    static string Name(Track t, double? seconds) => Path.Combine(Preferences.Cache, t.Key + (seconds == null ? "" : "-" + (long)Math.Round(seconds.Value)) + ".lrc");
    public static Verse[] Load(Track t, double? seconds = null)
    {
        try { var f = new FileInfo(Name(t, seconds)); if (f.Exists && f.Length <= 262144) return Parse(File.ReadAllText(f.FullName)); } catch { }
        return [];
    }
    public static void Store(Track t, string raw, double? seconds = null)
    {
        if (System.Text.Encoding.UTF8.GetByteCount(raw) > 262144 || Parse(raw).Length == 0) throw new FormatException();
        var dir = Directory.CreateDirectory(Preferences.Cache);
        var path = Name(t, seconds); var tmp = path + "." + Guid.NewGuid() + ".tmp";
        File.WriteAllText(tmp, raw); File.Move(tmp, path, true);
        foreach (var file in dir.GetFiles("*.lrc").OrderByDescending(x => x.LastWriteTimeUtc).Skip(100)) file.Delete();
    }
}
