using System.Windows.Documents;
using System.Text;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

// Each scene is a finite set of measured lanes. All typography is native WPF text.
// The entrance and exit functions are pure functions of source time.
internal sealed partial class LyricScene
{
    internal readonly Canvas Surface;
    internal readonly List<Rect> Lanes = [];
    internal bool Overflow { get; private set; }
    internal int Highlight { get; private set; } = -1;
    internal int Index { get; }
    internal double Span { get; }
    internal bool Silent => string.IsNullOrWhiteSpace(line.Text);
    internal string Text => line.Text;

    enum Face { Display, Heavy, Condensed, Book, Italic, Medium }
    enum Align { Start, Middle, End }
    sealed record Part(Canvas Slot, ScaleTransform Size, TranslateTransform Slide, SkewTransform Tilt,
        double Strength, int Sequence, bool Secondary, double Clearance, double MaxScale, bool Mask, RectangleGeometry Gate,
        TranslateTransform Echo1, TranslateTransform Echo2);
    static readonly FontFamily sans = new("Segoe UI Variable Display, Segoe UI");
    static readonly FontFamily condensed = new("Bahnschrift SemiCondensed, Bahnschrift, Segoe UI");
    static readonly FontFamily book = new("Georgia, Cambria, Segoe UI");
    static readonly SolidColorBrush white = new(Color.FromRgb(252, 250, 245));
    static readonly SolidColorBrush dim = new(Color.FromRgb(188, 186, 186));
    readonly List<Part> parts = [];
    sealed record Word(Run Run, double Time, TextBlock Block, Rectangle Trace);
    readonly List<Word> words = [];
    Word activeWord;
    double cueLeft, cueY, cueWidth;
    readonly RectangleGeometry curtain = new();
    readonly Verse line;
    readonly double width, height, unit, dpi;
    readonly int style;
    readonly bool still, quiet, rtl, timed;
    readonly Brush accent;
    readonly string previous, next;
    ScaleTransform panel;
    TranslateTransform satellite;
    readonly bool variant;

    public LyricScene(Verse[] lyrics, int index, Size size, int mode, double textSize, bool reduce, bool reduceFlash, Brush tint, double pixelsPerDip)
    {
        Index = index;
        style = mode;
        width = size.Width;
        height = size.Height;
        dpi = pixelsPerDip;
        unit = Math.Clamp(Math.Min(width * .108, height * .197), 18, 180) * textSize;
        still = reduce;
        quiet = reduceFlash;
        accent = tint;
        string Read(int i) => i >= 0 && i < lyrics.Length ? lyrics[i].Text : "";
        previous = lyrics.Length > 0 && lyrics[0].Caption ? "" : Read(index - 1);
        next = lyrics.Length > 0 && lyrics[0].Caption ? "" : Read(index + 1);
        line = index >= 0 ? lyrics[index] : new(0, "", []);
        Span = index >= 0 && index + 1 < lyrics.Length ? Math.Max(.001, lyrics[index + 1].At - line.At) : 5;
        rtl = Choreography.RightToLeft(line.Text);
        timed = Choreography.ExactWords(line);
        variant = ((index ^ Math.Min(line.Text.Length / 10, 3)) & 1) == 1;
        Surface = new Canvas { Width = width, Height = height, ClipToBounds = true, IsHitTestVisible = false };
        Compose();
        if (Overflow)
        {
            // Preserve the entire line as one shaped passage when a decorative layout
            // cannot fit. If that also fails VerseView switches to its reading surface.
            Surface.Children.Clear();
            panel = null; satellite = null;
            parts.Clear(); words.Clear(); Lanes.Clear();
            Overflow = false;
            Place(line.Text, .025, .025, .95, .95, .72, Face.Display, Align.Middle, highlight: style is 1 or 2);
        }
    }

    double X(double left, double extent) => (rtl ? 1 - left - extent : left) * width;
    double X(double x) => (rtl ? 1 - x : x) * width;
    void Anchor(FrameworkElement element, double x, double y)
    {
        Canvas.SetLeft(element, x);
        Canvas.SetTop(element, y);
        Surface.Children.Add(element);
    }

    void Place(string text, double x, double y, double w, double h, double size,
        Face face = Face.Display, Align align = Align.Start, double opacity = 1, int order = 0,
        bool context = false, bool inColor = false, bool mask = false, bool highlight = false, int offset = 0)
    {
        if (string.IsNullOrWhiteSpace(text) || Overflow) return;
        Rect lane = new(X(x, w), y * height, w * width, h * height);
        bool readingRtl = Choreography.RightToLeft(text);
        // Native Indic and CJK fallback faces have taller ink bounds. Do not
        // synthesize a Western italic over scripts that need native shaping.
        bool nativeFace = text.EnumerateRunes().Any(r => r.Value >= 0x590 && Rune.IsLetter(r));
        double padX = Math.Max(3, Math.Min(width * (nativeFace ? .017 : .012), 19));
        double padY = Math.Clamp(lane.Height * (nativeFace ? .123 : .055), 2, nativeFace ? 36 : 15);
        double areaW = Math.Max(1, lane.Width - padX * 2);
        double areaH = Math.Max(1, lane.Height - padY * 2);
        double minSize = context || height < 180 ? 11 : Math.Clamp(unit * .28, 16, 28);
        var ink = inColor ? accent : white;
        bool italic = face == Face.Italic && !nativeFace;
        var block = new TextBlock
        {
            FontFamily = nativeFace ? sans : face switch { Face.Condensed => condensed, Face.Book or Face.Italic => book, _ => sans },
            FontWeight = face switch
            {
                Face.Heavy or Face.Condensed => FontWeights.Bold,
                Face.Medium => FontWeights.Medium,
                Face.Book or Face.Italic => FontWeights.Normal,
                _ => FontWeights.SemiBold
            },
            FontStyle = italic ? FontStyles.Italic : FontStyles.Normal,
            FontSize = Math.Clamp(unit * size, minSize, 294),
            Foreground = ink,
            FlowDirection = readingRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight,
            TextAlignment = align == Align.Middle ? TextAlignment.Center : align == Align.Start ? TextAlignment.Left : TextAlignment.Right,
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.None,
            Padding = new(italic ? 5 : 1, 0, italic ? 5 : 1, 0)
        };
        // Inlines cannot split a grapheme. Keep all code points from a run together.
        // Kinetic phrases may start within a supplied run. Their local portion keeps
        // that run's real timestamp and no new word timing is created.
        Rectangle trace = null;
        if (highlight && timed && !context)
        {
            trace = new Rectangle
            {
                Height = 1,
                Width = 1,
                Fill = accent,
                Opacity = 0,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                RenderTransform = new MatrixTransform()
            };
            int start = 0, end = offset + text.Length;
            foreach (var word in line.Words)
            {
                int left = Math.Max(start, offset), right = Math.Min(start + word.Text.Length, end);
                if (right > left)
                {
                    var run = new Run(line.Text[left..right]) { Foreground = dim };
                    block.Inlines.Add(run);
                    words.Add(new(run, word.At, block, trace));
                }
                start += word.Text.Length;
            }
        }
        else block.Text = text;
        block.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        double fit = Math.Min(areaW / Math.Max(1, block.DesiredSize.Width + 2), areaH / Math.Max(1, block.DesiredSize.Height));
        bool wrap = fit < .59 && areaH >= minSize * 2.8;
        if (wrap)
        {
            block.TextWrapping = TextWrapping.Wrap;
            block.Width = areaW;
        }
        else if (fit < 1)
        {
            block.FontSize = Math.Max(minSize, Math.Floor(block.FontSize * fit * 2) / 2);
        }
        // A bounded solve for line breaks. TextBlock measures installed fallback fonts
        // and the shaping engine's actual ascent and descent, including combining marks.
        for (int pass = 0; pass < 9; pass++)
        {
            block.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            if (block.DesiredSize.Height <= areaH && block.DesiredSize.Width <= areaW) break;
            if (block.FontSize <= minSize || pass == 8)
            {
                if (!context) Overflow = true;
                return;
            }
            double k = Math.Min(areaH / block.DesiredSize.Height, areaW / block.DesiredSize.Width);
            block.FontSize = Math.Max(minSize, Math.Floor(block.FontSize * Math.Min(.94, wrap ? Math.Sqrt(k) : k) * 2) / 2);
        }
        double bw = Math.Min(areaW, block.DesiredSize.Width + 2), bh = block.DesiredSize.Height;
        double anchor = align == Align.Middle ? .5 : align == Align.Start ? 0 : 1;
        if (rtl) anchor = 1 - anchor;
        double bx = padX + (areaW - bw) * anchor, by = (lane.Height - bh) * .5;
        block.Width = bw;
        // Width changes by at most two DIPs to allow edge antialiasing. A fixed row
        // and its clip keep the animated entrance entirely inside its reserved lane.
        var slot = new Canvas { Width = lane.Width, Height = lane.Height, ClipToBounds = true };
        var plane = new Grid { Width = bw, Height = bh, RenderTransformOrigin = new(anchor, .5) };
        var sizeTransform = new ScaleTransform();
        var shift = new TranslateTransform();
        var tilt = new SkewTransform();
        var group = new TransformGroup();
        group.Children.Add(sizeTransform); group.Children.Add(tilt); group.Children.Add(shift);
        plane.RenderTransform = group;
        TranslateTransform echo1 = null, echo2 = null;
        if (style == 10 && !still && !quiet && !context)
        {
            // The two reflections have no semantic text and cannot be announced as
            // duplicate lyrics. Their source is the measured glyph plane.
            TranslateTransform Echo(double amount)
            {
                var translation = new TranslateTransform();
                plane.Children.Add(new Rectangle
                {
                    Fill = new VisualBrush(block) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, bw, bh), Stretch = Stretch.Fill },
                    Opacity = amount,
                    RenderTransform = translation
                });
                return translation;
            }
            echo1 = Echo(.115); echo2 = Echo(.048);
        }
        if (style == 4 && context && !still)
            block.Effect = new BlurEffect { Radius = Math.Clamp(unit * .028, 1, 3.6) };
        if (style == 10 && !still)
            plane.Effect = new DropShadowEffect { BlurRadius = 16, ShadowDepth = 5, Opacity = .44, Direction = 278 };
        plane.Children.Add(block);
        if (trace != null) plane.Children.Add(trace);
        Canvas.SetLeft(plane, bx); Canvas.SetTop(plane, by);
        slot.Children.Add(plane);
        Anchor(slot, lane.X, lane.Y);
        Lanes.Add(lane);
        double maxScale = 1 + .65 * Math.Min(padX / Math.Max(1, bw), padY / Math.Max(1, bh));
        parts.Add(new(slot, sizeTransform, shift, tilt, opacity, order, context, by, maxScale, mask, new RectangleGeometry(), echo1, echo2));
    }

    void Stroke(double x1, double y1, double x2, double y2, double opacity = .5, double weight = 1)
    {
        Surface.Children.Add(new Line
        {
            X1 = X(x1),
            Y1 = height * y1,
            X2 = X(x2),
            Y2 = height * y2,
            Stroke = accent,
            StrokeThickness = weight,
            Opacity = opacity
        });
    }

    void Dot(double x, double y, double diameter, bool orbit = false)
    {
        var element = new Ellipse { Fill = accent, Width = diameter, Height = diameter };
        if (orbit) element.RenderTransform = satellite = new TranslateTransform();
        Anchor(element, X(x) - diameter / 2, height * y - diameter / 2);
    }

    void Inset(double x, double y, double w, double h, double alpha)
    {
        var slab = new Rectangle
        {
            Fill = accent,
            Opacity = alpha,
            Width = width * w,
            Height = height * h,
            RenderTransform = panel = new ScaleTransform(1, 1),
            RenderTransformOrigin = new(rtl ? 1 : 0, .5)
        };
        Anchor(slab, X(x, w), y * height);
    }
}
