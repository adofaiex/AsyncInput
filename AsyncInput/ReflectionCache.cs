using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;

namespace AsyncInput
{
    public static partial class Main
    {
        private static Type _asyncInputMgrType;
        private static Type _keyLabelType;
        private static Type _eventTypeType;
        private static Type _skyHookEventType;
        private static FieldInfo _instanceField;
        private static FieldInfo _keyQueueField;
        private static MethodInfo _keyQueueEnqueue;

        private static void CacheReflection()
        {
            var asyncKeyCodeType = _asyncInputMgrType.Assembly.GetType("AsyncKeyCode");
            ModEntry.Logger.Log($"AsyncKeyCode: {asyncKeyCodeType?.FullName}");

            var labelField = asyncKeyCodeType.GetField("label");
            _keyLabelType = labelField.FieldType;
            ModEntry.Logger.Log($"KeyLabel type: {_keyLabelType?.FullName}");

            var skyHookAsm = _keyLabelType.Assembly;
            _skyHookEventType = skyHookAsm.GetType("SkyHook.SkyHookEvent");
            _eventTypeType = skyHookAsm.GetType("SkyHook.EventType");
            ModEntry.Logger.Log($"SkyHookEvent: {_skyHookEventType?.FullName}, EventType: {_eventTypeType?.FullName}");

            _skyHookSize = Marshal.SizeOf(_skyHookEventType);
            ModEntry.Logger.Log($"SkyHookEvent size: {_skyHookSize}");

            _skyHookOffsets[0] = Marshal.OffsetOf(_skyHookEventType, "TimeSec").ToInt32();
            _skyHookOffsets[1] = Marshal.OffsetOf(_skyHookEventType, "TimeSubsecNano").ToInt32();
            _skyHookOffsets[2] = Marshal.OffsetOf(_skyHookEventType, "Type").ToInt32();
            _skyHookOffsets[3] = Marshal.OffsetOf(_skyHookEventType, "Label").ToInt32();
            _skyHookOffsets[4] = Marshal.OffsetOf(_skyHookEventType, "Key").ToInt32();
            ModEntry.Logger.Log($"Offsets: TSec={_skyHookOffsets[0]} SubNano={_skyHookOffsets[1]} Type={_skyHookOffsets[2]} Label={_skyHookOffsets[3]} Key={_skyHookOffsets[4]}");

            _instanceField = _asyncInputMgrType.GetField("_instance",
                BindingFlags.Static | BindingFlags.NonPublic);
            ModEntry.Logger.Log($"_instance field: {_instanceField?.Name}");

            _keyQueueField = _asyncInputMgrType.GetField("keyQueue",
                BindingFlags.Static | BindingFlags.Public);
            var keyQueueType = _keyQueueField.FieldType;
            _keyQueueEnqueue = keyQueueType.GetMethod("Enqueue");
            ModEntry.Logger.Log($"keyQueue field: {_keyQueueField?.Name}, Enqueue method: {_keyQueueEnqueue != null}");

            var epochTicksField = _skyHookEventType.GetField("EpochTicks",
                BindingFlags.Static | BindingFlags.NonPublic);
            _epochTicksValue = (long)epochTicksField.GetValue(null);
            ModEntry.Logger.Log($"EpochTicks: {_epochTicksValue}");

            _buf = Marshal.AllocHGlobal(_skyHookSize);
            _keyQueueInstance = _keyQueueField.GetValue(null);

            BuildEnqueueFunc();
            BuildVkToLabelMap();
        }

        private static void BuildVkToLabelMap()
        {
            // Populate the int[] fast‑lookup table. Unmapped entries stay –1
            // (set in the static constructor) and fall back to KeyLabel.Default
            // in the event handler.  Values are the raw KeyLabel enum integers —
            // boxing deferred to the single Enum.ToObject call in OnKeyEvent.

            int KeyLabel(int v) => v;

            _vkToLabelFast[0x01] = KeyLabel(114); _vkToLabelFast[0x02] = KeyLabel(115);
            _vkToLabelFast[0x04] = KeyLabel(116); _vkToLabelFast[0x05] = KeyLabel(117);
            _vkToLabelFast[0x06] = KeyLabel(118);
            _vkToLabelFast[0x08] = KeyLabel(38); _vkToLabelFast[0x09] = KeyLabel(39);
            _vkToLabelFast[0x0D] = KeyLabel(65);
            _vkToLabelFast[0x10] = KeyLabel(66); _vkToLabelFast[0x11] = KeyLabel(78);
            _vkToLabelFast[0x12] = KeyLabel(80); _vkToLabelFast[0x13] = KeyLabel(86);
            _vkToLabelFast[0x14] = KeyLabel(53);
            _vkToLabelFast[0x1B] = KeyLabel(0);
            _vkToLabelFast[0x20] = KeyLabel(81);
            _vkToLabelFast[0x21] = KeyLabel(89); _vkToLabelFast[0x22] = KeyLabel(92);
            _vkToLabelFast[0x23] = KeyLabel(91); _vkToLabelFast[0x24] = KeyLabel(88);
            _vkToLabelFast[0x25] = KeyLabel(94); _vkToLabelFast[0x26] = KeyLabel(93);
            _vkToLabelFast[0x27] = KeyLabel(96); _vkToLabelFast[0x28] = KeyLabel(95);
            _vkToLabelFast[0x2C] = KeyLabel(84); _vkToLabelFast[0x2D] = KeyLabel(87);
            _vkToLabelFast[0x2E] = KeyLabel(90);
            _vkToLabelFast[0x30] = KeyLabel(35); _vkToLabelFast[0x31] = KeyLabel(26);
            _vkToLabelFast[0x32] = KeyLabel(27); _vkToLabelFast[0x33] = KeyLabel(28);
            _vkToLabelFast[0x34] = KeyLabel(29); _vkToLabelFast[0x35] = KeyLabel(30);
            _vkToLabelFast[0x36] = KeyLabel(31); _vkToLabelFast[0x37] = KeyLabel(32);
            _vkToLabelFast[0x38] = KeyLabel(33); _vkToLabelFast[0x39] = KeyLabel(34);
            _vkToLabelFast[0x41] = KeyLabel(54); _vkToLabelFast[0x42] = KeyLabel(71);
            _vkToLabelFast[0x43] = KeyLabel(69); _vkToLabelFast[0x44] = KeyLabel(56);
            _vkToLabelFast[0x45] = KeyLabel(42); _vkToLabelFast[0x46] = KeyLabel(57);
            _vkToLabelFast[0x47] = KeyLabel(58); _vkToLabelFast[0x48] = KeyLabel(59);
            _vkToLabelFast[0x49] = KeyLabel(47); _vkToLabelFast[0x4A] = KeyLabel(60);
            _vkToLabelFast[0x4B] = KeyLabel(61); _vkToLabelFast[0x4C] = KeyLabel(62);
            _vkToLabelFast[0x4D] = KeyLabel(73); _vkToLabelFast[0x4E] = KeyLabel(72);
            _vkToLabelFast[0x4F] = KeyLabel(48); _vkToLabelFast[0x50] = KeyLabel(49);
            _vkToLabelFast[0x51] = KeyLabel(40); _vkToLabelFast[0x52] = KeyLabel(43);
            _vkToLabelFast[0x53] = KeyLabel(55); _vkToLabelFast[0x54] = KeyLabel(44);
            _vkToLabelFast[0x55] = KeyLabel(46); _vkToLabelFast[0x56] = KeyLabel(70);
            _vkToLabelFast[0x57] = KeyLabel(41); _vkToLabelFast[0x58] = KeyLabel(68);
            _vkToLabelFast[0x59] = KeyLabel(45); _vkToLabelFast[0x5A] = KeyLabel(67);
            _vkToLabelFast[0x5B] = KeyLabel(79); _vkToLabelFast[0x5C] = KeyLabel(79);
            _vkToLabelFast[0x60] = KeyLabel(110); _vkToLabelFast[0x61] = KeyLabel(107);
            _vkToLabelFast[0x62] = KeyLabel(108); _vkToLabelFast[0x63] = KeyLabel(109);
            _vkToLabelFast[0x64] = KeyLabel(104); _vkToLabelFast[0x65] = KeyLabel(105);
            _vkToLabelFast[0x66] = KeyLabel(106); _vkToLabelFast[0x67] = KeyLabel(101);
            _vkToLabelFast[0x68] = KeyLabel(102); _vkToLabelFast[0x69] = KeyLabel(103);
            _vkToLabelFast[0x6A] = KeyLabel(99); _vkToLabelFast[0x6B] = KeyLabel(112);
            _vkToLabelFast[0x6D] = KeyLabel(100); _vkToLabelFast[0x6E] = KeyLabel(111);
            _vkToLabelFast[0x6F] = KeyLabel(98);
            _vkToLabelFast[0x70] = KeyLabel(1); _vkToLabelFast[0x71] = KeyLabel(2);
            _vkToLabelFast[0x72] = KeyLabel(3); _vkToLabelFast[0x73] = KeyLabel(4);
            _vkToLabelFast[0x74] = KeyLabel(5); _vkToLabelFast[0x75] = KeyLabel(6);
            _vkToLabelFast[0x76] = KeyLabel(7); _vkToLabelFast[0x77] = KeyLabel(8);
            _vkToLabelFast[0x78] = KeyLabel(9); _vkToLabelFast[0x79] = KeyLabel(10);
            _vkToLabelFast[0x7A] = KeyLabel(11); _vkToLabelFast[0x7B] = KeyLabel(12);
            _vkToLabelFast[0x7C] = KeyLabel(13); _vkToLabelFast[0x7D] = KeyLabel(14);
            _vkToLabelFast[0x7E] = KeyLabel(15); _vkToLabelFast[0x7F] = KeyLabel(16);
            _vkToLabelFast[0x80] = KeyLabel(17); _vkToLabelFast[0x81] = KeyLabel(18);
            _vkToLabelFast[0x82] = KeyLabel(19); _vkToLabelFast[0x83] = KeyLabel(20);
            _vkToLabelFast[0x84] = KeyLabel(21); _vkToLabelFast[0x85] = KeyLabel(22);
            _vkToLabelFast[0x86] = KeyLabel(23); _vkToLabelFast[0x87] = KeyLabel(24);
            _vkToLabelFast[0x90] = KeyLabel(97); _vkToLabelFast[0x91] = KeyLabel(85);
            _vkToLabelFast[0xA0] = KeyLabel(66); _vkToLabelFast[0xA1] = KeyLabel(77);
            _vkToLabelFast[0xA2] = KeyLabel(78); _vkToLabelFast[0xA3] = KeyLabel(83);
            _vkToLabelFast[0xA4] = KeyLabel(80); _vkToLabelFast[0xA5] = KeyLabel(82);
            _vkToLabelFast[0xBA] = KeyLabel(63); _vkToLabelFast[0xBB] = KeyLabel(37);
            _vkToLabelFast[0xBC] = KeyLabel(74); _vkToLabelFast[0xBD] = KeyLabel(36);
            _vkToLabelFast[0xBE] = KeyLabel(75); _vkToLabelFast[0xBF] = KeyLabel(76);
            _vkToLabelFast[0xC0] = KeyLabel(25);
            _vkToLabelFast[0xDB] = KeyLabel(50); _vkToLabelFast[0xDC] = KeyLabel(52);
            _vkToLabelFast[0xDD] = KeyLabel(51); _vkToLabelFast[0xDE] = KeyLabel(64);
        }

        private static void BuildEnqueueFunc()
        {
            var queueField = typeof(Main).GetField("_keyQueueInstance",
                BindingFlags.Static | BindingFlags.NonPublic);
            var dm = new DynamicMethod("EnqueueEvent", typeof(void),
                new[] { typeof(IntPtr) }, typeof(Main).Module, true);
            var il = dm.GetILGenerator();
            il.Emit(OpCodes.Ldsfld, queueField);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldobj, _skyHookEventType);
            il.Emit(OpCodes.Call, _keyQueueEnqueue);
            il.Emit(OpCodes.Ret);
            _enqueueFunc = (Action<IntPtr>)dm.CreateDelegate(typeof(Action<IntPtr>));
        }
    }
}
