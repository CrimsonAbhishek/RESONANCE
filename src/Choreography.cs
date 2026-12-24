using System.Globalization;
using System.Text;

// A phrase is always a range in the original UTF-16 text. Planning never rewrites the
// lyric, translates it, or assigns timestamps. All cuts are on grapheme boundaries.
internal readonly record struct Phrase(int Start, int Length)
{
    public string Read(string text) => text.Substring(Start, Length);
}

internal static class Choreography
{
    static readonly HashSet<string> WeakEnd = new(StringComparer.OrdinalIgnoreCase)
    {
        "a","an","the","to","in","into","on","of","for","with","my","your","our","his","her","their","के","का","की","ਵਿੱਚ","ਦਾ","ਦੀ","کے","کا","کی","في","من",
        "and","or","but","as","that","this","at","from","by","without","if","when","before","while"
    };
    static readonly HashSet<string> StartPhrase = new(StringComparer.OrdinalIgnoreCase)
    {
        "and","or","but","because","और","लेकिन","जब","फिर","ਤੇ","ਪਰ","ਜਦੋਂ","اور","لیکن","جب","لكن","عندما",
        "though","when","where","while","before","after","under","until","with","in","at","without","yet"
    };
    const string Stops = ".!?,;:\n\r…—–，。、：！？；।॥،؟؛";
    const string Closing = "”’\"'»）】」』)]}";

    public static bool RightToLeft(string text)
    {
        foreach (var r in text.EnumerateRunes())
        {
            if (r.Value == 0x200F) return true;
            if (!Rune.IsLetter(r)) continue;
            return r.Value is >= 0x590 and <= 0x8ff or >= 0xfb1d and <= 0xfdff or >= 0xfe70 and <= 0xfefc
                or >= 0x10800 and <= 0x10fff or >= 0x1e900 and <= 0x1e95f;
        }
        return false;
    }

    static bool Pause(ReadOnlySpan<char> text)
    {
        int last = text.Length - 1;
        while (last >= 0 && (char.IsWhiteSpace(text[last]) || Closing.Contains(text[last]))) last--;
        return last >= 0 && Stops.Contains(text[last]);
    }

    public static bool ExactWords(Verse line)
    {
        if (line.Words.Length is 0 or > 256) return false;
        var graphemes = StringInfo.ParseCombiningCharacters(line.Text);
        int at = 0;
        double last = line.At;
        foreach (var word in line.Words)
        {
            if (!double.IsFinite(word.At) || word.At < last || word.Text.Length == 0 ||
                Array.BinarySearch(graphemes, at) < 0 || !line.Text.AsSpan(at).StartsWith(word.Text.AsSpan(), StringComparison.Ordinal))
                return false;
            last = word.At;
            at += word.Text.Length;
        }
        return at == line.Text.Length;
    }

    readonly record struct Token(int Start, double Width, double BreakValue, bool Stop);

    // Segmentation is conservative for scripts without word spaces. Punctuation and
    // explicit breaks are safe. Leave unpunctuated spans intact for the WPF shaper.
    public static Phrase[] Group(Verse line, int capacity, double lead, double pixelsPerDip)
    {
        var s = line.Text;
        var whole = new Phrase(0, s.Length);
        if (s.Length > 240 || s.Length < 3 || capacity <= 1) return [whole];
        int[] edges = StringInfo.ParseCombiningCharacters(s);
        List<int> starts = [0];
        for (int i = 1; i < edges.Length; i++)
        {
            int x = edges[i];
            char c = s[x], previous = s[x - 1];
            if (char.IsWhiteSpace(c) || c == '\u2060' || Closing.Contains(c) || Stops.Contains(c)) continue;
            bool space = char.IsWhiteSpace(previous) && previous is not ('\u00a0' or '\u202f');
            bool punctuation = Stops.Contains(previous) && !(previous is '.' or ',' or ':' && char.IsDigit(c));
            if ((space || punctuation) && !s.AsSpan(0, x).Trim().IsEmpty) starts.Add(x);
        }
        if (starts.Count < 2 || starts.Count > 40) return [whole];

        Dictionary<int, double> breaks = [];
        if (ExactWords(line))
        {
            int offset = 0;
            double prev = line.At;
            foreach (var word in line.Words)
            {
                // Gaps inform composition, never the media clock.
                breaks[offset] = Math.Clamp((word.At - prev - .38) * 4, 0, 2);
                prev = word.At;
                offset += word.Text.Length;
            }
        }
        var face = new Typeface(new FontFamily("Segoe UI Variable Display, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        var flow = RightToLeft(s) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        List<Token> tokens = [];
        double measure = 0;
        string previousWord = "";
        int stops = 0;
        for (int i = 0; i < starts.Count; i++)
        {
            int begin = starts[i], end = i + 1 < starts.Count ? starts[i + 1] : s.Length;
            string fragment = s[begin..end];
            var text = new FormattedText(fragment, CultureInfo.CurrentUICulture, flow, face, 28, Brushes.White, pixelsPerDip);
            double advance = Math.Max(1, text.WidthIncludingTrailingWhitespace);
            string word = fragment.Trim();
            bool pause = i > 0 && (Pause(previousWord) || s.AsSpan(starts[i - 1], begin - starts[i - 1]).Contains('\n'));
            if (pause) stops++;
            double value = pause ? 7 : (WeakEnd.Contains(previousWord) ? -8 : 0)
                + (StartPhrase.Contains(word) ? 1.8 : 0) + breaks.GetValueOrDefault(begin)
                - (word.Equals("of", StringComparison.OrdinalIgnoreCase) && capacity <= 2 ? 2.5 : 0);
            tokens.Add(new(begin, advance, value, pause));
            previousWord = word;
            measure += advance;
        }
        // Prefer full grammatical units. Cut at a short pickup or a strong cadence,
        // with punctuation outranking a merely convenient visual balance.
        int target = Math.Min(capacity, Math.Max(stops + 1, tokens.Count switch
        {
            <= 2 => 2,
            <= 5 => capacity == 4 ? 3 : 2,
            <= 8 => 3,
            _ => 4
        }));
        List<Phrase> result = [];
        int first = 0;
        while (result.Count < target - 1 && first < tokens.Count - 1)
        {
            double ratio = result.Count == 0 ? lead : (target - result.Count > 2 ? .38 : .57);
            double best = double.NegativeInfinity, consumed = 0, bestWidth = 0;
            int bestAt = -1;
            for (int j = first + 1; j < tokens.Count; j++)
            {
                consumed += tokens[j - 1].Width;
                double score = tokens[j].BreakValue - 5 * Math.Abs(consumed / measure - ratio);
                if (tokens[j].Stop) { bestAt = j; bestWidth = consumed; best = score; break; }
                if (score > best) { bestAt = j; bestWidth = consumed; best = score; }
            }
            if (bestAt < 0 || best < -5) break;
            result.Add(new(tokens[first].Start, tokens[bestAt].Start - tokens[first].Start));
            measure -= bestWidth;
            first = bestAt;
        }
        result.Add(new(tokens[first].Start, s.Length - tokens[first].Start));
        return result.ToArray();
    }

    public static int Find(Verse[] lines, double time)
    {
        int low = 0, high = lines.Length;
        while (low < high)
        {
            int mid = low + (high - low) / 2;
            if (lines[mid].At <= time) low = mid + 1;
            else high = mid;
        }
        return low - 1;
    }
}
