using Microsoft.Win32;
public partial class Player
{
    static string[] modes = ["Album palette", "Flowing gradient", "Beat pulse", "Frequency", "Breathing", "Light trail", "Custom gradient", "Hybrid"];
    static string[] styles = ["Classic", "Karaoke", "Kinetic", "Floating", "Focus & blur", "Elastic", "Orbit", "Constellation", "Cascade", "Minimal fade"];
    StackPanel page;
    Edges preview;
    string section = "General";
    void OpenSettings()
    {
        if (prefs != null) { prefs.Activate(); return; }
        prefs = new Window { Owner = this, Title = "RESONANCE    /    Settings", Width = 720, Height = 586, MinWidth = 625, MinHeight = 440, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Ink("#151619"), Foreground = Brushes.White, FontFamily = FontFamily, Resources = Resources };
        var nav = new StackPanel { Width = 178, Margin = new(12, 20, 12, 12) };
        var logo = Label("  Preferences", 21, true); logo.Margin = new(0, 0, 0, 16); nav.Children.Add(logo);
        page = new() { Margin = new(26, 24, 26, 28) };
        var scroller = new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var grid = new DockPanel { Background = Ink("#17181B") }; var rail = new Border { Background = Ink("#101113"), Child = nav };
        DockPanel.SetDock(rail, Dock.Left); grid.Children.Add(rail); grid.Children.Add(scroller); prefs.Content = grid;
        void Select(string label)
        {
            section = label;
            foreach (var button in nav.Children.OfType<Button>())
            {
                button.Background = (string)button.Content == section ? Panel : Brushes.Transparent;
                button.Foreground = (string)button.Content == section ? accent : Brushes.White;
            }
            RenderSettings(); scroller.ScrollToTop();
        }
        foreach (var name in new[] { "General", "Appearance", "Music sources", "Lyrics", "Ambient lighting", "Artwork", "Audio analysis", "Displays", "Performance", "Accessibility", "About" })
        {
            var button = Btn(name, name, () => Select(name), false); button.FontSize = 14; nav.Children.Add(button);
        }
        Select(section);
        prefs.Closed += (_, _) => { prefs = null; preview = null; Apply(); Wake(); };
        prefs.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) prefs.Close(); };
        prefs.ShowDialog();
    }
    void RenderSettings()
    {
        page.Children.Clear(); preview = null;
        var heading = Label(section, 27, true); heading.Margin = new(0, 0, 0, 16); page.Children.Add(heading);
        void Hint(string text)
        {
            var l = Label(text, 14); l.TextWrapping = TextWrapping.Wrap; l.Foreground = Muted; l.Margin = new(0, 9, 0, 12); l.LineHeight = 21; page.Children.Add(l);
        }
        void ActionRow(string label, Action click)
        {
            var button = Btn(label, label, click, false); button.Background = Panel; button.Margin = new(0, 5, 0, 5); page.Children.Add(button);
        }
        void Change() { Save(); Layout(); verses.Reset(verses.Lines); Sync(); }
        void Add(string label, FrameworkElement field, Action reset)
        {
            NameOf(field, label); var back = Btn("\uE777", "Reset " + label, () => { reset(); Change(); RenderSettings(); }); back.FontSize = 12;
            var row = Pair(Label(label, 14), Row(field, back)); row.Margin = new(0, 5, 0, 5); page.Children.Add(row);
        }
        void Flag(string label, bool value, Action<bool> set, bool def = false)
        {
            var c = new CheckBox { IsChecked = value, VerticalAlignment = VerticalAlignment.Center, Padding = new(3) };
            c.Click += (_, _) => { set(c.IsChecked == true); Change(); }; Add(label, c, () => set(def));
        }
        void Range(string label, double value, double min, double max, double def, Action<double> set, double step = .01)
        {
            var bar = new Slider { Minimum = min, Maximum = max, Value = value, Width = 132, TickFrequency = step, IsSnapToTickEnabled = true, SmallChange = step, Foreground = accent };
            var n = Label(value.ToString("0.##"), 12); n.Width = 46; n.TextAlignment = TextAlignment.Right;
            bar.ValueChanged += (_, _) => { set(bar.Value); n.Text = bar.Value.ToString("0.##"); Layout(); };
            bar.LostMouseCapture += (_, _) => Change(); bar.KeyUp += (_, _) => Change(); NameOf(bar, label); Add(label, Row(bar, n), () => set(def));
        }
        void Pick(string label, string[] choices, int i, Action<int> set, int def = 0)
        {
            var c = new ComboBox { ItemsSource = choices, SelectedIndex = Math.Max(0, i), Width = 184, Padding = new(7), FontSize = 13 };
            c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0) { set(c.SelectedIndex); Change(); } }; Add(label, c, () => set(def));
        }
        void Entry(string label, string val, string def, Action<string> set)
        {
            var field = new TextBox { Text = val, Width = 183, MaxLength = 300, Padding = new(7) };
            field.LostKeyboardFocus += (_, _) => { try { set(field.Text.Trim()); Change(); } catch { field.Text = val; } };
            Add(label, field, () => set(def));
        }
        void Confirm(string prompt, Action run) { if (MessageBox.Show(prefs, prompt, "RESONANCE", MessageBoxButton.OKCancel) == MessageBoxResult.OK) run(); }
        void Replace(Preferences value) { sound.Dispose(); p = value; Apply(); RenderSettings(); }
        switch (section)
        {
            case "General":
                Hint("Ambient mode shows a clock and your music after inactivity. Set minutes to zero for manual activation only.");
                Range("Idle minutes", p.Idle, 0, 120, 0, x => p.Idle = (int)x, 1);
                Pick("Ambient shortcut", ["A", "F8", "F9"], p.Shortcut, x => p.Shortcut = x);
                Hint("Settings are stored on this PC. Exports include device IDs and the project URL.");
                ActionRow("Export settings", () =>
                {
                    var dlg = new SaveFileDialog { Filter = "JSON|*.json", FileName = "Resonance.json" };
                    if (dlg.ShowDialog(prefs) == true) try { p.Save(dlg.FileName); } catch { Hint("Export failed."); }
                });
                ActionRow("Import settings", () =>
                {
                    var dlg = new OpenFileDialog { Filter = "JSON|*.json" };
                    if (dlg.ShowDialog(prefs) == true) try { Replace(Preferences.Read(dlg.FileName)); } catch { Hint("Invalid settings. Your preferences are unchanged."); }
                });
                ActionRow("Restore defaults", () => Confirm("Reset all preferences?", () => Replace(new()))); break;
            case "Appearance":
                Range("Album tint", p.Tint, 0, 1, .65, x => p.Tint = x);
                Range("Type scale", p.TextSize, .7, 1.5, 1, x => p.TextSize = x);
                break;
            case "Music sources":
                var names = new[] { "" }.Concat(media.Sources).ToArray();
                Pick("Player", names.Select(x => x == "" ? "Automatic" : x).ToArray(), Array.IndexOf(names, p.Source), x => p.Source = names[x]);
                Hint("Windows supplies playback controls. If your selected app closes, RESONANCE follows the active session. Volume changes the selected Windows output."); break;
            case "Lyrics":
                if(p.Reduce) Hint("Reduced motion is on. Word highlights remain available in Karaoke.");
                Flag("Show lyrics", p.Lyrics, x => p.Lyrics = x);
                Pick("Animation", styles, p.Style, x => p.Style = x);
                Range("Offset in seconds", p.Offset, -30, 30, 0, x => p.Offset = x, .1);
                Hint("Import a UTF-8 LRC or text file from the lyrics pane. Karaoke uses supplied word times. A positive offset advances the lyrics.");
                Entry("Project URL", p.Contact, "", x => p.Contact = x);
                Hint("Optional LRCLIB lookup sends the track, artist, album, duration and your HTTPS project link on request. Use a public project URL you control. Online results stay in memory.");
                ActionRow("Clear imported lyrics", () => Confirm("Remove all local lyric copies?", () =>
                {
                    try { if (Directory.Exists(Preferences.Cache)) foreach (var f in Directory.GetFiles(Preferences.Cache, "*.lrc")) File.Delete(f); SetLyrics([]); } catch { Hint("Could not clear all files."); }
                })); break;
            case "Ambient lighting":
                if(p.Reduce) Hint("Static preview · Turn off Reduced motion in Accessibility to animate.");
                preview = new Edges { Height = 98, Background = Ink("#0B0C0E"), Margin = new(0, 0, 0, 12) };
                page.Children.Add(preview);
                Flag("Lighting", p.Light, x => p.Light = x);
                Flag("Desktop overlay", p.Desktop, x => p.Desktop = x);
                Flag("Hide over full screen", p.Suppress, x => p.Suppress = x, true);
                Pick("Effect", modes, p.Mode, x => p.Mode = x, 1);
                Range("Glow", p.Glow, 0, 1, .65, x => p.Glow = x);
                Range("Width", p.Thickness, 10, 300, 95, x => p.Thickness = x, 1);
                Range("Speed", p.Speed, 0, 3, .65, x => p.Speed = x);
                Flag("Soften corners", p.Round, x => p.Round = x, true);
                Flag("Top", p.Top, x => p.Top = x, true); Flag("Bottom", p.Bottom, x => p.Bottom = x, true); Flag("Left", p.Left, x => p.Left = x, true); Flag("Right", p.Right, x => p.Right = x, true);
                Entry("First colour", p.First, "#ED8559", x => { Preferences.Parse(x); p.First = x; });
                Entry("Second colour", p.Second, "#52C4B9", x => { Preferences.Parse(x); p.Second = x; }); break;
            case "Artwork":
                Flag("Slow drift", p.Motion, x => p.Motion = x, true); Flag("Pointer parallax", p.Parallax, x => p.Parallax = x);
                Hint("Artwork is supplied by your player and kept in memory. Rings indicate unavailable artwork."); break;
            case "Audio analysis":
                var devices = Sound.Devices();
                Pick("Output", devices.Values.ToArray(), Array.IndexOf(devices.Keys.ToArray(), p.Device), x => p.Device = devices.Keys.ElementAt(x));
                Hint("Reactive effects analyze the entire output, including other apps. No audio is stored. Current status · " + sound.Status);
                Range("Attack (s)", p.Attack, .01, 1, .04, x => p.Attack = x);
                Range("Release (s)", p.Release, .01, 3, .35, x => p.Release = x); break;
            case "Displays":
                var screensList = Screen.AllScreens;
                var ids = new[] { "" }.Concat(screensList.Select(Native.Key)).ToArray();
                Pick("Ambient screen", new[] { "Player display" }.Concat(screensList.Select((s, i) => $"{i + 1} · {s.Bounds.Width} × {s.Bounds.Height}")).ToArray(), Array.IndexOf(ids, p.Monitor), x => p.Monitor = ids[x]);
                int index = 0;
                foreach (var s in screensList)
                {
                    var d = p.For(Native.Key(s)); Hint($"Display {++index}    /    {s.Bounds.Width} × {s.Bounds.Height}");
                    Flag("Desktop lighting", d.Enabled, x => { d.Enabled = x; screens = ""; }, true);
                    Range("Brightness", d.Brightness, 0, 1, .8, x => d.Brightness = x);
                    Pick("Effect", new[] { "Use global" }.Concat(modes).ToArray(), d.Mode + 1, x => d.Mode = x - 1);
                }
                break;
            case "Performance":
                Pick("Rendering", ["Performance", "Balanced", "Quality"], p.Quality, x => p.Quality = x, 1);
                Hint("Performance caps scene updates near 30 Hz. Balanced targets 60 Hz. Quality follows the compositor up to 200 Hz. Desktop light updates are capped near 60 Hz."); break;
            case "Accessibility":
                Flag("Reduced motion", p.Reduce, x => p.Reduce = x, !SystemParameters.ClientAreaAnimation);
                Hint("Starts with your Windows preference. Turn off for animated lyrics, artwork motion and reactive lighting. This switch affects RESONANCE only.");
                Hint("Space     Play or pause\n←  →        Previous or next\nE              Change layout\nF11          Full screen\nG              Lighting\nL               Lyrics\n,                Preferences\nEsc           Leave full screen or settings"); break;
            default: Hint("RESONANCE    /    0.9.0\nMusic, made visible.\n\nWindows x64  ·  MIT\nBuilt with .NET, WPF and NAudio.\nOptional lyrics via LRCLIB.\n\nLocal first. No telemetry or startup service."); break;
        }
    }
}
