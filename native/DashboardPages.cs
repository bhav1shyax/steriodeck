using System;
using System.Windows;
using System.Windows.Media;
partial class PanelView
{
    static readonly string[] papers = { "Coast", "Aurora", "Ember", "Indigo" };
    static readonly string[] tops = { "036DB4", "11745C", "F04648", "533CBA" };
    static readonly string[] bottoms = { "071B49", "051E34", "490E47", "12092A" };
    void Wallpaper(int index, double x, double y, double w, double h)
    {
        g.PushTransform(new MatrixTransform(w / 1200, 0, 0, h / 500, x, y));
        g.PushClip(new RectangleGeometry(R(0, 0, 1200, 500), 30, 30));
        Grad(0, 0, 1200, 500, tops[index], bottoms[index]);
        string[] paths = IsApple ? new[] { "M-30,430 C400,500 470,-220 1270,40 L1270,560 H-30 Z",
                                           "M120,540 C500,420 590,-100 1280,70 L1280,560 Z",
                                           "M620,550 Q770,260 1250,190 V560 Z" }
                                 : new[] { "M-20,450 Q410,100 840,310 T1300,210 V540 H-20Z",
                                           "M-20,240 Q410,570 720,260 T1300,280 V540 H-20Z",
                                           "M-20,550 Q430,510 710,370 T1300,420 V550Z" };
        for (int i = 0; i < 3; i++){
            g.PushTransform(new TranslateTransform(parallax*(i+1)*.22,0));
            g.DrawGeometry(Gradient(i == 0   ? "70B1FDFF"
                                    : i == 1 ? "83160D61"
                                             : "A0" + tops[index],
                                    "DA" + bottoms[index]),
                           null, Geometry.Parse(paths[i]));g.Pop();}
        if(customPaper!=null && w>=1000){g.DrawRectangle(new ImageBrush(customPaper){Stretch=Stretch.UniformToFill},null,R(-35+parallax,0,1270,500));Box(0,0,1200,500,"65000000");}
        if (Day)
            Box(0, 0, 1200, 500, "A3FFFFFF");
        g.Pop();
        g.Pop();
    }
    void DrawPage()
    {
        Wallpaper(os.Paper, 0, 0, 1200, 500);
        if (Page == "Dashboard")
        {
            Split();
            return;
        }
        if (Page == "Apps" || Page == "More")
        {
            GridPage();
            return;
        }
        if (Page == "Maps")
        {
            Map(0, 0, 1200, 500, true);
            return;
        }
        Chip("Apps", "‹  Apps", 24, 16, 149, 58);
        Label(Page == "Player" ? os.Provider : Page, 202, 22, 35, 630, false, Ink);
        Chip("Dashboard", "Dashboard", 941, 16, 227, 58);
        Box(22, 90, 1156, 392, Card, 28);
        switch (Page)
        {
        case "Settings":
            for (int i = 0; i < 4; i++)
            {
                double x = 50 + i * 280;
                Wallpaper(i, x, 115, 256, 130);
                Label(papers[i] + (i == os.Paper ? "  ✓" : ""), x, 250, 26, 256, true,
                      i == os.Paper ? Accent : Ink);
                Link(papers[i], x, 111, 256, 180);
            }
            for (int i = 0; i < 3; i++)
            {
                string option = new[] { "Dark", "Light", "Auto" }[i];
                Chip(option, option, 52 + i * 182, 307, 164, 62, i == os.Appearance);
            }
            Chip("Switch dashboard", IsApple ? "Android Auto" : "CarPlay", 630, 307, 240, 62);
            Chip("Sources", "Audio source", 888, 307, 247, 62);
            Label("Volume", 58, 400, 28, 200, false, Ink);
            Box(246, 415, 760, 12, "617187", 6);
            Box(246, 415, 760 * s.Level, 12, Accent, 6);
            Dot(246 + 760 * s.Level, 421, 15, Accent);
            Bind("Volume", 246, 389, 760, 64, 0, s.CanVolume);
            Label(s.Percent + "%", 1021, 400, 28, 123, true, Ink);
            break;
        case "Phone":
            Phone();
            break;
        case "Messages":
            Label("Alex   •   Simulated conversation", 60, 114, 27, 980, false, Accent);
            Box(59, 168, 630, 68, Day ? "DDEBFA" : "384459", 29);
            Label("Meet me by the marina?", 88, 181, 31, 570, false, Ink);
            if (os.Reply != "")
            {
                Box(666, 255, 460, 68, "1167CD", 29);
                Label(os.Reply, 680, 269, 29, 430, true);
            }
            string[] replies = { "On my way", "In 10 minutes", "Call you later" };
            for (int i = 0; i < 3; i++)
                Chip("Reply " + replies[i], replies[i], 60 + 365 * i, 367, 335, 75);
            break;
        case "Alerts":
            if (os.Clear)
                Label("No new notifications", 90, 240, 38, 1000, true, Ink);
            else
            {
                AppIcon("Messages", 103, 172, 68);
                Label("Alex    •    " + (os.Read ? "Read" : "New message") + "    •    Demo", 162, 128, 26,
                      770, false, Accent);
                Label("Meet me by the marina?", 162, 165, 32, 820, false, Ink);
                Link("Messages", 52, 112, 1000, 114);
                AppIcon("Music", 103, 299, 68);
                Label(SourceName(), 162, 252, 26, 780, false, Accent);
                Label(Title, 162, 292, 32, 820, false, Ink);
                Link("Music", 52, 239, 1000, 114);
                Chip("Clear", "Clear all", 837, 380, 288, 66);
            }
            break;
        case "Calendar":
            CalendarPage();
            break;
        case "Clock":
            Label(DateTime.Now.ToString("HH:mm:ss"), 70, 139, 109, 1060, true, Ink);
            Label(DateTime.Now.ToString("dddd, d MMMM yyyy"), 70, 283, 36, 1060, true, Accent);
            Chip("Calendar", "Calendar", 450, 367, 300, 70);
            break;
        case "Weather":
            Symbol("\uE753", 185, 235, 133, "FFC042");
            Label(os.Forecast == 0 ? "26°C   Mostly sunny" : "24°C   Light clouds", 307, 146, 55, 810, false,
                  Ink);
            Label("Marina    •    Simulated forecast", 311, 227, 28, 730, false, Accent);
            Label(os.Forecast == 0 ? "High 29°   Low 18°   •   Wind 8 km/h"
                                   : "High 26°   Low 17°   •   Wind 12 km/h",
                  310, 279, 28, 800, false, Ink);
            Chip("Today", "Today", 305, 365, 301, 71, os.Forecast == 0);
            Chip("Tomorrow", "Tomorrow", 635, 365, 304, 71, os.Forecast == 1);
            break;
        case "Assistant":
            Symbol("\uE720", 604, 176, 68, Accent);
            Label("Choose a simulated command", 51, 230, 32, 1098, true, Ink);
            Chip("Maps", "Show route", 60, 337, 330, 76);
            Chip("Music", "Open music", 431, 337, 330, 76);
            Chip("Weather", "Check weather", 801, 337, 330, 76);
            break;
        case "Sources":
            Label("Playing from   •   " + SourceName(), 66, 136, 38, 1068, false, Ink);
            Label(s.IsLocal ? s.Local.OutputLabel : s.Loop.DeviceName, 67, 203, 28, 1031, false, Accent);
            Chip("Automatic", "Windows audio", 64, 290, 330, 78);
            Chip("Local folder", "Local folder", 430, 290, 330, 78);
            Chip("Devices", "Audio devices", 795, 290, 330, 78);
            Label("Use the audio devices menu for Bluetooth and system EQ routing.", 65, 402, 25, 1076, false,
                  Ink);
            break;
        case "Player":
            AppIcon(os.Provider, 185, 260, 165);
            Label(os.Provider, 337, 133, 52, 746, false, Ink);
            Label("Use a running Windows media session.", 340, 221, 29, 797, false, Accent);
            Chip("Listen", "Connect player", 336, 320, 365, 78, true);
            Chip("Music", "Now Playing", 742, 320, 330, 78);
            break;
        case "Podcasts":
        case "Audiobooks":
            Artwork(61, 130, 306);
            Label(Title, 406, 130, 40, 735, false, Ink);
            Label(Sub, 406, 191, 27, 724, false, Accent);
            Chip("Back 15", "−15 s", 406, 264, 179, 74);
            Chip("Ahead 30", "+30 s", 932, 264, 179, 74);
            led = Accent;
            Transport(598, 262, 320, 77);
            Progress(410, 372, 701);
            Label(Time(s.Now.Time) + "  /  " + Time(s.Now.Duration), 410, 400, 26, 315, false, Ink);
            Chip("Local folder", "Open folder", 830, 398, 280, 60);
            break;
        }
    }
    void GridPage()
    {
        var apps = IsApple ? (Page == "Apps" ? new[] { "Phone", "Apple Music", "Maps", "Messages", "Browser",
                                                       "Podcasts", "Audiobooks", "Settings" }
                                             : new[] { "Calendar", "Weather", "Clock", "Alerts", "Sources",
                                                       "Spotify", "YT Music", "Music" })
                           : new[] { "Maps",     "Music", "Spotify",  "YT Music", "Phone",   "Weather",
                                     "Calendar", "Clock", "Messages", "Alerts",   "Sources", "Settings" };
        if(!IsApple && Page=="More")apps=new[]{"Video","Browser","Audiobooks","Podcasts","Assistant","Settings","Maps","Dashboard"};
        if(s.Face!=1&&s.Face!=2)for(int k=0;k<apps.Length;k++)if(apps[k]=="Browser"||apps[k]=="Video")apps[k]=apps[k]=="Browser"?"Music":"Sources";
        int cols = apps.Length / 2;
        for (int i = 0; i < apps.Length; i++)
        {
            double cell = 1160.0 / cols, x = 20 + cell * (i % cols + .5), y = 104 + 201 * (i / cols);
            AppIcon(apps[i], x, y, IsApple ? 116 : 104);
            string name = apps[i] == "Music" ? "Now Playing" : apps[i];
            Label(name, x - cell * .5, y + 66, IsApple ? 29 : 25, cell, true, Ink);
            Link(apps[i], x - cell * .45, y - 76, cell * .9, 182);
        }
        if(s.Face==1||s.Face==2){if(!IsApple||Page!="Apps")Chip("Browser","Browser",60,426,240,58);Chip("Video","Video",898,426,240,58);}
        if (IsApple || s.Face==1)
        {
            Chip(Page == "Apps" ? "Next page" : "Previous page",
                 Page == "Apps" ? "1   /   2     ›" : "‹     2   /   2", 480, 427, 240, 58);
        }
        else
            Chip("Dashboard", "Dashboard", 454, 424, 292, 61);
    }
    void Split()
    {
        Map(14, 14, 665, 472, false);
        Box(694, 14, 492, 324, Card, 28);
        Artwork(717, 40, 132);
        Label(SourceName(), 870, 43, 21, 291, false, Accent);
        Label(Title, 870, 78, 30, 290, false, Ink);
        Label(Artist, 870, 122, 24, 290, false, Ink);
        Link("Music", 707, 24, 466, 154);
        Progress(725, 197, 428);
        led = Accent;
        Transport(743, 229, 401, 83);
        Box(694, 352, 492, 134, Card, 28);
        if (IsApple)
        {
            AppIcon("Messages", 752, 419, 70);
            Label("Messages", 815, 375, 24, 323, false, Accent);
            Label(os.Clear  ? "No new messages"
                  : os.Read ? "Alex   •   Read"
                            : "Alex   •   New message",
                  815, 411, 28, 351, false, Ink);
            Link("Messages", 695, 353, 490, 131);
        }
        else
        {
            Symbol("\uE753", 754, 418, 60, "FFC33C");
            Label("26°", 803, 376, 38, 135, false, Ink);
            Label("Sunny", 804, 427, 23, 146, false, Accent);
            Link("Weather", 697, 357, 235, 125);
            Label(DateTime.Now.ToString("ddd, d MMM"), 941, 381, 26, 230, true, Ink);
            Label(Clock, 940, 422, 25, 230, true, Accent);
            Link("Calendar", 945, 357, 227, 125);
        }
    }
    void Phone()
    {
        Label("Simulated call   •   No phone connection", 57, 130, 25, 532, false, Accent);
        Label(os.Digits == "" ? "Enter number" : os.Digits, 56, 195, 43, 542, false, Ink);
        if (os.Calling)
        {
            Label((DateTime.Now - os.CallStart).ToString(@"mm\:ss"), 56, 267, 36, 524, false, Accent);
            Chip("End", "End call", 60, 355, 245, 72, true);
            Chip("Mic", os.Muted ? "Unmute" : "Mute", 327, 355, 225, 72, os.Muted);
            Symbol("\uE717", 855, 274, 135, Accent);
            return;
        }
        Chip("Call", "Call", 60, 355, 245, 72, true);
        Chip("Delete", "Delete", 327, 355, 225, 72);
        for (int i = 0; i < 12; i++)
        {
            string key = "123456789*0#" [i].ToString();
            Chip("Key " + key, key, 610 + i % 3 * 175, 115 + 90 * (i / 3), 152, 76);
        }
    }
    void CalendarPage()
    {
        var date = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(os.Month);
        Label(date.ToString("MMMM yyyy"), 54, 118, 37, 376, false, Ink);
        Chip("Previous month", "‹", 52, 214, 114, 68);
        Chip("Next month", "›", 188, 214, 114, 68);
        Chip("Today", "Today", 52, 310, 250, 68, true);
        for (int j = 0; j < 7; j++)
            Label(new[] { "Su", "Mo", "Tu", "We", "Th", "Fr", "Sa" }[j], 372 + j * 110, 105, 25, 90, true,
                  Accent);
        for (int i = 0; i < DateTime.DaysInMonth(date.Year, date.Month); i++)
        {
            int pos = i + (int)date.DayOfWeek;
            double x = 372 + pos % 7 * 110, y = 151 + 54 * (pos / 7);
            bool today = date.AddDays(i) == DateTime.Today;
            if (today)
                Dot(x + 45, y + 17, 23, "136BD2");
            Label((i + 1).ToString(), x, y, 26, 90, true, today ? "FFFFFF" : Ink);
        }
    }
}
