using System.Windows.Shapes;
using Rectangle = System.Windows.Shapes.Rectangle;
static class Palette
{
    public static Color Mix(Color a, Color b, double t)
    {
        byte L(byte x, byte y) => (byte)Math.Clamp(Math.Abs(y - x) < 1 || t == 0 ? x : y > x ? Math.Ceiling(x + (y - x) * t) : Math.Floor(x + (y - x) * t), 0, 255);
        return Color.FromRgb(L(a.R, b.R), L(a.G, b.G), L(a.B, b.B));
    }
    public static (Color, Color) From(BitmapSource art)
    {
        var warm = Preferences.Parse("#F8AF78"); var jade = Preferences.Parse("#539B93");
        if (art == null) return (warm, jade);
        var small = new TransformedBitmap(art, new ScaleTransform(40d / art.PixelWidth, 40d / art.PixelHeight));
        var img = new FormatConvertedBitmap(small, PixelFormats.Bgra32, null, 0);
        int[] pixels = new int[img.PixelWidth * img.PixelHeight]; img.CopyPixels(pixels, img.PixelWidth * 4, 0);
        var groups = pixels.Where(x => (uint)x >> 24 > 100).GroupBy(x => x & 0xE0E0E0).Select(g =>
        {
            Color c = Color.FromRgb((byte)(g.Key >> 16 | 16), (byte)((g.Key >> 8 & 255) | 16), (byte)((g.Key & 255) | 16));
            int sat = Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B));
            return (c, weight: Math.Sqrt(g.Count()) * (sat + 8));
        }).OrderByDescending(x => x.weight).ToArray();
        if (groups.Length == 0) return (warm, jade);
        var a = groups[0].c;
        var b = groups.OrderByDescending(x => x.weight * (Math.Abs(x.c.R - a.R) + Math.Abs(x.c.G - a.G) + Math.Abs(x.c.B - a.B))).First().c;
        return (Mix(a, Colors.White, .22), Mix(b, Colors.White, .12));
    }
}
class Edges : Grid
{
    readonly LinearGradientBrush[] bars = new LinearGradientBrush[4];
    readonly Rectangle[] sides = new Rectangle[4];
    public Edges()
    {
        IsHitTestVisible = false; ClipToBounds = true;
        for (int i = 0; i < 4; i++)
        {
            bool vertical = i % 2 == 1;
            var mask = new LinearGradientBrush { StartPoint = new(.5, .5), EndPoint = new(.5, .5) };
            mask.StartPoint = i switch { 0 => new(.5, 0), 1 => new(1, .5), 2 => new(.5, 1), _ => new(0, .5) };
            mask.EndPoint = new(1 - mask.StartPoint.X, 1 - mask.StartPoint.Y);
            foreach (double x in new[] { 0, .05, .15, .3, .55, .8, 1 }) mask.GradientStops.Add(new(Color.FromArgb((byte)(255 * Math.Pow(1 - x, 3)), 255, 255, 255), x));
            mask.Freeze();
            var brush = bars[i] = new LinearGradientBrush { EndPoint = vertical ? new(0, 1) : new(1, 0) };
            for (int j = 0; j <= 16; j++) brush.GradientStops.Add(new(Colors.Transparent, j / 16d));
            var r = sides[i] = new Rectangle { Fill = brush, OpacityMask = mask };
            if (vertical) r.HorizontalAlignment = i == 1 ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            else r.VerticalAlignment = i == 0 ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            Children.Add(r);
        }
    }
    public void Paint(Preferences p, Display d, Color a, Color b, Analyzer meter, double time)
    {
        int mode = d.Mode < 0 ? p.Mode : d.Mode;
        if (mode == 6) { a = Preferences.Parse(p.First); b = Preferences.Parse(p.Second); }
        double t = p.Reduce || mode is 0 or 6 ? 0 : time * p.Speed;
        double live = p.Reduce ? 0 : meter.Live;
        for (int i = 0; i < 4; i++)
        {
            var r = sides[i];
            bool on = i switch { 0 => p.Top, 1 => p.Right, 2 => p.Bottom, _ => p.Left };
            r.Visibility = on ? Visibility.Visible : Visibility.Collapsed; if (!on) continue;
            if (i % 2 == 0) r.Height = p.Thickness; else r.Width = p.Thickness;
            r.Opacity = d.Brightness * p.Glow;
            for (int j = 0; j <= 16; j++)
            {
                double u = j / 16d, x = (i + (i >= 2 ? 1 - u : u)) * Math.PI / 2;
                double phase = Math.Cos(x - t);
                double amp = mode switch
                {
                    2 => .23 + .77 * meter.Pulse * live,
                    3 => .14 + .86 * live * (j < 6 ? meter.Bass : j < 11 ? meter.Mid : meter.High),
                    4 => .6 + .32 * Math.Sin(t),
                    5 => .08 + .92 * Math.Pow((1 + phase) * .5, 9),
                    7 => .32 + .68 * live * Math.Min(1, meter.Bass * .6 + meter.Mid * .3 + meter.Pulse * .6),
                    _ => .85
                };
                if (p.Round) amp *= .57 + .43 * Math.Sin(Math.PI * u);
                var c = Palette.Mix(a, b, .5 + .5 * phase); c.A = (byte)(amp * 255);
                bars[i].GradientStops[j].Color = c;
            }
        }
    }
}
class Halo : Window
{
    public Edges Edges = new();
    public string Key;
    public Halo(Screen s)
    {
        Key = Native.Key(s);
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; Focusable = false; Content = Edges;
        Width = Height = 1;
        SourceInitialized += (_, _) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            Native.SetWindowLong(h, -20, Native.GetWindowLong(h, -20) | 0x080800A0);
            Native.Place(this, s);
        };
        Show(); Native.Place(this, s);
    }
}
static class Native
{
    [DllImport("user32")] public static extern int SetWindowLong(IntPtr h, int n, int val);
    [DllImport("user32")] public static extern int GetWindowLong(IntPtr h, int n);
    [DllImport("user32")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, int flags);
    [DllImport("user32")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern IntPtr GetShellWindow();
    [DllImport("user32")] static extern IntPtr GetDesktopWindow();
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder name, int capacity);
    [DllImport("user32")] static extern bool GetWindowRect(IntPtr h, out RectI r);
    [DllImport("user32")] static extern bool GetLastInputInfo(ref Input i);
    struct Input { public uint size, tick; }
    struct RectI { public int l, t, r, b; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Device
    {
        public int size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string description;
        public int flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string key;
    }
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string name, int index, ref Device device, int flags);
    public static string Key(Screen s)
    {
        Device d = new() { size = Marshal.SizeOf<Device>() };
        return EnumDisplayDevices(s.DeviceName, 0, ref d, 1) && !string.IsNullOrEmpty(d.id) ? d.id : s.DeviceName;
    }
    public static uint Idle() { Input i = new() { size = 8 }; return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.tick) : 0; }
    public static bool Full()
    {
        var h = GetForegroundWindow(); if (h == IntPtr.Zero || h == GetShellWindow() || h == GetDesktopWindow() || !GetWindowRect(h, out var r)) return false;
        var type = new System.Text.StringBuilder(128); GetClassName(h, type, type.Capacity);
        if (type.ToString() is "WorkerW" or "Progman" or "Shell_TrayWnd") return false;
        var b = Screen.FromHandle(h).Bounds;
        return r.l <= b.Left && r.t <= b.Top && r.r >= b.Right && r.b >= b.Bottom;
    }
    public static void Place(Window w, Screen s)
    {
        var b = s.Bounds; SetWindowPos(new WindowInteropHelper(w).Handle, IntPtr.Zero, b.X, b.Y, b.Width, b.Height, 20);
    }
}
