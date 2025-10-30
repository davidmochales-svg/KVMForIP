using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KVMForIP
{
    public sealed class KeyboardBlocker : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_SYSKEYDOWN = 0x0104;

        private const int VK_CONTROL = 0x11;
        private const int VK_ESCAPE = 0x1B;
        private const int VK_MENU = 0x12;    // Alt
        private const int VK_TAB = 0x09;     // Tab
        private const int VK_LWIN = 0x5B;    // Windows izquierda
        private const int VK_RWIN = 0x5C;    // Windows derecha

        private const int GA_ROOT = 2;
        private const int VK_F11 = 0x7A;
        public IntPtr MainWindowHandle { get; set; } = IntPtr.Zero;

        private IntPtr _hookId = IntPtr.Zero;
        private LowLevelKeyboardProc _proc;

        private readonly Action<string> _onSpecialCombo;

        public KeyboardBlocker(Action<string> onSpecialCombo)
        {
            _onSpecialCombo = onSpecialCombo ?? (_ => { });
            _proc = HookCallback;
            _hookId = SetHook(_proc);
        }

        public void Dispose()
        {
            if (_hookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
            GC.SuppressFinalize(this);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KBDLLHOOKSTRUCT
        {
            public int vkCode, scanCode, flags, time;
            public IntPtr dwExtraInfo;
        }

        private bool IsOurAppForeground()
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;

            IntPtr root = GetAncestor(fg, GA_ROOT);
            if (MainWindowHandle != IntPtr.Zero && root == MainWindowHandle)
                return true;

            if (MainWindowHandle != IntPtr.Zero && IsChild(MainWindowHandle, fg))
                return true;

            uint pid;
            GetWindowThreadProcessId(fg, out pid);
            return pid == (uint)Process.GetCurrentProcess().Id;
        }

        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
        private static bool IsCtrlDown() => (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;
        private static bool IsAltDown() => (GetAsyncKeyState(VK_MENU) & 0x8000) != 0;
        private static bool IsWinDown() => (GetAsyncKeyState(VK_LWIN) & 0x8000) != 0 ||
                                           (GetAsyncKeyState(VK_RWIN) & 0x8000) != 0;

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
            {
                if (!IsOurAppForeground())
                    return CallNextHookEx(_hookId, nCode, wParam, lParam);

                var info = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(KBDLLHOOKSTRUCT));
                int vk = info.vkCode;

                // --- Ctrl + Esc ---
                if (vk == VK_ESCAPE && IsCtrlDown())
                {
                    _onSpecialCombo("CtrlEsc");
                    return (IntPtr)1; // bloquea local
                }

                // --- Alt + Tab ---
                if (vk == VK_TAB && IsAltDown())
                {
                    _onSpecialCombo("AltTab");
                    return (IntPtr)1; // bloquea local
                }

                // --- Win + Tab ---
                if (vk == VK_TAB && IsWinDown())
                {
                    _onSpecialCombo("WinTab");
                    return (IntPtr)1; // bloquea local
                }
                if (vk == VK_F11 && IsAltDown())
                {
                    _onSpecialCombo("AltF11");
                    return (IntPtr)1;
                }
            }
            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        private static IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using (var curProcess = Process.GetCurrentProcess())
            using (var curModule = curProcess.MainModule)
            {
                string moduleName = curModule != null ? curModule.ModuleName : "user32.dll";
                return SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(moduleName), 0);
            }
        }

        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);
        [DllImport("user32.dll", SetLastError = true)] static extern bool UnhookWindowsHookEx(IntPtr hhk);
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hWnd, int gaFlags);
        [DllImport("user32.dll")] static extern bool IsChild(IntPtr hWndParent, IntPtr hWnd);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        static extern IntPtr GetModuleHandle(string lpModuleName);
    }
}
