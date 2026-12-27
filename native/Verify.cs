using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NAudio.Wave;
partial class PanelView
{
    internal bool TapIcon(string item)
    {
        var hit = Hits.FirstOrDefault(h => h.Name == "@" + item);
        if (hit == null || !hit.Enabled)
            return false;
        Fire(hit);
        InvalidateVisual();
        s.UpdateLayout();
        return true;
    }
    internal void TestFeedback()
    {
        if (!s.Testing)
            return;
        pressed = Hits.First(b => b.Name == "Knob");
        s.FocusIndex = Hits.FindIndex(b => b.Name == "Display");
        Verify.Shot(s, "HardwareFeedback");
        pressed = null;
        s.FocusIndex = -1;
    }
}
partial class Loopback
{
    internal async Task<bool> ProbeSilentOutput(string id)
    {
        if (device == null || id == device.ID)
            return false;
        using (var en = new NAudio.CoreAudioApi.MMDeviceEnumerator()) using (
            var probe = new Monitor(en.GetDevice(id), capture.WaveFormat.SampleRate, new Curve()))
        {
            var silence = new float[1920];
            for (int i = 0; i < 10; i++)
            {
                probe.Write(silence, silence.Length);
                await Task.Delay(20);
            }
            return !probe.Failed;
        }
    }
}
partial class Verify
{
    static StreamWriter log;
    static void Check(bool ok, string check)
    {
        log.WriteLine((ok ? "PASS " : "FAIL ") + check);
        log.Flush();
        if (!ok)
            throw new Exception(check);
    }
    static float[] Samples(Curve curve, bool rear)
    {
        var sine = new NAudio.Wave.SampleProviders.SignalGenerator(48000, 2) {
            Frequency = 60, Gain = .15, Type = NAudio.Wave.SampleProviders.SignalGeneratorType.Sin
        };
        var p = new Processor(sine, curve, new Spectrum(), rear);
        var a = new float[48000];
        p.Read(a, 0, a.Length);
        return a;
    }
    static double Power(float[] samples)
    {
        return samples.Sum(x => (double)x * x);
    }
    public static void Shot(Shell s, string name)
    {
        s.SizePanel();
        s.panel.InvalidateVisual();
        s.UpdateLayout();
        var frame = new RenderTargetBitmap(1864, s.HeightUnits, 96 * 1864 / s.Width, 96 * 1864 / s.Width,
                                           PixelFormats.Pbgra32);
        frame.Render(s.panel);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(frame));
        using (var file = File.Create(Path.Combine(Program.Root, name + ".png"))) encoder.Save(file);
    }
    public static async Task Run(Shell s)
    {
        using (log = new StreamWriter(Path.Combine(Program.Root, "checks.txt")))
        {
            log.AutoFlush = true;
            Check(s.WindowStyle == WindowStyle.None && s.AllowsTransparency &&
                      s.Background == Brushes.Transparent,
                  "Transparent native WPF shell");
            s.panel.Splash = true;
            Shot(s, "Boot");
            s.panel.Splash = false;
            s.ToggleWidget();
            Shot(s,"DesktopWidget");
            Check(s.HeaderHidden && s.Widget && !s.panel.Hits.Any(h=>h.Name=="Exit"),"Widget without title bar");
            s.ToggleWidget();
            var words=new Lyrics();
            words.Lines=Lyrics.Parse("[offset:+100]\n[00:01.00][00:04.50]First\n[00:02.00]Second");
            Check(words.At(.8)==-1 && words.At(.91)==0 && words.At(2.2)==1 && words.At(4.41)==2 && words.At(1)==0,"Timed lyrics, repeat timestamps, offset and rewind");
            var hitSong=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Lyrics.Result>("{\"trackName\":\"Track\",\"artistName\":\"Band\",\"duration\":200}");
            Check(Lyrics.MatchTrack(hitSong,"Track","Band",200)&&!Lyrics.MatchTrack(hitSong,"Track","Other",200)&&!Lyrics.MatchTrack(hitSong,"Track","Band",223),"Lyric recording match");
            hitSong.syncedLyrics="[00:00]v1:Test";
            Check(Lyrics.Parse(hitSong.syncedLyrics)[0].Words=="Test" && Lyrics.FindRecording(new[]{hitSong},"Track","",201)==hitSong && Lyrics.FindRecording(new[]{hitSong,hitSong},"Track","",200)==null,"Missing artist requires a unique timed recording");
            s.Local.FadeSeconds=0;
            Check(!s.Local.Crossfade && s.Local.FadeLength(90)==0,"Crossfade disabled");
            s.Local.FadeSeconds=17;
            Check(s.Local.FadeLength(100)==17 && s.Local.FadeLength(10)==4.5f,"Crossfade duration and short tracks");
            s.Local.FadeSeconds=10;
            s.Theme=2;
            var dark=s.BuildMenu();
            s.Theme=1;
            var light=s.BuildMenu();
            Check(SystemParameters.HighContrast||dark.Background.ToString()!=light.Background.ToString(),"Light and dark menu palettes");
            s.Theme=0;
            Check(s.BuildMenu().Items.Count>=16,"Native settings menu");
            Shot(s,"Quick");
            Check(s.panel.Hits.Any(h=>h.Name=="Next deck") && s.panel.Hits.Any(h=>h.Name=="Settings"),"Direct deck and settings keys");
            var about = s.AboutBox();
            about.Opacity = 0;
            about.Show();
            about.UpdateLayout();
            var photo = new RenderTargetBitmap(480, 346, 96, 96, PixelFormats.Pbgra32);
            photo.Render(about.Content as Visual);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(photo));
            using (var output = File.Create(Path.Combine(Program.Root, "About.png"))) png.Save(output);
            about.Close();
            Check(s.Local.Dsp.Gain.Length == 12, "10 bands plus preamp and sub");
            s.Browse("Output");
            Check(s.Options.Any(x => x.Text() == s.Loop.DeviceName), "Active device in receiver");
            s.ClosePanel();
            var devices = s.Loop.Outputs();
            log.WriteLine("Secondary outputs " + devices.Count);
            if (devices.Count > 0)
            {
                try
                {
                    var playing = await s.Loop.ProbeSilentOutput(devices[0].Key);
                    log.WriteLine("Isolated secondary output silent playback " + playing);
                }
                catch (Exception e)
                {
                    log.WriteLine("Secondary output probe " + e.Message);
                }
            }
            Rect desktop = new Rect(-1920, 0, 1920, 1040);
            foreach (int edge in new[] { 1, 2, 4, 8, 5, 6, 9, 10 })
            {
                for (int i = -800; i <= 800; i += 8)
                {
                    var r = Shell.ScaleRect(new Rect(-1500, 300, 700, 350), desktop, edge,
                                            new Vector(i, i * .74), .5);
                    if (!desktop.Contains(r) || r.Width < 360 || Math.Abs(r.Width * .5 - r.Height) > .001)
                        throw new Exception("Resize bounds");
                }
            }
            Check(true, "8 resize directions, 1608 drags on a negative-coordinate desktop");
            s.Preset(75);
            await Task.Delay(60);
            s.Store();
            double saved = s.Width, px = s.Left, py = s.Top;
            s.Preset(100);
            s.Preset(75);
            s.Left += 12;
            s.Top += 14;
            s.Width += 10;
            s.Recall();
            log.WriteLine("Expected " + px + " " + py + " " + saved + " restored " + s.Left + " " + s.Top +
                          " " + s.Width);
            Check(Math.Abs(saved - s.Width) < 1 && Math.Abs(px - s.Left) < 1 && Math.Abs(py - s.Top) < 1,
                  "Position and size restored");
            s.Preset(100);
            var meter = new Spectrum();
            for (int i = 0; i < 48000; i++)
                meter.Feed((float)(.25 * Math.Sin(2 * Math.PI * 1000 * i / 48000)), 48000);
            meter.Step();
            int peak = Array.IndexOf(meter.Bars, meter.Bars.Max());
            Check(peak >= 20 && peak <= 23 && meter.Frames > 40,
                  "1 kHz signal peaks in logarithmic band " + peak);
            var d = new Curve();
            double flat = Power(Samples(d, false));
            d.Apply(3);
            Check(Power(Samples(d, false)) > flat * 2, "Bass preset boosts 60 Hz");
            d.Apply(0);
            d.Gain[10] = -6;
            Check(Power(Samples(d, false)) < flat * .28, "Preamp");
            d.Apply(0);
            d.Gain[11] = 8;
            Check(Power(Samples(d, false)) > flat * 1.5, "Sub level");
            d.Apply(0);
            d.Gain[11] = -8;
            Check(Power(Samples(d, false)) < flat * .5, "Sub attenuation");
            var live = new Curve();
            var osc = new NAudio.Wave.SampleProviders.SignalGenerator(48000, 2) {
                Frequency = 1000, Gain = .1, Type = NAudio.Wave.SampleProviders.SignalGeneratorType.Sin
            };
            var pipeline = new Processor(osc, live, new Spectrum(), false, true);
            var frame = new float[4800];
            pipeline.Read(frame, 0, frame.Length);
            double before = Power(frame);
            live.Gain[5] = 6;
            live.Revision++;
            pipeline.Read(frame, 0, frame.Length);
            Check(Power(frame) > before * 3, "Live routed stereo EQ update");
            d.Apply(0);
            d.HighPass = true;
            Check(Power(Samples(d, false)) < flat * .5, "Twin Pulse high-pass response");
            d.HighPass = false;
            d.Apply(0);
            d.Loud = true;
            Check(Power(Samples(d, false)) > flat * 1.2, "Loudness gain");
            d.Loud = false;
            d.Bass = true;
            Check(Power(Samples(d, false)) > flat * 2, "Bass switch");
            d.Balance = 1;
            Check(Power(Samples(d, false).Where((x, i) => i % 2 == 0).ToArray()) == 0, "Hard right balance");
            d.Fader = 1;
            var quad = Samples(d, true);
            Check(Power(quad.Where((x, i) => i % 4 < 2).ToArray()) == 0 && Power(quad) > 0,
                  "Four-channel rear fade");
            d.Mute = true;
            Check(Power(Samples(d, false)) == 0, "Mute");
            var dir = Path.Combine(Program.Root, "test-music");
            Directory.CreateDirectory(Path.Combine(dir, "Disc 2"));
            var wav = Path.Combine(dir, "Test.wav");
            using (var file = new WaveFileWriter(wav, new WaveFormat(48000, 16, 2)))
            {
                for (int i = 0; i < 96000; i++)
                {
                    float x = (float)(.001 * Math.Sin(2 * Math.PI * 440 * i / 48000));
                    file.WriteSample(x);
                    file.WriteSample(x);
                }
            }
            File.Copy(wav, Path.Combine(dir, "Disc 2", "Test 2.wav"), true);
            var paths = Local.Scan(dir);
            Check(paths.Count == 2, "Recursive folder queue");
            log.WriteLine("WASAPI " + s.Loop.DeviceName + " " + s.Loop.Error);
            var task = s.Media.Poll();
            if (await Task.WhenAny(task, Task.Delay(5000)) == task)
                log.WriteLine("SMTC " + (s.Media.Error != ""  ? s.Media.Error
                                         : s.Now.Source == "" ? "manager ready, no session"
                                                              : "session available"));
            else
                log.WriteLine("SMTC timeout");
            try
            {
                s.Local.Files = paths;
                s.Local.Dsp.Volume = .08f;
                s.Local.Load(0, true);
                await Task.Delay(480);
                s.Local.Update();
                log.WriteLine("Playback seconds " + s.Local.Current.Time + " DSP frames " +
                              s.Local.Meter.Frames + " loopback frames " + s.Loop.Meter.Frames);
                s.Local.Follow(s.Loop.DeviceID);
                Check(s.Local.Endpoint != null && s.Local.Current.Playing,
                      "Local output attached and playing");
                s.Local.Load(1,true);
                await Task.Delay(300);
                s.Local.Update();
                Check(s.Local.Current.Playing && s.Local.Overlapping,"Crossfade retains outgoing track");
                s.Local.Pause();
                await Task.Delay(270);
                s.Local.Update();
                Check(!s.Local.Current.Playing && !s.Local.Overlapping,"Pause ends overlap");
                s.Local.Seek(.5);
                s.Local.Update();
                Check(s.Local.Current.Time > .9, "Local seek");
            }
            catch (Exception ex)
            {
                log.WriteLine("Playback test exception " + ex);
            }
            s.Local.Dispose();
            s.Local.Current = new Track();
            await CheckAudio(s, paths);
            CheckReceiver(s);
            if (s.Media.Current.Source == "" && s.Media.Error == "")
            {
                try
                {
                    await MediaTest(s, wav);
                }
                catch (Exception ex)
                {
                    log.WriteLine("SMTC fixture " + ex.Message);
                }
            }
            s.Media.Current = new Track();
            s.Local.Files = new System.Collections.Generic.List<string>();
            s.FFT.Step();
            Shot(s, "WindowsMix");
            Check(PanelView.SourceLabel("com.github.th-ch.youtube-music") == "YOUTUBE MUSIC" &&
                      PanelView.SourceLabel("com.example.unknown") == "SYSTEM AUDIO",
                  "Friendly media names");
            s.ReadMaster(false);
            log.WriteLine("Windows master read available " + s.CanVolume);
            float fake = .50f;
   s.TestMaster=delegate(float? v,out float level,out bool muted)
   {
       if (v.HasValue)
           fake = v.Value;
       level = fake;
       muted = false;
       return true;
   };
   s.FinishAs(6);
   s.SizePanel();
   await Task.Delay(80);
   s.Media.Current = new Track { Source = "com.github.th-ch.youtube-music", Artist = "Steriodeck",
                                 Title = "Signal Test", Playing = true };
   s.MessageUntil = DateTime.MinValue;
   Shot(s, "MusicSource");
   s.Adjust(.03);
   Check(s.ShowingVolume && s.Message == "VOL 53", "Windows volume feedback");
   Shot(s, "MasterVolume");
   s.IsLocal = true;
   s.Adjust(-.02);
   Check(s.ShowingVolume && s.Message == "VOL 51", "Local master feedback");
   s.IsLocal = false;
   s.Media.Current = new Track();
   s.TestMaster = null;
   s.ReadMaster(false);
   s.MessageUntil = DateTime.MinValue;
   Check(s.FocusVisualStyle == null && s.panel.FocusVisualStyle == null &&
             !System.Windows.Input.Stylus.GetIsTapFeedbackEnabled(s.panel) &&
             !System.Windows.Input.Stylus.GetIsTouchFeedbackEnabled(s.panel),
         "No WPF focus adorners or touch highlights");
   s.panel.TestFeedback();
   await Task.Delay(130);
   s.Local.Files = paths;
   s.Folder = "Local diagnostics";
   s.Local.Current = new Track { Title = "Signal Test",
                                 Artist = "Steriodeck",
                                 Album = "Local diagnostics",
                                 CanPlay = true,
                                 CanNext = true,
                                 CanPrev = true,
                                 CanSeek = true,
                                 Time = 22,
                                 Duration = 90,
                                 Playing = true };
   s.IsLocal = true;
   for (int i = 0; i < 48000; i++)
   {
       double t = i / 48000.0;
       float v = 0;
       for (int j = 0; j < 16; j++)
           v += (float)(.02 * Math.Sin(2 * Math.PI * 55 * Math.Pow(1.4, j) * t) / (1 + j * .15));
       s.Local.Meter.Stereo(v, v * .62f, 48000);
   }
   s.FFT.Step();
   var sample = new CroppedBitmap(Program.Bitmap(Program.Asset("ref2")), new Int32Rect(1956, 450, 369, 369));
   var enc = new PngBitmapEncoder();
   enc.Frames.Add(BitmapFrame.Create(sample));
   using (var m = new MemoryStream())
   {
       enc.Save(m);
       s.Now.Art = m.ToArray();
   }
   s.Now.Title = "Blinding Lights";
   s.Now.Artist = "The Weeknd";
   s.Now.Album = "After Hours";
   string[] states = { "Classic",          "Red",         "Ocean",     "MotorClosed", "Triple",
                       "CarPlay",          "AndroidAuto", "CD",        "Motor",       "MotorCarPlay",
                       "MotorAndroidAuto", "MDA",         "TwinPulse", "Rack",        "Studio",
                       "Touring",          "Amber",       "Prism",     "Night", "StudioBBE","Pacific","Aurum","Crystal","Monza","Cobalt","Ember","Reference","Cassette" };
   int[] faces = { 6, 3, 5, 7, 4, 2, 1, 0, 7, 4, 7, 8, 9, 6, 10, 11, 12, 13, 14, 15,16,17,18,19,20,21,22,23 };
   for (int i = 0; i < states.Length; i++)
   {
       s.FinishAs(faces[i]);
       s.MessageUntil = DateTime.MinValue;
       s.Flip = i >= 8 && i <= 10 ? 1 : 0;
       s.FlipOpen = s.Flip == 1;
       if (s.Skin == 1)
           s.Scene = i == 9 ? 1 : i == 10 ? 2 : 0;
       s.Expanded = i == 13;
       s.SizePanel();
       await Task.Delay(65);
       Shot(s, states[i]);
       if(!s.Expanded && s.Flip==0){s.panel.ReceiverMap(s.Face);Shot(s,"face"+s.Face);}
       foreach (int zoom in new[] { 0, 75, 100, 125, 150 })
       {
           if (zoom == 0)
               s.Place(Shell.Fit(s.Area, new Rect(s.Left, s.Top, 360, 200), s.Ratio));
           else
               s.Preset(zoom);
           s.UpdateLayout();
           await Task.Delay(34);
           double scale =
               Math.Min(s.panel.ActualWidth / Shell.CanvasWidth, s.panel.ActualHeight / s.HeightUnits);
           if (Math.Abs(s.Height - s.Width * s.Ratio) > 1 || Math.Abs(s.panel.ActualWidth - s.Width) > 2)
               throw new Exception("Window scale " + states[i] + " " + zoom);
           foreach (var hit in s.panel.Hits)
           {
               var mouse = new Point((hit.R.X + hit.R.Width / 2 + 32) * scale,
                                     (hit.R.Y + hit.R.Height / 2 + 78) * scale);
               if (s.panel.Hits.Last(z => z.R.Contains(s.panel.Units(mouse))) != hit)
                   throw new Exception("Scaled input " + hit.Name);
           }
       }
       s.Preset(100);
       s.UpdateLayout();
       var hits = s.panel.Hits;
       Check(hits.Any(b=>b.Name=="Play / pause" && b.Enabled),states[i]+" universal play key");
       Check(hits.All(b => b.R.Left >= 0 && b.R.Top >= -78 && b.R.Right <= 1800 &&
                           b.R.Bottom <= s.HeightUnits - 118) &&
                 hits.Any(b => b.Name == "Play") && hits.Any(b => b.Name == "Next") &&
                 hits.Any(b => b.Name == "Prev"),
             states[i] + " bounds and transport " + hits.Count + " zones");
       foreach (var b in hits)
       {
           Point center = new Point(b.R.X + b.R.Width * .5, b.R.Y + b.R.Height * .5);
           if (hits.Last(z => z.R.Contains(center)) != b)
               throw new Exception("Blocked " + b.Name + " by " + hits.Last(z => z.R.Contains(center)).Name);
           for (int width = 360; width <= 2560; width++)
           {
               double scale = width / Shell.CanvasWidth;
               Point point =
                   new Point(Math.Round((center.X + 32) * scale), Math.Round((center.Y + 78) * scale));
               if (PanelView.Grip(point, width, s.HeightUnits * scale, 78 * scale, scale) != 0 ||
                   !b.R.Contains(new Point(point.X / scale - 32, point.Y / scale - 78)))
                   throw new Exception("Scale conflict " + width + " " + b.Name);
           }
       }
   }
   s.IsLocal = false;
   s.Media.Current = new Track();
   for (int id = 10; id < Shell.Models.Length; id++)
   {
       s.FinishAs(id);
       Shot(s, "Idle" + id);
       s.ShowMode=2;
       s.panel.InvalidateVisual();s.UpdateLayout();
       Check(s.panel.Hits.Any(z=>z.Name=="Return to deck"),"Integrated meter "+id);
       s.ShowMode=0;
       if (id == 11)
       {
           foreach(int scene in new[]{1,2})
           {
               s.Scene = scene;
               Shot(s, scene == 1 ? "TourApple" : "TourAndroid");
               Check(s.panel.Hits.Any(hit => hit.Name.StartsWith("@")), "Touring dashboard controls " + scene);
           }
           s.Scene = 0;
       }
       s.Browse("Receiver");
       Shot(s, "Menu" + id);
       s.ClosePanel();
   }
   s.IsLocal = true;
   foreach (int mode in new[] { 1, 2 })
   {
       s.Expanded = false;
       s.FinishAs(mode);
       s.SizePanel();
       s.MessageUntil = DateTime.MinValue;
       if(mode==2){
           s.panel.Navigate("Music");
           for(int n=1;n<=13;n++){
               s.Words.Lines=Lyrics.Parse("[00:10.00]A signal in the night\n[00:21.00]We follow the sound\n[00:24.00]All the way home");
               for(int i=0;i<40;i++)s.FFT.Bars[i]=(float)(.3+.23*Math.Sin(i*.44)+.12*Math.Cos(i*1.37));
               s.ShowMode=n;Shot(s,"Mode"+n);
               Check(s.panel.Hits.Any(h=>h.Name=="Return to deck") && (n==13||s.panel.Hits.Any(h=>h.Name=="Play")),"Display mode "+n);
           }
           s.ShowMode=0;
       }
       string prefix = mode == 2 ? "Apple" : "Android";
       foreach (string page in new[] { "Apps", "More", "Maps", "Phone", "Clock", "Calendar", "Weather",
                                       "Messages", "Alerts", "Settings", "Sources", "Podcasts", "Audiobooks",
                                       "Assistant", "Spotify", "Music", "Dashboard" })
       {
           if (mode == 1 && page == "More")
               continue;
           s.panel.Navigate(page);
           s.panel.InvalidateVisual();
           s.UpdateLayout();
           if(page=="Apps"&&mode==2)Check(s.panel.Hits.Any(h=>h.Name=="@Browser"),"CarPlay browser launcher");
           if (page == "Phone")
           {
               s.panel.Navigate("Key 4");
               s.panel.Navigate("Key 2");
           }
           if (page == "Apps" || page == "Settings" || page == "Music" || page == "Maps" || page == "Phone" ||
               page == "Calendar")
               Shot(s, prefix + page);
           if (s.panel.Hits.Any(hit => hit.R.Left < 0 || hit.R.Top < -78 || hit.R.Right > 1800 ||
                                       hit.R.Bottom > s.HeightUnits - 118))
               throw new Exception(prefix + " " + page + " bounds");
           if (!s.panel.Hits.Any(hit => hit.Name == "@Apps" || hit.Name == "@Dashboard"))
               throw new Exception("No way home " + page);
       }
       Check(s.panel.Page == "Dashboard", prefix + " screens and navigation");
       Check(s.panel.TapIcon("Apps") && s.panel.TapIcon("Settings") && s.panel.TapIcon("Aurora") &&
                 s.panel.TapIcon("Light") && s.panel.TapIcon("Dashboard"),
             prefix + " app launcher, wallpaper and light mode");
       Check(s.panel.TapIcon("Maps") && s.panel.TapIcon("Destination") && s.panel.TapIcon("Zoom in") &&
                 s.panel.TapIcon("Dashboard"),
             prefix + " map controls");
       Check(s.panel.TapIcon("Music") && s.panel.TapIcon("Dashboard"), prefix + " live player");
       Check(s.panel.TapIcon("Alerts") && s.panel.TapIcon("Messages") && s.panel.TapIcon("Reply On my way"),
             prefix + " notifications and simulated reply");
   }
   s.FinishAs(6);
   s.Expanded = true;
   s.SizePanel();
   s.Hold("Source", 0);
   Check(s.Standby, "Standby");
   s.Hold("Source", 0);
   Check(!s.Standby && s.Expanded, "Wake restores rack");
   s.Local.Dsp.Gain[9] = 5;
   s.Hold("Preset", 5);
   s.Local.Dsp.Apply(0);
   s.LoadBank();
   s.Do("Preset", 5);
   Check(s.Local.Dsp.Gain[9] == 5, "Custom preset recall");
   s.Do("Preset", 2);
   Check(s.Local.Dsp.Name == "Pop" && s.Message == "EQ Pop" && !s.ShowingVolume, "Preset click and feedback");
   s.Do("Band");
   Check(!s.FineBands && s.Message == "BAND LOW", "Band switch and feedback");
   s.Do("Rack");
   Check(!s.Expanded, "Collapsible rack");
   s.FlipOpen = true;
   s.Change(1);
   s.Do("Open");
   Check(!s.FlipOpen, "Motor close command");
   s.Do("Open");
   s.Do("Tilt");
   Check(s.FlipOpen && s.TargetTilt == 1, "Motor open and tilt commands");
   s.Change(2);
   s.Do("View", 1);
   Check(s.Scene == 1 && s.Local.Files.Count == 2 && s.Now.Time == 22,
         "Dashboard change preserves queue and time");
        if(File.Exists(Path.Combine(Program.Root,"movie-test.mp4"))){
            s.FinishAs(2);s.UpdateLayout();
            s.movie=new ScreenWindow(s,false);
            s.ShowMedia(false);
            s.movie.PlayFile(Path.Combine(Program.Root,"movie-test.mp4"));
            for(int i=0;i<100&&!s.movie.VideoReady;i++)await Task.Delay(80);
            Check(s.movie.VideoReady,"Video stream opened");
            s.movie.Close();s.movie=null;
#if !LEGACY
            s.ShowMedia(true);
            for(int i=0;i<150 && s.web!=null && !s.web.BrowserReady;i++)await Task.Delay(80);
            Check(s.web!=null&&s.web.BrowserReady,"Chromium runtime loaded");
            s.FinishAs(23);s.SyncMedia();
            Check(!s.web.IsVisible,"Browser retained off dashboard");
            s.web.Close();
#endif
        }
        }
        s.Close();
    }
#if LEGACY
    static Task MediaTest(Shell s,string file){return Task.FromResult(true);}
#else
    static async Task MediaTest(Shell s, string file)
    {
        using (var player = new Windows.Media.Playback.MediaPlayer())
        {
            player.Volume = 0;
            player.IsLoopingEnabled = true;
            var item = new Windows.Media.Playback.MediaPlaybackItem(
                Windows.Media.Core.MediaSource.CreateFromStorageFile(
                    await Windows.Storage.StorageFile.GetFileFromPathAsync(file)));
            var data = item.GetDisplayProperties();
            data.Type = Windows.Media.MediaPlaybackType.Music;
            data.MusicProperties.Title = "Steriodeck fixture";
            data.MusicProperties.Artist = "Diagnostic";
            item.ApplyDisplayProperties(data);
            player.Source = item;
            player.Play();
            try
            {
                for (int i = 0; i < 6; i++)
                {
                    await Task.Delay(350);
                    await s.Media.Poll();
                    if (s.Now.Title != "Steriodeck fixture" || s.Now.Artist != "Diagnostic")
                        continue;
                    log.WriteLine("SMTC test metadata received, playing " + s.Now.Playing + " length " +
                                  s.Now.Duration);
                    if (s.Now.Playing && s.Now.CanPlay)
                    {
                        bool sent = await s.Media.Send("Play", 0);
                        await Task.Delay(400);
                        await s.Media.Poll();
                        log.WriteLine("SMTC pause accepted " + sent + " paused " + (!s.Now.Playing));
                    }
                    return;
                }
                log.WriteLine("SMTC test session unavailable");
            }
            finally
            {
                player.Pause();
                player.Source = null;
            }
        }
    }
#endif
}
