using System;
using System.Windows;
using System.Windows.Media;
using System.Linq;

partial class PanelView {
    internal static readonly string[] Shows={"Deck display","Prism columns","Twin reflections","Oscilloscope","Solar halo","Stereo orbit","Peak skyline","Stereo ladders","Ribbon wave","Frequency dots","Fan needles","Pulse tunnel","Waterfall","Synced lyrics"};
    internal const int Verse=13;
    readonly System.Diagnostics.Stopwatch waterfall=System.Diagnostics.Stopwatch.StartNew();
    readonly float[,] history=new float[18,40];
    int head;
    long lastRow;
    static readonly string[] hues={"41E4FF","41EAD0","80EF90","DEFA71","FFD465","FF964B","FF707A","FF60C2","BB88FF","738AFF"};
    bool Visualizing {get{return s.ShowMode>0 && s.ShowMode<Verse && !s.Browsing && !s.Standby;}}
    void VisualBand(double x,double y,double w,double h){
        g.PushClip(new RectangleGeometry(R(x,y,w,h)));
        g.PushTransform(new TranslateTransform(x,y));
        DrawShow(s.ShowMode,w,h);
        g.Pop();g.Pop();
        Bind("Return to deck",x,y,w,h);
    }
    void ShowScreen(){

        var a=ScreenRect(s.Face);
        if(a.Width<1||a.Height<1)return;
        Hits.RemoveAll(b=>a.Contains(new Point(b.R.X+b.R.Width/2,b.R.Y+b.R.Height/2)));
        Bind("Return to deck",a.X,a.Y,a.Width,a.Height);
        g.PushClip(new RectangleGeometry(a,5,5));
        Grad(a.X,a.Y,a.Width,a.Height,"101826","020509");
        g.PushTransform(new TranslateTransform(a.X,a.Y));
        double w=a.Width,h=a.Height;
        VerseDisplay(w,h);
        g.Pop();g.Pop();
    }
    void VerseDisplay(double w,double h){
        var lyrics=s.Words;
        int index=lyrics.At(s.Now.Position+s.LyricShift*.1);
        string current=index<0?(lyrics.Lines.Length==0?lyrics.Status:"♪  "+Title):lyrics.Lines[index].Words;
        if(current.Length==0)current="♪";
        bool dash=s.Face==1||s.Face==2||s.Face==11;
        bool tall=h>w*.26;
        double height=Math.Min(h*(tall?.15:.33),w/14);
        double unit=Math.Min(height/7,w*.94/(6*Math.Max(1,current.Length)));
        if(tall && index>0)Text(lyrics.Lines[index-1].Words,w*.04,h*.17,height*.61,"8297AC",w*.92,true);
        if(dash || current.Any(c=>c>255)){
            double size=Math.Min(height,w*1.55/current.Length);
            if(dash)Label(current,w*.03,h*.5-size*.61,size,w*.94,true,"FAFCFF");
            else Text(current,w*.03,h*.5-size*.61,size,led,w*.94,true);
        }else Pixels(current,(w-current.Length*6*unit)/2,h*.5-3.5*unit,unit,current.Length);
        if(index+1<lyrics.Lines.Length)Text(lyrics.Lines[index+1].Words,w*.04,h*.73,height*.56,"93ABC6",w*.92,true);
        if(s.Now.Duration>0)Box(0,h*.97,w*Shell.Clamp(s.Now.Position/s.Now.Duration),h*.03,led);
    }
    void DrawShow(int mode,double w,double h){
        var fft=s.FFT;
        double cx=w*.5,cy=h*.5,rad=Math.Min(w,h)*.46;
        if(mode==12){
            long frame=waterfall.ElapsedMilliseconds/48;
            if(lastRow!=frame){
                head=(head+1)%18;lastRow=frame;
                for(int i=0;i<40;i++)history[head,i]=fft.Bars[i];
            }
            for(int y=0;y<18;y++)for(int i=0;i<40;i++){
                double v=Math.Sqrt(Math.Max(0,history[(head+18-y)%18,i]));
                if(v>.01)Box(i*w/40,y*h/18,w/41,h/19,hues[Math.Min(9,(int)(v*10))]);
            }
            return;
        }
        if(mode==3||mode==8||mode==5){
            for(int j=0;j<(mode==8?3:1);j++){
                var shape=new StreamGeometry();
                using(var ctx=shape.Open()){
                    for(int i=0;i<180;i++){
                        double v=fft.Trace[i+6*j],x=i*w/179,y=cy-v*rad*(1-j*.21);
                        if(mode==5){x=cx+v*rad;y=cy+fft.Trace[i+18]*rad;}
                        if(i==0)ctx.BeginFigure(new Point(x,y),false,false);
                        else ctx.LineTo(new Point(x,y),true,false);
                    }
                }
                shape.Freeze();
                g.DrawGeometry(null,new Pen(C(j==0?led:hues[5+j]),Math.Max(1.8,h*.012)),shape);
            }
            return;
        }
        if(mode==7){
            foreach(int channel in new[]{0,1}){
                double v=Math.Sqrt(Math.Max(0,channel==0?fft.Left:fft.Right));
                for(int i=0;i<36;i++)Box(i*w/36,(.12+channel*.41)*h,w/40,h*.33,i>=v*36?"192933":i>30?"FF5254":i>23?"FFBF46":"48E2AC",2);
            }
            return;
        }
        for(int i=0;i<40;i++){
            double level=Math.Min(1,Math.Sqrt(Math.Max(0,fft.Bars[i]))),x=w*i/40,b=w/40;
            string tone=hues[i/4];
            switch(mode){
            case 1:Grad(x,h*(1-level),b*.78,h*level,tone,"193D77",2);break;
            case 2:Box(x,cy-level*rad,b*.8,2*level*rad,led,2);break;
            case 4:case 10:
                double angle=mode==4?i*Math.PI/20:Math.PI*(1+i/39.0);
                double r=mode==4?rad*.44:0,d=r+(mode==4?rad*.55:h*.94)*level;
                double ax=Math.Cos(angle),ay=Math.Sin(angle),oy=mode==4?cy:h;
                Line(cx+ax*r,oy+ay*r,cx+ax*d,oy+ay*d,tone,Math.Max(2,rad*.045));break;
            case 6:
                Box(x,h*(1-level),b*.86,h*level,"3279CB");
                Box(x,Math.Max(0,h*(1-Math.Sqrt(Math.Max(0,fft.Peaks[i])))-4),b*.86,4,"FFE393");break;
            case 9:
                for(int j=0;j<level*12;j++)Dot(x+b/2,h-(j+.5)*h/12,Math.Min(b*.37,h/30),tone);
                break;
            case 11:
                if(i%3==0){
                    double z=(i+level*3)/44;
                    g.DrawEllipse(null,new Pen(C(tone),1.2+level*5),new Point(cx,cy),cx*z,cy*z);
                }break;
            }
        }
    }
}
