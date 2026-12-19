using System;
using System.Windows;
using System.Windows.Media;
partial class PanelView
{
    void Artwork(double x, double y, double w)
    {
        if (art != null)
            g.DrawRoundedRectangle(new ImageBrush(art) { Stretch = Stretch.UniformToFill }, null,
                                   R(x, y, w, w), w * .065, w * .065);
        else
        {
            Grad(x, y, w, w, s.Skin == 1 ? "473430" : "133A4C", "0A0E16", w * .065);
            for (int i = 0; i < 22; i++)
                g.DrawEllipse(null, new Pen(C(i % 3 == 0 ? "394955" : "2A3C47"), 1.6),
                              new Point(x + w * .5, y + w * .5), w * (.43 - i * .012), w * (.43 - i * .012));
            Dot(x + w * .5, y + w * .5, w * .16, led);
            Dot(x + w * .5, y + w * .5, w * .038, "09121C");
        }
    }
    void Transport(double x, double y, double w, double height)
    {
        var t = s.Now;
        for (int i = 0; i < 3; i++)
        {
            string name = i == 0 ? "Prev" : i == 1 ? "Play" : "Next";
            double cx = x + w * (i + .5) / 3, cy = y + height / 2;
            bool active = i == 0 ? t.CanPrev : i == 1 ? t.CanPlay : t.CanNext;
            if (i == 1)
                Dot(cx, cy, height * .47, active ? led : "43525B");
            string fill = i == 1 ? "10161B" : active ? "F4F5FA" : "66727D";
            g.PushTransform(new TranslateTransform(cx, cy));
            g.PushTransform(new ScaleTransform((i == 0 ? -1 : 1) * height / 90, height / 90));
            if (i == 1 && t.Playing)
            {
                Box(-13, -15, 9, 30, fill, 2);
                Box(4, -15, 9, 30, fill, 2);
            }
            else
            {
                g.DrawGeometry(C(fill), null, Geometry.Parse("M-10,-16 L16,0 -10,16 Z"));
                if (i != 1)
                    Box(14, -16, 5, 32, fill, 2);
            }
            g.Pop();
            g.Pop();
            Bind(name, x + w * i / 3, y, w / 3, height, 0, active);
        }
    }
    void Gauge(double x, double y, double w, float peak, string label)
    {
        Grad(x, y, w, 156, "1B181B", "100F12", 12);
        double cx = x + w / 2, cy = y + 148;
        for (int i = 0; i < 37; i++)
        {
            double a = -1.05 + i * 2.1 / 36;
            double length = i % 6 == 0 ? 19 : 9;
            Line(cx + 135 * Math.Sin(a), cy - 135 * Math.Cos(a), cx + (135 - length) * Math.Sin(a),
                 cy - (135 - length) * Math.Cos(a), i < 29 ? "EAC99C" : "FF6252", i % 6 == 0 ? 3 : 2);
        }
        double angle = -1.05 + 2.1 * Shell.Clamp(1 + 20 * Math.Log10(.0001 + peak) / 46);
        Text(label + "    VU", x, y + 74, 25, "F5CD94", w, true);
        Line(cx, cy, cx + 130 * Math.Sin(angle), cy - 130 * Math.Cos(angle), "FF7847", 3);
        Dot(cx, cy, 8, "B5AEA8");
    }
    void Rim(double x, double y, double width, double height)
    {
        Grad(x, y, width, height, "81858B", "141517", 34);
        Grad(x + 5, y + 5, width - 10, height - 11, "42464B", "222325", 31);
        Box(x + 21, y + 21, width - 42, height - 42, "06070A", 25, "65686B");
        Grad(x + 31, y + 28, width - 62, height - 62, "2F3339", "06070B", 20);
        Box(x + 37, y + 35, width - 74, height - 76, "070A0F", 16);
    }
}
