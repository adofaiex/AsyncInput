using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

namespace AsyncInput
{
    public static partial class Main
    {
        private static object _keyQueueInstance;
        private static Action<IntPtr> _enqueueFunc;
        private static IntPtr _buf;
        private static readonly Dictionary<int, object> _vkToLabel = new Dictionary<int, object>();
        private static int _skyHookSize;
        private static readonly int[] _skyHookOffsets = new int[5];
        private static long _epochTicksValue;
        private static long _startSW;
        private static long _startTicks;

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

            _vkToLabel.TryGetValue(vkCode, out var label);
            if (label == null)
                label = Enum.ToObject(_keyLabelType, 124);

            var typeVal = Enum.ToObject(_eventTypeType, isPressed ? 0 : 1);

            try
            {
                Marshal.WriteInt64(_buf, _skyHookOffsets[0], unixSec);
                Marshal.WriteInt32(_buf, _skyHookOffsets[1], (int)subsecNano);
                var typeInt = ((IConvertible)typeVal).ToInt32(null);
                Marshal.WriteInt32(_buf, _skyHookOffsets[2], typeInt);
                var labelInt = ((IConvertible)label).ToInt32(null);
                Marshal.WriteInt32(_buf, _skyHookOffsets[3], labelInt);
                Marshal.WriteInt16(_buf, _skyHookOffsets[4], (short)(ushort)vkCode);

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
