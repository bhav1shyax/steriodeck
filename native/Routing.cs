using System;
using System.Collections.Generic;
using System.Windows.Controls;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

partial class Loopback
{
    sealed class Monitor : IDisposable
    {
        readonly MMDevice output;
        readonly WasapiOut sink;
        readonly BufferedWaveProvider fifo;
        public string Name { get; private set; }
        public bool Master(float? value, out float level, out bool muted)
        {
            return Local.MasterOn(output, value, out level, out muted);
        }
        public bool Failed
        {
            get {
                return sink.PlaybackState == PlaybackState.Stopped;
            }
        }
        public Monitor(MMDevice target, int rate, Curve dsp, Spectrum outputMeter = null)
        {
            output = target;
            try
            {
                Name = target.FriendlyName;
                fifo = new BufferedWaveProvider(WaveFormat.CreateIeeeFloatWaveFormat(
                    rate, 2)) { BufferDuration = TimeSpan.FromMilliseconds(160),
                                DiscardOnBufferOverflow = true, ReadFully = true };
                ISampleProvider signal =
                    new Processor(fifo.ToSampleProvider(), dsp, outputMeter ?? new Spectrum(), false, true);
                int hz = target.AudioClient.MixFormat.SampleRate;
                if (hz != rate)
                    signal = new WdlResamplingSampleProvider(signal, hz);
                sink = new WasapiOut(target, AudioClientShareMode.Shared, true, 35);
                sink.Init(signal.ToWaveProvider());
                sink.Play();
            }
            catch
            {
                Dispose();
                throw;
            }
        }
        byte[] data = new byte[0];
        public void Write(float[] samples, int count)
        {
            if (data.Length < count * 4)
                data = new byte[count * 4];
            Buffer.BlockCopy(samples, 0, data, 0, count * 4);
            if (fifo.BufferedDuration.TotalMilliseconds > 100)
                fifo.ClearBuffer();
            fifo.AddSamples(data, 0, count * 4);
        }
        public void Dispose()
        {
            if (sink != null)
                sink.Dispose();
            output.Dispose();
        }
    }
    public Spectrum Processed = new Spectrum();
    volatile Monitor monitor;
    public bool Routing
    {
        get {
            return monitor != null;
        }
    }
    public string TargetName
    {
        get {
            var m = monitor;
            return m == null ? "Off" : m.Name;
        }
    }
    public void Disconnect()
    {
        var m = monitor;
        monitor = null;
        if (m != null)
            m.Dispose();
    }
    public List<KeyValuePair<string, string>> Outputs()
    {
        var list = new List<KeyValuePair<string, string>>();
        using (var en = new MMDeviceEnumerator())
        {
            foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
            {
                using (d) if (device != null && d.ID != device.ID)
                    list.Add(new KeyValuePair<string, string>(d.ID, d.FriendlyName));
            }
        }
        return list;
    }
    public void Route(string id, Curve dsp)
    {
        Disconnect();
        if (device == null || stopped || device.ID == id)
            throw new InvalidOperationException("Select a different output");
        using (var en = new MMDeviceEnumerator())
        {
            var target = en.GetDevice(id);
            monitor = new Monitor(target, capture.WaveFormat.SampleRate, dsp, Processed);
        }
    }
}
