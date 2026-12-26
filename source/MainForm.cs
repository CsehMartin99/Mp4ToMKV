using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("MP4 to MKV")]
[assembly: AssemblyProduct("MP4 to MKV")]
[assembly: AssemblyVersion("1.0.0.0")]

class MainForm : Form
{
    readonly FlatButton addFiles = new FlatButton("Add files");
    readonly FlatButton addFolder = new FlatButton("Add folder");
    readonly FlatButton clear = new FlatButton("Clear list");
    readonly JobList list = new JobList();
    readonly FlatLabel target = new FlatLabel { Flags = TextFormatFlags.PathEllipsis };
    readonly FlatButton chooseTarget = new FlatButton("Choose folder");
    readonly FlatButton resetTarget = new FlatButton("Use original folder");
    readonly FlatCheck replace = new FlatCheck("Replace existing MKV files");
    readonly FlatLabel summary = new FlatLabel { Flags = TextFormatFlags.Right | TextFormatFlags.EndEllipsis, ForeColor = Theme.Muted };
    readonly FlatButton convert = new FlatButton("Convert") { Primary = true };

    string targetFolder; // null: next to each original
    CancellationTokenSource running;
    bool closeWhenStopped;

    MainForm(string[] paths)
    {
        Text = "MP4 to MKV";
        Font = Theme.Body;
        BackColor = Theme.Window;
        ForeColor = Theme.Text;
        AutoScaleMode = AutoScaleMode.None; // Theme.Px does the scaling
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
        catch (ArgumentException) { }
        Rectangle screen = Screen.PrimaryScreen.WorkingArea;
        ClientSize = new Size(Math.Min(Theme.Px(760), screen.Width - 40), Math.Min(Theme.Px(560), screen.Height - 80));
        MinimumSize = new Size(Theme.Px(600), Theme.Px(420));
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;

        Controls.AddRange(new Control[] { addFiles, addFolder, clear, list, target, chooseTarget, resetTarget, replace, summary, convert });

        addFiles.Click += delegate { PickFiles(); };
        addFolder.Click += delegate
        {
            string folder = FolderPicker.Show(this, "Add all MP4 files from a folder");
            if (folder != null) Add(new[] { folder });
        };
        clear.Click += delegate { list.Jobs.RemoveAll(j => j.State != JobState.Converting); UpdateUi(); };
        chooseTarget.Click += delegate
        {
            string folder = FolderPicker.Show(this, "Save the MKV files in");
            if (folder != null) SetTarget(folder);
        };
        resetTarget.Click += delegate { SetTarget(null); };
        replace.CheckedChanged += delegate { if (replace.Checked) Requeue(JobState.Skipped); };
        convert.Click += delegate
        {
            if (running != null) { running.Cancel(); return; }
            if (!list.Jobs.Any(j => j.State == JobState.Waiting)) Requeue(JobState.Failed);
            ConvertAll();
        };
        list.RemoveClicked += job =>
        {
            if (job.State == JobState.Converting) return;
            list.Jobs.Remove(job);
            UpdateUi();
        };
        list.Opened += Open;

        DragEnter += (s, e) =>
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            e.Effect = DragDropEffects.Copy;
            list.Dropping = true;
        };
        DragLeave += delegate { list.Dropping = false; };
        DragDrop += (s, e) =>
        {
            list.Dropping = false;
            var dropped = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (dropped != null) Add(dropped);
        };
        Shown += delegate { if (paths.Length > 0) Add(paths); };
        SetTarget(null);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!Theme.Dark || Path.DirectorySeparatorChar != '\\') return;
        int on = 1;
        DwmSetWindowAttribute(Handle, 20, ref on, 4); // dark title bar; older Windows versions ignore it
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int pad = Theme.Px(16), gap = Theme.Px(8), h = Theme.Px(36);
        int right = ClientSize.Width - pad, bottom = ClientSize.Height - pad;

        addFiles.SetBounds(pad, pad, addFiles.WidthForText, h);
        addFolder.SetBounds(addFiles.Right + gap, pad, addFolder.WidthForText, h);
        clear.SetBounds(right - clear.WidthForText, pad, clear.WidthForText, h);

        int convertWidth = Math.Max(Theme.Px(150), convert.WidthForText);
        convert.SetBounds(right - convertWidth, bottom - h, convertWidth, h);
        replace.SetBounds(pad, bottom - h, replace.WidthForText, h);
        summary.SetBounds(replace.Right + gap, bottom - h, Math.Max(0, convert.Left - replace.Right - gap - pad), h);

        int row = bottom - h - gap - h;
        chooseTarget.SetBounds(right - chooseTarget.WidthForText, row, chooseTarget.WidthForText, h);
        resetTarget.SetBounds(chooseTarget.Left - gap - resetTarget.WidthForText, row, resetTarget.WidthForText, h);
        int targetRight = targetFolder != null ? resetTarget.Left : chooseTarget.Left;
        target.SetBounds(pad, row, targetRight - gap - pad, h);

        list.SetBounds(pad, addFiles.Bottom + pad, right - pad, row - pad - addFiles.Bottom - pad);
    }

    void PickFiles()
    {
        using (var dialog = new OpenFileDialog { Title = "Add MP4 files", Filter = "MP4 video (*.mp4)|*.mp4", Multiselect = true })
            if (dialog.ShowDialog(this) == DialogResult.OK) Add(dialog.FileNames);
    }

    async void Add(string[] paths)
    {
        UseWaitCursor = true;
        List<Job> found = await Task.Run(() => Converter.FindJobs(paths)); // a big folder can take a while
        UseWaitCursor = false;
        foreach (Job job in found)
        {
            Job known = list.Jobs.Find(j => string.Equals(j.Source, job.Source, StringComparison.OrdinalIgnoreCase));
            if (known == null) list.Jobs.Add(job);
            else if (known.State != JobState.Converting) known.State = JobState.Waiting;
        }
        UpdateUi();
        if (found.Count == 0) summary.Text = "No MP4 files found there";
    }

    void SetTarget(string folder)
    {
        targetFolder = folder;
        target.Text = "Save " + (folder == null ? "next to the original files" : "in " + folder);
        resetTarget.Visible = folder != null;
        Requeue(JobState.Skipped); // the new place may be free
        PerformLayout();
    }

    void Requeue(JobState state)
    {
        foreach (Job job in list.Jobs) if (job.State == state) job.State = JobState.Waiting;
        UpdateUi();
    }

    async void ConvertAll()
    {
        string ffmpeg = Converter.FindFfmpeg();
        if (ffmpeg == null)
        {
            MessageBox.Show(this, "ffmpeg.exe is missing. Put it in the same folder as this app, or install it with:\n\nwinget install Gyan.FFmpeg",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        running = new CancellationTokenSource();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // Files added while this runs are picked up too.
        Job job;
        while (!running.IsCancellationRequested && (job = list.Jobs.Find(j => j.State == JobState.Waiting)) != null)
        {
            Job current = job;
            current.Output = OutputFor(current, used);
            if (File.Exists(current.Output) && !replace.Checked)
            {
                current.State = JobState.Skipped;
                UpdateUi();
                continue;
            }
            current.State = JobState.Converting;
            current.Progress = 0;
            list.ShowJob(current);
            UpdateUi();
            Action<double> progress = value => BeginInvoke(new Action(() => { current.Progress = value; list.RefreshJob(current); }));
            try
            {
                CancellationToken token = running.Token;
                await Task.Run(() => Converter.Convert(ffmpeg, current.Source, current.Output, progress, token));
                current.State = JobState.Done;
            }
            catch (OperationCanceledException) { current.State = JobState.Waiting; }
            catch (Exception error)
            {
                current.State = JobState.Failed;
                current.Error = error.Message;
            }
            UpdateUi();
        }
        running.Dispose();
        running = null;
        UpdateUi();
        if (closeWhenStopped) Close();
    }

    /// <summary>Two files with the same name from different folders must not overwrite each other.</summary>
    string OutputFor(Job job, HashSet<string> used)
    {
        string output = Path.ChangeExtension(job.Source, ".mkv");
        if (targetFolder != null)
            output = Path.Combine(targetFolder, output.Substring(job.Root.Length).TrimStart(Path.DirectorySeparatorChar));
        string free = output;
        for (int n = 2; !used.Add(free); n++)
            free = Path.Combine(Path.GetDirectoryName(output), Path.GetFileNameWithoutExtension(output) + " (" + n + ").mkv");
        return free;
    }

    void Open(Job job)
    {
        if (job.State == JobState.Failed)
            MessageBox.Show(this, job.Source + "\n\n" + job.Error, "Why it failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        else
        {
            bool converted = job.State == JobState.Done || job.State == JobState.Skipped;
            Process.Start("explorer.exe", "/select,\"" + (converted ? job.Output : job.Source) + "\"");
        }
    }

    void UpdateUi()
    {
        list.RefreshAll();
        int total = list.Jobs.Count;
        Func<JobState, int> count = state => list.Jobs.Count(j => j.State == state);
        int waiting = count(JobState.Waiting), done = count(JobState.Done), failed = count(JobState.Failed), skipped = count(JobState.Skipped);

        if (running != null)
        {
            convert.Text = "Cancel";
            summary.Text = "Converting " + Math.Min(total, total - waiting) + " of " + total;
        }
        else
        {
            convert.Text = waiting > 0 ? "Convert " + Files(waiting) : failed > 0 ? "Retry " + Files(failed) : "Convert";
            var parts = new List<string>();
            if (done > 0) parts.Add(done + " converted");
            if (skipped > 0) parts.Add(skipped + " skipped");
            if (failed > 0) parts.Add(failed + " failed");
            if (parts.Count == 0 && total > 0) parts.Add(JobList.FormatSize(list.Jobs.Sum(j => j.Size)) + " in total");
            summary.Text = string.Join(", ", parts);
        }
        convert.Primary = running == null;
        convert.Enabled = running != null || waiting + failed > 0;
        clear.Visible = total > 0;
        // The files being written depend on these, so they are fixed while converting.
        chooseTarget.Enabled = resetTarget.Enabled = replace.Enabled = running == null;
        PerformLayout();
    }

    static string Files(int count) { return count == 1 ? "1 file" : count + " files"; }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (running != null)
        {
            e.Cancel = true;
            bool stop = e.CloseReason != CloseReason.UserClosing || MessageBox.Show(this,
                "A file is still being converted. Stop and close?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
            // It may have finished while the question was open.
            if (stop && running == null) e.Cancel = false;
            else if (stop) { closeWhenStopped = true; running.Cancel(); }
        }
        base.OnFormClosing(e);
    }

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Theme.Load();
        Application.Run(new MainForm(args));
    }
}
