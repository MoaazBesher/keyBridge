using System.ComponentModel;
using KeyBridge.App.Resources;
using KeyBridge.App.Tray;
using KeyBridge.Core.Layouts;
using KeyBridge.Core.Models;

namespace KeyBridge.App.UI;

/// <summary>
/// Settings window organizing all KeyBridge configuration into 6 clean sections.
/// Closing hides to the System Tray when background operation is enabled.
/// </summary>
internal sealed class SettingsForm : Form
{
    private readonly KeyBridgeApplicationContext _context;

    // General
    private CheckBox _chkEnabled = null!;
    private CheckBox _chkStartWithWindows = null!;
    private CheckBox _chkRunInBackground = null!;
    private CheckBox _chkShowTrayIcon = null!;
    private CheckBox _chkLaunchMinimized = null!;
    private CheckBox _chkCheckUpdates = null!;

    // Conversion
    private RadioButton _radSelectedText = null!;
    private RadioButton _radCurrentLine = null!;
    private RadioButton _radVisualLine = null!;
    private RadioButton _radLogicalLine = null!;
    private CheckBox _chkFallbackLine = null!;
    private CheckBox _chkPreservePunctuation = null!;

    // Languages & Layouts
    private ComboBox _cmbSourceLayout = null!;
    private ComboBox _cmbTargetLayout = null!;
    private CheckBox _chkAutoDetect = null!;
    private ListBox _lstLayoutPairs = null!;
    private ListBox _lstInstalledLayouts = null!;

    // Shortcuts
    private ShortcutCaptureTextBox _txtConvertShortcut = null!;
    private ShortcutCaptureTextBox _txtUndoShortcut = null!;
    private ShortcutCaptureTextBox _txtToggleShortcut = null!;
    private ShortcutCaptureTextBox _txtSettingsShortcut = null!;
    private Label _lblShortcutStatus = null!;

    // After Conversion
    private RadioButton _radKeepLang = null!;
    private RadioButton _radSwitchLang = null!;
    private RadioButton _radRestoreLang = null!;

    // Notifications
    private RadioButton _radSilent = null!;
    private RadioButton _radSuccessNotify = null!;
    private CheckBox _chkPlaySound = null!;
    private CheckBox _chkShowErrors = null!;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool AllowClose { get; set; }

    public SettingsForm(KeyBridgeApplicationContext context)
    {
        _context = context;
        InitializeComponent();
        LoadFromSettings(_context.CurrentSettings);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!AllowClose && e.CloseReason == CloseReason.UserClosing && _context.CurrentSettings.General.RunInBackground)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnFormClosing(e);
    }

    private void InitializeComponent()
    {
        Text = "KeyBridge Settings";
        Icon = AppIconFactory.CreateTrayIcon(enabled: true);
        Size = new Size(680, 520);
        MinimumSize = new Size(620, 480);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Padding = new Point(12, 6)
        };

        tabs.TabPages.Add(BuildGeneralTab());
        tabs.TabPages.Add(BuildConversionTab());
        tabs.TabPages.Add(BuildLayoutsTab());
        tabs.TabPages.Add(BuildShortcutsTab());
        tabs.TabPages.Add(BuildAfterConversionTab());
        tabs.TabPages.Add(BuildNotificationsTab());

        var bottomPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(12, 10, 12, 10)
        };

        var btnCancel = new Button { Text = "Close", Width = 90, Height = 30 };
        btnCancel.Click += (_, _) => Hide();

        var btnApply = new Button { Text = "Apply", Width = 90, Height = 30 };
        btnApply.Click += (_, _) => ApplyChanges();

        var btnSave = new Button { Text = "Save && Close", Width = 110, Height = 30 };
        btnSave.Click += (_, _) =>
        {
            ApplyChanges();
            Hide();
        };

        bottomPanel.Controls.Add(btnCancel);
        bottomPanel.Controls.Add(btnApply);
        bottomPanel.Controls.Add(btnSave);

        Controls.Add(tabs);
        Controls.Add(bottomPanel);
    }

    private TabPage BuildGeneralTab()
    {
        var page = new TabPage("General") { Padding = new Padding(16) };
        var panel = CreateStackPanel();

        _chkEnabled = new CheckBox { Text = "Enable KeyBridge keyboard conversion", AutoSize = true };
        _chkStartWithWindows = new CheckBox { Text = "Start automatically with Windows (current user)", AutoSize = true };
        _chkRunInBackground = new CheckBox { Text = "Keep running in background when window is closed", AutoSize = true };
        _chkShowTrayIcon = new CheckBox { Text = "Show icon in Windows System Tray", AutoSize = true };
        _chkLaunchMinimized = new CheckBox { Text = "Launch minimized to System Tray", AutoSize = true };
        _chkCheckUpdates = new CheckBox { Text = "Check for updates automatically on startup", AutoSize = true };

        var btnCheckNow = new Button { Text = "Check for Updates Now", AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
        btnCheckNow.Click += async (_, _) => await _context.CheckForUpdatesAsync(manual: true);

        var note = new Label
        {
            Text = "KeyBridge runs with zero background polling and stores all settings locally. Only Exit in the tray menu terminates the app.",
            AutoSize = true,
            MaximumSize = new Size(580, 0),
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(0, 12, 0, 0)
        };

        panel.Controls.AddRange([_chkEnabled, _chkStartWithWindows, _chkRunInBackground, _chkShowTrayIcon, _chkLaunchMinimized, _chkCheckUpdates, btnCheckNow, note]);
        page.Controls.Add(panel);
        return page;
    }

    private TabPage BuildConversionTab()
    {
        var page = new TabPage("Conversion") { Padding = new Padding(16) };
        var panel = CreateStackPanel();

        var grpScope = new GroupBox { Text = "Default Conversion Scope", AutoSize = true, Padding = new Padding(12), Width = 580 };
        var scopeStack = CreateStackPanel();
        _radSelectedText = new RadioButton { Text = "Selected text (convert highlighted selection)", AutoSize = true };
        _radCurrentLine = new RadioButton { Text = "Current line (convert line at cursor without selecting)", AutoSize = true };
        _chkFallbackLine = new CheckBox { Text = "Fallback to current line when nothing is selected", AutoSize = true };
        scopeStack.Controls.AddRange([_radSelectedText, _radCurrentLine, _chkFallbackLine]);
        grpScope.Controls.Add(scopeStack);

        var grpLine = new GroupBox { Text = "Current Line Behavior", AutoSize = true, Padding = new Padding(12), Width = 580 };
        var lineStack = CreateStackPanel();
        _radVisualLine = new RadioButton { Text = "Visual line (Home → Shift+End; recommended for most apps)", AutoSize = true };
        _radLogicalLine = new RadioButton { Text = "Logical line (with visual-line fallback when unsupported)", AutoSize = true };
        lineStack.Controls.AddRange([_radVisualLine, _radLogicalLine]);
        grpLine.Controls.Add(lineStack);

        var grpPreserve = new GroupBox { Text = "Text Preservation", AutoSize = true, Padding = new Padding(12), Width = 580 };
        var preserveStack = CreateStackPanel();
        _chkPreservePunctuation = new CheckBox
        {
            Text = "Preserve standalone punctuation (., /, (, )) not adjacent to converted letters",
            AutoSize = true
        };
        preserveStack.Controls.Add(_chkPreservePunctuation);
        grpPreserve.Controls.Add(preserveStack);

        panel.Controls.AddRange([grpScope, grpLine, grpPreserve]);
        page.Controls.Add(panel);
        return page;
    }

    private TabPage BuildLayoutsTab()
    {
        var page = new TabPage("Languages & Layouts") { Padding = new Padding(16) };
        var panel = CreateStackPanel();

        var grid = new TableLayoutPanel { ColumnCount = 2, RowCount = 3, AutoSize = true, Width = 590 };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _cmbSourceLayout = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };
        _cmbTargetLayout = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };
        _chkAutoDetect = new CheckBox { Text = "Automatically detect conversion direction (bidirectional)", AutoSize = true };

        grid.Controls.Add(new Label { Text = "Source Layout:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 0);
        grid.Controls.Add(_cmbSourceLayout, 1, 0);
        grid.Controls.Add(new Label { Text = "Target Layout:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 1);
        grid.Controls.Add(_cmbTargetLayout, 1, 1);
        grid.Controls.Add(_chkAutoDetect, 1, 2);

        var lblPairs = new Label { Text = "Saved Layout Pairs:", AutoSize = true, Margin = new Padding(0, 10, 0, 4) };
        _lstLayoutPairs = new ListBox { Width = 580, Height = 85 };

        var pairButtons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight };
        var btnAddPair = new Button { Text = "Save Current Pair", AutoSize = true };
        btnAddPair.Click += (_, _) => AddCurrentLayoutPair();
        var btnUsePair = new Button { Text = "Activate Selected", AutoSize = true };
        btnUsePair.Click += (_, _) => ActivateSelectedPair();
        var btnRemovePair = new Button { Text = "Remove", AutoSize = true };
        btnRemovePair.Click += (_, _) => RemoveSelectedPair();
        pairButtons.Controls.AddRange([btnAddPair, btnUsePair, btnRemovePair]);

        var lblInstalled = new Label { Text = "Detected Windows Keyboard Layouts:", AutoSize = true, Margin = new Padding(0, 10, 0, 4) };
        _lstInstalledLayouts = new ListBox { Width = 580, Height = 75 };

        panel.Controls.AddRange([grid, lblPairs, _lstLayoutPairs, pairButtons, lblInstalled, _lstInstalledLayouts]);
        page.Controls.Add(panel);
        return page;
    }

    private TabPage BuildShortcutsTab()
    {
        var page = new TabPage("Keyboard Shortcuts") { Padding = new Padding(16) };
        var panel = CreateStackPanel();

        var hint = new Label
        {
            Text = "Click a box and press your desired key combination (include Ctrl, Alt, or Shift). Press Backspace to disable.",
            AutoSize = true,
            MaximumSize = new Size(580, 0),
            Margin = new Padding(0, 0, 0, 12)
        };

        var grid = new TableLayoutPanel { ColumnCount = 2, RowCount = 4, AutoSize = true, Width = 560 };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _txtConvertShortcut = new ShortcutCaptureTextBox { Width = 240 };
        _txtUndoShortcut = new ShortcutCaptureTextBox { Width = 240 };
        _txtToggleShortcut = new ShortcutCaptureTextBox { Width = 240 };
        _txtSettingsShortcut = new ShortcutCaptureTextBox { Width = 240 };

        grid.Controls.Add(new Label { Text = "Convert Selected / Line:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 0);
        grid.Controls.Add(_txtConvertShortcut, 1, 0);
        grid.Controls.Add(new Label { Text = "Undo Last Conversion:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 1);
        grid.Controls.Add(_txtUndoShortcut, 1, 1);
        grid.Controls.Add(new Label { Text = "Enable / Disable KeyBridge:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 2);
        grid.Controls.Add(_txtToggleShortcut, 1, 2);
        grid.Controls.Add(new Label { Text = "Open Settings:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 3);
        grid.Controls.Add(_txtSettingsShortcut, 1, 3);

        _lblShortcutStatus = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(580, 0),
            Margin = new Padding(0, 14, 0, 0)
        };

        panel.Controls.AddRange([hint, grid, _lblShortcutStatus]);
        page.Controls.Add(panel);
        return page;
    }

    private TabPage BuildAfterConversionTab()
    {
        var page = new TabPage("After Conversion") { Padding = new Padding(16) };
        var panel = CreateStackPanel();

        var grp = new GroupBox { Text = "Keyboard Input Language Behavior", AutoSize = true, Padding = new Padding(12), Width = 580 };
        var stack = CreateStackPanel();
        _radKeepLang = new RadioButton { Text = "Convert text only and keep current keyboard language", AutoSize = true };
        _radSwitchLang = new RadioButton { Text = "Convert text and switch active window to target keyboard language", AutoSize = true };
        _radRestoreLang = new RadioButton { Text = "Convert text and restore original keyboard language", AutoSize = true };
        stack.Controls.AddRange([_radKeepLang, _radSwitchLang, _radRestoreLang]);
        grp.Controls.Add(stack);

        panel.Controls.Add(grp);
        page.Controls.Add(panel);
        return page;
    }

    private TabPage BuildNotificationsTab()
    {
        var page = new TabPage("Notifications") { Padding = new Padding(16) };
        var panel = CreateStackPanel();

        var grp = new GroupBox { Text = "Feedback Mode", AutoSize = true, Padding = new Padding(12), Width = 580 };
        var stack = CreateStackPanel();
        _radSilent = new RadioButton { Text = "Silent operation (no success popups)", AutoSize = true };
        _radSuccessNotify = new RadioButton { Text = "Show brief tray notification after conversion", AutoSize = true };
        _chkPlaySound = new CheckBox { Text = "Play subtle notification sound", AutoSize = true };
        _chkShowErrors = new CheckBox { Text = "Show error and shortcut-conflict notifications", AutoSize = true };
        stack.Controls.AddRange([_radSilent, _radSuccessNotify, _chkPlaySound, _chkShowErrors]);
        grp.Controls.Add(stack);

        panel.Controls.Add(grp);
        page.Controls.Add(panel);
        return page;
    }

    private static FlowLayoutPanel CreateStackPanel() => new()
    {
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoSize = true,
        Dock = DockStyle.Top
    };

    private sealed record LayoutComboItem(string Id, string Display)
    {
        public override string ToString() => Display;
    }

    private void LoadFromSettings(AppSettings s)
    {
        _chkEnabled.Checked = s.General.Enabled;
        _chkStartWithWindows.Checked = s.General.StartWithWindows;
        _chkRunInBackground.Checked = s.General.RunInBackground;
        _chkShowTrayIcon.Checked = s.General.ShowTrayIcon;
        _chkLaunchMinimized.Checked = s.General.LaunchMinimized;
        _chkCheckUpdates.Checked = s.General.CheckForUpdatesOnStartup;

        _radSelectedText.Checked = s.Conversion.DefaultMode == ConversionScopeMode.SelectedText;
        _radCurrentLine.Checked = s.Conversion.DefaultMode == ConversionScopeMode.CurrentLine;
        _radVisualLine.Checked = s.Conversion.LineMode == LineSelectionMode.VisualLine;
        _radLogicalLine.Checked = s.Conversion.LineMode == LineSelectionMode.LogicalLine;
        _chkFallbackLine.Checked = s.Conversion.FallbackToCurrentLineWhenNoSelection;
        _chkPreservePunctuation.Checked = s.Conversion.PreserveStandalonePunctuation;

        PopulateLayoutCombos(s);
        _chkAutoDetect.Checked = s.Layouts.AutoDetectDirection;
        RefreshPairsList(s.Layouts.LayoutPairs);

        _txtConvertShortcut.Binding = s.Shortcuts.Convert;
        _txtUndoShortcut.Binding = s.Shortcuts.Undo;
        _txtToggleShortcut.Binding = s.Shortcuts.ToggleEnabled;
        _txtSettingsShortcut.Binding = s.Shortcuts.OpenSettings;
        RefreshShortcutStatus();

        _radKeepLang.Checked = s.AfterConversion.LanguageBehavior == PostConversionLanguageBehavior.KeepCurrent;
        _radSwitchLang.Checked = s.AfterConversion.LanguageBehavior == PostConversionLanguageBehavior.SwitchToTarget;
        _radRestoreLang.Checked = s.AfterConversion.LanguageBehavior == PostConversionLanguageBehavior.RestoreOriginal;

        _radSilent.Checked = s.Notifications.Mode == NotificationDisplayMode.Silent;
        _radSuccessNotify.Checked = s.Notifications.Mode == NotificationDisplayMode.SuccessNotification;
        _chkPlaySound.Checked = s.Notifications.PlaySound;
        _chkShowErrors.Checked = s.Notifications.ShowErrors;
    }

    private void PopulateLayoutCombos(AppSettings s)
    {
        var profiles = _context.LayoutRegistry.All.OrderBy(p => p.DisplayName).ToList();
        _cmbSourceLayout.Items.Clear();
        _cmbTargetLayout.Items.Clear();

        foreach (var p in profiles)
        {
            var item = new LayoutComboItem(p.Id, p.DisplayName);
            _cmbSourceLayout.Items.Add(item);
            _cmbTargetLayout.Items.Add(item);
        }

        SelectLayout(_cmbSourceLayout, s.Layouts.SourceLayoutId);
        SelectLayout(_cmbTargetLayout, s.Layouts.TargetLayoutId);

        _lstInstalledLayouts.Items.Clear();
        foreach (var inst in _context.LayoutManager.GetInstalledLayouts())
        {
            _lstInstalledLayouts.Items.Add($"{inst.DisplayName} — KLID {inst.Klid}");
        }
    }

    private static void SelectLayout(ComboBox combo, string id)
    {
        for (int i = 0; i < combo.Items.Count; i++)
        {
            if (combo.Items[i] is LayoutComboItem item && item.Id == id)
            {
                combo.SelectedIndex = i;
                return;
            }
        }

        if (combo.Items.Count > 0)
        {
            combo.SelectedIndex = 0;
        }
    }

    private void RefreshPairsList(IEnumerable<LayoutPairConfig> pairs)
    {
        _lstLayoutPairs.Items.Clear();
        foreach (var pair in pairs)
        {
            _lstLayoutPairs.Items.Add(pair);
        }
        _lstLayoutPairs.DisplayMember = nameof(LayoutPairConfig.Name);
    }

    private void AddCurrentLayoutPair()
    {
        if (_cmbSourceLayout.SelectedItem is not LayoutComboItem src ||
            _cmbTargetLayout.SelectedItem is not LayoutComboItem tgt)
        {
            return;
        }

        var pair = new LayoutPairConfig
        {
            Name = $"{src.Display} ↔ {tgt.Display}",
            SourceLayoutId = src.Id,
            TargetLayoutId = tgt.Id
        };
        _context.CurrentSettings.Layouts.LayoutPairs.Add(pair);
        RefreshPairsList(_context.CurrentSettings.Layouts.LayoutPairs);
    }

    private void ActivateSelectedPair()
    {
        if (_lstLayoutPairs.SelectedItem is LayoutPairConfig pair)
        {
            SelectLayout(_cmbSourceLayout, pair.SourceLayoutId);
            SelectLayout(_cmbTargetLayout, pair.TargetLayoutId);
        }
    }

    private void RemoveSelectedPair()
    {
        if (_lstLayoutPairs.SelectedItem is LayoutPairConfig pair)
        {
            _context.CurrentSettings.Layouts.LayoutPairs.Remove(pair);
            RefreshPairsList(_context.CurrentSettings.Layouts.LayoutPairs);
        }
    }

    private void ApplyChanges()
    {
        var updated = new AppSettings
        {
            General = new GeneralSettings
            {
                Enabled = _chkEnabled.Checked,
                StartWithWindows = _chkStartWithWindows.Checked,
                RunInBackground = _chkRunInBackground.Checked,
                ShowTrayIcon = _chkShowTrayIcon.Checked,
                LaunchMinimized = _chkLaunchMinimized.Checked,
                CheckForUpdatesOnStartup = _chkCheckUpdates.Checked
            },
            Conversion = new ConversionBehaviorSettings
            {
                DefaultMode = _radCurrentLine.Checked ? ConversionScopeMode.CurrentLine : ConversionScopeMode.SelectedText,
                LineMode = _radLogicalLine.Checked ? LineSelectionMode.LogicalLine : LineSelectionMode.VisualLine,
                FallbackToCurrentLineWhenNoSelection = _chkFallbackLine.Checked,
                PreserveStandalonePunctuation = _chkPreservePunctuation.Checked
            },
            Layouts = new LanguageLayoutSettings
            {
                SourceLayoutId = (_cmbSourceLayout.SelectedItem as LayoutComboItem)?.Id ?? BuiltInLayouts.EnglishUsId,
                TargetLayoutId = (_cmbTargetLayout.SelectedItem as LayoutComboItem)?.Id ?? BuiltInLayouts.Arabic101Id,
                AutoDetectDirection = _chkAutoDetect.Checked,
                LayoutPairs = _lstLayoutPairs.Items.OfType<LayoutPairConfig>().ToList()
            },
            Shortcuts = new ShortcutSettings
            {
                Convert = _txtConvertShortcut.Binding,
                Undo = _txtUndoShortcut.Binding,
                ToggleEnabled = _txtToggleShortcut.Binding,
                OpenSettings = _txtSettingsShortcut.Binding
            },
            AfterConversion = new AfterConversionSettings
            {
                LanguageBehavior = _radKeepLang.Checked
                    ? PostConversionLanguageBehavior.KeepCurrent
                    : _radRestoreLang.Checked
                        ? PostConversionLanguageBehavior.RestoreOriginal
                        : PostConversionLanguageBehavior.SwitchToTarget
            },
            Notifications = new NotificationSettings
            {
                Mode = _radSuccessNotify.Checked
                    ? NotificationDisplayMode.SuccessNotification
                    : NotificationDisplayMode.Silent,
                PlaySound = _chkPlaySound.Checked,
                ShowErrors = _chkShowErrors.Checked
            }
        };

        _context.ApplyAndSaveSettings(updated);
        RefreshShortcutStatus();
    }

    private void RefreshShortcutStatus()
    {
        var res = _context.LastHotkeyResult;
        if (res.AllSucceeded)
        {
            _lblShortcutStatus.ForeColor = Color.FromArgb(22, 163, 74);
            _lblShortcutStatus.Text = $"All {res.Registered.Count} enabled global shortcut(s) registered cleanly.";
        }
        else
        {
            _lblShortcutStatus.ForeColor = Color.FromArgb(220, 38, 38);
            _lblShortcutStatus.Text = string.Join(Environment.NewLine, res.Errors.Select(e => "• " + e.Message));
        }
    }
}
