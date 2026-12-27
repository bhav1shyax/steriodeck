using System;
using System.Windows;
using System.Windows.Media;

partial class PanelView
{
    static readonly Rect[] chassis = { new Rect(1059, 214, 1487, 467), new Rect(1116, 215, 1123, 1035),
                                       new Rect(1059, 216, 1488, 466), new Rect(1161, 219, 1032, 666),
                                       new Rect(1059, 214, 1488, 468), new Rect(125, 440, 2437, 694),
        new Rect(1024,269,1499,464),new Rect(1498,244,1050,1046),new Rect(1061,225,1458,1026),new Rect(903,293,1595,720),
        new Rect(904,294,1591,480),new Rect(1059,216,1486,465),new Rect(1059,216,1486,465),new Rect(0,0,1800,880) };
    static readonly Rect[] windows = { new Rect(1381, 299, 1033, 226), new Rect(1257, 309, 845, 496),
                                       new Rect(1707, 459, 650, 137),  new Rect(1379, 359, 598, 305),
                                       new Rect(1711, 325, 654, 192),  new Rect(642, 573, 1705, 336),
        new Rect(1478,400,596,193),new Rect(1897,740,254,74),new Rect(1681,918,364,84),new Rect(1330,437,738,185),
        new Rect(1655,449,698,177),new Rect(1500,334,622,150),new Rect(1386,340,829,217),new Rect(205,543,726,95) };
    static readonly Rect auxiliary = new Rect(1591, 1088, 403, 77);
    Rect PanelBounds(Rect r, Rect c)
    {
        double k = 1800 / c.Width;
        return R((r.X - c.X) * k, (r.Y - c.Y) * k, r.Width * k, r.Height * k);
    }
    Rect CustomScreen(int id)
    {
        return PanelBounds(windows[id - 10], chassis[id - 10]);
    }
    void SwitchCap(string cmd, double x, double y, double w, double h, int arg = 0, double radius = 6)
    {
        var r = R(x, y, w, h);
        var down =
            pressed != null && pressed.Name == cmd && pressed.R == PanelBounds(r, chassis[s.Face - 10]);
        Box(x, y, w, h, "0A090A", radius);
        ImagePart(surface, r, down ? R(x + 2, y + 3, w - 4, h - 4) : r, radius);
        Control(cmd, x, y, w, h, arg);
    }
    void Encoder(double x, double y, double r)
    {
        double d = r * .75;
        g.PushTransform(new RotateTransform(s.CanVolume ? 280 * s.Level - 140 : 0, x, y));
        var cap = R(x - d, y - d, 2 * d, 2 * d);
        ImagePart(surface, cap, cap, d);
        g.Pop();
        Dial(x, y, r);
    }
    void CustomFace()
    {
        int id = s.Face, i = id - 10;
        led = new[] { "E7FFFF", "C1F6FF", "FFA746", "AEF9FF", "B7EDFF", "DDFFF2" }[i];
        dim = id == 12 ? "462B15" : "172E3C";
        if (loaded != id)
        {
            surface = FaceImage(id);
            loaded = id;
        }
        var c = chassis[i];
        var a = windows[i];
        double k = 1800 / c.Width;
        int first = Hits.Count;
        g.PushTransform(new MatrixTransform(k, 0, 0, k, -c.X * k, -c.Y * k));
        Geometry frame = new RectangleGeometry(c, id == 15 ? 55 : 15, id == 15 ? 55 : 15);
        if (id == 11)
        {
            frame = Geometry.Parse("M1162,215 H2193 V869 H2208 Q2239,869 2239,902 V1217 Q2239,1250 " +
                                   "2205,1250 H1146 Q1116,1250 1116,1218 V900 Q1116,869 1146,869 H1162Z");
            frame =
                new CombinedGeometry(GeometryCombineMode.Exclude, frame, new RectangleGeometry(auxiliary));
        }
        else if (id != 15 && id != 13)
            frame = new CombinedGeometry(GeometryCombineMode.Exclude, frame,
                                         new RectangleGeometry(R(2525, 669, 24, 14)));
        g.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude, frame, new RectangleGeometry(a)));
        ImagePart(surface, c, c, 0);
        g.Pop();
        if (id == 11)
            ImagePart(surface, R(2201, 1235, 12, 9), R(2218, 1235, 12, 9), 2);
        if (id == 12)
            TapeKeys();
        else if (id == 14)
            NightKeys();
        else if (id == 13)
            PrismKeys();
        else if (id == 11)
            TourKeys();
        else
            StudioKeys(id == 15);
        g.PushClip(new RectangleGeometry(a));
        Box(a.X, a.Y, a.Width, a.Height, "090D14");
        Glass(a.X, a.Y, a.Width, a.Height, id == 12 ? "22140B" : id == 14 ? "151B30" : "192430");
        if (!s.Browsing)
        {
            if (id == 12)
                TapeScreen();
            else if (id == 14)
                NightScreen();
            else if (id == 13)
                PrismScreen();
            else if (id == 11)
                TourScreen(a);
            else
                StudioScreen(a);
        }
        g.Pop();
        g.Pop();
        for (int j = first; j < Hits.Count; j++)
            Hits[j].R = PanelBounds(Hits[j].R, c);
    }
    void Legend(string label, double x, double y, double w, double h, double size)
    {
        Grad(x, y, w, h, "404044", "161618", 3);
        Text(label, x, y + (h - size * 1.3) * .5, size, "C9CDCF", w, true);
    }
    void TapeKeys()
    {
        SwitchCap("Equalizer", 1174, 307, 88, 88, 0, 44);
        SwitchCap("Music", 1302, 307, 88, 88, 0, 44);
        SwitchCap("Menu", 1456, 266, 99, 131);
        SwitchCap("Mute", 1563, 266, 98, 131);
        SwitchCap("Play", 1698, 266, 546, 129);
        Grad(1712, 297, 199, 22, "292929", "1E1E1F", 3);
        Text(s.Now.Playing ? "Ⅱ   PAUSE" : "▶   PLAY", 1716, 296, 17, "FDB25D");
        SwitchCap("Prev", 2285, 266, 101, 131);
        SwitchCap("Next", 2392, 266, 99, 131);
        Encoder(1207, 530, 86);
        for (int n = 0; n < 6; n++)
            SwitchCap("Preset", 1351 + n % 3 * 108, 451 + n / 3 * 81, 96, 68, n);
        SwitchCap("Display", 2410, 442, 81, 54);
        SwitchCap("Source", 2410, 513, 81, 55);
        SwitchCap("Folder", 2406, 593, 86, 80);
        ImagePart(surface, R(1340, 640, 331, 14), R(1336, 619, 341, 18), 1);
        Text("AUTO REVERSE   •   10 BAND EQUALIZER", 1336, 617, 16, "C4B699", 340, true);
    }
    void TapeScreen()
    {
        Pixels(Time(s.Now.Time), 1740, 473, 5.9, 6);
        if (Visualizing || s.Display == 2)
            Trace(1970, 472, 357, 42);
        else if (s.Display == 1)
            Bars(1970, 472, 357, 42, 28, 6);
        else
            for (int row = 0; row < 3; row++)
                for (int b = 0; b < 52; b++)
                {
                    double level = row == 0 ? s.FFT.Left : row == 1 ? s.Level : s.FFT.Right;
                    Box(1970 + b * 7, 476 + row * 13, 4.8, 9, b < level * 52 ? led : dim, 1);
                }
        Readout(Title, 1736, 524, 5.15, 20);
        Pixels(Artist, 1738, 570, 2.4, 40);
    }
    void NightKeys()
    {
        SwitchCap("Band", 1224, 282, 98, 40);
        SwitchCap("Source", 1332, 290, 109, 40);
        SwitchCap("Display", 1479, 277, 54, 54, 0, 27);
        SwitchCap("Curve", 1171, 350, 91, 78);
        SwitchCap("Mute", 1275, 359, 86, 76);
        SwitchCap("Prev", 1155, 439, 83, 76);
        SwitchCap("Next", 1256, 450, 84, 75);
        Encoder(1455, 470, 99);
        SwitchCap("Down", 1545, 363, 45, 46);
        SwitchCap("Play", 1563, 428, 66, 82);
        SwitchCap("Up", 1548, 533, 47, 43);
        SwitchCap("Menu", 2428, 360, 33, 27);
        SwitchCap("Music", 1153, 578, 65, 37);
        SwitchCap("Play", 1239, 585, 70, 35);
        SwitchCap("Shuffle", 1330, 592, 77, 30);
        SwitchCap("Stage", 1439, 604, 70, 21);
        for (int n = 0; n < 7; n++)
            SwitchCap(n == 4 ? "Folder" : "Preset", 1639 + 95 * n, 588, 76, 37, n > 4 ? n - 1 : n);
        SwitchCap("Equalizer", 2317, 580, 57, 44);
        SwitchCap("Menu", 2396, 580, 57, 44);
        Legend("LIST", 1161, 587, 53, 24, 16);
        Legend("PAUSE", 1245, 592, 58, 23, 15);
        Legend("MIX", 1341, 596, 59, 21, 14);
        Legend("DSP", 1444, 606, 59, 15, 12);
        Legend("FILE", 2019, 593, 60, 28, 17);
        Legend("5", 2111, 593, 65, 28, 20);
        Legend("6", 2210, 593, 61, 28, 20);
        Text("EQ", 2317, 589, 18, "0F3262", 57, true);
        Text("SET", 2396, 589, 18, "0F3262", 57, true);
    }
    void NightScreen()
    {
        Readout(Title, 1730, 339, 4.75, 15);
        led = "E8FAFF";
        Pixels(Artist, 1731, 403, 4.75, 15);
        Pixels(Time(s.Now.Time), 1984, 460, 4.6, 6);
        led = "72C9FF";
        Text(SourceName(), 2180, 335, 22, led, 166, true);
        Text("SOUND   " + s.Local.Dsp.Name.ToUpperInvariant(), 2171, 365, 17, "FFDB81", 181, true);
        Text("VOL  " + s.Percent, 1730, 463, 26, led);
        if (s.Display == 1)
            Trace(2170, 398, 174, 87);
        else
            Bars(2170, 398, 174, 87, s.Display == 2 ? 4 : s.FineBands ? 14 : 7, 12);
        Text(s.Now.Playing ? "▶  PLAY" : "Ⅱ  HOLD", 2170, 487, 17, "FFE388", 174, true);
    }
    void PrismKeys()
    {
        SwitchCap("Disc", 1233, 287, 57, 24);
        SwitchCap("Up", 1227, 410, 54, 77);
        SwitchCap("Down", 1227, 488, 54, 74);
        SwitchCap("Prev", 2074, 410, 54, 77);
        SwitchCap("Next", 2074, 488, 54, 74);
        SwitchCap("Music", 1236, 585, 46, 48);
        SwitchCap("Source", 2070, 582, 48, 51);
        SwitchCap("Stage", 1225, 664, 41, 42);
        SwitchCap("Display", 1249, 723, 37, 38);
        SwitchCap("Bass", 2084, 665, 40, 36);
        SwitchCap("Menu", 2063, 719, 43, 34);
        for (int n = 0; n < 6; n++)
            SwitchCap("Preset", 1316 + n * 73, 749 + Math.Min(14, n * 10), 58, 35, n);
        SwitchCap("Play", 1857, 744, 64, 48);
        SwitchCap("Equalizer", 1945, 764, 41, 39);
        SwitchCap("Mute", 1991, 745, 59, 45);
        SwitchCap("Shuffle", 1237, 809, 37, 21);
        SwitchCap("Repeat", 2082, 808, 36, 22);
        Legend("PLAY", 1865, 757, 46, 21, 14);
        Legend("EQ", 1951, 773, 29, 19, 13);
        Legend("MUTE", 1996, 757, 46, 21, 14);
        Legend("SET", 2068, 726, 35, 17, 11);
        Legend("BASS", 2086, 674, 36, 17, 11);
    }
    void PrismScreen()
    {
        foreach (double cx in new[] { 1417.0, 1937.0 })
            for (int i = 0; i < 8; i++)
            {
                double theta = Math.PI * i / 4;
                double dx = Math.Cos(theta), dy = Math.Sin(theta);
                Line(cx + dx * 3, 396 + dy * 3, cx + dx * 14, 396 + dy * 14, led, 2);
                Dot(cx + dx * 19, 396 + dy * 19, 1.8, led);
            }
        Readout(Title, 1450, 377, 4.95, 15);
        Pixels(Artist, 1452, 420, 2.3, 32);
        for (int j = 0; j < 28; j++)
            Box(1403 + j * 20, 442, 15, 10, j < 28 * s.Level ? (j > 22 ? "FF7358" : led) : "284259", 1);
        if (Visualizing || s.Display == 1)
        {
            Trace(1402, 463, 548, 184);
            return;
        }
        for (int b = 0; b < 24; b++)
        {
            double pitch = 18 + b * .42;
            for (int j = 0; j < 20; j++)
            {
                int f = Math.Abs(j * 2 - 19);
                double amp = s.Display == 2 ? (j < 10 ? s.FFT.Left : s.FFT.Right)
                                            : Math.Sqrt(s.FFT.Bars[19 - f]) * (.25 + .75 * f / 19.0);
                bool on = Math.Min(b, 23 - b) < amp * 12;
                double x = 1678 + (j - 10) * pitch, y = 460 + b * 8.2;
                if (on)
                    Box(x - 2, y - 2, pitch + 1, 11, "2071F8FF", 2);
                Box(x, y, pitch - 4, 6.4, on ? (j == 0 || j == 19 ? "EAFFFF" : "6AEDFF") : "2A3648", 1);
            }
        }
        foreach (double x in new[] { 1425.0, 1931.0 })
        {
            g.PushTransform(new RotateTransform(x < 1500 ? 22 : -22, x, 507));
            for (int b = 0; b < 5; b++)
                Dot(x, 507, 25 - b * 5, b % 2 == 0 ? "67EBFF" : "0B2438");
            g.Pop();
        }
    }

    void TourKeys()
    {
        SwitchCap("Disc", 2104, 1008, 54, 29);
        SwitchCap("Source", 1230, 1075, 50, 51);
        SwitchCap("Play", 1292, 1075, 49, 51);
        SwitchCap("Prev", 1235, 1139, 47, 50);
        SwitchCap("Next", 1297, 1139, 47, 50);
        SwitchCap("Mute", 1173, 1091, 36, 28);
        SwitchCap("Menu", 1177, 1171, 30, 30, 0, 15);
        Encoder(1421, 1135, 66);
        SwitchCap("Mode", 2046, 1076, 60, 23);
        SwitchCap("Repeat", 2122, 1076, 53, 23);
        SwitchCap("Equalizer", 2046, 1119, 60, 23);
        SwitchCap("Shuffle", 2122, 1119, 53, 23);
        SwitchCap("Music", 2046, 1164, 60, 23);
        Text("▶Ⅱ", 1292, 1086, 20, "164B2E", 49, true);
        Legend("VIEW", 2050, 1079, 50, 18, 13);
        Legend("EQ", 2050, 1121, 50, 18, 13);
        Legend("LIST", 2050, 1166, 50, 18, 13);
        Glass(1591, 1088, 403, 77);
        led = "F1FCFF";
        Pixels(s.Standby      ? "OFF"
               : s.Scene == 1 ? "CARPLAY"
               : s.Scene == 2 ? "ANDROID"
               : s.IsLocal    ? "USB"
                              : "AUX",
               1694, 1104, 5.5, 8);
        Bind("Display", 1591, 1088, 403, 77);
        led = "A5E9FF";
    }
    void TourScreen(Rect a)
    {
        if (s.Scene != 0)
        {
            bool apple = s.Scene == 1;
            var src = apple ? R(1051, 343, 1333, 520) : R(1010, 300, 1469, 588);
            double scale = a.Width / src.Width, dy = a.Y + (a.Height - src.Height * scale) / 2;
            int start = Hits.Count;
            var image = surface;
            surface = ProjectArt(apple);
            g.PushTransform(new MatrixTransform(scale, 0, 0, scale, a.X - src.X * scale, dy - src.Y * scale));
            Projection(apple);
            g.Pop();
            surface = image;
            for (int i = start; i < Hits.Count; i++)
            {
                var r = Hits[i].R;
                Hits[i].R = R(a.X + (r.X - src.X) * scale, dy + (r.Y - src.Y) * scale, r.Width * scale,
                              r.Height * scale);
            }
            return;
        }
        ImagePart(surface, R(1726, 311, 372, 205), R(1257, 309, 845, 209), 0);
        Grad(1257, 309, 845, 209, "35051932", "A1021025", 0);
        if (s.Display == 2 && art != null)
            g.DrawRectangle(new ImageBrush(art){Stretch=Stretch.UniformToFill},null,R(1902,324,176,176));
        var old = font;
        font = new Typeface(new FontFamily("Segoe UI"), FontStyles.Italic, FontWeights.Bold,
                            FontStretches.Condensed);
        string title = (Notice == "" ? Title : Notice).ToUpperInvariant();
        Text(title, 1293, 340, 41, "091827", 600);
        Text(title, 1291, 337, 41, "FFE57D", 600);
        font = old;
        Text(Artist.ToUpperInvariant(), 1297, 409, 29, "F3FCFF", 594);
        Text(Times, 1297, 451, 28, "FFFFFF");
        Bind("Music", 1259, 310, 842, 196);
        string[] hz = { "32",   "50", "80", "125", "200", "315", "500", "800",
                        "1.2K", "2K", "3K", "5K",  "8K",  "12K", "16K" };
        for (int i = 0; i < 15; i++)
        {
            double x = 1333 + 46.8 * i;
            int f = i * 2;
            for (int b = 0; b < 21; b++)
            {
                double y = 701 - b * 8.25;
                bool on = b < Math.Sqrt(s.FFT.Bars[f]) * 21;
                if (on)
                    Box(x - 3, y - 3, 39, 12, "206ADFFF");
                Box(x, y, 33, on ? 6 : 4, on ? led : "1F3546");
            }
            if (s.FFT.Peaks[f] > 0)
                for (int p = 0; p < 3; p++)
                    Box(x + 2 + p * 12, 702 - Math.Sqrt(s.FFT.Peaks[f]) * 169, 6, 5, "D4FFFF");
            Text(hz[i], x - 6, 715, 15, "92BDD6", 45, true);
        }
        if(Visualizing){Box(1332,530,692,179,"091625");VisualBand(1333,531,689,169);}
        else if (s.Display == 1)
            Trace(1333, 531, 689, 169);
        Bind("Display", 1260, 520, 840, 213);
        for (int j = 0; j < 5; j++)
        {
            Text((j == 0 ? "" : "-") + (j * 12), 1280, 529 + 41 * j, 14, led);
            Text((j == 0 ? "" : "-") + (j * 12), 2050, 529 + 41 * j, 14, led);
        }
        for (int j = 0; j < 3; j++)
        {
            double y = j == 2 ? 762 : 752 + j * 22;
            double x = j == 2 ? 1667 : 1332;
            Text(j == 2 ? "VOLUME" : j == 0 ? "L" : "R", x - 67, y - 5, 16, led, 63, true);
            Box(x, y, 225, 12, "24495D");
            Box(x + 1, y + 1, 223 * (j == 2 ? s.Level : j == 0 ? s.FFT.Left : s.FFT.Right), 10, led);
        }
        Bind("Volume", 1667, 742, 225, 48);
        Text(SourceName(), 1903, 750, 20, led, 184, true);
        Bind("Source", 1902, 742, 184, 48);
    }
    void StudioKeys(bool wide)
    {
        SwitchCap("Folder", wide ? 183 : 1100, wide ? 523 : 260, wide ? 98 : 59, wide ? 56 : 40);
        int[] rows = wide ? new[] { 555, 658, 776, 875 } : new[] { 282, 351, 434, 505 };
        string[] names = { "Menu", "Display", "Bass", "Source" };
        for (int i = 0; i < 4; i++)
            SwitchCap(names[i], wide ? 351 : 1203, rows[i], wide ? 130 : 82,
                      i == 3 ? (wide ? 100 : 63) : (wide ? 54 : 36));
        SwitchCap("Prev", wide ? 542 : 1314, wide ? 1016 : 597, wide ? 178 : 111, wide ? 46 : 30);
        SwitchCap("Next", wide ? 724 : 1427, wide ? 1016 : 597, wide ? 178 : 111, wide ? 46 : 30);
        int[] cols = wide ? new[] { 972, 1146, 1349, 1548, 1720, 1893, 2066 }
                          : new[] { 1578, 1683, 1805, 1926, 2032, 2135, 2241 };
        string[] row = { "Down", "Up", "Equalizer", "Stage", "Preset", "Preset", "Preset" };
        for (int i = 0; i < 7; i++)
            SwitchCap(row[i], cols[i], wide ? 1016 : 596, wide ? 136 : 81, wide ? 46 : 31, i < 4 ? 0 : i - 3);
        string[] labels = { "SET", "DISP", "BASS" };
        for (int i = 0; i < 3; i++)
            Legend(labels[i], wide ? 361 : 1211, rows[i] + (wide ? 10 : 6), wide ? 112 : 65, wide ? 32 : 23,
                   wide ? 24 : 16);
        string[] bottom = { "VOL −", "VOL +", "DSP", "STAGE", "PRESET 2", "PRESET 3", "PRESET 4" };
        for (int i = 0; i < 7; i++)
            Legend(bottom[i], cols[i] + 6, wide ? 1023 : 602, wide ? 124 : 69, wide ? 32 : 20,
                   wide ? 23 : 13);
    }
    void StudioScreen(Rect a)
    {
        int first = Hits.Count;
        double sx=Math.Min(a.Width/1033,a.Height/226),sy=sx;
        Box(a.X,a.Y,a.Width,a.Height,"080B10");
        a.Offset((a.Width-1033*sx)/2,(a.Height-226*sy)/2);
        g.PushTransform(new MatrixTransform(sx, 0, 0, sy, a.X, a.Y));
        Grad(0, 0, 1033, 226, "18161B", "080B10", 4);
        var dsp = s.Local.Dsp;
        if (Notice == "" && s.Now.Title == "")
            Pixels("NORM", 16, 13, 7.9, 4);
        else
            Readout(Title, 16, 19, 2.58, 15);
        Pixels(Artist, 16, 70, 2.35, 16);
        string[] captions = { "S.F.C.", "BASS", "LOUD", "HPF", "PLAY", "MUTE" };
        string[] actions = { "Stage", "Bass", "Loud", "HighPass", "Play", "Mute" };
        bool[] values = { dsp.Width != 1, dsp.Bass, dsp.Loud, dsp.HighPass, s.Now.Playing, s.Muted };
        for (int i = 0; i < 6; i++)
        {
            double x = 15 + i % 3 * 78, y = 102 + i / 3 * 36;
            Box(x, y, 72, 29, values[i] ? "FFCA65" : "493040", 3);
            if (!values[i])
                Box(x + 2, y + 2, 68, 25, "141419", 2);
            Text(captions[i], x, y + 2, 18, values[i] ? "382015" : led, 72, true);
            Control(actions[i], x, y, 72, 29);
        }
        Text(SourceName(), 16, 183, 19, "FFCF72", 220, true);
        Bind("Source", 15, 177, 222, 42);
        for (int i = 0; i < 6; i++)
        {
            double x = 265 + i * 104;
            bool on = dsp.Name == dsp.Label(i);
            Box(x, 12, 95, 27, on ? "FF7274" : "533442", 2);
            Box(x + 2, 14, 91, 23, on ? "631C2B" : "141219");
            Text(dsp.Label(i).ToUpperInvariant(), x, 13, 18, led, 95, true);
            Bind("Preset", x, 12, 95, 27, i);
        }
        string[] freq = { "60", "160", "400", "1K", "2.5K", "6.3K", "16K" };
        if(Visualizing)VisualBand(265,49,618,150);
        else for (int j = 0; j < 14; j++)
        {
            double x = 265 + 45 * j;
            int band = (int)Math.Round(j / 13.0 * 9);
            double amp = s.Display == 1   ? (dsp.Gain[band] + 12) / 24.0
                         : s.Display == 2 ? (j % 2 == 0 ? s.FFT.Left : s.FFT.Right)
                                          : s.FFT.Bars[j * 2];
            double peak = s.Display == 0 ? s.FFT.Peaks[j * 2] : amp;
            for (int b = 0; b < 18; b++)
            {
                double y = 194 - b * 8.35;
                bool on = b < (s.Display == 0 ? Math.Sqrt(amp) : amp) * 18;
                bool tip = peak > 0 &&
                           b == (int)Math.Min(17, Math.Floor((s.Display == 0 ? Math.Sqrt(peak) : peak) * 18));
                if (on || tip)
                    Box(x - 3, y - 3, 39, 13, "2250DBFF");
                Box(x, y, 33, 6.9, tip ? "70E5FF" : on ? "F4FFF4" : "20384B");
            }
            if (j % 2 == 0)
                Text(freq[j / 2], x, 200, 17, led, 79, true);
        }
        if(!Visualizing)for (int i = 0; i < 10; i++)
            Bind("Gain", 265 + i * 62, 49, 62, 151, i);
        Pixels(s.Percent.ToString("000"), 901, 15, 6, 3);
        Text("VOLUME", 898, 66, 18, "FFC865", 118, true);
        Bind("Volume", 898, 10, 118, 80);
        Pixels(Time(s.Now.Time), 901, 108, 3, 6);
        Text(s.IsLocal ? "DSP" : "MONITOR", 897, 167, 20, "FA907F", 120, true);
        Bind("Music", 897, 96, 120, 116);
        g.Pop();
        for (int j = first; j < Hits.Count; j++)
        {
            var r = Hits[j].R;
            Hits[j].R = R(a.X + r.X * sx, a.Y + r.Y * sy, r.Width * sx, r.Height * sy);
        }
    }
}
