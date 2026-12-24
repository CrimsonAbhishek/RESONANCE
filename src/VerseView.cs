using System.Windows.Automation;
using System.Windows.Automation.Peers;

// Three retained plans, at most two mounted. Seeking reconstructs the same
// neighbouring scenes and masks as uninterrupted playback at that timestamp.
class VerseView : Grid
{
    public Verse[] Lines { get; private set; } = [];
    readonly Canvas stage = new() { IsHitTestVisible = false };
    readonly ScrollViewer reading = new()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
    };
    LyricScene before, current, after, priorPose;
    (Size Size, int Style, double Scale, bool Reduce, bool Quiet, double Dpi, Brush Ink) spec;
    double position = double.NaN;
    bool queued;
    int generation;
    internal int Mounted => stage.Children.Count;
    internal LyricScene Current => current;

    // Assistive technology reads the active lyric once, independently of previous,
    // next and decorative visual planes. The scrollable reader stays navigable.
    protected override AutomationPeer OnCreateAutomationPeer() => new VersePeer(this);
    sealed class VersePeer(VerseView owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(VerseView);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
        protected override List<AutomationPeer> GetChildrenCore() =>
            owner.reading.Visibility == Visibility.Visible ? base.GetChildrenCore() : null;
    }

    public VerseView()
    {
        ClipToBounds = true;
        Children.Add(stage);
        Children.Add(reading);
        reading.Visibility = Visibility.Collapsed;
        AutomationProperties.SetName(reading, "Lyric text");
    }

    public void InvalidateScene()
    {
        generation++;
        position = double.NaN;
        priorPose = before = current = after = null;
        stage.Children.Clear();
    }

    public bool Live {get;set;}
    public void Reset(Verse[] lines)
    {
        Lines = lines ?? [];
        score=null;
        InvalidateScene();
        reading.Content = null;
        reading.Visibility = Visibility.Collapsed;
        AutomationProperties.SetName(this, "Lyrics");
        if (Lines.Length > 0 && double.IsNaN(Lines[0].At))
            Read(string.Join("\n\n", Lines.Select(v => v.Text)), 22);
    }

    void Read(string text, double font)
    {
        reading.Content = new TextBlock
        {
            Text = text,
            FontSize = font,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.White,
            Padding = new(10, 8, 10, 16),
            FlowDirection = Choreography.RightToLeft(text) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight
        };
        reading.Visibility = Visibility.Visible;
        reading.ScrollToTop();
    }

    int tempo;
    public void SetTempo(int bpm){
        if(tempo==bpm)return;
        tempo=bpm;score=null;
        if(spec.Style==11)InvalidateScene();
    }
    int[] score;
    LyricScene Plan(int index) => new(Lines, index, spec.Size,
        spec.Style!=11 ? spec.Style : index<0 ? 9 : (score??=Director.Score(Lines,tempo))[index], spec.Scale, spec.Reduce, spec.Quiet, spec.Ink, spec.Dpi);

    void Preplan()
    {
        if (queued || current == null || after != null || current.Index + 1 >= Lines.Length) return;
        int version = generation;
        queued = true;
        _ = Dispatcher.InvokeAsync(() =>
        {
            queued = false;
            // No lyric strings, tracks or old scenes captured by this request.
            if (version == generation && current != null && after == null && current.Index + 1 < Lines.Length)
                after = Plan(current.Index + 1);
            else if (current != null) Preplan();
        }, DispatcherPriority.Background);
    }

    void Select(int index)
    {
        generation++;
        var old = current;
        var previous = before;
        var next = after;
        current = next?.Index == index ? next : previous?.Index == index ? previous : Plan(index);
        before = old?.Index == index - 1 ? old : null;
        after = old?.Index == index + 1 ? old : null;
        reading.Content = null;
        reading.Visibility = Visibility.Collapsed;
        stage.Children.Clear();
        if (current.Overflow) Read(current.Text, Math.Clamp(spec.Size.Height * .058, 17, 42) * spec.Scale);
        else stage.Children.Add(current.Surface);
        AutomationProperties.SetName(this, string.IsNullOrWhiteSpace(current.Text) ? "Lyrics" : current.Text);
        Preplan();
    }

    public void Tick(double pos, Preferences p, Brush tint)
    {
        if (Lines.Length == 0 || ActualHeight < 2 || ActualWidth < 2 || !double.IsFinite(pos)) return;
        if (double.IsNaN(Lines[0].At))
        {
            if (reading.Content is TextBlock text) text.FontSize = Math.Clamp(ActualHeight * .065, 17, 42) * p.TextSize;
            return;
        }
        var next = (RenderSize, Lines[0].Caption ? 9 : p.Style, p.TextSize, p.Reduce, p.ReduceFlash, VisualTreeHelper.GetDpi(this).PixelsPerDip, tint);
        if (next != spec)
        {
            InvalidateScene();
            spec = next;
        }
        if (pos == position)
        {
            // The first pass can precede TextPointer layout. A paused seek must
            // acquire the same word mark as the identical timestamp in playback.
            current?.ResolvePendingCue(pos);
            return;
        }
        int index = Choreography.Find(Lines, pos);
        if (current?.Index != index) Select(index);
        position = pos;
        if (current.Overflow) return;
        double duration = index > 0 ? current.Transition(Lines[index].At - Lines[index - 1].At) : 0;
        if(Live)duration=Math.Min(duration,.16);
        double phase = duration > 0 ? Math.Clamp((pos - Lines[index].At) / duration, 0, 1) : 1;
        if (phase < 1)
        {
            before ??= Plan(index - 1);
            if (!before.Overflow && !before.Silent)
            {
                if (stage.Children.Count < 2) stage.Children.Insert(0, before.Surface);
                if (priorPose != before) { before.Pose(Math.BitDecrement(Lines[index].At)); priorPose=before; }
                before.Composite(phase, true, current.Reverse);
            }
            else phase = 1;
        }
        if (phase >= 1 && stage.Children.Count > 1) stage.Children.RemoveAt(0);
        if (priorPose == current) priorPose=null;
        current.Pose(pos);
        current.Composite(phase, false, current.Reverse);
        if (Lines[0].Caption && !p.Reduce && !p.ReduceFlash && index>=0 && index+1<Lines.Length &&
            Lines[index+1].Text.Length==0 && !current.Silent)
        {
            var amount = Math.Clamp((Lines[index+1].At-pos)/Math.Min(.22,current.Span*.24),0,1);
            current.Surface.Opacity *= amount*amount*(3-2*amount);
        }
    }
}
