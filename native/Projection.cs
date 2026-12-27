using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using System.Globalization;
partial class PanelView
{
    BitmapSource lastCover, blurred;
    Typeface androidType =
        new Typeface(new FontFamily("Google Sans, Product Sans, Segoe UI Variable Display, Segoe UI"),
                     FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    readonly Typeface appleType =
        new Typeface(new FontFamily("SF Pro Display, Segoe UI Variable Text, Segoe UI"), FontStyles.Normal,
                     FontWeights.Medium, FontStretches.Normal);
    Typeface dashboard
    {
        get {
            return s.Scene == 1 ? appleType : androidType;
        }
    }
    void Label(string text, double x, double y, double size, double w, bool center = false,
               string color = "FFFFFF")
    {
        var f = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, dashboard,
                                  size, C(color), 1.0);
        f.MaxTextWidth = w;
        f.MaxLineCount = 1;
        f.Trimming = TextTrimming.CharacterEllipsis;
        if (center)
            f.TextAlignment = TextAlignment.Center;
        g.DrawText(f, new Point(x, y));
    }
    void Backdrop(Rect r, bool apple)
    {
        if (lastCover != art)
        {
            lastCover = art;
            blurred = null;
            if (art != null)
            {
                var v = new DrawingVisual { Effect = new BlurEffect { Radius = 15 } };
                using (var dc = v.RenderOpen()) dc.DrawRectangle(
                    new ImageBrush(art) { Stretch = Stretch.UniformToFill }, null, R(-16, -16, 224, 112));
                var b = new RenderTargetBitmap(192, 80, 96, 96, PixelFormats.Pbgra32);
                b.Render(v);
                b.Freeze();
                blurred = b;
            }
        }
        g.PushClip(new RectangleGeometry(r, 25, 25));
        Grad(r.X, r.Y, r.Width, r.Height, apple ? "302839" : "5A1E2C", "0C111A");
        if (blurred != null)
        {
            g.DrawRectangle(new ImageBrush(blurred){Stretch=Stretch.UniformToFill},null,r);
            Box(r.X, r.Y, r.Width, r.Height, "80000000");
        }
        g.Pop();
    }
    string Sub
    {
        get {
            return Artist + (s.Now.Album.Length > 0 ? "  •  " + s.Now.Album : "");
        }
    }
    void Glyph(string cmd, string path, double x, double y, bool enabled = true, bool lit = false)
    {
        g.PushTransform(new TranslateTransform(x, y));
        g.DrawGeometry(null, new Pen(C(lit ? "69D7FF" : "F5F2F2"), 3.6) { LineJoin = PenLineJoin.Round },
                       Geometry.Parse(path));
        g.Pop();
        Bind(cmd, x - 31, y - 30, 62, 60, 0, enabled);
    }
    const string ShufflePath = "M-18,-10 H-11 C-2,-10 2,10 10,10 H18 M12,4 L18,10 12,16 M-18,10 H-12 L-6,4 " +
                               "M4,-4 L10,-10 H18 M12,-16 L18,-10 12,-4";
    const string RepeatPath = "M-17,0 V-10 H15 M8,-17 L16,-10 8,-3 M17,0 V10 H-15 M-8,3 L-16,10 -8,17";
    const string QueuePath = "M-16,-9 H-13 M-7,-9 H17 M-16,0 H-13 M-7,0 H17 M-16,9 H-13 M-7,9 H17";
    void NowPlaying(bool apple)
    {
        led = apple ? "FFFFFF" : "FFD5D1";
        if (apple)
        {
            Backdrop(R(1148, 343, 1236, 520), true);
            Dot(1195, 391, 18, "5DC7F3");
            Line(1199, 382, 1190, 391, "081D31", 3);
            Line(1190, 391, 1199, 400, "081D31", 3);
            Label("Music", 1224, 371, 35, 254, false, "6BCDFF");
            Bind("@Apps", 1170, 354, 209, 72);
            Label(SourceName(), 2000, 380, 22, 350, false, "CFCFD1");
            if(Visualizing)VisualBand(1954, 448,373,373);else Artwork(1954, 448, 373);
            Label(Title, 1182, 449, 46, 742, true);
            Label(Sub, 1182, 504, 32, 742, true, "D1CCCA");
            Transport(1223, 591, 657, 112);
            Label(Time(s.Now.Time), 1199, 727, 26, 77, true);
            Progress(1273, 742, 543);
            Label("-" + Time(Math.Max(0, s.Now.Duration - s.Now.Time)), 1823, 727, 26, 103, false);
            Glyph("Shuffle", ShufflePath, 1371, 807, s.IsLocal || s.Now.CanShuffle,
                  s.IsLocal ? s.Local.Shuffle : s.Now.Shuffle);
            Glyph("Repeat", RepeatPath, 1493, 807, s.IsLocal || s.Now.CanRepeat,
                  s.IsLocal ? s.Local.Repeat : s.Now.Repeat);
            Glyph("Star", "M0,-18 L6,-6 19,-5 9,4 12,17 0,11 -12,17 -9,4 -19,-5 -6,-6 Z", 1610, 807, true,
                  s.Favorite);
            Glyph("Music", QueuePath, 1730, 807);
        }
        else
        {
            Backdrop(R(1010, 300, 1469, 504), false);
            Box(1010, 771, 1469, 32, "78000000");
            Glyph("@Apps", "M14,0 H-14 M-2,-12 L-14,0 -2,12", 1066, 350);
            bool spotify = SourceName().Contains("SPOTIFY");
            if (spotify)
                ImagePart(surface, R(1111, 329, 46, 46), R(1111, 329, 46, 46), 23);
            else
            {
                Dot(1134, 350, 22, "0ECE7D");
                Label("♪", 1121, 336, 24, 25, true, "0A1519");
            }
            Label("Now playing", 1172, 332, 30, 720);
            Label(SourceName(), 2070, 340, 22, 340, false, "CFCFD1");
            if(Visualizing)VisualBand(1144, 416,334,334);else Artwork(1144, 416, 334);
            Label(Title, 1535, 431, 46, 824);
            Label(Sub, 1535, 501, 34, 824, false, "E6D1C6");
            Progress(1536, 580, 809);
            Label(Time(s.Now.Time), 1535, 602, 26, 110);
            Label(Time(s.Now.Duration), 2266, 602, 26, 122);
            Glyph("Bass", "M-17,-6 H-10 V13 H-17 Z M-8,-6 L1,-17 5,-17 4,-6 H17 L13,13 H-8 Z", 1570, 694,
                  true, s.Local.Dsp.Bass);
            Glyph("Star", "M0,14 L-15,0 C-26,-12 -8,-22 0,-10 C8,-22 26,-12 15,0 Z", 1657, 694, true,
                  s.Favorite);
            Transport(1703, 649, 384, 92);
            Glyph("Repeat", RepeatPath, 2131, 694, s.IsLocal || s.Now.CanRepeat,
                  s.IsLocal ? s.Local.Repeat : s.Now.Repeat);
            Glyph("Shuffle", ShufflePath, 2220, 694, s.IsLocal || s.Now.CanShuffle,
                  s.IsLocal ? s.Local.Shuffle : s.Now.Shuffle);
            Glyph("Music", QueuePath, 2312, 694);
        }
    }
    void Fold(double h)
    {
        double factor = s.Flip * (1 - s.Tilt * .055);
        double top = h - 460 * factor;
        if (top < 0)
            top = 0;
        double width = 1170, dx = 315;
        int start = Hits.Count;
        g.PushTransform(new MatrixTransform(1, 0, 0, factor, dx, top));
        Rim(0, 0, width, 460);
        if (s.Scene == 0)
        {
            Artwork(121, 66, 265);
            Text(Notice != "" ? Notice : SourceName() + "   /   " + Clock, 414, 57, 27, led, 640);
            Text(Title, 414, 98, 46, "FFFFFF", 680);
            Text(Sub, 414, 154, 28, "BBCCD4", 670);
            Gauge(416, 209, 294, s.FFT.Left, "L");
            Gauge(737, 209, 294, s.FFT.Right, "R");
            Progress(417, 384, 657);
            Transport(118, 331, 273, 75);
        }
        else
        {
            bool apple = s.Scene == 1;
            Rect crop = apple ? R(1051, 343, 1333, 520) : R(1010, 300, 1469, 588);
            double scale = 363 / crop.Height, x = (width - crop.Width * scale) / 2;
            Box(x,48,crop.Width*scale,363,"05080D",18);
            var old = surface;
            surface = ProjectArt(apple);
            g.PushTransform(new MatrixTransform(scale, 0, 0, scale, x - crop.X * scale, 48 - crop.Y * scale));
            Projection(apple);
            g.Pop();
            surface = old;
            for (int j = start; j < Hits.Count; j++)
            {
                var a = Hits[j];
                a.R = R(x + (a.R.X - crop.X) * scale, 48 + (a.R.Y - crop.Y) * scale, a.R.Width * scale,
                        a.R.Height * scale);
            }
        }
        Key("Mode", "VIEW", 47, 68, 62, 62);
        Key("Tilt", "TILT", 47, 196, 62, 62);
        Key("Open", "FOLD", 47, 327, 62, 62);
        g.Pop();
        for (int j = start; j < Hits.Count; j++)
        {
            var a = Hits[j];
            a.R = R(a.R.X + dx, top + a.R.Y * factor, a.R.Width, a.R.Height * factor);
        }
        if (s.Flip < 1)
            Hits.RemoveRange(start, Hits.Count - start);
    }
    BitmapSource proj;
    int lastProj;
    BitmapSource ProjectArt(bool apple)
    {
        int id = apple ? 2 : 1;
        if (lastProj != id)
        {
            proj = Program.Bitmap(Program.Asset("ref" + id));
            lastProj = id;
        }
        return proj;
    }
}
