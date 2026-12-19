using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
partial class Shell
{
    public bool Standby;
    bool restoreRack;
    readonly Stopwatch clock = Stopwatch.StartNew();
    double lastFrame, travel;
    public double Delta()
    {
        double now = clock.Elapsed.TotalSeconds, d = Math.Min(.06, now - lastFrame);
        lastFrame = now;
        return d;
    }
    void Animate(double dt)
    {
        if (Skin == 1 && !panel.Resizing && Flip != (FlipOpen ? 1 : 0))
        {
            double bottom = Top + Height;
            if (Flip == 0 || Flip == 1)
                travel = Flip;
            travel = Clamp(travel + dt * (FlipOpen ? 1 : -1) / .78);
            Flip = travel * travel * (3 - 2 * travel);
            SizePanel();
            Top = Math.Max(Area.Top, bottom - Height);
        }
        Tilt += (TargetTilt - Tilt) * (1 - Math.Exp(-dt * 10));
        DiscMove = Math.Max(0, DiscMove - dt / 1.08);
    }
    string Bank(int index)
    {
        return Path.Combine(Path.GetDirectoryName(Settings), "eq-" + index + ".txt");
    }
    internal void LoadBank()
    {
        for (int i = 0; i < 6; i++)
        {
            try
            {
                if (!File.Exists(Bank(i)))
                    continue;
                var values =
                    File.ReadAllText(Bank(i))
                        .Split(',')
                        .Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture))
                        .ToArray();
                if (values.Length == 12 && values.All(x => Math.Abs(x) <= 12))
                    Local.Dsp.Saved[i] = values;
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (FormatException)
            {
            }
            catch (OverflowException)
            {
            }
        }
    }
    internal void Hold(string key, int number)
    {
        if (key == "Source")
        {
            Standby = !Standby;
            if (Standby)
            {
                ClosePanel();
                restoreRack = Expanded;
                if (IsLocal)
                    Local.Pause();
                Loop.Disconnect();
                Expanded = false;
            }
            else
                Expanded = restoreRack;
            SizePanel();
            Note(Standby ? "STANDBY" : "POWER ON");
            return;
        }
        if (key != "Preset" || number < 0 || number >= 6)
            return;
        try
        {
            var copy = (float[])Local.Dsp.Gain.Clone();
            Directory.CreateDirectory(Path.GetDirectoryName(Settings));
            File.WriteAllText(
                Bank(number),
                String.Join(",",
                            copy.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            Local.Dsp.Saved[number] = copy;
            Local.Dsp.Name = Local.Dsp.Label(number);
            Note("SAVED " + (number + 1));
        }
        catch (Exception)
        {
            Note("SAVE FAILED");
        }
    }
}
partial class PanelView
{
    readonly Stopwatch hold = new Stopwatch(), wheel = new Stopwatch();
    bool consumed;
    int lastStep;
    public void CheckHold()
    {
        if (s.Browsing || pressed == null || consumed || moved || !IsMouseCaptured ||
            hold.ElapsedMilliseconds < 650)
            return;
        if (pressed.Name == "Source" || pressed.Name == "Preset")
        {
            consumed = true;
            s.Hold(pressed.Name, (int)pressed.Arg);
        }
    }
    void Detent(int delta)
    {
        if (s.Standby || Splash)
            return;
        int sign = Math.Sign(delta);
        double rate = wheel.IsRunning && sign == lastStep && wheel.ElapsedMilliseconds < 90 ? .04 : .02;
        lastStep = sign;
        wheel.Restart();
        s.Adjust(rate * sign);
    }
    Rect ScreenRect(int id)
    {
        if (id >= 10)
            return CustomScreen(id);
        Rect[] panes = { R(617, 207, 1036, 284), R(1010, 300, 1469, 588), R(1051, 343, 1333, 520),
                         R(1678, 422, 575, 145), R(1360, 395, 953, 222),  R(1805, 370, 536, 187),
                         R(1416, 645, 882, 216), R(914, 286, 857, 357),   R(1457, 356, 855, 194),
                         R(1381, 449, 735, 141) };
        Rect a = panes[id];
        double k = 1800 / crops[id].Width;
        double x = (a.X - crops[id].X) * k, y = (a.Y - crops[id].Y) * k + s.TopUnits - PhotoHeight(id);
        return R(x, y, a.Width * k, a.Height * k);
    }
    void SleepGlass(int id)
    {
        var a = ScreenRect(id);
        double x = a.X, y = a.Y, k = 1;
        Box(0, 0, 1800, s.TopUnits, "92000000", 32);
        Box(x, y, a.Width * k, a.Height * k, "040709", 8);
        Pixels("STANDBY", x + a.Width * k * .5 - 126, y + a.Height * k * .5 - 21, 6, 7);
        Hits.Clear();
        Bind("Wake", 0, 0, 1800, s.TopUnits);
    }
}
