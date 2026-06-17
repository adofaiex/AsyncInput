using System;

namespace AsyncInput.Platform
{
    /// <summary>
    /// Maps X11 keycodes (as received from XInput2 raw events) to
    /// Windows virtual-key codes.  The mapping assumes the default
    /// X11 keyboard layout: <c>evdev code + 8</c>, which covers the
    /// range 8–255 and matches every modern Linux X11 server.
    /// </summary>
    internal static class X11ToVk
    {
        private static readonly int[] _table = new int[256];

        /// <summary>Map an X11 keycode (0–255) to a Windows VK code,
        /// or –1 if the key has no known equivalent.</summary>
        public static int Map(int keycode)
        {
            if (keycode < 0 || keycode > 255) return -1;
            return _table[keycode];
        }

        static X11ToVk()
        {
            // Default: unmapped
            for (int i = 0; i < 256; i++) _table[i] = -1;

            // Helper: evdev → X11 keycode (default offset +8)
            int XK(int evdev) => evdev + 8;

            // ── Letters (VK_A … VK_Z = 0x41 … 0x5A) ────────────────────
            _table[XK(16)] = 0x51; // Q
            _table[XK(17)] = 0x57; // W
            _table[XK(18)] = 0x45; // E
            _table[XK(19)] = 0x52; // R
            _table[XK(20)] = 0x54; // T
            _table[XK(21)] = 0x59; // Y
            _table[XK(22)] = 0x55; // U
            _table[XK(23)] = 0x49; // I
            _table[XK(24)] = 0x4F; // O
            _table[XK(25)] = 0x50; // P
            _table[XK(30)] = 0x41; // A
            _table[XK(31)] = 0x53; // S
            _table[XK(32)] = 0x44; // D
            _table[XK(33)] = 0x46; // F
            _table[XK(34)] = 0x47; // G
            _table[XK(35)] = 0x48; // H
            _table[XK(36)] = 0x4A; // J
            _table[XK(37)] = 0x4B; // K
            _table[XK(38)] = 0x4C; // L
            _table[XK(44)] = 0x5A; // Z
            _table[XK(45)] = 0x58; // X
            _table[XK(46)] = 0x43; // C
            _table[XK(47)] = 0x56; // V
            _table[XK(48)] = 0x42; // B
            _table[XK(49)] = 0x4E; // N
            _table[XK(50)] = 0x4D; // M

            // ── Numbers (VK_0 … VK_9 = 0x30 … 0x39) ────────────────────
            _table[XK(2)]  = 0x31; // 1
            _table[XK(3)]  = 0x32; // 2
            _table[XK(4)]  = 0x33; // 3
            _table[XK(5)]  = 0x34; // 4
            _table[XK(6)]  = 0x35; // 5
            _table[XK(7)]  = 0x36; // 6
            _table[XK(8)]  = 0x37; // 7
            _table[XK(9)]  = 0x38; // 8
            _table[XK(10)] = 0x39; // 9
            _table[XK(11)] = 0x30; // 0

            // ── Punctuation and symbols ─────────────────────────────────
            _table[XK(12)] = 0xBD; // -_  → VK_OEM_MINUS
            _table[XK(13)] = 0xBB; // =+  → VK_OEM_PLUS
            _table[XK(26)] = 0xDB; // [{  → VK_OEM_4
            _table[XK(27)] = 0xDD; // ]}  → VK_OEM_6
            _table[XK(39)] = 0xBA; // ;:  → VK_OEM_1
            _table[XK(40)] = 0xDE; // '"  → VK_OEM_7
            _table[XK(41)] = 0xC0; // `~  → VK_OEM_3
            _table[XK(43)] = 0xDC; // \|  → VK_OEM_5
            _table[XK(51)] = 0xBC; // ,<  → VK_OEM_COMMA
            _table[XK(52)] = 0xBE; // .>  → VK_OEM_PERIOD
            _table[XK(53)] = 0xBF; // /?  → VK_OEM_2
            _table[XK(86)] = 0xDC; // 102nd → VK_OEM_5 (ISO extra key)

            // ── Navigation / editing ────────────────────────────────────
            _table[XK(102)] = 0x24; // Home      → VK_HOME
            _table[XK(103)] = 0x26; // Up        → VK_UP
            _table[XK(104)] = 0x21; // PageUp    → VK_PRIOR
            _table[XK(105)] = 0x25; // Left      → VK_LEFT
            _table[XK(106)] = 0x27; // Right     → VK_RIGHT
            _table[XK(107)] = 0x23; // End       → VK_END
            _table[XK(108)] = 0x28; // Down      → VK_DOWN
            _table[XK(109)] = 0x22; // PageDown  → VK_NEXT
            _table[XK(110)] = 0x2D; // Insert    → VK_INSERT
            _table[XK(111)] = 0x2E; // Delete    → VK_DELETE
            _table[XK(119)] = 0x13; // Pause     → VK_PAUSE

            // ── Function keys (VK_F1 … VK_F24 = 0x70 … 0x87) ───────────
            _table[XK(59)]  = 0x70; // F1
            _table[XK(60)]  = 0x71; // F2
            _table[XK(61)]  = 0x72; // F3
            _table[XK(62)]  = 0x73; // F4
            _table[XK(63)]  = 0x74; // F5
            _table[XK(64)]  = 0x75; // F6
            _table[XK(65)]  = 0x76; // F7
            _table[XK(66)]  = 0x77; // F8
            _table[XK(67)]  = 0x78; // F9
            _table[XK(68)]  = 0x79; // F10
            _table[XK(87)]  = 0x7A; // F11
            _table[XK(88)]  = 0x7B; // F12
            _table[XK(183)] = 0x7C; // F13
            _table[XK(184)] = 0x7D; // F14
            _table[XK(185)] = 0x7E; // F15
            _table[XK(186)] = 0x7F; // F16
            _table[XK(187)] = 0x80; // F17
            _table[XK(188)] = 0x81; // F18
            _table[XK(189)] = 0x82; // F19
            _table[XK(190)] = 0x83; // F20
            _table[XK(191)] = 0x84; // F21
            _table[XK(192)] = 0x85; // F22
            _table[XK(193)] = 0x86; // F23
            _table[XK(194)] = 0x87; // F24

            // ── Numpad (VK_NUMPAD0 … VK_DIVIDE = 0x60 … 0x6F) ─────────
            _table[XK(82)] = 0x60; // KP0
            _table[XK(79)] = 0x61; // KP1
            _table[XK(80)] = 0x62; // KP2
            _table[XK(81)] = 0x63; // KP3
            _table[XK(75)] = 0x64; // KP4
            _table[XK(76)] = 0x65; // KP5
            _table[XK(77)] = 0x66; // KP6
            _table[XK(71)] = 0x67; // KP7
            _table[XK(72)] = 0x68; // KP8
            _table[XK(73)] = 0x69; // KP9
            _table[XK(55)] = 0x6A; // KP*   → VK_MULTIPLY
            _table[XK(78)] = 0x6B; // KP+   → VK_ADD
            _table[XK(74)] = 0x6D; // KP-   → VK_SUBTRACT
            _table[XK(83)] = 0x6E; // KP.   → VK_DECIMAL
            _table[XK(98)] = 0x6F; // KP/   → VK_DIVIDE

            // ── Modifiers ───────────────────────────────────────────────
            _table[XK(29)]  = 0xA2; // Left Ctrl    → VK_LCONTROL
            _table[XK(97)]  = 0xA3; // Right Ctrl   → VK_RCONTROL
            _table[XK(42)]  = 0xA0; // Left Shift   → VK_LSHIFT
            _table[XK(54)]  = 0xA1; // Right Shift  → VK_RSHIFT
            _table[XK(56)]  = 0xA4; // Left Alt     → VK_LMENU
            _table[XK(100)] = 0xA5; // Right Alt    → VK_RMENU
            _table[XK(125)] = 0x5B; // Left Super   → VK_LWIN
            _table[XK(126)] = 0x5C; // Right Super  → VK_RWIN

            // ── Special keys ────────────────────────────────────────────
            _table[XK(1)]   = 0x1B; // Escape      → VK_ESCAPE
            _table[XK(14)]  = 0x08; // Backspace   → VK_BACK
            _table[XK(15)]  = 0x09; // Tab         → VK_TAB
            _table[XK(28)]  = 0x0D; // Enter       → VK_RETURN
            _table[XK(57)]  = 0x20; // Space       → VK_SPACE
            _table[XK(58)]  = 0x14; // CapsLock    → VK_CAPITAL
            _table[XK(69)]  = 0x90; // NumLock     → VK_NUMLOCK
            _table[XK(70)]  = 0x91; // ScrollLock  → VK_SCROLL
            _table[XK(99)]  = 0x2C; // PrintScreen → VK_SNAPSHOT
            _table[XK(139)] = 0x5D; // Menu        → VK_APPS  (0x5D)
            // Note: VK_APPS (0x5D) is not in the current _vkToLabel mapping,
            // but it's valid for any future additions.
        }
    }
}
