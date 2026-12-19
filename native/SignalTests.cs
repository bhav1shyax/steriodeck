using System;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using NAudio.CoreAudioApi;

partial class Verify
{
    static async Task CheckAudio(Shell s, List<string> paths)
    {
        var d = s.Local.Dsp;
        d.Apply(0);
        s.IsLocal = true;
        try
        {
            s.Local.Files = paths;
            s.Local.Load(0, true);
            await Task.Delay(340);
            double before = s.Local.Meter.PeakSample;
            s.Browse("Equalizer");
            s.Step(4);
            s.Accept();
            s.Step(9);
            await Task.Delay(330);
            double after = s.Local.Meter.PeakSample;
            Check(before > 0 && after > before * 2,
                  "500 Hz receiver adjustment on playing WAV " + before + " to " + after);
            s.ClosePanel();
            d.Apply(0);
        }
        finally
        {
            s.Local.Dispose();
            s.IsLocal = false;
        }
        foreach (var target in s.Loop.Outputs())
        {
            var ratio = await s.Loop.MeasureRoute(target.Key);
            Check(ratio > 2, "Live secondary output EQ gain " + ratio + " " + target.Value);
            break;
        }
        var folder = Path.Combine(Program.Root, "fixtures");
        if (Directory.Exists(folder))
        {
            var entries = Local.Scan(folder);
            Check(entries.Count == 5, "Scan five audio fixtures");
            foreach (var file in entries)
            {
                using (var local = new Local())
                {
                    local.Files.Add(file);
                    local.Load(0, false);
                    await local.Pending;
                    Check(local.Current.Duration > 0, "Decode " + local.Format);
                }
            }
        }
    }
    static void CheckReceiver(Shell s)
    {
        foreach (string name in new[] { "Decks", "Music", "Source", "Equalizer", "Sound", "Calibration",
                                        "Display", "Input", "Output", "System EQ", "Signal", "Settings",
                                        "Help" })
        {
            s.Browse(name);
            s.Step(-1 - s.CursorRow);
            s.Accept();
            Check(s.Page == "Receiver", name + " returns to receiver");
        }
        s.ClosePanel();
        var d = new Curve();
        d.Trim[1] = -6;
        d.Delay[1] = 15;
        var result = Samples(d, false);
        double l = Power(result.Where((x, i) => i % 2 == 0).ToArray()),
               r = Power(result.Where((x, i) => i % 2 != 0).ToArray());
        Check(r / l > .20 && r / l < .27 && result.Take(1400).Where((x, i) => i % 2 == 1).All(x => x == 0),
              "Channel trim and delay");
    }
}
partial class Loopback
{
    public async Task<double> MeasureRoute(string id)
    {
        using (var en = new MMDeviceEnumerator())
        {
            var meter = new Spectrum();
            var curve = new Curve();
            using (var output = new Monitor(en.GetDevice(id), 48000, curve, meter))
            {
                var buffer = new float[1920];
                for (int i = 0; i < 960; i++)
                    buffer[2 * i] = buffer[2 * i + 1] = (float)(.0001 * Math.Sin(Math.PI * i / 24));
                double a = 0, b = 0;
                for (int i = 0; i < 42; i++)
                {
                    if (i == 18)
                    {
                        curve.Gain[5] = 9;
                        curve.Revision++;
                    }
                    output.Write(buffer, buffer.Length);
                    await Task.Delay(17);
                    if (i >= 8 && i < 18)
                        a = Math.Max(a, meter.PeakSample);
                    if (i >= 30)
                        b = Math.Max(b, meter.PeakSample);
                }
                return a == 0 || output.Failed ? 0 : b / a;
            }
        }
    }
}
