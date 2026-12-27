using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Diagnostics;
using System.Windows.Threading;
#if !LEGACY
using Microsoft.Web.WebView2.Wpf;
#endif

partial class PanelView {
    internal Rect MediaBounds(){
        var r=ScreenRect(s.Face);
        var a=PointToScreen(new Point((r.Left+Shell.Inset)*Scale,(r.Top+s.HeaderSpace)*Scale));
        var m=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
        return new Rect(m.Transform(a),new Size(r.Width*Scale,r.Height*Scale));
    }
}
partial class Shell {
    internal ScreenWindow movie;
    internal ScreenWindow web;
    bool DashboardFace {get{return Face==1||Face==2;}}
    internal void OpenVideo(){
        var f=new Microsoft.Win32.OpenFileDialog{Filter="Video|*.mp4;*.webm;*.mov;*.avi;*.m4v;*.mkv;*.wmv;*.mpg;*.mpeg;*.ts;*.m2ts;*.flv;*.ogv;*.3gp;*.vob|All files|*.*"};
        if(f.ShowDialog(this)!=true)return;
        Local.Pause();
        if(movie!=null)movie.Close();
        movie=new ScreenWindow(this,false);
        movie.Closed+=(o,e)=>movie=null;
        ShowMedia(false);
        movie.PlayFile(f.FileName);
    }
    internal void ShowMedia(bool browser){
        ShowScreen(0);
        if(browser && !DashboardFace){Note("OPEN CARPLAY OR ANDROID AUTO");return;}
        if(browser){
#if LEGACY
            Note("BROWSER REQUIRES MODERN WINDOWS");return;
#else
            if(movie!=null)movie.Close();
            if(web==null){
                web=new ScreenWindow(this,true);
                web.Closed+=(o,e)=>web=null;
                web.InitBrowser();
            }
            web.ActivePanel=true;
#endif
        }else{
            if(web!=null){web.Close();}
            movie.ActivePanel=true;
            movie.Detached=!DashboardFace;
        }
        SyncMedia();
    }
    internal void SyncMedia(){
        if(web==null&&movie==null)return;
        bool dock=DashboardFace&&!Browsing&&!Standby&&ShowMode!=PanelView.Verse;
        if(web!=null)web.Align(dock);
        if(movie!=null)movie.Align(!DashboardFace||dock);
    }
    void CloseMedia(){
        if(web!=null)web.Close();
        if(movie!=null)movie.Close();
    }
}
class ScreenWindow:Window {
    readonly Shell shell;
    readonly bool browser;
    internal bool BrowserReady,VideoReady;
    internal bool Detached,ActivePanel=true;
    bool floating,playing,converted,ended,disposed;
    string source,temp;
    Process conversion;
    DockPanel root=new DockPanel();
    StackPanel tools=new StackPanel{Orientation=Orientation.Horizontal};
    TextBlock status=new TextBlock{Foreground=Brushes.LightSkyBlue,VerticalAlignment=VerticalAlignment.Center};
    MediaElement video;
    Slider seek;
    DispatcherTimer clock=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};
#if !LEGACY
    WebView2 view;
#endif
    void KeyButton(string label,Action action){
        var b=new Button{Content=label,Padding=new Thickness(7,3,7,3),Margin=new Thickness(1),Background=Brushes.Black,Foreground=Brushes.White,BorderThickness=new Thickness(0),Focusable=false};
        b.Click+=(o,e)=>action();tools.Children.Add(b);
    }
    internal ScreenWindow(Shell host,bool browser){
        this.browser=browser;shell=host;Owner=host;WindowStyle=WindowStyle.None;ShowInTaskbar=false;
        Background=Brushes.Black;Title="Steriodeck";Width=760;Height=455;
        var bar=new DockPanel{Background=new LinearGradientBrush(Color.FromRgb(53,57,65),Color.FromRgb(16,17,19),90)};
        bar.MouseLeftButtonDown+=(o,e)=>{if(floating&&WindowState==WindowState.Normal)DragMove();};
        DockPanel.SetDock(bar,Dock.Top);root.Children.Add(bar);
        var strip=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,MaxHeight=34,HorizontalAlignment=HorizontalAlignment.Left,Child=tools};
        bar.Children.Add(strip);
        Content=new Border{BorderBrush=Brushes.DimGray,BorderThickness=new Thickness(3),Child=root};
        KeyButton("‹ Deck",()=>{if(browser){ActivePanel=false;Hide();}else Close();});
        if(!browser){
            KeyButton("Ⅱ / ▶",Toggle);
            KeyButton("Detach",()=>SizeMovie(.58));
            KeyButton("Half",()=>SizeMovie(.5));
            KeyButton("Theatre",()=>SizeMovie(.92));
            KeyButton("Full",()=>{SizeMovie(1);WindowState=WindowState.Maximized;});
            KeyButton("Dock",()=>{WindowState=WindowState.Normal;Detached=false;shell.SyncMedia();});
            KeyButton("Open",shell.OpenVideo);
            tools.Children.Add(status);
            video=new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Manual,Stretch=Stretch.Uniform,Volume=.75};
            seek=new Slider{Maximum=1,Background=Brushes.Black,Margin=new Thickness(10,1,18,4)};
            DockPanel.SetDock(seek,Dock.Bottom);root.Children.Add(seek);root.Children.Add(video);
            seek.PreviewMouseLeftButtonUp+=(o,e)=>{if(video.NaturalDuration.HasTimeSpan)video.Position=TimeSpan.FromSeconds(video.NaturalDuration.TimeSpan.TotalSeconds*seek.Value);};
            clock.Tick+=(o,e)=>{if(video.NaturalDuration.HasTimeSpan&&!seek.IsMouseCaptureWithin && video.NaturalDuration.TimeSpan.TotalSeconds>0){
                seek.Value=video.Position.TotalSeconds/video.NaturalDuration.TimeSpan.TotalSeconds;
                status.Text=video.Position.ToString(@"hh\:mm\:ss");}};
            video.MediaOpened+=(o,e)=>{if(!video.HasVideo)Fallback();else {VideoReady=true;clock.Start();}};
            video.MediaFailed+=(o,e)=>Fallback();
            video.MediaEnded+=(o,e)=>{ended=true;playing=false;};
            video.MouseLeftButtonDown+=(o,e)=>Toggle();
            video.MouseWheel+=(o,e)=>video.Volume=Shell.Clamp(video.Volume+Math.Sign(e.Delta)*.05);
        }
        PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Escape){if(browser){ActivePanel=false;Hide();}else SizeMovie(.5);e.Handled=true;}};
        Closed+=(o,e)=>{
            disposed=true;clock.Stop();
            if(video!=null)video.Close();
            if(conversion!=null)try{if(!conversion.HasExited)conversion.Kill();}catch(Exception){}
            Clean();
#if !LEGACY
            if(view!=null)view.Dispose();
#endif
        };
    }
    void Clean(){if(temp!=null)try{File.Delete(temp);}catch(Exception){}}
    internal void PlayFile(string file){
        source=file;video.Source=new Uri(file);video.Play();playing=true;
    }
    internal bool IsPlaying{get{return playing;}}
    internal void Toggle(){
        if(playing)video.Pause();else{if(ended){video.Position=TimeSpan.Zero;ended=false;}video.Play();}
        playing=!playing;
    }
    async void Fallback(){
        if(disposed||conversion!=null)return;
        if(converted){status.Text="Unsupported video";return;}
        converted=true;video.Close();
        string tool=File.Exists(shell.Local.DecoderPath)?shell.Local.DecoderPath:Path.Combine(Program.Root,"ffmpeg.exe");
        if(!File.Exists(tool)){status.Text="Install FFmpeg";return;}
        status.Text="Converting…";
        temp=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".wmv");
        try{
            conversion=Process.Start(new ProcessStartInfo(tool,"-nostdin -v error -protocol_whitelist file -i \""+source+"\" -map 0:v:0 -map 0:a:0? -vf \"scale='min(1920,iw)':-2\" -pix_fmt yuv420p -c:v wmv2 -b:v 6000k -ac 2 -c:a wmav2 \""+temp+"\""){UseShellExecute=false,CreateNoWindow=true});
            await System.Threading.Tasks.Task.Run(()=>conversion.WaitForExit());
            if(disposed){Clean();return;}
            if(conversion.ExitCode==0)PlayFile(temp);else status.Text="Decode failed";
        }catch(Exception){status.Text="Conversion failed";}
        finally{if(conversion!=null)conversion.Dispose();conversion=null;}
    }
    void SizeMovie(double fraction){
        WindowState=WindowState.Normal;Detached=floating=true;ResizeMode=ResizeMode.CanResizeWithGrip;
        var a=shell.Area;Width=a.Width*fraction;Height=Math.Min(a.Height,Width*.5625+65);
        Left=a.Left+(a.Width-Width)/2;Top=a.Top+(a.Height-Height)/2;
    }
    internal void Align(bool visible){
        if(!visible||!ActivePanel){if(IsVisible)Hide();return;}
        if(Detached||shell.Face!=1&&shell.Face!=2){
            if(!floating) {SizeMovie(.52);Detached=false;}
        }else{
            floating=false;ResizeMode=ResizeMode.NoResize;
            var r=shell.panel.MediaBounds();
            if(r.Width<10||r.Height<10)return;
            Left=r.X;Top=r.Y;Width=r.Width;Height=r.Height;
        }
        if(!IsVisible){if(shell.Testing){Opacity=0;ShowActivated=false;}Show();}
    }
#if !LEGACY
    internal async void InitBrowser(){
        var input=new TextBox{Width=330,Text="https://music.youtube.com/",Padding=new Thickness(5)};
        view=new WebView2{CreationProperties=new CoreWebView2CreationProperties{UserDataFolder=Path.Combine(shell.Testing?Program.Root:Program.Data,"Browser")}};
        KeyButton("←",()=>{if(view.CanGoBack)view.GoBack();});
        KeyButton("↻",()=>{if(view.CoreWebView2!=null)view.Reload();});
        tools.Children.Add(input);
        Action go=()=>{
            Uri uri;string text=input.Text.Trim();
            if(!text.Contains("://"))text="https://"+text;
            if(Uri.TryCreate(text,UriKind.Absolute,out uri)&&uri.Scheme=="https")view.Source=uri;
            else input.Text="Enter an HTTPS address";
        };
        KeyButton("Go",go);KeyButton("Close",Close);
        input.KeyDown+=(o,e)=>{if(e.Key==Key.Enter)go();};
        root.Children.Add(view);
        try{
            await view.EnsureCoreWebView2Async();
            if(disposed)return;
            view.CoreWebView2.Settings.IsWebMessageEnabled=false;
            view.CoreWebView2.Settings.AreHostObjectsAllowed=false;
            view.CoreWebView2.NewWindowRequested+=(o,e)=>{e.Handled=true;if(e.Uri.StartsWith("https://",StringComparison.OrdinalIgnoreCase))view.CoreWebView2.Navigate(e.Uri);};
            view.CoreWebView2.NavigationStarting+=(o,e)=>{if(!e.Uri.StartsWith("https://",StringComparison.OrdinalIgnoreCase))e.Cancel=true;};
            view.CoreWebView2.SourceChanged+=(o,e)=>input.Text=view.CoreWebView2.Source;
            view.CoreWebView2.PermissionRequested+=(o,e)=>e.State=Microsoft.Web.WebView2.Core.CoreWebView2PermissionState.Deny;
            view.CoreWebView2.DownloadStarting+=(o,e)=>e.Cancel=true;
            view.ZoomFactor=.75;BrowserReady=true;if(!shell.Testing)go();
        }catch(Exception){if(!disposed){Close();if(!shell.Testing)MessageBox.Show(shell,"Install or update Microsoft Edge WebView2 Runtime to open the browser.","Steriodeck");}}
    }
#endif
}
