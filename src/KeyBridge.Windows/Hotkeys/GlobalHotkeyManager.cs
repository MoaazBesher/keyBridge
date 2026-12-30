using System.Runtime.InteropServices;
using KeyBridge.Core.Models;
using KeyBridge.Windows.Native;

namespace KeyBridge.Windows.Hotkeys;

public enum HotkeyAction
{
    Convert = 1,
    Undo = 2,
    ToggleEnabled = 3,
    OpenSettings = 4
}

public sealed record HotkeyRegistrationError(
    HotkeyAction Action,
    ShortcutBinding Binding,
    int Win32Error,
    string Message);

public sealed class HotkeyRegistrationResult
{
    public IReadOnlyList<HotkeyAction> Registered { get; }
    public IReadOnlyList<HotkeyRegistrationError> Errors { get; }
    public bool AllSucceeded => Errors.Count == 0;

    public HotkeyRegistrationResult(
        IReadOnlyList<HotkeyAction> registered,
        IReadOnlyList<HotkeyRegistrationError> errors)
    {
        Registered = registered;
        Errors = errors;
    }
}

/// <summary>
/// Manages system-wide global hotkeys using a lightweight hidden NativeWindow and RegisterHotKey.
/// </summary>
public sealed class GlobalHotkeyManager : IDisposable
{
    private sealed class HotkeyMessageWindow : NativeWindow, IDisposable
    {
        private readonly Action<int> _onHotkey;

        public HotkeyMessageWindow(Action<int> onHotkey)
        {
            _onHotkey = onHotkey;
            CreateHandle(new CreateParams
            {
                Caption = "KeyBridgeHotkeySink"
            });
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == User32.WM_HOTKEY)
            {
                _onHotkey((int)m.WParam);
                return;
            }

            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (Handle != nint.Zero)
            {
                DestroyHandle();
            }
        }
    }

    private readonly HotkeyMessageWindow _window;
    private readonly ModifierComboHook _modifierHook = new();
    private readonly HashSet<int> _registeredIds = [];
    private bool _disposed;

    public event EventHandler<HotkeyAction>? HotkeyPressed;

    public GlobalHotkeyManager()
    {
        _window = new HotkeyMessageWindow(OnHotkeyReceived);
        _modifierHook.ComboTriggered += (_, action) => HotkeyPressed?.Invoke(this, action);
    }

    public HotkeyRegistrationResult ApplyShortcuts(ShortcutSettings settings)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(settings);

        UnregisterAll();

        var bindings = new (HotkeyAction Action, ShortcutBinding Binding)[]
        {
            (HotkeyAction.Convert, settings.Convert),
            (HotkeyAction.Undo, settings.Undo),
            (HotkeyAction.ToggleEnabled, settings.ToggleEnabled),
            (HotkeyAction.OpenSettings, settings.OpenSettings)
        };

        var registered = new List<HotkeyAction>();
        var errors = new List<HotkeyRegistrationError>();
        var seenSignatures = new Dictionary<(ShortcutModifiers, int), HotkeyAction>();
        var modifierOnlyCombos = new List<(ShortcutModifiers Combo, HotkeyAction Action)>();

        foreach (var (action, binding) in bindings)
        {
            if (!binding.Enabled || binding.VirtualKey == 0)
            {
                continue;
            }

            if (TryGetModifierOnlyCombo(binding, out var modCombo))
            {
                if (modifierOnlyCombos.Any(c => c.Combo == modCombo))
                {
                    errors.Add(new HotkeyRegistrationError(
                        action,
                        binding,
                        1409,
                        $"{action} shortcut ({binding.FormatDisplay()}) conflicts with another modifier shortcut."));
                }
                else
                {
                    modifierOnlyCombos.Add((modCombo, action));
                    registered.Add(action);
                }
                continue;
            }

            var sig = (binding.Modifiers, binding.VirtualKey);
            if (seenSignatures.TryGetValue(sig, out var existing))
            {
                errors.Add(new HotkeyRegistrationError(
                    action,
                    binding,
                    1409,
                    $"{action} shortcut ({binding.FormatDisplay()}) conflicts with {existing}."));
                continue;
            }

            uint mods = (uint)binding.Modifiers | User32.MOD_NOREPEAT;
            int id = (int)action;

            if (User32.RegisterHotKey(_window.Handle, id, mods, (uint)binding.VirtualKey))
            {
                _registeredIds.Add(id);
                seenSignatures[sig] = action;
                registered.Add(action);
            }
            else
            {
                int err = Marshal.GetLastWin32Error();
                string msg = err == 1409
                    ? $"{action} shortcut ({binding.FormatDisplay()}) is already registered by another application."
                    : $"Failed to register {action} shortcut ({binding.FormatDisplay()}) (Win32 error {err}).";
                errors.Add(new HotkeyRegistrationError(action, binding, err, msg));
            }
        }

        _modifierHook.Configure(modifierOnlyCombos);
        return new HotkeyRegistrationResult(registered, errors);
    }

    private static bool TryGetModifierOnlyCombo(ShortcutBinding binding, out ShortcutModifiers combo)
    {
        combo = binding.Modifiers;
        switch (binding.VirtualKey)
        {
            case User32.VK_SHIFT:
                combo |= ShortcutModifiers.Shift;
                return true;
            case User32.VK_CONTROL:
                combo |= ShortcutModifiers.Control;
                return true;
            case User32.VK_MENU:
                combo |= ShortcutModifiers.Alt;
                return true;
            default:
                combo = ShortcutModifiers.None;
                return false;
        }
    }

    public void UnregisterAll()
    {
        _modifierHook.Configure([]);
        foreach (int id in _registeredIds)
        {
            User32.UnregisterHotKey(_window.Handle, id);
        }

        _registeredIds.Clear();
    }

    private void OnHotkeyReceived(int id)
    {
        int baseId = id >= 100 ? id - 100 : id;
        if (Enum.IsDefined(typeof(HotkeyAction), baseId))
        {
            HotkeyPressed?.Invoke(this, (HotkeyAction)baseId);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        UnregisterAll();
        _modifierHook.Dispose();
        _window.Dispose();
    }
}
