using System.Text.RegularExpressions;

// Session identity and cache keys keep the unmodified Windows metadata.
static class BrowserSong
{
    const RegexOptions Flags = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;
    static readonly Regex Browser = new(@"chrome|firefox|msedge|microsoft\.edge|308046B0AF4A39CB|microsoftedge|brave|opera|vivaldi|youtube|chromium|browser", Flags);
    static readonly Regex Decoration = new(@"(?:\s*[\[(|]\s*|\s+-\s+)(?:(?:official\s+)?(?:(?:music|lyric|lyrics)\s+)?(?:video|audio|visuali[sz]er)|official lyrics|lyrics?|HD|4K|1080p|HQ|YouTube(?: Music)?)\s*[\])]?\s*$",Flags);
    static readonly Regex Speech = new(@"\b(?:podcast|trailer|tutorial|reaction|review|interview|episode|lecture|news|explained|vlog|gameplay|how to|unboxing|highlights|documentary|shorts|lesson|analysis|explainer|walkthrough)\b|https?://",Flags);
    static readonly Regex Topic = new(@"\s*[-–—]\s*Topic$|VEVO$",Flags);
    static readonly Regex Split = new(@"\s+[-–—]\s+",Flags);
    // A year is version information. Normalize its spelling, never drop it
    // or let an unqualified studio result stand in for a remaster.
    static readonly Regex Remaster = new(@"\s*(?:[-–—(]|\[)\s*(?:(\d{4})\s+)?remaster(?:ed)?(?:\s+(\d{4}))?[\])]?$",Flags);
    public static string VersionKey(string title) => Remaster.Replace(title,m=>" Remaster "+m.Groups[1].Value+m.Groups[2].Value);
    public static bool IsBrowser(string source) => Browser.IsMatch(source ?? "");
    public static Track Identify(Track t, string source, bool explicitLyrics = false)
    {
        if (t == null || t.Stream != null) return null;
        if (t.LocalPath != null || !IsBrowser(source)) return t;
        string title = t.Title.Trim(), artist = Topic.Replace(t.Artist.Trim(), "").Trim();
        if (title.Length is 0 or > 260 || artist.Length > 160 || Speech.IsMatch(title)) return null;
        // Label uploads often put the performer between "(Video)" and the first credit separator.
        var credit=Regex.Match(title,@"^(.+?)\s+\((?:Official )?(?:Music )?Video\)\s+([^|]+?)\s*\|",Flags);
        if(credit.Success && credit.Groups[2].Value.Trim().Length>0)
            return t with {Title=credit.Groups[1].Value.Trim(),Artist=credit.Groups[2].Value.Trim(),Album="",Video=true};
        bool music = explicitLyrics || Topic.IsMatch(t.Artist) || Regex.IsMatch(source, @"(?i)youtube[ ._-]*music") ||
            Regex.IsMatch(title, @"(?i)\b(official (music |lyric )?(video|audio)|lyrics?|music video|visualizer|YouTube Music)\b") ||
            (!string.IsNullOrWhiteSpace(t.Album) && !t.Album.Contains("YouTube",StringComparison.OrdinalIgnoreCase));
        string old;
        do { old = title; title = Decoration.Replace(old,"").Trim(); } while (old != title);
        var fields = Split.Split(title);
        if (fields.Length>1 && !music && !string.IsNullOrWhiteSpace(artist) &&
            LrcLib.Canon(artist)==LrcLib.Canon(fields[0])) music=true;
        if (fields.Length >= 2 && music)
        {
            // Keep live, remaster and remix labels for version checks.
            if (!Regex.IsMatch(fields[1], @"(?i)^(live|remaster|acoustic|remix|version|unplugged|sped up|slowed)\b"))
            {
                artist = fields[0].Trim();
                title = title[Split.Match(title).Index..].TrimStart(' ', '-', '–', '—');
                music = true;
            }
        }
        if (!music || title.Length == 0 || artist.Length == 0 || artist.Equals("YouTube",StringComparison.OrdinalIgnoreCase)) return null;
        string album = t.Album.StartsWith("YouTube",StringComparison.OrdinalIgnoreCase) ? "" : t.Album;
        return t with {Title=title, Artist=artist, Album=album, Video=true};
    }
}
