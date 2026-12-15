using System;
using System.Windows.Forms;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Raw keyboard snapshot kept by the game (plugin-sdk: CKeyboardState), 0x270 bytes:
    /// <list type="bullet">
    /// <item><c>FKeys[12]</c> at 0x0 — F1..F12;</item>
    /// <item><c>standardKeys[256]</c> at 0x18 — indexed by Windows virtual-key code;</item>
    /// <item>44 named keys (<c>esc</c>..<c>apps</c>) at 0x218 — one short each.</item>
    /// </list>
    /// The window procedure of the game routes each key to one of those three areas, so
    /// <see cref="IsKeyDown(int)"/> consults all of them: the same physical key can be kept in
    /// its virtual-key slot, in its F slot or in its named slot depending on how the game
    /// classifies it, and every one of those places must be checked to answer reliably.
    ///
    /// Three snapshots exist per process (see <see cref="CPad"/>): <c>TempKeyState</c> (filled by
    /// the window procedure), <c>NewKeyState</c> (copied from it by <c>CPad::UpdatePads</c> once
    /// per frame) and <c>OldKeyState</c> (the previous frame's <c>NewKeyState</c>).
    /// </summary>
    public class CKeyboardState
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x270U;

        private const int FKeysOffset = 0x0;
        private const int StandardKeysOffset = 0x18;
        private const int NamedKeysOffset = 0x218;
        private const int FKeyCount = 12;
        private const int NamedKeyCount = 44;

        /// <summary>
        /// For each virtual-key code, the indexes of the named-key slots it can appear in
        /// (null when the key has no named slot). Modifiers map to several slots because the
        /// game keeps both the generic and the side-specific field (<c>shift</c> + <c>lshift</c>…),
        /// and Enter maps to both <c>enter</c> and <c>extenter</c>.
        /// </summary>
        private static readonly int[][] NamedKeySlots = BuildNamedKeySlots();

        public int BaseAddress;

        public CKeyboardState(IntPtr address)
        {
            BaseAddress = address.ToInt32();
        }

        /// <summary>
        /// <c>CKeyboardState::Clear</c> (0x4AE1C0): zeroes the whole 0x270-byte snapshot. The
        /// native routine is a plain memset, so the managed version is identical and safe
        /// outside the game.
        /// </summary>
        public void Clear()
        {
            if (BaseAddress == 0 || !Memory.IsReadable(BaseAddress, (int)_Size))
                return;
            Memory.ZeroMemory((IntPtr)BaseAddress, _Size);
        }

        /// <summary>Raw value of an F-key slot: 0 = up, non-zero = down (F1 is index 0).</summary>
        public short GetFKey(int fIndex)
        {
            if (fIndex < 0 || fIndex >= FKeyCount)
                return 0;
            return Memory.ReadInt16(BaseAddress + FKeysOffset + fIndex * 2);
        }

        /// <summary>Raw value of the virtual-key slot (0..255), 0 when the key is up.</summary>
        public short GetVirtualKey(int virtualKey)
        {
            if (virtualKey < 0 || virtualKey > 255)
                return 0;
            return Memory.ReadInt16(BaseAddress + StandardKeysOffset + virtualKey * 2);
        }

        /// <summary>Raw value of a named-key slot (index of <c>esc</c> = 0 ... <c>apps</c> = 43).</summary>
        public short GetNamedKey(int index)
        {
            if (index < 0 || index >= NamedKeyCount)
                return 0;
            return Memory.ReadInt16(BaseAddress + NamedKeysOffset + index * 2);
        }

        /// <summary>True while the key is down according to this snapshot.</summary>
        public bool IsKeyDown(Keys key)
        {
            return IsKeyDown((int)key);
        }

        /// <summary>
        /// True while the key is down according to this snapshot: its virtual-key slot, and for
        /// the keys the game keeps elsewhere, its F-key or named-key slot as well.
        /// </summary>
        public bool IsKeyDown(int virtualKey)
        {
            if (virtualKey <= 0 || virtualKey > 255)
                return false;

            if (GetVirtualKey(virtualKey) != 0)
                return true;

            // F1..F12 (VK_F1 = 0x70 ... VK_F12 = 0x7B) also live in FKeys[].
            if (virtualKey >= 0x70 && virtualKey <= 0x7B && GetFKey(virtualKey - 0x70) != 0)
                return true;

            int[] slots = NamedKeySlots[virtualKey];
            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (GetNamedKey(slots[i]) != 0)
                        return true;
                }
            }
            return false;
        }

        /// <summary>True when at least one key of this snapshot is down.</summary>
        public bool HasAnyKeyDown()
        {
            for (int i = 0; i < FKeyCount; i++)
            {
                if (GetFKey(i) != 0)
                    return true;
            }
            for (int i = 0; i < 256; i++)
            {
                if (GetVirtualKey(i) != 0)
                    return true;
            }
            for (int i = 0; i < NamedKeyCount; i++)
            {
                if (GetNamedKey(i) != 0)
                    return true;
            }
            return false;
        }

        private static int[][] BuildNamedKeySlots()
        {
            var slots = new int[256][];
            slots[0x1B] = new[] { 0 };          // VK_ESCAPE      -> esc
            slots[0x2D] = new[] { 1 };          // VK_INSERT      -> insert
            slots[0x2E] = new[] { 2 };          // VK_DELETE      -> del
            slots[0x24] = new[] { 3 };          // VK_HOME        -> home
            slots[0x23] = new[] { 4 };          // VK_END         -> end
            slots[0x21] = new[] { 5 };          // VK_PRIOR       -> pgup
            slots[0x22] = new[] { 6 };          // VK_NEXT        -> pgdn
            slots[0x26] = new[] { 7 };          // VK_UP          -> up
            slots[0x28] = new[] { 8 };          // VK_DOWN        -> down
            slots[0x25] = new[] { 9 };          // VK_LEFT        -> left
            slots[0x27] = new[] { 10 };         // VK_RIGHT       -> right
            slots[0x91] = new[] { 11 };         // VK_SCROLL      -> scroll
            slots[0x13] = new[] { 12 };         // VK_PAUSE       -> pause
            slots[0x90] = new[] { 13 };         // VK_NUMLOCK     -> numlock
            slots[0x6F] = new[] { 14 };         // VK_DIVIDE      -> div
            slots[0x6A] = new[] { 15 };         // VK_MULTIPLY    -> mul
            slots[0x6D] = new[] { 16 };         // VK_SUBTRACT    -> sub
            slots[0x6B] = new[] { 17 };         // VK_ADD         -> add
            slots[0x0D] = new[] { 18, 33 };     // VK_RETURN      -> enter + extenter
            slots[0x6C] = new[] { 18, 33 };     // VK_SEPARATOR   -> enter + extenter (numpad)
            slots[0x6E] = new[] { 19 };         // VK_DECIMAL     -> decimal
            slots[0x61] = new[] { 20 };         // VK_NUMPAD1     -> num1
            slots[0x62] = new[] { 21 };         // VK_NUMPAD2     -> num2
            slots[0x63] = new[] { 22 };         // VK_NUMPAD3     -> num3
            slots[0x64] = new[] { 23 };         // VK_NUMPAD4     -> num4
            slots[0x65] = new[] { 24 };         // VK_NUMPAD5     -> num5
            slots[0x66] = new[] { 25 };         // VK_NUMPAD6     -> num6
            slots[0x67] = new[] { 26 };         // VK_NUMPAD7     -> num7
            slots[0x68] = new[] { 27 };         // VK_NUMPAD8     -> num8
            slots[0x69] = new[] { 28 };         // VK_NUMPAD9     -> num9
            slots[0x60] = new[] { 29 };         // VK_NUMPAD0     -> num0
            slots[0x08] = new[] { 30 };         // VK_BACK        -> back
            slots[0x09] = new[] { 31 };         // VK_TAB         -> tab
            slots[0x14] = new[] { 32 };         // VK_CAPITAL     -> capslock
            slots[0x10] = new[] { 34, 35, 36 }; // VK_SHIFT       -> lshift + rshift + shift
            slots[0xA0] = new[] { 34, 36 };     // VK_LSHIFT      -> lshift + shift
            slots[0xA1] = new[] { 35, 36 };     // VK_RSHIFT      -> rshift + shift
            slots[0x11] = new[] { 37, 38 };     // VK_CONTROL     -> lctrl + rctrl
            slots[0xA2] = new[] { 37 };         // VK_LCONTROL    -> lctrl
            slots[0xA3] = new[] { 38 };         // VK_RCONTROL    -> rctrl
            slots[0x12] = new[] { 39, 40 };     // VK_MENU        -> lmenu + rmenu
            slots[0xA4] = new[] { 39 };         // VK_LMENU       -> lmenu
            slots[0xA5] = new[] { 40 };         // VK_RMENU       -> rmenu
            slots[0x5B] = new[] { 41 };         // VK_LWIN        -> lwin
            slots[0x5C] = new[] { 42 };         // VK_RWIN        -> rwin
            slots[0x5D] = new[] { 43 };         // VK_APPS        -> apps
            return slots;
        }
    }
}
