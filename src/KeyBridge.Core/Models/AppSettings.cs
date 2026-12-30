using KeyBridge.Core.Layouts;

namespace KeyBridge.Core.Models;

public enum ConversionScopeMode
{
    SelectedText = 0,
    CurrentLine = 1
}

public enum LineSelectionMode
{
    VisualLine = 0,
    LogicalLine = 1
}

public enum PostConversionLanguageBehavior
{
    KeepCurrent = 0,
    SwitchToTarget = 1,
    RestoreOriginal = 2
}

public enum NotificationDisplayMode
{
    Silent = 0,
    SuccessNotification = 1
}

[Flags]
public enum ShortcutModifiers
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Win = 8
}

public sealed class ShortcutBinding
{
    public bool Enabled { get; set; } = true;
    public ShortcutModifiers Modifiers { get; set; }
    public int VirtualKey { get; set; }

    public ShortcutBinding() { }

    public ShortcutBinding(ShortcutModifiers modifiers, int virtualKey, bool enabled = true)
    {
        Modifiers = modifiers;
        VirtualKey = virtualKey;
        Enabled = enabled;
    }

    public string FormatDisplay()
    {
        if (!Enabled || VirtualKey == 0)
        {
            return "Disabled";
        }

        var parts = new List<string>(5);
        if (Modifiers.HasFlag(ShortcutModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(ShortcutModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(ShortcutModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(ShortcutModifiers.Win)) parts.Add("Win");
        parts.Add(FormatKeyName(VirtualKey));
        return string.Join(" + ", parts);
    }

    private static string FormatKeyName(int vk) => vk switch
    {
        >= 0x41 and <= 0x5A => ((char)vk).ToString(),
        >= 0x30 and <= 0x39 => ((char)vk).ToString(),
        >= 0x70 and <= 0x87 => $"F{vk - 0x6F}",
        0x10 => "Shift",
        0x11 => "Ctrl",
        0x12 => "Alt",
        0x20 => "Space",
        0x0D => "Enter",
        0x09 => "Tab",
        0x1B => "Esc",
        0xC0 => "`",
        0xBC => ",",
        0xBE => ".",
        0xBF => "/",
        0xBA => ";",
        0xDE => "'",
        0xDB => "[",
        0xDD => "]",
        0xDC => "\\",
        0xBD => "-",
        0xBB => "=",
        0x13 => "Pause",
        _ => $"Key(0x{vk:X2})"
    };
}

public sealed class LayoutPairConfig
{
    public string Name { get; set; } = string.Empty;
    public string SourceLayoutId { get; set; } = BuiltInLayouts.EnglishUsId;
    public string TargetLayoutId { get; set; } = BuiltInLayouts.Arabic101Id;
}

public sealed class GeneralSettings
{
    public bool StartWithWindows { get; set; } = false;
    public bool RunInBackground { get; set; } = true;
    public bool ShowTrayIcon { get; set; } = true;
    public bool LaunchMinimized { get; set; } = true;
    public bool Enabled { get; set; } = true;
    public bool CheckForUpdatesOnStartup { get; set; } = true;
}

public sealed class ConversionBehaviorSettings
{
    public ConversionScopeMode DefaultMode { get; set; } = ConversionScopeMode.SelectedText;
    public LineSelectionMode LineMode { get; set; } = LineSelectionMode.VisualLine;
    public bool FallbackToCurrentLineWhenNoSelection { get; set; } = true;
    public bool PreserveStandalonePunctuation { get; set; } = false;
}

public sealed class LanguageLayoutSettings
{
    public string SourceLayoutId { get; set; } = BuiltInLayouts.EnglishUsId;
    public string TargetLayoutId { get; set; } = BuiltInLayouts.Arabic101Id;
    public bool AutoDetectDirection { get; set; } = true;
    public List<LayoutPairConfig> LayoutPairs { get; set; } =
    [
        new LayoutPairConfig
        {
            Name = "English (US) ↔ Arabic (101)",
            SourceLayoutId = BuiltInLayouts.EnglishUsId,
            TargetLayoutId = BuiltInLayouts.Arabic101Id
        }
    ];
}

public sealed class ShortcutSettings
{
    // Default: Alt+Shift (convert), Ctrl+Alt+Z (undo), Ctrl+Alt+K (toggle), Ctrl+Alt+S (settings)
    public ShortcutBinding Convert { get; set; } = new(ShortcutModifiers.Alt, 0x10);
    public ShortcutBinding Undo { get; set; } = new(ShortcutModifiers.Control | ShortcutModifiers.Alt, 0x5A);
    public ShortcutBinding ToggleEnabled { get; set; } = new(ShortcutModifiers.Control | ShortcutModifiers.Alt, 0x4B);
    public ShortcutBinding OpenSettings { get; set; } = new(ShortcutModifiers.Control | ShortcutModifiers.Alt, 0x53);
}

public sealed class AfterConversionSettings
{
    public PostConversionLanguageBehavior LanguageBehavior { get; set; } = PostConversionLanguageBehavior.SwitchToTarget;
}

public sealed class NotificationSettings
{
    public NotificationDisplayMode Mode { get; set; } = NotificationDisplayMode.Silent;
    public bool PlaySound { get; set; } = false;
    public bool ShowErrors { get; set; } = true;
}

/// <summary>
/// Root application settings persisted locally as JSON.
/// </summary>
public sealed class AppSettings
{
    public int SchemaVersion { get; set; } = 1;
    public GeneralSettings General { get; set; } = new();
    public ConversionBehaviorSettings Conversion { get; set; } = new();
    public LanguageLayoutSettings Layouts { get; set; } = new();
    public ShortcutSettings Shortcuts { get; set; } = new();
    public AfterConversionSettings AfterConversion { get; set; } = new();
    public NotificationSettings Notifications { get; set; } = new();

    public static AppSettings CreateDefault() => new();
}
