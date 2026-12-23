using System.Windows.Media.Animation;
using Microsoft.Win32;
using System.Diagnostics;
public partial class Player
{
    int epoch;
    bool Inactive => closing || suspended || locked;
    bool subscribed;
    long inputs, updates;
    bool CanFinish(int id) => !Inactive && epoch == id;
    bool breathing;
    // Native WPF interpolation keeps the composition clock advancing between
    // shader updates. Only the upper contrast scrim breathes, never the text.
    void Atmosphere(bool active)
    {
        if (breathing == active) return;
        breathing = active;
        topShade.BeginAnimation(OpacityProperty, active ? new DoubleAnimation(1, .925, TimeSpan.FromSeconds(9))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        } : null);
    }
    void Schedule(bool active)
    {
        if (!active) Atmosphere(false);
        if (subscribed == active) return;
        subscribed = active;
        if (active) { nextScene = 0; CompositionTarget.Rendering += Frame; }
        else CompositionTarget.Rendering -= Frame;
    }
    internal static bool FocusConsumes(Key key, object target) => target is System.Windows.Controls.Primitives.ButtonBase && key == Key.Space || target is Slider && (key is Key.Space or Key.Left or Key.Right or Key.Home or Key.End);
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
        if (FocusConsumes(e.Key, Keyboard.FocusedElement) || FocusConsumes(e.Key, e.OriginalSource)) return;
        if (e.IsRepeat) return;
        switch (e.Key)
        {
            case Key.M:
                p.Reduce = !p.Reduce;
                Apply();
                Notice(Reduce ? "Reduced motion on  ·  M to animate" : "Motion enabled in RESONANCE");
                break;
            case Key.B: OpenLibrary(); break;
            case Key.D1: Present(0); break;
            case Key.D2: Present(1); break;
            case Key.D3: Present(2); break;
            case Key.D4: Present(3); break;
            case Key.Space: Command("toggle"); break;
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
        if (hidden) { hidden = false; Fade(lyricButtons, 1, 160); lyricButtons.IsHitTestVisible = true; Fade(header, 1, 160); Fade(controls, 1, 160); controls.IsHitTestVisible = header.IsHitTestVisible = true; }
    }
    void Switch()
    {
        if (fullscreen) ToggleFull();
        Wake(); wide = !wide;
        if (wide)
        {
            compact = new(Left, Top, Width, Height);
            compactPixels = Native.Bounds(this);
            var area = Screen.FromHandle(new WindowInteropHelper(this).Handle).WorkingArea;
            var dpi = VisualTreeHelper.GetDpi(this);
            int pw = Math.Min(area.Width, (int)(1220 * dpi.DpiScaleX)), ph = Math.Min(area.Height, (int)(810 * dpi.DpiScaleY));
            Native.Move(this, new(area.X + (area.Width - pw) / 2, area.Y + (area.Height - ph) / 2, pw, ph));
        }
        else Native.RestoreWindow(this, compactPixels);
        Layout();
    }
    void Restore(Rect r) { Left = r.X; Top = r.Y; Width = r.Width; Height = r.Height; }
    Screen Chosen() => Screen.AllScreens.FirstOrDefault(s => Native.Key(s) == p.Monitor) ?? Screen.FromHandle(new WindowInteropHelper(this).Handle);
    bool wasMaximized;
    string lastFullMonitor;
    System.Drawing.Rectangle normalPixels, compactPixels;
    void ToggleFull()
    {
        if (ambient) { Ambient(false); return; }
        fullscreen = !fullscreen;
        if (fullscreen)
        {
            normalPixels = Native.Bounds(this);
            wasMaximized = WindowState == WindowState.Maximized;
            restore = wasMaximized ? RestoreBounds : new(Left, Top, Width, Height);
            if (wasMaximized) WindowState = WindowState.Normal;
            ResizeMode = ResizeMode.NoResize;
            Native.Place(this, Screen.FromHandle(new WindowInteropHelper(this).Handle));
        }
        else
        {
            ResizeMode = ResizeMode.CanResize;
            if (wasMaximized) { Restore(restore); WindowState = WindowState.Maximized; } else Native.RestoreWindow(this, normalPixels);
        }
        Wake(); Layout();
    }
    void Ambient(bool on)
    {
        if (ambient == on) return;
        if (on)
        {
            ambientStart = Now; wasFull = fullscreen; if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            lastFullMonitor = Native.Key(Screen.FromHandle(new WindowInteropHelper(this).Handle));
            if (!fullscreen) ToggleFull(); ambient = true; Native.Place(this, Chosen()); Activate();
            mouse = Mouse.GetPosition(this); clock.Text = DateTime.Now.ToString("HH:mm"); date.Text = DateTime.Now.ToString("dddd, d MMMM"); Sync();
        }
        else
        {
            ambient = false; if (!wasFull) ToggleFull(); else Native.Place(this, Screen.AllScreens.FirstOrDefault(x => Native.Key(x) == lastFullMonitor) ?? Screen.PrimaryScreen);
        }
        Wake(); Layout(); Sync();
        if (!Reduce) { body.BeginAnimation(OpacityProperty, null); body.Opacity = .1; Fade(body, 1, 540); }
    }
    void DropHalos() { foreach (var halo in halos) halo.Close(); halos.Clear(); screens = ""; }
    void Sync()
    {
        if (closing) return;
        if (locked || suspended)
        {
            ++epoch; StopSpeech(); Schedule(false); poll.Stop(); media.Invalidate(); discovery.Stop(); StopArt(); DropHalos(); sound.Dispose();
            if (ambient) Ambient(false);
            return;
        }
        if (!IsLoaded) return;
        Schedule(WindowState != WindowState.Minimized || p.Desktop || prefs != null);
        media.Select(p.Source);
#if !REVIEW
        if (!poll.IsEnabled) poll.Start();
#endif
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
        bool visible = WindowState != WindowState.Minimized;
        Atmosphere(visible && !Reduce && ((living.IsVisible && p.Flow > 0 && (media.Playing || ambient || Now - lastInput < 5)) || Theatre && media.Playing || player || cinema.IsVisible && p.Motion && (media.Playing || ambient)));
        bool analyzeCanvas = (living.IsVisible && visible && p.CanvasAudio > 0 && (ambient || media.Playing));
        sound.Sync(p, track?.Stream == null && (!p.Library || library.CurrentSong?.Remote == null) && !Reduce && (analyzeCanvas || ((player && visible || preview != null) && reactive(p.Mode)) || halos.Any(h => { int m = p.For(h.Key).Mode; return reactive(m < 0 ? p.Mode : m); })));
        ShowEl(edges, player);
    }
    internal static bool CanIdle(int minutes, uint ms, bool busy) => minutes > 0 && !busy && ms >= minutes * 60000;
    static string TimeText(double s) => TimeSpan.FromSeconds(s).ToString(s >= 3600 ? @"h\:mm\:ss" : @"m\:ss");
    bool refreshing;
    async Task Refresh()
    {
        if (Inactive || refreshing) return;
        int request = epoch; string source = p.Source; refreshing = true;
        try
        {
            Sync();
            if (CanIdle(p.Idle, Native.Idle(), ambient || prefs != null || studio!=null || Native.Full())) Ambient(true);
            if (p.Library) library.Snapshot(media); else await media.Poll(source);
            if (!CanFinish(request) || source != p.Source) return;
            if (track != media.Track) UpdateTrack(); else Discover();
            // Re-arm composition after an external session resumes without a frame.
            if(media.Playing && track?.Stream==null && living.IsVisible && !Reduce && p.Flow>0 &&
                WindowState!=WindowState.Minimized && Now-lastScene>.35){
                nextScene=0;
                living.InvalidateVisual();
            }
            var c = media.Controls;
            prev.IsEnabled = c?.IsPreviousEnabled == true; next.IsEnabled = c?.IsNextEnabled == true;
            play.IsEnabled = c?.IsPlayPauseToggleEnabled == true || (media.Playing ? c?.IsPauseEnabled == true : c?.IsPlayEnabled == true);
            if (p.Library) prev.IsEnabled = next.IsEnabled = play.IsEnabled = library.Items.Count > 0 || library.Queue.Count > 0;
            PlaybackIcon(p.Library ? library.Requested : media.Playing, iconScale > 0 ? iconScale : 23);
            seek.IsEnabled = (p.Library ? library.CanSeek : c?.IsPlaybackPositionEnabled == true) && media.Duration > 0;
            SpeechClock(); positionAt = Now; position = media.Position; seek.Maximum = Math.Max(1, media.Duration); seek.Opacity = media.Duration > 0 ? 1 : .35; total.Text = TimeText(media.Duration);
            SetSource();
            changing = true; var v = p.Library ? library.Volume : sound.Volume; volume.IsEnabled = v >= 0; if (!volume.IsMouseCaptureWithin) volume.Value = Math.Max(0, v); changing = false;
            if (ambient) { clock.Text = DateTime.Now.ToString("HH:mm"); date.Text = DateTime.Now.ToString("dddd, d MMMM"); }
        }
        catch (Exception exception) { Diagnostic.Event("refresh", exception); if (CanFinish(request)) Notice("Waiting for the Windows player"); }
        finally { refreshing = false; }
    }
    readonly Display local = new() { Brightness = 1 };
    double nextScene, lastScene, recoverUntil, nextSeek, nextClock;
    // At 96 Hz a late callback can arrive just before the deadline. Rejecting
    // it can cost another refresh and exceed the 60 Hz presentation budget.
    internal static bool SceneDue(double now,double last,double deadline,double period) =>
        now>=deadline-.001 || (period==1d/96 && now-last>=1d/120);
    Color startHue, startShade, oldA, oldB;
    double tintStart, lastTint = -1;
    bool paletteMoving;
    void Frame(object sender, EventArgs e)
    {
        if (locked || suspended || closing) return;
        inputs++;
        double now = Now;
        double period = p.Quality switch { 0 => 1d / 30, 1 => 1d / ((!media.Playing && !ambient && !p.Light && halos.Count == 0 && now - lastInput > 5) ? 30 : 96), _ => 1d / 240 };
#if REVIEW
        if(compareRate)period=1d/60;
#endif
        if(!SceneDue(now,lastScene,nextScene,period))return;
        if(period==1d/96){
            // Recover for one second after a missed budget. No second timer,
            // busy loop, resolution change or work while idle.
            if(lastScene>0 && now-lastScene>1d/60 && now-lastScene<.1)recoverUntil=now+1;
            if(now<recoverUntil)period=1d/120;
        }
        lastScene=now;
        updates++;
#if REVIEW
        frameObserved?.Invoke();
#endif
        nextScene = now - nextScene > period ? now + period : Math.Min(nextScene + period,now + period + .001);
        if (now > noticeEnd && message.Visibility == Visibility.Visible) message.Visibility = Visibility.Collapsed;
        if (!hidden && !(keyboardNavigation && IsKeyboardFocusWithin && !ambient) && (fullscreen || ActualWidth >= 770) && now - lastInput > 3.6 && !dragging && prefs == null && popup?.IsOpen != true && !controls.IsMouseCaptureWithin && !(Keyboard.FocusedElement is Slider))
        {
            hidden = true;
            foreach (var chrome in new UIElement[] { controls, header, lyricButtons }) { bool dim = signature && chrome == controls; Fade(chrome, dim ? .64 : 0, Reduce ? 0 : 380); chrome.IsHitTestVisible = dim; }
        }
        if (ambient && now > nextClock) { clock.Text = DateTime.Now.ToString("HH:mm"); date.Text = DateTime.Now.ToString("dddd, d MMMM"); nextClock = now + 1; }
        bool visible = WindowState != WindowState.Minimized;
        double pos = p.Library ? library.Position : Media.Clock(position, now - positionAt, media.Rate, media.Playing, media.Duration);
        if (visible && (!hidden || signature) && now >= nextSeek)
        {
            nextSeek = now + .065;
            if (!dragging) seek.Value = pos;
            var sec = (int)seek.Value;
            if (sec != elapsedSecond) { elapsedSecond = sec; elapsed.Text = TimeText(sec); }
        }
        if (visible && Theatre) verses.Tick(pos + (offsetKey == null ? p.Offset : library.Data.Offsets.GetValueOrDefault(offsetKey, p.Offset)), p, accent);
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
            if (living.Visibility == Visibility.Visible) living.Paint(tones, p, !ambient && (Theatre ? p.LyricBackdrop : p.CanvasMode) == 1, now, sound.Meter, !media.Playing && !ambient);
            canvasPreview?.Paint(tones, p, p.CanvasMode == 1, now, sound.Meter, false);
            if (ambient)
            {
                var age = now - ambientStart;
                wander.X = Reduce ? 0 : Math.Sin(age * .011) * Math.Min(20, ActualWidth * .014);
                wander.Y = Reduce ? 0 : Math.Sin(age * .017) * Math.Min(11, ActualHeight * .012);
            }
            double dx = !Reduce && p.Parallax ? (mouse.X / ActualWidth - .5) * 8 : 0;
            double dy = !Reduce && p.Parallax ? (mouse.Y / ActualHeight - .5) * 8 : 0;
            bool motion = track?.Stream == null && !Reduce && p.Motion && (media.Playing || ambient);
            drift.X = dx; drift.Y = dy + (motion ? 2.6 * Math.Sin(now * .53) : 0);
            zoom.ScaleX = zoom.ScaleY = 1;
        }
        // Desktop and player share the accepted scene clock. A second 60 Hz
        // threshold after the balanced clock used to skip perfectly good samples.
        if (visible && edges.Visibility == Visibility.Visible) edges.Paint(p, local, a, b, sound.Meter, now);
        preview?.Paint(p, local, a, b, sound.Meter, now);
        if (lyricPreview != null) lyricPreview.Tick(Reduce ? 3.3 : now % 6, p, accent);
        foreach (var h in halos) h.Edges.Paint(p, p.For(h.Key), a, b, sound.Meter, now);
    }
    int elapsedSecond = -1;
}
