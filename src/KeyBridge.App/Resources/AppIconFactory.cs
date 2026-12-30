using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace KeyBridge.App.Resources;

internal static class AppIconFactory
{
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(nint hIcon);

    public static Icon CreateTrayIcon(bool enabled)
    {
        if (enabled)
        {
            try
            {
                var exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (exeIcon is not null)
                {
                    return exeIcon;
                }
            }
            catch
            {
                // Fall back to programmatic icon below.
            }
        }

        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        Color bg = enabled ? Color.FromArgb(37, 99, 235) : Color.FromArgb(100, 116, 139);
        Color accent = enabled ? Color.FromArgb(147, 197, 253) : Color.FromArgb(203, 213, 225);

        using var bgBrush = new SolidBrush(bg);
        using var path = CreateRoundedRect(new Rectangle(1, 1, 30, 30), 7);
        g.FillPath(bgBrush, path);

        using var pen = new Pen(accent, 1.5f);
        g.DrawPath(pen, path);

        using var font = new Font("Segoe UI", 11.5f, FontStyle.Bold, GraphicsUnit.Pixel);
        using var textBrush = new SolidBrush(Color.White);
        var sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        g.DrawString("KB", font, textBrush, new RectangleF(0, 1, 32, 30), sf);

        nint hIcon = bmp.GetHicon();
        try
        {
            using var tempIcon = Icon.FromHandle(hIcon);
            return (Icon)tempIcon.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
