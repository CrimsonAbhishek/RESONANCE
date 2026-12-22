using Microsoft.Win32;
using System.Threading;
using System.Windows.Controls.Primitives;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Automation;

public partial class Workspace : Window
{
    readonly Library db;
    readonly Player player;
    readonly static Brush Gold = new SolidColorBrush(Color.FromRgb(248, 203, 149));
    static Brush Ink(string hex) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    readonly Dictionary<string, Button> pages = [];
    string page = "", group = "", playlist = "", sort = "Title";
    List<Song> subset, online = [];
    bool consent;
    CancellationTokenSource scan, request;
    readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromMilliseconds(250) };
    readonly DispatcherTimer delay = new() { Interval = TimeSpan.FromMilliseconds(125) };
    Button run, mix, repeat;
    readonly Slider volume = new() { Width = 85, Maximum = 1 };
    readonly SemaphoreSlim thumbnails = new(3);
    readonly Dictionary<Guid, BitmapSource> cache = [];
    public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register("Columns", typeof(int), typeof(Workspace), new PropertyMetadata(4));
    public int Columns { get => (int)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
    static string Time(double t) => t >= 86400 ? $"{Math.Floor(t / 3600):N0} h" : TimeSpan.FromSeconds(Math.Max(0, t)).ToString(t >= 3600 ? @"h\:mm\:ss" : @"m\:ss");
    sealed record Row(Song Song, int Position, string Title, string Subtitle, bool Starred, bool Missing, bool Current)
    {
        public string Index => Current ? "▸" : (Position + 1).ToString("00");
        public string Duration => Missing ? "Missing" : Time(Song.Seconds);
        public string Heart => Starred ? "\uEB52" : "\uEB51";
        public string Album => Song.Remote?.Version ?? Song.Album;
        public Brush Tone => Missing ? Brushes.LightSalmon : Current ? Gold : Brushes.WhiteSmoke;
        public Visibility Local => Song.Remote == null ? Visibility.Visible : Visibility.Collapsed;
    }
    sealed record Tile(Song Song, string Title, string Subtitle, List<Song> Tracks, string Playlist = null)
    {
        public string Initial => Title.Length == 0 ? "♪" : StringInfo.GetNextTextElement(Title);
    }
    Button Add(Panel host, string label, Action action, bool primary = false)
    {
        var button = new Button
        {
            Content = label,
            Margin = new(2, 0, 2, 4),
            Padding = new(12, 4, 12, 4),
            Background = primary ? Gold : Ink("#2A2D30"),
            Foreground = primary ? Brushes.Black : Brushes.WhiteSmoke,
            FontSize = 13
        };
        button.Click += (_, _) => action(); host.Children.Add(button); return button;
    }
    Button ToolIcon(Panel host, string code, string label, Action action)
    {
        var b = Add(host, code, action); b.Background = Brushes.Transparent; b.ToolTip = label; b.FontFamily = new("Segoe MDL2 Assets");
        b.Width = 36; b.FontSize = 16; b.Padding = new(0); b.Margin = new(2, 0, 2, 0); AutomationProperties.SetName(b, label); return b;
    }
    void Section(string title) => Navigation.Children.Add(new TextBlock { Text = title, Margin = new(14, 20, 0, 9), FontSize = 10, FontWeight = FontWeights.Bold, Foreground = Ink("#95999D") });
    void Nav(string title, string icon)
    {
        var button = Add(Navigation, title, () => Go(title));
        var grid = new StackPanel { Orientation = Orientation.Horizontal };
        grid.Children.Add(new TextBlock { Text = icon, FontFamily = new("Segoe MDL2 Assets"), FontSize = 17, VerticalAlignment = VerticalAlignment.Center, Width = 32 });
        grid.Children.Add(new TextBlock { Text = title, FontSize = 14 });
        button.Content = grid; button.Height = 39; button.HorizontalContentAlignment = HorizontalAlignment.Left; button.ToolTip = title;
        button.Margin = new(0, 0, 0, 2); pages[title] = button;
    }
    internal Workspace(Player owner, Library library)
    {
        player = owner; db = library;
        InitializeComponent(); Resources.MergedDictionaries.Add(owner.Resources);
        Width = Math.Min(Width, SystemParameters.WorkArea.Width - 24); Height = Math.Min(Height, SystemParameters.WorkArea.Height - 24);
        TitleBar.MouseLeftButtonDown += (_, e) => { if (e.OriginalSource == TitleBar) { if (e.ClickCount == 2) Maximize(); else DragMove(); } };
        Add(Chrome, "Player", Close); ToolIcon(Chrome, "\uE921", "Minimise", () => WindowState = WindowState.Minimized);
        ToolIcon(Chrome, "\uE922", "Maximise", Maximize); ToolIcon(Chrome, "\uE8BB", "Close library", Close);
        Nav("Home", "\uE80F"); Nav("Discover", "\uE774");
        Section("COLLECTION"); Nav("Songs", "\uE8D6"); Nav("Albums", "\uE93C"); Nav("Artists", "\uE716"); Nav("Favourites", "\uEB51");
        Nav("Playlists", "\uE90B"); Nav("Recent", "\uE823"); Nav("Queue", "\uE8FD");
        Section("MANAGE"); Nav("Folders", "\uE8DA");
        mix = ToolIcon(Transport, "\uE8B1", "Shuffle", db.Mix);
        Button control(string id, string help, Action a) { var b = owner.TransportButton(id, help, a); Transport.Children.Add(b); return b; }
        control("prev", "Previous", () => Command("prev"));
        run = control("play", "Play or pause", () => Command("toggle")); run.Tag = "circle"; run.Background = Brushes.WhiteSmoke; run.Foreground = Brushes.Black; run.Width = run.Height = 42;
        control("next", "Next", () => Command("next"));
        repeat = ToolIcon(Transport, "\uE8EE", "Repeat", () => { db.Data.Repeat = (db.Data.Repeat + 1) % 3; db.Edit(); });
        ToolIcon(Right, "\uE8FD", "Queue", () => Go("Queue"));
        ToolIcon(Right, "\uE767", "Mute library", () => db.Volume = db.Volume > 0 ? 0 : .5);
        volume.Value = db.Volume; AutomationProperties.SetName(volume, "Library volume"); Right.Children.Add(volume);
        volume.ValueChanged += (_, _) => { if (Math.Abs(db.Volume - volume.Value) > .001) db.Volume = volume.Value; };
        Seek.AddHandler(Mouse.PreviewMouseUpEvent, new MouseButtonEventHandler((_, _) => db.Command("seek", Seek.Value)), true);
        Seek.PreviewKeyUp += (_, e) => { if (e.Key is Key.Left or Key.Right or Key.Home or Key.End) db.Command("seek", Seek.Value); };
        Results.MouseDoubleClick += (_, e) => { if (Ancestor<Button>(e.OriginalSource as DependencyObject) == null && Ancestor<ListBoxItem>(e.OriginalSource as DependencyObject)?.DataContext is Row row) Play(row); };
        Results.KeyDown += (_, e) => { if (Results.SelectedItem is Row r && e.Key == Key.Enter && Ancestor<Button>(e.OriginalSource as DependencyObject) == null) { Play(r); e.Handled = true; } };
        Find.TextChanged += (_, _) => { Hint.Visibility = Find.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; delay.Stop(); if (page == "Discover") { ResetSearch(); Message.Text = ""; Draw(); } else delay.Start(); };
        delay.Tick += (_, _) => { delay.Stop(); Draw(); };
        Find.KeyDown += (_, e) => { if (e.Key == Key.Enter && page == "Discover") { delay.Stop(); Search(); e.Handled = true; } };
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Close();
            else if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { Find.Focus(); Find.SelectAll(); e.Handled = true; }
            else if (Keyboard.Modifiers == ModifierKeys.Control && e.Key is Key.Space or Key.Right or Key.Left && !Find.IsKeyboardFocusWithin)
            {
                Command(e.Key == Key.Space ? "toggle" : e.Key == Key.Right ? "next" : "prev"); e.Handled = true;
            }
        };
        SizeChanged += (_, _) =>
        {
            Rail.Width = new(ActualWidth < 825 ? 166 : ActualWidth < 930 ? 184 : 202);
            volume.Width = ActualWidth < 900 ? 54 : 85;
            int n = Math.Clamp((int)((ActualWidth - Rail.Width.Value - 50) / 206), 2, 7);
            if (Columns != n) { Columns = n; if (IsLoaded) Draw(); }
        };
        Loaded += async (_, _) => { Go("Home"); clock.Start(); await db.CheckFiles(); };
        db.Changed += OnChange;
        clock.Tick += (_, _) => Tick();
        Closed += (_, _) => { scan?.Cancel(); request?.Cancel(); request?.Dispose(); request = null; consent = false; clock.Stop(); delay.Stop(); db.Changed -= OnChange; };
    }
    static T Ancestor<T>(DependencyObject o) where T : DependencyObject
    {
        while (o is Visual) { if (o is T t) return t; o = VisualTreeHelper.GetParent(o); }
        return null;
    }
    void OnChange() { if (page == "Discover") Tick(); else Draw(); }
    void Replay(object sender, RoutedEventArgs e) { if (Feature.DataContext is Tile t) { player.NativeMode(); db.Start(t.Song, t.Tracks); } }
    void Maximize() => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    bool? played;
    void Tick()
    {
        PlayingTitle.Text = db.CurrentSong?.Title ?? "Your library";
        PlayingBy.Text = db.CurrentSong is Song s ? (s.Remote != null ? "Audius · " : "") + s.Artist + "  /  " + db.Status : "Choose a track to begin";
        Thumb.Source = player.LibraryCover;
        PlayingBy.ToolTip = PlayingBy.Text;
        if (played != db.Requested) { played = db.Requested; run.Content = player.TransportGlyph(db.Requested ? "pause" : "play"); }
        var duration = db.Duration;
        Seek.IsEnabled = db.CanSeek && duration > 0; Seek.Maximum = Math.Max(1, duration);
        if (!Seek.IsMouseCaptureWithin) Seek.Value = db.Position;
        At.Text = Time(db.Position); Length.Text = Time(duration);
        if (!volume.IsMouseCaptureWithin) volume.Value = db.Volume;
        mix.Foreground = db.Data.Shuffle ? Gold : Brushes.LightGray; repeat.Foreground = db.Data.Repeat > 0 ? Gold : Brushes.LightGray;
        repeat.Content = db.Data.Repeat == 2 ? "\uE8ED" : "\uE8EE";
        repeat.ToolTip = new[] { "Repeat off", "Repeat all", "Repeat one" }[db.Data.Repeat];
    }
    void Command(string action)
    {
        if (db.Items.Count == 0 && db.Queue.Count == 0) { Message.Text = "Add music or select a track in Discover."; return; }
        player.NativeMode(); db.Command(action, 0); Tick();
    }
    internal void Go(string destination)
    {
        ResetSearch(); Find.Clear(); Message.Text = ""; subset = null; group = ""; playlist = ""; page = destination;
        Hint.Text = page == "Discover" ? "Search Audius and press Enter" : "Search tracks, artists or albums";
        foreach (var pair in pages)
        {
            pair.Value.Background = pair.Key == page ? Ink("#2C2925") : Brushes.Transparent;
            pair.Value.Foreground = pair.Key == page ? Gold : Ink("#C4C6C7");
        }
        Draw(); ScrollTop();
        if (player.AnimateWorkspace) Results.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(.45, 1, TimeSpan.FromMilliseconds(125)));
    }
    void ScrollTop() { if (Results.Items.Count > 0) Results.ScrollIntoView(Results.Items[0]); }
    List<Row> rows = [];
    internal static IEnumerable<Song> Match(IEnumerable<Song> all, string q) => q.Length == 0 ? all :
        all.Where(x => x.Title.Contains(q, StringComparison.OrdinalIgnoreCase) || x.Album.Contains(q, StringComparison.OrdinalIgnoreCase) || x.Artist.Contains(q, StringComparison.OrdinalIgnoreCase));
    void Draw()
    {
        if (page == "") return;
        Tick(); Options.Children.Clear(); Tools.Children.Clear();
        bool tiles = group == "" && page is "Albums" or "Artists" or "Playlists" or "Home";
        Feature.Visibility = Visibility.Collapsed;
        Heading.ToolTip = null; Heading.Text = group == "" ? (page == "Recent" ? "Recently played" : page) : group;
        if (group != "") Add(Tools, "Back", () => Go(page));
        Kicker.Text = page == "Discover" ? "POWERED BY AUDIUS" : page == "Queue" ? $"{db.Queue.Count}   IN QUEUE" : page == "Playlists" ? $"{db.Data.Lists.Count}   PLAYLISTS" : $"{db.Items.Count:N0}   TRACKS    /    {(int)db.Items.Sum(x => x.Seconds) / 60} MIN";
        Empty.Text = ""; Empty.Visibility = Visibility.Collapsed;
        string q = Find.Text.Trim();
        List<Song> ByIds(IEnumerable<Guid> ids) => ids.Where(db.ById.ContainsKey).Select(id => db.ById[id]).ToList();
        IEnumerable<Song> all = page switch
        {
            "Favourites" => db.Items.Where(x => db.Data.Stars.Contains(x.Id)),
            "Recent" => ByIds(db.Data.Recent),
            "Queue" => ByIds(db.Queue.Select(x => x.Song)),
            "Discover" => online,
            "Playlists" when playlist != "" && db.Data.Lists.ContainsKey(playlist) => ByIds(db.Data.Lists[playlist]),
            _ => subset?.Where(x => db.ById.ContainsKey(x.Id)).Select(x => db.ById[x.Id]) ?? db.Items
        };
        if (scan != null) Add(Options, "Cancel import", () => scan?.Cancel());
        else if (page is "Songs" or "Home" or "Folders")
        {
            Add(Tools, "Add files", () => Import(false)); Add(Tools, "+ Folder", () => Import(true), true);
        }
        if (page == "Folders")
        {
            Add(Tools, db.Data.Watch?"Monitoring on":"Monitor folders",()=>{db.Data.Watch=!db.Data.Watch;db.Edit();Draw();});
            foreach (var folder in db.Data.Folders)
            {
                var b = Add(Options, System.IO.Path.GetFileName(folder) + "  ···", () => FolderMenu(folder)); b.ToolTip = folder;
            }
            Add(Options, "Check files", async () => await db.CheckFiles());
            all = all.Where(x => db.Missing.Contains(x.Id)); Heading.Text = db.Missing.Count==0 ? "Folders" : $"Missing files  ·  {db.Missing.Count}";
        }
        if (page == "Discover")
        {
            Add(Tools, "Trending", () => { Find.Clear(); Search(); });
            Add(Tools, "Search songs", () => Search(), true);
            Add(Options, "Artists", () => Search("artists")); Add(Options, "Albums", () => Search("albums"));
            if (pageTitle != "") { Heading.Text = pageTitle; Heading.ToolTip = pageTitle; }
            if (more) Add(Options, "Load more", () => Search(scope, parentId, pageTitle, true), true);
            if (db.Connected) Add(Options, "Disconnect", Disconnect);
            Add(Options, "API terms", () => Link("https://audius.co/documents/ApiTerms.pdf"));
            Add(Options, "Privacy", () => Link("https://audius.co/documents/PrivacyPolicy.pdf"));
            if (!consent && !db.Connected) Message.Text = "Search sends your query to Audius. Artwork and streams use Audius network nodes. Review the terms and privacy policy before connecting.";
        }
        if (page == "Playlists")
        {
            if (playlist == "") { Add(Tools, "Import M3U", ImportPlaylist); Add(Tools, "New playlist", () => NamePlaylist(null), true); }
            else
            {
                Add(Options, "Export M3U8", ExportPlaylist); Add(Options, "Rename", () => NamePlaylist(playlist));
                Add(Options, "Delete playlist", () => Ask("Delete this playlist?", "Only the list is removed.", () => { db.Data.Lists.Remove(playlist); db.Edit(false); Go("Playlists"); }));
            }
        }
        if (page == "Queue") Add(Tools, db.Data.Restore ? "Resume on" : "Resume off", () => { db.Data.Restore = !db.Data.Restore; db.Edit(); });
        var filtered = page == "Discover" ? all : Match(all, q);
        if (tiles)
        {
            List<Tile> groups;
            if (page == "Playlists") groups = db.Data.Lists.Where(k => k.Key.Contains(q, StringComparison.OrdinalIgnoreCase) || Match(ByIds(k.Value), q).Any()).Select(k => new Tile(ByIds(k.Value).FirstOrDefault(), k.Key, k.Value.Count + (k.Value.Count == 1 ? " track" : " tracks"), ByIds(k.Value), k.Key)).ToList();
            else
            {
                var albums = filtered.GroupBy(x => page == "Artists" ? (x.Artist, "") : (x.Album, x.Artist));
                groups = albums.Select(g =>
                {
                    var t = g.First(); bool artist = page == "Artists";
                    string key = artist ? t.Artist : t.Album;
                    int releases = artist ? g.Select(x => x.Album).Distinct().Count() : 0;
                    return new Tile(t, string.IsNullOrWhiteSpace(key) ? artist ? "Unknown artist" : "Singles" : key, artist ? (releases + (releases == 1 ? " release  ·  " : " releases  ·  ") + g.Count() + (g.Count() == 1 ? " track" : " tracks")) : t.Artist + "  ·  " + g.Count() + (g.Count()==1?" track":" tracks"), g.ToList());
                }).OrderBy(t => t.Title).ToList();
                if (page == "Home")
                {
                    Heading.Text = "In rotation";
                    if (q == "" && ActualHeight > 645 && db.ById.TryGetValue(db.Data.Recent.FirstOrDefault(), out var last))
                    {
                        var featured = new Tile(last, last.Title, last.Artist + "   /   " + last.Album, [last]);
                        Feature.Visibility = Visibility.Visible; Feature.DataContext = featured;
                        Feature.Background = new LinearGradientBrush(Color.FromRgb(75, 53, 43), Color.FromRgb(27, 41, 44), 16);
                    }
                    var order = db.Data.Recent.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);
                    groups = groups.OrderBy(g => g.Tracks.Min(x => order.GetValueOrDefault(x.Id, 999))).Take(16).ToList();
                }
            }
            Results.ItemTemplate = (DataTemplate)Resources["TileRow"]; Results.ItemsSource = groups.Chunk(Columns).ToList();
        }
        else
        {
            if (page is "Songs" or "Favourites" or "Albums" or "Artists" or "Home")
            {
                Add(Tools, "Sort · " + sort, () => { sort = sort == "Title" ? "Artist" : sort == "Artist" ? "Album" : "Title"; Draw(); });
                filtered = filtered.OrderBy(x => sort == "Artist" ? x.Artist : sort == "Album" ? x.Album : x.Title);
            }
            rows = filtered.Select((x, i) => new Row(x, i, x.Title, x.Remote is Listing l ? l.Artist + "  ·  @" + l.Handle : x.Artist, db.Data.Stars.Contains(x.Id), db.Missing.Contains(x.Id), page == "Queue" && q == "" ? i == db.Cursor : db.CurrentSong?.Id == x.Id)).ToList();
            if (group != "")
            {
                Kicker.Text = page.ToUpperInvariant() + "    /    " + rows.Count + (rows.Count == 1 ? " TRACK" : " TRACKS") + "   ·   " + Time(rows.Sum(row => row.Song.Seconds));
                if (page == "Artists" && subset != null)
                {
                    var releases = subset.Where(x => db.ById.ContainsKey(x.Id) && !string.IsNullOrWhiteSpace(x.Album)).GroupBy(x => x.Album).OrderBy(x => x.Key).Take(50).ToArray();
                    if (releases.Length > 1)
                    {
                        Add(Options, "Browse releases", () => PopupMenu(Heading, releases.Select(g => (g.Key, (Action)(() => { Find.Text = g.Key; }))).ToList()));
                    }
                }
            }
            Results.ItemTemplate = (DataTemplate)Resources["SongRow"]; Results.ItemsSource = rows;
            if (rows.Count > 0 && page != "Folders") Add(Options, page == "Queue" ? "Play queue" : "Play all", () => Play(rows[0]), true);
        }
        if (Results.Items.Count == 0)
        {
            Empty.Visibility = Visibility.Visible;
            Empty.Text = page switch
            {
                "Discover" => "Search by title or artist, or explore trending tracks.",
                "Folders" => db.Data.Folders.Count==0?"Add a folder to follow changes while RESONANCE is open.":db.Data.Watch?"Monitoring folders while open. All tracks are available.":"No missing tracks. Turn on monitoring to follow new music.",
                "Playlists" when playlist == "" => "Create a playlist, then use the track menu to add music.",
                "Queue" => "Choose Play next or Add to queue from a track menu.",
                _ => db.Items.Count == 0 ? "Bring your music here. Add files or a folder to start listening." : q != "" ? "No matches. Try a shorter title, artist or album." : "No tracks here yet."
            };
        }
    }
    public bool ArtistsPage => page == "Artists";
    void RoundTile(object sender, SizeChangedEventArgs e)
    {
        var b = (Border)sender;
        var radius = ArtistsPage ? e.NewSize.Width / 2 : 8;
        b.Clip = new RectangleGeometry(new Rect(e.NewSize), radius, radius);
    }
    void Highlight(object sender, MouseEventArgs e)
    {
        var button = (Button)sender;
        if (player.AnimateWorkspace) button.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(button.IsMouseOver ? 1 : .94, TimeSpan.FromMilliseconds(140)));
    }
    void OpenTile(object sender, RoutedEventArgs e)
    {
        var t = (Tile)((Button)sender).DataContext;
        group = t.Title; subset = t.Tracks; playlist = t.Playlist ?? ""; Find.Clear(); Draw(); ScrollTop();
    }
    void Play(Row row)
    {
        if (row.Missing) { Message.Text = "This file is missing. Use Folders to relocate it."; return; }
        player.NativeMode();
        if (page == "Queue") db.PlayAt(Find.Text.Trim() == "" ? row.Position : db.Queue.Select((x, i) => (x, i)).Where(pair => Match(new[] { db.ById[pair.x.Song] }, Find.Text.Trim()).Any()).ElementAt(row.Position).i);
        else db.Start(row.Song, rows.Select(r => r.Song));
        Tick();
    }
}
