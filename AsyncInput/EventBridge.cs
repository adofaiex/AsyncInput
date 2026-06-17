using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AsyncInput
{
    public static partial class Main
    {
        private static object _keyQueueInstance;
        private static Action<IntPtr> _enqueueFunc;
        private static IntPtr _buf;

        /// <summary>Fast VK→KeyLabel lookup. Indexed by Windows VK (0–255),
        /// value is the KeyLabel integer; –1 means unmapped.</summary>
        private static readonly int[] _vkToLabelFast;

        private static int _skyHookSize;
        private static readonly int[] _skyHookOffsets = new int[5];
        private static long _epochTicksValue;
        private static long _startSW;
        private static long _startTicks;

        // Sentinel: unmapped VK → fall back to KeyLabel.Default (124)
        private const int UnmappedSentinel = -1;
        private const int DefaultKeyLabel = 124;

        static Main()
        {
            _vkToLabelFast = new int[256];
            for (int i = 0; i < 256; i++)
                _vkToLabelFast[i] = UnmappedSentinel;
        }

        private static void OnKeyEvent(int vkCode, bool isPressed)
        {
            if (vkCode >= 0x01 && vkCode <= 0x06)
                return;
            if (_buf == IntPtr.Zero)
                return;

            var elapsed = (double)(Stopwatch.GetTimestamp() - _startSW) / Stopwatch.Frequency;
            var preciseTicks = _startTicks + (long)(elapsed * TimeSpan.TicksPerSecond);
            var unixSec = (preciseTicks - _epochTicksValue) / TimeSpan.TicksPerSecond;
            var subsecNano = (uint)((preciseTicks % TimeSpan.TicksPerSecond) * 100);

            // Fast VK→KeyLabel via int[] (no Dictionary overhead)
            int labelVal;
            if (vkCode >= 0 && vkCode < 256)
            {
                labelVal = _vkToLabelFast[vkCode];
                if (labelVal == UnmappedSentinel)
                    labelVal = DefaultKeyLabel;
            }
            else
            {
                labelVal = DefaultKeyLabel;
            }

            var label = Enum.ToObject(_keyLabelType, labelVal);
            var typeVal = Enum.ToObject(_eventTypeType, isPressed ? 0 : 1);
            var typeInt = ((IConvertible)typeVal).ToInt32(null);
            var labelInt = ((IConvertible)label).ToInt32(null);

            try
            {
                // Unsafe struct fill — single direct‑memory block write
                // replaces 5× Marshal.Write calls (no P/Invoke marshalling).
                unsafe
                {
                    byte* p = (byte*)_buf;
                    *(long*)(p + _skyHookOffsets[0]) = unixSec;
                    *(uint*)(p + _skyHookOffsets[1]) = subsecNano;
                    *(int*)(p + _skyHookOffsets[2]) = typeInt;
                    *(int*)(p + _skyHookOffsets[3]) = labelInt;
                    *(ushort*)(p + _skyHookOffsets[4]) = (ushort)vkCode;
                }

                _enqueueFunc(_buf);
            }
            catch (Exception ex)
            {
                ModEntry.Logger.Error($"OnKeyEvent error: {ex.Message}");
                ModEntry.Logger.Error($"  {ex.GetType().Name}: {ex.StackTrace}");
            }
        }
    }
}
