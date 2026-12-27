using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class PanelView : FrameworkElement
{
    internal class Hit
    {
        public Rect R;
        public string Name;
        public double Arg;
        public bool Enabled;
    }
    internal List<Hit> Hits = new List<Hit>();
    Shell s;
    public bool Splash = true;
    DrawingContext g;
    BitmapSource logo, body, art;
    byte[] previous;
    Typeface font;
    Dictionary<string, Brush> colors = new Dictionary<string, Brush>();
    string led, dim;
    Hit pressed;
    Point anchor;
    float level;
    bool moved;
    string hover;
    string Hint(Hit h)
    {
        if (h == null)
            return "Drag the bezel to move  •  Right-click for deck settings";
        if (h.Name.StartsWith("@"))
            return h.Name.Substring(1);
        if (!h.Enabled)
            return h.Name == "Fade" ? "Fader requires rear output channels"
                   : h.Name == "Mute" || h.Name == "Volume"
                       ? "No matching Windows app mixer session"
                       : "This source does not offer " + h.Name.ToLowerInvariant();
        switch (h.Name)
        {
        case "Knob":
            return s.Browsing ? "Turn to browse • Press to select"
                              : "Turn for volume • Press for receiver options";
        case "Star":
            return "Toggle a favorite for this session";
        case "Status":
            return "Simulated phone and weather indicators";
        case "Swap":
            return "Switch CarPlay / Android Auto";
        case "Bass":
            return "Bass boost";
        case "Menu":
            return "Deck selector and settings";
        case "Source":
            return "Switch source  •  Hold for standby";
        case "Disc":
            return s.Local.Disc ? "Eject local queue" : "Insert a folder as a virtual CD";
        case "Gain":
            return Curve.Labels[(int)h.Arg] + "  •  Drag to adjust EQ";
        case "Curve":
            return "Cycle EQ presets";
        case "Band":
            return "Switch between 16 and 32 spectrum bands";
        case "Stage":
            return "Local soundstage • Stereo / Wide / Mono";
        case "Display":
            return "Cycle track and visualization views";
        case "Preset":
            return "EQ • " + s.Local.Dsp.Label((int)h.Arg) + "  •  Hold to save";
        case "Select":
            return h.Arg < s.Local.Files.Count ? Path.GetFileName(s.Local.Files[(int)h.Arg]) : "";
        case "Skin":
            return s.Names[(int)h.Arg];
        case "View":
            return new[] { "Receiver", "CarPlay simulation", "Android Auto simulation" }[(int)h.Arg];
        case "Folder":
            return "Open music folder including subfolders";
        case "Rack":
            return "Show or hide the local DSP rack";
        case "AlbumNext":
            return "Next folder";
        case "AlbumPrev":
            return "Previous folder";
        case "Play":
            return "Play / pause";
        case "Hide":
            return "Minimize to tray";
        case "Pin":
            return "Always on top";
        default:
            return h.Name;
        }
    }
    public PanelView(Shell shell)
    {
        s = shell;
        Focusable = true;
        FocusVisualStyle = null;
        AllowDrop = false;
        Stylus.SetIsPressAndHoldEnabled(this, false);
        Stylus.SetIsFlicksEnabled(this, false);
        Stylus.SetIsTapFeedbackEnabled(this, false);
        Stylus.SetIsTouchFeedbackEnabled(this, false);
        logo = Program.Bitmap(Program.Asset("logo"),512);
        font = new Typeface("Segoe UI");
        WireInput();
    }
    void LoadFont()
    {
        string path = Path.Combine(Program.Data,"Fonts");
        if (s.Testing)
            path = Path.Combine(Program.Root, "Fonts");
        Directory.CreateDirectory(path);
        string file = Path.Combine(path, "GoogleSans-2025.ttf");
        if (!File.Exists(file))
            File.WriteAllBytes(file, Program.Asset("GoogleSans.ttf"));
        androidType =
            new Typeface(new FontFamily(new Uri(path + Path.DirectorySeparatorChar), "./#Google Sans"),
                         FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        font = new Typeface("SF Pro Display, SF Pro Text, Segoe UI Variable Text, Segoe UI");
    }
    void WireInput()
    {
        MouseRightButtonUp += delegate
        {
            if (!Splash) Popup();
        };
        MouseLeftButtonDown += Down;
        MouseMove += Move;
        MouseLeftButtonUp += Up;
        LostMouseCapture += delegate
        {
            sizing = 0;
            pressed = null;swipe=0;
        };
        MouseLeave += delegate
        {
            hover = null;
            over = null;
            InvalidateVisual();
        };
        MouseWheel += delegate(object o, MouseWheelEventArgs e)
        {
            if (s.Browsing)
            {
                s.Step(-Math.Sign(e.Delta));
                return;
            }
            var p = At(e);
            if (p.Y > s.TopUnits + 130 && p.X > 920)
                s.Scroll = Math.Min(Math.Max(0, s.Local.Files.Count - 6),
                                    Math.Max(0, s.Scroll - Math.Sign(e.Delta) * 3));
            else
                Detent(e.Delta);
        };
    }
    readonly System.Diagnostics.Stopwatch transition = new System.Diagnostics.Stopwatch();
    readonly System.Diagnostics.Stopwatch fade=new System.Diagnostics.Stopwatch();
    internal bool Moving {get{return transition.IsRunning && transition.ElapsedMilliseconds<400 || fade.IsRunning && fade.ElapsedMilliseconds<300;}}
    internal void DeckFade(){
        Transition();
        if(!s.Testing && !Splash && SystemParameters.ClientAreaAnimation)fade.Restart();
    }
    public void Transition()
    {
        if (!s.Testing)
            transition.Restart();
    }
    Hit over;
    Point At(MouseEventArgs e)
    {
        return Units(e.GetPosition(this));
    }
    void Down(object o, MouseButtonEventArgs e)
    {
        if (Splash)
            return;
        ToolTip = null;
        hover = null;
        over = null;
        s.FocusIndex = -1;
        int edge = Edge(e.GetPosition(this));
        if (edge != 0)
        {
            BeginDragSize(edge, e);
            return;
        }
        Focus();
        s.FocusIndex = -1;
        anchor = At(e);
        pressed = Hits.LastOrDefault(h => h.R.Contains(anchor));
        moved = false;
        if(pressed==null && TouchScreen(anchor))pressed=new Hit{Name="Swipe",Enabled=true};
        if (pressed == null)
        {
            s.Drag();
            return;
        }
        if (!pressed.Enabled)
        {
            s.Note(pressed.Name == "Fade"   ? "NO REAR OUTPUT"
                   : pressed.Name == "Mute" ? "NO APP MUTE"
                                            : "UNAVAILABLE");
            pressed = null;
            return;
        }
        if (pressed.Name == "Knob")
            s.ReadMaster(false);
        if(pressed.Name!="Swipe" && pressed.Name!="Exit")s.KeySound();
        consumed = false;
        hold.Restart();
        level = s.Level;
        CaptureMouse();
        Slide(anchor);
        InvalidateVisual();
    }
    void Move(object o, MouseEventArgs e)
    {
        if (sizing != 0)
        {
            ResizeMove(e);
            return;
        }
        if (pressed == null)
        {
            int edge = Edge(e.GetPosition(this));
            if (edge != 0)
            {
                over = null;
                Cursor = HandleCursor(edge);
                hover = null;
                ToolTip = null;
                return;
            }
            Point pos = At(e);
            var h = Hits.LastOrDefault(z => z.R.Contains(pos));
            over = h;
            string hint = Hint(h);
            if (hover != hint)
            {
                hover = hint;
                ToolTip = hint;
                Cursor = h == null                              ? Cursors.SizeAll
                         : !h.Enabled                           ? Cursors.No
                         : h.Name == "Gain" || h.Name == "Knob" ? Cursors.SizeNS
                                                                : Cursors.Hand;
            }
            return;
        }
        Point p = At(e);
        if ((p - anchor).Length > 4)
            moved = true;
        if(TouchScreen(anchor)&&pressed.Name!="@Pan map"&&pressed.Name!="Seek"&&pressed.Name!="Volume")swipe=Math.Max(-.16,Math.Min(.16,(p.X-anchor.X)/ScreenRect(s.Face).Width*.45));
        Slide(p);
    }
    void Slide(Point p)
    {
        if (pressed == null)
            return;
        var r = pressed.R;
        float v = (float)Shell.Clamp((p.X - r.X) / r.Width);
        var dsp = s.Local.Dsp;
        switch (pressed.Name)
        {
        case "@Pan map":
            os.PanX = Math.Max(-330, Math.Min(330, os.PanX + (p.X - anchor.X) * 1200 / r.Width));
            os.PanY = Math.Max(-225, Math.Min(225, os.PanY + (p.Y - anchor.Y) * 500 / r.Height));
            anchor = p;
            InvalidateVisual();
            break;
        case "Knob":
            if (moved)
            {
                double diff = p.X - anchor.X + anchor.Y - p.Y;
                if (s.Browsing)
                {
                    if (Math.Abs(diff) > 18)
                    {
                        s.Step(Math.Sign(diff));
                        anchor = p;
                    }
                    break;
                }
                float value = (float)Shell.Clamp(
                    level + Math.Round(diff * (1 + Math.Min(.4, Math.Abs(diff) / 600)) / 5) * .01);
                if (Math.Abs(value - s.Level) > .004)
                    s.SetVolume(value);
            }
            break;
        case "Gain":
            if (s.Browsing)
                return;
            int band = (int)pressed.Arg;
            dsp.Gain[band] = (float)Math.Round(24 * Shell.Clamp((r.Bottom - p.Y) / r.Height) - 12);
            dsp.Name = "Custom";
            dsp.Revision++;
            s.Note((s.IsLocal || s.Loop.Routing ? "" : "ROUTE EQ / ") + Curve.Labels[band] + " " +
                   dsp.Gain[band].ToString("+0;-0;0") + " DB");
            break;
        case "Balance":
            dsp.Balance = 2 * v - 1;
            s.Note("BAL " + Pan(dsp.Balance, "L", "R"));
            break;
        case "Fade":
            dsp.Fader = 2 * v - 1;
            s.Note("FAD " + Pan(dsp.Fader, "FRONT", "REAR"));
            break;
        case "Volume":
            s.SetVolume(v);
            break;
        }
    }
    string Pan(float x, string a, string b)
    {
        return Math.Abs(x) < .01 ? "CENTER" : (x < 0 ? a : b) + " " + Math.Round(Math.Abs(x) * 100);
    }
    void Up(object o, MouseButtonEventArgs e)
    {
        if (sizing != 0)
        {
            ResizeMove(e);
            sizing = 0;
            ReleaseMouseCapture();
            s.Store();
            return;
        }
        if (pressed == null)
            return;
        if(Swipe(At(e))||pressed.Name=="Swipe"){pressed=null;swipe=0;ReleaseMouseCapture();return;}
        CheckHold();
        var h = pressed;
        pressed = null;
        ReleaseMouseCapture();
        InvalidateVisual();
        Point p = At(e);
        if (consumed)
            return;
        if (s.Browsing && h.Name == "Seek")
        {
            s.Back();
            return;
        }
        if (h.Name == "Seek")
            s.Do("Seek", (p.X - h.R.X) / h.R.Width);
        else if (h.Name != "Gain" && h.R.Contains(p) && (!moved || h.Name != "Knob"))
            Fire(h);
    }
    void Fire(Hit h)
    {
        if (!h.Enabled)
            return;
        if(h.Name=="Play / pause"){s.Playback();return;}
        if(h.Name=="Return to deck"){s.ShowMode=0;s.Words.Clear();return;}
        if(h.Name=="Next deck"||h.Name=="Previous deck"){s.FinishAs((s.Face+(h.Name=="Next deck"?1:Shell.Models.Length-1))%Shell.Models.Length);return;}
        if(h.Name=="Hide bar"){s.ToggleBar();return;}
        if(h.Name=="Settings"){Popup();return;}
        if (PanelAction(h))
            return;
        if (h.Name.StartsWith("@"))
        {
            Navigate(h.Name.Substring(1));
            return;
        }
        if (h.Name == "Skin")
            s.Change((int)h.Arg);
        else if (h.Name == "Knob")
            s.Menu();
        else if (h.Name == "Gain")
        {
            s.Local.Dsp.Gain[(int)h.Arg] = 0;
            s.Local.Dsp.Revision++;
            s.Note(Curve.Labels[(int)h.Arg] + " 0 DB");
        }
        else
            s.Do(h.Name, h.Arg);
    }
    public void NextFocus(int step)
    {
        if (Hits.Count == 0)
            return;
        for (int i = 0; i < Hits.Count; i++)
        {
            s.FocusIndex = (s.FocusIndex + step + Hits.Count) % Hits.Count;
            if (Hits[s.FocusIndex].Enabled)
                break;
        }
    }
    public void ActivateFocus()
    {
        if (s.FocusIndex >= 0 && s.FocusIndex < Hits.Count)
            Fire(Hits[s.FocusIndex]);
    }
    Brush C(string hex)
    {
        Brush b;
        if (colors.TryGetValue(hex, out b))
            return b;
        b = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + hex));
        b.Freeze();
        colors.Add(hex, b);
        return b;
    }
    readonly Dictionary<string,Brush> gradients=new Dictionary<string,Brush>();
    Brush Gradient(string a, string b)
    {
        string key=a+"|"+b;Brush existing;
        if(gradients.TryGetValue(key,out existing))return existing;
        var l = new LinearGradientBrush(((SolidColorBrush)C(a)).Color, ((SolidColorBrush)C(b)).Color, 90);
        l.Freeze();
        if(gradients.Count<256)gradients[key]=l;
        return l;
    }
    Rect R(double x, double y, double w, double h)
    {
        return new Rect(x, y, w, h);
    }
    void Box(double x, double y, double w, double h, string fill, double radius = 0, string stroke = null)
    {
        if (w <= 0 || h <= 0)
            return;
        g.DrawRoundedRectangle(fill == null ? null : C(fill), stroke == null ? null : new Pen(C(stroke), 1.7),
                               R(x, y, w, h), radius, radius);
    }
    void Grad(double x, double y, double w, double h, string a, string b, double radius = 0)
    {
        g.DrawRoundedRectangle(Gradient(a, b), null, R(x, y, w, h), radius, radius);
    }
    readonly Dictionary<Tuple<string,Typeface,double,string,double,bool>,DrawingGroup> textRuns =
        new Dictionary<Tuple<string,Typeface,double,string,double,bool>,DrawingGroup>();
    void Text(string val, double x, double y, double size, string color, double width = 0,
              bool center = false)
    {
        if (String.IsNullOrEmpty(val))
            return;
        var key=Tuple.Create(val,font,size,color,width,center);
        DrawingGroup run;
        if(!textRuns.TryGetValue(key,out run)){
            var ft = new FormattedText(val, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, font, size,
                                       C(color), 1.0);
            if (width > 0)
            {
                ft.MaxTextWidth = width;
                ft.MaxLineCount = 1;
                ft.Trimming = TextTrimming.CharacterEllipsis;
                if (center)
                    ft.TextAlignment = TextAlignment.Center;
            }
            run=new DrawingGroup();
            using(var dc=run.Open())dc.DrawText(ft,new Point(0,0));
            run.Freeze();
            if(textRuns.Count>=96)textRuns.Clear();
            textRuns[key]=run;
        }
        g.PushTransform(new TranslateTransform(x,y));
        g.DrawDrawing(run);
        g.Pop();
    }
    void ImagePart(BitmapSource source, Rect from, Rect to, double radius)
    {
        if(source==body)from.Offset(-444,-213);
        if(source==surface && source!=proj && loaded>0 && loaded<16){
            var bounds=loaded<10?crops[loaded]:chassis[loaded-10];
            from.Offset(-bounds.X,-bounds.Y);
        }
        if(loaded>=16 && source==surface){var area=chassis[loaded-10];from.Offset(-area.X,-area.Y);}
        var b = new ImageBrush(source) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = from,
                                         Stretch = Stretch.Fill };
        g.DrawRoundedRectangle(b, null, to, radius, radius);
    }
    void Logo(double x, double y, double w)
    {
        ImagePart(logo,
                  R(logo.PixelWidth * .058, logo.PixelHeight * .435, logo.PixelWidth * .884,
                    logo.PixelHeight * .13),
                  R(x, y, w, w * .083), 2);
    }
    void Bind(string name, double x, double y, double w, double h, double arg = 0, bool enabled = true)
    {
        Rect r = R(x, y, w, h);
        Hits.Add(new Hit { R = r, Name = name, Arg = arg, Enabled = enabled });
        if (s.Browsing && (name == "Prev" || name == "Next" || name == "Play"))
            Hits[Hits.Count - 1].Enabled = enabled = true;
        if (!enabled)
        {
            var shade = new RadialGradientBrush(Light("B0080A0F"), Light("00080A0F"));
            g.DrawEllipse(shade, null, new Point(x + w * .5, y + h * .5), w * .53, h * .56);
        }
    }
    void Key(string name, string label, double x, double y, double w, double h, bool lit = false,
             double arg = 0, bool enabled = true)
    {
        Box(x - 2, y - 2, w + 4, h + 4, "08090B", 7, "454750");
        Grad(x, y, w, h, lit ? led : "484B50",
             lit ? (s.Skin == 1   ? "C47831"
                    : s.Skin == 2 ? "268D87"
                                  : "4386A8")
                 : "16181C",
             6);
        Box(x + 3, y + 2, w - 6, 2, "50FFFFFF");
        Text(label, x, y + h * .5 - 14, 23, lit ? "071421" : "DDE6F1", w, true);
        Bind(name, x, y, w, h, arg, enabled);
    }
    void Bars(double x, double y, double w, double h, int count, int rows)
    {
        if(Visualizing){VisualBand(x,y,w,h);return;}
        var spectrum = s.FFT;
        for (int i = 0; i < count; i++)
        {
            int k = i * 40 / count;
            for (int j = 0; j < rows; j++)
            {
                string tone = spectrum.Bars[k] * rows > j ? led : dim;
                if (spectrum.Peaks[k] > .04 && (int)(spectrum.Peaks[k] * (rows - 1)) == j)
                    tone = "FFBB52";
                Box(x + i * w / count, y + h - (j + 1) * h / rows, w / count - 4, h / rows - 2, tone);
            }
        }
    }
    string Time(double t)
    {
        return ((int)t / 60).ToString("00") + ":" + ((int)t % 60).ToString("00");
    }
    internal static string SourceLabel(string raw)
    {
        if (String.IsNullOrWhiteSpace(raw))
            return "SYSTEM AUDIO";
        string name = raw.ToLowerInvariant().Replace("\\", "/").Split('/').Last();
        string key = name.Replace("-", "").Replace(".", "").Replace(" ", "").Replace("_", "");
        if (key.Contains("youtubemusic") || key.Contains("musicyoutube") || key.Contains("ytmdesktop"))
            return "YOUTUBE MUSIC";
        if (key.Contains("youtube"))
            return "YOUTUBE";
        if (key.Contains("spotify"))
            return "SPOTIFY";
        if (key.Contains("applemusic"))
            return "APPLE MUSIC";
        if (key.Contains("echomusic"))
            return "ECHO MUSIC";
        if (key.Contains("microsoftedge") || key.Contains("msedge"))
            return "EDGE";
        if (key.Contains("chrome"))
            return "CHROME";
        if (key.Contains("firefox"))
            return "FIREFOX";
        if (key.Contains("vlc"))
            return "VLC";
        if (key.Contains("zunemusic") || key.Contains("wmplayer") || key.Contains("mediaplayer"))
            return "MEDIA PLAYER";
        name = name.Replace(".exe", "").Trim();
        return name.Length >= 2 && name.Length <= 20 &&
                       name.All(c => Char.IsLetterOrDigit(c) || c == ' ' || c == '-')
                   ? name.ToUpperInvariant()
                   : "SYSTEM AUDIO";
    }
    string SourceName()
    {
        return s.IsLocal ? "LOCAL / USB" : SourceLabel(s.Now.Source);
    }
    string Notice
    {
        get {
            return s.MessageUntil > DateTime.Now? s.Message : "";
        }
    }
    void Rack()
    {
        int first = Hits.Count;
        double top = s.TopUnits + 10;
        g.PushTransform(new TranslateTransform(0, top));
        int h = s.Expanded ? 406 : 64;
        Grad(0, 0, 1800, h, "686A6D", "101113", 29);
        Grad(6, 6, 1788, h - 13,
             s.Skin == 0   ? "343437"
             : s.Skin == 1 ? "37302F"
                           : "192A3D",
             s.Skin == 2 ? "080E18" : "16171A", 23);
        Box(44, 0, 1712, h - 4, null, 4, "08090B");
        Logo(75, 24, 188);
        Text("DSP  /  AUDIO RACK", 284, 16, 27, "CFD3D5");
        Bind("Rack", 53, 6, 474, 52);
        Key("Rack", s.Expanded ? "−" : "+", 525, 12, 55, 40);
        Key("Pin", "PIN", 596, 12, 72, 40, s.Topmost);
        Text("DECK", 722, 19, 22, "BBC7CF");
        for (int i = 0; i < s.Names.Length; i++)
            Key("Skin", s.Names[i], 792 + i * 204, 12, 199, 40, s.Skin == i, i);
        Key("Hide", "TRAY", 1445, 12, 118, 40);
        Key("Exit", "EXIT", 1580, 12, 134, 40);
        if (!s.Expanded)
        {
            OffsetRack(first, top);
            g.Pop();
            return;
        }
        Box(45, 62, 1710, 3, "0D1013");
        Box(45, 65, 1710, 1, "666667");
        var d = s.Local.Dsp;
        Text("+12", 65, 100, 21, "DBDFE2");
        Text("0", 80, 207, 21, "DBDFE2");
        Text("−12", 65, 314, 21, "DBDFE2");
        for (int i = 0; i < 12; i++)
        {
            double x = 124 + i * 51;
            for (int j = 0; j <= 12; j++)
                Box(x - 24, 110 + j * 18, 48, 2, j == 6 ? led : "5C6267");
            Box(x - 15, 88, 30, 264, "090A0B", 10, "575961");
            Box(x - 5, 99, 10, 239, "161619", 4);
            double y = 218 - 9 * d.Gain[i];
            Grad(x - 19, y - 23, 38, 46, "62666B", "090C12", 5);
            Box(x - 15, y - 3, 30, 6, led, 2);
            for (int t = -1; t <= 1; t += 2)
                for (int j = 0; j < 3; j++)
                    Box(x - 13, y + t * (9 + j * 4), 26, 1, "7733373B");
            Text(Curve.Labels[i], x - 25, 357, 21, i >= 10 ? led : "E0DDDB", 50, true);
            Bind("Gain", x - 24, 110, 48, 216, i);
        }
        Key("Loud", "LOUD", 741, 91, 133, 41, d.Loud);
        Key("Bass", "BASS", 741, 150, 133, 41, d.Bass);
        Key("Stage",
            d.Width == 1   ? "STEREO"
            : d.Width == 0 ? "MONO"
                           : "WIDE",
            741, 210, 133, 41, d.Width != 1);
        Key("Curve", d.Name.ToUpperInvariant(), 741, 270, 133, 41);
        Key("Equalizer",
            s.IsLocal        ? "EQ LIVE"
            : s.Loop.Routing ? "SYSTEM EQ"
                             : "ROUTE EQ",
            718, 340, 167, 42, s.IsLocal || s.Loop.Routing);
        Box(903, 86, 3, 289, "0A0C0D");
        Key("Folder", "OPEN FOLDER", 937, 82, 173, 41);
        Key("Source", s.IsLocal ? "LOCAL / USB" : "SYSTEM", 1126, 82, 161, 41, !s.IsLocal);
        Text(s.IsLocal            ? s.Local.OutputLabel
             : s.Loop.Error != "" ? "OUTPUT UNAVAILABLE"
             : s.Loop.Routing     ? s.Loop.TargetName
                                  : s.Loop.DeviceName,
             1308, 91, 21, led, 402);
        Box(936, 140, 783, 191, "09151B", 10, "454B51");
        Text(s.Folder == "" ? "Select a folder to load local music" : s.Folder, 954, 147, 23, led, 745);
        Box(948, 175, 744, 1, "445C62");
        for (int row = 0; row < 6 && s.Scroll + row < s.Local.Files.Count; row++)
        {
            int i = s.Scroll + row;
            double y = 177 + row * 25;
            if (i == s.Local.Index)
                Box(944, y, 763, 25, dim);
            Text((i + 1).ToString("00") + "   " + Path.GetFileName(s.Local.Files[i]), 955, y, 21,
                 i == s.Local.Index ? "FFFFFF" : led, 740);
            Bind("Select", 944, y, 763, 25, i);
        }
        for (int j = 0; j < 2; j++)
        {
            double x = 943 + 395 * j;
            Text(j == 0 ? "BALANCE" : "FADER", x, 350, 21, "CACCD1");
            Box(x + 110, 360, 243, 7, "05070B", 3);
            Box(x + 110 + 116 * (1 + (j == 0 ? d.Balance : d.Fader)), 350, 15, 27, led, 4);
            Bind(j == 0 ? "Balance" : "Fade", x + 110, 340, 243, 44, 0, j == 0 || s.Local.Rear);
        }
        OffsetRack(first, top);
        g.Pop();
    }
    void OffsetRack(int first, double top)
    {
        for (int i = first; i < Hits.Count; i++)
            Hits[i].R.Offset(0, top);
    }
    Color Light(string code)
    {
        return ((SolidColorBrush)C(code)).Color;
    }
    void Illuminate(Hit target, bool down, bool keyboard)
    {
        if (target == null || !target.Enabled)
            return;
        Rect r = target.R;
        double x = r.X + r.Width / 2, y = r.Y + r.Height / 2;
        string tone = s.Face == 9                  ? "FF41EE"
                      : s.Face == 8                ? "76FF87"
                      : s.Face == 3                ? "FF3828"
                      : s.Face == 5 || s.Face == 6 ? "55B7FF"
                                                   : led;
        var brush = new RadialGradientBrush();
        brush.GradientStops.Add(new GradientStop(Light("00" + tone), 1));
        if (down && target.Name != "Seek" && target.Name != "Gain" && target.Name != "Volume")
        {
            var well = new RadialGradientBrush(Light("89000000"), Light("00000000"));
            g.DrawEllipse(well, null, new Point(x, y - 4), r.Width * .61, r.Height * .62);
            Line(x - r.Width * .24, r.Bottom - 4, x + r.Width * .24, r.Bottom - 4, "8C" + tone, 2);
        }
        if (target.Name == "Knob" && r.Width / r.Height < 1.4)
        {
            brush.GradientStops.Add(new GradientStop(Light("00" + tone), .61));
            brush.GradientStops.Add(new GradientStop(Light((down       ? "AA"
                                                            : keyboard ? "88"
                                                                       : "50") +
                                                           tone),
                                                     .83));
            double radius = Math.Min(r.Width, r.Height) * .58;
            g.DrawEllipse(brush, null, new Point(x, y), radius, radius);
            return;
        }
        if (target.Name == "Gain")
            y = r.Bottom - (s.Local.Dsp.Gain[(int)target.Arg] + 12) * r.Height / 24;
        if (target.Name == "Seek" && s.Now.Duration > 0)
            x = r.X + r.Width * Shell.Clamp(s.Now.Time / s.Now.Duration);
        if (target.Name == "Volume")
            x = r.X + r.Width * s.Level;
        if (target.Name == "Balance")
            x = r.X + r.Width * (1 + s.Local.Dsp.Balance) / 2;
        if (target.Name == "Fade")
            x = r.X + r.Width * (1 + s.Local.Dsp.Fader) / 2;
        double ry = Math.Min(40, r.Height * .53), rx = Math.Min(ry * 2, Math.Min(88, r.Width * .53));
        if (target.Name == "Gain" || target.Name == "Seek")
        {
            rx = 25;
            ry = 16;
        }
        brush.GradientStops.Add(new GradientStop(Light((down ? "9C" : keyboard ? "77" : "38") + tone), 0));
        brush.GradientStops.Add(new GradientStop(Light((down ? "48" : "18") + tone), .54));
        g.DrawEllipse(brush, null, new Point(x, y + (down ? 2 : 0)), rx, ry);
        if (keyboard)
            Dot(x, y + ry * .54, 3.3, tone);
    }
    protected override void OnRender(DrawingContext dc)
    {
        g = dc;
        Hits.Clear();
        if (Scale <= 0)
            return;
        g.PushTransform(new ScaleTransform(Scale, Scale));
        g.PushTransform(new TranslateTransform(Shell.Inset, s.HeaderSpace));
        led = new[] { "88E9FF", "FFB161", "6FF1D5" }[s.Skin];
        dim = new[] { "1B3A46", "47332B", "164344" }[s.Skin];
        if (Splash)
        {
            SplashPanel();
        }
        else
        {
            if (previous != s.Now.Art)
            {
                previous = s.Now.Art;
                art = Program.Bitmap(previous,512);
            }
            Box(-32, -s.HeaderSpace, 1864, s.HeightUnits, "01000000");
            int lift = s.TopUnits - PhotoHeight(s.Face);
            for (int i = 1; i <= 21; i++)
            {
                int inset = 0;
                if (s.Face == 17 || s.Face == 19 || s.Face == 2 || s.Face == 1 || s.Face == 11)
                    continue;
                Box(inset - i, lift + 10 - i, 1800 - 2 * inset + i * 2,
                    s.TopUnits - lift + 2 * i - (s.Face == 1 ? 44 : 0), "03000000", 34 + i);
                if (lift > 0)
                    Box(315 - i, 10 - i, 1170 + i * 2, lift + 2 * i, "03000000", 32 + i);
            }
            double opacity = transition.IsRunning ? Math.Min(1, transition.Elapsed.TotalSeconds / .19) : 1;
            g.PushOpacity(.82 + .18 * (1-Math.Pow(1-opacity,3)));
            double fraction=fade.IsRunning?Math.Min(1,fade.Elapsed.TotalSeconds/.26):1;
            if(fraction<1)g.PushOpacity(fraction*fraction*(3-2*fraction));
            DrawDeck();
            if(fraction<1)g.Pop();
            g.Pop();
            if (s.Standby)
                SleepGlass(s.Face);
            else if (s.Expanded)
            {
                g.PushOpacity(opacity);
                Rack();
                g.Pop();
            }
            if(!s.Standby&&!s.Browsing&&s.ShowMode==Verse)ShowScreen();
            if (!s.Standby && s.Browsing)
                ConsoleDisplay();
            if(!s.HeaderHidden){Strip();QuickKeys();}
            var active = pressed ?? over;
            if (active != null && Hits.Any(b => b.R == active.R && b.Name == active.Name))
                {if(pressed!=null && active.R.Y>=0 && active.R.Width<230 && active.Name!="Knob") Grad(active.R.X,active.R.Y+3,active.R.Width,active.R.Height,"9A090909","23FFFFFF",9);Illuminate(active, pressed != null, false);}
            if (s.FocusIndex >= 0 && s.FocusIndex < Hits.Count)
                Illuminate(Hits[s.FocusIndex], false, true);
        }
        g.Pop();
        g.Pop();
    }
}
