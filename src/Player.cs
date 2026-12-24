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
    double ambientStart, lastInput, noticeEnd, positionAt, position;
    bool keyboardNavigation;
    bool wide, fullscreen, ambient, locked, wasFull, changing, closing, hidden, dragging, suspended;
    Rect restore, compact;
    Point mouse;
    string screens = "";
    Window prefs;
    bool Reduce => p.Reduce;
    bool Theatre => ambient ? p.AmbientLyrics : p.Lyrics;
    readonly Discovery discovery = new(new LrcLib());
    LookupResult result;
    readonly TextBlock credit = Label("", 12);
    readonly StackPanel lyricButtons = new() { Orientation = Orientation.Horizontal };
    Button network, keep, styleButton;

    [STAThread]
    static void Main(string[] args)
    {
#if REVIEW
        if(args.Contains("--headless")){Environment.ExitCode=Headless();return;}
#endif
        if (CaptionPipe.Relay(args)) return;
        if (args.Contains("--portable")) Preferences.Root = Path.Combine(AppContext.BaseDirectory, "UserData");
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
#if REVIEW
 reviewing=true;
 Preferences.Root=Path.Combine(Environment.CurrentDirectory,"fixture-"+Guid.NewGuid());
#endif
        var window = new Player();
        app.Run(window);
    }
    public Player()
    {
        InitializeComponent(); _ = VectorField.Ready;
#if REVIEW
        p=new Preferences();
#else
        p = Preferences.Start();
#endif
        (a, b) = Palette.From(null); targetA = a; targetB = b;
        accent.Color = a;
        library = new Library(() => { if (!closing && p.Library) _ = Refresh(); }, Notice);
        Build();
        Loaded += async (_, _) =>
        {
            if (Height > SystemParameters.WorkArea.Height) { Height = SystemParameters.WorkArea.Height; Top = SystemParameters.WorkArea.Top; }
            StartBridge(); Layout(); Schedule(true); MotionStatus();
            SystemEvents.SessionSwitch += Session; SystemEvents.PowerModeChanged += Power;
#if REVIEW
            if (Environment.GetEnvironmentVariable("RESONANCE_RUN") is not ("isolation" or "tour121" or "stream" or "native" or "endurance" or "performance"))
#endif
            await Refresh();
#if REVIEW
 if(reviewing){await Review();return;}
#endif
            if (!Inactive) poll.Start();
        };
        poll.Tick += async (_, _) => await Refresh();
        SizeChanged += (_, _) => { CaptionBoundary(); Layout(); };
        DpiChanged += (_,_)=>Dispatcher.InvokeAsync(Layout);
        StateChanged += (_, _) => { if (IsLoaded) Sync(); };
        PreviewMouseMove += (_, e) =>
        {
            var pt = e.GetPosition(this);
            if ((pt - mouse).Length > 2) keyboardNavigation = false;
            if (ambient && Now - ambientStart > .7 && (pt - mouse).Length > 7) { Ambient(false); return; }
            if (!ambient) { Wake(); mouse = pt; } else if (Now - ambientStart < .7) mouse = pt;
        };
        PreviewMouseDown += (_, e) => { keyboardNavigation = false; if (ambient && Now - lastInput > .35 && !controls.IsMouseOver) { Ambient(false); e.Handled = true; } else Wake(); };
        PreviewKeyDown += Keys;
        Closing += (_, _) =>
        {
            closing = true; ResetBridge(); captionPipe?.Dispose(); captionPipe=null; StopSpeech(); setupCancel?.Cancel(); library.Close(); ++epoch; Schedule(false); poll.Stop(); media.Dispose(); StopArt();
            SystemEvents.SessionSwitch -= Session; SystemEvents.PowerModeChanged -= Power;
            discovery.Stop(); DropHalos(); sound.Dispose(); Save();
        };
    }

    void Build()
    {
        MakeScene();
        MakeDeck();
        var wait = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        empty.TextAlignment = TextAlignment.Center; empty.TextWrapping = TextWrapping.Wrap;
        wait.Children.Add(empty);
        network = TextButton("Enable online lyrics", AskOnline);
        wait.Children.Add(network); network.Margin = new(0, 16, 0, 0); network.HorizontalAlignment = HorizontalAlignment.Center;
        lyricPane.Children.Add(verses); lyricPane.Children.Add(wait);
        credit.Foreground = Muted; credit.Margin = new(6, 0, 8, 0);
        keep = TextButton("Keep offline", KeepCopy);
        styleButton = TextButton("Style", () => { section = "Lyrics"; OpenSettings(); });
        foreach (var item in new UIElement[] { credit, styleButton, TextButton("Studio", OpenStudio), keep }) lyricButtons.Children.Add(item);
        textMode = TextButton(TextModes[p.TextMode], () => Menu(textMode, TextModes, p.TextMode, ChooseText));
        textMode.ToolTip = "Text source · Automatic, Lyrics, Captions or Live AI";
        lyricButtons.Children.Insert(1,textMode);
        lyricButtons.HorizontalAlignment = HorizontalAlignment.Center; lyricButtons.VerticalAlignment = VerticalAlignment.Bottom;
        lyricPane.Children.Add(lyricButtons); verses.Margin = new(0, 0, 0, 46);
        message.TextWrapping = TextWrapping.Wrap; message.Background = Panel; message.Padding = new(14, 9, 14, 9);
        message.HorizontalAlignment = HorizontalAlignment.Center; message.VerticalAlignment = VerticalAlignment.Top;
        message.Margin = new(16, 76, 16, 0); message.Visibility = Visibility.Collapsed; root.Children.Add(message);
        UpdateTrack();
    }
    void Notice(string s) { message.Text = s; message.Visibility = Visibility.Visible; noticeEnd = Now + 3.5; }
    static void ShowEl(UIElement e, bool on) => e.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
    string offsetKey;
    void UpdateTrack()
    {
        var changed = track?.Key != media.Track?.Key || track?.Revision != media.Track?.Revision;
        track = media.Track; offsetKey = track?.Key;
        verses.SetTempo(track?.Tempo??0);
        title.Text = string.IsNullOrWhiteSpace(track?.Title) ? track == null ? "Ready to listen" : "Untitled" : track.Title;
        artist.Text = string.IsNullOrWhiteSpace(track?.Artist) ? track == null ? p.Library ? "Open Library to select a track" : "Start playback in a music app" : "Unknown artist" : track.Artist;
        album.Text = track?.Album ?? "";
        foreach (var t in new[] { title, artist, album }) t.ToolTip = t.Text;
        if (changed) { ResetBridge(); StopSpeech(); discovery.Stop(); StopArt(); verses.Reset([]); result=null; }
        ++coverRequest;
        manual = null;
        pendingOverride = track != null && track.Stream == null && File.Exists(ImageFile(track));
        if (pendingOverride) _ = ReadOverride(track, coverRequest);
        provenance = manual != null ? "Album override" : p.Library ? track?.Origin ?? "Local" : "Windows session"; fromNetwork = track?.Stream != null; SetArt(manual ?? track?.Art); Layout(); Discover();
    }
    bool Tagged => track != null && track.Stream == null && track.HasTags && !string.IsNullOrWhiteSpace(track.Artist) && !string.IsNullOrWhiteSpace(track.Title);
    void Discover(bool force = false)
    {
        if (closing || locked || suspended) return;
        CheckBridge();
        if (track?.Stream != null)
        {
            if (force || result?.Status != "Audius · lyrics unavailable") Receive(new([], "Audius · lyrics unavailable"));
            return;
        }
        if (!Equals(textMode.Content,TextModes[p.TextMode])) textMode.Content=TextModes[p.TextMode];
        var browser = !p.Library && BrowserSong.IsBrowser(media.Source);
        var canLookup = Tagged || browser && track != null && !string.IsNullOrWhiteSpace(track.Title);
        _ = discovery.Request(track, media.Duration, p.Online && canLookup, ResolveText, force, media.Source, p.TextMode,p.CaptionLanguage);
        if (!pendingOverride && manual == null) _ = artwork.Request(track, media.Duration, media.DecodeSize, p.OnlineArtwork && Tagged && (!browser || BrowserSong.Identify(track,media.Source)!=null), ArtResult, false, media.Source);
    }
    void Receive(LookupResult r)
    {
        if (Inactive) return;
        if (p.Online && p.SavePermitted && r.Storable && r.Raw != null && track != null)
        {
            try { Lyrics.Store(track, r.Raw, media.Duration); r = r with { Storable = false, Status = "LRCLIB · saved" }; }
            catch { Notice("Offline copy could not be saved"); }
        }
        result = r; verses.Reset(r.Lines);
        bool missing = r.Lines.Length == 0;
        empty.Text = missing ? MissingText(r.Status) : r.Status; ShowEl(empty, missing && !showingLive);
        network.Content = p.Online ? "Try again" : "Enable online lyrics";
        ShowEl(network, p.TextMode < 2 && missing && Tagged && (!BrowserSong.IsBrowser(media.Source) || BrowserSong.Identify(track,media.Source,p.TextMode==1)!=null) && !r.Status.StartsWith("Searching"));
        credit.Text = missing ? "" : r.Lines[0].Caption ? r.Status : double.IsNaN(r.Lines[0].At) ? "Unsynced lyrics" : "Synced lyrics";
        if(!missing && BrowserMode && r.Status.StartsWith("LRCLIB"))credit.Text="LRCLIB fallback";
        if(showingLive){credit.Text=previousText==""?"Waiting for captions":fromPipe?"Browser CC":"CC · observed";ShowEl(network,false);}
        credit.ToolTip = r.Status;
        if (r.Status.Contains("check video offset")) Notice("Check video timing · adjust This track in Lyrics");
        if (!missing && Theatre && double.IsNaN(r.Lines[0].At))
            Notice("No lyric timestamps available  ·  Scroll to read");
        ShowEl(keep, r.Storable && r.Raw != null);
        Layout();
    }
    void SetLyrics(Verse[] lines) => Receive(new(lines, lines.Length == 0 ? "No local lyrics" : "Local lyrics"));
    void AskOnline()
    {
        if (p.Online) { Discover(true); return; }
        if (!ConfirmWith(this, "Automatic lyrics", "Send the title, artist, album and duration of each track to LRCLIB when local lyrics are missing? You can turn this off in Lyrics.", "Enable")) return;
        p.Online = true; Save(); Discover(true);
    }
    void KeepCopy()
    {
        var r = result; var t = track; var length = media.Duration;
        if (t == null || r?.Raw == null || !r.Storable || !ConfirmWith(this, "Keep this track offline?", "Save an offline copy on this PC only if you have permission to store these lyrics. You can remove it in Lyrics.", "Save copy")) return;
        try { Lyrics.Store(t, r.Raw, length); if (track?.Key == t.Key) Discover(true); } catch { Notice("Could not save this copy"); }
    }
    void ImportLyrics()
    {
        if (track == null) { Notice("Select a music source first"); return; }
        var dlg = new OpenFileDialog { Filter = "Lyrics and captions|*.lrc;*.txt;*.srt;*.vtt;*.webvtt;*.sbv" }; var t = track; var length = media.Duration;
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            var ext=Path.GetExtension(dlg.FileName).ToLowerInvariant();
            if (ext == ".txt" && new FileInfo(dlg.FileName).Length<=1048576)
            {
                try { Captions.Read(dlg.FileName); ext=".vtt"; } catch (FormatException) { }
            }
            if (ext is ".lrc" or ".txt")
            {
                if (new FileInfo(dlg.FileName).Length > 262144) throw new FormatException();
                Lyrics.StoreImport(t, File.ReadAllText(dlg.FileName, new System.Text.UTF8Encoding(false, true)), length);
                if(track?.Key == t.Key) p.TextMode=0;
            }
            else
            {
                string label=Captions.Import(t,length,dlg.FileName);
                if(track?.Key == t.Key){p.CaptionLanguage=label; p.TextMode=Lyrics.LoadImport(t,length).Length>0?2:0;}
            }
            if (track?.Key == t.Key) { Save(); Discover(true); if(prefs!=null)RenderSettings(); }
        }
        catch { Notice("Check timestamps and encoding · lyrics 256 KB, subtitles 1 MB"); }
    }
    async void Command(string action, double value = 0)
    {
        if (!(action switch { "prev" => prev, "next" => next, "seek" => (Control)seek, _ => play }).IsEnabled) return;
        if (Inactive) return; int captured = epoch; var sourceId = p.Source;
        if (p.Library) { library.Command(action, value); await Refresh(); return; }
        var error = await media.Send(action, value);
        if (!CanFinish(captured) || p.Source != sourceId) return;
        if (!string.IsNullOrEmpty(error)) Notice(error);
        await Refresh();
    }
    void MotionStatus()
    {
        if (Reduce) Notice("Reduced motion on  ·  Press M to animate in RESONANCE");
        else if (p.Flow == 0) Notice("Canvas speed is zero  ·  Settings → Living Canvas");
    }
    void Save() { try { p.Save(Preferences.FileName); } catch { Notice("Settings could not be saved"); } }
    void ToggleLight() { p.Light = !p.Light; Apply(); if (p.Light && Reduce) Notice("Static light · Reduced motion is on in Accessibility"); }
    void ToggleLyrics() { if (ambient) { p.AmbientLyrics = !p.AmbientLyrics; Apply(); } else Present(p.Lyrics ? p.Presentation : 2); }
    void Apply() { Save(); Layout(); verses.InvalidateScene(); Sync(); Discover(); }
}
