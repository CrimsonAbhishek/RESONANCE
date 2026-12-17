using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Automation;
using System.Diagnostics;
using Microsoft.Win32;
public partial class Player : Window
{
    static readonly Brush Muted = Ink("#B7B6B7"), Panel = Ink("#25262A");
    static SolidColorBrush Ink(string hex) => new(Preferences.Parse(hex));
    static void NameOf(DependencyObject o, string name) => AutomationProperties.SetName(o, name);
    static Button Btn(string text, string name, Action act, bool icon = true)
    {
        var b = new Button { Content = text, ToolTip = name, FontSize = icon ? 16 : 13, FontFamily = new(icon ? "Segoe MDL2 Assets" : "Segoe UI"), MinWidth = 36 };
        NameOf(b, name); b.Click += (_, _) => act(); return b;
    }
    public static TextBlock Label(string s, double size, bool bold = false) => new() { Text = s, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    static StackPanel Row(params UIElement[] items)
    {
        var r = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var i in items) r.Children.Add(i); return r;
    }
    static Grid Pair(UIElement a, UIElement b)
    {
        var g = new Grid(); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); Grid.SetColumn(b, 1); g.Children.Add(a); g.Children.Add(b); return g;
    }
    static void Fade(UIElement e, double target, double ms = 320)
    {
        e.BeginAnimation(OpacityProperty, new DoubleAnimation(e.Opacity, target, TimeSpan.FromMilliseconds(ms)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }
    Preferences p = new();
    Media media = new();
    Sound sound = new();
    Track track;
    Color a, b, targetA, targetB;
    SolidColorBrush accent = new(), wash = new(), wash2 = new();
    Grid body = new(), art = new(), copy = new(), controls = new(), header = new(), lyricPane = new(), clockPane = new();
    StackPanel info = new();
    Image cover = new() { Stretch = Stretch.Uniform };
    TextBlock title = Label("", 26, true), artist = Label("", 17), album = Label("", 14), clock = Label("", 82), date = Label("", 20), elapsed = Label("", 12), total = Label("", 12), empty = Label("", 18, true), message = Label("", 14), brand = Label("R E S O N A N C E", 11, true);
    Button play, next, prev, source, lighting, lyrics, expand, full, settings;
    Slider seek = new(), volume = new() { Width = 78, Maximum = 1, SmallChange = .02, LargeChange = .1 };
    Edges edges = new();
    VerseView verses = new() { ClipToBounds = true };
    List<Halo> halos = new();
    DispatcherTimer poll = new() { Interval = TimeSpan.FromMilliseconds(600) };
    Stopwatch timer = Stopwatch.StartNew();
    double Now => timer.Elapsed.TotalSeconds;
    double ambientStart, lastInput, lastFrame, noticeEnd, positionAt, position;
    bool wide, fullscreen, ambient, locked, wasFull, changing, closing, hidden, dragging, suspended;
    Rect restore, compact;
    Point mouse;
    string screens = "";
    Window prefs;
    bool Reduce => p.Reduce;
    [STAThread]
    static void Main(string[] args)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
#if REVIEW
 reviewing=true;
 Preferences.Root=Path.Combine(Environment.CurrentDirectory,"fixture");
#endif
        var window = new Player();
        app.Run(window);
    }
    public Player()
    {
        InitializeComponent();
        try { p = Preferences.Read(Preferences.FileName); } catch { }
        (a, b) = Palette.From(null); targetA = a; targetB = b;
        accent.Color = a;
        Build();
        Loaded += async (_, _) =>
        {
            if (Height > SystemParameters.WorkArea.Height) { Height = SystemParameters.WorkArea.Height; Top = SystemParameters.WorkArea.Top; }
            Layout(); CompositionTarget.Rendering += Frame;
            SystemEvents.SessionSwitch += Session; SystemEvents.PowerModeChanged += Power;
            await Refresh();
#if REVIEW
 if(reviewing){await Review();return;}
#endif
            if (!closing) poll.Start();
        };
        poll.Tick += async (_, _) => await Refresh();
        SizeChanged += (_, _) => Layout();
        PreviewMouseMove += (_, e) =>
        {
            var pt = e.GetPosition(this);
            if (ambient && Now - ambientStart > .7 && (pt - mouse).Length > 7) { Ambient(false); return; }
            if (!ambient) { Wake(); mouse = pt; } else if (Now - ambientStart < .7) mouse = pt;
        };
        PreviewMouseDown += (_, e) => { if (ambient && Now - lastInput > .35 && !controls.IsMouseOver) { Ambient(false); e.Handled = true; } else Wake(); };
        PreviewKeyDown += Keys;
        Closing += (_, _) =>
        {
            closing = true; poll.Stop(); CompositionTarget.Rendering -= Frame;
            SystemEvents.SessionSwitch -= Session; SystemEvents.PowerModeChanged -= Power;
            DropHalos(); sound.Dispose(); Save();
        };
    }
    void Build()
    {
        var bg = new RadialGradientBrush { Center = new(.18, .14), GradientOrigin = new(.18, .14), RadiusX = .94, RadiusY = .82 };
        bg.GradientStops.Add(new(Colors.Transparent, 0)); bg.GradientStops.Add(new(Color.FromArgb(0, 15, 15, 16), 1));
        root.Background = wash2; root.Children.Add(new Border { Background = bg });
        wash.Changed += (_, _) => bg.GradientStops[0].Color = wash.Color;
        root.Children.Add(body);
        foreach (var el in new FrameworkElement[] { art, copy, clockPane, lyricPane, controls, header }) body.Children.Add(el);
        root.Children.Add(edges);
        var mark = new System.Windows.Shapes.Path { Stroke = accent, StrokeThickness = 2.2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Data = Geometry.Parse("M1,10 L1,15 M6,5 L6,20 M11,1 L11,24 M16,7 L16,18 M21,10 L21,15"), Margin = new(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
        var logo = Row(mark, brand);
        header.Background = Brushes.Transparent;
        header.MouseLeftButtonDown += (_, e) => { if (!fullscreen && e.LeftButton == MouseButtonState.Pressed) DragMove(); };
        settings = Btn("\uE713", "Settings", OpenSettings);
        full = Btn("\uE740", "Full screen · F11", ToggleFull);
        expand = Btn("\uE8A7", "Switch player · E", Switch);
        header.Children.Add(Pair(logo, Row(Btn("\uE823", "Ambient · A", () => Ambient(true)), settings, expand, full, Btn("\uE921", "Minimize", () => WindowState = WindowState.Minimized), Btn("\uE8BB", "Close", Close))));
        art.Effect = new DropShadowEffect { BlurRadius = 36, ShadowDepth = 10, Opacity = .34 };
        art.Children.Add(cover);
        var motif = new Grid { ClipToBounds = true, Background = new SolidColorBrush(Color.FromArgb(32, 255, 255, 255)), Name = "motif" };
        for (int i = 0; i < 19; i++)
        {
            motif.Children.Add(new System.Windows.Shapes.Ellipse { Width = 126 + i * 4, Height = 126 + i * 4, Stroke = accent, StrokeThickness = 1.1, Opacity = .15 + i * .025, RenderTransform = new TranslateTransform(23 * Math.Sin(i * .25), 22 * Math.Cos(i * .25)) });
        }
        art.Children.Add(motif);
        copy.Children.Add(info); info.VerticalAlignment = VerticalAlignment.Center;
        artist.Foreground = accent; album.Foreground = Muted; artist.Margin = new(0, 4, 0, 0); album.Margin = new(0, 3, 0, 0);
        foreach (var el in new[] { title, artist, album }) info.Children.Add(el);
        var timeBox = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; timeBox.Children.Add(clock); timeBox.Children.Add(date); clockPane.Children.Add(timeBox); date.Foreground = accent;
        lyricPane.Children.Add(verses);
        empty.TextWrapping = TextWrapping.Wrap; empty.HorizontalAlignment = HorizontalAlignment.Center; lyricPane.Children.Add(empty);
        var actions = Row(Btn("Import LRC", "Import lyrics", ImportLyrics, false), Btn("LRCLIB", "Look up lyrics online", Lookup, false));
        actions.HorizontalAlignment = HorizontalAlignment.Center; actions.VerticalAlignment = VerticalAlignment.Bottom;
        lyricPane.Children.Add(actions); verses.Margin = new(0, 0, 0, 43);
        NameOf(seek, "Playback position"); NameOf(volume, "System output volume"); volume.ToolTip = "System output volume";
        seek.Foreground = volume.Foreground = accent;
        seek.PreviewMouseLeftButtonDown += (_, _) => dragging = true;
        seek.AddHandler(Mouse.PreviewMouseUpEvent, new MouseButtonEventHandler((_, _) => { if (dragging) { dragging = false; Command("seek", seek.Value); } }), true);
        seek.LostMouseCapture += (_, _) => dragging = false;
        seek.PreviewKeyUp += (_, _) => Command("seek", seek.Value);
        volume.ValueChanged += (_, _) => { if (!changing) sound.Volume = (float)volume.Value; };
        elapsed.Foreground = total.Foreground = Muted; elapsed.Margin = total.Margin = new(4, 0, 4, 0);
        prev = Btn("\uE892", "Previous · Left", () => Command("prev")); next = Btn("\uE893", "Next · Right", () => Command("next"));
        play = Btn("\uE768", "Play or pause · Space", () => Command("play")); play.Width = play.Height = 52; play.Background = Brushes.FloralWhite; play.Foreground = Ink("#151619"); play.FontSize = 21;
        play.Margin = new(14, 0, 14, 0);
        var transport = Row(prev, play, next); transport.HorizontalAlignment = HorizontalAlignment.Center;
        lighting = Btn("\uE706", "Lighting · G", ToggleLight);
        lyrics = Btn("\uE8BD", "Lyrics · L", ToggleLyrics);
        source = Btn("Automatic", "Media source", Sources, false); source.MaxWidth = 155; source.HorizontalAlignment = HorizontalAlignment.Left;
        var speaker = Label("\uE767", 15); speaker.FontFamily = new("Segoe MDL2 Assets"); speaker.Margin = new(0, 0, 8, 0); volume.Margin = new(0, 0, 8, 0); var bottom = Pair(source, Row(speaker, volume, lyrics, lighting));
        var deck = new StackPanel(); deck.Children.Add(seek); deck.Children.Add(Pair(elapsed, total)); deck.Children.Add(transport); deck.Children.Add(bottom);
        controls.Children.Add(deck);
        message.TextWrapping = TextWrapping.Wrap; message.Background = Panel; message.Padding = new(14, 9, 14, 9); message.HorizontalAlignment = HorizontalAlignment.Center; message.VerticalAlignment = VerticalAlignment.Top; message.Margin = new(16, 60, 16, 0); message.Visibility = Visibility.Collapsed;
        root.Children.Add(message);
        UpdateTrack();
    }
    void Notice(string s) { message.Text = s; message.Visibility = Visibility.Visible; noticeEnd = Now + 3; }
    static void ShowEl(UIElement e, bool on) => e.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
    void Layout()
    {
        double w = ActualWidth, h = ActualHeight; if (w < 50 || h < 50 || play == null) return;
        bool land = w >= 730 && h >= 450;
        double m = land ? w * .075 : Math.Min(34, w * .075), top = land ? 65 : 59, bottom = h - 152;
        void Box(FrameworkElement el, double x, double y, double width, double height)
        {
            el.HorizontalAlignment = HorizontalAlignment.Left; el.VerticalAlignment = VerticalAlignment.Top;
            el.Margin = new(Math.Max(0, x), Math.Max(0, y), 0, 0); el.Width = Math.Max(1, width); el.Height = Math.Max(1, height);
        }
        Box(header, 18, 8, w - 36, 40); ShowEl(brand, w >= 399); ShowEl(header, !ambient);
        double len = Math.Min(w - 2 * m, land ? 680 : 460);
        Box(controls, (w - len) / 2, bottom, len, 144);
        source.MaxWidth = Math.Max(70, len - 212); volume.Width = w < 390 ? 44 : 78;
        bool l = p.Lyrics;
        ShowEl(lyricPane, l); ShowEl(clockPane, ambient);
        ShowEl(art, land || !l); ShowEl(copy, !(ambient && l && !land));
        double available = bottom - top;
        if (land)
        {
            double side = Math.Min((w - 2 * m) * .46, available * .96);
            Box(art, m + (w * .39 - side) / 2, top + (available - side) / 2, side, side);
            double x = w * .535, r = w - m - x;
            double lead = ambient ? Math.Min(156, available * .33) : 0;
            Box(clockPane, x, top, r, lead);
            Box(copy, x, top + lead, r, l ? Math.Min(110, available * .28) : available - lead);
            Box(lyricPane, x, top + lead + Math.Min(110, available * .28), r, available - lead - Math.Min(110, available * .28));
        }
        else
        {
            double lead = ambient ? 98 : 0;
            Box(clockPane, m, top, w - 2 * m, lead);
            double side = Math.Max(1, Math.Min(w - 2 * m, available - 106 - lead));
            Box(art, (w - side) / 2, top + lead + Math.Max(0, (available - 106 - lead - side) / 2), side, side);
            Box(copy, m, l ? top + lead : bottom - 104, w - 2 * m, 100);
            Box(lyricPane, m, top + lead + (ambient ? 0 : 98), w - 2 * m, available - lead - (ambient ? 0 : 98));
        }
        bool multi = !l && title.Text.Length > 24; title.FontSize = (land && !l ? Math.Clamp(w * .041, 30, 62) : multi ? 20 : 25) * Math.Min(p.TextSize, land ? 1.5 : 1.13);
        title.TextWrapping = multi || land && !l ? TextWrapping.Wrap : TextWrapping.NoWrap; title.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; title.LineHeight = Math.Ceiling(title.FontSize * 1.24); title.MaxHeight = title.LineHeight * (multi || land && !l ? 2 : 1) + 1;
        artist.FontSize = land && !l ? Math.Clamp(w * .019, 18, 30) : 17;
        album.FontSize = land && !l ? Math.Clamp(w * .014, 14, 22) : 14;
        clock.FontSize = land ? Math.Clamp(h * .087, 44, 96) : 46;
        lighting.Foreground = p.Light ? accent : Brushes.White; lyrics.Foreground = l ? accent : Brushes.White;
    }
    void UpdateTrack()
    {
        track = media.Track;
        title.Text = string.IsNullOrWhiteSpace(track?.Title) ? track == null ? "Ready to listen" : "Untitled" : track.Title;
        artist.Text = string.IsNullOrWhiteSpace(track?.Artist) ? track == null ? "Start playing in a music app" : "Unknown artist" : track.Artist;
        album.Text = track?.Album ?? "Music, made visible.";
        foreach (var t in new[] { title, artist, album }) t.ToolTip = t.Text;
        if (!Reduce && cover.Source != null && track != null)
        {
            var old = new Image { Source = cover.Source, Stretch = Stretch.Uniform }; art.Children.Add(old);
            Fade(old, 0, 490); RemoveOld(old);
        }
        cover.Source = track?.Art; ShowEl(art.Children[1], cover.Source == null);
        if (!Reduce) { cover.BeginAnimation(OpacityProperty, null); cover.Opacity = 0; Fade(cover, 1, 520); }
        (targetA, targetB) = Palette.From(track?.Art);
        SetLyrics(track == null ? [] : Lyrics.Load(track)); Layout();
    }
    async void RemoveOld(Image old) { await Task.Delay(550); art.Children.Remove(old); }
    void SetLyrics(Verse[] v) { verses.Reset(v); empty.Text = track == null ? "Waiting for music" : "No lyrics for this track"; ShowEl(empty, v.Length == 0); }
    void ImportLyrics()
    {
        if (track == null) { Notice("Select a playing source first"); return; }
        var dlg = new OpenFileDialog { Filter = "Lyrics|*.lrc;*.txt" };
        var t = track;
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            if (new FileInfo(dlg.FileName).Length > 262144) throw new FormatException();
            Lyrics.Store(t, File.ReadAllText(dlg.FileName)); if (track == t) SetLyrics(Lyrics.Load(t));
        }
        catch { Notice("Unable to import · choose UTF-8 lyrics under 256 KB"); }
    }
    async void Lookup()
    {
        if (track == null) { Notice("Select a playing source first"); return; }
        var t = track;
        try { var v = Lyrics.Parse(await Lyrics.Fetch(t, media.Duration, p.Contact)); if (t == track) { SetLyrics(v); Notice("Lyrics via LRCLIB"); } }
        catch (InvalidOperationException e) { Notice(e.Message); }
        catch { Notice("LRCLIB unavailable · local lyrics retained"); }
    }
    void Sources()
    {
        var menu = new ContextMenu();
        foreach (var id in new[] { "" }.Concat(media.Sources))
        {
            var item = new MenuItem { Header = id == "" ? "Automatic" : id, IsChecked = id == p.Source };
            item.Click += (_, _) => { p.Source = id; Save(); }; menu.Items.Add(item);
        }
        menu.PlacementTarget = source; menu.IsOpen = true;
    }
    async void Command(string action, double value = 0)
    {
        if (!(action switch { "prev" => prev, "next" => next, "seek" => (Control)seek, _ => play }).IsEnabled) return;
        await media.Send(action, value); if (media.Error != "") Notice(media.Error); await Refresh();
    }
    void Save() { try { p.Save(Preferences.FileName); } catch { Notice("Settings could not be saved"); } }
    void ToggleLight() { p.Light = !p.Light; Apply(); if(p.Light && Reduce) Notice("Static light · Reduced motion is on in Accessibility"); }
    void ToggleLyrics() { p.Lyrics = !p.Lyrics; Apply(); if (!Reduce) { var pane = p.Lyrics ? lyricPane : art; pane.BeginAnimation(OpacityProperty, null); pane.Opacity = 0; Fade(pane, 1); } }
    void Apply() { Save(); Layout(); verses.Reset(verses.Lines); screens = ""; Sync(); }
}
