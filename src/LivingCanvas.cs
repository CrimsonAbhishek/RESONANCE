using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using System.Threading;

// Perceptual coordinates for pigment ramps. Conversion happens only on palette changes.
readonly record struct Pigment(double L, double A, double B)
{
    public double Chroma => Math.Sqrt(A * A + B * B);
    public static Pigment From(Color c)
    {
        double r = c.ScR, g = c.ScG, b = c.ScB;
        double l = Math.Cbrt(.41222147 * r + .53633254 * g + .05144599 * b);
        double m = Math.Cbrt(.21190350 * r + .68069955 * g + .10739696 * b);
        double s = Math.Cbrt(.08830246 * r + .28171884 * g + .62997870 * b);
        return new(.21045426 * l + .79361779 * m - .00407205 * s, 1.97799850 * l - 2.42859221 * m + .45059371 * s, .02590404 * l + .78277177 * m - .80867577 * s);
    }
    public Color ToRgb()
    {
        static double Cube(double x) => x * x * x;
        double l = Cube(L + .39633778 * A + .21580376 * B), m = Cube(L - .10556135 * A - .06385417 * B), s = Cube(L - .08948418 * A - 1.29148555 * B);
        static float Limit(double v) => (float)Math.Clamp(v, 0, 1);
        return Color.FromScRgb(1, Limit(4.07674166 * l - 3.30771159 * m + .23096993 * s), Limit(-1.26843801 * l + 2.60975740 * m - .34131940 * s), Limit(-.00419609 * l - .70341861 * m + 1.70761470 * s));
    }
    public Pigment At(double light, double intensity) => new(light, A * intensity, B * intensity);
    public static Pigment Blend(Pigment a, Pigment b, double t) => new(a.L + (b.L - a.L) * t, a.A + (b.A - a.A) * t, a.B + (b.B - a.B) * t);
}

record AlbumTones(Pigment Dominant, Pigment Counter, Pigment Shade, Pigment Gleam, double Luma, bool Mono, Point Focus)
{
    static Pigment Gray(double l) => new(l, 0, 0);
    public static AlbumTones Neutral => new(Gray(.5), Gray(.65), Gray(.15), Gray(.94), .52, true, new(.5, .5));
    public static AlbumTones Read(BitmapSource image, CancellationToken cancellation)
    {
        if (image == null) return Neutral;
        int n = 54;
        var scaled = new TransformedBitmap(image, new ScaleTransform((double)n / image.PixelWidth, (double)n / image.PixelHeight));
        var raster = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);
        var pixels = new int[raster.PixelWidth * raster.PixelHeight];
        raster.CopyPixels(pixels, raster.PixelWidth * 4, 0);
        Dictionary<int, (int count, double l, double a, double b)> bins = new();
        double sx = 0, sy = 0, mass = 0, sum = 0, saturation = 0; int total = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            if (i % 128 == 0) cancellation.ThrowIfCancellationRequested();
            int v = pixels[i]; if ((uint)v >> 24 < 96) continue;
            var c = Pigment.From(Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v));
            int key = v & 0xE0E0E0; var bin = bins.GetValueOrDefault(key);
            bins[key] = (bin.count + 1, bin.l + c.L, bin.a + c.A, bin.b + c.B);
            sum += c.L; saturation += c.Chroma; total++;
            double weight = .16 + c.Chroma * 4 + c.L * c.L;
            sx += (i % raster.PixelWidth + .5) * weight; sy += (i / raster.PixelWidth + .5) * weight; mass += weight;
        }
        if (total == 0) return Neutral;
        var colors = bins.Values.Where(x => x.count >= Math.Max(1, total / 500)).Select(x => (c: new Pigment(x.l / x.count, x.a / x.count, x.b / x.count), w: Math.Sqrt(x.count))).ToArray();
        if (colors.Length == 0) return Neutral;
        var hero = colors.MaxBy(x => x.w * (.024 + x.c.Chroma) * (.84 + .16 * x.c.L)).c;
        double Difference(Pigment v) => Math.Sqrt(Math.Pow(hero.A - v.A, 2) + Math.Pow(hero.B - v.B, 2));
        var second = colors.MaxBy(x => x.w * (.025 + x.c.Chroma) * (Difference(x.c) + .14 * Math.Abs(hero.L - x.c.L))).c;
        var dark = colors.MinBy(x => x.c.L).c; var bright = colors.MaxBy(x => x.c.L).c;
        bool mono = saturation / total < .012 && hero.Chroma < .043;
        if (mono) { hero = Gray(hero.L); second = Gray(second.L); dark = Gray(dark.L); bright = Gray(bright.L); }
        return new(hero, second, dark, bright, sum / total, mono, new(sx / (mass * raster.PixelWidth), sy / (mass * raster.PixelHeight)));
    }
    public (Pigment first, Pigment second) Hues(Preferences p, bool monochrome)
    {
        if (monochrome) return (Gray(.47), Gray(.7));
        if (p.ManualPalette || Mono && p.MonoAccent) return (Pigment.From(Preferences.Parse(p.First)), Pigment.From(Preferences.Parse(p.Second)));
        return (Dominant, Counter);
    }
    public void Ramp(int[] target, Preferences p, bool monochrome)
    {
        var (x, y) = Hues(p, monochrome);
        double s = monochrome || Mono && !p.MonoAccent && !p.ManualPalette ? 0 : p.Colour * (p.Direction switch { 2 => .90, 3 => 1.28, 4 => .82, _ => 1 });
        for (int row = 0; row < 2; row++)
        {
            var h = row == 0 ? x : y; var o = row == 0 ? y : x;
            if (h.Chroma < .035) h = Pigment.Blend(h, o, .28);
            Pigment[] stops = [
                Pigment.Blend(Shade,h,.53).At(.122,s*.20),
                Pigment.Blend(h,o,.14).At(.218+.034*Luma,s*.46),
                h.At(.36+.085*Luma,s*.82),
                Pigment.Blend(h,o,.12).At(.55+.12*Luma,s*1.10),
                Pigment.Blend(h,Gleam,.53).At(.81+.095*Luma,s*.80)];
            for (int i = 0; i < 256; i++)
            {
                double t = i * 4d / 255; int j = Math.Min(3, (int)t);
                var c = Pigment.Blend(stops[j], stops[j + 1], t - j).ToRgb();
                target[row * 256 + i] = unchecked((int)0xff000000) | (c.R << 16) | (c.G << 8) | c.B;
            }
        }
    }
}

// Smooth deterministic multi-octave vector noise. The GPU resamples this immutable
// field at several spatial frequencies. No bitmap is regenerated per frame.
static class VectorField
{
    public static readonly Task<BitmapSource> Ready = Task.Run(Build);
    static BitmapSource Build()
    {
        const int N = 512;
        var pixels = new int[N * N];
        var seed = new Random(921634); double[] lattice = new double[256 * 256];
        for (int i = 0; i < lattice.Length; i++) lattice[i] = seed.NextDouble() - .5;
        double Noise(double u, double v)
        {
            int x = (int)u, y = (int)v; u -= x; v -= y;
            u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
            int j = (x & 255) + ((y & 255) << 8);
            double upper = lattice[j] + (lattice[(j + 1) & 65535] - lattice[j]) * u;
            double lower = lattice[(j + 256) & 65535] + (lattice[(j + 257) & 65535] - lattice[(j + 256) & 65535]) * u;
            return upper + (lower - upper) * v;
        }
        int Channel(double x, double y, int c)
        {
            x += c * 23; y += c * 37;
            double value = Noise(4.7 * x, 4.7 * y) + .42 * Noise(8.1 * x, 8.1 * y) + .18 * Noise(16 * x, 16 * y) + .062 * Noise(33 * x, 33 * y) + .021 * Noise(67 * x, 67 * y);
            return Math.Clamp((int)(127.5 + 210 * value), 0, 255);
        }
        for (int i = 0; i < pixels.Length; i++)
        {
            double x = (i % N) / (double)N, y = (i / N) / (double)N;
            pixels[i] = unchecked((int)0xff000000) | (Channel(x, y, 1) << 16) | (Channel(x, y, 2) << 8) | Channel(x, y, 3);
        }
        var bmp = BitmapSource.Create(N, N, 96, 96, PixelFormats.Pbgra32, null, pixels, N * 4);
        bmp.Freeze(); return bmp;
    }
}

sealed class CanvasEffect : ShaderEffect
{
    static readonly PixelShader[] programs = new[]{"Canvas","Liquid","Atmosphere","Chromatic","Nocturne"}
        .Select(name => new PixelShader { UriSource = new Uri($"pack://application:,,,/{name}.ps") }).ToArray();
    static DependencyProperty Value(string name, int index) => DependencyProperty.Register(name, typeof(Point4D), typeof(CanvasEffect), new UIPropertyMetadata(new Point4D(), PixelShaderConstantCallback(index)));
    static readonly DependencyProperty terrain = RegisterPixelShaderSamplerProperty("Field", typeof(CanvasEffect), 0, SamplingMode.Bilinear);
    static readonly DependencyProperty colors = RegisterPixelShaderSamplerProperty("Pigments", typeof(CanvasEffect), 1, SamplingMode.Bilinear);
    static readonly DependencyProperty wave = Value("Wave", 0), flow = Value("Flow", 1), light = Value("Light", 2), detail = Value("Detail", 3);
    public CanvasEffect() { }
    public CanvasEffect(BitmapSource atlas, BitmapSource ramp)
    {
        PixelShader = programs[0]; SetValue(terrain, new ImageBrush(atlas)); SetValue(colors, new ImageBrush(ramp));
        foreach (var dp in new[] { terrain, colors, wave, flow, light, detail }) UpdateShaderValue(dp);
    }
    public void SelectDirection(int index)
    {
        if (PixelShader != programs[index]) PixelShader = programs[index];
    }
    Point4D lastDetail;
    public void Move(double time, double aspect, double scale, double depth, double diffusion, double brightness, double low, double mid, double high, double energy, double onset)
    {
        // Independent slow currents keep the field moving even with a silent meter.
        double phi = time * .52;
        depth *= 1 + .095 * Math.Sin(time*.217);
        diffusion *= 1 + .13 * Math.Sin(time*.169 + 1.4);
        SetValue(wave, new Point4D(.135 * Math.Sin(phi) + .031 * Math.Sin(phi * 1.87), .135 * Math.Cos(phi * .72) + .018 * Math.Cos(phi * 1.33), .15 * Math.Cos(phi * .56), .128 * Math.Sin(phi * .85)));
        SetValue(flow, new Point4D(.153 * Math.Sin(phi * .63 + 2), .114 * Math.Cos(phi * .89 + .5), (.12 + .21 * depth + .037 * low) * (1 - .43 * diffusion), .17 + .24 * depth + .042 * mid));
        SetValue(light, new Point4D(brightness * (.96 + .055 * energy + .04 * low), .11 * depth + .028 * onset + .025 * mid, .002 * high, .12 * Math.Sin(phi * .92) + .033 * mid));
        var dimensions = new Point4D(Math.Clamp(Math.Sqrt(aspect) * .79, .47, 1.03), Math.Clamp(.77 / Math.Sqrt(aspect), .39, 1.10), 5.8 - 3.4 * diffusion, scale);
        if (dimensions != lastDetail) { lastDetail = dimensions; SetValue(detail, dimensions); }
    }
}

sealed class LivingCanvas : Border
{
    readonly WriteableBitmap lut = new(256, 2, 96, 96, PixelFormats.Pbgra32, null);
    readonly int[] start = new int[512], target = new int[512], current = new int[512];
    CanvasEffect fx;
    double previous = -1, elapsed = 1, phase = 3, step = 1, low, mid, high, volume, beat;
    (AlbumTones, bool, bool, bool, string, string, double, int) last;
    // Move only the shader surface. The clipped parent keeps artwork and text stationary.
    readonly TranslateTransform currentDrift = new();
    readonly ScaleTransform overscan = new();
    (double width,double height,double speed) drift;
    void Drift(double speed)
    {
        var key=(ActualWidth,ActualHeight,speed);
        if(drift==key)return;
        drift=key;
        overscan.ScaleX=overscan.ScaleY=speed>0?1.12:1;
        void Axis(DependencyProperty property,double distance,double seconds)
        {
            currentDrift.BeginAnimation(property,speed<=0?null:new DoubleAnimation(-distance,distance,TimeSpan.FromSeconds(seconds/speed)){
                EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut},
                AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever
            });
        }
        Axis(TranslateTransform.XProperty,.052*ActualWidth,6.7);
        Axis(TranslateTransform.YProperty,.048*ActualHeight,9.3);
    }
    public LivingCanvas()
    {
        IsHitTestVisible = false;
        Background = Brushes.Black;
        RenderTransformOrigin=new(.5,.5);
        RenderTransform=new TransformGroup{Children={overscan,currentDrift}};
        IsVisibleChanged+=(_,_)=>{if(!IsVisible)Drift(0);};
        Loaded += async (_, _) =>
        {
            if (fx != null) return;
            try { var tex = await VectorField.Ready; Effect = fx = new(tex, lut); previous = -1; }
            catch (Exception ex) { Diagnostic.Event("canvas.field", ex); }
        };
    }
    public void Paint(AlbumTones tones, Preferences p, bool mono, double now, Analyzer sound, bool settled)
    {
        if (!IsVisible || ActualWidth < 1 || ActualHeight < 1 || tones == null) return;
        Drift(p.Reduce || settled || p.Flow<.001 ? 0 : p.Flow);
        var id = (tones, mono, p.ManualPalette, p.MonoAccent, p.First, p.Second, p.Colour, p.Direction);
        double dt = previous < 0 ? 0 : Math.Clamp(now - previous, 0, .11); previous = now;
        bool change = id != last;
        if (change)
        {
            Array.Copy(current, start, 512); tones.Ramp(target, p, mono);
            elapsed = last.Item1 == null ? 1 : 0; last = id;
        }
        if (change || elapsed < 1)
        {
            elapsed = p.Reduce ? 1 : Math.Min(1, elapsed + dt / .94);
            double v = elapsed * elapsed * (3 - 2 * elapsed);
            for (int i = 0; i < 512; i++)
            {
                int a = start[i], b = target[i];
                int Lerp(int shift) => (int)(((a >> shift) & 255) * (1 - v) + ((b >> shift) & 255) * v + .5);
                current[i] = unchecked((int)0xff000000) | (Lerp(16) << 16) | (Lerp(8) << 8) | Lerp(0);
            }
            lut.WritePixels(new Int32Rect(0, 0, 256, 2), current, 1024, 0);
        }
        if (fx == null) return;
        var m = sound.Snapshot;
        double strength = p.Reduce ? 0 : p.CanvasAudio * m.Live * (p.ReduceFlash ? .14 : 1);
        double Smooth(double old, double val, double rise) => p.Reduce ? 0 : old + (val * strength - old) * (1 - Math.Exp(-dt / (val * strength > old ? rise : .82)));
        low = Smooth(low, m.Bass, .13); mid = Smooth(mid, m.Mid, .22); high = Smooth(high, m.High, .28);
        volume = Smooth(volume, m.Energy, .18); beat = Smooth(beat, p.ReduceFlash ? 0 : m.Pulse, .17);
        step += ((settled ? .38 : 1) - step) * (1 - Math.Exp(-dt / .55));
        if (!p.Reduce) phase += dt * p.Flow * (step * (1.03 + .24 * mid) + .17 * volume + .10 * low);
        if (p.Reduce && !change && previous > 0 && dt > 0 && stopped && ActualWidth == oldWidth && ActualHeight == oldHeight && lastSettings == (p.Brightness, p.Depth, p.Diffusion)) return;
        stopped = p.Reduce; oldWidth = ActualWidth; oldHeight = ActualHeight; lastSettings = (p.Brightness, p.Depth, p.Diffusion);
        fx.SelectDirection(p.Direction);
        fx.Move(phase, ActualWidth / ActualHeight, Math.Max(1, ActualWidth / 380), p.Depth, p.Diffusion, p.Brightness, low, mid, high, volume, beat);
    }
    bool stopped;
    double oldWidth, oldHeight;
    (double, double, double) lastSettings;
}
