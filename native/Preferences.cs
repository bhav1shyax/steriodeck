using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

partial class Shell {
    internal readonly Lyrics Words=new Lyrics();
    internal int ShowMode,Theme,LyricShift;
    internal bool Online;
    static readonly string[] Themes={"Use Windows theme","Light","Dark"};
    void ShowScreen(int n){
        ClosePanel();
        ShowMode=n;
        Words.Clear();
        panel.InvalidateVisual();
    }
    void SyncWords(){
        if(ShowMode!=PanelView.Verse||Testing)return;
        string file=IsLocal && Local.Index>=0 && Local.Index<Local.Files.Count?Local.Files[Local.Index]:"";
        Words.Update(Now,file,Online);
    }
    void ToggleLookup(){
        if(!Online && MessageBox.Show(this,"Send track title, artist and duration to LRCLIB when local synced lyrics are missing? No audio is uploaded.","Online lyrics",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        Online=!Online;Words.Clear();
    }
    void RestoreDefaults(){
        if(Testing || MessageBox.Show(this,"Reset preferences, devices, saved EQ presets, wallpaper, favourites, remembered folder and start at login? Steriodeck will restart. Music files and browser data stay on disk.","Restore defaults",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        try{
            if(AutoStart)ToggleStart();
            Program.Reset=true;Close();
        }catch(Exception ex){Program.Reset=false;MessageBox.Show(ex.Message,"Steriodeck");}
    }
    internal void ResetFiles(){
        foreach(string name in new[]{"widget-v3.txt","receiver.txt","session.txt","devices.txt","wallpaper.bin"}.Concat(Enumerable.Range(0,6).Select(i=>"eq-"+i+".txt"))){
            var file=Path.Combine(Program.Data,name);
            if(File.Exists(file))File.Delete(file);
        }
    }
    internal void Playback(){
        if(movie!=null&&movie.IsVisible){movie.Toggle();return;}
        if(Standby)Hold("Source",0);
        Do("Play");
    }
    internal bool PlayingNow {get{return movie!=null&&movie.IsVisible?movie.IsPlaying:Now.Playing;}}
    void MenuStyle(ContextMenu menu){
        bool dark=Theme==2||Theme==0&&Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1)??1)==0;
        if(!SystemParameters.HighContrast){
            var bg=dark?new SolidColorBrush(Color.FromRgb(33,35,40)):Brushes.White;
            var fg=dark?Brushes.WhiteSmoke:Brushes.Black;
            menu.Background=bg;menu.Foreground=fg;
            foreach(var k in new[]{SystemColors.MenuBrushKey,SystemColors.WindowBrushKey,SystemColors.ControlBrushKey})menu.Resources[k]=bg;
            menu.Resources[SystemColors.MenuTextBrushKey]=fg;
            menu.Resources[SystemColors.ControlTextBrushKey]=fg;
            var style=new Style(typeof(MenuItem));
            style.Setters.Add(new Setter(Control.ForegroundProperty,fg));
            style.Setters.Add(new Setter(Control.BackgroundProperty,bg));
            var hot=new Trigger{Property=MenuItem.IsHighlightedProperty,Value=true};
            hot.Setters.Add(new Setter(Control.ForegroundProperty,Brushes.Black));
            hot.Setters.Add(new Setter(Control.BackgroundProperty,Brushes.LightSkyBlue));
            style.Triggers.Add(hot);
            menu.Resources[typeof(MenuItem)]=style;
        }
        var theme=new MenuItem{Header="Appearance"};
        for(int i=0;i<3;i++){
            int n=i;
            var item=Entry(Themes[i],()=>Theme=n);
            item.IsChecked=n==Theme;theme.Items.Add(item);
        }
        menu.Items.Add(theme);
    }
    void ShowOptions(){
        for(int i=0;i<PanelView.Shows.Length;i++){
            int n=i;
            Add(()=> (ShowMode==n?"✓ ":"")+PanelView.Shows[n],()=>ShowScreen(n));
        }
    }
}
