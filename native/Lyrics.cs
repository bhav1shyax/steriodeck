using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

internal sealed class Lyrics {
    internal class Cue {
        public double Time;
        public string Words;
    }
    internal sealed class Result {
        public string syncedLyrics {get;set;}
        public string trackName {get;set;}
        public string artistName {get;set;}
        public double duration {get;set;}
    }
    static readonly Regex stamp=new Regex(@"\[(\d{1,4}):([0-5]\d)(?:[.:](\d{1,3}))?\]");
    internal static Cue[] Parse(string data){
        var list=new List<Cue>();
        if(String.IsNullOrEmpty(data)||data.Length>1000000)return list.ToArray();
        var offset=Regex.Match(data,@"(?i)\[offset:\s*([+-]?\d{1,7})\]");
        double shift=offset.Success?int.Parse(offset.Groups[1].Value)*.001:0;
        foreach(var row in data.Split('\n')){
            if(row.Length>4096)continue;
            var marks=stamp.Matches(row);
            if(marks.Count==0)continue;
            var words=Regex.Replace(stamp.Replace(row,""),@"<\d+:\d+[.]\d+>","").Trim();
            words=Regex.Replace(words,@"(?i)^v[0-9]{1,2}:\s*","");
            foreach(Match m in marks){
                double time=60*int.Parse(m.Groups[1].Value)+int.Parse(m.Groups[2].Value)+
                    .001*int.Parse(m.Groups[3].Value.PadRight(3,'0'))-shift;
                list.Add(new Cue{Time=time,Words=words});
            }
        }
        return list.OrderBy(c=>c.Time).ToArray();
    }
    internal Cue[] Lines=new Cue[0];
    internal string Status="Waiting for a track";
    string key="";
    CancellationTokenSource request;
    internal void Clear(){
        if(request!=null){request.Cancel();request.Dispose();request=null;}
        key=""; Lines=new Cue[0];Status="Waiting for a track";
    }
    internal int At(double seconds){
        int lo=0,hi=Lines.Length;
        while(lo<hi){int mid=(lo+hi)/2;if(Lines[mid].Time<=seconds)lo=mid+1;else hi=mid;}
        return lo-1;
    }
    static string Clean(string input){
        return Regex.Replace(input??"",@"(?i)\s*(?:-\s*topic|\((?:official\s+)?(?:music\s+)?(?:audio|video|lyrics?)\)|\[(?:official\s+)?(?:audio|video|lyrics?)\])\s*$","").Trim();
    }
    static string Normal(string v){return Regex.Replace(Clean(v).ToLowerInvariant(),@"[^\p{L}\p{N}]","");}
    internal static bool MatchTrack(Result hit,string title,string artist,double duration){
        return hit!=null && Normal(artist)!="" && Normal(title)!="" && Normal(hit.artistName)==Normal(artist)
            && Normal(hit.trackName)==Normal(title) && (duration<=0||Math.Abs(hit.duration-duration)<=3);
    }
    internal static Result FindRecording(Result[] hits,string title,string artist,int duration){
        if(hits==null||Normal(title)=="")return null;
        var valid=hits.Where(h=>h!=null && !String.IsNullOrWhiteSpace(h.syncedLyrics) &&
            (artist!=""?MatchTrack(h,title,artist,duration):
            duration>0 && Normal(h.trackName)==Normal(title) && Math.Abs(h.duration-duration)<=2)).ToArray();
        if(artist=="" && valid.Length!=1)return null;
        return valid.OrderBy(h=>Math.Abs(h.duration-duration)).FirstOrDefault();
    }
    internal async void Update(Track track,string file,bool online){
        string title=track.Title??"",artist=track.Artist??"";
        int duration=(int)Math.Round(track.Duration);
        string next=String.Join("\n",file,title,artist,duration.ToString(),online.ToString());
        if(key==next)return;
        Clear();key=next;
        if(title=="" && file=="")return;
        request=new CancellationTokenSource();
        var token=request.Token;
        Status="Finding synced lyrics…";
        try{
            if(file!=""){
                var local=await Task.Run(()=>{
                    try{
                        var path=Path.ChangeExtension(file,".lrc");
                        if(File.Exists(path)&&new FileInfo(path).Length<1000000){
                            var lines=Parse(File.ReadAllText(path));
                            if(lines.Length>0)return lines;
                        }
                        using(var f=TagLib.File.Create(file)){
                            var tag=f.GetTag(TagLib.TagTypes.Id3v2) as TagLib.Id3v2.Tag;
                            if(tag!=null)foreach(var frame in tag.GetFrames<TagLib.Id3v2.SynchronisedLyricsFrame>()){
                                if(frame.Type!=TagLib.Id3v2.SynchedTextType.Lyrics||frame.Format!=TagLib.Id3v2.TimestampFormat.AbsoluteMilliseconds||frame.Text==null)continue;
                                if(frame.Text.Length>0)return frame.Text.Select(t=>new Cue{Time=t.Time*.001,Words=(t.Text??"").Trim()}).OrderBy(t=>t.Time).ToArray();
                            }
                            return Parse(f.Tag.Lyrics);
                        }
                    }catch(Exception){return new Cue[0];}
                });
                if(token.IsCancellationRequested)return;
                if(local.Length>0){Lines=local;return;}
            }
            if(!online){Status="No timed lyrics · F7 for online lookup";return;}
            title=Clean(title);artist=Clean(artist);
            var split=title.IndexOf(" - ",StringComparison.Ordinal);
            if(split>0&&(artist==""||Normal(artist)==Normal(title.Substring(0,split)))){
                artist=title.Substring(0,split);title=title.Substring(split+3);
            }
            if(title==""||artist==""&&duration<=0){Status="Waiting for artist or duration";return;}
            await Task.Delay(500,token);
            using(var client=new WebClient()){
                client.Encoding=Encoding.UTF8;
                client.Headers[HttpRequestHeader.UserAgent]="Steriodeck/0.11.0 (https://github.com/bhav1shyax/steriodeck)";
                string url="https://lrclib.net/api/get?track_name="+Uri.EscapeDataString(title)+"&artist_name="+Uri.EscapeDataString(artist);
                if(duration>0)url+="&duration="+duration;
                using(token.Register(client.CancelAsync)){
                    var parser=new JavaScriptSerializer();
                    if(artist!=""){
                        try{
                            var json=await client.DownloadStringTaskAsync(url);
                            if(token.IsCancellationRequested)return;
                            var hit=parser.Deserialize<Result>(json);
                            if(MatchTrack(hit,title,artist,duration))Lines=Parse(hit.syncedLyrics);
                        }catch(WebException ex){
                            var response=ex.Response as HttpWebResponse;
                            if(response==null||response.StatusCode!=HttpStatusCode.NotFound)throw;
                            response.Dispose();
                        }
                    }
                    if(token.IsCancellationRequested||Lines.Length>0)return;
                    var query="https://lrclib.net/api/search?track_name="+Uri.EscapeDataString(title);
                    if(artist!="")query+="&artist_name="+Uri.EscapeDataString(artist);
                    var results=parser.Deserialize<Result[]>(await client.DownloadStringTaskAsync(query));
                    if(token.IsCancellationRequested)return;
                    var candidate=FindRecording(results,title,artist,duration);
                    if(candidate!=null)Lines=Parse(candidate.syncedLyrics);
                    Status="No matching synced lyrics";
                }
            }
        }catch(Exception ex){
            if(!token.IsCancellationRequested){
                var web=ex as WebException;
                var response=web==null?null:web.Response as HttpWebResponse;
                Status=response!=null&&response.StatusCode==HttpStatusCode.NotFound?"No matching synced lyrics":"Lyrics offline · reopen to retry";
            }
        }
    }
}
