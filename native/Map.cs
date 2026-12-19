using System;
using System.Windows;
using System.Windows.Media;
partial class PanelView
{
    void Road(string path, string color, double width)
    {
        g.DrawGeometry(null,
                       new Pen(C(color), width) { StartLineCap = PenLineCap.Round,
                                                  EndLineCap = PenLineCap.Round,
                                                  LineJoin = PenLineJoin.Round },
                       Geometry.Parse(path));
    }
    void Map(double x, double y, double w, double h, bool full)
    {
        g.PushTransform(new TranslateTransform(x, y));
        g.PushClip(new RectangleGeometry(R(0, 0, w, h), 26, 26));
        Box(0, 0, w, h, Day ? "D9E0E5" : "192535");
        double scale = Math.Pow(1.25, os.Zoom);
        g.PushTransform(new MatrixTransform(scale, 0, 0, scale, w * .5 + os.PanX, h * .61 + os.PanY));
        string side = Day ? "F7FAFD" : "334051", main = Day ? "FFFFFF" : "526174";
        g.PushTransform(new RotateTransform(-17));
        for (int i = -18; i <= 18; i++)
        {
            Line(-1250, i * 62, 1250, i * 62, side, i % 4 == 0 ? 9 : 5);
            Line(i * 88, -1000, i * 88, 1000, side, i % 3 == 0 ? 8 : 4);
        }
        Box(94, -242, 163, 110, Day ? "93D6AD" : "1B5047", 12);
        Box(-347, 72, 164, 103, Day ? "93D6AD" : "1B5047", 12);
        g.Pop();
        string river = "M-1220,650 Q-120,170 140,126 C400,79 150,-190 650,-370 L1240,-510";
        Road(river, Day ? "64BBF3" : "135C88", 77);
        Road("M-1020,-300 Q-170,237 620,-209 L1110,-680", main, 13);
        Road("M-800,-820 L-139,-103 30,-151 230,104 920,432", main, 11);
        Road("M-900,410 L-203,20 0,0 130,347 542,610", main, 11);
        double[] px = { 222, 104, -227 }, py = { -125, -201, -84 };
        string route =
            new[] { "M0,0 L-35,-113 91,-152 131,-101 222,-125", "M0,0 L-35,-113 30,-134 14,-176 104,-201",
                    "M0,0 L-35,-113 -136,-82 -154,-105 -227,-84" }[os.Route];
        Road(route, "09215D", 19);
        Road(route, IsApple ? "328AFF" : "46D5FB", 11);
        Dot(px[os.Route], py[os.Route], 17, "FF5652");
        Dot(px[os.Route], py[os.Route], 6, "FFFFFF");
        Label("City Park", 55, -226, 17, 144, true, Day ? "167153" : "88D8AC");
        Label("Lake Road", -253, -39, 17, 144, true, Day ? "576577" : "AEBFD1");
        Label("Harbour", 150, 25, 18, 170, true, Day ? "155B80" : "A5DAF2");
        Label("Station", -309, -130, 18, 125, true, Day ? "576577" : "AEBFD1");
        Dot(0, 0, 34, "462294FF");
        Dot(0, 0, 23, "FFFFFF");
        Dot(0, 0, 20, "167BFF");
        g.DrawGeometry(Brushes.White, null, Geometry.Parse("M0,-14 L11,10 0,5 -11,10Z"));
        g.Pop();
        Box(17, 17, 330, 99, IsApple ? "125E46" : "11483E", 22);
        Symbol("\uE7C2", 64, 65, 46, "FFFFFF");
        Label(new[] { "400 m", "650 m", "250 m" }[os.Route], 107, 23, 34, 214);
        Label(os.Destination, 108, 68, 24, 214, false, "D1FFE9");
        Box(17, h - 92, 277, 74, Card, 20);
        Label(new[] { "8 min   •   3.1 km", "12 min   •   5 km", "5 min   •   1.8 km" }[os.Route], 22, h - 75,
              26, 265, true, Ink);
        Label("SIMULATED", w - 172, h - 50, 18, 145, true, Day ? "15243B" : "E6F1FF");
        g.Pop();
        g.Pop();
        if (!full)
        {
            Link("Maps", x, y, w, h);
            return;
        }
        Link("Pan map", 0, 0, w, h);
        Chip("Destination", "Change stop", 375, 24, 220, 68);
        Chip("Dashboard", "Dashboard", 920, 24, 251, 68);
        Chip("Zoom in", "+", 1083, 124, 86, 75);
        Chip("Zoom out", "−", 1083, 211, 86, 75);
        Chip("Recenter", "Recenter", 971, 318, 198, 68);
    }
}
