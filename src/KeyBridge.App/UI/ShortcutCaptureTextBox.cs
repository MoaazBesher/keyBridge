using System.ComponentModel;
using KeyBridge.Core.Models;

namespace KeyBridge.App.UI;

/// <summary>
/// TextBox control that captures a global shortcut key combination (modifiers + key).
/// </summary>
internal sealed class ShortcutCaptureTextBox : TextBox
{
    private ShortcutBinding _binding = new();

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ShortcutBinding Binding
    {
        get => new(_binding.Modifiers, _binding.VirtualKey, _binding.Enabled);
        set
        {
            _binding = value is null
                ? new ShortcutBinding()
                : new ShortcutBinding(value.Modifiers, value.VirtualKey, value.Enabled);
            Text = _binding.FormatDisplay();
        }
    }

    public ShortcutCaptureTextBox()
    {
        ReadOnly = true;
        BackColor = SystemColors.Window;
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    protected override bool IsInputKey(Keys keyData) => true;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        e.SuppressKeyPress = true;
        e.Handled = true;

        if (e.KeyCode is Keys.Back or Keys.Delete && e.Modifiers == Keys.None)
        {
            _binding = new ShortcutBinding(ShortcutModifiers.None, 0, enabled: false);
            Text = _binding.FormatDisplay();
            return;
        }

        var mods = ShortcutModifiers.None;
        if (e.Control && e.KeyCode != Keys.ControlKey) mods |= ShortcutModifiers.Control;
        if (e.Alt && e.KeyCode != Keys.Menu) mods |= ShortcutModifiers.Alt;
        if (e.Shift && e.KeyCode != Keys.ShiftKey) mods |= ShortcutModifiers.Shift;

        if (e.KeyCode is Keys.LWin or Keys.RWin)
        {
            return;
        }

        if (e.KeyCode is Keys.ControlKey or Keys.ShiftKey or Keys.Menu)
        {
            if (mods == ShortcutModifiers.None)
            {
                return;
            }

            int modVk = e.KeyCode switch
            {
                Keys.ShiftKey => 0x10,
                Keys.ControlKey => 0x11,
                Keys.Menu => 0x12,
                _ => 0
            };
            _binding = new ShortcutBinding(mods, modVk, enabled: true);
            Text = _binding.FormatDisplay();
            return;
        }

        if (mods == ShortcutModifiers.None)
        {
            // Global hotkeys should include at least one modifier to avoid blocking normal typing.
            return;
        }

        _binding = new ShortcutBinding(mods, (int)e.KeyCode, enabled: true);
        Text = _binding.FormatDisplay();
    }
}
