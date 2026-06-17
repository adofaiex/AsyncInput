using System;
using System.Runtime.InteropServices;

namespace AsyncInput.Native
{
    internal static class LinuxNative
    {
        // ── libX11 ──────────────────────────────────────────────────────
        private const string LibX11 = "libX11.so.6";

        [DllImport(LibX11)]
        public static extern IntPtr XOpenDisplay(string displayName);

        [DllImport(LibX11)]
        public static extern int XDefaultRootWindow(IntPtr display);

        [DllImport(LibX11)]
        public static extern int XNextEvent(IntPtr display, IntPtr eventReturn);

        [DllImport(LibX11)]
        public static extern int XPending(IntPtr display);

        [DllImport(LibX11)]
        public static extern int XCloseDisplay(IntPtr display);

        [DllImport(LibX11)]
        public static extern int XFree(IntPtr data);

        [DllImport(LibX11)]
        public static extern int XConnectionNumber(IntPtr display);

        [DllImport(LibX11)]
        public static extern int XQueryExtension(
            IntPtr display, string name,
            out int majorOpcode, out int firstEvent, out int firstError);

        [DllImport(LibX11)]
        public static extern int XGetEventData(IntPtr display, IntPtr cookie);

        [DllImport(LibX11)]
        public static extern void XFreeEventData(IntPtr display, IntPtr cookie);

        // ── libXi ───────────────────────────────────────────────────────
        private const string LibXi = "libXi.so.6";

        [DllImport(LibXi)]
        public static extern int XIQueryVersion(
            IntPtr display, ref int major, ref int minor);

        [DllImport(LibXi)]
        public static extern int XISelectEvents(
            IntPtr display, int window,
            [In] XIEventMask[] masks, int numMasks);

        // ── Constants ───────────────────────────────────────────────────
        public const int GenericEvent = 35;
        public const int XI_RawKeyPress = 17;
        public const int XI_RawKeyRelease = 18;
        public const int XIAllDevices = 0;
        public const int Success = 0;

        // ── Structures ──────────────────────────────────────────────────

        [StructLayout(LayoutKind.Sequential)]
        public struct XIEventMask
        {
            public int deviceId;
            public int maskLen;
            public IntPtr mask;
        }

        // XIRawEvent layout used only to compute offsets at runtime.
        // Fields must match the C ABI so Marshal.OffsetOf is correct.
        [StructLayout(LayoutKind.Sequential)]
        private struct XIRawEventLayout
        {
            public int type;
            public long serial;
            public int sendEvent;
            public IntPtr display;
            public int extension;
            public int evtype;
            public long time;
            public int deviceid;
            public int sourceid;
            public int detail;
        }

        /// <summary>
        /// Pre‑computed byte offset of the <c>detail</c> (keycode) field
        /// within a XIRawEvent structure on the current platform.
        /// </summary>
        public static readonly int DetailOffset =
            (int)Marshal.OffsetOf(typeof(XIRawEventLayout), "detail");

        /// <summary>
        /// Byte offset of the <c>data</c> pointer within an XEvent when
        /// interpreted as XGenericEventCookie.  On x86_64 this is 48.
        /// </summary>
        public const int CookieDataOffset = 48;
    }
}
