using System.Diagnostics;
using System.Runtime.InteropServices;
using KeyBridge.Core.Models;
using KeyBridge.Windows.Native;

namespace KeyBridge.Windows.Hotkeys;

/// <summary>
/// Detects modifier-only shortcut taps (such as Alt+Shift) on release without logging or storing any typed keys.
/// Active only when a modifier-only shortcut is configured.
/// </summary>
internal sealed class ModifierComboHook : IDisposable
{
    private readonly List<(ShortcutModifiers Combo, HotkeyAction Action)> _targets = [];
    private readonly User32.LowLevelKeyboardProc _proc;
    private nint _hookHandle;

    private bool _ctrlDown;
    private bool _altDown;
    private bool _shiftDown;
    private ShortcutModifiers _peakModifiers;
    private bool _otherKeyPressed;

    public event EventHandler<HotkeyAction>? ComboTriggered;

    public ModifierComboHook()
    {
        _proc = HookCallback;
    }

    public void Configure(IEnumerable<(ShortcutModifiers Combo, HotkeyAction Action)> combos)
    {
        _targets.Clear();
        _targets.AddRange(combos);

        if (_targets.Count == 0)
        {
            Uninstall();
        }
        else
        {
            Install();
        }
    }

    private void Install()
    {
        if (_hookHandle != nint.Zero)
        {
            return;
        }

        using var curProcess = Process.GetCurrentProcess();
        using var curModule = curProcess.MainModule;
        nint hMod = curModule is not null ? User32.GetModuleHandle(curModule.ModuleName) : nint.Zero;
        _hookHandle = User32.SetWindowsHookEx(User32.WH_KEYBOARD_LL, _proc, hMod, 0);
    }

    private void Uninstall()
    {
        if (_hookHandle != nint.Zero)
        {
            User32.UnhookWindowsHookEx(_hookHandle);
            _hookHandle = nint.Zero;
        }

        _ctrlDown = _altDown = _shiftDown = false;
        _peakModifiers = ShortcutModifiers.None;
        _otherKeyPressed = false;
    }

    private nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode >= 0)
        {
            int msg = (int)wParam;
            var info = Marshal.PtrToStructure<User32.KBDLLHOOKSTRUCT>(lParam);

            // Ignore our own synthetic SendInput events (LLKHF_INJECTED = 0x10)
            if ((info.flags & 0x10) == 0)
            {
                bool isDown = msg is User32.WM_KEYDOWN or User32.WM_SYSKEYDOWN;
                bool isUp = msg is User32.WM_KEYUP or User32.WM_SYSKEYUP;
                ushort vk = (ushort)info.vkCode;

                if (IsModifierVk(vk))
                {
                    UpdateModifierState(vk, isDown, isUp);

                    var current = CurrentModifiers();
                    if (isDown)
                    {
                        _peakModifiers |= current;
                    }
                    else if (isUp && current == ShortcutModifiers.None)
                    {
                        if (!_otherKeyPressed && _peakModifiers != ShortcutModifiers.None)
                        {
                            foreach (var (combo, action) in _targets)
                            {
                                if (combo == _peakModifiers)
                                {
                                    ComboTriggered?.Invoke(this, action);
                                    break;
                                }
                            }
                        }

                        _peakModifiers = ShortcutModifiers.None;
                        _otherKeyPressed = false;
                    }
                }
                else if (isDown)
                {
                    _otherKeyPressed = true;
                }
            }
        }

        return User32.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private void UpdateModifierState(ushort vk, bool isDown, bool isUp)
    {
        switch (vk)
        {
            case User32.VK_LCONTROL or User32.VK_RCONTROL or User32.VK_CONTROL:
                if (isDown) _ctrlDown = true;
                else if (isUp) _ctrlDown = false;
                break;

            case User32.VK_LMENU or User32.VK_RMENU or User32.VK_MENU:
                if (isDown) _altDown = true;
                else if (isUp) _altDown = false;
                break;

            case User32.VK_LSHIFT or User32.VK_RSHIFT or User32.VK_SHIFT:
                if (isDown) _shiftDown = true;
                else if (isUp) _shiftDown = false;
                break;
        }
    }

    private ShortcutModifiers CurrentModifiers()
    {
        var mods = ShortcutModifiers.None;
        if (_ctrlDown) mods |= ShortcutModifiers.Control;
        if (_altDown) mods |= ShortcutModifiers.Alt;
        if (_shiftDown) mods |= ShortcutModifiers.Shift;
        return mods;
    }

    private static bool IsModifierVk(ushort vk) => vk is
        User32.VK_SHIFT or User32.VK_LSHIFT or User32.VK_RSHIFT or
        User32.VK_CONTROL or User32.VK_LCONTROL or User32.VK_RCONTROL or
        User32.VK_MENU or User32.VK_LMENU or User32.VK_RMENU;

    public void Dispose()
    {
        Uninstall();
    }
}
