using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using NAudio.Dsp;
using NAudio.Wave;
using NAudio.CoreAudioApi;

class Spectrum
{
    const int N = 2048;
    Complex[] fft = new Complex[N];
    float[] samples = new float[N], window = new float[N];
    int count;
    public int Frames;
    public long Ticks;
    readonly object gate = new object();
    float[] levels = new float[40];
    public readonly float[] Bars = new float[40], Peaks = new float[40];
    public readonly float[] Trace = new float[200];
    float[] latest = new float[200];
    public float Left, Right;
    public float PeakSample
    {
        get {
            lock (gate) return measuredPeak;
        }
    }
    float measuredPeak;
    float lPeak, rPeak;
    public void Stereo(float l, float r, int rate)
    {
        lPeak = Math.Max(lPeak, Math.Abs(l));
        rPeak = Math.Max(rPeak, Math.Abs(r));
        Feed((l + r) * .5f, rate);
    }
    float[] holds = new float[40], fall = new float[40], gravity = new float[40];
    readonly Stopwatch frameTime = Stopwatch.StartNew();
    float rawL, rawR, velocityL, velocityR;
    static float Damped(float value, float target, ref float speed, float dt)
    {
        float omega = target > value ? 29 : 15;
        float offset = value - target, v = speed + omega * offset, e = (float)Math.Exp(-omega * dt);
        speed = (speed - omega * v * dt) * e;
        return Math.Max(0, Math.Min(1, target + (offset + v * dt) * e));
    }
    public Spectrum()
    {
        for (int i = 0; i < N; i++)
            window[i] = (float)(.5 - .5 * Math.Cos(2 * Math.PI * i / (N - 1)));
    }
    public void Feed(float sample, int rate)
    {
        samples[count++] = sample;
        if (count < N)
            return;
        for (int i = 0; i < N; i++)
        {
            fft[i].X = samples[i] * window[i];
            fft[i].Y = 0;
        }
        FastFourierTransform.FFT(true, 11, fft);
        lock (gate)
        {
            measuredPeak = Math.Max(lPeak, rPeak);
            for (int j = 0; j < 40; j++)
            {
                int lo = Math.Max(1, (int)(30 * Math.Pow(640, j / 40.0) * N / rate));
                int hi = Math.Max(lo + 1, (int)(30 * Math.Pow(640, (j + 1) / 40.0) * N / rate));
                double power = 0;
                for (int k = lo; k < Math.Min(N / 2, hi); k++)
                    power = Math.Max(power, fft[k].X * fft[k].X + fft[k].Y * fft[k].Y);
                levels[j] = (float)Math.Min(1, Math.Max(0, (10 * Math.Log10(power + 1e-12) + 78) / 66));
            }
            for (int j = 0; j < latest.Length; j++)
                latest[j] = samples[j * 4];
            rawL = Math.Max(rawL, lPeak);
            rawR = Math.Max(rawR, rPeak);
            lPeak = rPeak = 0;
            Frames++;
            Ticks = DateTime.UtcNow.Ticks;
        }
        Array.Copy(samples, N / 2, samples, 0, N / 2);
        count = N / 2;
    }
    public void Step()
    {
        lock (gate)
        {
            float dt = (float)Math.Min(.12, Math.Max(.001, frameTime.Elapsed.TotalSeconds));
            frameTime.Restart();
            bool silent = DateTime.UtcNow.Ticks - Ticks > 1600000;
            Left = Damped(Left, silent ? 0 : rawL, ref velocityL, dt);
            Right = Damped(Right, silent ? 0 : rawR, ref velocityR, dt);
            rawL = rawR = 0;
            if (silent)
            {
                Array.Clear(Trace, 0, Trace.Length);
            }
            else
                Array.Copy(latest, Trace, Trace.Length);
            for (int j = 0; j < 40; j++)
            {
                float v = silent ? 0 : levels[j];
                if (v >= Bars[j])
                {
                    fall[j] = 0;
                    Bars[j] = v;
                }
                else
                {
                    fall[j] += dt * 6;
                    Bars[j] = Math.Max(v, Bars[j] - fall[j] * dt);
                }
                if (Bars[j] >= Peaks[j])
                {
                    Peaks[j] = Bars[j];
                    holds[j] = .42f;
                    gravity[j] = 0;
                }
                else if ((holds[j] -= dt) <= 0)
                {
                    gravity[j] += dt * 3;
                    Peaks[j] = Math.Max(Bars[j], Peaks[j] - gravity[j] * dt);
                }
            }
        }
    }
}

partial class Loopback : IDisposable
{
    public Spectrum Meter = new Spectrum();
    public string DeviceName = "", Error = "";
    MMDevice device;
    WasapiLoopbackCapture capture;
    volatile bool stopped;
    public int Channels
    {
        get {
            return device == null ? 0 : device.AudioClient.MixFormat.Channels;
        }
    }
    public void Refresh()
    {
        try
        {
            if (monitor != null && monitor.Failed)
                Disconnect();
            using (var enumerator = new MMDeviceEnumerator())
            {
                var endpoint = Requested == ""
                                   ? enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)
                                   : enumerator.GetDevice(Requested);
                if (endpoint.State != DeviceState.Active)
                {
                    endpoint.Dispose();
                    throw new InvalidOperationException("Output disconnected");
                }
                if (device != null && capture != null && !stopped && endpoint.ID == device.ID)
                {
                    endpoint.Dispose();
                    return;
                }
                Dispose();
                device = endpoint;
                DeviceName = device.FriendlyName;
                capture = new WasapiLoopbackCapture(device);
                var format = capture.WaveFormat;
                bool floating = format.Encoding == WaveFormatEncoding.IeeeFloat ||
                                (format is WaveFormatExtensible &&
                                 ((WaveFormatExtensible)format).SubFormat.ToString().StartsWith("00000003"));
                float[] block = new float[0];
                capture.DataAvailable += delegate(object sender, WaveInEventArgs e)
                {
                    if (sender != capture)
                        return;
                    var route = monitor;
                    int used = 0;
                    if (route != null && block.Length < e.BytesRecorded / format.BlockAlign * 2)
                        block = new float[e.BytesRecorded / format.BlockAlign * 2];
                    int step = format.BitsPerSample / 8;
                    for (int i = 0; i + format.BlockAlign <= e.BytesRecorded; i += format.BlockAlign)
                    {
                        float sum = 0, left = 0, right = 0;
                        for (int ch = 0; ch < format.Channels; ch++)
                        {
                            int k = i + ch * step;
                            var b = e.Buffer;
                            float value = floating    ? BitConverter.ToSingle(b, k)
                                          : step == 2 ? BitConverter.ToInt16(b, k) / 32768f
                                          : step == 3 ? ((b[k] << 8) | (b[k + 1] << 16) | (b[k + 2] << 24)) /
                                                            2147483648f
                                                      : BitConverter.ToInt32(b, k) / 2147483648f;
                            if (ch == 0)
                                left = value;
                            else if (ch == 1)
                                right = value;
                            else
                                sum += value;
                        }
                        float a = left + sum / format.Channels,
                              b2 = format.Channels == 1 ? left : right + sum / format.Channels;
                        Meter.Stereo(a, b2, format.SampleRate);
                        if (route != null)
                        {
                            block[used++] = a;
                            block[used++] = b2;
                        }
                    }
                    if (route != null && used > 0)
                        route.Write(block, used);
                };
                capture.RecordingStopped += delegate(object sender, StoppedEventArgs e)
                {
                    if (sender == capture)
                        stopped = true;
                };
                stopped = false;
                capture.StartRecording();
                Error = "";
            }
        }
        catch (Exception ex)
        {
            Dispose();
            Error = ex.Message;
            stopped = true;
            DeviceName = "Output unavailable";
        }
    }
    public string Requested = "";
    public string DeviceID
    {
        get {
            return device == null ? "" : device.ID;
        }
    }
    public bool Master(float? requested, out float level, out bool muted)
    {
        level = 0;
        muted = false;
        if (monitor != null)
            return monitor.Master(requested, out level, out muted);
        if (device == null || stopped)
            return false;
        try
        {
            var endpoint = device.AudioEndpointVolume;
            if (requested.HasValue)
                endpoint.MasterVolumeLevelScalar = Math.Max(0f, Math.Min(1f, requested.Value));
            level = endpoint.MasterVolumeLevelScalar;
            muted = endpoint.Mute;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
    public bool AppMute(string source, bool toggle, out bool mute)
    {
        mute = false;
        if (device == null || String.IsNullOrWhiteSpace(source))
            return false;
        try
        {
            string id = source.ToLowerInvariant();
            var sessions = device.AudioSessionManager.Sessions;
            var targets = new List<SimpleAudioVolume>();
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                int pid = (int)s.GetProcessID;
                if (pid <= 0 || pid == Process.GetCurrentProcess().Id)
                    continue;
                try
                {
                    using (var process = Process.GetProcessById(pid))
                    {
                        string name = process.ProcessName.ToLowerInvariant();
                        bool same = id == name || id == name + ".exe" || id.Contains(name + ".exe") ||
                                    (id.Contains("chrome") && name == "chrome") ||
                                    (id.Contains("msedge") && name == "msedge") ||
                                    (id.Contains("microsoftedge") && name == "msedge") ||
                                    (id.Contains("firefox") && name == "firefox") ||
                                    (id.Contains("spotify") && name == "spotify") ||
                                    (id.Contains("applemusic") && name == "applemusic") ||
                                    (id == "com.github.th-ch.youtube-music" &&
                                     (name == "youtube music" || name == "youtube-music")) ||
                                    (id.Contains("zunemusic") && name == "microsoft.media.player") ||
                                    id.StartsWith(name + ".") ||
                                    (id.Contains("!") &&
                                     s.GetSessionIdentifier.IndexOf(id.Split('!')[0],
                                                                    StringComparison.OrdinalIgnoreCase) >= 0);
                        if (same && s.SimpleAudioVolume != null)
                            targets.Add(s.SimpleAudioVolume);
                    }
                }
                catch (Exception)
                {
                }
            }
            if (targets.Count == 0)
                return false;
            mute = targets[0].Mute;
            if (toggle)
            {
                mute = !mute;
                foreach (var v in targets)
                    v.Mute = mute;
            }
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
    public void Dispose()
    {
        Disconnect();
        var old = capture;
        capture = null;
        if (old != null)
        {
            old.StopRecording();
            old.Dispose();
        }
        if (device != null)
        {
            device.Dispose();
            device = null;
        }
    }
}

class Curve
{
    public static readonly int[] Hz = { 32, 63, 125, 250, 500, 1000, 2000, 4000, 8000, 16000 };
    public static readonly string[] Labels = { "32", "63", "125", "250", "500", "1k",
                                               "2k", "4k", "8k",  "16k", "PRE", "SUB" };
    public static readonly string[] Names = { "Flat", "Rock", "Pop", "Bass", "Club", "Voice" };
    public static readonly int[][] Presets = { new int[12],
                                               new[] { 4, 4, 2, 0, -2, -1, 1, 3, 4, 3, 0, 0 },
                                               new[] { -1, 0, 1, 2, 3, 4, 3, 1, 0, -1, 0, 0 },
                                               new[] { 6, 7, 5, 2, 0, 0, 0, 0, 0, 0, 0, 0 },
                                               new[] { 5, 5, 3, 0, -1, -2, 1, 2, 3, 5, 0, 0 },
                                               new[] { -5, -4, -2, -1, 1, 4, 4, 2, 0, -1, 0, 0 } };
    public float[] Gain = new float[12];
    public float[][] Saved = new float [6][];
    public string Label(int i)
    {
        return Saved[i] == null ? Names[i] : "USER " + (i + 1);
    }
    public float Balance, Fader, Width = 1, Volume = .55f;
    public bool Surround;
    public int[] Delay = new int[4], Trim = new int[4];
    public bool Bass, Loud, Mute, HighPass;
    public string Name = "Flat";
    public volatile int Revision;
    public void Apply(int i)
    {
        for (int j = 0; j < 12; j++)
            Gain[j] = Saved[i] == null ? Presets[i][j] : Saved[i][j];
        Name = Label(i);
        Revision++;
    }
}
class Processor : ISampleProvider
{
    ISampleProvider input;
    public WaveFormat WaveFormat { get; private set; }
    Curve state;
    Spectrum meter;
    BiQuadFilter[,] eq = new BiQuadFilter[2, 12];
    readonly bool monitor;
    float preamp = 1, sub;
    int revision = -1, head;
    float[,] history;
    float[] trims = new float[4];
    int[] lag = new int[4];
    float Output(int ch, float sample)
    {
        history[ch, head] = sample;
        return Limit(history[ch, (head + history.GetLength(1) - lag[ch]) % history.GetLength(1)] * trims[ch]);
    }
    float[] temp = new float[0];
    public Processor(ISampleProvider src, Curve curve, Spectrum fft, bool rear, bool monitoring = false)
    {
        monitor = monitoring;
        history = new float[4, src.WaveFormat.SampleRate / 30 + 2];
        input = src;
        state = curve;
        meter = fft;
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(src.WaveFormat.SampleRate, rear ? 4 : 2);
    }
    void Build()
    {
        revision = state.Revision;
        for (int c = 0; c < 2; c++)
            eq[c, 11] = BiQuadFilter.HighPassFilter(WaveFormat.SampleRate, 80, .707f);
        preamp = (float)Math.Pow(10, state.Gain[10] / 20);
        sub = state.Gain[11];
        for (int c = 0; c < 2; c++)
            eq[c, 10] = BiQuadFilter.LowShelf(WaveFormat.SampleRate, 100, 1, sub);
        for (int i = 0; i < 10; i++)
        {
            float g = state.Gain[i] + (state.Bass && i < 2 ? 5 : 0) +
                      (state.Loud && (i < 2 || i >= 8) ? 4 * (1 - state.Volume) : 0);
            for (int c = 0; c < 2; c++)
                eq[c, i] = BiQuadFilter.PeakingEQ(
                    WaveFormat.SampleRate, Math.Min(Curve.Hz[i], WaveFormat.SampleRate * .43f), 1.1f, g);
        }
    }
    static float Limit(float x)
    {
        return Math.Max(-1, Math.Min(1, x));
    }
    public int Read(float[] buffer, int offset, int count)
    {
        if (revision != state.Revision)
            Build();
        int channels = input.WaveFormat.Channels, outChannels = WaveFormat.Channels;
        for (int c = 0; c < outChannels; c++)
        {
            trims[c] = (float)Math.Pow(10, state.Trim[c] / 20.0);
            lag[c] = WaveFormat.SampleRate * state.Delay[c] / 1000;
        }
        int need = count / outChannels * channels;
        if (temp.Length < need)
            temp = new float[need];
        int frames = input.Read(temp, 0, need) / channels;
        float volume = (monitor ? 1 : state.Mute ? 0 : state.Volume) * preamp;
        for (int f = 0; f < frames; f++)
        {
            float l = temp[f * channels], r = temp[f * channels + (channels > 1 ? 1 : 0)];
            if (channels > 2)
            {
                float center = temp[f * channels + 2] * .707f;
                l += center;
                r += center;
                for (int c = 3; c < channels; c++)
                {
                    float x = temp[f * channels + c] * .45f;
                    if (c == 3 || c % 2 == 0)
                        l += x;
                    if (c == 3 || c % 2 == 1)
                        r += x;
                }
                l *= .65f;
                r *= .65f;
            }
            for (int j = 0; j < 10; j++)
            {
                l = eq[0, j].Transform(l);
                r = eq[1, j].Transform(r);
            }
            if (state.HighPass && eq[0, 11] != null)
            {
                l = eq[0, 11].Transform(l);
                r = eq[1, 11].Transform(r);
            }
            if (sub != 0)
            {
                l = eq[0, 10].Transform(l);
                r = eq[1, 10].Transform(r);
            }
            float mid = (l + r) * .5f, side = (l - r) * state.Width * .5f;
            if (state.Surround && outChannels == 2)
                side *= 1.55f;
            l = Limit((mid + side) * volume * Math.Min(1, 1 - state.Balance));
            r = Limit((mid - side) * volume * Math.Min(1, 1 + state.Balance));
            float front = outChannels == 2 ? 1 : Math.Min(1, 1 - state.Fader);
            buffer[offset++] = Output(0, l * front);
            buffer[offset++] = Output(1, r * front);
            if (outChannels == 4)
            {
                float rear = Math.Min(1, 1 + state.Fader);
                buffer[offset++] = Output(2, (state.Surround ? (l - r) * .7f : l) * rear);
                buffer[offset++] = Output(3, (state.Surround ? (r - l) * .7f : r) * rear);
            }
            head = (head + 1) % history.GetLength(1);
            meter.Stereo(buffer[offset - outChannels], buffer[offset - outChannels + 1],
                         WaveFormat.SampleRate);
        }
        return frames * outChannels;
    }
}

partial class Local : IDisposable
{
    public List<string> Files = new List<string>();
    public int Index;
    public Track Current = new Track();
    public Curve Dsp = new Curve();
    public Spectrum Meter = new Spectrum();
    AudioFileReader reader;
    WasapiOut player;
    public bool Rear, Disc;
    public bool Repeat, Shuffle;
    readonly Random random = new Random();
    public int NextIndex()
    {
        return Shuffle && Files.Count > 1 ? Index + random.Next(1, Files.Count) : Index + 1;
    }
    public static List<string> Scan(string root)
    {
        var result = new List<string>();
        var dirs = new Stack<string>();
        dirs.Push(root);
        string[] types = { ".mp3", ".m4a",  ".aac",  ".wav", ".flac", ".aif", ".aiff",
                           ".wma", ".mp4",  ".opus", ".ogg", ".eac3", ".ec3", ".ac3", ".ac4",
                           ".mkv", ".webm", ".alac", ".mka", ".m4b",  ".w64" };
        while (dirs.Count > 0)
        {
            string path = dirs.Pop();
            try
            {
                foreach (string dir in Directory.GetDirectories(path))
                    if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) == 0)
                        dirs.Push(dir);
                foreach (string file in Directory.GetFiles(path))
                    if (types.Contains(Path.GetExtension(file).ToLowerInvariant()))
                        result.Add(file);
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (IOException)
            {
            }
        }
        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }
    public void Load(int index, bool run)
    {
        if (Files.Count == 0)
            return;
        if(run && Crossfade && !Preparing && Current.Playing && player!=null)Overlap();else EndTail();
        Dispose();
        Index = (index + Files.Count) % Files.Count;
        string path = Files[Index];
        Current = new Track { Title = Path.GetFileNameWithoutExtension(path), Source = "Local",
                              CanNext = true, CanPrev = true };
        try
        {
            using (var file = TagLib.File.Create(path))
            {
                var tag = file.Tag;
                Current.Title = String.IsNullOrWhiteSpace(tag.Title) ? Current.Title : tag.Title;
                Current.Artist = tag.JoinedPerformers ?? "";
                Current.Album = tag.Album ?? "";
                if (tag.Pictures.Length > 0)
                    Current.Art = tag.Pictures[0].Data.Data;
            }
        }
        catch (Exception)
        {
        }
        try
        {
            try
            {
                if(Path.GetExtension(path).Equals(".ac4",StringComparison.OrdinalIgnoreCase)|| (Path.GetExtension(path).Equals(".flac",StringComparison.OrdinalIgnoreCase)&&File.Exists(Path.Combine(Program.Root,"ffmpeg.exe")))){Pending=Prepare(path,run);return;}
                reader = new AudioFileReader(path);
            }
            catch
            {
                Pending = Prepare(path, run);
                return;
            }
            BeginTrack(run);
        }
        catch
        {
            EndTail();Dispose();
            throw;
        }
    }
    internal System.Threading.Tasks.Task Pending = System.Threading.Tasks.Task.FromResult(0);
    void BeginTrack(bool run)
    {
        try
        {
            Current.Duration = reader.TotalTime.TotalSeconds;
            OpenOutput();
            Current.CanPlay = Current.CanSeek = true;
            Disc = true;
            if (run) StartFade();else EndTail();
        }
        catch
        {
            Dispose();
            throw;
        }
    }
    public void Pause()
    {
        startWhenReady = false;
        resume = false;
        EndTail();
        FadePause();
        Current.Playing = false;
    }
    public void Toggle()
    {
        if (Preparing)
        {
            startWhenReady = !startWhenReady;
            return;
        }
        if (player == null)
            Load(Index, true);
        else if (!pausing && player.PlaybackState == PlaybackState.Playing)
            Pause();
        else
            StartFade();
    }
    public void Seek(double fraction)
    {
        if (reader != null){
            if(Overlapping){EndTail();envelope.To(1,.12f);}
            reader.CurrentTime = TimeSpan.FromSeconds(Current.Duration * fraction);
        }
    }
    public void Update()
    {
        if (reader == null || player == null)
            return;
        if (player.PlaybackState == PlaybackState.Stopped && Current.Playing)
        {
            if (reader.CurrentTime.TotalSeconds + 0.25 < Current.Duration)
            {
                resumeAt = reader.CurrentTime.TotalSeconds;
                resume = true;
                CloseOutput();
                Current.Playing = false;
                return;
            }
            Load(Repeat ? Index : NextIndex(), true);
            return;
        }
        Current.Time = reader.CurrentTime.TotalSeconds;
        Current.Playing = !pausing && player.PlaybackState == PlaybackState.Playing;
        if(Crossfade && Current.Playing && Current.Duration>1 && Current.Time>=Current.Duration-FadeLength(Current.Duration) && !Preparing && Files.Count>1 && !Repeat)Load(NextIndex(),true);
    }
    public void Dispose()
    {
        generation++;
        pausing=false;
        Preparing = false;
        resume = false;
        CloseOutput();
        if (reader != null)
        {
            reader.Dispose();
            reader = null;
        }
        ClearDecode();
        Current.Playing = false;
        Disc = false;
    }
}
