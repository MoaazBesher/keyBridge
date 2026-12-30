using System.Text;
using KeyBridge.Core.Layouts;

namespace KeyBridge.Core.Engine;

/// <summary>
/// Converts text between keyboard layouts based on physical key positions.
/// </summary>
public sealed class KeyboardConversionEngine
{
    private static readonly HashSet<char> StandalonePunctuation = ['.', ',', '(', ')', '/', ':', ';', '"', '\''];

    /// <summary>
    /// Converts <paramref name="text"/> from <paramref name="source"/> layout to <paramref name="target"/> layout.
    /// </summary>
    public string Convert(
        string text,
        LayoutProfile source,
        LayoutProfile target,
        ConversionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        if (string.IsNullOrEmpty(text) || ReferenceEquals(source, target) || source.Id == target.Id)
        {
            return text;
        }

        options ??= new ConversionOptions();
        var sb = new StringBuilder(text.Length);
        int maxLen = source.MaxOutputLength;
        int i = 0;

        while (i < text.Length)
        {
            char current = text[i];

            // Always preserve whitespace and line breaks verbatim.
            if (current is ' ' or '\t' or '\r' or '\n')
            {
                sb.Append(current);
                i++;
                continue;
            }

            if (options.PreserveStandalonePunctuation &&
                StandalonePunctuation.Contains(current) &&
                !IsAdjacentToExclusiveSourceChar(text, i, source, target))
            {
                sb.Append(current);
                i++;
                continue;
            }

            bool matched = false;
            int tryMax = Math.Min(maxLen, text.Length - i);

            for (int len = tryMax; len >= 1; len--)
            {
                string slice = text.Substring(i, len);
                if (source.TryGetPhysicalKey(slice, out var physKey) &&
                    target.TryGetOutput(physKey, out string mapped))
                {
                    sb.Append(mapped);
                    i += len;
                    matched = true;
                    break;
                }
            }

            if (!matched)
            {
                sb.Append(current);
                i++;
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Detects the likely conversion direction between <paramref name="layoutA"/> and <paramref name="layoutB"/>.
    /// Returns null if the direction is ambiguous.
    /// </summary>
    public (LayoutProfile Source, LayoutProfile Target)? DetectDirection(
        string text,
        LayoutProfile layoutA,
        LayoutProfile layoutB)
    {
        ArgumentNullException.ThrowIfNull(layoutA);
        ArgumentNullException.ThrowIfNull(layoutB);

        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        int scoreA = 0;
        int scoreB = 0;

        foreach (char ch in text)
        {
            bool inA = layoutA.ContainsOutputChar(ch);
            bool inB = layoutB.ContainsOutputChar(ch);

            if (inA && !inB)
            {
                scoreA++;
            }
            else if (inB && !inA)
            {
                scoreB++;
            }
        }

        if (scoreA > scoreB)
        {
            return (layoutA, layoutB);
        }

        if (scoreB > scoreA)
        {
            return (layoutB, layoutA);
        }

        return null;
    }

    /// <summary>
    /// Converts <paramref name="text"/> automatically detecting direction between <paramref name="layoutA"/> and <paramref name="layoutB"/>,
    /// falling back to <paramref name="defaultSource"/> -> other layout when ambiguous.
    /// </summary>
    public ConversionResult ConvertAuto(
        string text,
        LayoutProfile layoutA,
        LayoutProfile layoutB,
        ConversionOptions? options = null,
        LayoutProfile? defaultSource = null)
    {
        ArgumentNullException.ThrowIfNull(layoutA);
        ArgumentNullException.ThrowIfNull(layoutB);

        options ??= new ConversionOptions();

        LayoutProfile source = defaultSource ?? layoutA;
        LayoutProfile target = ReferenceEquals(source, layoutA) ? layoutB : layoutA;

        if (options.AutoDetectDirection)
        {
            var detected = DetectDirection(text, layoutA, layoutB);
            if (detected is not null)
            {
                source = detected.Value.Source;
                target = detected.Value.Target;
            }
        }

        string converted = Convert(text, source, target, options);
        return new ConversionResult(
            text,
            converted,
            source,
            target,
            !string.Equals(text, converted, StringComparison.Ordinal));
    }

    private static bool IsAdjacentToExclusiveSourceChar(
        string text,
        int index,
        LayoutProfile source,
        LayoutProfile target)
    {
        if (index > 0)
        {
            char prev = text[index - 1];
            if (source.ContainsOutputChar(prev) && !target.ContainsOutputChar(prev))
            {
                return true;
            }
        }

        if (index + 1 < text.Length)
        {
            char next = text[index + 1];
            if (source.ContainsOutputChar(next) && !target.ContainsOutputChar(next))
            {
                return true;
            }
        }

        return false;
    }
}
