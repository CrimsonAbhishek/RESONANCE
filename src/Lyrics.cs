using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

record Verse(double At, string Text, (double At, string Text)[] Words)
{
    public bool Caption { get; init; }
}

static class Lyrics
{
    const int MaxBytes = 256 * 1024;
    static readonly UTF8Encoding Utf8 = new(false, true);
    const string Timestamp = @"([0-9]{1,3}):([0-5][0-9](?:\.[0-9]{1,3})?)";
    static readonly Regex Stamps = new(@"\[" + Timestamp + @"\]", RegexOptions.NonBacktracking);
    static readonly Regex WordTags = new("<" + Timestamp + ">", RegexOptions.NonBacktracking);
    static readonly Regex Offset = new(@"\[offset:\s*([+-]?[0-9]{1,6})\s*\]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    static double Time(Match m) => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) * 60 + double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);

    // Keep every original character between markers. Only an entirely timestamped
    // run, including any attached punctuation, may drive word highlighting.
    static (double At, string Text)[] Words(string tagged, double shift, double start, out string body)
    {
        body = WordTags.Replace(tagged, "").Trim();
        var marks = WordTags.Matches(tagged);
        if (marks.Count is 0 or > 256 || !double.IsFinite(start)) return [];
        string prefix = tagged[..marks[0].Index];
        if (prefix.EnumerateRunes().Any(r => !Rune.IsWhiteSpace(r) && !Rune.IsPunctuation(r))) return [];
        var pieces = new List<(double At, string Text)>();
        double previous = start;
        for (int i = 0; i < marks.Count; ++i)
        {
            var mark = marks[i];
            double at = Time(mark) - shift;
            if (at < previous) return [];
            previous = at;
            int end = i + 1 < marks.Count ? marks[i + 1].Index : tagged.Length;
            string span = tagged[(mark.Index + mark.Length)..end];
            if (i == 0) span = prefix + span;
            if (string.IsNullOrWhiteSpace(span) || span.EnumerateRunes().All(r => Rune.IsPunctuation(r) || Rune.IsWhiteSpace(r)))
            {
                if (pieces.Count > 0) pieces[^1] = (pieces[^1].At, pieces[^1].Text + span);
                else if (span.Length > 0) return [];
                continue;
            }
            if (pieces.Count > 0 && pieces[^1].At == at)
                pieces[^1] = (at, pieces[^1].Text + span);
            else pieces.Add((at, span));
        }
        if (pieces.Count == 0) return [];
        pieces[0] = (pieces[0].At, pieces[0].Text.TrimStart());
        pieces[^1] = (pieces[^1].At, pieces[^1].Text.TrimEnd());
        if (string.Concat(pieces.Select(x => x.Text)) != body) return [];
        var boundaries = StringInfo.ParseCombiningCharacters(body);
        int index = 0;
        foreach (var item in pieces)
        {
            if (Array.BinarySearch(boundaries, index) < 0) return [];
            index += item.Text.Length;
        }
        return pieces.ToArray();
    }

    public static Verse[] Parse(string raw)
    {
        if (raw == null || raw.Length > MaxBytes || raw.Contains('\0') || Utf8.GetByteCount(raw) > MaxBytes) throw new FormatException();
        var result = new List<Verse>();
        var off = Offset.Match(raw);
        double shift = off.Success ? int.Parse(off.Groups[1].Value, CultureInfo.InvariantCulture) / 1000d : 0;
        int expanded = 0;
        using var reader = new StringReader(raw.TrimStart('\uFEFF'));
        while (reader.ReadLine() is string input)
        {
            if (input.Length > 4096) throw new FormatException();
            string line = Offset.Replace(input, "").Trim();
            if (line.Length == 0 || Regex.IsMatch(line, @"^\[[a-zA-Z]+:")) continue;
            var tags = Stamps.Matches(line);
            if (tags.Count > 40 || result.Count + Math.Max(1, tags.Count) > 3000) throw new FormatException();
            string tagged = Stamps.Replace(line, "").Trim();
            double start = tags.Count == 1 ? Time(tags[0]) - shift : double.NaN;
            var words = Words(tagged, shift, start, out var body);
            expanded += body.Length * Math.Max(1, tags.Count);
            if (expanded > 1048576) throw new FormatException();
            if (tags.Count == 0) result.Add(new(double.NaN, body, []));
            else foreach (Match tag in tags) result.Add(new(Time(tag) - shift, body, words));
        }
        if (result.All(v => double.IsNaN(v.At))) return result.ToArray();
        var lines = result.Where(v => !double.IsNaN(v.At)).OrderBy(v => v.At).GroupBy(v => v.At).Select(group =>
        {
            if (group.Count() == 1) return group.First();
            var text = string.Join("\n", group.Select(v => v.Text).Where(x => x.Length > 0).Distinct());
            if (text.Length > 4096) throw new FormatException();
            return new Verse(group.Key, text, []);
        }).ToArray();
        // Simultaneous translations retain source order. Blank cues remain timed rests.
        for (int i = 0; i + 1 < lines.Length; ++i)
            if (lines[i].Words.Length > 0 && lines[i].Words[^1].At >= lines[i + 1].At)
                lines[i] = lines[i] with { Words = [] };
        return lines;
    }

    public static int Index(Verse[] verses, double time)
    {
        int lo = 0, hi = verses.Length;
        while (lo < hi)
        {
            int mid = lo + (hi - lo) / 2;
            if (verses[mid].At <= time) lo = mid + 1;
            else hi = mid;
        }
        return lo - 1;
    }

    internal static string Imports => Path.Combine(Preferences.Root, "LyricImports");
    internal static string Saved => Path.Combine(Preferences.Root, "LyricCache");
    static string LegacyMask => Path.Combine(Saved, "legacy-cleared");
    static string Name(Track t, double? seconds) => t.Key +
        (seconds is > 0 and <= 86400 ? "-" + Math.Round(seconds.Value, MidpointRounding.ToEven).ToString(CultureInfo.InvariantCulture) : "") + ".lrc";

    static Verse[] Read(string path)
    {
        try
        {
            if (!File.Exists(path)) return [];
            using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (f.Length is <= 0 or > MaxBytes) return [];
            byte[] bytes = new byte[(int)f.Length];
            f.ReadExactly(bytes);
            return Parse(Utf8.GetString(bytes));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException or ArgumentException) { return []; }
    }

    static Verse[] ReadVersion(string root, Track t, double seconds)
    {
        var exact = Read(Path.Combine(root, Name(t, seconds)));
        if (exact.Length > 0 || !(seconds is > 0 and <= 86400)) return exact;
        // Session clocks sometimes disagree by a few hundredths around a rounding boundary.
        var adjacent = Math.Round(seconds) + Math.Sign(seconds - Math.Round(seconds));
        return adjacent > 0 && adjacent != seconds && Math.Abs(adjacent - seconds) <= .65
            ? Read(Path.Combine(root, Name(t, adjacent))) : [];
    }

    // 0.9 / 0.10 imports had no duration. Prefer a scoped import before those files.
    public static Verse[] LoadImport(Track t, double duration)
    {
        var exact = ReadVersion(Imports, t, duration);
        if (exact.Length > 0) return exact;
        var any = Read(Path.Combine(Imports, Name(t, null)));
        return any.Length > 0 ? any : Read(Path.Combine(Preferences.Cache, Name(t, null)));
    }

    public static Verse[] Load(Track t, double? seconds = null)
    {
        if (seconds == null) return LoadImport(t, 0);
        if (!(seconds is > 0 and <= 86400)) return [];
        var saved = ReadVersion(Saved, t, seconds.Value);
        if (saved.Length > 0 || File.Exists(LegacyMask)) return saved;
        return ReadVersion(Preferences.Cache, t, seconds.Value);
    }

    static void Write(string folder, string file, string raw)
    {
        var text = Parse(raw);
        if (text.Length == 0 || !text.Any(v => !string.IsNullOrWhiteSpace(v.Text))) throw new FormatException();
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, file);
        string tmp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(tmp, raw, Utf8);
            if(folder==Imports&&File.Exists(path)) File.Replace(tmp,path,path+".bak");
            else File.Move(tmp, path, true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }

    public static string StudioDraft(Track t,double seconds)
    {
        try{
            string file=Path.Combine(Imports,Name(t,seconds));
            if(File.Exists(file)&&new FileInfo(file).Length<=MaxBytes)return File.ReadAllText(file,Utf8);
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(DecoderFallbackException){}
        return null;
    }
    static string Tag(double at)
    {
        int ms=(int)Math.Clamp(Math.Round(1000*at),0,59999999);
        return FormattableString.Invariant($"{ms/60000:00}:{ms/1000%60:00}.{ms%1000:000}");
    }
    public static string Shift(string raw,double delta)
    {
        string lines=Stamps.Replace(raw,m=>"["+Tag(Time(m)+delta)+"]");
        return WordTags.Replace(lines,m=>"<"+Tag(Time(m)+delta)+">");
    }
    public static string Anchor(string raw,string line,double clock)
    {
        var offset=Offset.Match(raw);
        if(offset.Success)clock+=int.Parse(offset.Groups[1].Value,CultureInfo.InvariantCulture)/1000d;
        var mark=Stamps.Match(line);
        if(!mark.Success)return "["+Tag(clock)+"]"+line;
        return Shift(line,clock-Time(mark));
    }
    public static void StoreImport(Track t, string raw, double duration) => Write(Imports, Name(t, duration), raw);
    static IEnumerable<FileInfo> CacheFiles() => new DirectoryInfo(Saved).EnumerateFiles("*.lrc")
        .Where(file => Regex.IsMatch(file.Name, @"\A[A-F0-9]{64}-[0-9]{1,5}\.lrc\z"));

    public static void Store(Track t, string raw, double? seconds = null)
    {
        // Compatibility with versionless imports written by 0.10.
        if (seconds == null) { Write(Preferences.Cache, Name(t, null), raw); return; }
        if (!(seconds is > 0 and <= 86400)) throw new FormatException();
        Write(Saved, Name(t, seconds), raw);
        foreach (var old in CacheFiles().OrderByDescending(f => f.LastWriteTimeUtc).Skip(100)) old.Delete();
    }

    public static void ClearCache()
    {
        Directory.CreateDirectory(Saved);
        // Earlier versions own the old directory. Mask legacy cache entries without changing it.
        File.WriteAllText(LegacyMask, "");
        foreach (var file in CacheFiles()) file.Delete();
    }
}
