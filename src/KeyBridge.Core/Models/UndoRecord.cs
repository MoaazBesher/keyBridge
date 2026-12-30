namespace KeyBridge.Core.Models;

/// <summary>
/// Ephemeral in-memory record of the most recent conversion, used for Undo.
/// Never persisted to disk for user privacy.
/// </summary>
public sealed record UndoRecord(
    string OriginalText,
    string ConvertedText,
    string SourceLayoutId,
    string TargetLayoutId,
    nint WindowHandle,
    bool WasLineConversion,
    DateTimeOffset TimestampUtc);
