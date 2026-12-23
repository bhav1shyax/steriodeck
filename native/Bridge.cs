using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
#if !LEGACY
using Windows.Media.Control;
using Windows.Storage.Streams;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Status = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus;

#endif
class Track
{
    public string Title = "", Artist = "", Album = "", Source = "";
    public byte[] Art;
    public double Time, Duration;
    internal long TimelineStart;
    internal double Rate=1;
    internal double Position {
        get {
            if(!Playing||Duration<=0||TimelineStart==0)return Time;
            return Math.Min(Duration,Time+Rate*Math.Min(1.2,(System.Diagnostics.Stopwatch.GetTimestamp()-TimelineStart)/(double)System.Diagnostics.Stopwatch.Frequency));
        }
    }
    public bool Playing, CanPlay, CanNext, CanPrev, CanSeek;
    public bool Shuffle, Repeat, CanShuffle, CanRepeat;
}
#if LEGACY
class Bridge{
 public Track Current = new Track{CanNext=true,CanPrev=true,CanPlay=true,Source="System audio"};
 public string Error="";
 public bool Select(string name){return false;}
 public Task Poll(){return Task.FromResult(true);}
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern void keybd_event(byte code,byte scan,uint flags,UIntPtr extra);
 public Task<bool> Send(string cmd,double fraction){
 byte key=(byte)(cmd=="Play"?179:cmd=="Next"?176:cmd=="Prev"?177:0);
 if(key!=0){keybd_event(key,0,0,UIntPtr.Zero);keybd_event(key,0,2,UIntPtr.Zero);}
 return Task.FromResult(key!=0);}
}
#else
class Bridge
{
    GlobalSystemMediaTransportControlsSessionManager manager;
    Session session;
    public Track Current = new Track();
    public string Error = "";
    bool polling;
    string preferred = "";
    public bool Select(string name)
    {
        try
        {
            var key = name.ToUpperInvariant().Replace("YT MUSIC", "YOUTUBE MUSIC");
            if (key != "" &&
                (manager == null ||
                 !manager.GetSessions().Any(x => PanelView.SourceLabel(x.SourceAppUserModelId) == key)))
                return false;
            preferred = key;
            session = null;
            Current = new Track();
            return true;
        }
        catch
        {
            return false;
        }
    }
    DateTime lastArt;
    public async Task Poll()
    {
        if (polling)
            return;
        polling = true;
        try
        {
            if (manager == null)
                manager = await System.WindowsRuntimeSystemExtensions.AsTask(
                    GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
            Session next = manager.GetCurrentSession();
            if (next == null || next.GetPlaybackInfo().PlaybackStatus != Status.Playing)
                next = manager.GetSessions().FirstOrDefault(s => s.GetPlaybackInfo().PlaybackStatus ==
                                                                 Status.Playing) ??
                       next;
            if (preferred != "")
                next = manager.GetSessions().FirstOrDefault(
                    x => PanelView.SourceLabel(x.SourceAppUserModelId) == preferred);
            session = next;
            if (next == null)
            {
                Current = new Track();
                Error = "";
                return;
            }
            var info = next.GetPlaybackInfo();
            var control = info.Controls;
            var t = next.GetTimelineProperties();
            var meta = await next.TryGetMediaPropertiesAsync();
            var v =
                new Track { Source = next.SourceAppUserModelId,
                            Playing = info.PlaybackStatus == Status.Playing,
                            CanShuffle = control.IsShuffleEnabled,
                            CanRepeat = control.IsRepeatEnabled,
                            Shuffle = info.IsShuffleActive ?? false,
                            Repeat = info.AutoRepeatMode == Windows.Media.MediaPlaybackAutoRepeatMode.Track,
                            CanPlay = control.IsPlayPauseToggleEnabled ||
                                      (info.PlaybackStatus == Status.Playing ? control.IsPauseEnabled
                                                                             : control.IsPlayEnabled),
                            CanNext = control.IsNextEnabled,
                            CanPrev = control.IsPreviousEnabled,
                            CanSeek = control.IsPlaybackPositionEnabled,
                            Duration = (t.EndTime - t.StartTime).TotalSeconds,
                            Time = (t.Position - t.StartTime).TotalSeconds };
            if (v.Playing && t.LastUpdatedTime.Year > 2000 && v.Duration > 0)
                v.Time += Math.Max(0, (DateTimeOffset.Now - t.LastUpdatedTime).TotalSeconds) *
                          (info.PlaybackRate ?? 1);
            v.Time = Math.Max(0, Math.Min(v.Duration, v.Time));
            v.TimelineStart=System.Diagnostics.Stopwatch.GetTimestamp();v.Rate=info.PlaybackRate??1;
            if (meta != null)
            {
                v.Title = meta.Title ?? "";
                v.Artist = meta.Artist ?? "";
                v.Album = meta.AlbumTitle ?? "";
                if (v.Source == Current.Source && v.Title == Current.Title && v.Album == Current.Album &&
                    v.Artist == Current.Artist && (DateTime.UtcNow - lastArt).TotalSeconds < 15)
                    v.Art = Current.Art;
                else if (meta.Thumbnail != null)
                {
                    try
                    {
                        using (var stream = await meta.Thumbnail.OpenReadAsync())
                        {
                            if (stream.Size <= 12000000)
                                using (var reader = new DataReader(stream))
                                {
                                    uint size = await reader.LoadAsync((uint)stream.Size);
                                    var bytes = new byte[size];
                                    reader.ReadBytes(bytes);
                                    v.Art = bytes;
                                    lastArt = DateTime.UtcNow;
                                }
                        }
                    }
                    catch (Exception)
                    {
                        v.Art = null;
                    }
                }
            }
            if (session == next)
                Current = v;
            Error = "";
        }
        catch (Exception ex)
        {
            Error = ex.Message;
            Current = new Track();
            session = null;
        }
        finally
        {
            polling = false;
        }
    }
    public async Task<bool> Send(string cmd, double fraction)
    {
        var s = session;
        if (s == null)
            return false;
        try
        {
            if (cmd == "Next")
                return await s.TrySkipNextAsync();
            if (cmd == "Prev")
                return await s.TrySkipPreviousAsync();
            if (cmd == "Shuffle")
                return await s.TryChangeShuffleActiveAsync(!Current.Shuffle);
            if (cmd == "Repeat")
                return await s.TryChangeAutoRepeatModeAsync(
                    Current.Repeat ? Windows.Media.MediaPlaybackAutoRepeatMode.None
                                   : Windows.Media.MediaPlaybackAutoRepeatMode.Track);
            if (cmd == "Seek")
            {
                var t = s.GetTimelineProperties();
                return await s.TryChangePlaybackPositionAsync(
                    t.StartTime.Ticks + (long)((t.EndTime - t.StartTime).Ticks * fraction));
            }
            if (s.GetPlaybackInfo().Controls.IsPlayPauseToggleEnabled)
                return await s.TryTogglePlayPauseAsync();
            if (Current.Playing)
                return await s.TryPauseAsync();
            return await s.TryPlayAsync();
        }
        catch (Exception e)
        {
            Error = e.Message;
            return false;
        }
    }
}

#endif
