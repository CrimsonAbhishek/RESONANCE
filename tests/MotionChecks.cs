public partial class Player
{
    void LyricMotionChecks()
    {
        const int w = 768, h = 384, fps = 24;
        Directory.CreateDirectory("lyrics");
        var view = new VerseView();
        var look = new Preferences { Reduce = false };
        var song = Lyrics.Parse("[00:00]Before the city wakes\n[00:03]The river turns to gold\n[00:05.50]After the rain\n[00:09]First light");
        view.Reset(song);
        var size = new Size(w, h);
        void Arrange()
        {
            view.Measure(size);
            view.Arrange(new Rect(size));
            view.UpdateLayout();
        }
        Arrange();
        byte[] Sample(int frame, bool save)
        {
            double time = Media.Clock(3, frame / (double)fps, 1, true, 12);
            view.Tick(time, look, Brushes.Bisque);
            Arrange();
            var image = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            var frameVisual = new DrawingVisual();
            using (var dc = frameVisual.RenderOpen())
                dc.DrawRectangle(Brushes.Black, null, new Rect(size));
            image.Render(frameVisual);
            image.Render(view);
            if (save)
            {
                var png = new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(image));
                using var file = File.Create($"lyrics/{look.Style * 72 + frame:D4}.png");
                png.Save(file);
            }
            var pixels = new byte[w*h*4];
            image.CopyPixels(pixels, w*4, 0);
            return pixels;
        }
        for (int i = 0; i <= 11; i++)
        {
            look.Style = i;
            byte[] prior = [], reference = [];
            bool moves = true;
            for (int f = 0; f < 72; f++)
            {
                var pixels = Sample(f, true);
                if (f is 28 or 62) moves &= view.Current.Index == (f == 28 ? 1 : 2);
                if (f is 3 or 4 or 28 or 29 or 56 or 57 or 62 or 63)
                    moves &= !pixels.AsSpan().SequenceEqual(prior);
                if (f == 28) reference = pixels;
                prior = pixels;
            }
            Check($"style {i} entrance, sustained motion, exit and handoff", moves);
            Check($"style {i} seek and pause pixels", reference.SequenceEqual(Sample(28, false)) &&
                reference.SequenceEqual(Sample(28, false)));
        }
    }
}
