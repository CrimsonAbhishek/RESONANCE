using System.Windows.Documents;

internal sealed partial class LyricScene
{
    static double Unit(double x) => Math.Clamp(x, 0, 1);
    static double Ease(double x) { x = Unit(x); return x * x * (3 - 2 * x); }
    static double Decay(double t) => (1 - t) * (1 - t) * (1 - t);

    public double Transition(double previousSpan)
    {
        if (Index < 1 || still || quiet || Overflow || Silent || style == 1 || (style == 2 && timed) ||
            Math.Min(previousSpan, Span) < .46) return 0;
        double window = Math.Min(previousSpan, Span);
        // Leave a longer beat between clauses when both cues have room for it.
        bool stop = previous?.TrimEnd() is { Length: > 0 } phrase && ".!?؟।۔…".Contains(phrase[^1]);
        double length = style is 3 or 9 ? .44 : style == 0 ? .34 : .26;
        return Math.Min(length + (stop && window > 2 ? .055 : 0), window * .18);
    }

    // Wipes use complementary regions on adjacent scene surfaces. Quieter modes
    // dissolve with a short low-alpha crossover, never two full-strength lead lines.
    public void Composite(double progress, bool outgoing, bool reverse)
    {
        if (progress >= 1)
        {
            if(Surface.Clip==null && Surface.Opacity==(outgoing?0:1))return;
            Surface.Clip = null;
            Surface.Opacity = outgoing ? 0 : 1;
            return;
        }
        if (style is 0 or 2 or 8)
        {
            double slide = Ease(outgoing ? progress * 1.48 : (progress - .18) / .82);
            bool vertical = style == 8;
            double fraction = outgoing ? 1 - slide : slide;
            double start = (outgoing ^ (!vertical && reverse)) ? 1 - fraction : 0;
            curtain.Rect = vertical ? new(0, start * height, width, height * fraction)
                                    : new(start * width, 0, width * fraction, height);
            Surface.Clip = curtain;
            Surface.Opacity = outgoing ? 1 - .92 * slide : 1;
        }
        else
        {
            Surface.Clip = null;
            Surface.Opacity = outgoing ? 1 - Ease(progress / .51) : Ease((progress - .35) / .65);
        }
    }

    // The interpolation below only animates an underline's entrance. Its location
    // always follows a supplied timestamp. There is no invented syllable progress.
    internal void ResolvePendingCue(double mediaTime)
    {
        if (activeWord != null && cueWidth == 0) Cue(mediaTime);
    }

    void Cue(double mediaTime)
    {
        if (words.Count == 0) return;
        int word = -1;
        for (int i = 0; i < words.Count && words[i].Time <= mediaTime; i++) word = i;
        if (word != Highlight)
        {
            if (activeWord != null) activeWord.Trace.Opacity = 0;
            Highlight = word;
            for (int i = 0; i < words.Count; i++)
                words[i].Run.Foreground = i == word ? accent : i < word ? white : dim;
            activeWord = word < 0 ? null : words[word];
            cueWidth = 0;
        }
        if (activeWord == null) return;
        var active = activeWord;
        if (cueWidth == 0)
        {
            var from = active.Run.ContentStart;
            var to = active.Run.ContentEnd;
            if (!from.HasValidLayout || !to.HasValidLayout) return;
            var a = from.GetCharacterRect(LogicalDirection.Forward);
            var b = to.GetCharacterRect(LogicalDirection.Backward);
            if (a.IsEmpty || b.IsEmpty || Math.Abs(a.Top - b.Top) > 2) { cueWidth = -1; return; }
            double left = Math.Max(0, Math.Min(a.Left, b.Left));
            double right = Math.Min(active.Block.ActualWidth, Math.Max(a.Left, b.Left));
            if (right - left < 3) { cueWidth = -1; return; }
            cueWidth = (right - left) * .94;
            cueLeft = left;
            cueY = a.Bottom + 1.5;
            active.Trace.Opacity = .86;
        }
        if (cueWidth < 0) return;
        double enter = still || quiet ? 1 : Ease((mediaTime - active.Time) / .132);
        double extent = cueWidth * (.15 + .85 * enter);
        var transform=(MatrixTransform)active.Trace.RenderTransform;
        if(transform.Matrix.M11==extent && transform.Matrix.OffsetY==cueY &&
            transform.Matrix.OffsetX==cueLeft+(rtl?cueWidth-extent:0))return;
        transform.Matrix = new Matrix(extent, 0, 0,
            Math.Clamp(active.Block.FontSize * .032, 1, 4), cueLeft + (rtl ? cueWidth - extent : 0), cueY);
    }

    public bool Reverse => rtl;
    // Continuous phrase motion is sampled from playback time, including backward seeks.
    public void Pose(double time)
    {
        Cue(time);
        double age = Index < 0 ? 1 : Math.Max(0, time - line.At);
        double direction = rtl ? -1 : 1;
        bool hold = still || Silent || Span < .36;
        // Never skip Cue. Word highlights can change after every plane has landed.
        double travel=Ease(age/Math.Max(Span, .45));
        double lift=1-Math.Exp(-age*4);
        if (panel != null)
        {
            double sweep = Unit(age / Math.Min(.57, Span * .32));
            panel.ScaleX = hold || quiet ? 0 : (1 - Decay(sweep)) * (1 - Ease((sweep - .43) / .57));
        }
        if (satellite != null)
        {
            double angle = -.86 + (hold ? 0 : age * .27);
            satellite.X = direction * Math.Cos(angle) * width * .4595;
            satellite.Y = Math.Sin(angle) * height * .3045;
        }
        foreach (var part in parts)
        {
            double duration = Math.Min(style is 3 or 9 ? .65 : .43, Span * .30);
            double delay = Math.Min(.053, Span * .034) * part.Sequence;
            double step = hold || Index == 0 && line.At <= .01 ? 1 : Unit((age - delay) / duration);
            double k = Decay(step);
            double x = 0, y = 0, scale = 1, skew = 0, opacity = 1;
            if (!hold) switch (style)
                {
                    case 0:
                        y = part.Clearance * .86 * k;
                        x = part.Secondary ? 0 : (part.Sequence == 0 ? .033 : -.021) * width * k;
                        break;
                    case 1:
                        // The active word is readable from the first source timestamp.
                        x = part.Secondary ? .014 * width * k : 0;
                        break;
                    case 2:
                        scale = 1 - .17 * k;
                        x = (part.Sequence == 0 ? -.043 : .043) * width * k;
                        break;
                    case 3:
                        y = part.Clearance * (.46 * Math.Sin(age * 1.04 + part.Sequence * 1.87) + .43 * k);
                        x = Math.Min(.008 * width, 12) * Math.Sin(age * .59 + part.Sequence * 1.2);
                        break;
                    case 4:
                        scale = 1 - (part.Secondary ? .05 : .14) * k;
                        break;
                    case 5:
                        // Uniform scale with a damped overshoot. Do not squash the glyphs.
                        scale = Math.Min(part.MaxScale, 1 - .14 * k * Math.Cos(step * 10.2));
                        y = part.Clearance * .67 * k;
                        break;
                    case 6:
                        if (part.Secondary)
                        {
                            scale = .91;
                            x = (part.Sequence == 1 ? 1 : -1) * width * .028 * Math.Sin(age * .51);
                        }
                        else scale = 1 - .085 * k;
                        break;
                    case 7:
                        x = width * .03 * k;
                        if (!quiet) opacity = .38 + .62 * Ease(step * 1.7);
                        break;
                    case 8:
                        y = part.Slot.Height * -.32 * k;
                        break;
                    case 9:
                        scale = .982 + .018 * Ease(age / Math.Clamp(Span, 1, 7));
                        y = part.Clearance * .62 * k;
                        break;
                    case 10:
                        double sign = part.Sequence == 0 ? 1 : -1;
                        scale = 1 - (.18 + .065 * part.Sequence) * k;
                        x = sign * width * (.031 * k + .006 * Math.Sin(age * .79));
                        skew = sign * Math.Min(1.9, part.Clearance * 85 / part.Slot.Width) * (.58 + .42 * k);
                        if (part.Echo1 != null)
                        {
                            double d = direction * sign * (1.6 + 7 * k + .65 * Math.Cos(age * 1.4));
                            part.Echo1.X = d; part.Echo1.Y = 1.7;
                            part.Echo2.X = d * 1.8; part.Echo2.Y = 3.7;
                        }
                        break;
                }
            if(!hold && !part.Secondary)
            {
                // Keep shaped runs intact. Gliding inward leaves the measured
                // type bounds intact and never guesses word timings.
                double progress=Ease((age-delay)/Math.Max(Span-delay,.45));
                double weight=style is 0 or 2 ? .072 : .04;
                scale*=1-weight*(1-progress);
                y+=Math.Min(12,part.Clearance*.32)*(1-2*travel);
                if(!quiet)opacity*=.74+.26*lift;
            }
            if (part.Mask && !hold && !quiet && step < .74)
            {
                double reveal = 1 - Decay(Unit(step / .74));
                double w = part.Slot.Width, h = part.Slot.Height;
                bool reverse = (style == 2 && part.Sequence == 1) ^ rtl;
                part.Gate.Rect = style == 8 ? new(0, 0, w, reveal * h)
                                            : new(reverse ? w * (1 - reveal) : 0, 0, w * reveal, h);
                part.Slot.Clip = part.Gate;
            }
            else if(part.Slot.Clip!=null) part.Slot.Clip = null;
            part.Slide.X = direction * x;
            part.Slide.Y = y;
            part.Size.ScaleX = part.Size.ScaleY = scale;
            part.Tilt.AngleY = direction * skew;
            part.Slot.Opacity = opacity * part.Strength;
        }
    }
}
