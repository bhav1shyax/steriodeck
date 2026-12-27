using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
[assembly:AssemblyTitle("Steriodeck")]
[assembly:AssemblyProduct("Steriodeck")]
[assembly:AssemblyVersion("0.11.0.0")]

static class Program
{
    public static byte[] Asset(string name)
    {
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        {
            if (s == null)
                return null;
            var data = new byte[s.Length];
            s.Read(data, 0, data.Length);
            return data;
        }
    }
    public static BitmapSource Bitmap(byte[] bytes,int maxWidth=0)
    {
        if (bytes == null)
            return null;
        try
        {
            var b = new BitmapImage();
            b.BeginInit();
            if(maxWidth>0)b.DecodePixelWidth=maxWidth;
            b.CacheOption = BitmapCacheOption.OnLoad;
            b.StreamSource = new MemoryStream(bytes);
            b.EndInit();
            b.Freeze();
            return b;
        }
        catch
        {
            return null;
        }
    }
    public static string Root = AppDomain.CurrentDomain.BaseDirectory;
    public static bool PlayExit,Reset;
    public static bool Portable=File.Exists(Path.Combine(Root,"portable.flag"));
    public static string Data=Portable?Path.Combine(Root,"Data"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Steriodeck");
    [STAThread]
    static int Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e)
        {
            var data = Asset(new AssemblyName(e.Name).Name + ".dll");
            return data == null ? null : Assembly.Load(data);
        };
        try
        {
            int result=Start(args);
            if(Reset)System.Diagnostics.Process.Start(Assembly.GetExecutingAssembly().Location);
            return result;
        }
        catch (Exception ex)
        {
            if (args.Length > 0)
                File.WriteAllText(Path.Combine(Root, "failure.txt"), ex.ToString());
            else
                MessageBox.Show(ex.ToString(), "Steriodeck");
            return 1;
        }
    }
    static int Start(string[] args)
    {
        bool test=args.Contains("--verify");
        bool first;
        using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,test?null:@"Local\Steriodeck.Activate",out first)){
        if(!test&&!first){signal.Set();return 0;}
        if(!test)RenderOptions.ProcessRenderMode=System.Windows.Interop.RenderMode.SoftwareOnly;
        var app = new Application();
        var shell = new Shell(args.Contains("--verify"));
        var wait=System.Threading.ThreadPool.RegisterWaitForSingleObject(signal,(o,t)=>shell.Dispatcher.BeginInvoke(new Action(shell.Restore)),null,-1,false);
        try{return app.Run(shell);}finally{
            wait.Unregister(null);
            if(Reset)shell.ResetFiles();
            else if(PlayExit)try{using(var wav=new MemoryStream(Asset("exit")))using(var audio=new System.Media.SoundPlayer(wav))audio.PlaySync();}catch(Exception){}
        }
        }
    }
}

partial class Shell : Window
{
    public readonly Local Local = new Local();
    public readonly Loopback Loop = new Loopback();
    public readonly Bridge Media = new Bridge();
    public bool IsLocal, Expanded, Testing;
    public int Skin, Display, Scene, Scroll, FocusIndex = -1;
    public bool FlipOpen = false, FineBands = true;
    public int Finish = 6, MotorFinish = 7;
    public double TargetTilt;
    public double Flip = 0, Tilt, DiscMove;
    public DateTime MessageUntil;
    public string Message = "", Folder = "", CurrentPath = "";
    public string[] Names = { "Classic VFD", "AX-7 Motor", "Horizon 12" };
    public Track Now
    {
        get {
            return IsLocal ? Local.Current : Media.Current;
        }
    }
    public Spectrum FFT
    {
        get {
            return IsLocal ? Local.Meter : Loop.Routing ? Loop.Processed : Loop.Meter;
        }
    }
    public float Level;
    public int Percent
    {
        get {
            return (int)Math.Round(Level * 100);
        }
    }
    public bool Muted
    {
        get {
            return masterMuted || (IsLocal ? Local.Dsp.Mute : appMute);
        }
    }
    public bool CanVolume, masterMuted;
    public bool CanMute
    {
        get {
            return IsLocal || hasAppVolume;
        }
    }
    readonly HashSet<string> stars = new HashSet<string>();
    string StarId
    {
        get {
            return Now.Title + " / " + Now.Artist;
        }
    }
    public bool Favorite
    {
        get {
            return stars.Contains(StarId);
        }
    }
    public int HeightUnits
    {
        get {
            return TopUnits + (Expanded ? 420 : 0) + (int)HeaderSpace + 40;
        }
    }
    public int Face
    {
        get {
            return Skin == 0 ? Finish : Skin == 1 ? MotorFinish : Scene == 2 ? 1 : 2;
        }
    }
    public int TopUnits
    {
        get {
            return PanelView.PhotoHeight(Face) + (Skin == 1 ? (int)(Flip * 470) : 0);
        }
    }
    public bool appMute, hasAppVolume;
    public PanelView panel;
    Forms.NotifyIcon tray;
    DispatcherTimer poll = new DispatcherTimer();
    bool busy, loading, closed;

    public Shell(bool testing)
    {
        Testing = testing;
        Title = "Steriodeck";
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        FocusVisualStyle = null;
        AllowDrop = false;
        Stylus.SetIsPressAndHoldEnabled(this, false);
        Stylus.SetIsFlicksEnabled(this, false);
        Stylus.SetIsTapFeedbackEnabled(this, false);
        Stylus.SetIsTouchFeedbackEnabled(this, false);
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = true;
        Icon = BitmapFrame.Create(new MemoryStream(Program.Asset("icon")));
        var area = SystemParameters.WorkArea;
        Width = area.Width * .55;
        panel = new PanelView(this);
        Content = panel;
        Left = area.Right - Width - area.Width * .05;
        Top = area.Top + area.Height * .115;
        SizePanel();
        SourceInitialized += delegate
        {
            if (!Testing)
                Recall();
        };
        Closing += EndSession;
        Closing += delegate
        {
            if (!Testing)
            {
                Store();
                try
                {
                    SavePreferences();
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        };
        if (testing)
        {
            Opacity = 0;
            ShowInTaskbar = false;
            ShowActivated = false;
        }
        Loaded += Start;
        Closed += delegate
        {
            closed = true;Words.Clear();
            CompositionTarget.Rendering -= Tick;
            poll.Stop();
            Local.Dispose();
            Loop.Dispose();
            if (tray != null)
            {
                tray.Visible = false;
                tray.Dispose();
            }
        };
        KeyDown += Keyboard;
        Deactivated += delegate { LowerWidget(); };
    }
    async void Start(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!Testing)
            {
                tray = new Forms.NotifyIcon { Icon = new System.Drawing.Icon(
                                                  new MemoryStream(Program.Asset("icon"))),
                                              Text = "Steriodeck", Visible = true };
                tray.DoubleClick += delegate
                {
                    Restore();
                };
                var list = new Forms.ContextMenuStrip();
                list.Items.Add("Show Steriodeck", null, delegate { Restore(); });
                list.Items.Add("Always on top", null, delegate { Do("Pin"); });
                list.Items.Add("Exit", null, delegate { Close(); });
                tray.ContextMenuStrip = list;
                CompositionTarget.Rendering += Tick;
                if (closed)
                    return;
            }

            await Dispatcher.Yield(DispatcherPriority.Background);
            Local.Notify = Note;
            RestorePreferences();
            LoadBank();
            LoadDevices();
            var restoring=RestoreSession();
            await panel.InitializeDisplay();
            await restoring;
            if (closed)
                return;
            RefreshAudio();
            ReadMaster(false);

            panel.Splash = false;
            panel.Transition();
            LowerWidget();
            if (!Testing && Chime)
                BootSound();
            if (Testing)
            {
                await Verify.Run(this);
                return;
            }
            panel.InvalidateVisual();
            poll.Interval = TimeSpan.FromMilliseconds(500);
            poll.Tick += Poll;
            poll.Start();
            Poll(null, null);
        }
        catch (Exception ex)
        {
            if (Testing)
            {
                File.WriteAllText(Path.Combine(Program.Root, "failure.txt"), ex.ToString());
                Application.Current.Shutdown(1);
            }
            else
                {panel.Splash=false;Note(ex.Message);}
        }
    }
    internal void Restore()
    {
        WindowState=WindowState.Normal;
        Show();
        Activate();
    }
    async void Poll(object sender, EventArgs args)
    {
        if (busy || closed)
            return;
        busy = true;
        try
        {
            RefreshAudio();
            ReadMaster(true);
            if (!IsLocal)
            {
                await Media.Poll();
                if (!closed)
                    hasAppVolume = Loop.AppMute(Media.Current.Source, false, out appMute);
            }
        }
        finally
        {
            busy = false;
        }
    }
    double lastRender = -1, lastIdle=-1;
    bool economy=true;
    internal bool Economy {
        get {return economy;}
        set {
            economy=value;
            if(!Testing)RenderOptions.ProcessRenderMode=value?System.Windows.Interop.RenderMode.SoftwareOnly:System.Windows.Interop.RenderMode.Default;
        }
    }
    void Tick(object sender, EventArgs args)
    {
        double time = ((RenderingEventArgs)args).RenderingTime.TotalSeconds;
        bool idle=!Now.Playing && FFT.Left<.001 && FFT.Right<.001 && !panel.IsMouseOver && !Browsing && !panel.Moving && !panel.Splash && !ShowingVolume;
        double interval=idle ? 1.0/10 : Economy && !panel.Moving ? 1.0/30 : 1.0/60;
        if (time + .001 < lastRender)
            return;
        lastRender = lastRender < 0 || time - lastRender > .1 ? time + interval : lastRender + interval;
        if (panel.Splash)
        {
            panel.InvalidateVisual();
            return;
        }
        try
        {
            if (IsLocal)
                Local.Update();
        }
        catch (Exception ex)
        {
            Note(ex.Message);
        }
        if (!IsVisible || WindowState==WindowState.Minimized)
            return;
        if(idle && time-lastIdle<.5 && !Local.Preparing && ShowMode==0 && MessageUntil<DateTime.Now &&
           !FlipOpen && !Expanded && Face==6 && Now.Title.Length<42 && Now.Artist.Length<40)return;
        lastIdle=time;
        SyncMedia();
        SyncWords();
        panel.FrameMotion();
        FFT.Step();
        Animate(Delta());
        panel.CheckHold();
        panel.InvalidateVisual();
    }
    public void SizePanel()
    {
        Place(Fit(Area, new Rect(Left, Top, Width, Width * Ratio), Ratio));
    }
    public void Change(int n)
    {
        ClosePanel();
        Standby = false;
        panel.DeckFade();
        Skin = n;
        FocusIndex = -1;
        if (n == 2 && Scene == 0)
            Scene = 1;
        SizePanel();
        if (Face < 10)
            Note(Models[Face]);
        else
            MessageUntil = DateTime.MinValue;
    }
    public void FinishAs(int id)
    {
        if (id == 11)
            Scene = 0;
        if (id == 1 || id == 2)
        {
            Scene = id == 1 ? 2 : 1;
            Change(2);
        }
        else if (id == 4 || id == 7)
        {
            MotorFinish = id;
            Change(1);
        }
        else
        {
            Finish = id;
            Change(0);
        }
    }
    public bool ShowingVolume;
    public void Note(string text)
    {
        ShowingVolume = false;
        Message = text;
        MessageUntil = DateTime.Now.AddSeconds(1.9);
        panel.InvalidateVisual();
    }
    public void Menu()
    {
        if (Standby)
        {
            Hold("Source", 0);
            return;
        }
        if (Browsing)
            ClosePanel();
        else
            Browse("Receiver");
    }
    void Keyboard(object sender, KeyEventArgs e)
    {
        if (panel.Splash)
            return;
        if(e.Key==Key.F8){FinishAs((Face+(System.Windows.Input.Keyboard.Modifiers==ModifierKeys.Shift?Models.Length-1:1))%Models.Length);return;}
        if(e.Key==Key.F9){ToggleBar();return;}
        if(e.Key==Key.F7){panel.Popup();return;}
        if(e.Key==Key.L||e.Key==Key.V||e.Key==Key.Escape&&ShowMode!=0&&!Browsing){if(!e.IsRepeat)ShowScreen(e.Key==Key.L?(ShowMode==13?0:13):e.Key==Key.V?(ShowMode%13+1)%13:0);e.Handled=true;return;}
        if (ConsoleKey(e.Key))
        {
            e.Handled = true;
            return;
        }
        if (Standby)
        {
            Hold("Source", 0);
            return;
        }
        if (e.Key == Key.Tab)
        {
            panel.NextFocus(System.Windows.Input.Keyboard.Modifiers == ModifierKeys.Shift ? -1 : 1);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Enter)
        {
            panel.ActivateFocus();
            return;
        }
        if (e.Key == Key.Space && !e.IsRepeat)
            Playback();
        if (e.Key == Key.Left)
            Do("Prev");
        if (e.Key == Key.Right)
            Do("Next");
        if (e.Key == Key.Up || e.Key == Key.Down)
            Adjust(e.Key == Key.Up ? .03 : -.03);
        if (e.Key == Key.M)
            Do("Mute");
        if (e.Key == Key.S)
            Do("Source");
        if (e.Key == Key.Escape)
            Do("Rack");
        if (e.Key == Key.Apps || e.Key == Key.F10)
            Menu();
        if (e.Key == Key.F1)
            Pick();
        if (e.Key >= Key.D1 && e.Key <= Key.D3 && (int)e.Key - (int)Key.D1 < Names.Length)
            Change((int)e.Key - (int)Key.D1);
    }
    public void Drag()
    {
        DragMove();
        var origin = PointToScreen(new Point(0, 0));
        var rect = Forms.Screen.FromPoint(new System.Drawing.Point((int)origin.X, (int)origin.Y)).WorkingArea;
        var scale = PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
        Point a = scale.Transform(new Point(rect.Left, rect.Top)),
              b = scale.Transform(new Point(rect.Right, rect.Bottom));
        if (Math.Abs(Left - a.X) < 22)
            Left = a.X;
        if (Math.Abs(Top - a.Y) < 22)
            Top = a.Y;
        if (Math.Abs(Left + Width - b.X) < 22)
            Left = b.X - Width;
        if (Math.Abs(Top + Height - b.Y) < 22)
            Top = b.Y - Height;
        SizePanel();
        Store();
    }
    public static double Clamp(double v)
    {
        return Math.Max(0, Math.Min(1, v));
    }
    void Pick()
    {
        Note("OPEN FOLDER");
        using (var dlg = new Forms.FolderBrowserDialog {
            Description = "Steriodeck • Select a music folder including subfolders",
            ShowNewFolderButton = false, SelectedPath = Folder
        })
        {
            if (dlg.ShowDialog() == Forms.DialogResult.OK)
                Import(dlg.SelectedPath);
            else
                Note("CANCELLED");
        }
    }
    public async void Import(string root)
    {
        if (loading)
            return;
        loading = true;
        try
        {
            Note("Scanning music folder");
            var files = await Task.Run(() => Local.Scan(root));
            if (closed)
                return;
            if (files.Count == 0)
            {
                Note("No compatible audio files in this folder");
                return;
            }
            Folder = root;
            Local.Files = files;
            Local.Rear = Loop.Channels >= 4;
            Scroll = 0;
            Loop.Disconnect();
            IsLocal = true;
            Local.Load(0, true);
            DiscMove = 1;
            Note(files.Count + " tracks loaded");
        }
        catch (Exception e)
        {
            Note(e.Message);
        }
        finally
        {
            loading = false;
        }
    }
    public void Source(bool local)
    {
        if (local && Local.Files.Count == 0)
        {
            Pick();
            return;
        }
        if (!local)
        {
            Local.Pause();
            Local.Current.Playing = false;
        }
        if (local)
            Loop.Disconnect();
        IsLocal = local;
        RefreshAudio();
        ReadMaster(false);
        Note(local ? "LOCAL USB" : "SYSTEM AUDIO");
    }
    public delegate bool MasterControl(float? requested, out float level, out bool muted);
    internal MasterControl TestMaster;
    bool Master(float? requested)
    {
        if (Testing && TestMaster != null)
            return TestMaster(requested, out Level, out masterMuted);
        if (IsLocal && Local.Requested != "" && Local.Endpoint == null)
        {
            Level = 0;
            masterMuted = false;
            return false;
        }
        if (IsLocal && Local.Endpoint != null)
            return global::Local.MasterOn(Local.Endpoint, requested, out Level, out masterMuted);
        return Loop.Master(requested, out Level, out masterMuted);
    }
    void ShowVolume()
    {
        Note((masterMuted ? "MUTED " : "VOL ") + Percent.ToString("00"));
        ShowingVolume = true;
    }
    public void ReadMaster(bool notify)
    {
        int before = Percent;
        bool muted = masterMuted, available = CanVolume;
        CanVolume = Master(null);
        if (notify && available && CanVolume && (before != Percent || muted != masterMuted))
            ShowVolume();
    }
    public void Adjust(double delta)
    {
        ReadMaster(false);
        if (!CanVolume)
        {
            Note("NO OUTPUT");
            return;
        }
        SetVolume((float)Clamp(Level + delta));
    }
    public void SetVolume(float v)
    {
        CanVolume = Master(v);
        if (CanVolume)
            ShowVolume();
        else
            Note("NO OUTPUT");
    }
    public async void Do(string cmd, double value = 0)
    {
        try
        {
            var curve = Local.Dsp;
            switch (cmd)
            {
            case "EjectTape": if(IsLocal&&Local.Disc)Do("Disc");else Do("Folder");break;
            case "PauseOnly":if(Now.Playing)Do("Play");else Note("PAUSED");break;
            case "Stop": if(IsLocal){Local.Pause();Local.Seek(0);}else if(Now.Playing)Do("Play"); Note("STOP");break;
            case "Wake":
                Hold("Source", 0);
                break;
            case "Equalizer":
                Browse("Equalizer");
                break;
            case "Music":
                Browse("Music");
                break;
            case "Menu":
                Note("DECK SELECT");
                Menu();
                break;
            case "Rack":
                ClosePanel();
                panel.Transition();
                Expanded = !Expanded;
                SizePanel();
                Note(Expanded ? "DSP RACK ON" : "DSP RACK OFF");
                break;
            case "Hide":
                WindowState=WindowState.Minimized;
                break;
            case "Exit":
                Close();
                break;
            case "Pin":
                Widget=false;Topmost = !Topmost;
                Note(Topmost ? "PIN ON" : "PIN OFF");
                break;
            case "Source":
                Source(!IsLocal);
                break;
            case "Folder":
                Pick();
                break;
            case "Disc":
                if (!Local.Disc)
                {
                    Pick();
                    break;
                }
                Local.EndTail();Local.Dispose();
                Local.Files.Clear();
                Local.Current = new Track();
                Folder = "";
                IsLocal = false;
                DiscMove = 1;
                Note("Disc ejected");
                break;
            case "Display":
                if(ShowMode!=0){ShowScreen(0);break;}
                panel.Transition();
                Display = (Display + 1) % 3;
                Note(panel.ModeName(Display));
                break;
            case "Mode":
                panel.Transition();
                Scene = (Scene + 1) % 3;
                SizePanel();
                Note(new[] { "RECEIVER", "CARPLAY", "ANDROID AUTO" }[Scene]);
                break;
            case "View":
                panel.Transition();
                Scene = (int)value;
                SizePanel();
                Note(new[] { "RECEIVER", "CARPLAY", "ANDROID AUTO" }[Scene]);
                break;
            case "Down":
                Adjust(-.04);
                break;
            case "Up":
                Adjust(.04);
                break;
            case "Swap":
                if (Skin == 1)
                    Do("View", Scene == 1 ? 2 : 1);
                else
                    FinishAs(Face == 1 ? 2 : 1);
                break;
            case "Info":
                Note(Now.Playing ? "Playing  •  " + (Now.Title.StartsWith("com.github.",
                                                                          StringComparison.OrdinalIgnoreCase)
                                                         ? PanelView.SourceLabel(Now.Title)
                                                         : Now.Title)
                                 : "No active playback");
                break;
            case "Status":
                Note("Simulated phone indicators and weather");
                break;
            case "Star":
                if (Now.Title == "")
                {
                    Note("No track to favorite");
                    break;
                }
                if (Favorite)
                    stars.Remove(StarId);
                else
                    stars.Add(StarId);
                Note(Favorite ? "Session favorite saved" : "Favorite removed");
                break;
            case "Shuffle":
            case "Repeat":
                if (IsLocal)
                {
                    if (cmd == "Shuffle")
                        Local.Shuffle = !Local.Shuffle;
                    else
                        Local.Repeat = !Local.Repeat;
                }
                else if (!await Media.Send(cmd, 0))
                {
                    Note("UNAVAILABLE");
                    break;
                }
                bool enabled = cmd == "Shuffle" ? (IsLocal ? Local.Shuffle : !Now.Shuffle)
                                                : (IsLocal ? Local.Repeat : !Now.Repeat);
                Note(cmd + (enabled ? " ON" : " OFF"));
                break;
            case "Open":
                FlipOpen = !FlipOpen;
                Note(FlipOpen ? "OPEN" : "CLOSE");
                break;
            case "Tilt":
                if (FlipOpen)
                {
                    TargetTilt = (TargetTilt + 1) % 3;
                    Note("TILT " + (int)(TargetTilt * 8) + " DEG");
                }
                else
                    Note("OPEN FIRST");
                break;
            case "Band":
                FineBands = !FineBands;
                Display = 0;
                Note(FineBands ? "BAND HIGH" : "BAND LOW");
                break;
            case "Mute":
                if (IsLocal)
                    curve.Mute = !curve.Mute;
                else
                    hasAppVolume = Loop.AppMute(Now.Source, true, out appMute);
                Note(!CanMute ? "UNAVAILABLE" : (IsLocal ? curve.Mute : appMute) ? "MUTE ON" : "MUTE OFF");
                break;
            case "HighPass":
                curve.HighPass = !curve.HighPass;
                curve.Revision++;
                Note(curve.HighPass ? "HPF 80 HZ" : "HPF OFF");
                break;
            case "Bass":
                curve.Bass = !curve.Bass;
                curve.Revision++;
                break;
            case "Loud":
                curve.Loud = !curve.Loud;
                curve.Revision++;
                break;
            case "Stage":
                curve.Width = curve.Width == 1 ? 1.5f : curve.Width == 1.5f ? 0 : 1;
                break;
            case "Curve":
                curve.Apply((Array.FindIndex(Curve.Names,
                                             n => curve.Label(Array.IndexOf(Curve.Names, n)) == curve.Name) +
                             1) %
                            6);
                break;
            case "Preset":
                curve.Apply((int)value);
                break;
            case "Select":
                Loop.Disconnect();
                IsLocal = true;
                Local.Load((int)value, true);
                Note("TRACK " + (Local.Index + 1));
                break;
            case "AlbumPrev":
            case "AlbumNext":
                if (!IsLocal || Local.Files.Count == 0)
                {
                    Pick();
                    break;
                }
                var dirs = Local.Files.Select(Path.GetDirectoryName).Distinct().ToArray();
                int pos = Array.IndexOf(dirs, Path.GetDirectoryName(Local.Files[Local.Index]));
                string dir = dirs[(pos + (cmd == "AlbumNext" ? 1 : -1) + dirs.Length) % dirs.Length];
                Local.Load(Local.Files.FindIndex(p => Path.GetDirectoryName(p) == dir), true);
                Note("FOLDER " + (Array.IndexOf(dirs, dir) + 1));
                break;
            case "Next":
            case "Prev":
            case "Play":
            case "Seek":
                string action =
                    cmd == "Play" ? (Now.Playing ? "PAUSE" : "PLAY")
                    : cmd == "Seek"
                        ? "SEEK " + TimeSpan.FromSeconds(Clamp(value) * Now.Duration).ToString(@"mm\:ss")
                    : cmd == "Prev" ? "PREVIOUS"
                                    : "NEXT";
                Note(action);
                if (IsLocal)
                {
                    if (cmd == "Play")
                        Local.Toggle();
                    else if (cmd == "Seek")
                        Local.Seek(Clamp(value));
                    else
                        Local.Load(cmd == "Next" ? Local.NextIndex() : Local.Index - 1, true);
                    Scroll = Math.Max(0, Local.Index - 2);
                }
                else if (!await Media.Send(cmd, Clamp(value)) && Message == action)
                    Note("UNAVAILABLE");
                break;
            }
            string prefix = IsLocal || Loop.Routing ? "" : "ROUTE EQ / ";
            if (cmd == "Bass")
                Note(prefix + (curve.Bass ? "BASS ON" : "BASS OFF"));
            if (cmd == "Loud")
                Note(prefix + (curve.Loud ? "LOUD ON" : "LOUD OFF"));
            if (cmd == "Stage")
                Note(prefix + (curve.Width == 0 ? "MONO" : curve.Width == 1 ? "STEREO" : "WIDE"));
            if (cmd == "Preset" || cmd == "Curve")
                Note(prefix + "EQ " + curve.Name);
        }
        catch (Exception e)
        {
            Note(e.Message);
        }
    }
}

