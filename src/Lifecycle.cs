using Microsoft.Win32;
using System.Diagnostics;
public partial class Player
{
    [DllImport("winmm")] static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm")] static extern uint timeEndPeriod(uint period);
    bool fineClock;
    readonly DispatcherTimer pulse = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(7) };
    void AnimationClock(bool needed)
    {
        if (fineClock == needed) return;
        if (needed) { fineClock = timeBeginPeriod(1) == 0; pulse.Start(); }
        else { pulse.Stop(); timeEndPeriod(1); fineClock = false; }
    }
    void Session(object sender, SessionSwitchEventArgs e) => Dispatcher.InvokeAsync(() =>
    {
        locked = e.Reason switch { SessionSwitchReason.SessionLock or SessionSwitchReason.ConsoleDisconnect or SessionSwitchReason.RemoteDisconnect or SessionSwitchReason.SessionLogoff => true, SessionSwitchReason.SessionUnlock or SessionSwitchReason.ConsoleConnect or SessionSwitchReason.RemoteConnect => false, _ => locked };
        Sync();
    });
    void Power(object sender, PowerModeChangedEventArgs e) => Dispatcher.InvokeAsync(() =>
    {
        if (e.Mode == PowerModes.Suspend) suspended = true;
        if (e.Mode == PowerModes.Resume) suspended = false;
        Sync();
    });
    void Keys(object sender, KeyEventArgs e)
    {
        if (ambient) { Ambient(false); e.Handled = true; return; }
        Wake();
        if (e.Key == Key.Escape && fullscreen) { ToggleFull(); e.Handled = true; return; }
        if (e.Key == Key.Tab) { keyboardNavigation = true; return; }
        if (e.Key == Key.Space && Keyboard.FocusedElement is Button && Keyboard.Modifiers == ModifierKeys.Control) return;
        if (e.OriginalSource is Slider && e.Key is Key.Left or Key.Right) return;
        if (e.IsRepeat) return;
        switch (e.Key)
        {
            case Key.D1: Present(0); break;
            case Key.D2: Present(1); break;
            case Key.D3: Present(2); break;
            case Key.D4: Present(3); break;
            case Key.Space: Command("play"); break;
            case Key.Left: Command("prev"); break;
            case Key.Right: Command("next"); break;
            case Key.F11: ToggleFull(); break;
            case Key.E: Switch(); break;
            case Key.L: ToggleLyrics(); break;
            case Key.G: ToggleLight(); break;
            case Key.OemComma: OpenSettings(); break;
            default: if (e.Key == new[] { Key.A, Key.F8, Key.F9 }[p.Shortcut]) Ambient(true); else return; break;
        }
        e.Handled = true;
    }
    void Wake()
    {
        lastInput = Now;
        if (hidden) { hidden = false; Fade(fit, 1, 150); fit.IsHitTestVisible = true; Fade(lyricButtons, 1, 160); lyricButtons.IsHitTestVisible = true; Fade(header, 1, 160); Fade(controls, 1, 160); controls.IsHitTestVisible = header.IsHitTestVisible = true; }
    }
    void Switch()
    {
        if (fullscreen) ToggleFull();
        Wake(); wide = !wide;
        if (wide)
        {
            compact = new(Left, Top, Width, Height);
            var r = SystemParameters.WorkArea;
            Width = Math.Min(1220, r.Width); Height = Math.Min(810, r.Height); Left = r.Left + (r.Width - Width) / 2; Top = r.Top + (r.Height - Height) / 2;
        }
        else Restore(compact);
        Layout();
    }
    void Restore(Rect r) { Left = r.X; Top = r.Y; Width = r.Width; Height = r.Height; }
    Screen Chosen() => Screen.AllScreens.FirstOrDefault(s => Native.Key(s) == p.Monitor) ?? Screen.FromHandle(new WindowInteropHelper(this).Handle);
    bool wasMaximized;
    void ToggleFull()
    {
        if (ambient) { Ambient(false); return; }
        fullscreen = !fullscreen;
        if (fullscreen)
        {
            wasMaximized = WindowState == WindowState.Maximized;
            restore = wasMaximized ? RestoreBounds : new(Left, Top, Width, Height);
            if (wasMaximized) WindowState = WindowState.Normal;
            ResizeMode = ResizeMode.NoResize;
            Native.Place(this, Screen.FromHandle(new WindowInteropHelper(this).Handle));
        }
        else { ResizeMode = ResizeMode.CanResize; Restore(restore); if (wasMaximized) WindowState = WindowState.Maximized; }
        Wake(); Layout();
    }
    void Ambient(bool on)
    {
        if (ambient == on) return;
        if (on)
        {
            ambientStart = Now; wasFull = fullscreen; if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            if (!fullscreen) ToggleFull(); ambient = true; Native.Place(this, Chosen()); Activate();
            mouse = Mouse.GetPosition(this); clock.Text = DateTime.Now.ToString("HH:mm"); date.Text = DateTime.Now.ToString("dddd, d MMMM"); Sync();
        }
        else
        {
            ambient = false; if (!wasFull) ToggleFull(); else Native.Place(this, Screen.FromPoint(new((int)restore.X, (int)restore.Y)));
        }
        Wake(); Layout(); Sync();
        if (!Reduce) { body.BeginAnimation(OpacityProperty, null); body.Opacity = .1; Fade(body, 1, 540); }
    }
    void DropHalos() { foreach (var halo in halos) halo.Close(); halos.Clear(); screens = ""; }
    void Sync()
    {
        if (closing) return;
        if (locked || suspended) { AnimationClock(false); discovery.Stop(); Ambient(false); DropHalos(); sound.Dispose(); return; }
        var monitors = Screen.AllScreens;
        bool desktop = p.Desktop && !ambient;
        var ids = monitors.Select(s => (screen: s, id: Native.Key(s), suppressed: desktop && p.Suppress && Native.Full(s))).ToArray();
        var key = string.Join("|", ids.Select(m => m.id + m.screen.Bounds + m.screen.Primary + m.suppressed + p.For(m.id).Enabled)) + desktop;
        if (key != screens)
        {
            DropHalos(); screens = key;
            if (desktop) foreach (var item in ids) if (!item.suppressed && p.For(item.id).Enabled)
            {
                try { halos.Add(new(item.screen)); } catch { Notice("Display lighting unavailable"); }
            }
            if (ambient) Native.Place(this, Chosen());
            else if (fullscreen) Native.Place(this, Screen.FromHandle(new WindowInteropHelper(this).Handle));
            media.DecodeSize = Math.Clamp(monitors.Max(s => Math.Max(s.Bounds.Width, s.Bounds.Height)), 1080, 3840);
        }
        bool reactive(int mode) => mode is 3 or 4 or 8;
        bool player = ambient ? p.AmbientLight : p.Light;
        sound.Sync(p, !Reduce && (((player || preview != null) && reactive(p.Mode)) || halos.Any(h => { int m = p.For(h.Key).Mode; return reactive(m < 0 ? p.Mode : m); })));
        ShowEl(edges, player);
        AnimationClock(!Reduce && p.Quality != 0 && (halos.Count > 0 || preview != null || WindowState != WindowState.Minimized && (player || media.Playing || ambient)));
    }
    internal static bool CanIdle(int minutes, uint ms, bool busy) => minutes > 0 && !busy && ms >= minutes * 60000;
    static string TimeText(double s) => TimeSpan.FromSeconds(s).ToString(s >= 3600 ? @"h\:mm\:ss" : @"m\:ss");
    bool refreshing;
    async Task Refresh()
    {
        if (locked || suspended || closing || refreshing) return; refreshing = true;
        try
        {
            Sync();
            if (CanIdle(p.Idle, Native.Idle(), ambient || prefs != null || Native.Full())) Ambient(true);
            await media.Poll(p.Source);
            if (closing) return;
            if (track != media.Track) UpdateTrack(); else Discover();
            var c = media.Controls;
            prev.IsEnabled = c?.IsPreviousEnabled == true; next.IsEnabled = c?.IsNextEnabled == true;
            play.IsEnabled = media.Playing ? c?.IsPauseEnabled == true : c?.IsPlayEnabled == true;
            PlaybackIcon(media.Playing, iconScale > 0 ? iconScale : 23);
            seek.IsEnabled = c?.IsPlaybackPositionEnabled == true && media.Duration > 0;
            positionAt = Now; position = media.Position; seek.Maximum = Math.Max(1, media.Duration); seek.Opacity = media.Duration > 0 ? 1 : .35; total.Text = TimeText(media.Duration);
            SetSource();
            changing = true; var v = sound.Volume; volume.IsEnabled = v >= 0; if (!volume.IsMouseCaptureWithin) volume.Value = Math.Max(0, v); changing = false;
            if (ambient) { clock.Text = DateTime.Now.ToString("HH:mm"); date.Text = DateTime.Now.ToString("dddd, d MMMM"); }
        }
        finally { refreshing = false; }
    }
    readonly Display local = new() { Brightness = 1 };
    double nextScene, nextEdge, nextSeek, nextClock, nextDesktop;
    Color startHue, startShade, oldA, oldB;
    double tintStart, lastTint = -1;
    bool paletteMoving;
    void Frame(object sender, EventArgs e)
    {
        if (locked || suspended || closing) return;
        double now = Now;
        if (now < nextScene - .001) return;
        double period = p.Quality switch { 0 => 1d / 30, 1 => 1d / 60, _ => 1d / 240 };
        nextScene = now - nextScene > period ? now + period : nextScene + period;
        if (now > noticeEnd && message.Visibility == Visibility.Visible) message.Visibility = Visibility.Collapsed;
        if (!hidden && !(keyboardNavigation && IsKeyboardFocusWithin && !ambient) && (fullscreen || ActualWidth >= 770) && now - lastInput > 3.6 && !dragging && prefs == null && popup?.IsOpen != true && !controls.IsMouseCaptureWithin && !(Keyboard.FocusedElement is Slider))
        {
            hidden = true;
            foreach (var chrome in new UIElement[] { fit, controls, header, lyricButtons }) { Fade(chrome, 0, Reduce ? 0 : 380); chrome.IsHitTestVisible = false; }
        }
        if (ambient && now > nextClock) { clock.Text = DateTime.Now.ToString("HH:mm"); date.Text = DateTime.Now.ToString("dddd, d MMMM"); nextClock = now + 1; }
        bool visible = WindowState != WindowState.Minimized;
        double pos = Media.Clock(position, now - positionAt, media.Rate, media.Playing, media.Duration);
        if (visible && !hidden && now >= nextSeek)
        {
            nextSeek = now + .065;
            if (!dragging) seek.Value = pos;
            var sec = (int)seek.Value;
            if (sec != elapsedSecond) { elapsedSecond = sec; elapsed.Text = TimeText(sec); }
        }
        if (visible && Theatre) verses.Tick(pos + p.Offset, p, accent);
        if (targetA != oldA || targetB != oldB || lastTint != p.Tint)
        {
            startHue = a; startShade = b; oldA = targetA; oldB = targetB; tintStart = now; lastTint = p.Tint; paletteMoving = true;
        }
        if (paletteMoving)
        {
            double k = Reduce ? 1 : Math.Min(1, (now - tintStart) / .65); k = 1 - Math.Pow(1 - k, 3);
            a = Palette.Mix(startHue, targetA, k); b = Palette.Mix(startShade, targetB, k);
            accent.Color = Palette.Mix(a, Colors.White, .52);
            wash.Color = Palette.Mix(Color.FromRgb(8, 8, 11), b, p.Tint * .079);
            wash2.Color = Palette.Mix(Color.FromRgb(12, 12, 16), a, p.Tint * .17);
            paletteMoving = k < 1;
        }
        if (visible)
        {
            double dx = !Reduce && p.Parallax ? (mouse.X / ActualWidth - .5) * 8 : 0;
            double dy = !Reduce && p.Parallax ? (mouse.Y / ActualHeight - .5) * 8 : 0;
            bool motion = !Reduce && p.Motion && (media.Playing || ambient);
            drift.X = dx; drift.Y = dy + (motion ? 2.6 * Math.Sin(now * .53) : 0);
            zoom.ScaleX = zoom.ScaleY = motion ? 1.015 + .015 * Math.Sin(now * .18) : 1;
        }
        if (now >= nextEdge - .001)
        {
            nextEdge = now - nextEdge > period ? now + period : nextEdge + period;
            if (visible && edges.Visibility == Visibility.Visible) edges.Paint(p, local, a, b, sound.Meter, now);
            preview?.Paint(p, local, a, b, sound.Meter, now);
            if (lyricPreview != null) lyricPreview.Tick(Reduce ? 3.3 : now % 6, p, accent);
            if (halos.Count != 0 && now >= nextDesktop - .001)
            {
                const double interval = 1d / 60;
                nextDesktop = now - nextDesktop > interval ? now + interval : nextDesktop + interval;
                foreach (var h in halos) h.Edges.Paint(p, p.For(h.Key), a, b, sound.Meter, now);
            }
        }
    }
    int elapsedSecond = -1;
}
