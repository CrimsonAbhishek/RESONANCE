using System.Globalization;

public partial class Player
{
    void ChoreographyChecks()
    {
        string[] studies =
        [
            "Hold the last light, before it disappears",
            "एक नई सुबह, चाँदनी के पास",
            "ਚਾਨਣ ਦੀ ਗਲੀ, ਮੁੜ ਆਈ ਸਵੇਰ",
            "سماء الليل، وطريق طويل",
            "きょうも空は青い。風が吹く",
            "Ame\u0301lie 🚆, a quiet road",
            "साँझ की रोशनी\nA second line"
        ];
        bool intact = true;
        foreach (var text in studies)
        {
            var breaks = Choreography.Group(new Verse(0, text, []), 4, .43, 1);
            var glyphs = StringInfo.ParseCombiningCharacters(text);
            intact &= string.Concat(breaks.Select(piece => piece.Read(text))) == text &&
                      breaks.All(piece => glyphs.Contains(piece.Start)) && breaks.Length is >= 1 and <= 4;
        }
        Check("phrase ranges preserve text order and grapheme clusters across scripts", intact);
        var phrases = Choreography.Group(new(0, studies[0], []), 2, .27, 1);
        Check("punctuation outweighs arbitrary fragment balance", phrases.Length == 2 && phrases[0].Read(studies[0]).Trim() == "Hold the last light,");
        Check("RTL first strong character and ambiguous run handling", Choreography.RightToLeft("١٢ • مرحبا") &&
            !Choreography.RightToLeft("42 nights") && !Choreography.ExactWords(new(0, "e\u0301", [(0d, "e"), (1d, "\u0301")])));

        var view = new VerseView();
        var look = new Preferences { Reduce = false };
        var song = new Verse[]
        {
            new(0, "Before the city wakes", []),
            new(2, "A quiet kind of light", [(2, "A "), (2.4, "quiet "), (3, "kind "), (3.3, "of "), (3.6, "light")]),
            new(4, studies[0], []), new(8, "", [])
        };
        view.Reset(song);
        void Arrange(Size bounds)
        {
            view.Measure(bounds);
            view.Arrange(new(new Point(), bounds));
        }
        bool fits = true, bounded = true, stable = true;
        foreach (var size in new Size[] { new(323, 246), new(973, 516) })
        {
            Arrange(size);
            for (int i = 0; i <= 10; i++)
            {
                look.Style = i;
                view.Tick(4.071, look, Brushes.Bisque);
                var source = view.Current;
                bounded &= view.Mounted is 1 or 2;
                var lanes = source.Lanes;
                fits &= !source.Overflow && lanes.Count > 0;
                for (int a = 0; a < lanes.Count; a++)
                {
                    fits &= new Rect(new Point(), size).Contains(lanes[a]);
                    for (int b = a + 1; b < lanes.Count; b++) fits &= !lanes[a].IntersectsWith(lanes[b]);
                }
                double opacity = source.Surface.Opacity;
                Rect? visible = source.Surface.Clip?.Bounds;
                view.Tick(4.071, look, Brushes.Bisque);
                stable &= view.Current == source;
                view.Tick(7.8, look, Brushes.Bisque);
                bounded &= view.Mounted == 1;
                view.Tick(1.2, look, Brushes.Bisque);
                view.Tick(4.071, look, Brushes.Bisque);
                stable &= opacity == view.Current.Surface.Opacity && visible == view.Current.Surface.Clip?.Bounds;
            }
        }
        Check("eleven styles fit independent compact and expanded text lanes", fits);
        Check("outgoing lyric scene retires with at most two attached layers", bounded);
        Check("pause reuses scene and seek reproduces media-time mask and opacity", stable);
        look.Style = 1;
        view.Tick(3.2, look, Brushes.Bisque);
        bool words = view.Current.Highlight == 2;
        view.Tick(2.1, look, Brushes.Bisque);
        words &= view.Current.Highlight == 0;
        view.Tick(4.1, look, Brushes.Bisque);
        Check("word cues reverse on seek and line-only text gets no artificial cue", words && view.Current.Highlight == -1);
        look.Style = 0; look.Reduce = true;
        view.Tick(4.03, look, Brushes.Bisque);
        Check("reduced motion bypasses shutters", view.Mounted == 1 && view.Current.Surface.Clip == null && view.Current.Surface.Opacity == 1);
        view.Reset([new(0, string.Concat(Enumerable.Repeat(studies[1] + " ", 90)), [])]);
        view.Tick(0, look, Brushes.Bisque);
        Check("oversize passage routes to full reading surface", view.Current.Overflow && view.Mounted == 0);
        view.Reset([]);
        Check("lyric reset removes retained visuals", view.Current == null && view.Mounted == 0);
    }
}
