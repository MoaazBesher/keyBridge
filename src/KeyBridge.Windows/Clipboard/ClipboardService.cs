using System.Collections.Specialized;
using KeyBridge.Windows.Input;
using KeyBridge.Windows.Native;

namespace KeyBridge.Windows.Clipboard;

/// <summary>
/// Safely snapshots, reads, writes, and restores the Windows clipboard during text replacement.
/// Must be called on an STA thread (e.g. WinForms UI thread).
/// </summary>
public sealed class ClipboardService
{
    public sealed class ClipboardSnapshot
    {
        public string? Text { get; init; }
        public string? Rtf { get; init; }
        public string? Html { get; init; }
        public StringCollection? FileDropList { get; init; }
        public Image? Image { get; init; }
        public bool HasAnyData =>
            Text is not null || Rtf is not null || Html is not null ||
            FileDropList is not null || Image is not null;
    }

    public ClipboardSnapshot CaptureSnapshot()
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                if (System.Windows.Forms.Clipboard.ContainsFileDropList())
                {
                    return new ClipboardSnapshot
                    {
                        FileDropList = System.Windows.Forms.Clipboard.GetFileDropList()
                    };
                }

                if (System.Windows.Forms.Clipboard.ContainsImage())
                {
                    return new ClipboardSnapshot
                    {
                        Image = System.Windows.Forms.Clipboard.GetImage()
                    };
                }

                string? text = System.Windows.Forms.Clipboard.ContainsText(TextDataFormat.UnicodeText)
                    ? System.Windows.Forms.Clipboard.GetText(TextDataFormat.UnicodeText)
                    : null;
                string? rtf = System.Windows.Forms.Clipboard.ContainsText(TextDataFormat.Rtf)
                    ? System.Windows.Forms.Clipboard.GetText(TextDataFormat.Rtf)
                    : null;
                string? html = System.Windows.Forms.Clipboard.ContainsText(TextDataFormat.Html)
                    ? System.Windows.Forms.Clipboard.GetText(TextDataFormat.Html)
                    : null;

                return new ClipboardSnapshot
                {
                    Text = text,
                    Rtf = rtf,
                    Html = html
                };
            }
            catch
            {
                Thread.Sleep(15);
            }
        }

        return new ClipboardSnapshot();
    }

    public void RestoreSnapshot(ClipboardSnapshot snapshot)
    {
        if (!snapshot.HasAnyData)
        {
            TryClear();
            return;
        }

        for (int attempt = 0; attempt < 6; attempt++)
        {
            try
            {
                if (snapshot.FileDropList is not null)
                {
                    System.Windows.Forms.Clipboard.SetFileDropList(snapshot.FileDropList);
                    return;
                }

                if (snapshot.Image is not null)
                {
                    System.Windows.Forms.Clipboard.SetImage(snapshot.Image);
                    return;
                }

                var dataObj = new DataObject();
                if (snapshot.Text is not null)
                {
                    dataObj.SetData(DataFormats.UnicodeText, true, snapshot.Text);
                }
                if (snapshot.Rtf is not null)
                {
                    dataObj.SetData(DataFormats.Rtf, true, snapshot.Rtf);
                }
                if (snapshot.Html is not null)
                {
                    dataObj.SetData(DataFormats.Html, true, snapshot.Html);
                }

                System.Windows.Forms.Clipboard.SetDataObject(dataObj, copy: true, retryTimes: 3, retryDelay: 15);
                return;
            }
            catch
            {
                Thread.Sleep(20);
            }
        }
    }

    public async Task<string?> CopySelectionAsync(int timeoutMs = 260)
    {
        TryClear();
        uint seqBefore = User32.GetClipboardSequenceNumber();

        InputSimulator.SendCtrlC();

        int elapsed = 0;
        const int pollMs = 10;
        while (elapsed < timeoutMs)
        {
            await Task.Delay(pollMs);
            elapsed += pollMs;

            if (User32.GetClipboardSequenceNumber() != seqBefore)
            {
                return TryGetUnicodeText();
            }
        }

        return null;
    }

    public async Task<bool> PasteTextAsync(string text)
    {
        if (!TrySetUnicodeText(text))
        {
            return false;
        }

        await Task.Delay(15);
        InputSimulator.SendCtrlV();
        // Allow target app (especially Chromium/Electron) time to process WM_PASTE before restoring clipboard.
        await Task.Delay(90);
        return true;
    }

    private static void TryClear()
    {
        for (int attempt = 0; attempt < 4; attempt++)
        {
            try
            {
                System.Windows.Forms.Clipboard.Clear();
                return;
            }
            catch
            {
                Thread.Sleep(15);
            }
        }
    }

    private static string? TryGetUnicodeText()
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            try
            {
                if (System.Windows.Forms.Clipboard.ContainsText(TextDataFormat.UnicodeText))
                {
                    return System.Windows.Forms.Clipboard.GetText(TextDataFormat.UnicodeText);
                }
                return null;
            }
            catch
            {
                Thread.Sleep(15);
            }
        }

        return null;
    }

    private static bool TrySetUnicodeText(string text)
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            try
            {
                System.Windows.Forms.Clipboard.SetText(text, TextDataFormat.UnicodeText);
                return true;
            }
            catch
            {
                Thread.Sleep(15);
            }
        }

        return false;
    }
}
