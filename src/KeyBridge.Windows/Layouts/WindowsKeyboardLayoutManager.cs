using System.Globalization;
using System.Text;
using KeyBridge.Core.Layouts;
using KeyBridge.Core.Models;
using KeyBridge.Windows.Native;

namespace KeyBridge.Windows.Layouts;

public sealed record InstalledKeyboardLayout(
    nint Hkl,
    ushort LangId,
    string Klid,
    string DisplayName,
    LayoutProfile? MatchedProfile);

/// <summary>
/// Detects installed Windows keyboard layouts, probes custom layouts via ToUnicodeEx,
/// and switches the active input language of foreground windows.
/// </summary>
public sealed class WindowsKeyboardLayoutManager
{
    private static readonly ushort[] StandardPrintableVirtualKeys =
    [
        0xC0, 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39, 0x30, 0xBD, 0xBB,
        0x51, 0x57, 0x45, 0x52, 0x54, 0x59, 0x55, 0x49, 0x4F, 0x50, 0xDB, 0xDD, 0xDC,
        0x41, 0x53, 0x44, 0x46, 0x47, 0x48, 0x4A, 0x4B, 0x4C, 0xBA, 0xDE,
        0x5A, 0x58, 0x43, 0x56, 0x42, 0x4E, 0x4D, 0xBC, 0xBE, 0xBF
    ];

    private readonly LayoutRegistry _registry;

    public WindowsKeyboardLayoutManager(LayoutRegistry registry)
    {
        _registry = registry;
    }

    public IReadOnlyList<InstalledKeyboardLayout> GetInstalledLayouts()
    {
        int count = User32.GetKeyboardLayoutList(0, null);
        if (count <= 0)
        {
            return [];
        }

        var hkls = new nint[count];
        int actual = User32.GetKeyboardLayoutList(count, hkls);
        var result = new List<InstalledKeyboardLayout>(actual);

        for (int i = 0; i < actual; i++)
        {
            nint hkl = hkls[i];
            ushort langId = (ushort)((long)hkl & 0xFFFF);
            ushort layoutId = (ushort)(((long)hkl >> 16) & 0xFFFF);
            string klid = $"{layoutId:X4}{langId:X4}";

            string displayName;
            try
            {
                var culture = CultureInfo.GetCultureInfo(langId);
                displayName = $"{culture.DisplayName} (0x{langId:X4})";
            }
            catch
            {
                displayName = $"Layout 0x{langId:X4}";
            }

            var profile = _registry.FindByKlidOrLangId(klid, langId);
            if (profile is null)
            {
                profile = ProbeProfileFromHkl(hkl, langId, klid, displayName);
                _registry.RegisterOrUpdate(profile);
            }

            result.Add(new InstalledKeyboardLayout(hkl, langId, klid, displayName, profile));
        }

        return result;
    }

    public nint GetForegroundWindowHandle() => User32.GetForegroundWindow();

    public static void TrimWorkingSet()
    {
        try
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, blocking: false);
            using var proc = System.Diagnostics.Process.GetCurrentProcess();
            User32.SetProcessWorkingSetSize(proc.Handle, new nint(-1), new nint(-1));
        }
        catch
        {
            // Best-effort memory trim.
        }
    }

    public nint GetForegroundWindowLayout(nint foregroundHwnd)
    {
        if (foregroundHwnd == nint.Zero)
        {
            return nint.Zero;
        }

        uint threadId = User32.GetWindowThreadProcessId(foregroundHwnd, out _);
        return threadId == 0 ? nint.Zero : User32.GetKeyboardLayout(threadId);
    }

    public void SwitchWindowLayout(nint foregroundHwnd, LayoutProfile targetLayout)
    {
        if (foregroundHwnd == nint.Zero)
        {
            return;
        }

        nint targetHkl = ResolveHklForProfile(targetLayout);
        if (targetHkl != nint.Zero)
        {
            User32.PostMessage(foregroundHwnd, User32.WM_INPUTLANGCHANGEREQUEST, nint.Zero, targetHkl);
        }
    }

    public void ApplyPostConversionBehavior(
        nint foregroundHwnd,
        nint originalHkl,
        LayoutProfile targetLayout,
        PostConversionLanguageBehavior behavior)
    {
        if (foregroundHwnd == nint.Zero)
        {
            return;
        }

        switch (behavior)
        {
            case PostConversionLanguageBehavior.KeepCurrent:
                break;

            case PostConversionLanguageBehavior.SwitchToTarget:
                SwitchWindowLayout(foregroundHwnd, targetLayout);
                break;

            case PostConversionLanguageBehavior.RestoreOriginal:
                if (originalHkl != nint.Zero)
                {
                    User32.PostMessage(foregroundHwnd, User32.WM_INPUTLANGCHANGEREQUEST, nint.Zero, originalHkl);
                }
                break;
        }
    }

    private nint ResolveHklForProfile(LayoutProfile profile)
    {
        var installed = GetInstalledLayouts();
        var exact = installed.FirstOrDefault(l =>
            string.Equals(l.Klid, profile.Klid, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact.Hkl;
        }

        ushort primaryLang = (ushort)(profile.LangId & 0x03FF);
        var byLang = installed.FirstOrDefault(l => l.LangId == profile.LangId)
            ?? installed.FirstOrDefault(l => (l.LangId & 0x03FF) == primaryLang);

        // Never call LoadKeyboardLayout here: only switch among layouts already installed on the user's PC.
        return byLang?.Hkl ?? nint.Zero;
    }

    private static LayoutProfile ProbeProfileFromHkl(nint hkl, ushort langId, string klid, string displayName)
    {
        var map = new Dictionary<PhysicalKey, string>();
        var unshiftedState = new byte[256];
        var shiftedState = new byte[256];
        shiftedState[0x10] = 0x80;

        foreach (ushort vk in StandardPrintableVirtualKeys)
        {
            uint sc = User32.MapVirtualKeyEx(vk, 0, hkl);
            string unshifted = ProbeChar(vk, sc, unshiftedState, hkl);
            if (!string.IsNullOrEmpty(unshifted))
            {
                map[new PhysicalKey(vk, false)] = unshifted;
            }

            string shifted = ProbeChar(vk, sc, shiftedState, hkl);
            if (!string.IsNullOrEmpty(shifted))
            {
                map[new PhysicalKey(vk, true)] = shifted;
            }
        }

        bool isRtl = false;
        string langTag = $"0x{langId:X4}";
        try
        {
            var culture = CultureInfo.GetCultureInfo(langId);
            isRtl = culture.TextInfo.IsRightToLeft;
            langTag = culture.Name;
        }
        catch
        {
            // Keep fallback values.
        }

        return new LayoutProfile(
            id: $"win-{klid}",
            displayName: displayName,
            languageTag: langTag,
            klid: klid,
            langId: langId,
            isRightToLeft: isRtl,
            keyMap: map,
            isBuiltIn: false);
    }

    private static string ProbeChar(uint vk, uint sc, byte[] keyState, nint hkl)
    {
        var sb = new StringBuilder(16);
        int rc = User32.ToUnicodeEx(vk, sc, keyState, sb, sb.Capacity, 0, hkl);
        if (rc < 0)
        {
            // Clear dead-key state
            User32.ToUnicodeEx(vk, sc, new byte[256], new StringBuilder(16), 16, 0, hkl);
            return string.Empty;
        }

        return rc > 0 && rc <= sb.Length ? sb.ToString(0, rc) : string.Empty;
    }
}
