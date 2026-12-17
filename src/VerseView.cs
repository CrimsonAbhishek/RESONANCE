using System.Windows.Documents;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Globalization;

// Compose only on a line, layout, scale or style change. Playback ticks update
// retained transforms and the word mask against the media clock, never wall time.
class VerseView : Grid
{
    public Verse[] Lines { get; private set; } = [];
    readonly Canvas stage = new() { ClipToBounds = true };
    readonly ScrollViewer reading = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    readonly List<Part> parts = [];
    readonly List<(Run run, double at)> highlights = [];
    record Part(FrameworkElement Element, ScaleTransform Scale, TranslateTransform Move, int Order, double Weight);
    int line = -999, lastMode = -1, lastWord = -2;
    double xSize, ySize, unit, oldTime = double.NaN;
    Brush accent;
    int mode;
    bool reduced;
    public VerseView()
    {
        Children.Add(stage); Children.Add(reading); ClipToBounds = true;
        SizeChanged += (_, _) => InvalidateScene();
    }
    public void InvalidateScene() { line = -999; oldTime = double.NaN; }
    public void Reset(Verse[] lines)
    {
        Lines = lines; InvalidateScene(); stage.Children.Clear(); parts.Clear(); highlights.Clear();
        reading.Content = null; reading.Visibility = Visibility.Collapsed;
        if (lines.Length > 0 && double.IsNaN(lines[0].At))
        {
            var text = new TextBlock { Text = string.Join("\n\n", lines.Select(v => v.Text)), FontSize = 22, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Padding = new(18, 16, 18, 16) };
            reading.Content = text; reading.Visibility = Visibility.Visible; reading.ScrollToTop();
        }
    }
    string Text(int i) => i >= 0 && i < Lines.Length ? Lines[i].Text : "";
    static FontFamily DisplayFont = new("Segoe UI Variable Display, Segoe UI");
    static FontFamily Book = new("Georgia, Cambria, Segoe UI");
    void Add(string text, double x, double y, double w, double h, double size, double weight = 1, TextAlignment align = TextAlignment.Center, bool serif = false, int order = 0, bool timed = false)
    {
        if (string.IsNullOrWhiteSpace(text) || w <= 0 || h <= 0) return;
        double width = Math.Max(1, xSize * w - 6), height = Math.Max(1, ySize * h - 4);
        var block = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Width = width,
            TextAlignment = align,
            FontFamily = serif ? Book : DisplayFont,
            FontWeight = serif ? FontWeights.Normal : weight < .8 ? FontWeights.Medium : mode is 2 or 5 ? FontWeights.Bold : FontWeights.SemiBold,
            FontSize = Math.Clamp(size * unit, 13, 134),
            Foreground = Brushes.White
        };
        if (timed && Lines[line].Words.Length > 0)
        {
            foreach (var word in Lines[line].Words)
            {
                var run = new Run(word.Text); block.Inlines.Add(run); highlights.Add((run, word.At));
            }
        }
        else block.Text = text;
        block.Measure(new(width, double.PositiveInfinity));
        while (block.DesiredSize.Height > height && block.FontSize > 13)
        {
            block.FontSize = Math.Max(13, Math.Floor(block.FontSize * .9)); block.Measure(new(width, double.PositiveInfinity));
        }
        if (block.DesiredSize.Height > height)
        {
            if (weight < 1) return;
            // Pathological long text gets a readable scroll surface rather than a clipped line.
            stage.Children.Clear(); parts.Clear(); highlights.Clear();
            block.Text = text; block.Width = double.NaN; block.FontSize = Math.Max(16, unit * .65); block.Padding = new(10);
            reading.Content = block; reading.Visibility = Visibility.Visible; reading.ScrollToTop();
            return;
        }
        var scale = new ScaleTransform(); var move = new TranslateTransform();
        var group = new TransformGroup(); group.Children.Add(scale); group.Children.Add(move);
        block.RenderTransformOrigin = new(.5, .5); block.RenderTransform = group;
        if (mode == 4 && weight < 1 && !reduced) block.Effect = new BlurEffect { Radius = 2.7 };
        block.Opacity = weight;
        Canvas.SetLeft(block, x * xSize + 3); Canvas.SetTop(block, y * ySize + (h * ySize - block.DesiredSize.Height) / 2);
        parts.Add(new(block, scale, move, order, weight)); stage.Children.Add(block);
    }
    void PathLine(double x, double y, double x2, double y2)
    {
        stage.Children.Add(new Line { X1 = x * xSize, Y1 = y * ySize, X2 = x2 * xSize, Y2 = y2 * ySize, Stroke = accent, StrokeThickness = 1, Opacity = .34 });
    }
    static string[] Divide(string s, int max)
    {
        var words = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length <= max) return words;
        int k = 0; var groups = new List<string>();
        while (k < words.Length && groups.Count < max)
        {
            int n = (int)Math.Ceiling((words.Length - k) / (double)(max - groups.Count));
            groups.Add(string.Join(" ", words.Skip(k).Take(n))); k += n;
        }
        return groups.ToArray();
    }
    void Compose()
    {
        stage.Children.Clear(); parts.Clear(); highlights.Clear(); lastWord = -2;
        reading.Content = null; reading.Visibility = Visibility.Collapsed;
        string active = Text(line), before = Text(line - 1), after = Text(line + 1);
        if (line < 0 || string.IsNullOrWhiteSpace(active))
        {
            Add(after, .07, .31, .86, .38, .88, .62); return;
        }
        if (active.Length > 180 || ySize < 160 || xSize < 220)
        {
            Add(active, .03, .06, .94, .88, 1, timed: mode == 1); return;
        }
        switch (mode)
        {
            case 0: // current line is the centre of a rolling column
                Add(Text(line - 2), .04, .015, .91, .12, .6, .26, TextAlignment.Left);
                Add(before, .04, .15, .91, .16, .74, .55, TextAlignment.Left);
                Add(active, .04, .34, .91, .32, 1.09, 1, TextAlignment.Left);
                Add(after, .04, .69, .91, .16, .74, .55, TextAlignment.Left);
                Add(Text(line + 2), .04, .87, .91, .12, .6, .26, TextAlignment.Left); break;
            case 1: // duet, actual timestamped runs only
                Add(active, .025, .13, .94, .42, 1.34, 1, TextAlignment.Left, timed: true);
                PathLine(.035, .60, .965, .60);
                Add(after, .09, .65, .88, .23, .84, .57, TextAlignment.Right); break;
            case 2:
                {
                    var phrases = Divide(active, 2);
                    if (phrases.Length == 1) { Add(active, .02, .12, .96, .76, 2.55); break; }
                    Add(phrases[0], .04, .08, .86, .31, 1.04, .87, TextAlignment.Left);
                    Add(phrases[1], .035, .40, .93, .48, 2.08, 1, TextAlignment.Right, order: 1); break;
                }
            case 3:
                {
                    var chunks = Divide(active, 3);
                    for (int i = 0; i < chunks.Length; i++) Add(chunks[i], i % 2 == 0 ? .04 : .19, (i + .1) / chunks.Length, .77, .77 / chunks.Length, 1.24, 1, i % 2 == 0 ? TextAlignment.Left : TextAlignment.Right, true, i);
                    break;
                }
            case 4:
                Add(before, .13, .025, .74, .20, .79, .46);
                Add(active, .02, .27, .96, .46, 1.35);
                Add(after, .13, .775, .74, .20, .79, .46); break;
            case 5:
                {
                    var fragments = Divide(active, 2);
                    PathLine(.026, .10, .026, .91);
                    Add(fragments[0], .075, .08, .89, fragments.Length == 1 ? .82 : .51, 1.92, 1, TextAlignment.Left);
                    if (fragments.Length > 1) Add(fragments[1], .08, .6, .84, .29, 1.22, 1, TextAlignment.Left, true, 1); break;
                }
            case 6:
                {
                    var orbit = new Ellipse { Width = xSize * .84, Height = ySize * .58, Stroke = accent, Opacity = .28, StrokeThickness = 1.2 };
                    Canvas.SetLeft(orbit, xSize * .08); Canvas.SetTop(orbit, ySize * .21); stage.Children.Add(orbit);
                    Add(before, .10, .015, .80, .17, .58, .66, order: 1);
                    Add(active, .09, .24, .82, .51, 1.2, 1, serif: true);
                    Add(after, .10, .81, .80, .17, .58, .66, order: 2); break;
                }
            case 7:
                {
                    var fragments = Divide(active, 4);
                    for (int i = 0; i < fragments.Length; i++)
                    {
                        double left = i % 2 == 0 ? .04 : .28, top = (i + .5) / fragments.Length;
                        if (i > 0) PathLine(i % 2 == 0 ? .28 : .04, top - 1d / fragments.Length, left, top);
                        var dot = new Ellipse { Fill = accent, Width = 7, Height = 7 };
                        Canvas.SetLeft(dot, left * xSize - 3); Canvas.SetTop(dot, top * ySize - 3); stage.Children.Add(dot);
                        Add(fragments[i], left + .04, top - .39 / fragments.Length, .63, .78 / fragments.Length, i % 2 == 0 ? .91 : 1.23, 1, TextAlignment.Left, order: i);
                    }
                    break;
                }
            case 8:
                {
                    var pieces = Divide(active, 4);
                    for (int i = 0; i < pieces.Length; i++) Add(pieces[i], .025 + i * .105, (i + .07) / pieces.Length, .65, .85 / pieces.Length, .94 + i * .09, 1, TextAlignment.Left, order: i);
                    break;
                }
            case 9: Add(active, .12, .18, .76, .64, .91, serif: true); break;
        }
    }
    public void Tick(double pos, Preferences p, Brush tint)
    {
        if (Lines.Length == 0 || ActualHeight < 1 || ActualWidth < 1) return;
        if (double.IsNaN(Lines[0].At))
        {
            if (reading.Content is TextBlock text) text.FontSize = Math.Clamp(ActualHeight * .065, 17, 42) * p.TextSize; return;
        }
        int current = Lyrics.Index(Lines, pos);
        bool rebuild = line != current || p.Style != lastMode || p.Reduce != reduced;
        if (!rebuild && oldTime == pos) return;
        if (rebuild)
        {
            line = current; lastMode = mode = p.Style; reduced = p.Reduce; accent = tint;
            xSize = ActualWidth; ySize = ActualHeight;
            unit = Math.Clamp(Math.Min(xSize * .074, ySize * .117), 19, 82) * p.TextSize; Compose();
        }
        oldTime = pos;
        double age = line < 0 ? 2 : Math.Max(0, pos - Lines[line].At);
        if (highlights.Count > 0)
        {
            int word = highlights.FindLastIndex(h => h.at <= pos);
            if (word != lastWord)
            {
                lastWord = word;
                for (int i = 0; i < highlights.Count; i++) highlights[i].run.Foreground = i <= word ? tint : Brushes.White;
            }
        }
        foreach (var part in parts)
        {
            double t = Math.Max(0, age - part.Order * .085);
            double k = reduced ? 0 : Math.Exp(-7 * t), x = 0, y = 0, s = 1, alpha = 1;
            if (!reduced) switch (mode)
                {
                    case 0: y = ySize * .016 * k; break;
                    case 1: x = (part.Weight < 1 ? 1 : -1) * xSize * .018 * k; break;
                    case 2: s = 1 - .27 * k; x = (part.Order == 0 ? -1 : 1) * xSize * .021 * k; break;
                    case 3: y = ySize * (.025 * Math.Sin(age * 1.7 + part.Order * 2) + .012 * k); break;
                    case 4: s = 1 - k * .32; alpha = 1 - .6 * k; break;
                    case 5: s = 1 - .23 * k * Math.Cos(t * 17); break;
                    case 6: if (part.Order != 0) { x = xSize * .08 * Math.Sin(age * .9) * (part.Order == 1 ? 1 : -1); y = ySize * .01 * Math.Cos(age * .9); } else s = 1 - .07 * k; break;
                    case 7: x = xSize * .022 * k; y = ySize * .014 * k; alpha = 1 - .76 * k; break;
                    case 8: y = -ySize * .014 * k; alpha = 1 - .82 * k; break;
                    case 9: alpha = 1 - .92 * Math.Exp(-3.7 * age); break;
                }
            part.Scale.ScaleX = part.Scale.ScaleY = s; part.Move.X = x; part.Move.Y = y; part.Element.Opacity = alpha * part.Weight;
        }
    }
}
