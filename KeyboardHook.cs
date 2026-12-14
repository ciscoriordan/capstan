using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace Capstan;

public class KeyboardHook
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int VK_CAPITAL = 0x14;
    private const int VK_SHIFT = 0x10;

    /// <summary>Tags key events Capstan injects so its own hook lets them through.</summary>
    private static readonly IntPtr InjectedMarker = new(0x43415053); // "CAPS"

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    private static LowLevelKeyboardProc? _proc;
    private static LanguageOverlay? _overlay;
    private static IntPtr _hookId = IntPtr.Zero;

    public KeyboardHook(LanguageOverlay overlay)
    {
        _overlay = overlay;
    }

    public void Install()
    {
        try
        {
            // Clear caps lock if it's on (only when Capstan owns the key)
            if (Settings.CapsLockSwitchEnabled)
                ClearCapsLock();

            // JIT-compile the hook path now. Windows passes a key straight through when a
            // hook is slow to answer, so a cold first Caps Lock press could otherwise turn
            // real Caps Lock on.
            WarmUp();

            _proc = HookCallback;
            using var curProcess = System.Diagnostics.Process.GetCurrentProcess();
            using var curModule = curProcess.MainModule!;
            _hookId = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(curModule.ModuleName), 0);

            if (_hookId == IntPtr.Zero)
            {
                int error = Marshal.GetLastWin32Error();
                App.Log($"Failed to install keyboard hook. Error: {error}");
                MessageBox.Show($"Failed to install keyboard hook. Error: {error}", "Capstan", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            else
            {
                App.Log("Keyboard hook installed successfully");
            }
        }
        catch (Exception ex)
        {
            App.Log($"KeyboardHook.Install failed: {ex}");
            throw;
        }
    }

    private static void WarmUp()
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        foreach (string name in new[] { nameof(HookCallback), nameof(SwitchToLayout), nameof(GetForegroundLayout), nameof(CycleToNextLayout), nameof(ClearCapsLock) })
        {
            var method = typeof(KeyboardHook).GetMethod(name, flags);
            if (method != null)
                System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(method.MethodHandle);
        }

        // Exercise the struct marshalling and P/Invokes the hook uses.
        IntPtr buffer = Marshal.AllocHGlobal(Marshal.SizeOf<KBDLLHOOKSTRUCT>());
        try
        {
            Marshal.StructureToPtr(new KBDLLHOOKSTRUCT(), buffer, false);
            _ = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(buffer);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
        _ = GetAsyncKeyState(VK_SHIFT);
        _ = GetForegroundLayout();
        _lastRequested = 0;
    }

    private static void ClearCapsLock()
    {
        // Check if caps lock is on
        if ((GetKeyState(VK_CAPITAL) & 0x0001) != 0)
        {
            // Simulate key press to turn it off. The marker lets it past our own hook.
            var marker = (UIntPtr)(ulong)InjectedMarker.ToInt64();
            keybd_event(VK_CAPITAL, 0x45, KEYEVENTF_EXTENDEDKEY, marker);
            keybd_event(VK_CAPITAL, 0x45, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP, marker);
            App.Log("Cleared caps lock");
        }
    }

    public void Uninstall()
    {
        if (_hookId != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hookId);
            _hookId = IntPtr.Zero;
            App.Log("Keyboard hook uninstalled");
        }
    }

    private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
            {
                var info = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);

                // Let through our own Caps Lock fix-ups, and Shift+Caps Lock so the
                // user can still turn real Caps Lock on and off.
                bool passThrough = info.dwExtraInfo == InjectedMarker || (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0;

                if (info.vkCode == VK_CAPITAL && Settings.HookEnabled && Settings.CapsLockSwitchEnabled && !passThrough)
                {
                    // Decide from the layout the focused app is really using, so the
                    // toggle can't drift when the user switches layouts another way.
                    long current = GetForegroundLayout();

                    if (Settings.CycleAllLayouts)
                    {
                        CycleToNextLayout(current);
                    }
                    else
                    {
                        SwitchToLayout(current == Settings.Layout1 ? Settings.Layout2 : Settings.Layout1);
                    }

                    // If real Caps Lock got turned on somehow (e.g. while Capstan wasn't
                    // running), turn it off. Runs after the hook returns.
                    Application.Current.Dispatcher.InvokeAsync(ClearCapsLock);

                    return (IntPtr)1;
                }
            }
        }
        catch (Exception ex)
        {
            App.Log($"HookCallback error: {ex.Message}");
        }

        return CallNextHookEx(_hookId, nCode, wParam, lParam);
    }

    // The layout change is posted asynchronously, so for a quick second press
    // trust what we just asked for over what the window still reports.
    private static long _lastRequested;
    private static long _lastRequestTick;

    private static long GetForegroundLayout()
    {
        if (_lastRequested != 0 && Environment.TickCount64 - _lastRequestTick < 500)
        {
            return _lastRequested;
        }

        uint threadId = GetWindowThreadProcessId(GetForegroundWindow(), out _);
        return GetKeyboardLayout(threadId).ToInt64();
    }

    private static void CycleToNextLayout(long current)
    {
        var layouts = Settings.AllLayoutsOrdered;
        if (layouts.Count == 0) return;

        int index = layouts.FindIndex(l => l.Hkl == current);
        var next = layouts[(index + 1) % layouts.Count];
        SwitchToLayout(next.Hkl);
    }

    private static void SwitchToLayout(long hklValue)
    {
        try
        {
            if (hklValue == 0) return;

            IntPtr hkl = new IntPtr(hklValue);
            _lastRequested = hklValue;
            _lastRequestTick = Environment.TickCount64;

            // Activate the keyboard layout system-wide
            ActivateKeyboardLayout(hkl, KLF_SETFORPROCESS);

            // Also post to foreground window for immediate effect
            IntPtr foregroundWindow = GetForegroundWindow();
            PostMessage(foregroundWindow, WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl);

            if (Settings.ShowOverlay)
            {
                // Never block the hook on UI work: queue it and return.
                Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    string displayName = hklValue.ToString("X8");
                    if (Settings.InstalledLayouts.TryGetValue(hklValue, out var layout))
                    {
                        displayName = layout.DisplayName;
                    }
                    _overlay?.Flash(displayName);
                }, DispatcherPriority.Send);
            }
        }
        catch (Exception ex)
        {
            App.Log($"SwitchToLayout failed: {ex}");
        }
    }

    #region Native Methods

    private const uint KLF_SETFORPROCESS = 0x00000100;
    private const int WM_INPUTLANGCHANGEREQUEST = 0x0050;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("user32.dll")]
    private static extern IntPtr ActivateKeyboardLayout(IntPtr hkl, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint idThread);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern short GetKeyState(int nVirtKey);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    #endregion
}
