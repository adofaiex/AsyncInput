using System;
using System.Runtime.InteropServices;
using System.Threading;
using AsyncInput.Native;

namespace AsyncInput.Platform
{
    public class LinuxInputProvider : IInputProvider
    {
        public string Name => "Linux XInput2";
        // ⚠  XInput2 只在 X11 会话下可用。Wayland 默认不暴露全局
        //    RawKeyPress/RawKeyRelease 事件，且 XWayland 兼容层也不
        //    支持 XISelectEvents 全局钩子。在纯 Wayland 环境中此
        //    Provider 会因 XOpenDisplay 失败或 XISelectEvents 失败
        //    而静默停用。这是一个无法绕过的基础平台限制。
        public bool IsRunning { get; private set; }
        public event Action<int, bool> OnKeyEvent;

        private Thread _thread;
        private IntPtr _display = IntPtr.Zero;
        private readonly int _eventBufferSize = 192; // sizeof(XEvent)
        private IntPtr _eventBuffer = IntPtr.Zero;
        private int _xiOpcode = -1;

        // Offset cache
        private static readonly int DetailOffset;

        static LinuxInputProvider()
        {
            try
            {
                DetailOffset = LinuxNative.DetailOffset;
            }
            catch
            {
                DetailOffset = 56; // x86_64 fallback
            }
        }

        public void Start()
        {
            if (IsRunning) return;
            IsRunning = true;

            _thread = new Thread(ThreadProc)
            {
                Name = "AsyncInput Linux XInput2",
                IsBackground = true
            };
            _thread.Start();
        }

        public void Stop()
        {
            IsRunning = false;
            _thread?.Join(2000);
            _thread = null;
        }

        public void Dispose()
        {
            Stop();
        }

        private void ThreadProc()
        {
            // ── Open display ────────────────────────────────────────────
            _display = LinuxNative.XOpenDisplay(null);
            if (_display == IntPtr.Zero)
            {
                ModEntry?.Logger?.Warning(
                    "LinuxInputProvider: XOpenDisplay returned null — " +
                    "no X11 session available.");
                IsRunning = false;
                return;
            }

            // ── Allocate event buffer ────────────────────────────────────
            _eventBuffer = Marshal.AllocHGlobal(_eventBufferSize);

            // ── Check XInput2 extension ─────────────────────────────────
            if (LinuxNative.XQueryExtension(_display, "XInputExtension",
                    out int xiOpcode, out _, out _) == 0)
            {
                ModEntry?.Logger?.Error(
                    "LinuxInputProvider: XInput extension not found.");
                Cleanup();
                return;
            }
            _xiOpcode = xiOpcode;

            int major = 2, minor = 0;
            if (LinuxNative.XIQueryVersion(_display, ref major, ref minor)
                    != LinuxNative.Success)
            {
                ModEntry?.Logger?.Error(
                    $"LinuxInputProvider: XIQueryVersion v2.0 failed " +
                    $"(got v{major}.{minor}).");
                Cleanup();
                return;
            }
            int rootWindow = LinuxNative.XDefaultRootWindow(_display);

            // ── Register for RawKeyPress / RawKeyRelease ────────────────
            var maskBytes = new byte[3];
            int rkp = LinuxNative.XI_RawKeyPress;   // 17
            int rkr = LinuxNative.XI_RawKeyRelease;  // 18
            maskBytes[rkp / 8] |= (byte)(1 << (rkp % 8));
            maskBytes[rkr / 8] |= (byte)(1 << (rkr % 8));

            IntPtr maskPtr = Marshal.AllocHGlobal(maskBytes.Length);
            Marshal.Copy(maskBytes, 0, maskPtr, maskBytes.Length);

            var xiMasks = new LinuxNative.XIEventMask[1];
            xiMasks[0] = new LinuxNative.XIEventMask
            {
                deviceId = LinuxNative.XIAllDevices,
                maskLen = maskBytes.Length,
                mask = maskPtr
            };

            int selRet = LinuxNative.XISelectEvents(
                _display, rootWindow, xiMasks, 1);
            Marshal.FreeHGlobal(maskPtr);

            if (selRet != LinuxNative.Success)
            {
                ModEntry?.Logger?.Error(
                    "LinuxInputProvider: XISelectEvents failed.");
                Cleanup();
                return;
            }

            ModEntry?.Logger?.Log(
                "LinuxInputProvider: XInput2 hook started.");

            // ── Event loop ──────────────────────────────────────────────
            while (IsRunning)
            {
                // Non-blocking: XPending returns queued-event count.
                while (IsRunning && LinuxNative.XPending(_display) > 0)
                {
                    if (LinuxNative.XNextEvent(_display, _eventBuffer) != 0)
                        continue;

                    int type = Marshal.ReadInt32(_eventBuffer);
                    if (type != LinuxNative.GenericEvent)
                        continue;

                    ProcessGenericEvent();
                }

                if (!IsRunning) break;
                // Sleep(1) has ~1–10 ms actual resolution depending on the
                // kernel's CONFIG_HZ (100 Hz → 10 ms; 250 Hz → 4 ms;
                // 1000 Hz → 1 ms, which is typical for desktop distros).
                // Use poll() + eventfd if latency becomes a concern on
                // low‑HZ or server kernels.
                Thread.Sleep(1);
            }

            // ── Cleanup ─────────────────────────────────────────────────
            Cleanup();
        }

        private void ProcessGenericEvent()
        {
            // Read XGenericEventCookie fields from the event buffer.
            // The XEvent union's cookie member starts at the same address.
            //
            // Layout (x86_64 packed by the C ABI, matched by Sequential struct logic):
            //   +0  int          type
            //   +8  unsigned long serial
            //   +16 Bool         send_event
            //   +24 Display*     display
            //   +32 int          extension
            //   +36 int          evtype
            //   +40 unsigned int cookie  (XGenericEventCookie
            //   +48 void*        data     diverges from XIRawEvent here)

            int extension = Marshal.ReadInt32(_eventBuffer, 32);
            if (extension != _xiOpcode)
                return;

            int evtype = Marshal.ReadInt32(_eventBuffer, 36);
            if (evtype != LinuxNative.XI_RawKeyPress &&
                evtype != LinuxNative.XI_RawKeyRelease)
                return;

            // Retrieve the raw event data
            if (LinuxNative.XGetEventData(_display, _eventBuffer) == 0)
                return;

            try
            {
                IntPtr dataPtr = Marshal.ReadIntPtr(_eventBuffer,
                    LinuxNative.CookieDataOffset);
                if (dataPtr == IntPtr.Zero)
                    return;

                bool isDown = evtype == LinuxNative.XI_RawKeyPress;
                int detail = Marshal.ReadInt32(dataPtr, DetailOffset);
                if (detail <= 0)
                    return;

                int vkCode = X11ToVk.Map(detail);
                if (vkCode > 0)
                    OnKeyEvent?.Invoke(vkCode, isDown);
            }
            finally
            {
                LinuxNative.XFreeEventData(_display, _eventBuffer);
            }
        }

        private void Cleanup()
        {
            if (_eventBuffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_eventBuffer);
                _eventBuffer = IntPtr.Zero;
            }

            if (_display != IntPtr.Zero)
            {
                LinuxNative.XCloseDisplay(_display);
                _display = IntPtr.Zero;
            }
        }

        // Convenience: access the mod logger from the base namespace.
        private static dynamic ModEntry => AsyncInput.Main.ModEntry;
    }
}
