using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using AsyncInput.Native;

namespace AsyncInput.Platform
{
    public class WindowsInputProvider : IInputProvider
    {
        public string Name => "Windows Hook";
        public bool IsRunning { get; private set; }
        public event Action<int, bool> OnKeyEvent;

        private Thread _hookThread;
        private IntPtr _hookId = IntPtr.Zero;
        private Native.WindowsNative.LowLevelKeyboardProc _hookProc;
        private uint _threadId;

        private static readonly IntPtr ModuleHandle;

        static WindowsInputProvider()
        {
            using (Process curProcess = Process.GetCurrentProcess())
            using (ProcessModule curModule = curProcess.MainModule)
                ModuleHandle = Native.WindowsNative.GetModuleHandle(curModule.ModuleName);
        }

        public void Start()
        {
            if (IsRunning) return;
            IsRunning = true;

            _hookThread = new Thread(HookThreadProc)
            {
                Name = "AsyncInput Windows Hook",
                IsBackground = true
            };
            _hookThread.Start();
        }

        public void Stop()
        {
            IsRunning = false;
            if (_hookId != IntPtr.Zero)
            {
                Native.WindowsNative.PostThreadMessage(_threadId,
                    Native.WindowsNative.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
                _hookId = IntPtr.Zero;
            }
            _hookThread?.Join(2000);
            _hookThread = null;
        }

        public void Dispose()
        {
            Stop();
        }

        private void HookThreadProc()
        {
            _threadId = Native.WindowsNative.GetCurrentThreadId();
            _hookProc = HookCallback;

            _hookId = Native.WindowsNative.SetWindowsHookEx(
                Native.WindowsNative.WH_KEYBOARD_LL,
                _hookProc,
                ModuleHandle,
                0
            );

            if (_hookId == IntPtr.Zero)
                return;

            while (IsRunning &&
                   Native.WindowsNative.GetMessage(out var msg, IntPtr.Zero, 0, 0) != 0)
            {
            }

            if (_hookId != IntPtr.Zero)
            {
                Native.WindowsNative.UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                bool isDown = msg == Native.WindowsNative.WM_KEYDOWN ||
                              msg == Native.WindowsNative.WM_SYSKEYDOWN;
                bool isUp = msg == Native.WindowsNative.WM_KEYUP ||
                            msg == Native.WindowsNative.WM_SYSKEYUP;

                if (isDown || isUp)
                {
                    var khs = Marshal.PtrToStructure<
                        Native.WindowsNative.KBDLLHOOKSTRUCT>(lParam);

                    OnKeyEvent?.Invoke((int)khs.vkCode, isDown);
                }
            }

            return Native.WindowsNative.CallNextHookEx(
                _hookId, nCode, wParam, lParam);
        }
    }
}
