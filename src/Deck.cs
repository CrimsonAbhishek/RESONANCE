using System.Windows.Controls.Primitives;
using System.Windows.Data;
using Shape = System.Windows.Shapes.Path;
public partial class Player
{
    readonly Dictionary<string, Geometry> glyphs = new();
    static readonly Dictionary<string, string> paths = new()
    {
        ["play"] = "M6 3 L21 12 6 21 Z",
        ["pause"] = "M5 4H10V20H5Z M14 4H19V20H14Z",
        ["prev"] = "M3 4H6V20H3Z M21 4L7 12 21 20Z",
        ["next"] = "M18 4H21V20H18Z M3 4L17 12 3 20Z",
        ["lyric"] = "M4 3H20Q22 3 22 5V16Q22 18 20 18H11L6 22V18H4Q2 18 2 16V5Q2 3 4 3 M7 9H17 M7 13H13",
        ["light"] = "M12 1V4 M12 20V23 M1 12H4 M20 12H23 M4 4L6.5 6.5 M17.5 17.5L20 20 M4 20L6.5 17.5 M17.5 6.5L20 4 M17 12A5 5 0 1 1 7 12A5 5 0 1 1 17 12",
        ["vol"] = "M3 9H7L12 5V19L7 15H3Z M16 9Q19 12 16 15 M19 5Q25 12 19 19",
        ["full"] = "M3 9V3H9 M15 3H21V9 M21 15V21H15 M9 21H3V15",
        ["resize"] = "M3 7H17V21H3Z M8 3H21V16",
        ["mode"] = "M3 4H21V17H3Z M8 21H16",
        ["gear"] = "M2 6H7 M12 6H22 M2 17H13 M18 17H22 M12 6A2.5 2.5 0 1 1 7 6A2.5 2.5 0 1 1 12 6 M18 17A2.5 2.5 0 1 1 13 17A2.5 2.5 0 1 1 18 17",
        ["x"] = "M5 5L19 19 M5 19L19 5",
        ["min"] = "M4 12H20",
        ["stream"] = "M3 8V16 M8 4V20 M13 7V17 M18 3V21 M23 10V14",
        ["down"] = "M5 9L12 16 19 9",
        ["dots"] = "M3 12H4 M11.5 12H12.5 M20 12H21"
    };
    FrameworkElement Glyph(string id, double size)
    {
        if (!glyphs.TryGetValue(id, out var geo)) { geo = Geometry.Parse(paths[id]); geo.Freeze(); glyphs[id] = geo; }
        var line = new Shape { Data = geo, StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeThickness = id == "dots" ? 3.4 : 1.7 };
        line.SetBinding(id is "play" or "pause" or "prev" or "next" ? Shape.FillProperty : Shape.StrokeProperty, new Binding("Foreground") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1) });
        var grid = new Canvas { Width = 24, Height = 24 }; grid.Children.Add(line);
        return new Viewbox { Width = size, Height = size, Child = grid };
    }
    Button Symbol(string id, string name, Action action, double size = 19)
    {
        var button = Btn("", name, action, false); button.Content = Glyph(id, size); button.Padding = new(0); button.Width = button.Height = 36; return button;
    }
    static Button TextButton(string text, Action action)
    {
        var b = Btn(text, text, action, false); b.Padding = new(13, 4, 13, 4); b.Background = new SolidColorBrush(Color.FromArgb(24, 255, 255, 255)); b.Margin = new(2); return b;
    }
    readonly Grid timeline = new();
    readonly TextBlock sourceLabel = Label("Source", 12, true);
    readonly Border tabShell = new(), logo = new();
    readonly Button[] nav = new Button[4];
    readonly string[] names = ["Album", "Cinema", "Lyrics", "Ambient"];
    Button soundButton, close, min;
    readonly Grid sliderPanel = new();
    Popup popup;
    bool? lastPlay;
    double iconScale;
    void PlaybackIcon(bool playing, double size)
    {
        if (playing == lastPlay && size == iconScale) return;
        lastPlay = playing; iconScale = size; play.Content = Glyph(playing ? "pause" : "play", size);
    }
    void SetSource()
    {
        var name = p.Library ? (track?.Stream == null ? "Library" : "Audius") : media.FriendlySource(media.Source);
        sourceLabel.Text = name == "" ? "Source" : name;
        source.ToolTip = media.Error != "" ? media.Error : "Media source  ·  " + sourceLabel.Text;
    }
    void MakeDeck()
    {
        var sign = new Shape { Stroke = accent, StrokeThickness = 2.6, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, Data = Geometry.Parse("M2,10V16 M8,6V20 M14,1V25 M20,8V18 M26,10V16"), Margin = new(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
        logo.Child = Row(sign, brand);
        header.Background = Brushes.Transparent;
        header.MouseLeftButtonDown += (_, e) => { if (!fullscreen && e.LeftButton == MouseButtonState.Pressed) DragMove(); };
        foreach (var el in new FrameworkElement[] { logo, tabShell, tools, marker }) header.Children.Add(el);
        for (int i = 0; i < names.Length; i++)
        {
            int k = i; var tab = TextButton(names[k], () => Present(k)); tab.Margin = new(0); tab.Tag = "tab"; tab.Height = 33; tab.FontWeight = FontWeights.Medium;
            choices.Add(tab); tabs.Children.Add(tab);
        }
        tabShell.Child = tabs; tabShell.Background = Glass(164); tabShell.Padding = new(4); tabShell.CornerRadius = new(24); tabShell.BorderBrush = Hairline; tabShell.BorderThickness = new(1);
        settings = Symbol("gear", "Preferences  ·  ,", OpenSettings);
        full = Symbol("full", "Full screen  ·  F11", ToggleFull);
        expand = Symbol("resize", "Switch size  ·  E", Switch);
        compactMode = Symbol("mode", "Presentation", () => Menu(compactMode, names, Theatre ? 2 : p.Presentation, Present));
        close = Symbol("x", "Close", Close, 17); min = Symbol("min", "Minimize", () => WindowState = WindowState.Minimized, 17);
        foreach (var button in new[] { compactMode, settings, expand, full, min, close }) tools.Children.Add(button);
        fit = TextButton("Show original", () => Menu(fit, CinemaNames, p.Cinema, CinemaMode));
        body.Children.Add(fit);
        controls.Children.Add(capsule); capsule.Child = deck; capsule.Background = Glass(217); capsule.BorderThickness = new(1); capsule.BorderBrush = Hairline;
        prev = Symbol("prev", "Previous  ·  Left", () => Command("prev")); next = Symbol("next", "Next  ·  Right", () => Command("next"));
        play = Symbol("play", "Play or pause  ·  Space", () => Command("toggle"));
        play.Tag = "circle"; play.Background = Ink("#FAF7F0"); play.Foreground = Ink("#101114");
        lighting = Symbol("light", "Player lighting  ·  G", ToggleLight);
        lyrics = Symbol("lyric", "Lyric Theatre  ·  L", ToggleLyrics);
        source = Btn("", "Media source", Sources, false); source.Padding = new(3, 0, 3, 0); sourceLabel.Margin = new(5, 0, 5, 0); sourceLabel.Height = 24; sourceLabel.Padding = new(0, 3, 0, 0);
        source.Content = Row(Glyph("stream", 16), sourceLabel, Glyph("down", 12));
        soundButton = Symbol("vol", "Output volume", VolumePopup);
        NameOf(seek, "Playback position"); NameOf(volume, "Windows output volume");
        seek.Foreground = volume.Foreground = accent;
        volume.ValueChanged += (_, _) => { if (!changing) { if (p.Library) library.Volume = volume.Value; else sound.Volume = (float)volume.Value; } };
        seek.PreviewMouseLeftButtonDown += (_, _) => dragging = true;
        seek.AddHandler(Mouse.PreviewMouseUpEvent, new MouseButtonEventHandler((_, _) => { if (dragging) { dragging = false; Command("seek", seek.Value); } }), true);
        seek.LostMouseCapture += (_, _) => { if (dragging) { dragging = false; Command("seek", seek.Value); } };
        seek.PreviewKeyUp += (_, e) => { if (e.Key is Key.Left or Key.Right or Key.Home or Key.End) Command("seek", seek.Value); };
        elapsed.Foreground = total.Foreground = Ink("#D7D6D8"); total.TextAlignment = TextAlignment.Right;
        foreach (var el in new FrameworkElement[] { seek, elapsed, total }) timeline.Children.Add(el);
        foreach (var el in new FrameworkElement[] { prev, play, next, timeline, source, lighting, lyrics, soundButton }) deck.Children.Add(el);
    }
    static readonly Brush Hairline = new SolidColorBrush(Color.FromArgb(42, 255, 255, 255));
    double PlaceDeck(double w, double h, bool big)
    {
        double factor = big ? Math.Clamp(Math.Min(h / 790, w / 910), .91, 1.45) : 1;
        bool thin = w < 410;
        Box(header, 0, 0, w, 78);
        Box(logo, big ? 28 : 20, big ? 18 : 10, 175, 40); ShowEl(brand, w >= 435); ShowEl(logo, !(Theatre && w >= 1050 && !ambient));
        ShowEl(tabShell, w >= 950); ShowEl(compactMode, w < 950);
        tabShell.HorizontalAlignment = HorizontalAlignment.Center; tabShell.VerticalAlignment = VerticalAlignment.Top; tabShell.Margin = new(0, 17, 0, 0);
        var buttons = new[] { compactMode, settings, expand, full, min, close };
        double tw = buttons.Count(btn => btn.Visibility == Visibility.Visible) * 36;
        Box(tools, w - tw - (big ? 20 : 10), big ? 19 : 12, tw, 38); int i = 0;
        foreach (var btn in buttons) if (btn.Visibility == Visibility.Visible) Box(btn, i++ * 36, 0, 36, 36);
        double width = big ? Math.Min(w - 68, 870 * factor) : Math.Min(w - 32, 502), dh = big ? 82 * factor : 125;
        double inset = big ? Math.Max(24, h * .04) : 18;
        bool plain = (!big && p.Presentation == 0 && !Theatre && !ambient) || signature;
        capsule.Background = plain ? Brushes.Transparent : Glass(192);
        capsule.BorderThickness = plain ? new Thickness(0) : new Thickness(1);
        Box(controls, (w - width) / 2, h - inset - dh, width, dh);
        capsule.CornerRadius = new(big ? dh * .5 : 34);
        double size = big ? 58 * factor : 53, center = big ? 111 * factor : width * .5 - 1, cy = big ? dh * .5 - 1 : 78;
        Box(play, center - size / 2, cy - size / 2, size, size);
        PlaybackIcon(p.Library ? library.Requested : media.Playing, big ? 26 * factor : 23);
        double sep = big ? 57 * factor : 54;
        prev.Content = Glyph("prev", 21 * factor); next.Content = Glyph("next", 21 * factor);
        Box(prev, center - sep - 20 * factor, cy - 20 * factor, 40 * factor, 40 * factor); Box(next, center + sep - 20 * factor, cy - 20 * factor, 40 * factor, 40 * factor);
        double tx = big ? 205 * factor : 20, ty = big ? cy - 18 : 6, tl = big ? width - tx - 251 * factor : width - 42;
        if (big && tl < 200) { tx = 198 * factor; tl = width - tx - 152 * factor; }
        bool small = big && width - tx - tl < 200 * factor;
        Box(timeline, tx, ty, tl, 36);
        double clockSpace = big ? 57 * factor : 42;
        elapsed.FontSize = total.FontSize = big ? 12 * factor : 11;
        Box(elapsed, 0, 3, clockSpace, 30); Box(total, tl - clockSpace, 3, clockSpace, 30); Box(seek, clockSpace, 4, Math.Max(20, tl - clockSpace * 2), 28);
        ShowEl(source, !small); ShowEl(lyrics, big || !thin);
        if (big)
        {
            sourceLabel.FontSize = Math.Clamp(12 * factor, 12, 15); sourceLabel.MaxWidth = Math.Max(38, 99 * factor - 48);
            Box(source, width - 239 * factor, cy - 19, 99 * factor, 38);
            Box(soundButton, width - 139 * factor, cy - 20 * factor, 38 * factor, 40 * factor);
            Box(lyrics, width - 99 * factor, cy - 20 * factor, 38 * factor, 40 * factor);
            Box(lighting, width - 59 * factor, cy - 20 * factor, 38 * factor, 40 * factor);
        }
        else
        {
            bool iconOnly = width < 393; ShowEl(sourceLabel, !iconOnly);
            sourceLabel.FontSize = 12; sourceLabel.MaxWidth = 43;
            Box(source, 10, cy - 18, iconOnly ? 43 : 91, 36);
            Box(soundButton, iconOnly ? 48 : 95, cy - 18, 36, 36);
            Box(lyrics, width - 90, cy - 18, 36, 36); Box(lighting, width - 52, cy - 18, 36, 36);
        }
        if (big) ShowEl(sourceLabel, true);
        if (small) { ShowEl(source, true); ShowEl(sourceLabel, false); Box(source, width - 193 * factor, cy - 18, 42, 36); Box(timeline, tx - 8, ty, tl - 46, 36); Box(total, tl - clockSpace - 46, 3, clockSpace, 30); seek.Width = Math.Max(30, tl - clockSpace * 2 - 46); }
        foreach (var btn in new[] { lyrics, soundButton, lighting }) btn.Content = Glyph(btn == lyrics ? "lyric" : btn == lighting ? "light" : "vol", 20 * factor);
        Box(fit, w >= 1060 ? w * .5 + 158 : w - 153, w >= 1060 ? 21 : big ? 61 : 59, 132, 34); fit.Background = Glass(193);
        return dh + inset + 6;
    }
    void PlaceSignature(double x, double y, double width, double scale)
    {
        Box(controls, x - 3, y, width + 6, 155 * scale);
        Box(timeline, 0, 0, width, 52);
        Box(seek, 0, 0, width, 24);
        elapsed.FontSize = total.FontSize = 12 * scale + 2;
        Box(elapsed, 2, 20, 80, 31); Box(total, width - 80, 20, 80, 31);
        double size = Math.Min(width * .164, 65 * scale), cy = 49 + size * .72;
        double gap = Math.Min(width * .145, size * .83);
        Box(play, gap, cy - size * .5, size, size);
        PlaybackIcon(p.Library ? library.Requested : media.Playing, size * .43);
        Box(prev, 0, cy - 21, 40, 42); Box(next, gap * 2 + size - 36, cy - 21, 40, 42);
        double edge = width - 5, btn = Math.Min(42, width * .10);
        Box(lighting, edge - btn, cy - 21, btn, 42); Box(lyrics, edge - 2 * btn, cy - 21, btn, 42); Box(soundButton, edge - 3 * btn, cy - 21, btn, 42);
        sourceLabel.FontSize = 12; sourceLabel.MaxWidth = 54; ShowEl(sourceLabel, width > 420); double sourceWidth = width > 420 ? 102 : 43;
        Box(source, edge - 3 * btn - sourceWidth - 4, cy - 19, sourceWidth, 38);
    }
    void SelectSource()
    {
        SwitchProvider(false); media.Select(p.Source); discovery.Stop(); StopArt(); Save(); _ = Refresh();
    }
    void Sources()
    {
        var ids = new[] { "" }.Concat(media.Sources).ToArray();
        Menu(source, new[] { "RESONANCE Library" }.Concat(ids.Select(x => x == "" ? "External media sessions" : media.FriendlySource(x, true))).ToArray(), p.Library ? 0 : 1 + Array.IndexOf(ids, p.Source), i => { if (i == 0) OpenLibrary(); else { p.Source = ids[i - 1]; SelectSource(); } });
    }
    void Fly(FrameworkElement target, FrameworkElement child, PlacementMode where)
    {
        if (popup != null) popup.IsOpen = false;
        var shell = new Border { Resources = Resources, Background = Ink("#202126"), CornerRadius = new(16), BorderThickness = new(1), BorderBrush = Hairline, Padding = new(8), Child = child };
        popup = new Popup { PlacementTarget = target, Placement = where, Child = shell, StaysOpen = false, AllowsTransparency = true, PopupAnimation = Reduce ? PopupAnimation.None : PopupAnimation.Fade };
        popup.Closed += (_, _) => { shell.Child = null; Wake(); };
        popup.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { popup.IsOpen = false; target.Focus(); e.Handled = true; } };
        popup.IsOpen = true;
    }
    void Menu(FrameworkElement target, string[] options, int index, Action<int> set)
    {
        var list = new StackPanel { MinWidth = Math.Max(175, target.ActualWidth - 18) };
        for (int i = 0; i < options.Length; i++)
        {
            int k = i; var item = TextButton(options[k], () => { popup.IsOpen = false; set(k); }); item.MaxWidth = 310;
            item.Background = i == index ? Panel : Brushes.Transparent; item.Foreground = i == index ? accent : Brushes.White;
            list.Children.Add(item);
        }
        Fly(target, new ScrollViewer { MaxHeight = 390, Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, target == source ? PlacementMode.Top : PlacementMode.Bottom);
    }
    void VolumePopup()
    {
        if (volume.Parent is System.Windows.Controls.Panel old) old.Children.Remove(volume);
        volume.Width = 158; var stack = new StackPanel { Margin = new(10) };
        stack.Children.Add(Label(p.Library ? "Library volume" : "Windows output", 13, true)); stack.Children.Add(volume);
        Fly(soundButton, stack, PlacementMode.Top);
    }
}
