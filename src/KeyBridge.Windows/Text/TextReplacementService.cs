using KeyBridge.Core.Engine;
using KeyBridge.Core.Layouts;
using KeyBridge.Core.Models;
using KeyBridge.Windows.Clipboard;
using KeyBridge.Windows.Input;
using KeyBridge.Windows.Native;

namespace KeyBridge.Windows.Text;

public sealed record TextOperationResult(
    bool Success,
    string Message,
    ConversionResult? Conversion = null,
    bool UsedLineSelection = false,
    nint TargetWindow = 0);

/// <summary>
/// Orchestrates selected-text and current-line conversion as well as undo restoration
/// while preserving the user's clipboard contents.
/// </summary>
public sealed class TextReplacementService
{
    private readonly KeyboardConversionEngine _engine;
    private readonly ClipboardService _clipboard;
    private readonly SemaphoreSlim _operationLock = new(1, 1);

    public TextReplacementService(
        KeyboardConversionEngine engine,
        ClipboardService clipboard)
    {
        _engine = engine;
        _clipboard = clipboard;
    }

    public async Task<TextOperationResult> ConvertActiveTextAsync(
        AppSettings settings,
        LayoutProfile sourceLayout,
        LayoutProfile targetLayout)
    {
        if (!await _operationLock.WaitAsync(0))
        {
            return new TextOperationResult(false, "Conversion already in progress.");
        }

        ClipboardService.ClipboardSnapshot? snapshot = null;
        try
        {
            nint foregroundHwnd = User32.GetForegroundWindow();
            if (foregroundHwnd == nint.Zero)
            {
                return new TextOperationResult(false, "No active window found.");
            }

            await InputSimulator.WaitForModifiersReleaseAsync();
            snapshot = _clipboard.CaptureSnapshot();

            bool usedLineSelection = false;
            string? capturedText = null;

            if (settings.Conversion.DefaultMode == ConversionScopeMode.SelectedText)
            {
                capturedText = await _clipboard.CopySelectionAsync();
                if (string.IsNullOrEmpty(capturedText) && settings.Conversion.FallbackToCurrentLineWhenNoSelection)
                {
                    usedLineSelection = true;
                    capturedText = await SelectAndCopyCurrentLineAsync(settings.Conversion.LineMode);
                }
            }
            else
            {
                usedLineSelection = true;
                capturedText = await SelectAndCopyCurrentLineAsync(settings.Conversion.LineMode);
            }

            if (string.IsNullOrEmpty(capturedText))
            {
                return new TextOperationResult(false, "No text selected or available on current line.");
            }

            var options = new ConversionOptions
            {
                AutoDetectDirection = settings.Layouts.AutoDetectDirection,
                PreserveStandalonePunctuation = settings.Conversion.PreserveStandalonePunctuation
            };

            var conversion = _engine.ConvertAuto(
                capturedText,
                sourceLayout,
                targetLayout,
                options,
                defaultSource: sourceLayout);

            if (!conversion.HasChanges)
            {
                return new TextOperationResult(
                    false,
                    "Text did not require conversion.",
                    conversion,
                    usedLineSelection,
                    foregroundHwnd);
            }

            bool pasted = await _clipboard.PasteTextAsync(conversion.ConvertedText);
            if (!pasted)
            {
                return new TextOperationResult(false, "Failed to paste converted text.");
            }

            return new TextOperationResult(
                true,
                $"Converted {conversion.SourceLayout.DisplayName} → {conversion.TargetLayout.DisplayName}.",
                conversion,
                usedLineSelection,
                foregroundHwnd);
        }
        finally
        {
            if (snapshot is not null)
            {
                _clipboard.RestoreSnapshot(snapshot);
            }

            _operationLock.Release();
        }
    }

    public async Task<TextOperationResult> UndoLastConversionAsync(UndoRecord? lastUndo)
    {
        if (lastUndo is null)
        {
            return new TextOperationResult(false, "Nothing to undo.");
        }

        if (!await _operationLock.WaitAsync(0))
        {
            return new TextOperationResult(false, "Operation already in progress.");
        }

        ClipboardService.ClipboardSnapshot? snapshot = null;
        try
        {
            nint foregroundHwnd = User32.GetForegroundWindow();
            if (foregroundHwnd == nint.Zero || foregroundHwnd != lastUndo.WindowHandle)
            {
                return new TextOperationResult(false, "Original window is no longer active.");
            }

            await InputSimulator.WaitForModifiersReleaseAsync();
            snapshot = _clipboard.CaptureSnapshot();

            // Try current selection first; if nothing is selected and last conversion was a line, select the line.
            string? current = await _clipboard.CopySelectionAsync(180);
            if (string.IsNullOrEmpty(current) && lastUndo.WasLineConversion)
            {
                current = await SelectAndCopyCurrentLineAsync(LineSelectionMode.VisualLine);
            }

            if (!string.Equals(current, lastUndo.ConvertedText, StringComparison.Ordinal))
            {
                return new TextOperationResult(false, "Target text has changed and cannot be safely undone.");
            }

            bool pasted = await _clipboard.PasteTextAsync(lastUndo.OriginalText);
            return pasted
                ? new TextOperationResult(true, "Reverted last conversion.")
                : new TextOperationResult(false, "Failed to paste original text.");
        }
        finally
        {
            if (snapshot is not null)
            {
                _clipboard.RestoreSnapshot(snapshot);
            }

            _operationLock.Release();
        }
    }

    private async Task<string?> SelectAndCopyCurrentLineAsync(LineSelectionMode lineMode)
    {
        // Note: Standard Windows applications do not expose a universal cross-process line API.
        // Home -> Shift+End reliably selects the current visual line in Notepad, Word, VS Code,
        // Chrome, Edge, Telegram, and standard Edit/RichEdit controls.
        if (lineMode == LineSelectionMode.LogicalLine)
        {
            // Fall back to visual line selection if control does not expose paragraph boundaries.
            InputSimulator.SendHome();
            await Task.Delay(15);
            InputSimulator.SendShiftEnd();
            await Task.Delay(20);
            return await _clipboard.CopySelectionAsync();
        }

        InputSimulator.SendHome();
        await Task.Delay(15);
        InputSimulator.SendShiftEnd();
        await Task.Delay(20);
        return await _clipboard.CopySelectionAsync();
    }
}
