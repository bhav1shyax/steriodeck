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
        if(n>0 && n<PanelView.Verse && DashboardFace)panel.Navigate("Music");
        Words.Clear();
        panel.InvalidateVisual();
    }
    long lastLookup;
    void SyncWords(){
        if(ShowMode!=PanelView.Verse||Testing)return;
        long now=DateTime.UtcNow.Ticks;
        if(now-lastLookup<TimeSpan.TicksPerMillisecond*180 && now>=lastLookup)return;
        lastLookup=now;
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
    internal int MenuDesign,Tint;
    internal static readonly string[] Designs={"Studio","Terminal","Velvet","Compact","Hi-Fi"};
    internal static readonly string[] Inks={"Ice","Mint","Apricot","Lilac","Rose","Gold"};
    internal string MenuInk {get{return new[]{"83D6FF","72F6C3","FFAF78","D5ACFF","FF9BBD","FFDF78"}[Tint];}}
    MenuItem Choices(string label,string[] names,int active,Action<int> select){
        var group=new MenuItem{Header=label};
        for(int i=0;i<names.Length;i++){
            int index=i;
            var item=Entry(names[i],()=>select(index));
            item.IsChecked=i==active;
            group.Items.Add(item);
        }
        return group;
    }
    void MenuStyle(ContextMenu menu){
        bool dark=Theme==2||Theme==0&&Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1)??1)==0;
        if(!SystemParameters.HighContrast){
            var bg=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+(dark?
                new[]{"263242","153331","372C44","303641","372F27"}:
                new[]{"F1F7FD","E7FAF3","FBF3FF","F3F4F6","FFF7E7"})[MenuDesign]));
            var accent=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+MenuInk));
            menu.FontFamily=new FontFamily(new[]{"Segoe UI","Consolas","Trebuchet MS","Segoe UI","Cambria"}[MenuDesign]);
            menu.FontSize=new[]{14,14,15,13,16}[MenuDesign];
            menu.BorderBrush=accent;
            menu.BorderThickness=new Thickness(MenuDesign==4?2:1);
            menu.Padding=new Thickness(MenuDesign==3?2:5);
            menu.Resources[SystemColors.HighlightBrushKey]=accent;
            menu.Resources[SystemColors.HighlightTextBrushKey]=Brushes.Black;
            var fg=dark?Brushes.WhiteSmoke:Brushes.Black;
            menu.Background=bg;menu.Foreground=fg;
            foreach(var k in new[]{SystemColors.MenuBrushKey,SystemColors.WindowBrushKey,SystemColors.ControlBrushKey})menu.Resources[k]=bg;
            menu.Resources[SystemColors.MenuTextBrushKey]=fg;
            menu.Resources[SystemColors.ControlTextBrushKey]=fg;
            var style=new Style(typeof(MenuItem));
            style.Setters.Add(new Setter(Control.ForegroundProperty,fg));
            style.Setters.Add(new Setter(Control.BackgroundProperty,bg));
            style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(7,MenuDesign==3?1:4,7,MenuDesign==3?1:4)));
            style.Setters.Add(new Setter(Control.BorderBrushProperty,Brushes.Transparent));
            var hot=new Trigger{Property=MenuItem.IsHighlightedProperty,Value=true};
            hot.Setters.Add(new Setter(Control.ForegroundProperty,Brushes.Black));
            hot.Setters.Add(new Setter(Control.BackgroundProperty,accent));
            style.Triggers.Add(hot);
            var open=new Trigger{Property=MenuItem.IsSubmenuOpenProperty,Value=true};
            open.Setters.Add(new Setter(Control.ForegroundProperty,Brushes.Black));
            open.Setters.Add(new Setter(Control.BackgroundProperty,accent));
            style.Triggers.Add(open);
            menu.Resources[typeof(MenuItem)]=style;
        }
        var theme=new MenuItem{Header="Appearance"};
        for(int i=0;i<3;i++){
            int n=i;
            var item=Entry(Themes[i],()=>Theme=n);
            item.IsChecked=n==Theme;theme.Items.Add(item);
        }
        theme.Items.Add(new Separator());
        theme.Items.Add(Choices("Menu style",Designs,MenuDesign,n=>MenuDesign=n));
        theme.Items.Add(Choices("Accent colour",Inks,Tint,n=>Tint=n));
        menu.Items.Add(theme);
        menu.Items.Add(Entry("Online lyrics  "+On(Online),ToggleLookup));
    }
    void ShowOptions(){
        for(int i=0;i<PanelView.Shows.Length;i++){
            int n=i;
            Add(()=> (ShowMode==n?"✓ ":"")+PanelView.Shows[n],()=>ShowScreen(n));
        }
    }
}
