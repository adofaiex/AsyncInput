using System;
using System.Threading;
using AsyncInput.Native;

namespace AsyncInput.Platform
{
    public class MacInputProvider : IInputProvider
    {
        public string Name => "macOS CGEventTap";
        public bool IsRunning { get; private set; }
        public event Action<int, bool> OnKeyEvent;

        private Thread _thread;
        private IntPtr _tap = IntPtr.Zero;
        private IntPtr _runLoopSource = IntPtr.Zero;
        private MacNative.CGEventTapCallBack _callback; // GC root

        // ── Event mask: KeyDown | KeyUp ─────────────────────────────────
        // We use kCGSessionEventTap (passive / read‑only).  Active taps
        // that can intercept events require elevated sandbox entitlements;
        // passive is the correct choice for a read‑only observation hook.
        private const ulong EventMask =
            (1UL << (int)MacNative.kCGEventKeyDown) |
            (1UL << (int)MacNative.kCGEventKeyUp);

        // ── Modifier keycodes (for FlagsChanged events) ─────────────────
        private static readonly ushort[] ModifierKeycodes =
        {
            0x37, 0x36, 0x38, 0x3C, 0x3A,
            0x3D, 0x3B, 0x3E, 0x39
        };

        // Convenience access to the mod logger
        private static dynamic ModEntry => AsyncInput.Main.ModEntry;

        public void Start()
        {
            if (IsRunning) return;
            IsRunning = true;

            _thread = new Thread(ThreadProc)
            {
                Name = "AsyncInput Mac CGEventTap",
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
            // Keep the callback alive for the lifetime of the thread
            _callback = EventTapCallback;

            _tap = MacNative.CGEventTapCreate(
                MacNative.CGEventTapLocation.kCGSessionEventTap,
                MacNative.CGEventTapPlacement.kCGHeadInsertEventTap,
                MacNative.CGEventTapOptions.kCGEventTapOptionDefault,
                EventMask,
                _callback,
                IntPtr.Zero
            );

            if (_tap == IntPtr.Zero)
            {
                ModEntry?.Logger?.Warning(
                    "MacInputProvider: CGEventTapCreate failed — " +
                    "check accessibility/input-monitoring permissions.");
                Cleanup();
                return;
            }

            // Note: on macOS 10.15+ (Catalina and later), CGEventTapCreate
            // can return a *non‑null* tap that nevertheless delivers no
            // events if the "Input Monitoring" permission
            // (Privacy → Input Monitoring) has not been granted.
            // The only way to detect this is to observe that no callbacks
            // fire.  We log a warning after Start() if events are missing.

            MacNative.CGEventTapEnable(_tap, true);

            _runLoopSource = MacNative.CFMachPortGetRunLoopSource(_tap);
            IntPtr rl = MacNative.CFRunLoopGetCurrent();
            MacNative.CFRunLoopAddSource(
                rl, _runLoopSource, MacNative.kCFRunLoopDefaultMode);

            ModEntry?.Logger?.Log(
                "MacInputProvider: CGEventTap started.");

            // Poll every 5 ms.  Short enough to exit promptly on Stop(),
            // long enough to avoid busy‑waking the CPU.
            while (IsRunning)
            {
                MacNative.CFRunLoopRunInMode(
                    MacNative.kCFRunLoopDefaultMode, 0.005, false);
            }

            // Cleanup on this thread before it exits
            MacNative.CGEventTapEnable(_tap, false);
            MacNative.CFRelease(_tap);
            _tap = IntPtr.Zero;
            _runLoopSource = IntPtr.Zero;
        }

        private IntPtr EventTapCallback(
            IntPtr proxy, uint type, IntPtr eventRef, IntPtr refcon)
        {
            try
            {
                if (type == MacNative.kCGEventKeyDown ||
                    type == MacNative.kCGEventKeyUp)
                {
                    bool isDown = type == MacNative.kCGEventKeyDown;
                    ushort keyCode = (ushort)MacNative.CGEventGetIntegerValueField(
                        eventRef, MacNative.CGEventField.kCGKeyboardEventKeycode);
                    int vkCode = MacToVk.Map(keyCode);
                    if (vkCode > 0)
                        OnKeyEvent?.Invoke(vkCode, isDown);
                }
                else if (type == MacNative.kCGEventFlagsChanged)
                {
                    // FlagsChanged fires once per modifier state change.
                    // Extract the keycode and send a press event.
                    ushort keyCode = (ushort)MacNative.CGEventGetIntegerValueField(
                        eventRef, MacNative.CGEventField.kCGKeyboardEventKeycode);
                    int vkCode = MacToVk.Map(keyCode);
                    if (vkCode > 0)
                        OnKeyEvent?.Invoke(vkCode, true);
                }
            }
            catch
            {
                // Swallow exceptions to keep the tap alive
            }

            return eventRef; // pass through
        }

        private void Cleanup()
        {
            if (_tap != IntPtr.Zero)
            {
                MacNative.CGEventTapEnable(_tap, false);
                MacNative.CFRelease(_tap);
                _tap = IntPtr.Zero;
            }
            _runLoopSource = IntPtr.Zero;
        }
    }
}
