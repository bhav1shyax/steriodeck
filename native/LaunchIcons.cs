using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
partial class PanelView {
    readonly Dictionary<string,Geometry> symbols=new Dictionary<string,Geometry>();
    void PathIcon(string path,string color){
        Geometry geom;
        if(!symbols.TryGetValue(path,out geom)){geom=Geometry.Parse(path);geom.Freeze();symbols[path]=geom;}
        g.DrawGeometry(C(color),null,geom);
    }
    void LauncherArt(string name,double x,double y,double size){
        g.PushTransform(new TranslateTransform(x-size/2,y-size/2));
        g.PushTransform(new ScaleTransform(size/100,size/100));
        string ink=IsApple?"FFFFFF":"1456C2";
        if(!IsApple)Dot(50,50,50,"F3F7FF");
        switch(name){
        case "Browser":
            if(IsApple){
                Box(0,0,100,100,"FFFFFF",23);Dot(50,50,44,"0F93F6");
                for(int i=0;i<36;i++){
                    double a=i*Math.PI/18,r=i%3==0?33:37;
                    Line(50+r*Math.Cos(a),50+r*Math.Sin(a),50+41*Math.Cos(a),50+41*Math.Sin(a),"C9F7FF",1);
                }
                PathIcon("M44 44 L78 22 56 56 Z","FF3939");PathIcon("M44 44 L22 78 56 56 Z","FFFFFF");
            }else{
                Dot(50,50,39,"32A853");
                PathIcon("M16 31 A39 39 0 0 1 84 31 H50 L34 60Z","EA4335");
                PathIcon("M50 31 H84 A39 39 0 0 1 50 89 L68 54Z","FBBC04");
                Dot(50,50,19,"FFFFFF");Dot(50,50,15,"4285F4");
            }
            break;
        case "Calendar":
            Box(8,8,84,84,"FFFFFF",IsApple?15:6);
            Text(DateTime.Now.ToString("ddd").ToUpperInvariant(),10,12,16,IsApple?"ED4234":"2463CC",80,true);
            Text(DateTime.Now.Day.ToString(),10,26,47,IsApple?"161718":"2168CA",80,true);
            if(!IsApple){Box(16,78,68,6,"34A853");Box(78,22,6,54,"FBBC04");Box(16,16,68,6,"4285F4");}
            break;
        case "Phone":PathIcon("M24 17 Q30 13 34 21 L43 36 Q45 40 38 46 Q46 58 56 62 L63 56 Q66 54 71 58 L83 67 Q88 71 80 80 C66 95 5 44 18 23Z",ink);break;
        case "Messages":
            g.DrawEllipse(C(ink),null,new Point(50,47),34,28);
            PathIcon("M28 62 L21 81 52 69Z",ink);
            if(!IsApple){Box(31,40,39,4,"FFFFFF",2);Box(31,50,27,4,"FFFFFF",2);}
            break;
        case "Apple Music":case "Music":
            if(!IsApple){Dot(50,50,38,"ED3853");ink="FFFFFF";}
            PathIcon("M32 29 L75 19 V65 H69 V36 L38 43 V71 H32Z",ink);
            g.DrawEllipse(C(ink),null,new Point(26,71),12,9);
            g.DrawEllipse(C(ink),null,new Point(63,65),12,9);break;
        case "Maps":
            if(IsApple){Box(0,0,100,100,"DCF1CA",23);Line(5,32,95,67,"FFFFFF",13);Line(19,90,75,3,"FFBA34",10);Dot(50,50,26,"FFFFFF");Dot(50,50,23,"1885F9");PathIcon("M50 32 L63 64 50 57 37 64Z","FFFFFF");}
            else{PathIcon("M50 89 C47 75 22 55 22 40 A28 28 0 0 1 78 40 C78 54 55 78 50 89Z","34A853");PathIcon("M22 40 A28 28 0 0 1 70 20 L29 60Z","EA4335");PathIcon("M23 33 L40 51 31 62 Q20 49 23 33","FBBC04");Dot(50,40,12,"4285F4");}
            break;
        case "Clock":
            Dot(50,50,44,IsApple?"FFFFFF":"C5D9FF");
            for(int i=0;i<12;i++)Dot(50+38*Math.Sin(i*Math.PI/6),50+38*Math.Cos(i*Math.PI/6),1.8,"192133");
            var now=DateTime.Now;
            foreach(double hand in new[]{now.Hour/12.0+now.Minute/720.0,now.Minute/60.0}){
                double len=hand==now.Minute/60.0?33:22;
                Line(50,50,50+len*Math.Sin(hand*2*Math.PI),50-len*Math.Cos(hand*2*Math.PI),"152038",4);
            }
            Dot(50,50,4,"FF5739");break;
        case "Weather":
            Dot(62,38,19,"FFC331");string cloud=IsApple?"FFFFFF":"5497FB";
            Dot(28,59,14,cloud);Dot(44,50,19,cloud);Dot(65,58,15,cloud);Box(28,57,37,16,cloud);break;
        case "Settings":
            for(int i=0;i<12;i++){
                g.PushTransform(new RotateTransform(i*30,50,50));
                Box(45,12,10,16,ink,2);g.Pop();
            }
            g.DrawEllipse(null,new Pen(C(ink),12),new Point(50,50),24,24);
            Dot(50,50,9,ink);break;
        case "Video":Box(17,27,66,46,ink,10);PathIcon("M43 37 L64 50 43 63Z",IsApple?"ED3352":"FFFFFF");break;
        case "Podcasts":case "Assistant":
            for(int j=0;j<5;j++){double len=62-Math.Abs(j-2)*20;Box(17+j*14,50-len/2,9,len,IsApple?ink:new[]{"4285F4","EA4335","FBBC04","34A853","4285F4"}[j],5);}break;
        case "Audiobooks":PathIcon("M15 24 Q34 20 47 30 V79 Q32 69 15 73Z M85 24 Q66 20 53 30 V79 Q68 69 85 73Z",IsApple?ink:"F59D24");break;
        case "Alerts":PathIcon("M19 71 Q29 61 29 43 A21 21 0 0 1 71 43 Q71 61 81 71Z",ink);Dot(50,78,7,ink);break;
        case "Dashboard":for(int j=0;j<4;j++)Box(19+34*(j%2),19+34*(j/2),28,28,ink,6);break;
        default:PathIcon("M15 26 H42 L50 34 H85 V76 H15Z",ink);break;
        }
        g.Pop();g.Pop();
    }
}
