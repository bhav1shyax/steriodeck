using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Globalization;
partial class PanelView
{
    class ConsoleState
    {
        public string Page = "Dashboard", Digits = "", Reply = "", Destination = "Marina", Provider = "";
        public int Paper, Appearance, Month, Route, Zoom, Forecast;
        public bool Calling, Read, Clear, Muted;
        public DateTime CallStart;
        public List<string> Recent = new List<string> { "Maps", "Music", "Phone" };
        public double PanX, PanY;
    }
    readonly ConsoleState ios = new ConsoleState(), auto = new ConsoleState();
    ConsoleState os
    {
        get {
            return s.Scene == 1 ? ios : auto;
        }
    }
    bool IsApple
    {
        get {
            return s.Scene == 1;
        }
    }
    bool Day
    {
        get {
            return os.Appearance == 1 ||
                   os.Appearance == 2 && DateTime.Now.Hour >= 7 && DateTime.Now.Hour < 19;
        }
    }
    string Ink
    {
        get {
            return Day ? "162137" : "F8FAFF";
        }
    }
    string Card
    {
        get {
            return Day ? "F1FFFFFF" : "EE202633";
        }
    }
    string Accent
    {
        get {
            return Day ? "075BC6" : IsApple ? "59BAFF" : "A9D2FF";
        }
    }
    internal string Page
    {
        get {
            return os.Page;
        }
    }
    internal void Navigate(string item)
    {
        s.FocusIndex = -1;
        over = null;
        hover = null;
        ToolTip = null;
        s.MessageUntil = DateTime.MinValue;
        string old = os.Page;
        if (item.StartsWith("Key "))
        {
            if (os.Digits.Length < 18)
                os.Digits += item.Substring(4);
        }
        else if (item.StartsWith("Reply "))
        {
            os.Reply = item.Substring(6);
            os.Read = true;
            s.Note("Reply saved in simulation");
        }
        else
            switch (item)
            {
            case "Browser": s.ShowMedia(true);return;
            case "Video": if(s.movie==null)s.OpenVideo();else s.ShowMedia(false);return;
            case "Next page":
                os.Page = "More";
                break;
            case "Previous page":
                os.Page = "Apps";
                break;
            case "Devices":
                s.Menu();
                break;
            case "Pan map":
                return;
            case "Delete":
                if (os.Digits.Length > 0)
                    os.Digits = os.Digits.Substring(0, os.Digits.Length - 1);
                break;
            case "Call":
                if (os.Digits == "")
                {
                    s.Note("Enter a number");
                    break;
                }
                os.Calling = true;
                os.CallStart = DateTime.Now;
                break;
            case "End":
                os.Calling = false;
                os.Digits = "";
                break;
            case "Mic":
                os.Muted = !os.Muted;
                break;
            case "Clear":
                os.Clear = true;
                os.Read = true;
                break;
            case "Messages":
                os.Read = true;
                os.Page = item;
                break;
            case "Zoom in":
                os.Zoom = Math.Min(4, os.Zoom + 1);
                break;
            case "Zoom out":
                os.Zoom = Math.Max(-1, os.Zoom - 1);
                break;
            case "Recenter":
                os.PanX = os.PanY = 0;
                os.Zoom = 0;
                break;
            case "Destination":
                os.Route = (os.Route + 1) % 3;
                os.Destination = new[] { "Marina", "City park", "Central station" }[os.Route];
                os.PanX = os.PanY = 0;
                break;
            case "Previous month":
                os.Month = Math.Max(-120, os.Month - 1);
                break;
            case "Next month":
                os.Month = Math.Min(120, os.Month + 1);
                break;
            case "Today":
                os.Month = 0;
                os.Forecast = 0;
                break;
            case "Tomorrow":
                os.Forecast = 1;
                break;
            case "Dark":
            case "Light":
            case "Auto":
                os.Appearance = Array.IndexOf(new[] { "Dark", "Light", "Auto" }, item);
                break;
            case "Coast":
            case "Aurora":
            case "Ember":
            case "Indigo":
                os.Paper = Array.IndexOf(new[] { "Coast", "Aurora", "Ember", "Indigo" }, item);
                break;
            case "Switch dashboard":
                s.Do("Swap");
                break;
            case "Volume":
                s.ReadMaster(false);
                if (s.CanVolume)
                {
                    s.Note("VOL " + s.Percent);
                    s.ShowingVolume = true;
                }
                else
                    s.Note("No audio output");
                break;
            case "Windows audio":
                s.Source(false);
                os.Page = "Music";
                break;
            case "Local folder":
                s.Do("Folder");
                if (s.IsLocal)
                    os.Page = "Music";
                break;
            case "Back 15":
            case "Ahead 30":
                if (s.Now.CanSeek && s.Now.Duration > 0)
                    s.Do("Seek", Shell.Clamp((s.Now.Time + (item == "Back 15" ? -15 : 30)) / s.Now.Duration));
                else
                    s.Note("Seeking unavailable");
                break;
            case "Spotify":
            case "YT Music":
            case "Apple Music":
                os.Provider = item;
                os.Page = "Player";
                break;
            case "Listen":
                if (s.Media.Select(os.Provider))
                {
                    s.Source(false);
                    os.Page = "Music";
                    s.Note(os.Provider);
                }
                else
                    s.Note("Start " + os.Provider + " in Windows first");
                break;
            case "Automatic":
                s.Media.Select("");
                s.Source(false);
                os.Page = "Music";
                break;
            default:
                os.Page = item;
                break;
            }
        if (old != os.Page)
        {
            travel=0;if(!s.Testing)opening.Restart();
            if (os.Page != "Dashboard" && os.Page != "Apps" && os.Page != "More" && os.Page != "Alerts" &&
                os.Page != "Player")
            {
                os.Recent.Remove(os.Page);
                os.Recent.Insert(0, os.Page);
            }
            swipe=0;
        }
        InvalidateVisual();
    }
    static readonly Typeface iconFont = new Typeface("Segoe MDL2 Assets");
    void Symbol(string glyph, double cx, double cy, double size, string color)
    {
        var type = new FormattedText(glyph, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, iconFont,
                                     size, C(color), 1);
        g.DrawText(type, new Point(cx - type.Width / 2, cy - type.Height / 2));
    }

    void AppIcon(string name, double x, double y, double size)
    {
        
        string glyph = "\uE8B7", a = "4387FB", b = "0C53CC";
        switch (name)
        {
        case "Browser":glyph="\uE774";a="009ACC";b="153FEA";break;
        case "Video":glyph="\uE714";a="FF5C54";b="AC0C36";break;
        case "Maps":
            glyph = "\uE707";
            a = "52D595";
            b = "1687CB";
            break;
        case "Music":
        case "Apple Music":
            glyph = "\uE8D6";
            a = "FF7087";
            b = "F31447";
            break;
        case "Phone":
            glyph = "\uE717";
            a = "64EB80";
            b = "0BBB44";
            break;
        case "Messages":
            glyph = "\uE8BD";
            a = "70E886";
            b = "10C45F";
            break;
        case "Weather":
            glyph = "\uE753";
            a = "45BDFF";
            b = "1954D0";
            break;
        case "Calendar":
            glyph = "\uE787";
            a = "FF9862";
            b = "ED4D37";
            break;
        case "Clock":
            glyph = "\uE823";
            a = "4A4C58";
            b = "050509";
            break;
        case "Settings":
            glyph = "\uE713";
            a = "A8B1BF";
            b = "495465";
            break;
        case "Spotify":
            a = b = "1ED760";
            break;
        case "YT Music":
            a = b = "FF1033";
            break;
        case "Podcasts":
            glyph = "\uE720";
            a = "D982FA";
            b = "8D2BDC";
            break;
        case "Audiobooks":
            glyph = "\uE736";
            a = "FFBC45";
            b = "FF720C";
            break;
        case "Alerts":
            glyph = "\uEA8F";
            a = "FE9E46";
            b = "E85335";
            break;
        case "Dashboard":
            glyph = "\uE8A9";
            a = "4AC8C8";
            b = "057D92";
            break;
        case "Assistant":
            glyph = "\uE720";
            break;
        }
        double r = size / 2;
        Grad(x - r, y - r, size, size, a, b, IsApple ? size * .235 : r);
        if (name == "Spotify")
        {
            g.PushTransform(new TranslateTransform(x, y));
            g.PushTransform(new ScaleTransform(size / 100, size / 100));
            for (int i = 0; i < 3; i++)
            {
                g.PushTransform(new TranslateTransform(0, i * 14 - 10));
                g.DrawGeometry(null,
                               new Pen(C("0B2018"), 8 - i) { StartLineCap = PenLineCap.Round,
                                                             EndLineCap = PenLineCap.Round },
                               Geometry.Parse("M-30,-7 Q0,-17 30,0"));
                g.Pop();
            }
            g.Pop();
            g.Pop();
        }
        else if (name == "YT Music")
        {
            g.DrawEllipse(null, new Pen(Brushes.White, size * .036), new Point(x, y), r * .64, r * .64);
            Symbol("\uE768", x, y, size * .34, "FFFFFF");
        }
        else if (name == "Maps" && IsApple)
            ImagePart(surface, R(1070, 495, 59, 60), R(x - r, y - r, size, size), size * .22);
        else
            Symbol(glyph, x, y, size * .56, "FFFFFF");
        
    }
    void Link(string item, double x, double y, double w, double h)
    {
        Bind("@" + item, x, y, w, h);
    }
    void Chip(string item, string caption, double x, double y, double w, double h, bool active = false)
    {
        Box(x, y, w, h, active ? Accent : Day ? "D7E5F6" : "354153", IsApple ? 16 : h / 2);
        Label(caption, x + 5, y + h / 2 - 17, 27, w - 10, true, active ? (Day ? "FFFFFF" : "08182C") : Ink);
        Link(item, x, y, w, h);
    }
    void Dock(bool apple)
    {
        if (apple)
        {
            Grad(1051, 343, 97, 520, "343844", "161924", 20);
            Label(Clock, 1052, 355, 26, 94, true);
            Label("▰ 5G", 1054, 392, 21, 91, true);
            Box(1078, 432, 40, 17, null, 4, "D5DCE7");
            Box(1081, 435, 29, 11, "FFFFFF", 2);
            Box(1119, 437, 3, 7, "D5DCE7");
            Link("Alerts", 1055, 348, 88, 112);
            if (!os.Clear && !os.Read)
                Dot(1136, 361, 6, "FF5453");
            for (int i = 0; i < 3; i++)
            {
                var name = os.Recent[i];
                AppIcon(name, 1099, 498 + i * 77, 60);
                Link(name, 1060, 461 + i * 77, 79, 74);
            }
            Symbol("\uE767", 1099, 735, 32, "FFFFFF");
            Link("Volume", 1060, 700, 79, 68);
            Symbol(Page == "Dashboard" ? "\uE80A" : "\uE8A9", 1099, 819, 42, "FFFFFF");
            Link(Page == "Dashboard" ? "Apps" : "Dashboard", 1057, 775, 84, 80);
        }
        else
        {
            Box(1010, 802, 1469, 86, "050608", 18);
            for (int i = 0; i < 9; i++)
                Dot(1047 + 12 * (i % 3), 833 + 12 * (i / 3), 4.4, "FFFFFF");
            Link(Page == "Apps" ? "Dashboard" : "Apps", 1016, 805, 84, 80);
            Symbol("\uE720", 1150, 845, 35, "86BCFF");
            Link("Assistant", 1107, 805, 83, 80);
            for (int i = 0; i < 3; i++)
            {
                string name = new[] { "Music", "Maps", "Phone" }[i];
                AppIcon(name, 1244 + 91 * i, 844, 53);
                Link(name, 1202 + 91 * i, 806, 84, 77);
            }
            Symbol("\uE8A9", 1530, 845, 36, "D1E6FF");
            Link("Dashboard", 1485, 805, 90, 80);
            Symbol("\uE767", 1900, 845, 33, "D1E6FF");
            Link("Volume", 1855, 805, 90, 80);
            Label("5G", 1960, 827, 27, 56, true);
            Symbol("\uE83F", 2040, 845, 30, "E8EDF3");
            Symbol("\uE753", 2115, 845, 32, "FFD568");
            Label("26°C", 2140, 827, 27, 88);
            Link("Weather", 2076, 805, 141, 80);
            Label(DateTime.Now.ToString("h:mm tt", CultureInfo.InvariantCulture), 2220, 828, 27, 159, true);
            Link("Clock", 2220, 805, 159, 80);
            Symbol("\uEA8F", 2420, 845, 32, "FFFFFF");
            Link("Alerts", 2380, 805, 81, 80);
            if (!os.Clear && !os.Read)
                Dot(2435, 828, 6, "66BCFF");
        }
    }
    void Projection(bool apple)
    {
        double x = apple ? 1148 : 1010, y = apple ? 343 : 300, w = apple ? 1236 : 1469, h = apple ? 520 : 503;
        led = apple ? "FFFFFF" : "B3D6FF";
        Box(apple?1050:1009,y-2,apple?1336:1473,apple?524:591,"05080D");
        DashboardMotion(x,y,w,h);
        if (Page == "Music")
            NowPlaying(apple);
        else
        {
            int start = Hits.Count;
            double scale=Math.Min(w/1200,h/500);
            Box(x,y,w,h,"0D1524");
            x+=(w-1200*scale)/2;y+=(h-500*scale)/2;
            w=1200*scale;h=500*scale;
            g.PushTransform(new MatrixTransform(scale,0,0,scale,x,y));
            g.PushClip(new RectangleGeometry(R(0, 0, 1200, 500), 23, 23));

            DrawPage();

            g.Pop();
            g.Pop();
            for (int j = start; j < Hits.Count; j++)
            {
                var hit = Hits[j];
                var a = hit.R;
                hit.R = R(x + a.X * w / 1200, y + a.Y * h / 500, a.Width * w / 1200, a.Height * h / 500);
            }
        }
        g.Pop();g.Pop();g.Pop();
        Dock(apple);
        if (Notice != "")
        {
            double left = x + w * .5 - 340;
            Box(left, y + 12, 680, 74, apple ? "F3242530" : "FA293344", apple ? 21 : 37);
            Label(Notice, left + 10, y + 30, 28, s.ShowingVolume ? 175 : 660, true);
            if (s.ShowingVolume)
            {
                Box(left + 196, y + 43, 445, 12, "536075", 6);
                Box(left + 196, y + 43, 445 * MeterLevel, 12, led, 6);
                Bind("Volume", left + 196, y + 18, 445, 61);
            }
        }
    }
}
