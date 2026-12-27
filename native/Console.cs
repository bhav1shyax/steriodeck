using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using NAudio.CoreAudioApi;
using Microsoft.Win32;

partial class Shell
{
    public static readonly string[] Models = { "CD DSP",      "Android Auto", "CarPlay",    "Red 218",
                                               "Triple Dial", "Blue OEL",     "Silver VU",  "JDM Arc",
                                               "MDA-7755J",   "Twin Pulse",   "Studio 11",  "Touring LCD",
                                               "Amber Tape",  "Prism DSP",    "Night Drive", "Studio BBE", "Pacific 770", "Aurum Reel", "Crystal Reel", "Monza 960", "Cobalt 810", "Ember USB", "Reference D7", "C90 Cassette" };
    internal class Option
    {
        public Func<string> Text;
        public Action Select;
        public Action<int> Tune;
    }
    internal List<Option> Options = new List<Option>();
    internal string Page = "";
    internal int CursorRow;
    internal bool Editing;
    internal bool Browsing
    {
        get {
            return Page != "";
        }
    }
    internal bool Chime = true;
    const string runKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    bool AutoStart
    {
        get {
            return Registry.GetValue(@"HKEY_CURRENT_USER\" + runKey, "Steriodeck", null) != null;
        }
    }
    void ToggleStart()
    {
        if (Testing)
            return;
        using (var k = Registry.CurrentUser.CreateSubKey(runKey))
        {
            if (AutoStart)
                k.DeleteValue("Steriodeck", false);
            else
                k.SetValue("Steriodeck",
                           "\"" + System.Reflection.Assembly.GetExecutingAssembly().Location + "\"");
        }
    }
    string Preferences
    {
        get {
            return Path.Combine(Path.GetDirectoryName(Settings), "receiver.txt");
        }
    }
    void SavePreferences()
    {
        if (Testing)
            return;
        Directory.CreateDirectory(Path.GetDirectoryName(Settings));
        var dsp = Local.Dsp;
        File.WriteAllLines(Preferences, new[] {
            Face.ToString(), Chime.ToString(), Display.ToString(), Local.DecoderPath,
            String.Join(",", dsp.Gain.Select(v => ((int)v).ToString())), String.Join(",", dsp.Trim),
            String.Join(",", dsp.Delay),
            String.Join(",", new[] { dsp.Bass, dsp.Loud, dsp.HighPass, dsp.Surround }),
            String.Join(",", new[] { (int)Math.Round(dsp.Balance * 100), (int)Math.Round(dsp.Fader * 100),
                                     (int)Math.Round(dsp.Width * 100) }),Widget.ToString(),HeaderHidden.ToString(),ShowMode.ToString(),Theme.ToString(),Online.ToString(),LyricShift.ToString(),MenuDesign.ToString(),Tint.ToString(),Economy.ToString()
        });
    }
    void RestorePreferences()
    {
        if (Testing || !File.Exists(Preferences))
            return;
        try
        {
            string[] p = File.ReadAllLines(Preferences);
            if (p.Length < 3)
                return;
            if (p.Length >= 4)
                Local.DecoderPath = p[3];
            if(p.Length>=11){bool.TryParse(p[9],out Widget);bool.TryParse(p[10],out HeaderHidden);if(Widget)Topmost=false;}
            if(p.Length>=15){ShowMode=Math.Abs(int.Parse(p[11])%14);Theme=Math.Abs(int.Parse(p[12])%3);Online=p[13]=="True";LyricShift=int.Parse(p[14])%101;}
            if(p.Length>=18){MenuDesign=Math.Abs(int.Parse(p[15])%Designs.Length);Tint=Math.Abs(int.Parse(p[16])%Inks.Length);Economy=p[17]=="True";}
            int id = int.Parse(p[0]);
            Chime = bool.Parse(p[1]);
            Display = Math.Max(0, Math.Min(2, int.Parse(p[2])));
            if (id >= 0 && id < Models.Length)
                FinishAs(id);
            if (p.Length >= 9)
            {
                var dsp = Local.Dsp;
                var bands = p[4].Split(',').Select(int.Parse).ToArray();
                var trims = p[5].Split(',').Select(int.Parse).ToArray();
                var delays = p[6].Split(',').Select(int.Parse).ToArray();
                var flags = p[7].Split(',').Select(bool.Parse).ToArray();
                var stage = p[8].Split(',').Select(int.Parse).ToArray();
                if (bands.Length == 12 && bands.All(v => v >= -12 && v <= 12))
                {
                    for (int n = 0; n < 12; n++)
                        dsp.Gain[n] = bands[n];
                    if (bands.Any(v => v != 0))
                        dsp.Name = "Custom";
                }
                if (trims.Length == 4 && trims.All(v => v >= -12 && v <= 6))
                    dsp.Trim = trims;
                if (delays.Length == 4 && delays.All(v => v >= 0 && v <= 30))
                    dsp.Delay = delays;
                if (flags.Length == 4)
                {
                    dsp.Bass = flags[0];
                    dsp.Loud = flags[1];
                    dsp.HighPass = flags[2];
                    dsp.Surround = flags[3];
                }
                if (stage.Length == 3)
                {
                    dsp.Balance = PanStep(stage[0] / 100f, 0);
                    dsp.Fader = PanStep(stage[1] / 100f, 0);
                    dsp.Width = Math.Max(0, Math.Min(1.5f, stage[2] / 100f));
                }
                dsp.Revision++;
            }
        }
        catch
        {
            Note("DEFAULT SETTINGS");
        }
    }
    void Add(Func<string> name, Action action)
    {
        Options.Add(new Option { Text = name, Select = action });
    }
    void PageLink(string label)
    {
        Add(() => label, () => Browse(label));
    }
    void Command(string label, string cmd, double value = 0)
    {
        Add(() => label, () =>
                         {
                             ClosePanel();
                             Do(cmd, value);
                         });
    }
    void Tune(Func<string> name, Action<int> change)
    {
        Options.Add(new Option { Text = name, Select = () => Editing = !Editing, Tune = change });
    }
    public void ClosePanel()
    {
        Page = "";
        Editing = false;
        Options.Clear();
        FocusIndex = -1;
        panel.InvalidateVisual();
    }
    public void Back()
    {
        if (Editing)
            Editing = false;
        else if (Page == "Receiver")
            ClosePanel();
        else
            Browse("Receiver");
    }
    internal void Step(int delta)
    {
        if (Options.Count == 0)
            return;
        var item = Options[CursorRow];
        if (Editing && item.Tune != null)
            item.Tune(delta);
        else
            CursorRow = (CursorRow + delta % Options.Count + Options.Count) % Options.Count;
        panel.InvalidateVisual();
    }
    internal void Accept()
    {
        try
        {
            if (Options.Count > 0)
                Options[CursorRow].Select();
        }
        catch (Exception e)
        {
            ClosePanel();
            Note(e.Message);
        }
    }
    internal bool ConsoleKey(Key key)
    {
        if (!Browsing)
            return false;
        if (key == Key.Escape || key == Key.Back)
            Back();
        else if (key == Key.Enter || key == Key.Space)
            Accept();
        else if (key == Key.Right || key == Key.Down || key == Key.Tab)
            Step(1);
        else if (key == Key.Left || key == Key.Up)
            Step(-1);
        else if (key == Key.F10)
            ClosePanel();
        else
            return false;
        return true;
    }
    internal void Browse(string page)
    {
        ClosePanel();
        Page = page;
        CursorRow = 0;
        FocusIndex = -1;
        var d = Local.Dsp;
        switch (page)
        {
        case "Receiver":
            foreach (string name in new[] { "Decks", "Music", "Source", "Equalizer", "Sound", "Calibration",
                                            "Display", "Input", "Output", "System EQ", "Signal", "Settings",
                                            "Help" })
                PageLink(name);
            if (Face == 11)
                Command("Change view", "Mode");
            Command(Expanded ? "Hide rack" : "Open rack", "Rack");
            if (Skin == 1)
            {
                Command(FlipOpen ? "Fold" : "Raise screen", "Open");
                Command("Tilt", "Tilt");
                Command("Change view", "Mode");
            }
            Command("Minimize", "Hide");
            Command("Exit", "Exit");
            break;
        case "Decks":
            for (int i = 0; i < Models.Length; i++)
            {
                int n = i;
                Add(() => Models[n], () =>
                                     {
                                         ClosePanel();
                                         FinishAs(n);
                                     });
            }
            CursorRow = Face;
            break;
        case "Music":
            Command("Open folder", "Folder");
            for (int i = 0; i < Local.Files.Count; i++)
            {
                int n = i;
                Add(() => Path.GetFileNameWithoutExtension(Local.Files[n]), () =>
                                                                            {
                                                                                ClosePanel();
                                                                                Do("Select", n);
                                                                            });
            }
            if (IsLocal && Local.Files.Count > 0)
                CursorRow = Local.Index + 1;
            break;
        case "Source":
            Add(() => "Windows audio", () =>
                                       {
                                           ClosePanel();
                                           Source(false);
                                       });
            Add(() => "Local library", () =>
                                       {
                                           ClosePanel();
                                           Source(true);
                                       });
            Command("Load folder", "Folder");
            Command("Shuffle", "Shuffle");
            Command("Repeat", "Repeat");
            Command("Eject", "Disc");
            break;
        case "Equalizer":
            if (!IsLocal && !Loop.Routing)
                PageLink("System EQ");
            for (int i = 0; i < 12; i++)
            {
                int n = i;
                Tune(() => Curve.Labels[n] + (n < 10 ? " Hz " : " ") + d.Gain[n].ToString("+0;-0;0") + " dB",
                     v =>
                     {
                         d.Gain[n] = Math.Max(-12, Math.Min(12, d.Gain[n] + v));
                         d.Revision++;
                         d.Name = "Custom";
                     });
            }
            for (int i = 0; i < 6; i++)
            {
                int n = i;
                Command("Load " + d.Label(n), "Preset", n);
                Add(() => "Save preset " + (n + 1), () =>
                                                    {
                                                        ClosePanel();
                                                        Hold("Preset", n);
                                                    });
            }
            Add(() => "Reset filters", () =>
                                       {
                                           Array.Clear(d.Gain, 0, 12);
                                           d.HighPass = d.Loud = d.Bass = false;
                                           d.Name = "Flat";
                                           d.Revision++;
                                       });
            break;
        case "Sound":
            Add(() => "Bass " + On(d.Bass), () => Do("Bass"));
            Add(() => "Loudness " + On(d.Loud), () => Do("Loud"));
            Add(() => "HPF 80 Hz " + On(d.HighPass), () => Do("HighPass"));
            Add(() => "Stage " + (d.Width == 0   ? "Mono"
                                  : d.Width == 1 ? "Stereo"
                                                 : "Wide"),
                () => Do("Stage"));
            Add(() => "Surround " + On(d.Surround), () => d.Surround = !d.Surround);
            Tune(() => "Balance " + Math.Round(d.Balance * 100), v => d.Balance = PanStep(d.Balance, v));
            if (IsLocal && Local.Rear)
                Tune(() => "Fader " + Math.Round(d.Fader * 100), v => d.Fader = PanStep(d.Fader, v));
            PageLink("Equalizer");
            break;
        case "Calibration":
            for (int i = 0; i < (IsLocal && Local.Rear ? 4 : 2); i++)
            {
                int n = i;
                string label = new[] { "Left", "Right", "Rear L", "Rear R" }[i];
                Tune(() => label + " " + d.Trim[n] + " dB",
                     v => d.Trim[n] = Math.Max(-12, Math.Min(6, d.Trim[n] + v)));
                Tune(() => label + " " + d.Delay[n] + " ms",
                     v => d.Delay[n] = Math.Max(0, Math.Min(30, d.Delay[n] + v)));
            }
            Add(() => "Reset speakers", () =>
                                        {
                                            Array.Clear(d.Trim, 0, 4);
                                            Array.Clear(d.Delay, 0, 4);
                                            d.Balance = d.Fader = 0;
                                        });
            break;
        case "Visualizers":ShowOptions();break;
        case "Display":
            PageLink("Visualizers");
            Add(()=>"Synced lyrics",()=>ShowScreen(13));
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                Add(() => panel.ModeName(n), () =>
                                             {
                                                 ClosePanel();
                                                 ShowMode=0;Display = n;
                                                 Note(panel.ModeName(n));
                                             });
            }
            Command("Band density", "Band");
            break;
        case "Input":
        case "Output":
        case "System EQ":
            bool route = page == "System EQ", input = page == "Input";
            if (route)
            {
                Add(() => Loop.Routing ? "Stop routing" : "Select input", () =>
                                                                          {
                                                                              if (Loop.Routing)
                                                                              {
                                                                                  Loop.Disconnect();
                                                                                  ClosePanel();
                                                                                  Note("EQ OFF");
                                                                              }
                                                                              else
                                                                                  Browse("Input");
                                                                          });
                Add(() => "Windows mixer", () => WindowsSettings("apps-volume"));
            }
            else
                Add(() => "Windows default", () =>
                                             {
                                                 SelectDevice("", !input, input);
                                                 if (input)
                                                     Browse("System EQ");
                                                 else
                                                     ClosePanel();
                                             });
            try
            {
                using (var en = new MMDeviceEnumerator())
                {
                    foreach (var ep in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                        using (ep)
                        {
                            string id = ep.ID, label = ep.FriendlyName;
                            if (route && id == Loop.DeviceID)
                                continue;
                            Add(() => (route ? "To " : "") + label, () =>
                                                                    {
                                                                        ClosePanel();
                                                                        if (route)
                                                                            StartRoute(Loop.DeviceID, id);
                                                                        else
                                                                        {
                                                                            SelectDevice(id, !input, input);
                                                                            if (input)
                                                                                Browse("System EQ");
                                                                        }
                                                                    });
                        }
                }
            }
            catch
            {
                Add(() => "Retry devices", () => Browse(page));
            }
            Add(() => "Pair Bluetooth", () => WindowsSettings("bluetooth"));
            break;
        case "Signal":
            Add(() => IsLocal ? Local.Format : Loop.Channels + " ch / Windows", () => Browse("Source"));
            Add(() => "In " + (IsLocal ? "Local" : Loop.DeviceName), () => Browse("Input"));
            Add(() => "Out " + (IsLocal        ? Local.OutputLabel
                                : Loop.Routing ? Loop.TargetName
                                               : Loop.DeviceName),
                () => Browse(IsLocal ? "Output" : "System EQ"));
            Add(() => IsLocal        ? "Local DSP"
                      : Loop.Routing ? "Routed DSP"
                                     : "Monitor only",
                () => Browse("Equalizer"));
            break;
        case "Settings":
            Add(()=>"Online lyrics "+On(Online),ToggleLookup);
            Tune(()=>"Lyrics offset "+(LyricShift*100)+" ms",dlt=>LyricShift=Math.Max(-100,Math.Min(100,LyricShift+dlt)));
            Add(()=>"Menu "+Themes[Theme],()=>Theme=(Theme+1)%3);
            Add(()=>"Restore defaults…",RestoreDefaults);
            Add(()=> "Key sounds "+On(KeysOn),()=>KeysOn=!KeysOn);
            Add(()=> "Exit sound "+On(ExitOn),()=>ExitOn=!ExitOn);
            Tune(()=>"Crossfade "+(Local.Crossfade?Local.FadeSeconds+" s":"Off"),dlt=>Local.FadeSeconds=Math.Max(0,Math.Min(30,Local.FadeSeconds+dlt)));
            Add(()=>"Economy mode "+On(Economy),()=>Economy=!Economy);
            Add(()=>"Style "+Designs[MenuDesign],()=>MenuDesign=(MenuDesign+1)%Designs.Length);
            Add(()=>"Accent "+Inks[Tint],()=>Tint=(Tint+1)%Inks.Length);
            Add(()=> "Custom wallpaper",PickWallpaper);
            Add(()=> "Reset wallpaper",()=>panel.SetPaper(""));
            Add(()=> "Desktop widget "+On(Widget),ToggleWidget);
            Add(()=> "Title bar "+On(!HeaderHidden),ToggleBar);
            Add(() => "Start at login " + On(AutoStart), ToggleStart);
            Add(() => "Boot sound " + On(Chime), () =>
                                                 {
                                                     Chime = !Chime;
                                                     SavePreferences();
                                                     if (Chime && !Testing)
                                                         BootSound();
                                                 });
            Add(() => "Choose FFmpeg", () =>
                                       {
                                           var chooser = new Microsoft.Win32.OpenFileDialog {
                                               Title = "Select your FFmpeg executable",
                                               Filter = "FFmpeg|ffmpeg*.exe", CheckFileExists = true
                                           };
                                           if (chooser.ShowDialog(this) == true)
                                           {
                                               Local.DecoderPath = chooser.FileName;
                                               SavePreferences();
                                               ClosePanel();
                                               Note("DECODER SET");
                                           }
                                       });
            Add(() => "Always on top " + On(Topmost), () => Do("Pin"));
            foreach (int percent in new[] { 75, 100, 125, 150 })
            {
                int n = percent;
                Add(() => "Size " + n + "%", () => Preset(n));
            }
            PageLink("Help");
            break;
        case "Help":
            Add(() => "Email support", () =>
                                       {
                                           ClosePanel();
                                           Contact();
                                       });
            Add(() => "About Steriodeck", () =>
                                          {
                                              ClosePanel();
                                              AboutBox().ShowDialog();
                                          });
            break;
        }
        Add(() => page == "Receiver" ? "Close" : "Back", Back);
        panel.InvalidateVisual();
    }
    static string On(bool x)
    {
        return x ? "On" : "Off";
    }
    static float PanStep(float n, int v)
    {
        return Math.Max(-1, Math.Min(1, n + .05f * v));
    }
}

partial class PanelView
{
    internal string ModeName(int n)
    {
        if (s.Face == 6)
            return new[] { "Analog VU", "Peak hold", "Waveform" }[n];
        if (s.Face == 10 || s.Face == 15)
            return new[] { "Spectrum", "EQ curve", "Stereo levels" }[n];
        if (s.Face == 11)
            return new[] { "Artwork", "Spectrum", "Album art" }[n];
        if (s.Face == 12)
            return new[] { "Track", "Spectrum", "Waveform" }[n];
        if (s.Face == 13)
            return new[] { "Spectrum", "Waveform", "Stereo levels" }[n];
        if (s.Face == 14)
            return new[] { "Spectrum", "Waveform", "Wide bars" }[n];
        if (s.Face == 8)
            return new[] { "Title", "Artist", "Time" }[n];
        return new[] { "Main", "Alternate", "Detail" }[n];
    }
    void ConsoleDisplay()
    {
        Rect a = ScreenRect(s.Face);
        Hits.RemoveAll(hit => a.IntersectsWith(hit.R) && hit.Name != "Knob");
        int design=s.MenuDesign;
        led=s.MenuInk;
        double rounding=new[]{6,0,18,2,9}[design];
        Grad(a.X,a.Y,a.Width,a.Height,new[]{"253748","092520","382541","333C47","29251C"}[design],"0B1019",rounding);
        if(design==1)for(double row=a.Y;row<a.Bottom;row+=5)Box(a.X,row,a.Width,1,"24000000");
        if(design==3)Box(a.X,a.Y,a.Width*.015,a.Height,led);
        if(design==4)Box(a.X+2,a.Y+2,a.Width-4,a.Height-4,null,rounding,led);
        double x = a.X, y = a.Y, w = a.Width, h = a.Height;
        string status = s.IsLocal ? "LOCAL" : s.Loop.Routing ? "EQ LIVE" : "MONITOR";
        var item = s.Options[s.CursorRow];
        double u = Math.Min(w / 170, h / 45);
        Pixels(s.Page + " / " + status, x + w * .04, y + h * .08, u, 24);
        Pixels((s.Editing ? "SET " : "") + item.Text(), x + w * .04, y + h * .35, u * 1.44, 18);
        double step = w / 4;
        for (int i = 0; i < 4; i++)
        {
            double left = x + i * step;
            Box(left + 3, y + h * .69, step - 6, h * .28, i == 2 ? led : "121F2B", rounding);
            Text(new[] { "BACK", "-", "OK", "+" }[i], left, y + h * .69, Math.Min(h * .21, w * .055),
                 i == 2 ? "101520" : led, step, true);
            Bind("Panel", left, y + h * .65, step, h * .35, i);
        }
        Box(x, y + h * .625, w * (s.CursorRow + 1) / s.Options.Count, 2, led);
        Bind("Panel", x, y, w, h * .64, 2);
    }
    bool PanelAction(Hit hit)
    {
        if (!s.Browsing)
            return false;
        switch (hit.Name)
        {
        case "Panel":
            switch ((int)hit.Arg)
            {
            case 0:
                s.Back();
                break;
            case 1:
                s.Step(-1);
                break;
            case 2:
                s.Accept();
                break;
            case 3:
                s.Step(1);
                break;
            }
            break;
        case "Knob":
        case "Play":
            s.Accept();
            break;
        case "Prev":
        case "Down":
            s.Step(-1);
            break;
        case "Next":
        case "Up":
            s.Step(1);
            break;
        case "Display":
        case "Source":
            s.Back();
            break;
        case "Menu":
            s.ClosePanel();
            break;
        default:
            s.ClosePanel();
            return false;
        }
        return true;
    }
}
