using System.Diagnostics;
using System.Media;
using KeyBridge.App.Resources;
using KeyBridge.App.Services;
using KeyBridge.App.UI;
using KeyBridge.Core.Engine;
using KeyBridge.Core.Layouts;
using KeyBridge.Core.Models;
using KeyBridge.Core.Settings;
using KeyBridge.Core.Updates;
using KeyBridge.Windows.Clipboard;
using KeyBridge.Windows.Hotkeys;
using KeyBridge.Windows.Layouts;
using KeyBridge.Windows.Startup;
using KeyBridge.Windows.Text;
using Microsoft.Win32;

namespace KeyBridge.App.Tray;

/// <summary>
/// Always-on background application context managing System Tray, global hotkeys,
/// conversion execution, and the on-demand Settings window.
/// </summary>
internal sealed class KeyBridgeApplicationContext : ApplicationContext
{
    private readonly LayoutRegistry _layoutRegistry = new();
    private readonly KeyboardConversionEngine _engine = new();
    private readonly ClipboardService _clipboard = new();
    private readonly TextReplacementService _textService;
    private readonly WindowsKeyboardLayoutManager _layoutManager;
    private readonly JsonSettingsStore _settingsStore = new();
    private readonly WindowsStartupManager _startupManager = new();
    private readonly GlobalHotkeyManager _hotkeyManager = new();
    private readonly UpdateChecker _updateChecker = new();
    private readonly SingleInstanceGuard _instanceGuard;
    private readonly SynchronizationContext? _uiSyncContext;

    private readonly NotifyIcon _trayIcon;
    private readonly ToolStripMenuItem _statusMenuItem;
    private readonly ToolStripMenuItem _toggleMenuItem;

    private AppSettings _settings;
    private HotkeyRegistrationResult _lastHotkeyResult = new([], []);
    private UndoRecord? _lastUndo;
    private SettingsForm? _settingsForm;
    private UpdateNotificationForm? _updateForm;
    private Icon? _enabledIcon;
    private Icon? _disabledIcon;
    private Version? _dismissedUpdateVersion;
    private bool _exiting;

    public KeyBridgeApplicationContext(SingleInstanceGuard instanceGuard, bool forceMinimized)
    {
        _instanceGuard = instanceGuard;
        _uiSyncContext = SynchronizationContext.Current;
        _textService = new TextReplacementService(_engine, _clipboard);
        _layoutManager = new WindowsKeyboardLayoutManager(_layoutRegistry);

        _settings = _settingsStore.Load();
        // Sync startup checkbox with actual HKCU Run registry state
        _settings.General.StartWithWindows = _startupManager.IsEnabled();

        // Pre-discover installed Windows layouts
        _layoutManager.GetInstalledLayouts();

        _enabledIcon = AppIconFactory.CreateTrayIcon(enabled: true);
        _disabledIcon = AppIconFactory.CreateTrayIcon(enabled: false);

        _statusMenuItem = new ToolStripMenuItem("KeyBridge") { Enabled = false };
        _toggleMenuItem = new ToolStripMenuItem("Enabled", null, (_, _) => ToggleEnabled())
        {
            Checked = _settings.General.Enabled
        };

        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add(_statusMenuItem);
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(_toggleMenuItem);
        contextMenu.Items.Add(new ToolStripMenuItem("Open Settings...", null, (_, _) => ShowSettings()));
        contextMenu.Items.Add(new ToolStripMenuItem("Check for Updates...", null, async (_, _) => await CheckForUpdatesAsync(manual: true)));
        contextMenu.Items.Add(new ToolStripMenuItem("Show Status", null, (_, _) => ShowStatusBalloon()));
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(new ToolStripMenuItem("Exit", null, (_, _) => ExitApplication()));

        _trayIcon = new NotifyIcon
        {
            ContextMenuStrip = contextMenu,
            Visible = _settings.General.ShowTrayIcon
        };
        _trayIcon.DoubleClick += (_, _) => ShowSettings();

        _hotkeyManager.HotkeyPressed += OnHotkeyPressed;
        ApplyHotkeys();
        UpdateTrayVisualState();

        SystemEvents.SessionEnding += OnSessionEnding;
        _instanceGuard.ListenForSecondaryLaunches(() =>
        {
            if (_uiSyncContext is not null)
            {
                _uiSyncContext.Post(_ => ShowSettings(), null);
            }
            else
            {
                ShowSettings();
            }
        });

        if (!forceMinimized && !_settings.General.LaunchMinimized)
        {
            ShowSettings();
        }

        if (_settings.General.CheckForUpdatesOnStartup)
        {
            _ = ScheduleStartupUpdateCheckAsync();
        }
        else
        {
            _ = ScheduleInitialTrimAsync();
        }
    }

    private async Task ScheduleInitialTrimAsync()
    {
        await Task.Delay(1500);
        if (!_exiting)
        {
            WindowsKeyboardLayoutManager.TrimWorkingSet();
        }
    }

    public async Task CheckForUpdatesAsync(bool manual)
    {
        var currentVersion = typeof(KeyBridgeApplicationContext).Assembly.GetName().Version ?? new Version(1, 0, 0);
        var result = await _updateChecker.CheckForUpdatesAsync(currentVersion);

        if (!result.Succeeded)
        {
            if (manual)
            {
                MessageBox.Show(
                    "Unable to reach the update server. Please check your internet connection.",
                    "KeyBridge Updates",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            return;
        }

        if (result.IsUpdateAvailable && result.LatestVersion is not null)
        {
            if (!manual && _dismissedUpdateVersion == result.LatestVersion)
            {
                return;
            }

            string releaseUrl = result.ReleaseUrl ?? UpdateChecker.DefaultReleasesUrl;
            string downloadUrl = result.DownloadUrl ?? UpdateChecker.DefaultDownloadUrl;
            string stagedPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "KeyBridge",
                "updates",
                $"KeyBridge-v{result.LatestVersion}.exe");

            bool downloaded = await _updateChecker.DownloadUpdateAsync(downloadUrl, stagedPath);
            if (_exiting)
            {
                return;
            }

            ShowPinnedUpdateNotification(result.LatestVersion, result.Notes, releaseUrl, stagedPath, downloaded);
        }
        else if (manual)
        {
            MessageBox.Show(
                $"You are already running the latest version (v{currentVersion.ToString(3)}).",
                "KeyBridge Updates",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }

    private void ShowPinnedUpdateNotification(
        Version latestVersion,
        string? notes,
        string releaseUrl,
        string stagedPath,
        bool isDownloaded)
    {
        if (_updateForm is not null && !_updateForm.IsDisposed)
        {
            _updateForm.Close();
            _updateForm.Dispose();
        }

        _updateForm = new UpdateNotificationForm(latestVersion, notes, isDownloaded);
        _updateForm.ReleaseNotesRequested += (_, _) => OpenUrl(releaseUrl);
        _updateForm.Dismissed += (_, _) => _dismissedUpdateVersion = latestVersion;
        _updateForm.InstallRequested += (_, _) =>
        {
            if (isDownloaded && File.Exists(stagedPath))
            {
                ApplyDownloadedUpdateAndRestart(stagedPath);
            }
            else
            {
                OpenUrl(releaseUrl);
            }
        };
        _updateForm.Show();
    }

    private void ApplyDownloadedUpdateAndRestart(string stagedExePath)
    {
        string? currentExe = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(currentExe) || !File.Exists(stagedExePath))
        {
            return;
        }

        int pid = Environment.ProcessId;
        string escapedStaged = stagedExePath.Replace("'", "''");
        string escapedTarget = currentExe.Replace("'", "''");

        string script =
            $"$p = Get-Process -Id {pid} -ErrorAction SilentlyContinue; " +
            $"if ($p) {{ $p.WaitForExit(10000) | Out-Null }}; " +
            $"Start-Sleep -Milliseconds 300; " +
            $"Copy-Item -LiteralPath '{escapedStaged}' -Destination '{escapedTarget}' -Force; " +
            $"Remove-Item -LiteralPath '{escapedStaged}' -Force -ErrorAction SilentlyContinue; " +
            $"Start-Process -FilePath '{escapedTarget}' -ArgumentList '--minimized'";

        Process.Start(new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -Command \"{script}\"",
            CreateNoWindow = true,
            UseShellExecute = false
        });

        ExitApplication();
    }

    private async Task ScheduleStartupUpdateCheckAsync()
    {
        await Task.Delay(5000);
        if (!_exiting)
        {
            await CheckForUpdatesAsync(manual: false);
            WindowsKeyboardLayoutManager.TrimWorkingSet();
        }
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // Ignore browser launch failures.
        }
    }

    public AppSettings CurrentSettings => _settings;
    public LayoutRegistry LayoutRegistry => _layoutRegistry;
    public WindowsKeyboardLayoutManager LayoutManager => _layoutManager;
    public HotkeyRegistrationResult LastHotkeyResult => _lastHotkeyResult;

    public void ApplyAndSaveSettings(AppSettings updated)
    {
        _settings = updated;
        _startupManager.SetEnabled(_settings.General.StartWithWindows);
        _settingsStore.Save(_settings);

        _trayIcon.Visible = _settings.General.ShowTrayIcon;
        ApplyHotkeys();
        UpdateTrayVisualState();
    }

    public void ShowSettings()
    {
        if (_settingsForm is null || _settingsForm.IsDisposed)
        {
            _settingsForm = new SettingsForm(this);
            _settingsForm.FormClosed += (_, _) =>
            {
                _settingsForm = null;
                WindowsKeyboardLayoutManager.TrimWorkingSet();
            };
        }

        if (!_settingsForm.Visible)
        {
            _settingsForm.Show();
        }

        if (_settingsForm.WindowState == FormWindowState.Minimized)
        {
            _settingsForm.WindowState = FormWindowState.Normal;
        }

        _settingsForm.Activate();
    }

    private void ApplyHotkeys()
    {
        _lastHotkeyResult = _hotkeyManager.ApplyShortcuts(_settings.Shortcuts);

        if (!_lastHotkeyResult.AllSucceeded && _settings.Notifications.ShowErrors)
        {
            string message = string.Join(Environment.NewLine, _lastHotkeyResult.Errors.Select(e => e.Message));
            ShowBalloon("KeyBridge Shortcut Conflict", message, ToolTipIcon.Warning);
        }
    }

    private async void OnHotkeyPressed(object? sender, HotkeyAction action)
    {
        try
        {
            switch (action)
            {
                case HotkeyAction.ToggleEnabled:
                    ToggleEnabled();
                    break;

                case HotkeyAction.OpenSettings:
                    ShowSettings();
                    break;

                case HotkeyAction.Convert:
                    if (_settings.General.Enabled)
                    {
                        await ExecuteConvertAsync();
                    }
                    break;

                case HotkeyAction.Undo:
                    if (_settings.General.Enabled)
                    {
                        await ExecuteUndoAsync();
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            if (_settings.Notifications.ShowErrors)
            {
                ShowBalloon("KeyBridge Error", ex.Message, ToolTipIcon.Error);
            }
        }
    }

    private async Task ExecuteConvertAsync()
    {
        var source = _layoutRegistry.GetById(_settings.Layouts.SourceLayoutId) ?? BuiltInLayouts.EnglishUs;
        var target = _layoutRegistry.GetById(_settings.Layouts.TargetLayoutId) ?? BuiltInLayouts.Arabic101;

        nint foregroundHwnd = _layoutManager.GetForegroundWindowHandle();
        nint originalHkl = _layoutManager.GetForegroundWindowLayout(foregroundHwnd);

        var result = await _textService.ConvertActiveTextAsync(_settings, source, target);
        if (!result.Success || result.Conversion is null)
        {
            if (_settings.Notifications.ShowErrors &&
                result.Message != "Text did not require conversion.")
            {
                ShowBalloon("KeyBridge", result.Message, ToolTipIcon.Info);
            }
            return;
        }

        _lastUndo = new UndoRecord(
            result.Conversion.OriginalText,
            result.Conversion.ConvertedText,
            result.Conversion.SourceLayout.Id,
            result.Conversion.TargetLayout.Id,
            result.TargetWindow,
            result.UsedLineSelection,
            DateTimeOffset.UtcNow);

        _layoutManager.ApplyPostConversionBehavior(
            result.TargetWindow,
            originalHkl,
            result.Conversion.TargetLayout,
            _settings.AfterConversion.LanguageBehavior);

        if (_settings.Notifications.PlaySound)
        {
            SystemSounds.Asterisk.Play();
        }

        if (_settings.Notifications.Mode == NotificationDisplayMode.SuccessNotification)
        {
            ShowBalloon("KeyBridge", result.Message, ToolTipIcon.Info, 1500);
        }
    }

    private async Task ExecuteUndoAsync()
    {
        var result = await _textService.UndoLastConversionAsync(_lastUndo);
        if (result.Success)
        {
            if (_lastUndo is not null &&
                _settings.AfterConversion.LanguageBehavior == PostConversionLanguageBehavior.SwitchToTarget)
            {
                var orig = _layoutRegistry.GetById(_lastUndo.SourceLayoutId);
                if (orig is not null)
                {
                    _layoutManager.SwitchWindowLayout(_lastUndo.WindowHandle, orig);
                }
            }

            _lastUndo = null;
            if (_settings.Notifications.PlaySound)
            {
                SystemSounds.Asterisk.Play();
            }
            if (_settings.Notifications.Mode == NotificationDisplayMode.SuccessNotification)
            {
                ShowBalloon("KeyBridge", result.Message, ToolTipIcon.Info, 1500);
            }
        }
        else if (_settings.Notifications.ShowErrors)
        {
            ShowBalloon("KeyBridge Undo", result.Message, ToolTipIcon.Info, 1800);
        }
    }

    private void ToggleEnabled()
    {
        _settings.General.Enabled = !_settings.General.Enabled;
        _settingsStore.Save(_settings);
        UpdateTrayVisualState();

        if (_settings.Notifications.Mode == NotificationDisplayMode.SuccessNotification)
        {
            ShowBalloon(
                "KeyBridge",
                _settings.General.Enabled ? "Conversion enabled." : "Conversion paused.",
                ToolTipIcon.Info,
                1500);
        }
    }

    private void UpdateTrayVisualState()
    {
        bool enabled = _settings.General.Enabled;
        _toggleMenuItem.Checked = enabled;

        var src = _layoutRegistry.GetById(_settings.Layouts.SourceLayoutId)?.DisplayName ?? _settings.Layouts.SourceLayoutId;
        var tgt = _layoutRegistry.GetById(_settings.Layouts.TargetLayoutId)?.DisplayName ?? _settings.Layouts.TargetLayoutId;

        string stateLabel = enabled ? $"Active ({src} ↔ {tgt})" : "Paused";
        _statusMenuItem.Text = $"KeyBridge — {stateLabel}";
        _trayIcon.Icon = enabled ? _enabledIcon : _disabledIcon;
        string tooltip = $"KeyBridge: {stateLabel}\nConvert: {_settings.Shortcuts.Convert.FormatDisplay()}";
        _trayIcon.Text = tooltip.Length > 63 ? tooltip[..63] : tooltip;
    }

    private void ShowStatusBalloon()
    {
        using var proc = Process.GetCurrentProcess();
        double ramMb = proc.WorkingSet64 / (1024.0 * 1024.0);
        string status = _settings.General.Enabled ? "Active" : "Paused";
        string msg =
            $"Status: {status}\n" +
            $"Convert: {_settings.Shortcuts.Convert.FormatDisplay()}\n" +
            $"Undo: {_settings.Shortcuts.Undo.FormatDisplay()}\n" +
            $"Memory: {ramMb:F1} MB";
        ShowBalloon("KeyBridge Status", msg, ToolTipIcon.Info, 3000);
    }

    private void ShowBalloon(string title, string text, ToolTipIcon icon, int timeoutMs = 2500)
    {
        if (_trayIcon.Visible)
        {
            _trayIcon.ShowBalloonTip(timeoutMs, title, text, icon);
        }
    }

    private void OnSessionEnding(object? sender, SessionEndingEventArgs e)
    {
        ExitApplication();
    }

    public void ExitApplication()
    {
        if (_exiting)
        {
            return;
        }

        _exiting = true;
        SystemEvents.SessionEnding -= OnSessionEnding;
        _hotkeyManager.Dispose();

        if (_updateForm is not null && !_updateForm.IsDisposed)
        {
            _updateForm.Close();
            _updateForm.Dispose();
        }

        if (_settingsForm is not null && !_settingsForm.IsDisposed)
        {
            _settingsForm.AllowClose = true;
            _settingsForm.Close();
            _settingsForm.Dispose();
        }

        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _enabledIcon?.Dispose();
        _disabledIcon?.Dispose();
        ExitThread();
    }
}
