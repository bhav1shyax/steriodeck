using System;
using System.Windows;
using System.Windows.Media;
using System.Diagnostics;

partial class PanelView {
    readonly Stopwatch tapeClock=Stopwatch.StartNew();
    double rotation,lastTape;
    void StudioFace(){
        int id=s.Face;
        double t=tapeClock.Elapsed.TotalSeconds;
        if(s.Now.Playing) rotation=(rotation+Math.Min(.06,t-lastTape)*(id==23?205:68))%360;
        lastTape=t;
        var c=chassis[id-10];var a=windows[id-10];
        int first=Hits.Count;
        led=id==21?"FF4032":id==17||id==23?"FFBC64":id==22?"40D6DF":"99ECFF";
        dim="183141";
        double k=1800/c.Width;
        g.PushTransform(new MatrixTransform(k,0,0,k,-c.X*k,-c.Y*k));
        if(id==23)Cassette();
        else{
            if(loaded!=id){surface=Program.Bitmap(Program.Asset("ref"+id));loaded=id;}
            Geometry frame=new RectangleGeometry(c,id==16?57:13,id==16?57:13);
            if(id==17){
                frame=new RectangleGeometry(R(1597,378,853,912));
                foreach(double x in new[]{1757d,2292d})
                    frame=new CombinedGeometry(GeometryCombineMode.Union,frame,new EllipseGeometry(new Point(x,503),258,258));
            }
            if(id==19)frame=Geometry.Parse("M953,293H2448Q2498,293 2498,350V757Q2498,797 2453,811L2471,940Q2474,1008 2409,1008H986Q923,1008 931,935L946,811Q903,800 903,747V350Q903,293 953,293Z");
            g.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude,frame,new RectangleGeometry(a)));
            ImagePart(surface,c,c,0);
            g.Pop();
            if(id==17||id==18)OpenReels(id==17);else RadioKeys(id);
        }
        g.PushClip(new RectangleGeometry(a));
        Grad(a.X,a.Y,a.Width,a.Height,id==20?"123772":"0D1C23","030508");
        if(!s.Browsing) {
            double u=Math.Min(a.Height/22,a.Width/122);
            double x=a.X+u*2,y=a.Y+a.Height*.12;
            if(id==20 && art!=null){double side=a.Height*.74;g.DrawRectangle(new ImageBrush(art){Stretch=Stretch.UniformToFill},null,R(x,y,side,side));x+=side+12;led="FFDE59";}
            int n=(int)((a.Right-x-6)/(6*u));
            Readout(Title,x,y,u,n);
            if(id==20)led="E4F4FF";
            Pixels(Artist,x,y+u*9,u*.68,Math.Max(8,n-5));
            Pixels(Time(s.Now.Time),a.Right-28*u,y+u*9,u*.68,6);
            double h=a.Bottom-(y+u*15)-3;
            if(h>3){
                if(s.Display==2)Trace(x,y+u*15,a.Right-x-8,h);
                else if(s.Display==1)Progress(x,y+u*15,a.Right-x-8);
                else Bars(x,y+u*15,a.Right-x-8,h,24,6);
            }
        }
        g.Pop();g.Pop();
        for(int j=first;j<Hits.Count;j++)Hits[j].R=PanelBounds(Hits[j].R,c);
    }
    void RadioKeys(int id){
        if(id==16){
            Encoder(1231,491,104);
            SwitchCap("Display",1379,439,39,28);SwitchCap("Source",1379,526,39,29);
            SwitchCap("Equalizer",2128,438,42,32);SwitchCap("Band",2128,524,41,31);
            SwitchCap("Play",2238,413,155,159,0,76);
            SwitchCap("Prev",1239,625,94,26);SwitchCap("Next",2212,625,91,26);
            SwitchCap("Folder",2392,350,53,82);SwitchCap("Mute",1105,350,49,69);
            SwitchCap("Menu",2341,332,43,44,0,21);
            for(int i=0;i<6;i++)SwitchCap("Preset",1460+109*i,630,75,23,i);
        }else if(id==19){
            Encoder(1147,786,108);SwitchCap("Play",2145,693,216,199,0,96);
            SwitchCap("Folder",1064,442,91,37);SwitchCap("Display",1068,522,94,40);
            SwitchCap("Menu",2248,442,90,36);SwitchCap("Equalizer",2237,524,95,37);
            SwitchCap("Prev",1077,642,91,29);SwitchCap("Next",2235,642,91,29);
            SwitchCap("Source",1298,785,57,55,0,28);SwitchCap("Band",2053,785,54,55,0,26);
            SwitchCap("Display",1302,661,76,25);SwitchCap("Equalizer",2024,661,74,25);
            for(int i=0;i<6;i++)SwitchCap("Preset",1376+115*i,878,77,26,i);
            Bars(1534,696,330,36,12,5);
        }else if(id==20){
            Encoder(1378,544,127);
            SwitchCap("Prev",1199,475,48,130);SwitchCap("Next",1511,475,45,130);
            SwitchCap("Play",1322,364,110,45);SwitchCap("Music",1322,683,110,45);
            for(int i=0;i<3;i++)SwitchCap(new[]{"Equalizer","Display","Menu"}[i],966+82*i,530,42,43,0,21);
            SwitchCap("Folder",976,659,62,27);SwitchCap("Source",1155,636,69,55);
            SwitchCap("Band",1534,651,50,55);
        }else if(id==21){
            Encoder(1284,450,102);
            SwitchCap("Display",1171,281,78,47);SwitchCap("Source",1183,564,60,43);
            SwitchCap("Folder",2228,353,58,126);SwitchCap("Music",2325,353,55,126);
            string[] row={"Play","Repeat","Shuffle","Prev","Next","Equalizer","AlbumPrev","AlbumNext"};
            for(int i=0;i<8;i++)SwitchCap(row[i],new[]{1407,1511,1617,1725,1810,1926,2032,2138}[i],562,82,32);
            Control("Menu",2337,548,50,48);
        }else{
            Encoder(1230,437,109);
            Control("Prev",2272,369,63,131);Control("Play",2336,369,78,131);Control("Next",2415,369,62,131);
            Control("Mute",1113,278,54,54);Control("Menu",2151,620,39,36);
            int j=0;
            foreach(int x in new[]{1169,1289,2315,2437})SwitchCap(new[]{"Source","Display","Band","Folder"}[j++],x-23,594,46,46,0,23);
        }
    }
    void OpenReels(bool gold){
        double y=gold?503:565,r=gold?257:280;
        foreach(int x in gold?new[]{1757,2292}:new[]{1565,2170}){
            var rect=R(x-r,y-r,r*2,r*2);
            g.PushTransform(new RotateTransform(rotation,x,y));
            ImagePart(surface,rect,rect,r);
            g.Pop();
        }
        if(gold){
            Encoder(2023,1006,38);
            Encoder(2140,1169,52);Encoder(2318,1169,52);
            Meter(1688,1084,136,68,s.FFT.Left);Meter(1840,1084,136,68,s.FFT.Right);
            Legend(Time(s.Now.Time),1708,954,80,29,16);
            string[] cmds={"Folder","Play","Next","Prev","Next","Stop","Play"};
            for(int i=0;i<7;i++)SwitchCap(cmds[i],new[]{2217,2258,2299,2340,2217,2258,2340}[i],i<4?991:1039,i==5?78:36,36);
            Legend("IN",2219,993,32,32,13);
            Control("Source",1663,999,38,54);Control("Display",1715,1002,98,42);Control("Menu",1844,997,36,50);
            Control("Equalizer",1742,1214,43,43);Control("Bass",1807,1214,37,43);
            Control("Curve",1862,1214,47,43);Control("Stage",1927,1214,36,43);
            Control("Mute",1969,1214,33,43);Control("Shuffle",2007,1214,33,43);Control("Repeat",2045,1214,33,43);
            Logo(1932,388,182);
        }else{
            Grad(1125,226,420,24,"EEECEA","C4C1BB");
            Text("STERIODECK   /   OPEN REEL    •    STEREO",1140,226,16,"222222");
            Legend(Time(s.Now.Time),2314,819,111,42,22);
            Encoder(1449,1056,33);
            for(int i=0;i<3;i++)SwitchCap(new[]{"Prev","Play","Next"}[i],1786+52*i,850,49,31);
            SwitchCap("Folder",2132,949,57,27);SwitchCap("Menu",2215,949,60,27);
            Legend("LOAD",2133,950,55,25,13);Legend("SET",2216,950,58,25,13);
            Control("Source",1418,1143,61,62);Control("Display",2208,992,136,130);
            Control("Shuffle",2130,1136,64,28);Control("Stop",2214,1136,185,28);
            for(int i=0;i<3;i++){
                double x=1138+i*94;
                Box(x-32,945,64,266,"D3D2D1",5);Box(x-4,951,8,250,"1D1D1E",3);
                Grad(x-29,951+228*(12-s.Local.Dsp.Gain[i*5])/24,58,26,"737476","090A0B",3);
                Bind("Gain",x-30,951,60,250,i*5);
            }
            Bars(1148,345,104,94,9,14);
        }
    }
    void Meter(double x,double y,double w,double h,double amp){
        g.PushTransform(new MatrixTransform(w/200,0,0,h/100,x,y));
        Grad(0,0,200,100,"BA7640","FFE6A9",5);
        for(int i=0;i<=30;i++){
            g.PushTransform(new RotateTransform(-52+i*3.45,100,103));
            Line(100,17,100,i%5==0?32:23,i>23?"BD331D":"452922",2);
            g.Pop();
        }
        Text("−20    −10      0    +3",23,3,11,"35201C",160,true);
        Text("VU",77,53,16,"462419",46,true);
        g.PushTransform(new RotateTransform(-52+101*Math.Min(1,Math.Sqrt(Math.Max(0,amp))),100,103));
        Line(100,97,100,14,"331B16",2);g.Pop();
        Box(75,91,50,9,"241512",4);g.Pop();
    }
    void Cassette(){
        Grad(0,0,1800,880,"99958E","222222",34);
        Grad(12,12,1776,852,"343537","121213",28);
        for(int i=0;i<2;i++)Grad(18+i*1715,15,49,846,"784124","371D12",10);
        Grad(77,22,1646,832,"F4F1E7","898680",12);
        for(int i=0;i<265;i++)Line(80,34+i*3,1720,34+i*3,"12695850",1);
        Logo(128,56,392);
        Text("STEREO CASSETTE DECK    /    C–90",575,58,24,"342F2D");
        Text("DOLBY NR     •     TYPE II     /     CrO₂",1150,58,23,"342F2D");
        Box(124,119,882,557,"171719",22,"797775");
        Grad(143,135,843,522,"3D3B3A","060607",20);
        Box(209,166,719,351,"0C0D0D",27,"8B8A86");
        Grad(226,180,685,316,"353433","101010",20);
        Grad(251,204,635,251,"FAE7B0","DCB078",18);
        Text("A     /     STERIODECK                                 C90",276,211,30,"382E26");
        Box(251,254,635,16,"BC4421");Box(251,274,635,7,"E78229");
        Box(285,294,567,138,"181719",69);
        double q=s.Now.Duration>0?Shell.Clamp(s.Now.Time/s.Now.Duration):.5;
        for(int j=0;j<2;j++){
            double x=381+373*j;
            g.PushClip(new RectangleGeometry(R(291,298,554,130),65,65));
            Dot(x,363,Math.Sqrt(3100+14700*(j==0?1-q:q)),"493023");
            g.Pop();
            Dot(x,363,56,"C7C4B6");Dot(x,363,43,"131517");
            g.PushTransform(new RotateTransform(rotation,x,363));
            for(int i=0;i<6;i++){g.PushTransform(new RotateTransform(60*i,x,363));Box(x-6,316,12,21,"F3F0DC",2);g.Pop();}
            g.Pop();Dot(x,363,13,"797770");
        }
        for(int j=0;j<4;j++)Dot(237+665*(j%2),191+292*(j/2),6,"848178");
        Box(1037,119,636,211,"151414",16);
        Meter(1057,136,282,171,s.FFT.Left);Meter(1366,136,282,171,s.FFT.Right);
        for(int i=0;i<2;i++){
            double x=1192+i*326;
            Text(i==0?"OUTPUT LEVEL":"BALANCE",x-115,367,22,"1F1E1A",230,true);
            Dot(x,544,128,"171716");Dot(x,544,119,"7F7C77");Dot(x,544,113,"EEEBE3");
            for(int j=0;j<30;j++)Dot(x,544,110-j*3,j%2==0?"C5C3BD":"B8B6AF");
            double z=(i==0?-140+280*MeterLevel:s.Local.Dsp.Balance*140)*Math.PI/180;
            Line(x+Math.Sin(z)*74,544-Math.Cos(z)*74,x+Math.Sin(z)*108,544-Math.Cos(z)*108,"212123",7);
            if(i==0)Dial(x,544,120);else Bind("Balance",x-120,424,240,240);
        }
        string[] commands={"EjectTape","Prev","Stop","Play","Next","PauseOnly","Display","Equalizer","Menu"};
        string[] labels={"⏏  EJECT","◀◀","■  STOP","▶  PLAY","▶▶","Ⅱ  PAUSE","DISP","EQ","SET"};
        for(int i=0;i<9;i++){
            double x=125+173*i;
            bool down=(pressed!=null && pressed.Name==commands[i] && Math.Abs(pressed.R.X-x)<1)||(i==3&&s.Now.Playing);
            Box(x,700,168,122,"0D0C0B",8);
            Grad(x+5,down?717:706,158,down?96:90,"FCF9F2","9D9B98",5);
            Text(labels[i],x+5,down?751:733,23,"161513",158,true);
            if(!down)Grad(x+5,796,158,18,"74716B","403F3D",3);
            if(i==3)Dot(x+82,719,5,s.Now.Playing?"25E787":"285942");
            Control(commands[i],x,700,168,122);
        }
    }
}
