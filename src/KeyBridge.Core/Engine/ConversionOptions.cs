namespace KeyBridge.Core.Engine;

/// <summary>
/// Options controlling how <see cref="KeyboardConversionEngine"/> transforms text.
/// </summary>
public sealed record ConversionOptions
{
    public bool AutoDetectDirection { get; init; } = true;

    /// <summary>
    /// When true, common sentence punctuation (e.g. '.', ',', '(', ')') is preserved when not adjacent to source-layout letters.
    /// When false (default), strict physical-key mapping is applied (e.g. "h.d;" -> "ازيك").
    /// </summary>
    public bool PreserveStandalonePunctuation { get; init; } = false;
}
