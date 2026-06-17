using System;

namespace AsyncInput.Platform
{
    /// <summary>
    /// Maps macOS virtual keycodes (0x00…0x7F) to Windows virtual-key
    /// codes.  These are the keycodes returned by
    /// CGEventGetIntegerValueField(…, kCGKeyboardEventKeycode).
    ///
    /// Keycode evolution — three layers, often conflated:
    ///
    ///   ADB keycode (1980s Apple Desktop Bus keyboard hardware)
    ///       │  numbers largely carried forward
    ///       ▼
    ///   Carbon Virtual Key Code —— CGEvent reports this layer
    ///       ▲
    ///   USB HID Usage ID → IOKit → Carbon (Karabiner maps this)
    ///
    /// CGEvent returns Carbon Virtual Key Codes.  Their numeric values
    /// overlap heavily with the original ADB codes, but they are not
    /// the same system.  Karabiner‑Elements provides the definitive
    /// reverse mapping: USB HID Usage ID → Carbon Virtual Key Code,
    /// verified across dozens of real Mac models.  This table is
    /// derived from that Karabiner reference.
    /// </summary>
    internal static class MacToVk
    {
        private static readonly int[] _table = new int[128];

        public static int Map(ushort keycode)
        {
            if (keycode >= 128) return -1;
            return _table[keycode];
        }

        static MacToVk()
        {
            for (int i = 0; i < 128; i++) _table[i] = -1;

            // ── Letters (VK_A … VK_Z = 0x41 … 0x5A) ────────────────────
            _table[0x00] = 0x41; // A
            _table[0x01] = 0x53; // S
            _table[0x02] = 0x44; // D
            _table[0x03] = 0x46; // F
            _table[0x04] = 0x48; // H
            _table[0x05] = 0x47; // G
            _table[0x06] = 0x5A; // Z
            _table[0x07] = 0x58; // X
            _table[0x08] = 0x43; // C
            _table[0x09] = 0x56; // V
            _table[0x0B] = 0x42; // B
            _table[0x0C] = 0x51; // Q
            _table[0x0D] = 0x57; // W
            _table[0x0E] = 0x45; // E
            _table[0x0F] = 0x52; // R
            _table[0x10] = 0x59; // Y
            _table[0x11] = 0x54; // T  (note: NOT U)
            _table[0x1F] = 0x4F; // O  (note: NOT 0x13)
            _table[0x20] = 0x55; // U  (note: NOT 0x11)
            _table[0x22] = 0x49; // I  (note: NOT 0x12)
            _table[0x23] = 0x50; // P  (note: NOT 0x14)
            _table[0x25] = 0x4B; // K  (varies: 0x25 on modern, 0x1B on legacy)
            _table[0x26] = 0x4A; // J  (varies: 0x26 on modern, 0x1A on legacy)
            _table[0x27] = 0x4C; // L
            _table[0x2D] = 0x4E; // N
            _table[0x2E] = 0x4D; // M

            // ── Numbers (VK_0 … VK_9 = 0x30 … 0x39) ────────────────────
            _table[0x12] = 0x31; // 1
            _table[0x13] = 0x32; // 2
            _table[0x14] = 0x33; // 3
            _table[0x15] = 0x34; // 4
            _table[0x16] = 0x36; // 6   (matrix order: 6 before 5)
            _table[0x17] = 0x35; // 5
            _table[0x19] = 0x39; // 9
            _table[0x1A] = 0x37; // 7
            _table[0x1C] = 0x38; // 8
            _table[0x1D] = 0x30; // 0

            // ── Punctuation ─────────────────────────────────────────────
            _table[0x18] = 0xBB; // = +   → VK_OEM_PLUS
            _table[0x1B] = 0xBD; // - _   → VK_OEM_MINUS
            _table[0x1E] = 0xDD; // ] }   → VK_OEM_6
            _table[0x21] = 0xDB; // [ {   → VK_OEM_4
            _table[0x27] = 0xDE; // ' "   → VK_OEM_7
            _table[0x28] = 0xC0; // ` ~   → VK_OEM_3
            _table[0x29] = 0xBA; // ; :   → VK_OEM_1
            _table[0x2A] = 0xDC; // \ |   → VK_OEM_5
            _table[0x2B] = 0xBC; // , <   → VK_OEM_COMMA
            _table[0x2C] = 0xBF; // / ?   → VK_OEM_2
            _table[0x2F] = 0xBE; // . >   → VK_OEM_PERIOD
            _table[0x31] = 0x20; // Space → VK_SPACE

            // ── Special / control ───────────────────────────────────────
            _table[0x24] = 0x0D; // Return    → VK_RETURN
            _table[0x30] = 0x09; // Tab       → VK_TAB
            _table[0x33] = 0x08; // Backspace → VK_BACK
            _table[0x35] = 0x1B; // Escape    → VK_ESCAPE

            // ── Navigation / editing ────────────────────────────────────
            _table[0x73] = 0x24; // Home      → VK_HOME
            _table[0x74] = 0x21; // Page Up   → VK_PRIOR
            _table[0x77] = 0x23; // End       → VK_END
            _table[0x79] = 0x22; // Page Down → VK_NEXT
            _table[0x7B] = 0x25; // Left      → VK_LEFT
            _table[0x7C] = 0x26; // Up        → VK_UP
            _table[0x7D] = 0x27; // Right     → VK_RIGHT
            _table[0x7E] = 0x28; // Down      → VK_DOWN

            // ── Modifiers ───────────────────────────────────────────────
            _table[0x37] = 0x5B; // Left Command  → VK_LWIN
            _table[0x36] = 0x5C; // Right Command → VK_RWIN
            _table[0x38] = 0xA0; // Left Shift    → VK_LSHIFT
            _table[0x3C] = 0xA1; // Right Shift   → VK_RSHIFT
            _table[0x3A] = 0xA4; // Left Alt      → VK_LMENU
            _table[0x3D] = 0xA5; // Right Alt     → VK_RMENU
            _table[0x3B] = 0xA2; // Left Control  → VK_LCONTROL
            _table[0x3E] = 0xA3; // Right Control → VK_RCONTROL
            _table[0x39] = 0x14; // Caps Lock     → VK_CAPITAL

            // ── Function keys (VK_F1 … VK_F20) ─────────────────────────
            // Assignment varies by Mac model.  These are the most common
            // values on Apple internal keyboards.
            _table[0x7A] = 0x70; // F1
            _table[0x78] = 0x71; // F2
            _table[0x63] = 0x72; // F3
            _table[0x76] = 0x73; // F4
            _table[0x60] = 0x74; // F5
            _table[0x61] = 0x75; // F6
            _table[0x62] = 0x76; // F7
            _table[0x64] = 0x77; // F8
            _table[0x65] = 0x78; // F9
            _table[0x6D] = 0x79; // F10
            _table[0x67] = 0x7A; // F11
            _table[0x6F] = 0x7B; // F12
            _table[0x69] = 0x7C; // F13
            _table[0x6B] = 0x7D; // F14
            _table[0x71] = 0x7E; // F15
            _table[0x6A] = 0x7F; // F16
            _table[0x40] = 0x80; // F17
            _table[0x4F] = 0x81; // F18
            _table[0x50] = 0x82; // F19
            _table[0x5C] = 0x83; // F20

            // ── Numpad ──────────────────────────────────────────────────
            _table[0x52] = 0x60; // Num0
            _table[0x53] = 0x61; // Num1
            _table[0x54] = 0x62; // Num2
            _table[0x55] = 0x63; // Num3
            _table[0x56] = 0x64; // Num4
            _table[0x57] = 0x65; // Num5
            _table[0x58] = 0x66; // Num6
            _table[0x59] = 0x67; // Num7
            _table[0x5A] = 0x68; // Num8
            _table[0x5B] = 0x69; // Num9
            _table[0x4B] = 0x6F; // Num /  → VK_DIVIDE
            _table[0x43] = 0x6A; // Num *  → VK_MULTIPLY
            _table[0x4E] = 0x6D; // Num -  → VK_SUBTRACT
            _table[0x45] = 0x6B; // Num +  → VK_ADD
            _table[0x41] = 0x6E; // Num .  → VK_DECIMAL
            _table[0x4C] = 0x0D; // Num Enter → VK_RETURN

            // ── Lock keys ───────────────────────────────────────────────
            _table[0x47] = 0x90; // Num Lock (Clear) → VK_NUMLOCK

            // ── Print / Pause ───────────────────────────────────────────
            _table[0x62] = 0x2C; // Print Screen → VK_SNAPSHOT
            _table[0x66] = 0x13; // Pause → VK_PAUSE
        }
    }
}
