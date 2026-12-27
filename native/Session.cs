using System;
using System.IO;
using System.Media;
using System.Windows;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using NAudio.Wave;

partial class PanelView {
    internal BitmapSource customPaper;
    string path="";
    internal string[] SavePaper(){
        return new[]{path,ios.Paper.ToString(),auto.Paper.ToString(),ios.Appearance.ToString(),auto.Appearance.ToString()};
    }
    internal void RestorePaper(string[] v){
        if(v.Length<5)return;
        ios.Paper=Math.Abs(int.Parse(v[1])%4);auto.Paper=Math.Abs(int.Parse(v[2])%4);
        ios.Appearance=Math.Abs(int.Parse(v[3])%3);auto.Appearance=Math.Abs(int.Parse(v[4])%3);
        if(File.Exists(v[0]))SetPaper(v[0]);
    }
    internal void SetPaper(string file){
        var picture=file==""?null:Program.Bitmap(File.ReadAllBytes(file),1600);
        if(file!="" && picture==null){s.Note("INVALID WALLPAPER");return;}
        path=file;customPaper=picture;InvalidateVisual();
    }
}
partial class Shell {
    bool KeysOn=true,ExitOn=true;
    void PickWallpaper(){
        var d=new Microsoft.Win32.OpenFileDialog{Filter="Wallpaper|*.jpg;*.jpeg;*.png;*.bmp"};
        if(d.ShowDialog(this)!=true)return;
        try{
            Directory.CreateDirectory(Program.Data);
            string dest=Path.Combine(Program.Data,"wallpaper.bin");
            File.Copy(d.FileName,dest,true);
            panel.SetPaper(dest);
        }catch(Exception ex){Note(ex.Message);}
    }
    internal void KeySound(){
        if(!KeysOn||Testing)return;
        int id=Face;
        Task.Run(()=>{
            try{
                int count=1500+id*37;
                using(var mem=new MemoryStream()){
                    using(var w=new WaveFileWriter(new NAudio.Utils.IgnoreDisposeStream(mem),new WaveFormat(44100,16,1))){
                        for(int i=0;i<count;i++){
                            double t=i/44100.0,k=1-i/(double)count;
                            double angle=2*Math.PI*t*(680+id*87);
                            w.WriteSample((float)(.064*k*k*(Math.Sin(angle)+.24*Math.Sin(angle*(2+id%3)))+.08*Math.Exp(-t*420)*Math.Sin(460*t)));
                        }
                    }
                    mem.Position=0;
                    using(var p=new SoundPlayer(mem))p.PlaySync();
                }
            }catch(Exception){}
        });
    }
    async Task RestoreSession(){
        if(Testing)return;
        try{
            string file=Path.Combine(Program.Data,"session.txt");
            if(!File.Exists(file))return;
            var a=File.ReadAllLines(file);
            if(a.Length<16)return;
            Local.Shuffle=a[3]=="True";Local.Repeat=a[4]=="True";KeysOn=a[5]=="True";ExitOn=a[6]=="True";
            Local.Crossfade=a[7]=="True";
            int sec;
            if(a.Length>17 && int.TryParse(a[17],out sec))Local.FadeSeconds=Math.Max(0,Math.Min(30,sec));
            FineBands=a[8]=="True";
            panel.RestorePaper(new[]{a[9],a[10],a[11],a[12],a[13]});
            if(Face==11||Skin==1)Scene=Math.Abs(int.Parse(a[14])%3);
            FlipOpen=a[15]=="True" && Skin==1;
            if(a.Length>16)foreach(string x in a[16].Split('|'))if(x!="")stars.Add(x);
            if(a[0]=="")return;
            Folder=a[0];
            var files=await Task.Run(()=>Local.Scan(a[0]));
            if(closed||files.Count==0||Folder!=a[0]||loading)return;
            Local.Files=files;Local.Index=Math.Max(0,files.IndexOf(a[1]));
            if(a[2]=="True"){
                IsLocal=true;Local.Load(Local.Index,false);
            }
        }catch(Exception e){Note(e.Message);}
    }
    void EndSession(object sender,System.ComponentModel.CancelEventArgs e){
        Local.EndTail();
        if(Testing)return;
        try{
            Directory.CreateDirectory(Program.Data);
            var a=panel.SavePaper();
            File.WriteAllLines(Path.Combine(Program.Data,"session.txt"),new[]{
                Folder,Local.Files.Count>Local.Index&&Local.Index>=0?Local.Files[Local.Index]:"",IsLocal.ToString(),
                Local.Shuffle.ToString(),Local.Repeat.ToString(),KeysOn.ToString(),ExitOn.ToString(),
                Local.Crossfade.ToString(),FineBands.ToString(),a[0],a[1],a[2],a[3],a[4],Scene.ToString(),FlipOpen.ToString(),String.Join("|",stars),Local.FadeSeconds.ToString()});
        }catch(Exception){}
        CloseMedia();
        if(ExitOn)Program.PlayExit=true;
    }
}
class Envelope:ISampleProvider {
    readonly ISampleProvider source;
    double gain;
    volatile float target,step;
    public Envelope(ISampleProvider input){source=input;}
    public WaveFormat WaveFormat{get{return source.WaveFormat;}}
    public void To(float value,float seconds){
        step=(float)(Math.Max(.0001,Math.Abs(value-System.Threading.Volatile.Read(ref gain)))/Math.Max(1,WaveFormat.SampleRate*WaveFormat.Channels*seconds));target=value;
    }
    public int Read(float[] b,int offset,int count){
        int n=source.Read(b,offset,count);
        double goal=target,delta=step;
        for(int i=offset;i<offset+n;i++){
            gain+=Math.Max(-delta,Math.Min(delta,goal-gain));b[i]*=(float)gain;
        }
        return n;
    }
}
partial class Local {
    internal int FadeSeconds=10;
    internal bool Crossfade {get{return FadeSeconds>0;} set{FadeSeconds=value?10:0;}}
    AudioFileReader outgoing;
    internal float FadeLength(double duration){return (float)Math.Min(FadeSeconds,Math.Max(0,duration*.45));}
    Envelope envelope,oldGain;
    Action cleanup;
    internal bool Overlapping{get{return cleanup!=null;}}
    bool pausing;
    int fadeToken;
    internal void EndTail(){if(cleanup!=null)cleanup();cleanup=null;oldGain=null;outgoing=null;}
    void Overlap(){
        EndTail();
        var p=player;var r=reader;var ep=Endpoint;var temp=decoded;
        outgoing=reader;
        oldGain=envelope;player=null;reader=null;Endpoint=null;decoded=null;
        cleanup=()=>{p.Dispose();r.Dispose();ep.Dispose();if(temp!=null)try{File.Delete(temp);}catch(IOException){}};
    }
    async void StartFade(){
        ++fadeToken;pausing=false;
        var previous=cleanup;
        float remaining=outgoing==null?0:(float)Math.Max(0,(outgoing.TotalTime-outgoing.CurrentTime).TotalSeconds);
        float seconds=Math.Min(remaining,FadeLength(Current.Duration));
        if(previous!=null && seconds<.05f){EndTail();previous=null;}
        if(oldGain!=null)oldGain.To(0,seconds);
        envelope.To(1,previous==null?.24f:seconds);player.Play();
        if(previous!=null){
            await Task.Delay((int)(seconds*1000)+100);
            if(cleanup==previous)EndTail();
        }
    }
    async void FadePause(){
        if(player==null)return;
        var p=player;
        int seq=++fadeToken;pausing=true;
        envelope.To(0,.16f);await Task.Delay(215);
        if(seq==fadeToken && player==p){p.Pause();pausing=false;}
    }
}
