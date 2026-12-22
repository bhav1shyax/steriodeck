using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;

class Lite : Form {
    [DllImport("winmm.dll",CharSet=CharSet.Unicode)]
    static extern int mciSendString(string command,System.Text.StringBuilder result,int size,IntPtr callback);
    readonly List<string> queue=new List<string>();
    readonly Label title=new Label();
    readonly TrackBar volume=new TrackBar();
    readonly Timer poll=new Timer();
    readonly string location=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"last-folder.txt");
    int index;
    bool paused,playing;
    static string Query(string key){
        var value=new System.Text.StringBuilder(96);
        mciSendString("status deck "+key,value,96,IntPtr.Zero);
        return value.ToString();
    }
    static bool Send(string cmd){return mciSendString(cmd,null,0,IntPtr.Zero)==0;}
    void LoadFolder(string folder){
        var files=new List<string>();
        foreach(string ext in new[]{"*.mp3","*.wav"})files.AddRange(Directory.GetFiles(folder,ext));
        if(files.Count==0){MessageBox.Show("Choose a folder with MP3 or WAV tracks.");return;}
        Send("close deck");playing=paused=false;
        files.Sort();queue.Clear();queue.AddRange(files);index=0;title.Text=Path.GetFileName(files[0]);
        try{File.WriteAllText(location,folder);}catch(Exception){}
    }
    void Start(int n){
        if(queue.Count==0){Pick();return;}
        Send("close deck");index=(n+queue.Count)%queue.Count;
        playing=Send("open \""+queue[index]+"\" alias deck")&&Send("play deck");
        paused=false;
        SetVolume();title.Text=(playing?"":"Cannot play  ")+Path.GetFileName(queue[index]);
    }
    void Pick(){
        try{using(var f=new FolderBrowserDialog())if(f.ShowDialog()==DialogResult.OK)LoadFolder(f.SelectedPath);}
        catch(Exception e){MessageBox.Show(e.Message);}
    }
    void SetVolume(){Send("setaudio deck volume to "+volume.Value);}
    void AddKey(string label,int n,MethodInvoker act){
        var b=new Button();b.Text=label;b.SetBounds(16+n*98,117,94,37);
        b.FlatStyle=FlatStyle.Flat;b.BackColor=Color.FromArgb(37,40,44);b.ForeColor=Color.LightSkyBlue;
        b.Click+=delegate{act();};Controls.Add(b);
    }
    Lite(){
        Text="Steriodeck Lite";FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        ClientSize=new Size(620,170);BackColor=Color.FromArgb(18,20,22);
        var logo=new Label();logo.Text="STERIODECK     /     LITE";logo.Font=new Font("Segoe UI",11,FontStyle.Bold|FontStyle.Italic);
        logo.SetBounds(14,9,400,25);logo.ForeColor=Color.Silver;Controls.Add(logo);
        title.SetBounds(16,39,585,64);title.BackColor=Color.FromArgb(3,13,23);title.ForeColor=Color.LightSkyBlue;
        title.Font=new Font("Consolas",15);title.TextAlign=ContentAlignment.MiddleLeft;title.AutoEllipsis=true;
        title.Text="OPEN A MUSIC FOLDER";Controls.Add(title);
        AddKey("Folder",0,Pick);AddKey("Previous",1,delegate{Start(index-1);});
        AddKey("Play / Pause",2,delegate{
            if(!playing)Start(index);
            else if(Send((paused?"resume":"pause")+" deck"))paused=!paused;
        });
        AddKey("Next",3,delegate{Start(index+1);});
        volume.Maximum=1000;volume.Value=650;volume.SetBounds(412,117,187,36);
        volume.ValueChanged+=delegate{SetVolume();};Controls.Add(volume);
        poll.Interval=500;poll.Tick+=delegate{if(playing&&!paused&&Query("mode")=="stopped")Start(index+1);};poll.Start();
        FormClosed+=delegate{poll.Stop();Send("close deck");};
        try{if(File.Exists(location))LoadFolder(File.ReadAllText(location));}catch(Exception){}
    }
    [STAThread] static void Main(string[] args){
        Application.EnableVisualStyles();
        using(var f=new Lite()){if(args.Length==0)Application.Run(f);}
    }
}
