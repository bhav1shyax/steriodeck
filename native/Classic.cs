using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
partial class PanelView
{
    const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-./: +&()',!?";
    static readonly string[] shapes =
        ("7E1111117E 7F49494936 3E41414122 7F4141221C 7F49494941 7F09090901 3E41495132 7F0808087F " +
         "00417F4100 2040413F01 7F08142241 7F40404040 7F020C027F 7F0408107F 3E4141413E 7F09090906 " +
         "3E4151215E 7F09192946 4649494931 01017F0101 3F4040403F 1F2040201F 3F4038403F 6314081463 " +
         "0708700807 6151494543 3E5149453E 00427F4000 4261514946 2141454B31 1814127F10 2745454539 " +
         "3C4A494930 0171090503 3649494936 064949291E 0808080808 0060600000 2010080402 0036360000 " +
         "0000000000 08083E0808 3649552250 001C224100 0041221C00 0000030000 0040200000 00005F0000 0201510906")
            .Split(' ');
    static Geometry[] letters =
        shapes
            .Select(str =>
                    {
                        var geo = new StreamGeometry();
                        using (var c = geo.Open())
                        {
                            for (int i = 0; i < 5; i++)
                                for (int j = 0; j < 7; j++)
                                    if ((Convert.ToInt32(str.Substring(i * 2, 2), 16) & (1 << j)) != 0)
                                    {
                                        c.BeginFigure(new Point(i, j), true, true);
                                        c.LineTo(new Point(i + .88, j), true, false);
                                        c.LineTo(new Point(i + .88, j + .88), true, false);
                                        c.LineTo(new Point(i, j + .88), true, false);
                                    }
                        }
                        geo.Freeze();
                        return (Geometry)geo;
                    })
            .ToArray();
    string marqueeKey = "";
    readonly System.Diagnostics.Stopwatch marquee = new System.Diagnostics.Stopwatch();
    void Pixels(string val, double x, double y, double unit, int limit)
    {
        string line = val.ToUpperInvariant()
                          .Replace((char)8217, (char)39)
                          .Replace((char)8211, '-')
                          .Replace((char)8212, '-')
                          .Replace((char)8226, '-');
        double phase = 0;
        if (line.Length > limit)
        {
            phase = Math.Max(0, (marquee.Elapsed.TotalSeconds * 3) % (line.Length + 11) - 6);
            int start = (int)phase;
            phase -= start;
            line = (line + "     " + line + " ").Substring(start, limit + 1);
        }
        g.PushClip(
            new RectangleGeometry(R(x - .3 * unit, y - .5 * unit, limit * 6 * unit + .3 * unit, 8 * unit)));
        g.PushTransform(new TranslateTransform(x - phase * 6 * unit, y));
        g.PushTransform(new ScaleTransform(unit, unit));
        if(line.Any(ch=>alphabet.IndexOf(ch)<0)){
            for(int i=0;i<line.Length;i++){
                string cell=line[i].ToString();
                g.PushTransform(new TranslateTransform(i*6,0));
                if(alphabet.IndexOf(line[i])<0) Text(cell,0,-1,7,led,6,true);
                else DrawCells(cell);
                g.Pop();
            }
        }else DrawCells(line);
        g.Pop();g.Pop();g.Pop();
    }
    readonly System.Collections.Generic.Dictionary<string,DrawingGroup> lettering=new System.Collections.Generic.Dictionary<string,DrawingGroup>();
    void DrawCells(string line)
    {
        string key=s.Face+"|"+led+"|"+dim+"|"+line;
        DrawingGroup drawing;
        if(!lettering.TryGetValue(key,out drawing)){
            if(lettering.Count>=96)lettering.Clear();
            drawing=new DrawingGroup();
            var save=g;
            try {using(var dc=drawing.Open()){g=dc;PaintCells(line);}}
            finally {g=save;}
            drawing.Freeze();
            lettering[key]=drawing;
        }
        g.DrawDrawing(drawing);
    }
    void PaintCells(string line)
    {
        if (s.Face == 6 || s.Face == 11)
            Fluorescent(line);
        else if (s.Face == 5 || s.Face == 9 || s.Face == 12 || s.Face==21 || s.Face == 10 || s.Face == 15)
            StarDisplay(line);
        else
            MatrixText(line);
    }
    string Title
    {
        get {
            return s.Now.Title != ""    ? Clean(s.Now.Title)
                   : s.Loop.Error != "" ? "Output unavailable"
                   : s.Now.Source != "" ? "Track details unavailable"
                                        : "Waiting for media";
        }
    }
    string Clean(string text)
    {
        return text.StartsWith("com.github.", StringComparison.OrdinalIgnoreCase) || text == s.Now.Source
                   ? SourceLabel(text)
                   : text;
    }
    string Artist
    {
        get {
            return s.Now.Artist != ""   ? Clean(s.Now.Artist)
                   : s.IsLocal          ? "Local folder"
                   : s.Now.Source == "" ? "Windows system audio"
                                        : SourceName();
        }
    }
    string Clock
    {
        get {
            return DateTime.Now.ToString("HH:mm");
        }
    }
    void DrawDeck()
    {
        if(s.Face!=0)body=null;
        if(s.Face==0||s.Face==23){surface=null;loaded=-1;}
        if(s.Skin!=1 && s.Face!=11){proj=null;lastProj=0;}
        string key = s.Face + "|" + s.Display + "|" + s.Now.Title + "|" + s.Now.Source;
        if (marqueeKey != key)
        {
            marquee.Restart();
            marqueeKey = key;
        }
        if(s.Face>=16){StudioFace();return;}
        if (s.Face >= 10)
        {
            CustomFace();
            return;
        }
        if (s.Face == 0)
        {
            if (body == null)
                body = FaceImage(0);
            Classic();
        }
        else
            ReferenceFace();
    }
    readonly System.Collections.Generic.Dictionary<Tuple<string,double>,Pen> strokes=new System.Collections.Generic.Dictionary<Tuple<string,double>,Pen>();
    Pen Stroke(string color,double size){
        var key=Tuple.Create(color,size);
        Pen p;
        if(strokes.TryGetValue(key,out p))return p;
        p=new Pen(C(color),size);
        p.Freeze();
        if(strokes.Count<80)strokes.Add(key,p);
        return p;
    }
    void Line(double x, double y, double x2, double y2, string color, double pen = 2)
    {
        g.DrawLine(Stroke(color,pen), new Point(x, y), new Point(x2, y2));
    }
    void Dot(double x, double y, double r, string color)
    {
        g.DrawEllipse(C(color), null, new Point(x, y), r, r);
    }
    void Trace(double x, double y, double w, double h)
    {
        if(Visualizing){VisualBand(x,y,w,h);return;}
        var a = s.FFT.Trace;
        var curve = new StreamGeometry();
        using (var c = curve.Open())
        {
            c.BeginFigure(new Point(x, y + h * .5), false, false);
            for (int i = 0; i < a.Length; i++)
                c.LineTo(new Point(x + w * i / (a.Length - 1), y + h * (.5 - .48 * Math.Tanh(a[i] * 3))),
                         true, false);
        }
        g.DrawGeometry(null, new Pen(C(led), 3), curve);
    }
    void Progress(double x, double y, double width)
    {
        var t = s.Now;
        double p = t.Duration > 0 ? Shell.Clamp(t.Time / t.Duration) : 0;
        Box(x, y, width, 5, "43505B", 2);
        Box(x, y, width * p, 5, led, 2);
        if (t.CanSeek && t.Duration > 0)
            Dot(x + width * p, y + 2, 7, led);
        Bind("Seek", x, y - 11, width, 27, 0, t.CanSeek && t.Duration > 0);
    }
    void LR(double x, double y, double width)
    {
        for (int i = 0; i < 2; i++)
        {
            Text(i == 0 ? "L" : "R", x, y - 4 + i * 29, 23, led);
            double amp = i == 0 ? s.FFT.Left : s.FFT.Right;
            double v = Shell.Clamp(1 + 20 * Math.Log10(amp + .00001) / 54);
            for (int k = 0; k < 28; k++)
                Box(x + 25 + k * width / 28, y + 29 * i, width / 28 - 2, 17,
                    k < v * 28 ? k > 23 ? "FF9D48" : led : dim);
        }
    }
    void Classic()
    {
        ImagePart(body, R(444, 213, 1800, 670), R(0, 0, 1800, 670), 45);
        ImagePart(body, R(1131, 392, 74, 25), R(506, 174, 174, 30), 2);
        Text("DIGITAL AUDIO", 513, 178, 19, "C0C3C5");
        Grad(224, 221, 163, 71, "303134", "262729", 6);
        Text("SOURCE", 233, 230, 20, "CACBC9");
        Text(s.IsLocal ? "LOCAL / USB" : "SYSTEM AUDIO", 233, 253, 19, "CACBC9");
        Grad(226, 318, 147, 66, "232426", "1C1D20", 6);
        Text("DISPLAY", 233, 325, 20, "C8C9CB");
        Text("MODE", 233, 348, 20, "C8C9CB");
        Box(617, 207, 1036, 284, "11191D", 13);
        Grad(632, 217, 1006, 264, "07121A", "10252C", 10);
        for (int y = 219; y < 480; y += 4)
            Box(633, y, 1003, 1, "2D000000");
        var d = s.Local.Dsp;
        Readout(Title, 651, 233, 4.65, 34);
        Pixels(s.Display == 1 ? Artist + " / " + s.Now.Album : Artist, 651, 281, 3.05, 52);
        string state = s.IsLocal ? "DSP " + d.Name + (d.Bass ? " + BASS" : "") + (d.Loud ? " + LOUD" : "")
                       : s.Loop.Error != ""  ? "CHECK OUTPUT"
                       : s.Media.Error != "" ? "NO TRACK INFO"
                                             : "DIGITAL AUDIO";
        Pixels(Time(s.Now.Time) + " / " + Time(s.Now.Duration) + " / " + SourceName() + " / " + state, 651,
               315, 2.74, 57);
        Progress(652, 346, 959);
        LR(653, 375, 184);
        Pixels(s.Muted ? "MUTE" : s.CanVolume ? "VOL " + s.Percent : "AUTO", 654, 429, 2.45, 11);
        Pixels(s.Now.Playing ? "PLAYING" : s.Now.CanPlay ? "PAUSED" : "READY", 654, 453, 2.45, 11);
        if (s.Display == 2)
            Trace(895, 365, 701, 104);
        else
        {
            Bars(895, 365, 701, 86, s.FineBands ? 32 : 16, 14);
            string[] freqs = { "40", "80", "160", "315", "630", "1.2k", "2.5k", "5k", "10k", "16k" };
            for (int i = 0; i < freqs.Length; i++)
                Text(freqs[i], 896 + i * 70, 453, 18, led, 69, true);
        }
        g.DrawGeometry(C("0BFFFFFF"), null, Geometry.Parse("M635,217 H932 L798,480 H635 Z"));
        Bind("Disc", 118, 84, 84, 52);
        Bind("Disc", 255, 81, 1265, 59);
        Bind("Source", 119, 228, 102, 59);
        Bind("Display", 120, 319, 101, 56);
        Bind("Band", 119, 413, 101, 61);
        Bind("Curve", 412, 230, 162, 56);
        Bind("Stage", 412, 320, 162, 56);
        Bind("Loud", 435, 416, 139, 56);
        Bind("Mute", 120, 545, 103, 47, 0, s.CanMute);
        Bind("Knob", 232, 398, 189, 193);
        if (s.CanVolume)
        {
            double a = (-140 + 280 * s.Level) * Math.PI / 180;
            Dot(328 + 62 * Math.Sin(a), 497 - 62 * Math.Cos(a), 4, led);
        }
        Bind("Prev", 451, 544, 76, 49, 0, s.Now.CanPrev);
        Bind("Next", 528, 544, 75, 49, 0, s.Now.CanNext);
        Bind("Play", 636, 544, 155, 49, 0, s.Now.CanPlay);
        Bind("AlbumPrev", 843, 544, 76, 49);
        Bind("AlbumNext", 920, 544, 76, 49);
        Box(1051, 499, 633, 39, "0C0D0F", 5);
        for (int i = 0; i < 6; i++)
        {
            double x = 1073 + i * 104;
            Text(d.Label(i).ToUpperInvariant(), x, 502, 21, d.Name == d.Label(i) ? led : "DDDEDF", 81, true);
            Bind("Preset", x, 545, 81, 49, i);
        }
        if (s.DiscMove > 0)
        {
            double h = 130 * Math.Sin(s.DiscMove * Math.PI);
            g.PushClip(new RectangleGeometry(R(302, 112, 1155, h)));
            g.DrawEllipse(Gradient("8E9BA4", "D7F7FF"), new Pen(C("DCEDEE"), 4), new Point(880, 111), 557, h);
            g.Pop();
        }
    }
}
