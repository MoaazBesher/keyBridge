using KeyBridge.Core.Layouts;

namespace KeyBridge.Core.Engine;

/// <summary>
/// Result of a keyboard layout conversion operation.
/// </summary>
public sealed record ConversionResult(
    string OriginalText,
    string ConvertedText,
    LayoutProfile SourceLayout,
    LayoutProfile TargetLayout,
    bool HasChanges);
