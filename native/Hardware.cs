using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class PanelView
{
    static readonly Rect[] crops = { new Rect(0, 0, 1800, 670),      new Rect(941, 229, 1607, 797),
                                     new Rect(882, 176, 1683, 781),  new Rect(938, 254, 1613, 502),
                                     new Rect(1124, 222, 1424, 802), new Rect(1207, 276, 1326, 403),
                                     new Rect(237, 427, 2214, 659),  new Rect(676, 174, 1335, 722),
                                     new Rect(1060, 214, 1487, 468), new Rect(957, 281, 1582, 480) };
    public static int PhotoHeight(int id)
    {
        if (id >= 10)
            return (int)Math.Ceiling(1800 * chassis[id - 10].Height / chassis[id - 10].Width);
        var c = crops[id];
        return (int)Math.Ceiling(1800 * c.Height / c.Width);
    }
    int loaded = -1;
    BitmapSource surface;
    void ReferenceFace()
    {
        int id = s.Face;
        Rect c = crops[id];
        if (loaded != id)
        {
            surface = FaceImage(id);
            loaded = id;
        }
        double h = s.TopUnits - PhotoHeight(id), k = 1800 / c.Width;
        double dx = -c.X * k, dy = h - c.Y * k;
        int first = Hits.Count;
        g.PushTransform(new MatrixTransform(k, 0, 0, k, dx, dy));
        if (id == 1 || id == 2)
        {
            string path = id == 1 ? "M981,229 H2508 Q2548,229 2548,271 V914 Q2548,955 2502,958 H2480 " +
                                    "L2428,1011 Q2416,1025 2380,1025 H1117 Q1088,1025 1070,1009 L1012,958 " +
                                    "H986 Q941,958 941,913 V273 Q941,229 981,229 Z"
                                  : "M984,280 Q907,273 907,228 Q907,176 1139,176 H2290 Q2540,176 2540,228 " +
                                    "Q2540,272 2463,280 C2513,324 2547,613 2564,882 Q2565,956 2499,956 " +
                                    "H951 Q882,956 882,881 C901,594 936,315 984,280 Z";
            g.PushClip(Geometry.Parse(path));
            ImagePart(surface, c, c, 0);
            g.Pop();
        }
        else if (id >= 8)
        {
            g.PushClip(Geometry.Parse(id == 8 ? "M1150,214 H2460 Q2547,214 2547,316 V570 Q2547,681 " +
                                                "2456,681 H1150 Q1060,681 1060,575 V320 Q1060,214 1150,214 Z"
                                              : "M1037,281 H2454 Q2539,281 2539,363 V686 Q2539,761 " +
                                                "2463,761 H1033 Q957,761 957,685 V361 Q957,281 1037,281 Z"));
            ImagePart(surface, c, c, 0);
            g.Pop();
        }
        else
            ImagePart(surface, c, c, id == 4 ? 7 : id == 7 ? 16 : id == 6 ? 44 : 24);
        CoverTechLabels(id);
        switch (id)
        {
        case 8:
            MiniDisc();
            break;
        case 9:
            TwinPulse();
            break;
        case 6:
            Silver();
            break;
        case 5:
            Ocean();
            break;
        case 4:
            Triple();
            break;
        case 3:
            Red();
            break;
        case 7:
            Radial();
            break;
        default:
            Projection(id == 2);
            break;
        }
        g.Pop();
        for (int i = first; i < Hits.Count; i++)
        {
            Rect r = Hits[i].R;
            Hits[i].R = R(dx + r.X * k, dy + r.Y * k, r.Width * k, r.Height * k);
        }
        if (s.Skin == 1 && s.Flip > 0)
            Fold(h);
    }
    string InputName
    {
        get {
            return SourceName();
        }
    }
    string Song
    {
        get {
            return s.Now.Title == "" ? Title : Artist + " - " + Title;
        }
    }
    string Times
    {
        get {
            return Time(s.Now.Time) + " / " + Time(s.Now.Duration);
        }
    }
    void Control(string name, double x, double y, double w, double h, double value = 0)
    {
        bool enabled = name == "Play"   ? s.Now.CanPlay
                       : name == "Next" ? s.Now.CanNext
                       : name == "Prev" ? s.Now.CanPrev
                       : name == "Mute" ? s.CanMute
                                        : true;
        Bind(name, x, y, w, h, value, enabled);
    }
    void Dial(double x, double y, double r)
    {
        Control("Knob", x - r, y - r, r * 2, r * 2);
        if (!s.CanVolume)
            return;
        double a = (-140 + 280 * MeterLevel) * Math.PI / 180;
        Dot(x + .81 * r * Math.Sin(a), y - .81 * r * Math.Cos(a), r * .032, led);
    }
    void Glass(double x, double y, double w, double h, string color = "041220")
    {
        Grad(x, y, w, h, color, "02060D", 9);
        var glare =
            new LinearGradientBrush(Color.FromArgb(18, 159, 213, 248), Color.FromArgb(0, 50, 116, 161), 49);
        glare.GradientStops.Add(new GradientStop(Color.FromArgb(0, 45, 92, 141), .28));
        g.DrawRoundedRectangle(glare, null, R(x + 2, y + 2, w - 4, h - 4), 9, 9);
        for (int j = 3; j < h - 3; j += 4)
            Box(x + 2, y + j, w - 4, .8, "11000000");
    }
    static readonly int[] ticks = { -40, -20, -10, -5, 0, 3, 5 };
    DrawingGroup scaleMarks;
    void DialScale()
    {
        double x=0,y=0;
        for (int j = 0; j <= 48; j++)
        {
            double u = (j - 24) / 24.0;
            double xx = x + 151 * u, yy = y + 29 * u * u;
            Line(xx, yy, xx + u * 6, yy - (j % 8 == 0 ? 18 : 7), j > 40 ? "FFA559" : led, j % 8 == 0 ? 4 : 2);
            if (j < 48)
            {
                Line(xx, yy + 9, xx + 6.4, y + 9 + 29 * (u + 1.0 / 24) * (u + 1.0 / 24), "360C85EE", 13);
                Line(xx, yy + 9, xx + 6.4, y + 9 + 29 * (u + 1.0 / 24) * (u + 1.0 / 24), led, 5);
            }
        }
        for (int j = 0; j < 7; j++)
            Pixels((ticks[j] > 0 ? "+" : "") + ticks[j], x - 164 + j * 50,
                   y - 36 + 29 * Math.Pow((j - 3) / 3.0, 2), 1.95, 3);
    }
    void Needle(double x, double y, float peak, string channel)
    {
        if(scaleMarks==null){
            var outer=g;
            scaleMarks=new DrawingGroup();
            try{using(var dc=scaleMarks.Open()){g=dc;DialScale();}}
            finally{g=outer;}
            scaleMarks.Freeze();
        }
        g.PushTransform(new TranslateTransform(x,y));
        g.DrawDrawing(scaleMarks);
        g.Pop();
        double db = Math.Max(-40, 20 * Math.Log10(peak + .00001));
        double t = -1;
        for (int i = 0; i < 6; i++)
            if (db >= ticks[i])
                t = (i + Shell.Clamp((db - ticks[i]) / (ticks[i + 1] - ticks[i]))) / 3 - 1;
        Line(x + t * 108, y + 55, x + t * 159, y - 11 + 29 * t * t, "5000AFFF", 12);
        Line(x + t * 108, y + 55, x + t * 159, y - 11 + 29 * t * t, "B9F8FF", 4);
        Pixels(channel, x - 179, y + 31, 2.8, 1);
        Pixels("VU", x - 15, y + 28, 2.8, 2);
    }
    void Silver()
    {
        led = "7BD9FF";
        Glass(1416, 645, 882, 216);
        if(Visualizing)VisualBand(1446,658,818,93);
        else if (s.Display == 0)
        {
            Needle(1633, 702, s.FFT.Left, "L");
            Needle(2072, 702, s.FFT.Right, "R");
        }
        else if (s.Display == 1)
            Bars(1446, 664, 818, 86, s.FineBands ? 40 : 20, 12);
        else
            Trace(1446, 661, 818, 87);
        Readout(Title, 1444, 763, 2.9, 47);
        Pixels(Artist, 1444, 794, 2.9, 47);
        Pixels(Times + " / " + InputName + " / " + new[] { "ANALOG VU", "PEAK HOLD", "WAVEFORM" }[s.Display],
               1444, 826, 2.8, 48);
        Control("Menu", 286, 544, 96, 114);
        Control("Mute", 298, 903, 77, 49);
        Control("Prev", 411, 730, 98, 98);
        Control("Play", 533, 730, 98, 98);
        Control("Disc", 652, 730, 98, 98);
        Dial(1058, 777, 204);
        Control("Source", 1458, 949, 110, 52);
        Control("Display", 1633, 949, 109, 52);
        Control("Band", 1805, 949, 110, 52);
        Control("Prev", 1979, 949, 110, 52);
        Control("Next", 2150, 949, 110, 52);
        Bind("Seek", 1440, 818, 825, 41, 0, s.Now.CanSeek);
        if (s.DiscMove > 0)
            Box(1437, 850, 839 * Math.Sin(Math.PI * s.DiscMove), 6, led, 3);
    }
    void Red()
    {
        led = "F0F0F0";
        dim = "3B3B3B";
        Grad(1678, 422, 575, 145, "565657", "08090A", 9);
        if (s.Display == 2)
            Trace(1702, 431, 292, 34);
        else
            Bars(1702, 433, 301, 34, s.FineBands ? 32 : 16, 6);
        Pixels(s.Muted ? "MUTE" : s.CanVolume ? "VOL " + s.Percent : "AUTO", 2123, 441, 2.6, 7);
        Readout(Title, 1701, 479, 5.6, 16);
        Pixels(s.Display == 1 ? s.Now.Album : Artist, 1699, 535, 2.16, 28);
        Pixels(Times, 2081, 535, 2.05, 13);
        Control("Source", 1032, 310, 154, 70);
        Control("Folder", 1423, 333, 174, 45);
        Control("Mute", 1058, 456, 115, 98);
        Control("Band", 1041, 555, 130, 67);
        Control("Rack", 1035, 629, 148, 70);
        Dial(1311, 503, 145);
        Control("Display", 1499, 475, 61, 56);
        Box(1557, 481, 91, 45, "121214", 5);
        Text("DISP", 1566, 489, 22, "EEEEEE");
        Control("Play", 2344, 413, 100, 165);
        Box(1485, 595, 805, 29, "08090A", 4);
        Text("TRACK", 1486, 597, 20, "F74232", 80, true);
        for (int i = 0; i < 6; i++)
            Text(s.Local.Dsp.Label(i).ToUpperInvariant(), new[] { 1667, 1750, 1883, 1969, 2100, 2188 }[i],
                 597, 18, "F74232", 82, true);
        Box(2343, 588, 109, 32, "0B0B0D", 3);
        Text("PLAY", 2343, 592, 20, "BBBBBE", 109, true);
        Control("Prev", 1430, 630, 87, 45);
        Control("Next", 1517, 630, 94, 45);
        double[] left = { 1667, 1750, 1883, 1969, 2100, 2188 };
        for (int i = 0; i < 6; i++)
            Control("Preset", left[i], 630, 82, 45, i);
        Progress(1699, 574, 529);
    }
    void Ocean()
    {
        led = "ABEBFF";
        Glass(1805, 370, 536, 187);
        for (int side = 0; side < 2; side++)
        {
            double x = side == 0 ? 1902 : 2245;
            for (int i = 0; i < 13; i++)
            {
                double a = (i - 6) * .19;
                for (int j = 0; j < 8; j++)
                {
                    double radius = 27 + j * 7;
                    Dot(x + (side == 0 ? -1 : 1) * Math.Cos(a) * radius, 464 + Math.Sin(a) * radius, 2.1,
                        s.FFT.Bars[i * 3] * 8 > j ? led : "284255");
                }
            }
            g.DrawEllipse(null, new Pen(C(led), 2), new Point(x, 464), 18, 32);
            Dot(x, 464, 7, led);
        }
        Readout(Title, 1935, 390, 2, 23);
        Pixels(Artist, 1935, 416, 2, 23);
        Pixels(Times, 1935, 442, 2, 23);
        if (Visualizing || s.Display == 1)
            Trace(1937, 468, 260, 65);
        else if (s.Display == 2)
            LR(1937, 472, 223);
        else
            Bars(1937, 469, 260, 70, s.FineBands ? 29 : 15, 12);
        Dial(1538, 478, 144);
        string[] names = { "Mute", "Play", "Prev", "Next", "Rack", "Display" };
        string[] labels = { "MUTE", "PLAY", "", "", "DSP", "DISP" };
        for (int i = 0; i < 6; i++)
        {
            double x = i % 2 == 0 ? 1328 : 1670, y = i < 2 ? 352 : i < 4 ? 453 : 553;
            if (labels[i] != "")
            {
                Grad(x + 6, y + 6, 70, 35, "494B52", "0C0E10", 4);
                Text(labels[i], x + 5, y + 9, 19, "72CFFF", 70, true);
            }
            Control(names[i], x, y, 83, 50);
        }
        string[] buttons = { "Source", "Band", "Curve", "Bass", "AlbumPrev", "AlbumNext" };
        string[] caption = { "SRC", "BAND", "EQ", "BASS", "F−", "F+" };
        for (int i = 0; i < 6; i++)
        {
            double x = 1820 + i * 86;
            Box(x + 6, 592, 46, 20, "131518", 3);
            Text(caption[i], x, 590, 17, "58B9FF", 60, true);
            Control(buttons[i], x, 584, 60, 35);
        }
        Control("Folder", 2365, 333, 47, 96);
        Control("Folder", 2365, 462, 47, 97);
        Progress(1820, 561, 505);
    }
    void Triple()
    {
        led = "78E5FD";
        dim = "164150";
        Glass(1360, 395, 953, 222, "15212A");
        Readout(Title, 1375, 418, 3.7, 17);
        if (s.Display == 2)
            Trace(1771, 405, 195, 56);
        else
            Bars(1771, 405, 195, 56, 19, 8);
        Segments(Clock, 2072, 406, 6, led);
        Pixels(s.Display == 1 ? s.Now.Album : Artist, 1376, 495, 5.35, 28);
        Progress(1377, 562, 916);
        Pixels((s.Muted       ? "MUTE"
                : s.CanVolume ? "VOL " + s.Percent
                              : "AUTO") +
                   "    " + Times + "    " + s.Local.Dsp.Name,
               1390, 583, 2.6, 52);
        for (int i = 0; i < 6; i++)
            Control("Preset", i < 3 ? 1206 : 2411, 378 + i % 3 * 91, 54, 67, i);
        Control("Disc", 2387, 271, 79, 77);
        Control("Source", 1204, 674, 139, 118);
        Control("Display", 1204, 859, 139, 117);
        Control("Bass", 1356, 717, 210, 216);
        Dial(1835, 828, 143);
        Control("Open", 2106, 717, 207, 213);
        Control("Prev", 1550, 687, 120, 86);
        Control("Next", 2006, 687, 106, 86);
        Control("Rack", 1571, 878, 95, 76);
        Control("Mute", 2014, 878, 84, 76);
        Control("Play", 2331, 730, 86, 147);
        if (s.DiscMove > 0)
        {
            double reveal = Math.Sin(Math.PI * s.DiscMove);
            Box(1370, 286, 983, 33, "070709", 13);
            Grad(1384, 294, 953, 42 * reveal, "B1F8FF", "645E8E", 9);
        }
        Box(2160, 347, 179, 46, "111216", 5);
        Text(s.FlipOpen ? "PUSH TO FOLD" : "PUSH TO OPEN", 2161, 355, 21, "CCDADE", 177, true);
        Control("Open", 2160, 347, 179, 46);
        Control("Tilt", 1207, 435, 51, 29);
        Control("Stage", 1207, 527, 51, 29);
        Box(1211, 302, 91, 27, "A2A3A4", 4);
        Text("SD-720", 1214, 301, 21, "26292B");
        Box(1590, 936, 116, 25, "111214", 4);
        Text("DSP RACK", 1599, 936, 19, "C8C9CA");
        Box(2350, 476, 58, 34, "07080A", 2);
        Text("EQ", 2361, 482, 20, "BCBEBE");
        Control("Curve", 2350, 476, 58, 34);
    }
    void Segments(string digits, double x, double y, double u, string color)
    {
        int[] masks = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };
        foreach (char c in digits)
        {
            if (c == ':')
            {
                Box(x, y + 2 * u, u, u, color);
                Box(x, y + 6 * u, u, u, color);
                x += 2.5 * u;
                continue;
            }
            int mask = c == '-' ? 64 : c >= '0' && c <= '9' ? masks[c - '0'] : 0;
            for (int i = 0; i < 7; i++)
            {
                bool horiz = i == 0 || i == 3 || i == 6;
                double xx = (i == 1 || i == 2) ? 4 : horiz ? .65 : 0;
                double yy = i == 0 ? 0 : i == 6 ? 4 : i == 3 ? 8 : i == 1 || i == 5 ? .65 : 4.65;
                Box(x + xx * u, y + yy * u, u * (horiz ? 3.65 : .92), u * (horiz ? .9 : 3.65),
                    (mask & (1 << i)) == 0 ? "14202B" : color, u * .29);
            }
            x += 6 * u;
        }
    }
    void Radial()
    {
        led = "A2F8FF";
        dim = "0B2445";
        Glass(914, 286, 857, 357, "0B1020");
        Box(928, 646, 836, 30, "090A0B", 3);
        Text("CD / USB     •     DIGITAL SOUND PROCESSOR                          STERIODECK      RX-7500",
             944, 647, 20, "CFD1D6", 800, true);
        ImagePart(surface, R(877, 706, 94, 25), R(721, 704, 281, 55), 2);
        Text("MULTI-SOURCE    /    DSP", 749, 720, 22, "222327");
        ImagePart(surface, R(1690, 704, 174, 25), R(1697, 726, 271, 36), 2);
        Text("DIGITAL    •    FOLDER AUDIO", 1703, 733, 19, "191A1B");
        ImagePart(surface, R(1866, 587, 100, 26), R(1882, 523, 84, 164), 2);
        Text("AX-7", 1886, 561, 23, "191A1B", 76, true);
        Text("DSP", 1886, 633, 21, "242526", 76, true);
        Control("Rack", 1882, 610, 84, 67);
        Readout(Title, 1121, 319, 4.45, 17);
        Pixels(s.Display == 1 ? s.Now.Album : s.Display == 2 ? Times : Artist, 1121, 375, 3.8, 20);
        for (int i = 0; i < 6; i++)
        {
            string tone = i % 2 == 0 ? "498CFF" : led;
            Box(942, 320 + i * 37, 93, 27, dim, 3, tone);
            Box(948, 326 + i * 37, 80 * s.FFT.Bars[i * 6], 15, tone, 2);
            Box(1045, 323 + i * 37, 39, 18, s.Local.Dsp.Name == s.Local.Dsp.Label(i) ? "FFE662" : "322E22", 1,
                "D6B440");
            Control("Preset", 936, 316 + i * 37, 150, 34, i);
        }
        if(Visualizing)VisualBand(1116,430,454,133);
        else for (int i = 0; i < 40; i++)
        {
            double a = (i - 19.5) * .088;
            float level = s.FFT.Bars[i];
            for (int j = 0; j < 12; j++)
            {
                double rx = 83 + j * 12, ry = 48 + j * 9;
                string tint = j < 2 ? "325EFF" : j > 9 ? "FFDA37" : led;
                Line(1343 + Math.Sin(a - .034) * rx, 590 - Math.Cos(a - .034) * ry,
                     1343 + Math.Sin(a + .034) * rx, 590 - Math.Cos(a + .034) * ry,
                     s.FFT.Peaks[i] > .01 && j == (int)(s.FFT.Peaks[i] * 11) ? "FFBF33"
                     : (j < level * 12 || j == 0)                            ? tint
                                                                             : "16324B",
                     6);
            }
            Line(1343 + Math.Sin(a - .045) * 229, 590 - Math.Cos(a - .045) * 155,
                 1343 + Math.Sin(a + .045) * 229, 590 - Math.Cos(a + .045) * 155,
                 i < 13   ? "497EF9"
                 : i < 31 ? "F6E453"
                          : "FF5757",
                 3);
            if (i % 4 == 0)
                Line(1343 + Math.Sin(a) * 214, 590 - Math.Cos(a) * 145, 1343 + Math.Sin(a) * 221,
                     590 - Math.Cos(a) * 150, led, 3);
        }
        var db = (int)Math.Round(Math.Max(-99, 20 * Math.Log10(Math.Max(s.FFT.Left, s.FFT.Right) + .000001)));
        Segments(db.ToString(), 1294, 576, 4, led);
        Pixels("DB", 1375, 600, 1.6, 2);
        Segments(s.Percent.ToString("00"), s.Percent == 100 ? 964 : 985, 562, 6, "FFE65A");
        Segments(Time(s.Now.Time), 1601, 326, 4, led);
        Segments(Time(s.Now.Duration), 1601, 432, 4, led);
        Segments((s.Local.Index + 1).ToString("00"), 1640, 550, 5, led);
        Pixels("TIME", 1622, 378, 2.4, 5);
        Pixels("TOTAL", 1622, 487, 2.4, 5);
        Pixels("TRACK", 1622, 609, 2.4, 5);
        for (int i = 0; i < 20; i++)
            Box(1580, 393 + 8 * i, 10, 6, i > 19 - 20 * s.FFT.Right ? led : dim);
        Progress(1114, 419, 435);
        Control("Disc", 725, 259, 74, 54);
        Control("Up", 735, 641, 30, 37);
        Control("Mute", 766, 641, 33, 37);
        string[] actions = { "Up", "Down", "Display", "Rack" };
        for (int i = 0; i < 4; i++)
        {
            Control(actions[i], 727, 335 + i * 75, 75, 53);
            Text(new[] { "VOL +", "VOL −", "DISP", "DSP" }[i], 722, 313 + i * 75, 17, "151719", 82, true);
        }
        Control("Open", 1881, 254, 80, 58);
        Control("Tilt", 1882, 332, 78, 55);
        Control("Mute", 1882, 429, 78, 52);
        Control("Source", 724, 785, 127, 92);
        Control("Display", 860, 785, 132, 92);
        Control("Play", 1055, 786, 112, 62);
        Control("Knob", 1225, 777, 239, 95);
        Control("Curve", 1521, 786, 111, 63);
        Control("Prev", 1697, 789, 131, 89);
        Control("Next", 1829, 789, 131, 89);
        string[] keys = { s.FlipOpen ? "FOLD" : "OPEN", "TILT", "MUTE", "PLAY", "EQ" };
        for (int i = 0; i < 5; i++)
        {
            double x = i < 3    ? 1892
                       : i == 3 ? 1066
                                : 1530,
                   y = i == 0   ? 264
                       : i == 1 ? 343
                       : i == 2 ? 441
                                : 798;
            double w = i < 3 ? 58 : 92;
            Grad(x, y, w, 33, "EEEEEE", "989898", 4);
            Text(keys[i], x, y + 3, 21, "151515", w, true);
        }
        if (s.DiscMove > 0)
            Box(937, 293, 798 * Math.Sin(s.DiscMove * Math.PI), 5, led);
    }
}
