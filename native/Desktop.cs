using System;
using System.Linq;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

partial class Shell
{
    public bool Widget, HeaderHidden;
    public double HeaderSpace {get {return HeaderHidden ? 24 : Header;}}
    [DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
    internal void LowerWidget(){
        if(Widget && !Testing && WindowState==WindowState.Normal)
            SetWindowPos(new WindowInteropHelper(this).Handle,new IntPtr(1),0,0,0,0,19);
    }
    internal void ToggleWidget(){
        Widget=!Widget;
        if(Widget)Topmost=false;
        HeaderHidden=Widget;
        Expanded=false;
        SizePanel();
        LowerWidget();
    }
    internal void ToggleBar(){
        HeaderHidden=!HeaderHidden;
        SizePanel();
        panel.InvalidateVisual();
    }
    static MenuItem Entry(string label,Action action){
        var item=new MenuItem {Header=label.Replace("_","__")};
        item.Click+=(o,e)=>{e.Handled=true;action();};
        return item;
    }
    internal ContextMenu BuildMenu(){
        ClosePanel();
        var menu=new ContextMenu {PlacementTarget=panel,FontFamily=new FontFamily("Segoe UI"),FontSize=14};
        menu.Items.Add(Entry(PlayingNow?"Pause    Space":"Play    Space",Playback));
        menu.Items.Add(Entry(ShowMode==13?"Hide lyrics    L":"Synced lyrics    L",()=>ShowScreen(ShowMode==13?0:13)));
        MenuStyle(menu);
        menu.Items.Add(Entry("Next deck    F8",()=>FinishAs((Face+1)%Models.Length)));
        menu.Items.Add(Entry(HeaderHidden?"Show title bar    F9":"Hide title bar    F9",ToggleBar));
        menu.Items.Add(Entry(Widget?"Leave desktop widget":"Desktop widget",ToggleWidget));
        menu.Items.Add(Entry("Open video…",OpenVideo));
        if(movie!=null)menu.Items.Add(Entry("Show video",()=>ShowMedia(false)));
        if(Face==1||Face==2)menu.Items.Add(Entry("Browser",()=>ShowMedia(true)));
        menu.Items.Add(new Separator());
        foreach(var page in new[]{"Visualizers","Decks","Music","Source","Equalizer","Sound","Calibration","Display","Input","Output","System EQ","Signal","Settings","Help"}){
            var parent=new MenuItem {Header=page};
            parent.Items.Add("Loading");
            parent.SubmenuOpened+=(o,e)=>{
                if(e.OriginalSource!=parent)return;
                parent.Items.Clear();
                Browse(page);
                var options=Options.ToArray();
                ClosePanel();
                foreach(var option in options){
                    if(option.Tune==null)parent.Items.Add(Entry(option.Text(),option.Select));
                    else{
                        var sub=new MenuItem {Header=option.Text()};
                        foreach(int amount in new[]{-1,1}){
                            var change=Entry(amount<0?"− Decrease":"+ Increase",()=>{option.Tune(amount);sub.Header=option.Text();panel.InvalidateVisual();});
                            change.StaysOpenOnClick=true;
                            sub.Items.Add(change);
                        }
                        parent.Items.Add(sub);
                    }
                }
            };
            menu.Items.Add(parent);
        }
        if(Face==11||Skin==1)menu.Items.Add(Entry("Change dashboard",()=>Do("Mode")));
        menu.Items.Add(Entry(Expanded?"Hide rack":"Open rack",()=>Do("Rack")));
        menu.Items.Add(Entry("In-deck menu    F10",Menu));
        menu.Items.Add(Entry("Restore defaults…",RestoreDefaults));
        menu.Items.Add(Entry("Minimize",()=>Do("Hide")));
        menu.Items.Add(Entry("Exit",Close));
        return menu;
    }
}
partial class PanelView{
    internal void ReceiverMap(int id){
        var inv=System.Globalization.CultureInfo.InvariantCulture;
        var file=System.IO.Path.Combine(Program.Root,"face"+id+".txt");
        using(var w=new System.IO.StreamWriter(file)){
            w.WriteLine(Shell.Models[id]);
            w.WriteLine(ScreenRect(id).ToString(inv));
            foreach(var h in Hits)if(h.R.Y>=0)w.WriteLine(h.Name+"|"+h.Arg.ToString(inv)+"|"+h.R.ToString(inv));
        }
    }
    internal void Popup(){s.BuildMenu().IsOpen=true;}
    void QuickKeys(){
        double x=s.Face>=10?1130:1240;
        double center=492;
        Grad(center-71,-61,142,52,"306557","133633",10);
        if(s.PlayingNow){
            Box(center-49,-45,6,21,"8AFFDC",1);
            Box(center-37,-45,6,21,"8AFFDC",1);
        }else{
            g.PushTransform(new TranslateTransform(center-48,-46));
            g.DrawGeometry(C("8AFFDC"),null,Geometry.Parse("M0 0 L19 11 L0 22 Z"));g.Pop();
        }
        Text(s.PlayingNow?"PAUSE":"PLAY",center-22,-49,21,"EBFFFA",80,true);
        Bind("Play / pause",center-71,-61,142,52);
        string[] keys={"Previous deck","Next deck","Settings","Hide bar"};
        string[] titles={"‹","›","SET","⌃"};
        for(int i=0;i<4;i++){
            double left=x+76*i;
            Grad(left,-61,70,52,"353638","151619",9);
            Text(titles[i],left,i==2?-49:-59,i==2?21:36,"D9EAFF",70,true);
            Bind(keys[i],left,-61,70,52);
        }
    }
    readonly System.Diagnostics.Stopwatch opening=new System.Diagnostics.Stopwatch();
    double swipe,parallax,travel;
    bool TouchScreen(Point p){
        return s.ShowMode!=Verse && !s.Browsing && !s.Standby && (s.Face==1||s.Face==2||s.Face==11&&s.Scene!=0) && ScreenRect(s.Face).Contains(p);
    }
    bool Swipe(Point p){
        if(!TouchScreen(anchor)||pressed==null || pressed.Name=="Seek" || pressed.Name=="Volume" || pressed.Name=="@Pan map")return false;
        var delta=p-anchor;
        if(Math.Abs(delta.X)<Math.Max(32,ScreenRect(s.Face).Width*.09)||Math.Abs(delta.Y)>Math.Abs(delta.X))return false;
        string[] pages={"Dashboard","Apps","More"};
        int index=Array.IndexOf(pages,Page);
        Navigate(index<0?"Apps":pages[(index+(delta.X<0?1:2))%3]);
        travel=delta.X<0?1:-1;
        return true;
    }
    void DashboardMotion(double x,double y,double w,double h){
        double t=opening.IsRunning?Math.Pow(Math.Max(0,1-opening.Elapsed.TotalSeconds/.255),3):0;
        double scale=1-.055*t;
        g.PushClip(new RectangleGeometry(R(x,y,w,h)));
        g.PushOpacity(1-.18*t);
        g.PushTransform(new MatrixTransform(scale,0,0,scale,(x+w/2)*(1-scale)+w*(travel*t*.18+swipe),(y+h/2)*(1-scale)));
    }
    internal void FrameMotion(){
        parallax+=(swipe*200-parallax)*.16;
        if(Splash)return;
        string next=s.Now.Title;
        if(next!=lastSong){lastSong=next;Transition();}
        shownLevel+=(s.Level-shownLevel)*.28;
    }
    double shownLevel;
    string lastSong="";
    double MeterLevel {get{return s.Testing?s.Level:shownLevel;}}
}
