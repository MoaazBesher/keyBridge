using KeyBridge.App.Resources;

namespace KeyBridge.App.UI;

/// <summary>
/// Pinned update notification toast that remains visible until the user clicks Close (X) or Install.
/// </summary>
internal sealed class UpdateNotificationForm : Form
{
    public event EventHandler? InstallRequested;
    public event EventHandler? ReleaseNotesRequested;
    public event EventHandler? Dismissed;

    private readonly Button _btnInstall;

    public UpdateNotificationForm(Version newVersion, string? notes, bool isDownloaded)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = Color.FromArgb(15, 23, 42);
        ForeColor = Color.White;
        Size = new Size(370, 152);
        Font = new Font("Segoe UI", 9.5f);
        Padding = new Padding(1);

        var container = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(22, 33, 56),
            Padding = new Padding(14, 12, 14, 12)
        };

        var picIcon = new PictureBox
        {
            Size = new Size(28, 28),
            Location = new Point(14, 14),
            SizeMode = PictureBoxSizeMode.Zoom,
            Image = AppIconFactory.CreateTrayIcon(enabled: true).ToBitmap()
        };

        var lblTitle = new Label
        {
            Text = $"KeyBridge v{newVersion} Ready",
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(50, 14)
        };

        var btnClose = new Button
        {
            Text = "✕",
            FlatStyle = FlatStyle.Flat,
            ForeColor = Color.FromArgb(148, 163, 184),
            BackColor = Color.Transparent,
            Size = new Size(28, 26),
            Location = new Point(Width - 40, 8),
            Cursor = Cursors.Hand,
            TabStop = false
        };
        btnClose.FlatAppearance.BorderSize = 0;
        btnClose.FlatAppearance.MouseOverBackColor = Color.FromArgb(51, 65, 85);
        btnClose.Click += (_, _) =>
        {
            Dismissed?.Invoke(this, EventArgs.Empty);
            Close();
        };

        string statusLine = isDownloaded
            ? "Update downloaded and ready to install."
            : "A new version is available for download.";
        string bodyText = string.IsNullOrWhiteSpace(notes)
            ? statusLine
            : $"{statusLine}\n{notes}";

        var lblBody = new Label
        {
            Text = bodyText,
            ForeColor = Color.FromArgb(203, 213, 225),
            Location = new Point(50, 40),
            Size = new Size(300, 52),
            AutoEllipsis = true
        };

        _btnInstall = new Button
        {
            Text = isDownloaded ? "Install && Restart" : "Open Release Page",
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(37, 99, 235),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Size = new Size(150, 32),
            Location = new Point(50, 104),
            Cursor = Cursors.Hand
        };
        _btnInstall.FlatAppearance.BorderSize = 0;
        _btnInstall.FlatAppearance.MouseOverBackColor = Color.FromArgb(59, 130, 246);
        _btnInstall.Click += (_, _) => InstallRequested?.Invoke(this, EventArgs.Empty);

        var lnkNotes = new LinkLabel
        {
            Text = "Release Notes",
            LinkColor = Color.FromArgb(147, 197, 253),
            ActiveLinkColor = Color.White,
            AutoSize = true,
            Location = new Point(214, 111)
        };
        lnkNotes.LinkClicked += (_, _) => ReleaseNotesRequested?.Invoke(this, EventArgs.Empty);

        container.Controls.AddRange([picIcon, lblTitle, btnClose, lblBody, _btnInstall, lnkNotes]);
        Controls.Add(container);

        var workArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
        Location = new Point(workArea.Right - Width - 16, workArea.Bottom - Height - 16);
    }

    protected override bool ShowWithoutActivation => true;

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);
        using var pen = new Pen(Color.FromArgb(59, 130, 246), 1);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}
