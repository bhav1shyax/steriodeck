using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
partial class PanelView
{
    static BitmapSource FaceImage(int id){
        var crop=id==0?new Rect(444,213,1800,670):id<10?crops[id]:chassis[id-10];
        using(var stream=typeof(Program).Assembly.GetManifestResourceStream(id==0?"chassis":"ref"+id)){
            var image=new BitmapImage();
            image.BeginInit();
            image.CacheOption=BitmapCacheOption.OnLoad;
            if(id<16)image.SourceRect=new Int32Rect((int)crop.X,(int)crop.Y,(int)crop.Width,(int)crop.Height);
            image.StreamSource=stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
    }
    internal async Task InitializeDisplay()
    {
        try{LoadFont();}catch(System.IO.IOException){}catch(UnauthorizedAccessException){}
        int face = s.Face;
        if (face == 23)
            return;
        var image = await Task.Run(() => FaceImage(face));
        if (face == 0)
            body = image;
        else
        {
            surface = image;
            loaded = face;
        }
    }
    void SplashPanel()
    {
        double y=s.TopUnits*.5;Grad(0,y-125,1800,250,"15181D","050609",42);Logo(420,y-42,960);
    }
}
partial class Shell
{
    void Contact()
    {
        try
        {
            Process.Start(new ProcessStartInfo("mailto:" + mail +
                                               "?subject=Steriodeck%20support") { UseShellExecute = true });
        }
        catch
        {
            Note("NO MAIL APP");
        }
    }
    internal static async void BootSound()
    {
        try
        {
            await Task.Run(() =>
                           {
                               const int rate = 44100;
                               using (var wav = new System.IO.MemoryStream())
                               {
                                   var w = new System.IO.BinaryWriter(wav);
                                   int frames = rate * 7 / 10;
                                   w.Write(0x46464952);
                                   w.Write(36 + frames * 2);
                                   w.Write(0x45564157);
                                   w.Write(0x20746d66);
                                   w.Write(16);
                                   w.Write((short)1);
                                   w.Write((short)1);
                                   w.Write(rate);
                                   w.Write(rate * 2);
                                   w.Write((short)2);
                                   w.Write((short)16);
                                   w.Write(0x61746164);
                                   w.Write(frames * 2);
                                   double[] notes = { 392, 587.33, 783.99, 987.77 };
                                   for (int i = 0; i < frames; i++)
                                   {
                                       double sample = 0;
                                       for (int n = 0; n < notes.Length; n++)
                                       {
                                           double t = (double)i / rate - n * .065;
                                           if (t > 0)
                                               sample += Math.Sin(2 * Math.PI * t * notes[n]) *
                                                         Math.Exp(-9 * t) * Math.Min(1, t * 160);
                                       }
                                       w.Write((short)(sample * 1350 * Math.Min(1, (frames - i) / 1200.0)));
                                   }
                                   wav.Position = 0;
                                   using (var sound = new System.Media.SoundPlayer(wav)) sound.PlaySync();
                               }
                           });
        }
        catch (Exception)
        {
        }
    }
    const string mail = "bhavishyanamdevig@gmail.com";
    internal Window AboutBox()
    {
        var win = new Window { Title = "About Steriodeck",
                               Owner = this,
                               Width = 480,
                               Height = 346,
                               ShowInTaskbar = false,
                               WindowStartupLocation = WindowStartupLocation.CenterOwner,
                               WindowStyle = WindowStyle.None,
                               ResizeMode = ResizeMode.NoResize,
                               Background = Brushes.Black };
        var stack = new StackPanel { Margin = new Thickness(16, 10, 16, 12) };
        win.Content =
            new Border { BorderBrush = Brushes.SlateGray, BorderThickness = new Thickness(2), Child = stack,
                         Background = new LinearGradientBrush(Color.FromRgb(42, 47, 54),
                                                              Color.FromRgb(9, 11, 15), 90) };
        win.MouseLeftButtonDown += delegate
        {
            win.DragMove();
        };
        win.KeyDown += (o, e) =>
        {
            if (e.Key == Key.Escape)
                win.Close();
        };
        Action<string, int, Brush> line = (str, sz, ink) => stack.Children.Add(
            new TextBlock { Text = str, FontFamily = new FontFamily("SF Pro Display, Segoe UI"),
                            Foreground = ink, FontSize = sz, Margin = new Thickness(4, 4, 4, 4) });
        var cyan = Brushes.LightSkyBlue;
        line("ABOUT STERIODECK                         v" +
                 typeof(Shell).Assembly.GetName().Version.ToString(3),
             14, cyan);
        var mark = Program.Bitmap(Program.Asset("logo"));
        stack.Children.Add(new Border {
            Background = Brushes.Black, Height = 80, Margin = new Thickness(1, 6, 1, 8),
            Child = new Image { Source = new CroppedBitmap(
                                    mark, new Int32Rect(0, (int)(mark.PixelHeight * .4), mark.PixelWidth,
                                                        (int)(mark.PixelHeight * .2))),
                                Stretch = Stretch.Uniform, ClipToBounds = true }
        });
        line("Developer   bhav1sxhya", 17, Brushes.White);
        line("Hardware    Steriodeck  /  WPF", 14, Brushes.LightGray);
        line("Audio       NAudio  •  Windows Core Audio", 14, Brushes.LightGray);
        line("Media       Windows SMTC  •  TagLibSharp", 14, Brushes.LightGray);
        var row =
            new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        stack.Children.Add(row);
        var status = new TextBlock { Foreground = cyan, Margin = new Thickness(4, 10, 0, 0),
                                     Text = "Help opens your default email app." };
        Func<string, int, Button> key = (txt, w) =>
        {
            var btn = new Button { Content = txt,
                                   Width = w,
                                   Height = 31,
                                   Foreground = cyan,
                                   Background = Brushes.Black,
                                   BorderBrush = Brushes.SlateGray,
                                   FocusVisualStyle = null,
                                   Margin = new Thickness(2) };
            var skin = new FrameworkElementFactory(typeof(Border));
            skin.SetValue(Border.BackgroundProperty, Brushes.Black);
            skin.SetValue(Border.BorderBrushProperty, Brushes.SlateGray);
            skin.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            skin.AppendChild(content);
            btn.Template = new ControlTemplate(typeof(Button)) { VisualTree = skin };
            btn.MouseEnter += delegate
            {
                btn.Foreground = Brushes.White;
            };
            btn.MouseLeave += delegate
            {
                btn.Foreground = cyan;
            };
            row.Children.Add(btn);
            return btn;
        };
        key("Help and support", 190).Click += delegate
        {
            Contact();
        };
        key("Close", 80).Click += delegate
        {
            win.Close();
        };
        stack.Children.Add(status);
        return win;
    }
}
