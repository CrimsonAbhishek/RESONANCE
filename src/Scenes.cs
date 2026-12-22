using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

public partial class Player
{
    readonly LivingCanvas living = new();
    readonly Border clockShade=new(){IsHitTestVisible=false};
    readonly Border theatreShade = new() { Background = Glass(91) };
    readonly Image lastCover = new() { Stretch = Stretch.Uniform }, lastCinema = new() { Stretch = Stretch.UniformToFill };
    readonly TranslateTransform wander = new();
    readonly ArtworkDiscovery artwork = new();
    AlbumTones tones = AlbumTones.Neutral;
    string provenance = "Windows media session";
    System.Threading.CancellationTokenSource artProcessing;
    BitmapSource activeArt;
    bool fromNetwork;
    bool signature;
    readonly Grid backdrop = new() { ClipToBounds = true };
    readonly Image cinema = new() { Stretch = Stretch.UniformToFill, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    readonly Image haze = new() { Stretch = Stretch.UniformToFill, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    readonly Border veil = new(), footer = new(), topShade = new(), rim = new();
    readonly TranslateTransform drift = new();
    readonly ScaleTransform zoom = new(1, 1);
    readonly Grid noCover = new() { ClipToBounds = true };
    readonly TextBlock byline = Label("", 18);
    readonly Grid modesBar = new();
    readonly StackPanel tabs = Row();
    readonly List<Button> choices = [];
    Button fit, compactMode;
    readonly Grid deck = new();
    readonly Border capsule = new();
    readonly Grid tools = new();
    readonly Image miniature = new() { Stretch = Stretch.UniformToFill, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    readonly TextBlock legend = Label("", 13, true);
    readonly Grid marker = new();
    static Brush Glass(byte alpha) => new SolidColorBrush(Color.FromArgb(alpha, 14, 14, 17));
    static LinearGradientBrush Shade(params (double at, byte opacity)[] stops)
    {
        var grad = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        foreach (var (at, op) in stops) grad.GradientStops.Add(new(Color.FromArgb(op, 7, 8, 11), at));
        grad.Freeze(); return grad;
    }
    void MakeScene()
    {
        root.Background = wash2; root.Children.Add(backdrop);
        foreach (var child in new FrameworkElement[] { haze, veil, living, cinema, lastCinema, theatreShade, clockShade, footer, topShade }) backdrop.Children.Add(child);
        veil.Background = wash;
        cinema.RenderTransformOrigin = new(.5, .5); cinema.RenderTransform = zoom;
        foreach (var img in new[] { cover, cinema, haze, miniature, lastCinema, lastCover }) RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
        footer.Background = Shade((0, 0), (.36, 5), (.62, 80), (.82, 190), (1, 234));
        topShade.Background = Shade((0, 185), (.20, 0), (1, 0));
        root.Children.Add(body);
        foreach (var child in new FrameworkElement[] { art, copy, clockPane, lyricPane, controls, header }) body.Children.Add(child);
        root.Children.Add(edges);
        art.RenderTransform = drift;
        art.Effect = new DropShadowEffect { BlurRadius = 34, Opacity = .48, ShadowDepth = 13, Direction = 270 };
        art.Children.Add(cover); art.Children.Add(lastCover); art.Children.Add(noCover);
        var disc = new Grid { Width = 360, Height = 360 };
        for (int i = 0; i < 52; i++)
        {
            double size = 314 - i * 4.7;
            disc.Children.Add(new System.Windows.Shapes.Ellipse { Width = size, Height = size, Stroke = accent, StrokeThickness = i % 7 == 0 ? 1.1 : .6, Opacity = .14 + .2 * Math.Pow(Math.Cos(i * .36), 2) });
        }
        disc.Children.Add(new System.Windows.Shapes.Ellipse { Fill = accent, Width = 82, Height = 82 });
        disc.Children.Add(new System.Windows.Shapes.Ellipse { Fill = Panel, Width = 14, Height = 14 });
        noCover.Background = Ink("#16161A"); noCover.Children.Add(new Viewbox { Child = disc });
        rim.BorderThickness = new(1); rim.BorderBrush = new SolidColorBrush(Color.FromArgb(35, 255, 255, 255)); art.Children.Add(rim);
        copy.Children.Add(info); info.VerticalAlignment = VerticalAlignment.Center;
        title.FontFamily = new("Segoe UI Variable Display, Segoe UI"); title.TextAlignment = TextAlignment.Center;
        title.FontWeight = FontWeights.SemiBold; title.TextWrapping = TextWrapping.Wrap;
        byline.TextAlignment = TextAlignment.Center; byline.Margin = new(0, 5, 0, 0); byline.Foreground = Ink("#F6F2ED");
        info.Children.Add(title); info.Children.Add(byline);
        var time = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        clock.FontFamily = new("Segoe UI Variable Display, Segoe UI Light"); clock.FontWeight = FontWeights.Light;
        clock.TextAlignment = date.TextAlignment = TextAlignment.Center;
        date.Foreground = Ink("#EEE9E2"); time.Children.Add(clock); time.Children.Add(date); clockPane.Children.Add(time);
        clockPane.RenderTransform = wander;
        clockPane.Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 3, Opacity = .42 };
        marker.Children.Add(miniature); marker.Children.Add(legend);
    }
    static BitmapSource Diffuse(BitmapSource source, System.Threading.CancellationToken token)
    {
        if (source == null) return null;
        // Blur a small, aspect-correct sample once per cover, never a live fullscreen surface.
        double s = Math.Min(1, 108d / Math.Max(source.PixelWidth, source.PixelHeight));
        var img = new FormatConvertedBitmap(new TransformedBitmap(source, new ScaleTransform(s, s)), PixelFormats.Bgra32, null, 0);
        int w = img.PixelWidth, h = img.PixelHeight;
        byte[] data = new byte[w * h * 4], scratch = new byte[data.Length]; img.CopyPixels(data, w * 4, 0);
        for (int n = 0; n < 4; n++)
        {
            token.ThrowIfCancellationRequested(); int r = Math.Max(2, Math.Min(w, h) / 14);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int j = (y * w + x) * 4;
                for (int k = 0; k < 3; k++)
                {
                    int sum = 0;
                    for (int i = -r; i <= r; i++)
                    {
                        int offset = n % 2 == 0 ? Math.Clamp(x + i, 0, w - 1) + w * y : x + w * Math.Clamp(y + i, 0, h - 1);
                        sum += data[4 * offset + k];
                    }
                    scratch[j + k] = (byte)(sum / (2 * r + 1));
                }
                scratch[j + 3] = 255;
            }
            (data, scratch) = (scratch, data);
        }
        var bmp = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, data, w * 4); bmp.Freeze(); return bmp;
    }
    void Reveal(UIElement item, double ms = 420)
    {
        item.BeginAnimation(OpacityProperty, null);
        item.Opacity = Reduce ? 1 : 0; if (!Reduce) Fade(item, 1, ms);
    }
    void ArtResult(ArtworkResult value)
    {
        if (Inactive) return;
        if (manual != null || pendingOverride || track?.Stream != null) return;
        provenance = p.Library && !value.Remote ? (track?.Origin ?? "Local") + " · " + value.Status.Replace("Windows artwork", "local") : value.Status; fromNetwork = value.Remote; SetArt(value.Art ?? track?.Art);
        if (artStatus != null) artStatus.Text = ArtInfo();
    }

    void StopArt()
    {
        artProcessing?.Cancel(); artProcessing?.Dispose(); artProcessing = null;
        artwork.Stop();
    }
    void SetArt(BitmapSource image)
    {
        legend.Text = title.Text + (artist.Text.Length > 0 ? "   ·   " + artist.Text : "");
        if (ReferenceEquals(image, activeArt) && artProcessing != null) return;
        artProcessing?.Cancel(); artProcessing?.Dispose();
        artProcessing = new();
        var token = artProcessing.Token;
        var old = activeArt; activeArt = image;
        if (artStatus != null) artStatus.Text = ArtInfo();
        if (artPreview != null) { artPreview.Source = image; if (waitingArt != null) ShowEl(waitingArt, image == null); }
        bool transition = old != null && image != null && !Reduce;
        lastCover.Source = transition ? old : null;
        // A thumbnail that was framed must never flash across the whole display.
        lastCinema.Source = transition && cinema.IsVisible ? cinema.Source : null;
        if (transition)
        {
            foreach (var previous in new[] { lastCover, lastCinema })
            {
                previous.BeginAnimation(OpacityProperty, null); previous.Opacity = 1; Fade(previous, 0, 630);
            }
            _ = RetireArtwork(token);
        }
        cover.Source = miniature.Source = image;
        if (old == null || !transition) { Reveal(cover, 490); Reveal(cinema, 490); }
        else foreach (var img in new[] { cover, cinema }) { img.BeginAnimation(OpacityProperty, null); img.Opacity = 1; }
        ShowEl(noCover, image == null);
        Layout();
        _ = PrepareArt(image, token);
    }
    async Task RetireArtwork(System.Threading.CancellationToken token)
    {
        try { await Task.Delay(670, token); if (!token.IsCancellationRequested) lastCover.Source = lastCinema.Source = null; }
        catch (OperationCanceledException) { }
    }
    async Task PrepareArt(BitmapSource image, System.Threading.CancellationToken token)
    {
        try
        {
            BitmapSource work = image;
            if (work != null && !work.IsFrozen) { work = work.Clone(); work.Freeze(); }
            var sample = await Task.Run(() => (AlbumTones.Read(work, token), Diffuse(work, token)), token);
            if (token.IsCancellationRequested || Inactive) return;
            tones = sample.Item1; haze.Source = sample.Item2; Reveal(haze, 470);
            var hues = tones.Hues(p, false);
            targetA = hues.first.At(.7, 1).ToRgb(); targetB = hues.second.At(.56, 1).ToRgb();
            Layout();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (!token.IsCancellationRequested) { tones = AlbumTones.Neutral; haze.Source = null; Diagnostic.Event("art.processing", ex); } }
    }
    static void Box(FrameworkElement el, double x, double y, double w, double h)
    {
        el.HorizontalAlignment = HorizontalAlignment.Left; el.VerticalAlignment = VerticalAlignment.Top;
        el.Margin = new(Math.Max(0, x), Math.Max(0, y), 0, 0); el.Width = Math.Max(1, w); el.Height = Math.Max(1, h);
    }
    void Present(int id)
    {
        if (id == 3) { Ambient(true); return; }
        if (ambient) Ambient(false);
        p.Lyrics = id == 2; if (!p.Lyrics) p.Presentation = id;
        Wake(); Apply(); Reveal(art); Reveal(copy); Reveal(lyricPane); Reveal(cinema, 600);
    }
    internal static bool FillAllowed(int mode, int width, int height, double targetW, double targetH, bool restricted)
    {
        if (restricted || mode is 1 or 3 || targetW <= 0 || targetH <= 0 || width < targetW * .94 || height < targetH * .94) return false;
        double aspect = width * targetH / (height * targetW);
        return mode == 2 || Math.Min(aspect, 1 / aspect) >= .76;
    }
    void Layout()
    {
        double w = root.ActualWidth, h = root.ActualHeight; if (w < 80 || h < 80 || play == null) return;
        bool big = w >= 770 && h >= 490;
        bool lyric = Theatre, split = lyric && p.Split && big && !ambient;
        bool film = !lyric && p.Presentation == 1 && !ambient;
        int field = ambient ? p.AmbientCanvas ? 0 : 2 : lyric ? p.LyricBackdrop : p.CanvasMode;
        var dpi = VisualTreeHelper.GetDpi(this);
        bool sufficient = activeArt != null && FillAllowed(p.Cinema, activeArt.PixelWidth, activeArt.PixelHeight, w * dpi.DpiScaleX, h * dpi.DpiScaleY, fromNetwork);
        bool fill = p.Fill && sufficient;
        bool gallery = film && (!p.Fill || p.Cinema == 1);
        if (film) field = gallery ? 3 : 0;
        if (track?.Stream != null) field = 3;
        bool qualified=activeArt!=null&&FillAllowed(0,activeArt.PixelWidth,activeArt.PixelHeight,w*dpi.DpiScaleX,h*dpi.DpiScaleY,fromNetwork);
        if(field==2&&!qualified)field=0;
        bool backdropArt=film?fill:(ambient||lyric)&&field==2&&qualified;
        if(!backdropArt||lastCinema.Source is BitmapSource prev && !FillAllowed(2,prev.PixelWidth,prev.PixelHeight,w*dpi.DpiScaleX,h*dpi.DpiScaleY,fromNetwork))lastCinema.Source=null;
        bool framed = !ambient && !lyric && !backdropArt;
        bool animate = (field == 0 || field == 1) && !backdropArt && (!film || p.Fill);
        InspectArt(w*dpi.DpiScaleX,h*dpi.DpiScaleY,backdropArt,animate);
        var ratio = activeArt is { } img ? (double)img.PixelWidth / img.PixelHeight : 1;
        signature = framed && !film && w >= 896 && h >= 525 && !p.Centered;
        ShowEl(cinema, backdropArt); ShowEl(lastCinema, backdropArt);
        ShowEl(haze, !animate && !backdropArt && field != 3); ShowEl(living, animate);
        ShowEl(theatreShade, lyric || field == 3 || signature);
        theatreShade.Background = gallery ? new LinearGradientBrush(Color.FromArgb(110, targetA.R, targetA.G, targetA.B), Color.FromArgb(72, targetB.R, targetB.G, targetB.B), 122) : lyric ? Glass((byte)(backdropArt ? 162 : 74)) : signature ? new LinearGradientBrush(Color.FromArgb(0, 6, 7, 9), Color.FromArgb(138, 6, 7, 9), 0) : Glass(190);
        ShowEl(topShade, true); veil.Opacity = film ? .55 : .69;
        cinema.RenderTransformOrigin = tones.Focus;
        footer.Background = ambient ? Shade((0, 33), (.35, 63), (.7, 103), (1, 181)) : backdropArt ? Shade((0, 0), (.36, 0), (.59, 55), (.79, 196), (1, 226)) : signature ? Shade((0, 9), (.49, 0), (1, 80)) : Shade((0, 12), (.33, 0), (.69, 69), (1, 182));
        ShowEl(header, !ambient); ShowEl(art, framed || split);
        ShowEl(copy, !lyric && !ambient || ambient && p.ShowTrack && !lyric);
        ShowEl(clockPane, ambient && p.ShowClock); ShowEl(lyricPane, lyric);
        double top = film && !fill && w < 1060 ? 102 : big ? 92 : 62, deckHeight = PlaceDeck(w, h, big), bottom = h - deckHeight;
        double avail = bottom - top, meta = big ? Math.Clamp(h * .138, 88, 152) : 88;
        bool longer = title.Text.Length > (big ? 36 : 25);
        double ts = (big ? Math.Clamp(h * (backdropArt ? .064 : .046), 29, 72) : backdropArt ? 34 : 26) * (longer ? .8 : 1);
        title.FontSize = Math.Min(ts * p.TextSize, longer ? meta * .31 : meta * .45);
        title.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        title.LineHeight = Math.Ceiling(title.FontSize * 1.22); title.MaxHeight = title.LineHeight * (longer ? 2 : 1) + 1;
        byline.Text = artist.Text + (album.Text.Length > 0 ? "    ·    " + album.Text : "");
        byline.ToolTip = byline.Text; byline.FontSize = big ? Math.Clamp(h * .022, 16, 26) : 15;
        double area = Math.Max(40, avail - meta - (big ? 16 : 6));
        double limit = split ? w * .35 : big ? w * (film ? .89 : .59) : w - 54;
        double aw = Math.Min(limit, area * ratio) * (framed && !film ? p.CoverSize : 1), ah = aw / ratio;
        if (split) { ah = Math.Min(avail * .78, aw / ratio); aw = ah * ratio; }
        if ((film || split) && activeArt != null)
        {
            aw = Math.Min(aw * (gallery ? .90 : 1), activeArt.PixelWidth * 1.08 / dpi.DpiScaleX); ah = aw / ratio;
        }
        if (signature) { aw = Math.Min(w * .431, (h - 140) * ratio) * p.CoverSize; ah = aw / ratio; }
        if(activeArt!=null&&!film&&!split){aw=Math.Min(aw,activeArt.PixelWidth*1.15/dpi.DpiScaleX);ah=aw/ratio;}
        double ay = signature ? (h - ah) / 2 + 11 : split ? top + (avail - ah) / 2 : top + Math.Max(0, (area - ah) * .58);
        Box(art, signature ? w * .292 - aw / 2 : split ? w * .06 + (w * .35 - aw) / 2 : (w - aw) / 2, ay, aw, ah);
        double radius = big ? 12 : 11;
        art.Clip = new RectangleGeometry(new Rect(0, 0, aw, ah), radius, radius);
        rim.CornerRadius = new(radius);
        Box(copy, w * .045, framed ? ay + ah + (big ? 10 : 4) : bottom - meta - 6, w * .91, meta);
        title.TextAlignment = byline.TextAlignment = signature ? TextAlignment.Left : TextAlignment.Center;
        if (signature)
        {
            double tx = w * .567, width = w * .37, cy = h * .5 + 8;
            double span = Math.Min(1.42, Math.Min(w / 1130, h / 723));
            double headline = Math.Clamp(60 * span * p.TextSize * (longer ? .69 : 1), 26, h * .111);
            var ft = new FormattedText(title.Text, System.Globalization.CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(title.FontFamily, title.FontStyle, title.FontWeight, title.FontStretch), headline, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            while (ft.Width > width * (longer ? 1.68 : .98) && headline > 29) { headline *= .94; ft.SetFontSize(headline); }
            title.FontSize = headline; title.LineHeight = Math.Ceiling(headline * 1.22); title.MaxHeight = 2 * title.LineHeight + 1;
            byline.FontSize = Math.Clamp(19 * span, 16, 25);
            double boxHeight = title.LineHeight * (ft.Width > width ? 2 : 1) + byline.FontSize * 1.55 + 10;
            Box(copy, tx, cy - boxHeight * .69 - 37 * span, width, boxHeight);
            PlaceSignature(tx, cy + boxHeight * .31 - 12 * span, width, span);
        }
        double clockH = Math.Min(h * .31, 352);
        ShowEl(clockShade,ambient&&p.ShowClock&&backdropArt);
        if(clockShade.Visibility==Visibility.Visible){
            double cx=p.ClockPosition switch{1=>.16,2=>.84,_=>.5};
            var origin=new Point(cx,(lyric?.035:.26)+clockH*.5/h);
            clockShade.Background=new RadialGradientBrush(Color.FromArgb(158,6,7,11),Color.FromArgb(0,6,7,11)){
                Center=origin,GradientOrigin=origin,RadiusX=.38,RadiusY=.40
            };
        }
        Box(clockPane, w * .045, lyric ? h * .035 : h * .26, w * .91, clockH);
        clock.TextAlignment = date.TextAlignment = p.ClockPosition switch { 1 => TextAlignment.Left, 2 => TextAlignment.Right, _ => TextAlignment.Center };
        clock.FontSize = Math.Min(w * .22, Math.Min(clockH * .57, h * (lyric ? .115 : .147) * p.ClockSize));
        date.FontSize = Math.Clamp(h * .023 * p.ClockSize, 15, 31);
        double ly = ambient ? p.ShowClock ? h * .36 : h * .06 : big ? top + 4 : top + 6;
        double lx = split ? w * .465 : big ? w * .095 : 18;
        Box(lyricPane, lx, ly, w - lx - (split ? w * .06 : lx), bottom - ly - 3);
        verses.Margin = new(0, 0, 0, ambient ? 0 : 45);
        styleButton.Content = w < 520 ? "Style" : styles[p.Style];
        credit.MaxWidth = Math.Max(60, lyricPane.Width - 310); credit.ToolTip = credit.Text;
        ShowEl(credit, lyricPane.Width > 500);
        int selected = lyric ? 2 : p.Presentation;
        for (int i = 0; i < choices.Count; i++)
        {
            choices[i].Background = i == selected ? new SolidColorBrush(Color.FromArgb(43, 255, 255, 255)) : Brushes.Transparent;
            choices[i].Foreground = i == selected ? Brushes.White : Ink("#CECBCD");
        }
        lighting.Foreground = p.Light ? accent : Brushes.White; lyrics.Foreground = lyric ? accent : Brushes.White;
        ShowEl(fit, film && track?.Stream == null); ShowEl(lyricButtons, !ambient && track?.Stream == null);
        fit.Content = fill ? "Cinema Fill" : animate ? "Living Cinema" : "Gallery";
        ShowEl(marker, lyric && !ambient && w >= 1050);
        Box(marker, 24, 22, Math.Min(260, w * .225), 36);
        ShowEl(miniature, activeArt != null); Box(miniature, 0, 0, 36, 36); miniature.Clip = new RectangleGeometry(new(0, 0, 36, 36), 6, 6); legend.Margin = new(46, 0, 0, 0);
    }
}
