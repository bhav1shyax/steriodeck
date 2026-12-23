using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Globalization;
using Forms = System.Windows.Forms;

partial class Shell
{
    public const double CanvasWidth = 1864, Inset = 32, Header = 78;
    public double Ratio
    {
        get {
            return HeightUnits / CanvasWidth;
        }
    }
    public double ZoomBase
    {
        get {
            return Area.Width * .55;
        }
    }
    public Rect Area
    {
        get {
            var src = PresentationSource.FromVisual(this);
            if (src == null || double.IsNaN(Left))
                return SystemParameters.WorkArea;
            var mat = src.CompositionTarget.TransformToDevice;
            var point = mat.Transform(new Point(Left + Width / 2, Top + Height / 2));
            var screen =
                Forms.Screen.FromPoint(new System.Drawing.Point((int)point.X, (int)point.Y)).WorkingArea;
            var inverse = src.CompositionTarget.TransformFromDevice;
            return new Rect(inverse.Transform(new Point(screen.Left, screen.Top)),
                            inverse.Transform(new Point(screen.Right, screen.Bottom)));
        }
    }
    string Settings
    {
        get {
            return Path.Combine(Testing ? Program.Root : Program.Portable ? Program.Data
                                        : Path.Combine(Environment.GetFolderPath(
                                                           Environment.SpecialFolder.LocalApplicationData),
                                                       "Steriodeck"),
                                "widget-v3.txt");
        }
    }
    public void Store()
    {
        if (WindowState==WindowState.Minimized || !IsLoaded || double.IsNaN(Left))
            return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Settings));
            File.WriteAllText(
                Settings, String.Format(CultureInfo.InvariantCulture, "{0:R} {1:R} {2:R}", Left, Top, Width));
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
    public void Recall()
    {
        try
        {
            if (!File.Exists(Settings))
                return;
            var fields = File.ReadAllText(Settings).Split(' ');
            var pos = Array.ConvertAll(fields, x => double.Parse(x, CultureInfo.InvariantCulture));
            if (pos.Length != 3 || !Array.TrueForAll(pos, x => Math.Abs(x) < 100000) || pos[2] <= 0)
                return;
            Left = pos[0];
            Top = pos[1];
            Width = pos[2];
            SizePanel();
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
    public static Rect Fit(Rect bounds, Rect r, double ratio)
    {
        double max = Math.Min(bounds.Width, bounds.Height / ratio);
        double w = Math.Min(max, Math.Max(360, r.Width)), h = w * ratio;
        return new Rect(Math.Max(bounds.Left, Math.Min(bounds.Right - w, r.X)),
                        Math.Max(bounds.Top, Math.Min(bounds.Bottom - h, r.Y)), w, h);
    }
    public static Rect ScaleRect(Rect start, Rect bounds, int edge, Vector delta, double ratio)
    {
        int dx = (edge & 1) != 0   ? -1
                 : (edge & 2) != 0 ? 1
                                   : 0,
            dy = (edge & 4) != 0   ? -1
                 : (edge & 8) != 0 ? 1
                                   : 0;
        double deltaWidth = (delta.X * dx + delta.Y * dy * ratio) / (dx * dx + dy * dy * ratio * ratio);
        double maxX = dx < 0 ? start.Right - bounds.Left : dx > 0 ? bounds.Right - start.Left : bounds.Width;
        double maxY = dy < 0 ? start.Bottom - bounds.Top : dy > 0 ? bounds.Bottom - start.Top : bounds.Height;
        double width = Math.Min(Math.Min(maxX, maxY / ratio), Math.Max(360, start.Width + deltaWidth));
        double x = start.Left + (start.Width - width) * (1 - dx) * .5;
        double y = start.Top + (start.Height - width * ratio) * (1 - dy) * .5;
        return Fit(bounds, new Rect(x, y, width, width * ratio), ratio);
    }
    public void Place(Rect r)
    {
        Width = r.Width;
        Height = r.Height;
        Left = r.Left;
        Top = r.Top;
        panel.InvalidateVisual();
    }
    public void Preset(int percent)
    {
        double w = ZoomBase * percent / 100;
        var src = PresentationSource.FromVisual(this);
        var mat = src == null ? Matrix.Identity : src.CompositionTarget.TransformToDevice;
        double dx = Math.Round((Width - w) * mat.M11 / 2) / mat.M11;
        double dy = Math.Round((Width - w) * Ratio * mat.M22 / 2) / mat.M22;
        Place(Fit(Area, new Rect(Left + dx, Top + dy, w, w * Ratio), Ratio));
        Store();
    }
}

partial class PanelView
{
    int sizing;
    Rect initial, bounds;
    Point origin;
    Matrix fromPixels;
    public bool Resizing
    {
        get {
            return sizing != 0;
        }
    }
    public static int Grip(Point p, double width, double height, double top, double scale)
    {
        double border = Math.Max(4, Math.Min(10, scale * 18));
        double side = Shell.Inset * scale, bottom = height - 40 * scale;
        bool xCorner = Math.Min(p.X, width - p.X) < side + border * 2;
        bool yCorner = p.Y < top + border * 2 || p.Y > bottom - border * 2;
        int h = p.X <= side + border ? 1 : p.X >= width - side - border ? 2 : 0;
        int v = p.Y <= border || Math.Abs(p.Y - top) < border ? 4 : p.Y >= bottom - border ? 8 : 0;
        if (xCorner && yCorner)
        {
            h = p.X < width / 2 ? 1 : 2;
            v = p.Y < height / 2 ? 4 : 8;
        }
        return h | v;
    }
    int Edge(Point p)
    {
        return Grip(p, ActualWidth, ActualHeight, s.HeaderSpace * Scale, Scale);
    }
    double Scale
    {
        get {
            return Math.Min(ActualWidth / Shell.CanvasWidth, ActualHeight / s.HeightUnits);
        }
    }
    public Point Units(Point p)
    {
        return new Point(p.X / Scale - Shell.Inset, p.Y / Scale - s.HeaderSpace);
    }
    void BeginDragSize(int edge, MouseEventArgs e)
    {
        origin = PointToScreen(e.GetPosition(this));
        initial = new Rect(s.Left, s.Top, s.Width, s.Height);
        bounds = s.Area;
        fromPixels = PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
        sizing = edge;
        CaptureMouse();
    }
    void ResizeMove(MouseEventArgs e)
    {
        var delta = fromPixels.Transform(PointToScreen(e.GetPosition(this)) - origin);
        s.Place(Shell.ScaleRect(initial, bounds, sizing, delta, s.Ratio));
    }
    Cursor HandleCursor(int edge)
    {
        if (edge < 3)
            return Cursors.SizeWE;
        if (edge == 4 || edge == 8)
            return Cursors.SizeNS;
        return edge == 5 || edge == 10 ? Cursors.SizeNWSE : Cursors.SizeNESW;
    }
    void Strip()
    {
        double y = -61;
        if (s.Face >= 10)
        {
            double x = s.Face == 11 ? 73 : 0;
            Grad(x, y, 1800 - x * 2, 66, "262628", "131315", 16);
            Text("STERIODECK  •  "+Shell.Models[s.Face].ToUpperInvariant(), x + 19, y + 13, 22, "F4F4F4",385-x);
            Bind("Menu", x + 8, y, 400-x, 54);
            double right = 1744 - x;
            Line(right - 72, -23, right - 52, -23, "EEEEEE", 2);
            Line(right - 9, -43, right + 9, -25, "EEEEEE", 2);
            Line(right + 9, -43, right - 9, -25, "EEEEEE", 2);
            Bind("Hide", right - 92, y, 58, 54);
            Bind("Exit", right - 30, y, 60, 54);
            return;
        }
        Grad(577, y, 646, 52, "3B3B3D", "141416", 11);
        Box(578, y + 1, 644, 50, null, 10, "555557");
        for (int j = 0; j < 3; j++)
            Box(597, y + 16 + j * 9, 21, 2, "D3D4D5");
        Text("STERIODECK  •  DECK SELECTOR", 644, y + 10, 26, "E9EBEF", 440, true);
        Line(1120, y + 33, 1140, y + 33, "DDDEDF", 3);
        Line(1178, y + 16, 1197, y + 35, "DDDEDF", 3);
        Line(1197, y + 16, 1178, y + 35, "DDDEDF", 3);
        Bind("Menu", 578, y, 520, 52);
        Bind("Hide", 1098, y, 60, 52);
        Bind("Exit", 1158, y, 65, 52);
    }
}
