using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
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
        var warm = Preferences.Parse("#D0AC90"); var jade = Preferences.Parse("#978B98");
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

sealed class PerimeterEffect : ShaderEffect
{
    static readonly PixelShader shader = new() { UriSource = new Uri("pack://application:,,,/Perimeter.ps") };
    static readonly DependencyProperty RampProperty = RegisterPixelShaderSamplerProperty("Ramp", typeof(PerimeterEffect), 0, SamplingMode.Bilinear);
    static readonly DependencyProperty SizeProperty = DependencyProperty.Register("Extent", typeof(Point), typeof(PerimeterEffect), new UIPropertyMetadata(new Point(1, 1), PixelShaderConstantCallback(0)));
    static readonly DependencyProperty WidthProperty = DependencyProperty.Register("Radii", typeof(Point), typeof(PerimeterEffect), new UIPropertyMetadata(new Point(1, 9), PixelShaderConstantCallback(1)));
    static readonly DependencyProperty GlowProperty = DependencyProperty.Register("Strength", typeof(Point), typeof(PerimeterEffect), new UIPropertyMetadata(new Point(28, 1), PixelShaderConstantCallback(2)));
    static readonly DependencyProperty EdgeProperty = DependencyProperty.Register("Mask", typeof(Point4D), typeof(PerimeterEffect), new UIPropertyMetadata(new Point4D(1, 1, 1, 1), PixelShaderConstantCallback(3)));
    static readonly DependencyProperty RegionProperty = DependencyProperty.Register("Region", typeof(Point4D), typeof(PerimeterEffect), new UIPropertyMetadata(new Point4D(1, 1, 0, 0), PixelShaderConstantCallback(4)));
    public void Crop(double left, double top, double width, double height) => SetValue(RegionProperty, new Point4D(width, height, left, top));
    public PerimeterEffect() { }
    public PerimeterEffect(Brush ramp)
    {
        PixelShader = shader; SetValue(RampProperty, ramp);
        foreach (var prop in new[] { RampProperty, SizeProperty, WidthProperty, GlowProperty, EdgeProperty, RegionProperty }) UpdateShaderValue(prop);
    }
    (double, double, double, double, double, double, int) previous;
    public void Configure(Preferences p, Display d, double w, double h)
    {
        int mask = (p.Top ? 1 : 0) | (p.Right ? 2 : 0) | (p.Bottom ? 4 : 0) | (p.Left ? 8 : 0);
        var key = (w, h, p.Core, p.Bloom, p.Spread, p.Glow * d.Brightness, mask);
        if (key == previous) return; previous = key;
        SetValue(SizeProperty, new Point(w, h));
        SetValue(WidthProperty, new Point(p.Core, p.Bloom));
        SetValue(GlowProperty, new Point(p.Spread, p.Glow * d.Brightness));
        SetValue(EdgeProperty, new Point4D(p.Top ? 1 : 0, p.Right ? 1 : 0, p.Bottom ? 1 : 0, p.Left ? 1 : 0));
    }
}
// Only a 1D premultiplied texture changes. No CPU-side full-frame buffer.
class Edges : Grid
{
    const int N = 512;
    readonly WriteableBitmap map = new(N, 1, 96, 96, PixelFormats.Pbgra32, null);
    readonly int[] pixels = new int[N];
    // Scissor out the unlit centre. All tiles use the same arc, texture and screen coordinates.
    readonly PerimeterEffect[] effects = new PerimeterEffect[4];
    (double, double, double) layout;
    public Edges()
    {
        IsHitTestVisible = false; ClipToBounds = true;
        var ramp = new ImageBrush(map) { Stretch = Stretch.Fill };
        for (int i = 0; i < effects.Length; i++)
        {
            effects[i] = new(ramp);
            Children.Add(new Border { Background = Brushes.Transparent, Effect = effects[i], HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top });
        }
    }
    void ConfigureTiles(Preferences p, Display d, double w, double h)
    {
        double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        double pad = Math.Min(Math.Floor(Math.Min(w, h) * .5 * scale), Math.Ceiling((3 + p.Core + Math.Max(p.Bloom * 5, p.Spread * 4)) * scale)) / scale;
        foreach (var fx in effects) fx.Configure(p, d, w, h);
        if (layout == (w, h, pad)) return;
        layout = (w, h, pad);
        void Tile(int i, double x, double y, double width, double height)
        {
            var tile = (Border)Children[i]; tile.Width = width; tile.Height = height; tile.Margin = new(x, y, 0, 0);
            effects[i].Crop(x / w, y / h, width / w, height / h);
        }
        Tile(0, 0, 0, w, pad); Tile(1, 0, h - pad, w, pad);
        Tile(2, 0, pad, pad, h - 2 * pad); Tile(3, w - pad, pad, pad, h - 2 * pad);
    }
    static int Chroma(Color c) => Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B));
    static Color Tune(Color c, double sat)
    {
        double avg = c.R * .299 + c.G * .587 + c.B * .114;
        byte Channel(byte x) => (byte)Math.Clamp(avg + (x - avg) * sat, 0, 255);
        return Color.FromRgb(Channel(c.R), Channel(c.G), Channel(c.B));
    }
    readonly Color[] colors = new Color[256];
    (Color, Color) oldPair;
    static double Unit(double t) => t - Math.Floor(t);
    static double Wave(double t) => .5 + .5 * Math.Cos(Math.Tau * t);
    public void Paint(Preferences p, Display d, Color a, Color b, Analyzer meter, double time)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        ConfigureTiles(p, d, ActualWidth, ActualHeight);
        int mode = d.Mode < 0 ? p.Mode : d.Mode;
        bool mono = Chroma(a) < 23 && Chroma(b) < 23;
        if (mode == 7 || mono && p.MonoAccent) { a = Preferences.Parse(p.First); b = Preferences.Parse(p.Second); mono = false; }
        if (mono) { a = Color.FromRgb(220, 220, 220); b = Color.FromRgb(159, 159, 159); }
        a = Tune(a, p.Saturation); b = Tune(b, p.Saturation);
        double t = p.Reduce ? 0 : time * p.Speed / 8;
        var m = meter.Snapshot;
        double live = p.Reduce ? 0 : m.Live * p.Sensitivity;
        double bass = Math.Min(1, m.Bass * live), mid = Math.Min(1, m.Mid * live), hi = Math.Min(1, m.High * live);
        double beat = Math.Min(1, m.Pulse * live);
        if (oldPair != (a, b))
        {
            oldPair = (a, b);
            var x = Pigment.From(a); var y = Pigment.From(b);
            for (int j = 0; j < colors.Length; j++) colors[j] = Pigment.Blend(x, y, j / 255d).ToRgb();
        }
        bool different = false;
        for (int i = 0; i < N; i++)
        {
            double u = (double)i / (N - 1); if (p.Reverse) u = 1 - u;
            double q = Unit(t - u), dist = Math.Min(q, 1 - q), length = p.Trail;
            double mix = Wave(u - (mode is 2 or 7 ? 0 : t));
            double level = 1;
            switch (mode)
            {
                case 0: mix = Wave(2 * u - t * .7 + .14 * Math.Sin(Math.Tau * (u + t * .6))); level = .56 + .44 * Wave(3 * u - t); break;
                case 1: level = .065 + .935 * Math.Exp(-4 * dist * dist / (length * length)); break;
                case 2: mix = Wave(3 * u + .14); level = .92; break;
                case 3: level = .21 + .79 * beat; break;
                case 4:
                    double band = Unit(2 * u) * 3;
                    double energy = band < 1 ? bass : band < 2 ? mid : hi;
                    mix = Wave(2 * u); level = .12 + .88 * energy * (.24 + .76 * Wave(64 * u)); break;
                case 5: level = .5 + .46 * Math.Cos(t * Math.Tau); break;
                case 6: level = .035 + .965 * Math.Max(Math.Exp(-5 * q / length), Math.Exp(-400 * (1 - q))); mix = 1 - Math.Exp(-3 * dist / length); break;
                case 7: mix = Wave(u); break;
                case 8: level = .23 + .77 * Math.Min(1, .5 * bass + .36 * mid + .28 * hi + .6 * beat) * (.52 + .48 * Wave(2 * u - t)); break;
            }
            if (p.Reduce && mode is 3 or 4 or 8) level = .65;
            if (p.ReduceFlash) level = .39 + level * .32;
            if (mono) level *= .70;
            int alpha = (int)(255 * Math.Clamp(level, 0, 1));
            Color color = colors[(int)Math.Clamp(mix * 255, 0, 255)];
            int R = color.R * alpha / 255, G = color.G * alpha / 255, B = color.B * alpha / 255;
            int pixel = alpha << 24 | R << 16 | G << 8 | B;
            different |= pixels[i] != pixel; pixels[i] = pixel;
        }
        pixels[^1] = pixels[0];
        if (different) map.WritePixels(new Int32Rect(0, 0, N, 1), pixels, N * 4, 0);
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
    [DllImport("user32")] static extern bool IsZoomed(IntPtr h);
    public static bool Covers(System.Drawing.Rectangle bounds, System.Drawing.Rectangle area, bool zoomed, bool framed) =>
        !(zoomed && framed) && bounds.Left <= area.Left && bounds.Top <= area.Top && bounds.Right >= area.Right && bounds.Bottom >= area.Bottom;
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
    public static bool Full(Screen screen = null) => FullWindow(GetForegroundWindow(), screen);
    internal static bool FullWindow(IntPtr h, Screen screen = null)
    {
        if (h == IntPtr.Zero || h == GetShellWindow() || h == GetDesktopWindow() || !GetWindowRect(h, out var r)) return false;
        var type = new System.Text.StringBuilder(128); GetClassName(h, type, type.Capacity);
        if (type.ToString() is "WorkerW" or "Progman" or "Shell_TrayWnd") return false;
        var b = (screen ?? Screen.FromHandle(h)).Bounds;
        return Covers(System.Drawing.Rectangle.FromLTRB(r.l, r.t, r.r, r.b), b, IsZoomed(h), (GetWindowLong(h, -16) & 0x00C40000) != 0);
    }
    internal static System.Drawing.Rectangle Bounds(Window w)
    {
        if (!GetWindowRect(new WindowInteropHelper(w).Handle, out var r)) return Screen.PrimaryScreen.WorkingArea;
        return System.Drawing.Rectangle.FromLTRB(r.l, r.t, r.r, r.b);
    }
    public static void Move(Window w, System.Drawing.Rectangle r) => SetWindowPos(new WindowInteropHelper(w).Handle, IntPtr.Zero, r.X, r.Y, r.Width, r.Height, 20);
    internal static System.Drawing.Rectangle Fit(System.Drawing.Rectangle r, System.Drawing.Rectangle work)
    {
        int w = Math.Min(r.Width, work.Width), h = Math.Min(r.Height, work.Height);
        return new(Math.Clamp(r.Left, work.Left, work.Right - w), Math.Clamp(r.Top, work.Top, work.Bottom - h), w, h);
    }
    internal static void RestoreWindow(Window w, System.Drawing.Rectangle r)
    {
        if (r.Width > 0 && r.Height > 0) Move(w, Fit(r, Screen.FromRectangle(r).WorkingArea));
    }
    public static void Place(Window w, Screen s)
    {
        var b = s.Bounds; SetWindowPos(new WindowInteropHelper(w).Handle, IntPtr.Zero, b.X, b.Y, b.Width, b.Height, 20);
    }
}
