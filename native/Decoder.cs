using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using NAudio.Wave;

partial class Local
{
    string decoded;
    internal int generation;
    public bool Preparing;
    public Action<string> Notify;
    public string DecoderPath = "";
    bool startWhenReady;
    public string Format
    {
        get {
            if (reader == null)
                return "No file";
            return Path.GetExtension(Files[Index]).TrimStart('.').ToUpperInvariant() + " " +
                   reader.WaveFormat.Channels + " ch " + reader.WaveFormat.SampleRate + " Hz";
        }
    }
    void ClearDecode()
    {
        if (decoded == null)
            return;
        try
        {
            File.Delete(decoded);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        decoded = null;
    }
    internal async Task Prepare(string path, bool play)
    {
        int token = generation;
        Preparing = true;
        startWhenReady = play;
        if (Notify != null)
            Notify("DECODING");
        string output = null;
        try
        {
            output = await Task.Run(() => ConvertFile(path));
            if (token != generation)
                return;
            decoded = output;
            output = null;
            reader = new AudioFileReader(decoded);
            BeginTrack(startWhenReady);
        }
        catch (Exception e)
        {
            if (token == generation)
            {
                EndTail();Dispose();
                if (Notify != null)
                    Notify(e.Message);
                else
                    throw;
            }
        }
        finally
        {
            if (token == generation)
                Preparing = false;
            if (output != null)
                try
                {
                    File.Delete(output);
                }
                catch (IOException)
                {
                }
        }
    }
    string ConvertFile(string path)
    {
        string tool = Path.Combine(Program.Root, "ffmpeg.exe");
        if (!File.Exists(tool))
            tool = Environment.GetEnvironmentVariable("STERIODECK_FFMPEG");
        if (!String.IsNullOrEmpty(DecoderPath) && File.Exists(DecoderPath))
            tool = DecoderPath;
        if (String.IsNullOrEmpty(tool) || !Path.IsPathRooted(tool) || !File.Exists(tool))
            throw new InvalidOperationException("Codec missing / install FFmpeg");
        string decoded =
            Path.Combine(Path.GetTempPath(), "steriodeck-" + Guid.NewGuid().ToString("N") + ".wav");
        try
        {
            var info = new ProcessStartInfo(
                tool, "-nostdin -v error -protocol_whitelist file -i \"" + path +
                          "\" -map 0:a:0 -vn -ac 2 -ar 48000 -c:a pcm_s16le \"" + decoded +
                          "\"") { UseShellExecute = false, CreateNoWindow = true };
            using (var job = Process.Start(info))
            {
                if (!job.WaitForExit(300000))
                {
                    job.Kill();
                    job.WaitForExit();
                    throw new TimeoutException("Decode timed out");
                }
                if (job.ExitCode != 0)
                    throw new InvalidDataException(Path.GetExtension(path).Equals(".ac4",StringComparison.OrdinalIgnoreCase)?"AC-4 decoder required":"No decodable audio track");
            }
            return decoded;
        }
        catch
        {
            try
            {
                File.Delete(decoded);
            }
            catch (IOException)
            {
            }
            throw;
        }
    }
}
