using System.Windows.Shapes;

internal sealed partial class LyricScene
{
    void Compose()
    {
        string text = line.Text;
        if (Silent)
        {
            // A timed instrumental gap is deliberately silent. Only pre-roll offers
            // a quiet preview of the opening line.
            if (Index < 0) Place(next, .07, .31, .86, .38, .74, Face.Medium, Align.Middle, .60, context: true);
            return;
        }
        if (width < 200 || height < 124 || text.Length > 200 || text.Contains('\n') || Span < .36)
        {
            Place(text, .025, .04, .95, .92, .90, Face.Display, Align.Middle, highlight: style is 1 or 2);
            return;
        }

        // Each style has its own phrase hierarchy. The ratios describe the usable
        // *typographic width* of a lead, not the proportion of words to cut.
        Phrase[] Plan(int max, double ratio) => Choreography.Group(line, max, ratio, dpi);
        switch (style)
        {
            case 0: // Editorial • pull quote with a sliding wash and a serif turn
                {
                    var ph = Plan(2, text.IndexOfAny(['—', ',', '،', '।']) >= 0 ? .52 : variant ? .61 : .40);
                    Place(previous, .032, .015, .84, .157, .375, Face.Medium, opacity: .56, context: true);
                    Stroke(.043, .201, .16, .201, .87, Math.Clamp(unit * .023, 1, 3));
                    Inset(.025, .242, variant ? .62 : .77, .266, .075);
                    if (ph.Length == 1)
                        Place(text, .034, .232, .90, .53, 1.25, Face.Heavy, mask: true);
                    else
                    {
                        string lead = ph[0].Read(text).TrimEnd();
                        string turn = ph[1].Read(text).TrimStart();
                        Place(lead, .034, .211, .93, .305, lead.Length < turn.Length ? 1.22 : .98, Face.Heavy, mask: true);
                        Place(turn, variant ? .145 : .074, .517, variant ? .81 : .887, .274,
                            turn.Length < lead.Length ? 1.18 : .96, Face.Italic, order: 1, inColor: true, mask: true);
                    }
                    Place(next, .032, .833, .90, .154, .40, Face.Medium, opacity: .64, context: true);
                    break;
                }
            case 1: // Karaoke • a dedicated full-width timed line and next-line cue
                Place(text, .034, .075, .93, .516, 1.24, Face.Heavy, Align.Start, highlight: true);
                Stroke(.046, .624, .953, .624, .45);
                Place(next, .08, .673, .88, .225, .56, Face.Medium, Align.End, .70, context: true);
                break;
            case 2: // Kinetic • opposing reveal shutters and a weight change
                {
                    var ph = Plan(2, variant ? .64 : .37);
                    if (ph.Length == 1)
                        Place(text, .035, .075, .93, .85, 2.45, Face.Condensed, Align.Middle, mask: !timed, highlight: true);
                    else
                    {
                        string first = ph[0].Read(text).TrimEnd(), last = ph[1].Read(text).TrimStart();
                        bool openingHero = first.Length < last.Length && variant;
                        double cut = openingHero ? .604 : .394;
                        Place(first, .022, .045, .948, cut - .05, openingHero ? 1.92 : 1.17,
                            openingHero ? Face.Condensed : Face.Display, mask: !timed, highlight: true);
                        Place(last, .03, cut, .944, .948 - cut, openingHero ? 1.09 : 2.02,
                            openingHero ? Face.Display : Face.Condensed, Align.End, order: 1,
                            inColor: true, mask: !timed, highlight: true, offset: text.Length - last.Length);
                    }
                    break;
                }
            case 3: // Floating • irregular leading, alternating anchors and subtle lift
                {
                    var ph = Plan(3, .31);
                    if (ph.Length == 1)
                    {
                        Place(text, .065, .203, .87, .594, 1.10, Face.Italic, Align.Middle);
                        break;
                    }
                    for (int i = 0; i < ph.Length; i++)
                    {
                        bool right = (i % 2 == 1) ^ variant;
                        double top = ph.Length == 2 ? .14 + i * .375 : .023 + i * .325;
                        Place(ph[i].Read(text).Trim(), right ? .149 : .042, top, .81, ph.Length == 2 ? .34 : .292,
                            i == 1 ? 1.15 : .89, i == 1 ? Face.Italic : Face.Book,
                            right ? Align.End : Align.Start, order: i, inColor: i == 1);
                    }
                    break;
                }
            case 4: // Focus • context outside the central plane
                Place(previous, .09, .021, .82, .179, .47, Face.Medium, Align.Middle, .49, context: true);
                Place(text, .024, .234, .952, .532, 1.15, Face.Display, Align.Middle);
                Place(next, .09, .80, .82, .179, .47, Face.Medium, Align.Middle, .57, context: true);
                break;
            case 5: // Elastic • restrained typographic spring, no glyph stretching
                {
                    var ph = Plan(2, .54);
                    Stroke(.038, .105, .038, .888, .74, Math.Clamp(unit * .03, 1.5, 4));
                    if (ph.Length == 1) Place(text, .075, .12, .89, .76, 1.70, Face.Heavy);
                    else
                    {
                        Place(ph[0].Read(text).TrimEnd(), .075, .091, .889, .47, 1.67, Face.Heavy);
                        Place(ph[1].Read(text).TrimStart(), .078, .57, .884, .317, 1.04,
                            Face.Book, Align.Start, order: 1, inColor: true);
                    }
                    break;
                }
            case 6: // Orbit • a figure stays in the frame, only its context travels
                {
                    var ellipse = new Ellipse
                    {
                        Width = width * .919,
                        Height = height * .609,
                        Stroke = accent,
                        StrokeThickness = 1.15,
                        Opacity = .48
                    };
                    Anchor(ellipse, width * .0405, height * .1955);
                    Dot(.5, .5, Math.Clamp(unit * .082, 4, 11), true);
                    Place(previous, .139, .01, .722, .151, .393, Face.Medium, Align.Middle, .64, 1, true);
                    Place(text, .128, .346, .744, .308, 1.01, Face.Book, Align.Middle);
                    Place(next, .139, .84, .722, .151, .393, Face.Medium, Align.Middle, .65, 2, true);
                    break;
                }
            case 7: // Constellation • a narrow spine leaves clear reading lanes
                {
                    var ph = Plan(4, .30);
                    int count = ph.Length;
                    double lead = count == 2 ? .115 : .045;
                    double step = (1 - 2 * lead) / count;
                    double lastX = 0, lastY = 0;
                    for (int i = 0; i < count; i++)
                    {
                        double center = lead + step * (i + .5);
                        double x = (i % 2 == 0) ^ variant ? .057 : .133;
                        if (i > 0) Stroke(lastX, lastY, x, center, .47);
                        lastX = x; lastY = center;
                        Dot(x, center, Math.Clamp(unit * .079, 5, 10));
                        double start = i % 2 == 0 ? .183 : .264;
                        Stroke(x, center, start - .011, center, .37);
                        Place(ph[i].Read(text).Trim(), start, center - step * .437, .97 - start, step * .874,
                            i == count - 1 ? 1.15 : .85, i == count - 1 ? Face.Italic : Face.Display,
                            order: i, inColor: i == count - 1, mask: true);
                    }
                    break;
                }
            case 8: // Cascade • stronger type as the reading eye descends
                {
                    var ph = Plan(4, .25);
                    double step = .922 / ph.Length;
                    for (int i = 0; i < ph.Length; i++)
                    {
                        double left = .034 + i * (ph.Length > 3 ? .103 : .141);
                        Place(ph[i].Read(text).Trim(), left, .032 + i * step, .969 - left,
                            step * .964, .80 + i * .16, i == 0 ? Face.Medium : Face.Heavy,
                            order: i, inColor: i == 0, mask: true);
                    }
                    break;
                }
            case 9: // Cinema • one unbroken reading plane
                Place(text, .047, .16, .906, .68, 1.17, Face.Book, Align.Middle);
                break;
            case 10: // Dimensional • perspective planes with restrained afterimages
                {
                    var ph = Plan(2, .46);
                    if (ph.Length == 1)
                        Place(text, .039, .163, .922, .674, 1.62, Face.Heavy, Align.Middle);
                    else
                    {
                        Place(ph[0].Read(text).TrimEnd(), .075, .076, .85, .33, 1.08,
                            Face.Medium, Align.Middle, .89, inColor: true);
                        Place(ph[1].Read(text).TrimStart(), .035, .412, .93, .481, 1.61, Face.Heavy, Align.Middle, order: 1);
                    }
                    break;
                }
        }
    }
}
