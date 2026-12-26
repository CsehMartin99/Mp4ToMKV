using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

/// <summary>Finds MP4 files and repackages them as MKV with ffmpeg. No UI code here.</summary>
static class Converter
{
    /// <summary>Looks next to the app first, then in PATH. Returns null if ffmpeg is nowhere.</summary>
    public static string FindFfmpeg()
    {
        string name = Path.DirectorySeparatorChar == '\\' ? "ffmpeg.exe" : "ffmpeg";
        var folders = new List<string> { AppDomain.CurrentDomain.BaseDirectory };
        folders.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator));
        foreach (string folder in folders)
        {
            try
            {
                string path = Path.Combine(folder.Trim().Trim('"'), name);
                if (File.Exists(path)) return path;
            }
            catch (ArgumentException) { } // a broken PATH entry
        }
        return null;
    }

    /// <summary>Turns files and folders into jobs. Folders are searched with their subfolders.</summary>
    public static List<Job> FindJobs(IEnumerable<string> paths)
    {
        var jobs = new List<Job>();
        foreach (string path in paths)
        {
            string full = Path.GetFullPath(path);
            if (Directory.Exists(full)) Search(full, full, jobs);
            else if (File.Exists(full) && IsMp4(full)) jobs.Add(new Job(full, Path.GetDirectoryName(full)));
        }
        return jobs;
    }

    static void Search(string folder, string root, List<Job> jobs)
    {
        try
        {
            foreach (string file in Directory.GetFiles(folder).Where(IsMp4).OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase))
                jobs.Add(new Job(file, root));
            foreach (string sub in Directory.GetDirectories(folder).OrderBy(d => d, StringComparer.CurrentCultureIgnoreCase))
            {
                // Junctions can point back up the tree, which would never end.
                if ((File.GetAttributes(sub) & FileAttributes.ReparsePoint) == 0) Search(sub, root, jobs);
            }
        }
        catch (UnauthorizedAccessException) { } // skip folders we may not read
        catch (IOException) { }
    }

    static bool IsMp4(string path)
    {
        return string.Equals(Path.GetExtension(path), ".mp4", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Copies every video, audio and subtitle stream into an MKV. Blocks until it is finished.
    /// Throws OperationCanceledException when cancelled, or an exception with ffmpeg's message.
    /// </summary>
    public static void Convert(string ffmpeg, string source, string output, Action<double> progress, CancellationToken cancel)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        // Written under a temporary name, so an interrupted run never leaves a half-finished .mkv.
        string temp = output + ".part";
        double sourceSize = Math.Max(1, new FileInfo(source).Length);
        var errors = new StringBuilder();

        var start = new ProcessStartInfo
        {
            FileName = ffmpeg,
            Arguments = "-hide_banner -loglevel error -nostdin -y -progress pipe:1"
                + " -i \"" + source + "\""
                // MP4 data tracks are left out because MKV can't hold them.
                + " -map 0:v? -map 0:a? -map 0:s?"
                // MP4's own subtitle format can't go into MKV either, so subtitles become SRT.
                + " -c copy -c:s srt"
                + " -f matroska \"" + temp + "\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        try
        {
            using (var process = new Process { StartInfo = start })
            {
                process.ErrorDataReceived += (s, e) => { if (e.Data != null) errors.AppendLine(e.Data); };
                process.Start();
                process.BeginErrorReadLine();
                using (cancel.Register(() => Kill(process)))
                {
                    string line;
                    while ((line = process.StandardOutput.ReadLine()) != null)
                    {
                        // Nothing is re-encoded, so bytes written against source size is an honest measure.
                        long written;
                        if (line.StartsWith("total_size=") && long.TryParse(line.Substring(11), out written))
                            progress(Math.Min(1, written / sourceSize));
                    }
                    process.WaitForExit();
                }
                cancel.ThrowIfCancellationRequested();
                if (process.ExitCode != 0)
                {
                    string message = errors.ToString().Trim();
                    throw new IOException(message.Length > 0 ? message : "ffmpeg stopped with code " + process.ExitCode + ".");
                }
            }
            if (File.Exists(output)) File.Delete(output);
            File.Move(temp, output);
        }
        finally
        {
            try { File.Delete(temp); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    static void Kill(Process process)
    {
        try { process.Kill(); }
        catch (InvalidOperationException) { } // already finished
        catch (System.ComponentModel.Win32Exception) { } // finishing right now
    }
}

enum JobState { Waiting, Converting, Done, Skipped, Failed }

/// <summary>One MP4 file in the queue.</summary>
class Job
{
    public readonly string Source;
    /// <summary>The folder that was added. Subfolders below it are kept in a separate output folder.</summary>
    public readonly string Root;
    public readonly long Size;
    public JobState State;
    public double Progress;
    public string Output;
    public string Error;

    public Job(string source, string root)
    {
        Source = source;
        Root = root;
        try { Size = new FileInfo(source).Length; }
        catch (IOException) { }
    }

    /// <summary>One readable line for the list. The full ffmpeg text stays in Error.</summary>
    public string ShortError
    {
        get
        {
            if (Error == null) return "";
            if (Error.Contains("moov atom not found") || Error.Contains("Invalid data found"))
                return "The file is damaged, incomplete or not a real MP4";
            if (Error.Contains("No space left")) return "Not enough free space on the drive";
            if (Error.Contains("Permission denied")) return "No permission to read the file or write to the folder";
            return Error.Split('\n').Last().Trim();
        }
    }
}
