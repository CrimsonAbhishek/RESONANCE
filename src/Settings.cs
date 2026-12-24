using Microsoft.Win32;
public partial class Player
{
    static string[] modes = ["Aurora", "Traveling light", "Album spectrum", "Beat pulse", "Audio spectrum", "Cinematic breathing", "Meteor trail", "Custom gradient", "Hybrid reactive"];
    LivingCanvas canvasPreview;
    TextBlock artStatus, waitingArt;
    Image artPreview;
    static string[] styles = ["Editorial", "Karaoke", "Kinetic", "Floating", "Focus and depth", "Elastic", "Orbit", "Constellation", "Cascade", "Minimal Cinema", "Dimensional", "Automatic Director"];
    StackPanel page;
    Edges preview;
    VerseView lyricPreview;
    string section = "General";
    internal static Verse[] Sample() => Lyrics.Parse("[00:00]Shadows turn to gold\n[00:02]<00:02>A <00:02.4>quiet <00:03>kind <00:03.3>of <00:03.6>light\n[00:04]Morning at the waterline");
    internal static bool ConfirmWith(Window parent, string title, string body, string accept)
    {
        var dialog = new Window { Title = title, Owner = parent, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Resources = parent.Resources, Background = Ink("#1C1C21"), Foreground = Brushes.White, Width = 380, SizeToContent = SizeToContent.Height, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var panel = new StackPanel { Margin = new(26) };
        panel.Children.Add(Label(title, 20, true));
        panel.Children.Add(new TextBlock { Text = body, TextWrapping = TextWrapping.Wrap, Foreground = Muted, Margin = new(0, 14, 0, 22), LineHeight = 21, FontSize = 14 });
        var ok = TextButton(accept, () => dialog.DialogResult = true); ok.Background = Brushes.AntiqueWhite; ok.Foreground = Panel;
        var cancel = TextButton("Cancel", () => dialog.DialogResult = false); cancel.IsCancel = true;
        var actions = Row(cancel, ok); actions.HorizontalAlignment = HorizontalAlignment.Right; panel.Children.Add(actions);
        dialog.Content = new Border { Child = panel, BorderBrush = Hairline, BorderThickness = new(1) }; return dialog.ShowDialog() == true;
    }
    void OpenSettings()
    {
        if (prefs != null) { prefs.Activate(); return; }
        prefs = new Window { Owner = this, Title = "RESONANCE    /    Preferences", Width = Math.Min(850, SystemParameters.WorkArea.Width), Height = Math.Min(676, SystemParameters.WorkArea.Height), MinWidth = 670, MinHeight = 445, WindowStyle = WindowStyle.None, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Ink("#15161A"), Foreground = Brushes.White, FontFamily = FontFamily, Resources = Resources };
        System.Windows.Shell.WindowChrome.SetWindowChrome(prefs, new() { CaptionHeight = 0, CornerRadius = new(0), GlassFrameThickness = new(0), ResizeBorderThickness = new(5) });
        var nav = new StackPanel { Width = 188, Margin = new(11, 0, 11, 12) };
        page = new() { Margin = new(34, 12, 34, 40) };
        var scroller = new ScrollViewer { Content = page, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var grid = new DockPanel { Background = Ink("#15161A") };
        var rail = new Border { Background = Ink("#101115"), Child = new ScrollViewer { Content = nav, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };
        var top = Pair(Label("   R E S O N A N C E     /     PREFERENCES", 11, true), Symbol("x", "Close preferences", () => prefs.Close()));
        top.Height = 55; top.Margin = new(12, 2, 14, 6); top.Background = Brushes.Transparent;
        top.MouseLeftButtonDown += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed) prefs.DragMove(); };
        DockPanel.SetDock(top, Dock.Top); grid.Children.Add(top);
        DockPanel.SetDock(rail, Dock.Left); grid.Children.Add(rail); grid.Children.Add(scroller);
        prefs.Content = new Border { BorderThickness = new(1), BorderBrush = Hairline, Child = grid };
        void Select(string label)
        {
            section = label;
            foreach (var button in nav.Children.OfType<Button>())
            {
                bool match = (string)button.Content == section;
                button.Background = match ? Ink("#303035") : Brushes.Transparent;
                button.Foreground = match ? accent : Ink("#C3C3C8");
                button.FontWeight = match ? FontWeights.SemiBold : FontWeights.Normal;
            }
            RenderSettings(); scroller.ScrollToTop(); Sync();
        }
        void Group(string name) { var l = Label(name, 10, true); l.Foreground = Ink("#96969D"); l.Margin = new(16, 16, 0, 8); nav.Children.Add(l); }
        foreach (var name in new[] { "General", "Appearance", "Living Canvas", "Music sources", "Artwork", "Lyrics", "Ambient lighting", "Audio analysis", "Displays", "Ambient Cinema", "Performance", "Accessibility", "About" })
        {
            if (name == "General") Group("EXPERIENCE"); if (name == "Ambient lighting") Group("LIGHT & SOUND"); if (name == "Performance") Group("SYSTEM");
            var button = Btn(name, name, () => Select(name), false); button.FontSize = 14; button.Height = 36; button.HorizontalContentAlignment = HorizontalAlignment.Left; button.Padding = new(16, 0, 6, 0); nav.Children.Add(button);
        }
        Select(section);
        prefs.Closed += (_, _) => { prefs = null; bridgeHint=null; preview = null; lyricPreview = null; canvasPreview = null; artStatus = null; cropPreview=null;artPreview = null; waitingArt = null; Apply(); Wake(); };
        prefs.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape && !(e.OriginalSource is ComboBox cb && cb.IsDropDownOpen)) prefs.Close(); };
        prefs.ShowDialog();
    }
    void RenderSettings()
    {
        page.Children.Clear(); preview = null; lyricPreview = null; canvasPreview = null; artStatus = null; cropPreview=null;artPreview = null; waitingArt = null;
        var heading = Label(section, 32, true); heading.Margin = new(0, 0, 0, 16); page.Children.Add(heading);
        void Hint(string text)
        {
            var l = Label(text, 14); l.TextWrapping = TextWrapping.Wrap; l.Foreground = Muted; l.Margin = new(0, 9, 0, 12); l.LineHeight = 21; page.Children.Add(l);
        }
        void ActionRow(string label, Action click)
        {
            var button = Btn(label, label, click, false); button.Background = Panel; button.Margin = new(0, 5, 0, 5); page.Children.Add(button);
        }
        void Change() { Apply(); lyricPreview?.InvalidateScene(); }
        void Add(string label, FrameworkElement field, Action reset)
        {
            NameOf(field, label); var back = Btn("\uE777", "Reset " + label, () => { reset(); Change(); RenderSettings(); }); back.FontSize = 12;
            var fieldName = Label(label, 14); fieldName.TextWrapping = TextWrapping.Wrap; fieldName.Margin = new(0, 0, 12, 0); var row = Pair(fieldName, Row(field, back)); row.Margin = new(0, 7, 0, 7); page.Children.Add(new Border { BorderBrush = new SolidColorBrush(Color.FromArgb(15, 255, 255, 255)), BorderThickness = new(0, 0, 0, 1), Child = row });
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
            var c = new ComboBox { ItemsSource = choices, SelectedIndex = Math.Max(0, i), Width = 196, Padding = new(7), FontSize = 13 };
            c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0) { set(c.SelectedIndex); Change(); } }; Add(label, c, () => set(def));
        }
        void Confirm(string prompt, Action run) { if (ConfirmWith(prefs, "Confirm change", prompt, "Continue")) run(); }
        void Replace(Preferences value) { sound.Dispose(); value.BrowserAccess=p.BrowserAccess; value.BrowserBridge=p.BrowserBridge; value.Online = value.Online && p.Online; value.SavePermitted &= p.SavePermitted; value.OnlineArtwork &= p.OnlineArtwork; SwitchProvider(value.Library); p = value; Apply(); RenderSettings(); }
        void Swatch(string label, string value, string initial, Action<string> set)
        {
            var color = new Border { Background = Ink(value), Height = 22, Width = 22, CornerRadius = new(11), Margin = new(0, 0, 10, 0) };
            var field = new TextBox { Width = 93, Text = value, Padding = new(7), MaxLength = 7 };
            field.LostKeyboardFocus += (_, _) => { try { color.Background = Ink(field.Text); set(field.Text); Change(); } catch { field.Text = value; } };
            var palette = Symbol("dots", "Choose " + label, () => { });
            palette.Click += (_, _) =>
            {
                var picks = new WrapPanel { Width = 204 };
                foreach (var hex in new[] { "#F08267", "#D2AD82", "#F8DFA9", "#CEF3C8", "#79D8D0", "#6EB4DB", "#ABC0EF", "#CAB0E2", "#EE89AF", "#F1EEEE" })
                {
                    var chip = Btn("", hex, () => { field.Text = hex; color.Background = Ink(hex); set(hex); popup.IsOpen = false; Change(); }, false);
                    chip.Background = Ink(hex); chip.Width = chip.Height = 36; chip.Margin = new(2); picks.Children.Add(chip);
                }
                Fly(palette, picks, System.Windows.Controls.Primitives.PlacementMode.Bottom);
            };
            Add(label, Row(color, field, palette), () => set(initial));
        }
        void ViewArt()
        {
            var view = new Grid { Height = 156, ClipToBounds = true, Background = Panel, Margin = new(0, 2, 0, 10) };
            artPreview = new Image { Source = activeArt, Stretch = Stretch.Uniform };
            view.Children.Add(artPreview);
            waitingArt = Label("   Waiting for artwork", 15); view.Children.Add(waitingArt); ShowEl(waitingArt, activeArt == null);
            page.Children.Add(view);
        }
        void Sub(string text) { var label = Label(text, 12, true); label.Foreground = accent; label.Margin = new(0, 22, 0, 6); page.Children.Add(label); }
        switch (section)
        {
            case "General":
                Sub("ADVANCED  /  STUDIO PRESETS");
                Presets();
                Hint("Choose a look to apply its colour, motion, lighting and type. Your source, privacy and accessibility choices stay in place.");
                Hint("Ambient mode shows a clock and your music after inactivity. Set minutes to zero for manual activation only.");
                Range("Idle minutes", p.Idle, 0, 120, 0, x => p.Idle = (int)x, 1);
                Pick("Ambient shortcut", ["A", "F8", "F9"], p.Shortcut, x => p.Shortcut = x);
                Hint("Save your current setup as a preset, or load an earlier one. Presets include display and audio device identifiers.");
                ActionRow("Save preset…", () =>
                {
                    var dlg = new SaveFileDialog { Filter = "JSON|*.json", FileName = "Resonance.json" };
                    if (dlg.ShowDialog(prefs) == true) try { p.Save(dlg.FileName); } catch { Hint("Export failed."); }
                });
                ActionRow("Load preset…", () =>
                {
                    var dlg = new OpenFileDialog { Filter = "JSON|*.json" };
                    if (dlg.ShowDialog(prefs) == true) try { Replace(Preferences.Read(dlg.FileName)); } catch { Hint("Invalid settings. Your preferences are unchanged."); }
                });
                ActionRow("Restore defaults", () => Confirm("Reset all preferences?", () => Replace(new()))); break;

            case "Appearance":
                ViewArt();
                Range("Album tint", p.Tint, 0, 1, .65, x => p.Tint = x);
                Range("Type scale", p.TextSize, .7, 1.5, 1, x => p.TextSize = x);
                Flag("Centred cover in wide view", p.Centered, x => p.Centered = x);
                Range("Cover size", p.CoverSize, .5, 1, .94, x => p.CoverSize = x);
                break;
            case "Living Canvas":
                CanvasPanel();
                Pick("Direction", ["Classic","Liquid","Atmosphere","Chromatic","Nocturne"],p.Direction,x=>p.Direction=x);
                Pick("Backdrop", ["Living Canvas", "Silver", "Soft cover", "Obsidian"], p.CanvasMode, x => p.CanvasMode = x);
                Range("Motion speed", p.Flow, 0, 2.5, .84, x => p.Flow = x);
                Range("Colour intensity", p.Colour, 0, 2, 1, x => p.Colour = x);
                Sub("ADVANCED");
                Range("Diffusion", p.Diffusion, 0, 1, .56, x => p.Diffusion = x);
                Range("Depth", p.Depth, 0, 1, .77, x => p.Depth = x);
                Range("Brightness", p.Brightness, .15, 1.3, .83, x => p.Brightness = x);
                Range("Audio response", p.CanvasAudio, 0, 1, .48, x => p.CanvasAudio = x);
                Hint("Follows your audio analysis source. Set to zero for independent motion.");
                Flag("Custom palette", p.ManualPalette, x => p.ManualPalette = x);
                Swatch("First colour", p.First, "#ED8559", x => p.First = x);
                Swatch("Second colour", p.Second, "#52C4B9", x => p.Second = x);
                break;
            case "Ambient Cinema":
                Flag("Living Canvas", p.AmbientCanvas, x => p.AmbientCanvas = x, true);
                Flag("Show clock", p.ShowClock, x => p.ShowClock = x, true);
                Pick("Clock position", ["Centre", "Left", "Right"], p.ClockPosition, x => p.ClockPosition = x);
                Range("Clock size", p.ClockSize, .55, 1.4, 1, x => p.ClockSize = x);
                Flag("Ambient track details", p.ShowTrack, x => p.ShowTrack = x, true);
                Flag("Ambient lyrics and captions", p.AmbientLyrics, x => p.AmbientLyrics = x); break;
            case "Artwork":
                var compare = new Grid { Height=155,Margin=new(0,0,0,12) };
                compare.ColumnDefinitions.Add(new());compare.ColumnDefinitions.Add(new());
                void PreviewCell(Image image,TextBlock caption,int i){
                    var cell=new DockPanel{Background=Panel,Margin=new(0,0,8,0)};
                    Grid.SetColumn(cell,i);caption.Margin=new(12,5,0,7);caption.Foreground=Muted;
                    DockPanel.SetDock(caption,Dock.Bottom);cell.Children.Add(caption);cell.Children.Add(image);compare.Children.Add(cell);
                }
                artPreview=new Image{Stretch=Stretch.Uniform,Source=activeArt};
                cropPreview=new Image{Stretch=Stretch.Uniform};cropNote=Label("CROP STUDY",11,true);
                PreviewCell(artPreview,Label("FULL SLEEVE",11,true),0);PreviewCell(cropPreview,cropNote,1);
                page.Children.Add(compare);Layout();
                artStatus = Label(ArtInfo(), 14); artStatus.TextWrapping = TextWrapping.Wrap; artStatus.Margin = new(0, 10, 0, 20); page.Children.Add(artStatus);
                Hint("Automatic preserves square covers on wide displays. Fill needs enough source pixels and permission to crop. Smaller images use Living Cinema.");
                ActionRow("Choose album image…", ChooseImage);
                ActionRow("Restore original artwork", () => {if(track!=null&&track.Stream==null){Override(track,null);artwork.UseOriginal(track,ArtResult);}});
                Range("Horizontal crop",p.FocusX,0,1,.5,x=>p.FocusX=x);
                Range("Vertical crop",p.FocusY,0,1,.5,x=>p.FocusY=x);
                Flag("Cover movement", p.Motion, x => p.Motion = x, true);
                Flag("Pointer parallax", p.Parallax, x => p.Parallax = x);

                Sub("OPTIONAL ONLINE ARTWORK");
                Flag("Look up larger covers", p.OnlineArtwork, x =>
                {
                    p.OnlineArtwork = x && ConfirmWith(prefs, "Find high-resolution artwork?", "Send album, artist, title and duration to MusicBrainz using the public repository URL. Cover Art Archive and Internet Archive receive a release ID. Your session cover stays in place when uncertain.", "Enable");
                    if (!p.OnlineArtwork) artwork.Clear();
                    Dispatcher.InvokeAsync(RenderSettings);
                });
                ActionRow(p.Library ? "Use original file artwork" : "Use the original Windows cover", () => { if (track != null) artwork.UseOriginal(track, ArtResult); });
                if (p.OnlineArtwork) ActionRow("Check this cover again", () => { if (Tagged && manual == null && !Inactive) _ = artwork.Request(track, media.Duration, media.DecodeSize, true, ArtResult, true, media.Source); });
                ActionRow("Clear artwork memory", () => { artwork.Clear(); if (track != null) artwork.UseOriginal(track, ArtResult); }); break;
            case "Music sources":
                ActionRow("RESONANCE Library", OpenLibrary);
                ActionRow("External media sessions", SelectSource);
                var names = new[] { "" }.Concat(media.Sources).ToArray();
                Pick("Player", names.Select(x => x == "" ? "Automatic" : media.FriendlySource(x, true)).ToArray(), Array.IndexOf(names, p.Source), x => { p.Source = names[x]; SelectSource(); });
                Hint("Press B to browse without switching. Playing a library track selects native playback. External mode controls Windows output volume."); break;

            case "Lyrics":
                Sub("BROWSER CAPTIONS");
                ActionRow(p.BrowserAccess?"Stop following YouTube CC":"Follow visible YouTube CC",()=>{
                    if(!p.BrowserAccess && !ConfirmWith(prefs,"Follow visible captions?",
                        "Read visible YouTube captions through Windows Accessibility in the matching Brave, Chrome or Edge window. Only enable for permitted videos. Text stays in memory on this PC. Disable here anytime.","Enable"))return;
                    p.BrowserAccess=!p.BrowserAccess;Save();CheckBridge();RenderSettings();
                });
                ActionRow(p.BrowserBridge?"Unregister Caption Bridge":"Set up HTML5 Caption Bridge",()=>EnableCompanion(!p.BrowserBridge));
                if(p.BrowserBridge)Hint("Load the included CaptionBridge folder as an unpacked extension, then click its icon on a permitted video.");
                if(p.BrowserAccess || p.BrowserBridge)
                    Flag("Show lyrics and captions in Ambient",p.AmbientLyrics,x=>p.AmbientLyrics=x);
                bridgeHint=Label(p.BrowserAccess||p.BrowserBridge?browserStatus:"Optional · Off",14);
                bridgeHint.TextWrapping=TextWrapping.Wrap;page.Children.Add(bridgeHint);
                ActionRow("Open Lyric Studio", OpenStudio);
                ActionRow("Import lyrics or subtitles…", ImportLyrics);
                var tracks = Captions.Find(track,media.Duration);
                if (tracks.Length>0)
                {
                    var labels=tracks.Select(x=>x.Label).Distinct().Prepend("").ToArray();
                    Pick("Caption language",labels.Select(x=>x==""?"Automatic":x).ToArray(),
                        Array.IndexOf(labels,p.CaptionLanguage),i=>{p.CaptionLanguage=labels[i];p.TextMode=2;});
                }
                Hint("SRT, VTT, SBV or timestamped TXT · import authorized subtitles. Browser sessions do not expose YouTube caption files. Use Lyrics mode and This track for music video offsets.");
                Sub("OFFLINE SPEECH");
                Hint("Only local files playing in RESONANCE. No microphone or desktop mix. Recognition trails playback by several seconds.");
                ActionRow(setupCancel!=null?"Cancel download":Speech.Installed?"Verify speech setup":"Install Whisper Tiny · 82 MB",SetupSpeech);
                if(setupCancel==null && Speech.Installed && !Speech.HasGpu)ActionRow("Optional CUDA 12.4 · 457 MB",async ()=>await Setup(true));
                setupText=Label(speechStatus,12);setupText.TextWrapping=TextWrapping.Wrap;page.Children.Add(setupText);
                Flag("Translate to English", p.TranslateSpeech, x => {p.TranslateSpeech=x; StopSpeech(); discovery.Stop();});
                ActionRow(speechAllowed?"Disable speech for session":"Enable speech for session",()=>{if(speechAllowed){speechAllowed=false;StopSpeech();}else AuthorizeSpeech();Discover(true);RenderSettings();});
                Sub("LYRIC THEATRE");
                lyricPreview = new VerseView { Height = 164, Margin = new(0, 0, 0, 8), Background = Ink("#202126") }; lyricPreview.Reset(Sample()); page.Children.Add(lyricPreview);
                Pick("Animation", styles, p.Style, x => p.Style = x);
                Pick("Backdrop", ["Living Canvas", "Monochrome", "Album art", "Obsidian"], p.LyricBackdrop, x => p.LyricBackdrop = x);
                Flag("Split with album", p.Split, x => p.Split = x);
                Flag("Automatic lyrics", p.Online, x => p.Online = x);
                Hint("When enabled, missing lyrics trigger a request to LRCLIB with title, artist, album and duration. Imported files take priority. Keep an offline copy only when permitted.");
                Flag("Save permitted matches offline", p.SavePermitted, x =>
                {
                    p.SavePermitted = x && ConfirmWith(prefs, "Keep future matches?", "Only enable this for music whose lyrics you have permission to store. Up to 100 provider copies are kept independently of your imports. Provider restrictions still apply.", "Enable");
                    Dispatcher.InvokeAsync(RenderSettings);
                });
                Range("Default offset (s)", p.Offset, -30, 30, 0, x => p.Offset = x, .1);
                if (track != null && track.Stream == null)
                {
                    var key = track.Key;
                    Range("This track (s)", library.Data.Offsets.GetValueOrDefault(key, p.Offset), -30, 30, p.Offset, x => { library.Data.Offsets[key] = x; library.Edit(false); }, .1);
                    ActionRow("Use default timing", () => { library.Data.Offsets.Remove(key); library.Edit(false); RenderSettings(); });
                }
                Hint("Positive values advance the lyric. Karaoke only highlights words with supplied timestamps. The preview uses original test text.");
                ActionRow("Clear provider copies", () => Confirm("Remove saved provider copies and turn off automatic saving? Imported files will be kept.", () =>
                {
                    try { discovery.Clear(); p.SavePermitted = false; Save(); Lyrics.ClearCache(); Discover(); RenderSettings(); } catch { Hint("Could not clear every file."); }
                })); break;
            case "Ambient lighting":
                preview = new Edges { Height = 124, Background = Ink("#090A0D"), Margin = new(0, 2, 0, 14) }; page.Children.Add(preview);
                if (p.Reduce) Hint("Reduced motion is on. Change it in Accessibility to animate the preview.");
                Pick("Effect", modes, p.Mode, x => p.Mode = x);
                Flag("Player edges", p.Light, x => p.Light = x); Flag("Desktop edges", p.Desktop, x => p.Desktop = x);
                Flag("Ambient cinema", p.AmbientLight, x => p.AmbientLight = x, true);
                Flag("Hide over full screen", p.Suppress, x => p.Suppress = x, true);
                Range("Intensity", p.Glow, 0, 1, .85, x => p.Glow = x);
                Sub("FALLOFF");
                Range("Luminous core", p.Core, 0, 6, 1.35, x => p.Core = x, .1);
                Range("Near bloom", p.Bloom, 0, 40, 8, x => p.Bloom = x, 1);
                Range("Ambient spread", p.Spread, 0, 120, 24, x => p.Spread = x, 1);
                Sub("MOVEMENT");
                Range("Trail length", p.Trail, .02, .8, .19, x => p.Trail = x); Range("Speed", p.Speed, 0, 3, .9, x => p.Speed = x);
                Flag("Counterclockwise", p.Reverse, x => p.Reverse = x);
                Range("Beat sensitivity", p.Sensitivity, .1, 4, 1, x => p.Sensitivity = x, .1);
                Sub("COLOUR");
                Range("Saturation", p.Saturation, 0, 2, 1.08, x => p.Saturation = x);
                Flag("Accent monochrome art", p.MonoAccent, x => p.MonoAccent = x);
                Swatch("First colour", p.First, "#ED8559", x => p.First = x);
                Swatch("Second colour", p.Second, "#52C4B9", x => p.Second = x);
                Sub("EDGES");
                Flag("Top", p.Top, x => p.Top = x, true); Flag("Bottom", p.Bottom, x => p.Bottom = x, true); Flag("Left", p.Left, x => p.Left = x, true); Flag("Right", p.Right, x => p.Right = x, true); break;
            case "Audio analysis":
                Pick("Local playback", new[] { "RESONANCE only", "Windows mix" }, p.MixAudio ? 1 : 0, x => { p.MixAudio = x == 1; sound.Dispose(); });
                var devices = Sound.Devices();
                Pick("Output", devices.Values.ToArray(), Array.IndexOf(devices.Keys.ToArray(), p.Device), x => p.Device = devices.Keys.ElementAt(x));
                Hint("Local isolation needs Windows build 20348+. External sessions and Windows mix include other apps. Audius analysis stays off. No audio is stored. Current status · " + sound.Status + (sound.Format.Length > 0 ? " · " + sound.Format : ""));
                Range("Attack (s)", p.Attack, .01, 1, .04, x => p.Attack = x);
                Range("Release (s)", p.Release, .01, 3, .35, x => p.Release = x); break;
            case "Displays":
                var screensList = Screen.AllScreens;
                var ids = new[] { "" }.Concat(screensList.Select(Native.Key)).ToArray();
                Pick("Ambient screen", new[] { "Player display" }.Concat(screensList.Select((s, i) => $"{i + 1} · {s.Bounds.Width} × {s.Bounds.Height}")).ToArray(), Array.IndexOf(ids, p.Monitor), x => { p.Monitor = ids[x]; Dispatcher.InvokeAsync(RenderSettings); });
                var plan = new Canvas { Height = 142, Background = Ink("#101115"), Margin = new(0, 12, 0, 6) };
                plan.SizeChanged += (_, _) =>
                {
                    plan.Children.Clear(); var bounds = System.Windows.Forms.SystemInformation.VirtualScreen;
                    double scale = Math.Min((plan.ActualWidth - 24) / bounds.Width, 120d / bounds.Height);
                    int ix = 0;
                    foreach (var screen in screensList)
                    {
                        var rect = screen.Bounds; var number = Label((++ix).ToString(), 17, true); number.HorizontalAlignment = HorizontalAlignment.Center;
                        var tile = new Border { Width = Math.Max(1, rect.Width * scale - 4), Height = Math.Max(1, rect.Height * scale - 4), Background = Panel, BorderBrush = screen.DeviceName == Chosen().DeviceName ? accent : Muted, BorderThickness = new(1.5), CornerRadius = new(6), Child = number };
                        Canvas.SetLeft(tile, (plan.ActualWidth - bounds.Width * scale) / 2 + (rect.X - bounds.X) * scale); Canvas.SetTop(tile, 11 + (rect.Y - bounds.Y) * scale); plan.Children.Add(tile);
                    }
                }; page.Children.Add(plan);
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
                Hint("Performance caps scene updates near 30 Hz. Balanced targets 96 updates per second. Quality follows the compositor up to 240 Hz. Desktop light updates are capped near 60 Hz."); break;
            case "Accessibility":
                Flag("Reduce flashes", p.ReduceFlash, x => p.ReduceFlash = x);
                Flag("Reduced motion", p.Reduce, x => p.Reduce = x, !SystemParameters.ClientAreaAnimation);
                Hint("M toggles motion in RESONANCE. Starts with your Windows preference. Turn off for animated lyrics, artwork motion and reactive lighting. This switch affects RESONANCE only.");
                Hint("Space     Play or pause\n←  →        Previous or next\nE              Change layout\nF11          Full screen\n1 – 4         Presentation modes\nG              Player lighting\nL               Lyrics\n,                Preferences\nEsc           Leave full screen or settings"); break;
            default: Hint("RESONANCE    /    0.13.2   ·   Polaris\nMusic, made visible.\n\nWindows x64  ·  MIT\nBuilt with .NET, WPF and NAudio.\nOptional lyrics via LRCLIB. Optional covers via MusicBrainz and Cover Art Archive.\n\nLocal first. No telemetry or startup service."); Sub("LOCAL DIAGNOSTICS"); Hint(Diagnostic.Report()); break;
        }
    }
}
