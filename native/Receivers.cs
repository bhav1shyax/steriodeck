using System;
using System.Windows;
using System.Windows.Media;

partial class PanelView
{
    void MiniDisc()
    {
        led = "EFF6FF";
        dim = "232040";
        Box(1935, 310, 272, 35, "111316", 6);
        Text("MD HEAD UNIT   •   44W × 4", 1940, 313, 22, "B9BEC0", 260, true);
        Glass(1455, 357, 858, 193, "16132A");
        Readout(s.Display == 0 ? Title : s.Display == 1 ? Artist : Times, 1609, 375, 6.65, 17);
        Line(1595, 430, 2294, 430, "FFD45A", 3);
        Pixels("MD", 1480, 384, 3.6, 2);
        Pixels(s.IsLocal ? (s.Local.Index + 1).ToString("00") : "IN", 1541, 382, 3.6, 2);
        for (int j = 0; j < 30; j++)
        {
            double t = j / 29.0;
            double x = 1487 + t * 255, y = 497 - 54 * t * (2 - t);
            string color = j < 8 ? "4CAEFF" : j < 20 ? "70F8A2" : "F6D94F";
            for (int r = 0; r < 4; r++)
                Line(x + r * 3, y + r * 5, x + r * 3 + 6, y + r * 5 - 2,
                     t < Math.Sqrt(s.FFT.Left) ? color : "243246", 3);
        }
        led = "9DEBFF";
        Pixels(s.Muted ? "MUTE" : "VOL " + s.Percent, 1580, 481, 3.25, 8);
        if (Visualizing || s.Display == 2)
            Trace(1772, 442, 496, 60);
        else
            for (int i = 0; i < 19; i++)
            {
                int bin = i * 40 / 19;
                for (int r = 0; r < 9; r++)
                {
                    double x = 1770 + i * 27 + (9 - i) * r * .36, y = 504 - r * 7.6;
                    string tone = r < 2 ? "37BEFF" : r < 5 ? "F2FFF8" : r < 8 ? "47ED95" : "FFDF48";
                    bool peak = s.FFT.Peaks[bin] > .02 && r == (int)(s.FFT.Peaks[bin] * 8);
                    Box(x, y, 23 - r * .3, 5.3,
                        peak                      ? "FFFCB2"
                        : s.FFT.Bars[bin] * 9 > r ? tone
                        : r < 5                   ? "152B43"
                                                  : "0F3029",
                        1);
                }
            }
        Progress(1484, 519, 805);
        Pixels(Artist + " / " + SourceName() + " / " + Times, 1490, 530, 2.1, 62);
        Control("Source", 1160, 405, 132, 80);
        Control("Band", 1157, 332, 118, 39);
        Control("Display", 1158, 509, 120, 48);
        Control("Curve", 1316, 404, 70, 80);
        Control("Rack", 1322, 364, 58, 31);
        Control("Loud", 1323, 497, 57, 34);
        Control("Disc", 2386, 275, 85, 37);
        Control("Next", 2394, 336, 72, 75);
        Control("Play", 2393, 419, 76, 52);
        Control("Prev", 2391, 478, 79, 76);
        Control("Down", 1227, 569, 150, 47);
        Control("Up", 1382, 569, 154, 47);
        Text("−", 1282, 570, 30, "222326");
        Text("+", 1440, 570, 30, "222326");
        Control("Mute", 1578, 602, 56, 37);
        Control("Display", 1641, 592, 68, 45);
        for (int i = 0; i < 6; i++)
            Control("Preset", 1729 + 192 * (i / 2) + 86 * (i % 2), 596, 85, 43, i);
        Control("Prev", 2303, 596, 66, 43);
        Control("Next", 2380, 596, 68, 43);
        if (s.DiscMove > 0)
            Box(1530, 278, 815 * Math.Sin(Math.PI * s.DiscMove), 5, "9FE7FF", 2);
    }
    void TwinPulse()
    {
        led = "71FFA4";
        dim = "12392F";
        Glass(1381, 449, 736, 144, "102219");
        for (int i = 0; i < 56; i++)
        {
            double a = Math.PI * 2 * i / 56, amp = s.FFT.Bars[Math.Abs(i - 28) * 39 / 28];
            double u = Math.Sin(a), v = Math.Cos(a);
            Line(2037 + 37 * u, 520 + 37 * v, 2037 + (42 + 16 * amp) * u, 520 + (42 + 16 * amp) * v,
                 i % 14 == 0 ? "D3FFF4" : "45EE90", 2);
            if (i % 14 > 1)
                Dot(2037 + 29 * u, 520 + 29 * v, 1.6, "83FFAC");
        }
        for (int j = 0; j < 17; j++)
        {
            double a = (j - 8) * .09;
            for (int r = 0; r < 3; r++)
            {
                double rad = 75 - r * 13;
                Line(1377 + rad * Math.Cos(a), 520 + rad * Math.Sin(a), 1377 + (rad - 10) * Math.Cos(a),
                     520 + (rad - 10) * Math.Sin(a), s.FFT.Bars[j * 2] * 3 > r ? "69F999" : "213F32", 4);
            }
        }
        Readout(Title, 1468, 465, 3.05, 27);
        Pixels(s.Display == 1 ? s.Now.Album : Artist, 1468, 504, 3.45, 24);
        if (Visualizing || s.Display == 2)
            Trace(1466, 543, 505, 25);
        else
            Pixels(s.Display == 1 ? Times + "  VOL " + s.Percent
                                  : "HPF " + (s.Local.Dsp.HighPass ? "ON" : "OFF") + "  " +
                                        (s.IsLocal ? "TRK " + (s.Local.Index + 1).ToString("00") : "LIVE") +
                                        "  EQ " + s.Local.Dsp.Name,
                   1468, 547, 2.95, 28);
        Progress(1464, 580, 524);
        Dial(1117, 518, 119);
        Control("Prev", 2287, 480, 65, 78);
        Control("Next", 2411, 480, 64, 78);
        Control("Play", 2353, 480, 57, 78);
        Control("Up", 2344, 434, 74, 44);
        Control("Down", 2344, 561, 74, 46);
        Control("Source", 2201, 572, 73, 52);
        Control("Display", 2200, 410, 73, 54);
        Control("Band", 1228, 410, 72, 55);
        Control("Mute", 1227, 570, 75, 55);
        Control("Rack", 1030, 345, 96, 42);
        Control("Disc", 2370, 342, 101, 47);
        Control("HighPass", 1090, 660, 107, 46);
        Control("Curve", 2303, 660, 101, 47);
        Control("Prev", 1245, 659, 165, 46);
        Control("Next", 2086, 659, 163, 46);
        for (int i = 0; i < 6; i++)
            Control("Preset", 1437 + i * 109, 660, 80, 48, i);
        Box(1373, 614, 180, 32, "111314", 5);
        Text("TWIN PULSE  •  DSP", 1381, 617, 19, "969C9B");
    }
}
