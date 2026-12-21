using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Linq;
using System.Windows.Forms;

class CodecSetup {
    const string Url = "https://github.com/defisym/FFmpeg-Builds-Win32/releases/download/autobuild-2026-12-20-17-02/ffmpeg-n7.1.6-12-gc9651e82df-win32-lgpl-7.1.zip";
    const string Archive = "7D90A32A4E837B27AD1A91F4CA1888D597040A6B767E53C98EDAF9BA3F62DB00";
    const string Binary = "78DD11B0C0969ECD4DE263DDA1A154C9FA00761419CC4BFF039C1BD5B6D5E830";
    static bool Match(string path,string expected){
        using(var input=File.OpenRead(path))
        using(var sha=SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","")==expected;
    }
    static int Main(string[] args){
        string output=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ffmpeg.exe");
        string temp=Path.GetTempFileName(), staging=output+"."+Guid.NewGuid().ToString("N");
        try{
            if(File.Exists(output)&&Match(output,Binary))return 0;
            string zip=temp;
            if(args.Length==2&&args[0]=="--archive")zip=args[1];
            else {
                ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
                using(var client=new WebClient()){
                    client.Headers["User-Agent"]="Steriodeck-Setup/0.8";
                    client.DownloadFile(Url,temp);
                }
            }
            if(!Match(zip,Archive))throw new InvalidDataException("Unexpected package checksum.");
            using(var archive=ZipFile.OpenRead(zip))
                archive.Entries.Single(e=>e.FullName.EndsWith("/bin/ffmpeg.exe")).ExtractToFile(staging);
            if(!Match(staging,Binary))throw new InvalidDataException("Unexpected codec checksum.");
            if(File.Exists(output))File.Replace(staging,output,null);
            else File.Move(staging,output);
            return 0;
        } catch(Exception ex){
            if(!args.Contains("--quiet"))MessageBox.Show("The optional FFmpeg download failed. "+ex.Message+"\nRun CodecSetup.exe again or select a local FFmpeg build in Settings.","Steriodeck");
            return 1;
        }finally{File.Delete(temp);File.Delete(staging);}
    }
}
