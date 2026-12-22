using System;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

partial class Local
{
    public string Requested = "", OutputLabel = "Windows default";
    public MMDevice Endpoint;
    double resumeAt;
    bool resume;
    public static bool MasterOn(MMDevice target, float? wanted, out float level, out bool muted)
    {
        level = 0;
        muted = false;
        try
        {
            var v = target.AudioEndpointVolume;
            if (wanted.HasValue)
                v.MasterVolumeLevelScalar = Math.Max(0f, Math.Min(1f, wanted.Value));
            level = v.MasterVolumeLevelScalar;
            muted = v.Mute;
            return true;
        }
        catch
        {
            return false;
        }
    }
    void OpenOutput()
    {
        using (var en = new MMDeviceEnumerator())
        {
            Endpoint = Requested == "" ? en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)
                                       : en.GetDevice(Requested);
            if (Endpoint.State != DeviceState.Active)
                throw new InvalidOperationException("Reconnect audio device");
            OutputLabel = Endpoint.FriendlyName;
            var fmt = Endpoint.AudioClient.MixFormat;
            Rear = fmt.Channels >= 4;
            ISampleProvider samples = new Processor(reader, Dsp, Meter, Rear);
            if (samples.WaveFormat.SampleRate != fmt.SampleRate)
                samples = new WdlResamplingSampleProvider(samples, fmt.SampleRate);
            player = new WasapiOut(Endpoint, AudioClientShareMode.Shared, true, 80);
            envelope=new Envelope(samples);
            player.Init(envelope.ToWaveProvider());
        }
    }
    void CloseOutput()
    {
        var old = player;
        player = null;
        if (old != null)
            try
            {
                old.Dispose();
            }
            catch
            {
            }
        if (Endpoint != null)
        {
            Endpoint.Dispose();
            Endpoint = null;
        }
    }
    public void Follow(string defaultId)
    {
        if (reader == null)
            return;
        string id = Requested == "" ? defaultId : Requested;
        if (Endpoint != null)
        {
            try
            {
                if (Endpoint.ID == id && Endpoint.State == DeviceState.Active)
                    return;
            }
            catch
            {
            }
            resume = Current.Playing || player.PlaybackState == PlaybackState.Playing;
            resumeAt = reader.CurrentTime.TotalSeconds;
            CloseOutput();
            Current.Playing = false;
        }
        try
        {
            reader.CurrentTime = TimeSpan.FromSeconds(resumeAt);
            OpenOutput();
            if (resume)
                StartFade();
            resume = false;
        }
        catch
        {
            CloseOutput();
            OutputLabel = "Reconnect audio device";
        }
    }
}
partial class Shell
{
    string DevicesPath
    {
        get {
            return Path.Combine(Path.GetDirectoryName(Settings), "devices.txt");
        }
    }
    void LoadDevices()
    {
        if (Testing)
            return;
        try
        {
            var data = File.ReadAllLines(DevicesPath);
            if (data.Length == 2)
            {
                Local.Requested = data[0];
                Loop.Requested = data[1];
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    void RefreshAudio()
    {
        Loop.Refresh();
        if (IsLocal)
        {
            string id = Loop.DeviceID;
            if (Loop.Requested != "")
            {
                try
                {
                    using (var en = new MMDeviceEnumerator()) using (
                        var d = en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia)) id = d.ID;
                }
                catch
                {
                    id = "";
                }
            }
            Local.Follow(id);
        }
    }
    void SelectDevice(string id, bool local, bool input)
    {
        if (input)
        {
            Loop.Disconnect();
            Loop.Requested = id;
        }
        if (local)
            Local.Requested = id;
        RefreshAudio();
        ReadMaster(false);
        try
        {
            if (!Testing)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(DevicesPath));
                File.WriteAllLines(DevicesPath, new[] { Local.Requested, Loop.Requested });
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        Note(id == "" ? "WINDOWS DEFAULT" : "DEVICE SET");
    }
    void WindowsSettings(string page)
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:" + page) { UseShellExecute = true });
        }
        catch
        {
            Note("OPEN WINDOWS SETTINGS");
        }
    }
    void StartRoute(string input, string output)
    {
        try
        {
            Source(false);
            Loop.Disconnect();
            Loop.Requested = input;
            RefreshAudio();
            Loop.Route(output, Local.Dsp);
            ReadMaster(false);
            Note("SYSTEM EQ ON");
        }
        catch
        {
            Note("ROUTE FAILED");
        }
    }
}
