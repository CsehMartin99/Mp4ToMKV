using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

/// <summary>Colours, fonts and DPI scaling. Follows the Windows light/dark app setting at start.</summary>
static class Theme
{
    public static bool Dark;
    public static float Scale = 1;
    public static Color Window, Surface, Raised, Hover, Line, Text, Muted, Accent, OnAccent, Bar, Good, Bad;
    public static Font Body, Small, Strong, Title;

    public static void Load()
    {
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Scale = g.DpiX / 96f;
        object light = Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
        Dark = light is int && (int)light == 0;

        Accent = Hex(0xF2B441);
        OnAccent = Hex(0x241A03);
        Window = Hex(Dark ? 0x1B1D24 : 0xEFF1F5);
        Surface = Hex(Dark ? 0x22252E : 0xFFFFFF);
        Raised = Hex(Dark ? 0x2E323D : 0xDFE3EA);
        Hover = Hex(Dark ? 0x3A3F4C : 0xD0D6E0);
        Line = Hex(Dark ? 0x31353F : 0xE4E7ED);
        Text = Hex(Dark ? 0xEDEEF2 : 0x1D2129);
        Muted = Hex(Dark ? 0x9DA3B1 : 0x5D6575);
        Bar = Hex(Dark ? 0xF2B441 : 0xB97A00);
        Good = Hex(Dark ? 0x6CCB9F : 0x14784C);
        Bad = Hex(Dark ? 0xF58A80 : 0xB3261E);

        Body = Pixels("Segoe UI", 13);
        Small = Pixels("Segoe UI", 12);
        Strong = Pixels("Segoe UI Semibold", 13);
        Title = Pixels("Segoe UI Semibold", 19);
    }

    static Font Pixels(string name, int size) { return new Font(name, size * Scale, GraphicsUnit.Pixel); }

    static Color Hex(int rgb) { return Color.FromArgb(255, Color.FromArgb(rgb)); }

    /// <summary>Converts a size designed at 100% scaling to the current display scaling.</summary>
    public static int Px(int size) { return (int)Math.Round(size * Scale); }

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        float d = Math.Max(1, radius * 2);
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void Fill(Graphics g, RectangleF r, float radius, Color color)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath path = Round(r, Math.Min(radius, Math.Min(r.Width, r.Height) / 2)))
        using (var brush = new SolidBrush(color)) g.FillPath(brush, path);
    }

    public static void Draw(Graphics g, string text, Font font, Rectangle r, Color color, TextFormatFlags flags)
    {
        TextRenderer.DrawText(g, text, font, r, color,
            flags | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    public static int Measure(string text, Font font)
    {
        return TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
    }
}

/// <summary>A flat button without a border. Still a real Button for keyboard and screen readers.</summary>
class FlatButton : Button
{
    bool over, down, primary;

    public FlatButton(string text)
    {
        Text = text;
        Font = Theme.Strong;
        Cursor = Cursors.Hand;
    }

    public bool Primary
    {
        get { return primary; }
        set { primary = value; Invalidate(); }
    }

    public int WidthForText { get { return Theme.Measure(Text, Font) + Theme.Px(32); } }

    protected override void OnMouseEnter(EventArgs e) { over = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { over = down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Parent.BackColor);
        Color back = primary && Enabled ? Theme.Accent : Theme.Raised;
        if (Enabled && down) back = primary ? ControlPaint.Dark(Theme.Accent, 0.02f) : Theme.Line;
        else if (Enabled && over) back = primary ? ControlPaint.Light(Theme.Accent, 0.4f) : Theme.Hover;
        Theme.Fill(g, new RectangleF(0, 0, Width - 1, Height - 1), Theme.Px(6), back);
        if (Focused && ShowFocusCues)
        {
            int inset = Theme.Px(3);
            using (GraphicsPath path = Theme.Round(new RectangleF(inset, inset, Width - 1 - 2 * inset, Height - 1 - 2 * inset), Theme.Px(4)))
            using (var pen = new Pen(primary ? Theme.OnAccent : Theme.Text, Theme.Px(1))) g.DrawPath(pen, path);
        }
        Color fore = !Enabled ? Theme.Muted : primary ? Theme.OnAccent : Theme.Text;
        Theme.Draw(g, Text, Font, ClientRectangle, fore, TextFormatFlags.HorizontalCenter);
    }
}

/// <summary>A flat check box that stays readable in the dark theme.</summary>
class FlatCheck : CheckBox
{
    public FlatCheck(string text)
    {
        Text = text;
        Font = Theme.Body;
        AutoSize = false;
        Cursor = Cursors.Hand;
    }

    public int WidthForText { get { return Theme.Measure(Text, Font) + Theme.Px(32); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Parent.BackColor);
        int size = Theme.Px(18), top = (Height - size) / 2;
        Theme.Fill(g, new RectangleF(0, top, size, size), Theme.Px(4), Checked ? Theme.Accent : Theme.Hover);
        if (Checked)
        {
            float u = size / 18f;
            using (var pen = new Pen(Theme.OnAccent, 2 * u))
                g.DrawLines(pen, new[] { new PointF(4.5f * u, top + 9.2f * u), new PointF(7.8f * u, top + 12.5f * u), new PointF(13.5f * u, top + 5.8f * u) });
        }
        int left = size + Theme.Px(8);
        Theme.Draw(g, Text, Font, new Rectangle(left, 0, Width - left, Height), Theme.Text, TextFormatFlags.Left);
        if (Focused && ShowFocusCues)
            using (var pen = new Pen(Theme.Text, Theme.Px(1))) g.DrawRectangle(pen, left - Theme.Px(3), Theme.Px(2), Width - left, Height - 1 - Theme.Px(4));
    }
}

/// <summary>One line of text that lines up exactly with the other controls.</summary>
class FlatLabel : Label
{
    public TextFormatFlags Flags;

    protected override void OnPaint(PaintEventArgs e)
    {
        Theme.Draw(e.Graphics, Text, Font, ClientRectangle, ForeColor, Flags);
    }
}

/// <summary>The queue. Draws its own rows so a long list stays quick and updates don't flicker.</summary>
class JobList : Control
{
    public readonly List<Job> Jobs = new List<Job>();
    public event Action<Job> RemoveClicked;
    public event Action<Job> Opened;

    int offset, selected = -1, hovered = -1, dragStart = -1, dragOffset;
    bool overRemove, dropping;

    public JobList()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Surface;
        AccessibleRole = AccessibleRole.List;
        AccessibleName = "Files to convert";
    }

    public bool Dropping
    {
        get { return dropping; }
        set { if (dropping != value) { dropping = value; Invalidate(); } }
    }

    static int RowHeight { get { return Theme.Px(60); } }
    int MaxOffset { get { return Math.Max(0, Jobs.Count * RowHeight - Height); } }

    Rectangle RowBounds(int index) { return new Rectangle(0, index * RowHeight - offset, Width, RowHeight); }

    Rectangle RemoveBounds(int index)
    {
        Rectangle row = RowBounds(index);
        int size = Theme.Px(28);
        return new Rectangle(row.Right - size - Theme.Px(14), row.Y + (row.Height - size) / 2, size, size);
    }

    Rectangle Thumb
    {
        get
        {
            if (MaxOffset == 0) return Rectangle.Empty;
            int height = Math.Max(Theme.Px(32), (int)((long)Height * Height / (Jobs.Count * RowHeight)));
            int top = (int)((long)(Height - height) * offset / MaxOffset);
            return new Rectangle(Width - Theme.Px(9), top, Theme.Px(6), height);
        }
    }

    public void RefreshJob(Job job)
    {
        int index = Jobs.IndexOf(job);
        if (index >= 0) Invalidate(RowBounds(index));
    }

    public void RefreshAll()
    {
        offset = Math.Min(offset, MaxOffset);
        selected = Math.Min(selected, Jobs.Count - 1);
        hovered = -1;
        Invalidate();
    }

    public void ShowJob(Job job)
    {
        int index = Jobs.IndexOf(job);
        if (index < 0) return;
        int top = index * RowHeight;
        if (top < offset) ScrollTo(top);
        else if (top + RowHeight > offset + Height) ScrollTo(top + RowHeight - Height);
    }

    void ScrollTo(int value)
    {
        value = Math.Max(0, Math.Min(MaxOffset, value));
        if (value == offset) return;
        offset = value;
        Invalidate();
    }

    protected override void OnResize(EventArgs e) { offset = Math.Min(offset, MaxOffset); base.OnResize(e); }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        ScrollTo(offset - e.Delta * RowHeight / 120);
        TrackMouse(e.Location);
        base.OnMouseWheel(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        if (MaxOffset > 0 && e.X >= Width - Theme.Px(12))
        {
            if (Thumb.Top <= e.Y && e.Y < Thumb.Bottom) { dragStart = e.Y; dragOffset = offset; }
            else ScrollTo(offset + (e.Y < Thumb.Top ? -Height : Height));
        }
        else if (hovered >= 0 && e.Button == MouseButtons.Left)
        {
            if (overRemove && RemoveClicked != null) RemoveClicked(Jobs[hovered]);
            else { selected = hovered; Invalidate(); }
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (dragStart >= 0)
            ScrollTo(dragOffset + (int)((long)(e.Y - dragStart) * MaxOffset / Math.Max(1, Height - Thumb.Height)));
        else TrackMouse(e.Location);
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e) { dragStart = -1; base.OnMouseUp(e); }
    protected override void OnMouseLeave(EventArgs e) { hovered = -1; overRemove = false; Invalidate(); base.OnMouseLeave(e); }

    void TrackMouse(Point p)
    {
        int row = p.X < Width - Theme.Px(12) || MaxOffset == 0 ? (p.Y + offset) / RowHeight : -1;
        if (row >= Jobs.Count || p.Y < 0) row = -1;
        bool remove = row >= 0 && Jobs[row].State != JobState.Converting && RemoveBounds(row).Contains(p);
        if (row == hovered && remove == overRemove) return;
        hovered = row;
        overRemove = remove;
        Cursor = remove ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        if (hovered >= 0 && !overRemove && Opened != null) Opened(Jobs[hovered]);
        base.OnMouseDoubleClick(e);
    }

    protected override bool IsInputKey(Keys key) { return key == Keys.Up || key == Keys.Down || base.IsInputKey(key); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (Jobs.Count > 0 && (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up))
        {
            selected = Math.Max(0, Math.Min(Jobs.Count - 1, selected + (e.KeyCode == Keys.Down ? 1 : -1)));
            ShowJob(Jobs[selected]);
            Invalidate();
            e.Handled = true;
        }
        else if (selected >= 0 && selected < Jobs.Count)
        {
            if (e.KeyCode == Keys.Delete && RemoveClicked != null) RemoveClicked(Jobs[selected]);
            if (e.KeyCode == Keys.Enter && Opened != null) Opened(Jobs[selected]);
        }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Theme.Window);
        Theme.Fill(g, new RectangleF(0, 0, Width - 1, Height - 1), Theme.Px(8), Theme.Surface);
        if (Jobs.Count == 0) PaintEmpty(g);
        else
        {
            for (int i = offset / RowHeight; i < Jobs.Count && RowBounds(i).Top < Height; i++)
                if (e.ClipRectangle.IntersectsWith(RowBounds(i))) PaintRow(g, i);
            if (MaxOffset > 0) Theme.Fill(g, Thumb, Theme.Px(3), Theme.Hover);
        }
        if (dropping)
        {
            float w = Theme.Px(2);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Theme.Round(new RectangleF(w / 2, w / 2, Width - 1 - w, Height - 1 - w), Theme.Px(8)))
            using (var pen = new Pen(Theme.Bar, w)) g.DrawPath(pen, path);
        }
    }

    void PaintEmpty(Graphics g)
    {
        int middle = Height / 2 - Theme.Px(20), size = Theme.Px(64);
        // The same picture as the icon: the video moves unchanged from one box into another.
        var box = new RectangleF((Width - size) / 2f, middle - size, size, size);
        Theme.Fill(g, box, Theme.Px(14), Theme.Accent);
        box.Inflate(-size * 0.17f, -size * 0.17f);
        Theme.Fill(g, box, Theme.Px(8), Theme.OnAccent);
        float u = size / 64f, cx = Width / 2f + 1.5f * u, cy = box.Y + box.Height / 2;
        using (var brush = new SolidBrush(Theme.Accent))
            g.FillPolygon(brush, new[] { new PointF(cx - 7 * u, cy - 9 * u), new PointF(cx + 8 * u, cy), new PointF(cx - 7 * u, cy + 9 * u) });

        Theme.Draw(g, dropping ? "Drop to add" : "Drop MP4 files or folders here", Theme.Title,
            new Rectangle(0, middle + Theme.Px(16), Width, Theme.Px(32)), Theme.Text, TextFormatFlags.HorizontalCenter);
        Theme.Draw(g, "Video and audio are copied as they are, so no quality is lost.", Theme.Body,
            new Rectangle(0, middle + Theme.Px(50), Width, Theme.Px(24)), Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis);
    }

    void PaintRow(Graphics g, int index)
    {
        Job job = Jobs[index];
        Rectangle row = RowBounds(index);
        int pad = Theme.Px(16);
        if (index == selected || index == hovered)
            Theme.Fill(g, new RectangleF(row.X + Theme.Px(4), row.Y + Theme.Px(3), row.Width - 1 - Theme.Px(8), row.Height - Theme.Px(7)), Theme.Px(6), index == selected ? Theme.Raised : Theme.Line);
        g.SmoothingMode = SmoothingMode.None;
        if (index < Jobs.Count - 1)
            using (var pen = new Pen(Theme.Line)) g.DrawLine(pen, pad, row.Bottom - 1, row.Right - pad, row.Bottom - 1);

        string status = "Waiting";
        Color color = Theme.Muted;
        if (job.State == JobState.Converting) { status = (int)(job.Progress * 100) + "%"; color = Theme.Text; }
        else if (job.State == JobState.Done) { status = "Done"; color = Theme.Good; }
        else if (job.State == JobState.Skipped) status = "Already exists";
        else if (job.State == JobState.Failed) { status = "Failed"; color = Theme.Bad; }

        int statusWidth = Theme.Px(100), right = row.Right - Theme.Px(52);
        Theme.Draw(g, status, Theme.Small, new Rectangle(right - statusWidth, row.Y, statusWidth, row.Height), color, TextFormatFlags.Right);
        if (index == hovered && job.State != JobState.Converting) PaintRemove(g, RemoveBounds(index));

        int width = right - statusWidth - pad - Theme.Px(8);
        Theme.Draw(g, Path.GetFileName(job.Source), Theme.Body, new Rectangle(pad, row.Y + Theme.Px(9), width, Theme.Px(21)), Theme.Text, TextFormatFlags.EndEllipsis);
        var second = new Rectangle(pad, row.Y + Theme.Px(31), width, Theme.Px(19));
        if (job.State == JobState.Converting)
        {
            var track = new RectangleF(pad, row.Y + Theme.Px(39), width, Theme.Px(4));
            Theme.Fill(g, track, Theme.Px(2), Theme.Hover);
            track.Width *= (float)job.Progress;
            Theme.Fill(g, track, Theme.Px(2), Theme.Bar);
        }
        else if (job.State == JobState.Failed) Theme.Draw(g, job.ShortError, Theme.Small, second, Theme.Bad, TextFormatFlags.EndEllipsis);
        else
        {
            string size = FormatSize(job.Size);
            int sizeWidth = Theme.Measure(size, Theme.Small) + Theme.Px(14);
            Theme.Draw(g, size, Theme.Small, second, Theme.Muted, TextFormatFlags.Left);
            second.X += sizeWidth;
            second.Width -= sizeWidth;
            Theme.Draw(g, Path.GetDirectoryName(job.Source), Theme.Small, second, Theme.Muted, TextFormatFlags.PathEllipsis);
        }
    }

    void PaintRemove(Graphics g, Rectangle r)
    {
        if (overRemove) Theme.Fill(g, r, Theme.Px(6), Theme.Hover);
        float c = Theme.Px(4), x = r.X + r.Width / 2f, y = r.Y + r.Height / 2f;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var pen = new Pen(overRemove ? Theme.Text : Theme.Muted, 1.5f * Theme.Scale))
        {
            g.DrawLine(pen, x - c, y - c, x + c, y + c);
            g.DrawLine(pen, x - c, y + c, x + c, y - c);
        }
    }

    public static string FormatSize(long bytes)
    {
        if (bytes >= 1L << 30) return (bytes / (double)(1L << 30)).ToString("0.0") + " GB";
        if (bytes >= 1L << 20) return (bytes / (double)(1L << 20)).ToString("0") + " MB";
        return Math.Max(1, bytes >> 10) + " KB";
    }
}
