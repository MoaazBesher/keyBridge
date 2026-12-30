using System.Runtime.InteropServices;
using KeyBridge.Windows.Native;

namespace KeyBridge.Windows.Input;

/// <summary>
/// Sends synthetic keyboard input safely via Win32 SendInput.
/// </summary>
public static class InputSimulator
{
    private static readonly int InputSize = Marshal.SizeOf<User32.INPUT>();

    /// <summary>
    /// Waits briefly for user-held hotkey modifiers (Alt, Win, Shift, Ctrl) to be released
    /// so synthetic chords like Ctrl+C / Ctrl+V are not corrupted.
    /// </summary>
    public static async Task WaitForModifiersReleaseAsync(int timeoutMs = 600)
    {
        int elapsed = 0;
        const int stepMs = 10;

        while (elapsed < timeoutMs)
        {
            if (!IsAnyModifierDown())
            {
                return;
            }

            await Task.Delay(stepMs);
            elapsed += stepMs;
        }

        // Ensure no lingering modifier state corrupts subsequent SendInput chords.
        var releases = new List<User32.INPUT>(5);
        if (IsKeyDown(User32.VK_MENU)) releases.Add(CreateKeyInput(User32.VK_MENU, User32.KEYEVENTF_KEYUP));
        if (IsKeyDown(User32.VK_CONTROL)) releases.Add(CreateKeyInput(User32.VK_CONTROL, User32.KEYEVENTF_KEYUP));
        if (IsKeyDown(User32.VK_SHIFT)) releases.Add(CreateKeyInput(User32.VK_SHIFT, User32.KEYEVENTF_KEYUP));
        if (IsKeyDown(User32.VK_LWIN)) releases.Add(CreateKeyInput(User32.VK_LWIN, User32.KEYEVENTF_KEYUP));
        if (IsKeyDown(User32.VK_RWIN)) releases.Add(CreateKeyInput(User32.VK_RWIN, User32.KEYEVENTF_KEYUP));
        if (releases.Count > 0)
        {
            User32.SendInput((uint)releases.Count, releases.ToArray(), InputSize);
        }
    }

    public static bool IsAnyModifierDown() =>
        IsKeyDown(User32.VK_MENU) ||
        IsKeyDown(User32.VK_CONTROL) ||
        IsKeyDown(User32.VK_SHIFT) ||
        IsKeyDown(User32.VK_LWIN) ||
        IsKeyDown(User32.VK_RWIN);

    private static bool IsKeyDown(int vk) => (User32.GetAsyncKeyState(vk) & 0x8000) != 0;

    public static void SendCtrlC() => SendChord(User32.VK_CONTROL, User32.VK_C);

    public static void SendCtrlV() => SendChord(User32.VK_CONTROL, User32.VK_V);

    public static void SendHome() => SendKey(User32.VK_HOME, extended: true);

    public static void SendShiftEnd() => SendChord(User32.VK_SHIFT, User32.VK_END, keyExtended: true);

    public static void SendEnd() => SendKey(User32.VK_END, extended: true);

    public static void SendShiftHome() => SendChord(User32.VK_SHIFT, User32.VK_HOME, keyExtended: true);

    private static void SendKey(ushort vk, bool extended = false)
    {
        uint extFlag = extended ? User32.KEYEVENTF_EXTENDEDKEY : 0;
        var inputs = new User32.INPUT[]
        {
            CreateKeyInput(vk, extFlag),
            CreateKeyInput(vk, extFlag | User32.KEYEVENTF_KEYUP)
        };
        User32.SendInput((uint)inputs.Length, inputs, InputSize);
    }

    private static void SendChord(ushort modifierVk, ushort keyVk, bool keyExtended = false)
    {
        uint extFlag = keyExtended ? User32.KEYEVENTF_EXTENDEDKEY : 0;
        var inputs = new User32.INPUT[]
        {
            CreateKeyInput(modifierVk, 0),
            CreateKeyInput(keyVk, extFlag),
            CreateKeyInput(keyVk, extFlag | User32.KEYEVENTF_KEYUP),
            CreateKeyInput(modifierVk, User32.KEYEVENTF_KEYUP)
        };
        User32.SendInput((uint)inputs.Length, inputs, InputSize);
    }

    private static User32.INPUT CreateKeyInput(ushort vk, uint flags) => new()
    {
        type = User32.INPUT_KEYBOARD,
        u = new User32.INPUTUNION
        {
            ki = new User32.KEYBDINPUT
            {
                wVk = vk,
                wScan = (ushort)User32.MapVirtualKeyEx(vk, 0, nint.Zero),
                dwFlags = flags,
                time = 0,
                dwExtraInfo = nint.Zero
            }
        }
    };
}
