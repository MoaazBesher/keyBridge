using KeyBridge.Core.Layouts;
using KeyBridge.Core.Models;
using KeyBridge.Core.Settings;
using KeyBridge.Core.Updates;
using KeyBridge.Windows.Hotkeys;
using KeyBridge.Windows.Layouts;

namespace KeyBridge.Tests;

public sealed class SettingsAndWindowsTests
{
    [Fact]
    public void JsonSettingsStore_RoundTripsSettings_AndHandlesCorruptFile()
    {
        string tempFile = Path.Combine(Path.GetTempPath(), $"keybridge-test-{Guid.NewGuid():N}.json");
        try
        {
            var store = new JsonSettingsStore(tempFile);
            var settings = AppSettings.CreateDefault();
            settings.General.StartWithWindows = true;
            settings.Conversion.DefaultMode = ConversionScopeMode.CurrentLine;
            settings.AfterConversion.LanguageBehavior = PostConversionLanguageBehavior.RestoreOriginal;

            store.Save(settings);
            var loaded = store.Load();

            Assert.True(loaded.General.StartWithWindows);
            Assert.Equal(ConversionScopeMode.CurrentLine, loaded.Conversion.DefaultMode);
            Assert.Equal(PostConversionLanguageBehavior.RestoreOriginal, loaded.AfterConversion.LanguageBehavior);

            File.WriteAllText(tempFile, "{ invalid json");
            var fallback = store.Load();
            Assert.Equal(ConversionScopeMode.SelectedText, fallback.Conversion.DefaultMode);
        }
        finally
        {
            File.Delete(tempFile);
        }
    }

    [Fact]
    public void GlobalHotkeyManager_DetectsDuplicateShortcutConflicts()
    {
        using var manager = new GlobalHotkeyManager();
        var shortcuts = new ShortcutSettings
        {
            Convert = new ShortcutBinding(ShortcutModifiers.Control | ShortcutModifiers.Alt, 0x79), // Ctrl+Alt+F10
            Undo = new ShortcutBinding(ShortcutModifiers.Control | ShortcutModifiers.Alt, 0x79),    // Duplicate!
            ToggleEnabled = new ShortcutBinding(ShortcutModifiers.None, 0, enabled: false),
            OpenSettings = new ShortcutBinding(ShortcutModifiers.None, 0, enabled: false)
        };

        var result = manager.ApplyShortcuts(shortcuts);
        Assert.False(result.AllSucceeded);
        Assert.Single(result.Registered);
        Assert.Single(result.Errors);
        Assert.Contains("conflicts", result.Errors[0].Message, StringComparison.OrdinalIgnoreCase);

        manager.UnregisterAll();
    }

    [Fact]
    public void WindowsKeyboardLayoutManager_DetectsAtLeastOneInstalledLayout()
    {
        var registry = new LayoutRegistry();
        var manager = new WindowsKeyboardLayoutManager(registry);
        var layouts = manager.GetInstalledLayouts();

        Assert.NotEmpty(layouts);
    }

    [Fact]
    public void UpdateChecker_ParseManifest_DetectsNewerAndCurrentVersions()
    {
        const string newerJson = """
            {
              "version": "1.2.0",
              "releaseUrl": "https://github.com/MoaazBesher/keyBridge/releases/latest",
              "notes": "Bug fixes"
            }
            """;

        var newer = UpdateChecker.ParseManifest(newerJson, new Version(1, 0, 0));
        Assert.True(newer.Succeeded);
        Assert.True(newer.IsUpdateAvailable);
        Assert.Equal(new Version(1, 2, 0), newer.LatestVersion);
        Assert.Equal("https://github.com/MoaazBesher/keyBridge/releases/latest", newer.ReleaseUrl);

        var same = UpdateChecker.ParseManifest(newerJson, new Version(1, 2, 0));
        Assert.True(same.Succeeded);
        Assert.False(same.IsUpdateAvailable);

        var invalid = UpdateChecker.ParseManifest("{ bad", new Version(1, 0, 0));
        Assert.False(invalid.Succeeded);
        Assert.False(invalid.IsUpdateAvailable);
    }
}
