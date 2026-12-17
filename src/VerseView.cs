using System.Windows.Media.Effects;
using System.Windows.Documents;
class VerseView : Grid
{
    public Verse[] Lines = [];
    int last = -100;
    int word = -1;
    WrapPanel tokens;
    readonly List<TextBlock> parts = new();
    public void Reset(Verse[] lines)
    {
        Children.Clear(); Lines = lines; last = -100; tokens = null; parts.Clear();
        if (lines.Length > 0 && lines.All(v => double.IsNaN(v.At)))
        {
            var text = Player.Label(string.Join("\n\n", lines.Select(v => v.Text)), 19); text.TextWrapping = TextWrapping.Wrap; text.VerticalAlignment = VerticalAlignment.Top;
            Children.Add(new ScrollViewer { Content = text, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        }
    }
    public void Tick(double pos, Preferences p, Brush accent)
    {
        if (Lines.Length == 0 || double.IsNaN(Lines[^1].At)) return;
        int i = Lyrics.Index(Lines, pos); var line = i >= 0 ? Lines[i] : null;
        int w = line == null ? -1 : Array.FindLastIndex(line.Words, x => x.At <= pos);
        int mode = p.Reduce ? (p.Style == 1 ? 1 : 0) : p.Style;
        double age = line == null ? 2 : Math.Max(0, pos - line.At);
        double k = p.Reduce ? 0 : Math.Exp(-6 * age);
        if (last != i)
        {
            last = i; word = -2; Children.Clear(); parts.Clear(); tokens = null;
            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            Children.Add(stack);
            for (int j = -2; j <= 2; j++)
            {
                var v = i + j >= 0 && i + j < Lines.Length ? Lines[i + j] : null;
                bool active = j == 0;
                if (active && v != null && mode is 1 or 3 or 6 or 7 or 8)
                {
                    tokens = new WrapPanel { Margin = new(0, 8, 0, 8) }; stack.Children.Add(tokens);
                    var chunks = v.Words.Length > 0 ? v.Words.Select(x => x.Text) : v.Text.Split(' ').Select(x => x + " ");
                    foreach (var chunk in chunks)
                    {
                        var token = Player.Label(chunk, 25 * p.TextSize, true); token.TextWrapping = TextWrapping.Wrap; token.MaxWidth = Math.Max(120, ActualWidth - 10);
                        tokens.Children.Add(token); parts.Add(token);
                    }
                    continue;
                }
                var t = Player.Label(v?.Text ?? " ", (active ? mode == 2 ? 32 : 25 : 17) * p.TextSize, true);
                t.TextWrapping = TextWrapping.Wrap; t.Margin = new(0, 9, 0, 9); t.Opacity = active ? 1 : mode == 9 ? 0 : .48;
                if (mode == 4 && !active) t.Effect = new BlurEffect { Radius = 4 };
                stack.Children.Add(t);
            }
        }
        var panel = (StackPanel)Children[0]; panel.RenderTransform = new TranslateTransform(0, k * 35);
        var center = (FrameworkElement)panel.Children[2];
        center.RenderTransformOrigin = new(.5, .5);
        if (mode == 2) center.RenderTransform = new ScaleTransform(1 - k * .42, 1 - k * .42);
        if (mode == 5) center.RenderTransform = new ScaleTransform(1 - k * .24 * Math.Cos(20 * age), 1 + k * .26 * Math.Sin(20 * age));
        if (mode == 9) center.Opacity = 1 - k;
        for (int n = 0; n < parts.Count; n++)
        {
            var item = parts[n]; double a = age * 2 + n * 1.63;
            if (word != w) item.Foreground = w >= 0 && n <= w ? accent : Brushes.White;
            item.RenderTransform = mode switch
            {
                3 => new TranslateTransform(0, 5 * Math.Sin(a)),
                6 => new TranslateTransform(5 * Math.Cos(a), 8 * Math.Sin(a)),
                7 => new TranslateTransform(k * 90 * Math.Sin(n * 23), k * 110 * Math.Cos(n * 73)),
                8 => new TranslateTransform(0, -36 * Math.Exp(-8 * Math.Max(0, age - n * .055))),
                _ => Transform.Identity
            };
            if (mode == 8) item.Opacity = Math.Clamp((age - n * .055) * 8, 0, 1);
        }
        word = w;
    }
}
