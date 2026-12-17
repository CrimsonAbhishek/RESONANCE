using Microsoft.Win32;
using System.Diagnostics;
public partial class Player
{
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
        if (e.OriginalSource is Slider && e.Key is Key.Left or Key.Right) return;
        if (e.IsRepeat) return;
        switch (e.Key)
        {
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
        if (hidden) { hidden = false; Fade(header, 1, 160); Fade(controls, 1, 160); controls.IsHitTestVisible = header.IsHitTestVisible = true; }
    }
    void Switch()
    {
        if (fullscreen) ToggleFull();
        Wake(); wide = !wide;
        if (wide)
        {
            compact = new(Left, Top, Width, Height);
            var r = SystemParameters.WorkArea;
            Width = Math.Min(1110, r.Width); Height = Math.Min(720, r.Height); Left = r.Left + (r.Width - Width) / 2; Top = r.Top + (r.Height - Height) / 2;
        }
        else Restore(compact);
        Layout();
    }
    void Restore(Rect r) { Left = r.X; Top = r.Y; Width = r.Width; Height = r.Height; }
    Screen Chosen() => Screen.AllScreens.FirstOrDefault(s => Native.Key(s) == p.Monitor) ?? Screen.FromHandle(new WindowInteropHelper(this).Handle);
    void ToggleFull()
    {
        if (ambient) { Ambient(false); return; }
        fullscreen = !fullscreen;
        if (fullscreen)
        {
            restore = new(Left, Top, Width, Height); ResizeMode = ResizeMode.NoResize;
            Native.Place(this, Screen.FromHandle(new WindowInteropHelper(this).Handle));
        }
        else { ResizeMode = ResizeMode.CanResize; Restore(restore); }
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
        if (locked || suspended) { Ambient(false); DropHalos(); sound.Dispose(); return; }
        var monitors = Screen.AllScreens;
        bool desktop = !ambient && p.Light && p.Desktop && !(p.Suppress && Native.Full());
        var key = string.Join("|", monitors.Select(s => Native.Key(s) + s.Bounds + s.Primary)) + desktop;
        if (key != screens)
        {
            DropHalos(); screens = key;
            if (desktop) foreach (var s in monitors) if (p.For(Native.Key(s)).Enabled) halos.Add(new(s));
            if (ambient) Native.Place(this, Chosen());
        }
        bool reactive(int mode) => mode is 2 or 3 or 7;
        sound.Sync(p, !Reduce && (p.Light || ambient || preview != null) && (reactive(p.Mode) || halos.Any(h => reactive(p.For(h.Key).Mode))));
        ShowEl(edges, ambient || p.Light && halos.Count == 0);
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
            if (track != media.Track) UpdateTrack();
            var c = media.Controls;
            prev.IsEnabled = c?.IsPreviousEnabled == true; next.IsEnabled = c?.IsNextEnabled == true;
            play.IsEnabled = media.Playing ? c?.IsPauseEnabled == true : c?.IsPlayEnabled == true;
            play.Content = media.Playing ? "\uE769" : "\uE768";
            seek.IsEnabled = c?.IsPlaybackPositionEnabled == true && media.Duration > 0;
            positionAt = Now; position = media.Position; seek.Maximum = Math.Max(1, media.Duration); seek.Opacity = media.Duration > 0 ? 1 : .35; total.Text = TimeText(media.Duration);
            source.Content = new TextBlock { Text = media.Source == "" ? "Sources  ▾" : media.Source.Split('!')[0].Replace(".exe", "", StringComparison.OrdinalIgnoreCase) + "  ▾", TextTrimming = TextTrimming.CharacterEllipsis };
            source.ToolTip = media.Error != "" ? media.Error : "Media source · " + media.Source;
            changing = true; var v = sound.Volume; volume.IsEnabled = v >= 0; if (!volume.IsMouseCaptureWithin) volume.Value = Math.Max(0, v); changing = false;
            if (ambient) { clock.Text = DateTime.Now.ToString("HH:mm"); date.Text = DateTime.Now.ToString("dddd, d MMMM"); }
        }
        finally { refreshing = false; }
    }
    readonly Display local = new() { Brightness = 1 };
    double painted;
    void Frame(object sender, EventArgs e)
    {
        if (locked || suspended) return;
        double now = Now, dt = now - lastFrame;
        if (dt < (p.Quality == 0 ? .032 : p.Quality == 1 ? .015 : .005)) return;
        lastFrame = now;
        if (now > noticeEnd) message.Visibility = Visibility.Collapsed;
        if (!hidden && (fullscreen || ActualWidth >= 730) && now - lastInput > 3.6 && !dragging && prefs == null)
        {
            hidden = true; Fade(controls, 0, 400); Fade(header, 0, 400); controls.IsHitTestVisible = header.IsHitTestVisible = false;
        }
        double pos = Media.Clock(position, now - positionAt, media.Rate, media.Playing, media.Duration);
        if (!dragging) seek.Value = pos;
        elapsed.Text = TimeText(seek.Value);
        if (p.Lyrics && WindowState != WindowState.Minimized) verses.Tick(pos + p.Offset, p, accent);
        var k = Reduce ? 1 : 1 - Math.Exp(-dt * 5);
        a = Palette.Mix(a, targetA, k); b = Palette.Mix(b, targetB, k);
        accent.Color = Palette.Mix(a, Colors.White, .37);
        wash.Color = Palette.Mix(Preferences.Parse("#151619"), a, p.Tint * .55);
        wash2.Color = Palette.Mix(Preferences.Parse("#0E0F11"), b, p.Tint * .09);
        if (!Reduce && (p.Parallax || p.Motion && media.Playing) && WindowState != WindowState.Minimized)
        {
            double x = p.Parallax ? (mouse.X / ActualWidth - .5) * 8 : 0, y = p.Parallax ? (mouse.Y / ActualHeight - .5) * 8 : 0;
            art.RenderTransform = new TranslateTransform(x, y + (p.Motion && media.Playing ? 3 * Math.Sin(now * .6) : 0));
        }
        else art.RenderTransform = Transform.Identity;
        if (now - painted >= (p.Quality == 0 ? .05 : .016) || painted == 0)
        {
            painted = now;
            preview?.Paint(p, local, a, b, sound.Meter, Reduce ? 0 : now);
            if (edges.Visibility == Visibility.Visible) edges.Paint(p, local, a, b, sound.Meter, Reduce ? 0 : now);
            foreach (var h in halos) h.Edges.Paint(p, p.For(h.Key), a, b, sound.Meter, Reduce ? 0 : now);
        }
    }
}
