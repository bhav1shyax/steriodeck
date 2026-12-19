using System;
using System.Linq;
using System.Windows.Media;

partial class PanelView
{
    static readonly Geometry[] traces =
        ("M0,6V1L1,0H3L4,1V6M0,3H4 M0,0H3L4,1V2L3,3H0V0M0,3V6H3L4,5V4L3,3 " +
         "M4,1L3,0H1L0,1V5L1,6H3L4,5 M0,0H2.8L4,1.2V4.8L2.8,6H0Z M4,0H0V6H4M0,3H3.5 M4,0H0V6M0,3H3.5 " +
         "M4,1L3,0H1L0,1V5L1,6H4V3H2 M0,0V6M4,0V6M0,3H4 M.5,0H3.5M2,0V6M.5,6H3.5 M1,0H4V5L3,6H1L0,5V4 " +
         "M0,0V6M4,0L0,3L4,6 M0,0V6H4 M0,6V0L2,3L4,0V6 M0,6V0L4,6V0 M0,1L1,0H3L4,1V5L3,6H1L0,5Z " +
         "M0,6V0H3L4,1V2L3,3H0 M0,1L1,0H3L4,1V5L3,6H1L0,5ZM2.4,4.4L4,6 M0,6V0H3L4,1V2L3,3H0M1,3L4,6 " +
         "M4,0H1L0,1V2L1,3H3L4,4V5L3,6H0 M0,0H4M2,0V6 M0,0V5L1,6H3L4,5V0 M0,0V3L2,6L4,3V0 " +
         "M0,0V6L2,3L4,6V0 M0,0L4,6M0,6L4,0 M0,0L2,3L4,0M2,3V6 M0,0H4L0,6H4 " +
         "M0,1L1,0H3L4,1V5L3,6H1L0,5ZM0,5L4,1 M.5,1.5L2,0V6M.5,6H3.5 M0,1L1,0H3L4,1V2L0,5V6H4 " +
         "M0,0H3L4,1V2L3,3H1M3,3L4,4V5L3,6H0 M3,6V0L0,4H4 M4,0H0V3H3L4,4V5L3,6H0 " +
         "M4,0H1L0,1V5L1,6H3L4,5V4L3,3H0 " +
         "M0,0H4L1,6 M0,1L1,0H3L4,1V2L3,3H1L0,2ZM1,3L0,4V5L1,6H3L4,5V4L3,3 M4,3H1L0,2V1L1,0H3L4,1V5L3,6H0 " +
         "M.5,3H3.5 M2,5.6V6 M0,6L4,0 M2,1.5V2M2,4V4.5 M0,0 M0,3H4M2,1V5 " +
         "M4,6L0,2V1L1,0H2L3,1V2L0,5L1,6H2L4,3 M3,0L1,2V4L3,6 M1,0L3,2V4L1,6 M2,0V1 M2,5L1,6 " +
         "M2,0V4M2,5.7V6 M0,1L1,0H3L4,1V2L2,3.5V4M2,5.7V6")
            .Split(' ')
            .Select(path =>
                    {
                        var geo = Geometry.Parse(path);
                        geo.Freeze();
                        return geo;
                    })
            .ToArray();

    void Fluorescent(string line)
    {
        var core = new Pen(C(led), .79) { StartLineCap = PenLineCap.Square, EndLineCap = PenLineCap.Square,
                                          LineJoin = PenLineJoin.Bevel };
        var halo = new Pen(C("2A" + led), 1.5) { LineJoin = PenLineJoin.Round };
        for (int i = 0; i < line.Length; i++)
        {
            if (line[i] == ' ')
                continue;
            var glyph = traces[alphabet.IndexOf(line[i])];
            g.PushTransform(new TranslateTransform(i * 6 + .5, .5));
            g.DrawGeometry(null, halo, glyph);
            g.DrawGeometry(null, core, glyph);
            g.Pop();
        }
    }
    void Readout(string source, double x, double y, double unit, int limit)
    {
        string cmd = Notice;
        if (cmd == "")
        {
            Pixels(source, x, y, unit, limit);
            return;
        }
        double width = unit * 6 * limit;
        Pixels(cmd, x, y, unit * Math.Min(1.0, limit / (double)cmd.Length), Math.Max(limit, cmd.Length));
        if (!s.ShowingVolume)
            return;
        double offset = (cmd.Length + 1) * 6 * unit;
        int count = Math.Min(32, (int)((width - offset) / (2 * unit)));
        for (int i = 0; i < count; i++)
        {
            double step = (width - offset) / count;
            Box(x + offset + i * step, y, step * .74, unit * 7,
                i < Math.Round(count * s.Level) ? led : "28" + led);
        }
    }
    void CoverTechLabels(int id)
    {
        if (id == 6)
        {
            ImagePart(surface, R(2090, 533, 232, 32), R(2074, 556, 290, 41), 3);
            Text("WMA / MP3 / CD", 2080, 562, 28, "B9BABB", 256, true);
        }
        else if (id == 3)
        {
            ImagePart(surface, R(2244, 412, 14, 22), R(2263, 411, 68, 23), 2);
        }
        else if (id == 5)
        {
            Box(2186, 334, 143, 23, "070708", 2);
            Text("OCS-04  DSP", 2186, 333, 18, "F0F0F0", 143, true);
        }
    }
}
