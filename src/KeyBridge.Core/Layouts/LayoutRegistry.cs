namespace KeyBridge.Core.Layouts;

/// <summary>
/// Manages available keyboard layout profiles (built-in and dynamically discovered).
/// </summary>
public sealed class LayoutRegistry
{
    private readonly Dictionary<string, LayoutProfile> _profiles = new(StringComparer.OrdinalIgnoreCase);

    public LayoutRegistry()
    {
        foreach (var profile in BuiltInLayouts.All)
        {
            _profiles[profile.Id] = profile;
        }
    }

    public IReadOnlyCollection<LayoutProfile> All => _profiles.Values;

    public void RegisterOrUpdate(LayoutProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        _profiles[profile.Id] = profile;
    }

    public LayoutProfile? GetById(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        return _profiles.TryGetValue(id, out var profile) ? profile : null;
    }

    public LayoutProfile? FindByKlidOrLangId(string? klid, ushort langId)
    {
        if (!string.IsNullOrWhiteSpace(klid))
        {
            var exact = _profiles.Values.FirstOrDefault(p =>
                string.Equals(p.Klid, klid, StringComparison.OrdinalIgnoreCase));
            if (exact is not null)
            {
                return exact;
            }
        }

        // Match primary language ID if exact KLID isn't registered (e.g. ar-EG 0x0C01 -> ar-101)
        ushort primaryLang = (ushort)(langId & 0x03FF);
        return _profiles.Values.FirstOrDefault(p => p.LangId == langId)
            ?? _profiles.Values.FirstOrDefault(p => (p.LangId & 0x03FF) == primaryLang);
    }
}
