using KeyBridge.Core.Models;

namespace KeyBridge.Core.Layouts;

/// <summary>
/// Represents a keyboard layout profile mapping physical keys to produced character sequences.
/// </summary>
public sealed class LayoutProfile
{
    private readonly Dictionary<PhysicalKey, string> _keyMap;
    private readonly Dictionary<string, PhysicalKey> _outputToKey;
    private readonly HashSet<char> _distinctChars;

    public string Id { get; }
    public string DisplayName { get; }
    public string LanguageTag { get; }
    public string Klid { get; }
    public ushort LangId { get; }
    public bool IsRightToLeft { get; }
    public bool IsBuiltIn { get; }
    public int MaxOutputLength { get; }

    public IReadOnlyDictionary<PhysicalKey, string> KeyMap => _keyMap;

    public LayoutProfile(
        string id,
        string displayName,
        string languageTag,
        string klid,
        ushort langId,
        bool isRightToLeft,
        IReadOnlyDictionary<PhysicalKey, string> keyMap,
        bool isBuiltIn = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(keyMap);

        Id = id;
        DisplayName = displayName;
        LanguageTag = languageTag;
        Klid = klid;
        LangId = langId;
        IsRightToLeft = isRightToLeft;
        IsBuiltIn = isBuiltIn;

        _keyMap = new Dictionary<PhysicalKey, string>(keyMap);
        _outputToKey = new Dictionary<string, PhysicalKey>(StringComparer.Ordinal);
        _distinctChars = new HashSet<char>();

        int maxLen = 1;
        foreach (var (key, output) in _keyMap)
        {
            if (string.IsNullOrEmpty(output))
            {
                continue;
            }

            if (output.Length > maxLen)
            {
                maxLen = output.Length;
            }

            _outputToKey.TryAdd(output, key);
            foreach (char ch in output)
            {
                _distinctChars.Add(ch);
            }
        }

        MaxOutputLength = maxLen;
    }

    public bool TryGetOutput(PhysicalKey key, out string output) =>
        _keyMap.TryGetValue(key, out output!);

    public bool TryGetPhysicalKey(string output, out PhysicalKey key) =>
        _outputToKey.TryGetValue(output, out key);

    public bool ContainsOutputChar(char ch) => _distinctChars.Contains(ch);
}
