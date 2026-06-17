using System;
using System.Runtime.InteropServices;

namespace AsyncInput.Native
{
    internal static class MacNative
    {
        // ── CoreGraphics ────────────────────────────────────────────────
        private const string CoreGraphicsPath =
            "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";

        [DllImport(CoreGraphicsPath)]
        public static extern IntPtr CGEventTapCreate(
            CGEventTapLocation tap,
            CGEventTapPlacement place,
            CGEventTapOptions options,
            ulong eventsOfInterest,
            CGEventTapCallBack callback,
            IntPtr refcon);

        [DllImport(CoreGraphicsPath)]
        public static extern void CGEventTapEnable(
            IntPtr tap, bool enable);

        [DllImport(CoreGraphicsPath)]
        public static extern ulong CGEventGetType(IntPtr eventRef);

        [DllImport(CoreGraphicsPath)]
        public static extern long CGEventGetIntegerValueField(
            IntPtr eventRef, CGEventField field);

        // ── CoreFoundation ──────────────────────────────────────────────
        private const string CoreFoundationPath =
            "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

        [DllImport(CoreFoundationPath)]
        public static extern IntPtr CFMachPortGetRunLoopSource(
            IntPtr cfMachPort);

        [DllImport(CoreFoundationPath)]
        public static extern void CFRunLoopAddSource(
            IntPtr runLoop, IntPtr source, IntPtr mode);

        [DllImport(CoreFoundationPath)]
        public static extern int CFRunLoopRunInMode(
            IntPtr mode, double seconds, bool returnAfterSourceHandled);

        [DllImport(CoreFoundationPath)]
        public static extern void CFRunLoopStop(IntPtr runLoop);

        [DllImport(CoreFoundationPath)]
        public static extern IntPtr CFRunLoopGetCurrent();

        [DllImport(CoreFoundationPath)]
        public static extern void CFRelease(IntPtr cfObject);

        // ── libSystem (dlopen / dlsym) ──────────────────────────────────
        private const string LibSystem = "libSystem.dylib";

        [DllImport(LibSystem)]
        private static extern IntPtr dlopen(string path, int mode);

        [DllImport(LibSystem)]
        private static extern IntPtr dlsym(IntPtr handle, string symbol);

        private const int RTLD_NOW = 2;
        private const int RTLD_GLOBAL = 0x0008;

        // ── Constants ───────────────────────────────────────────────────

        public const uint kCGEventKeyDown = 10;
        public const uint kCGEventKeyUp = 11;
        public const uint kCGEventFlagsChanged = 12;

        /// <summary>Value returned by CGEventGetType when the tap has
        /// been disabled by a timeout.</summary>
        public const ulong kCGEventTapDisabledByTimeout = 0xFFFFFFFE;

        /// <summary>kCFRunLoopDefaultMode CFStringRef — resolved from
        /// CoreFoundation at module init.</summary>
        public static readonly IntPtr kCFRunLoopDefaultMode;

        // ── Delegate ────────────────────────────────────────────────────
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr CGEventTapCallBack(
            IntPtr proxy, uint type, IntPtr eventRef, IntPtr refcon);

        // ── Enums ───────────────────────────────────────────────────────

        public enum CGEventTapLocation
        {
            kCGSessionEventTap = 1
        }

        public enum CGEventTapPlacement
        {
            kCGHeadInsertEventTap = 0
        }

        public enum CGEventTapOptions
        {
            kCGEventTapOptionDefault = 0
        }

        public enum CGEventField : uint
        {
            kCGKeyboardEventKeycode = 3
        }

        // ── Static constructor — resolve CoreFoundation constants ───────
        // kCFRunLoopDefaultMode is a global CFStringRef exported by
        // CoreFoundation.  C# cannot directly import exported global
        // variables via [DllImport] — the closest hack (declaring an
        // extern method with EntryPoint = the variable name) relies on
        // undocumented Mono behaviour that has regressed in recent
        // versions.  Using dlopen + dlsym is the correct portable way
        // to read a framework‑exported global from managed code.
        static MacNative()
        {
            IntPtr cfHandle = dlopen(CoreFoundationPath,
                RTLD_NOW | RTLD_GLOBAL);
            if (cfHandle != IntPtr.Zero)
            {
                IntPtr sym = dlsym(cfHandle, "kCFRunLoopDefaultMode");
                if (sym != IntPtr.Zero)
                    kCFRunLoopDefaultMode = Marshal.ReadIntPtr(sym);
            }
        }
    }
}
