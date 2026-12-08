using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CKeyEntry (Vice City 1.0 EN). Size: 0xC.
    /// <c>value @0x0</c> (wchar_t*), <c>key[8] @0x4</c>.
    /// </summary>
    public class CKeyEntry
    {
        public const uint _Size = 0xC;

        public int BaseAddress;

        public CKeyEntry(IntPtr address) => BaseAddress = address.ToInt32();
        public CKeyEntry(int address) => BaseAddress = address;

        /// <summary>Pointer (wchar_t*) to the GXT text.</summary>
        public IntPtr Value
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x0);
        }

        /// <summary>Resolved text (UTF-16), or null.</summary>
        public string Text => Memory.ReadUnicodeString(Value);

        /// <summary>8-byte key (ASCII).</summary>
        public string Key => Memory.ReadString(BaseAddress + 0x4, 8);
    }

    /// <summary>
    /// CKeyArray (Vice City 1.0 EN). Size: 0x8.
    /// <c>entries @0x0</c> (CKeyEntry*), <c>numEntries @0x4</c>.
    /// </summary>
    public class CKeyArray
    {
        public const uint _Size = 0x8;

        public int BaseAddress;

        public CKeyArray(IntPtr address) => BaseAddress = address.ToInt32();
        public CKeyArray(int address) => BaseAddress = address;

        public IntPtr Entries
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x0);
        }

        public int Count
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + 0x4);
        }

        public CKeyEntry this[int index]
        {
            get
            {
                IntPtr p = Entries;
                if (p == IntPtr.Zero)
                    return null;
                return new CKeyEntry(p.ToInt32() + index * (int)CKeyEntry._Size);
            }
        }
    }

    /// <summary>
    /// CData (Vice City 1.0 EN). Size: 0x8.
    /// <c>chars @0x0</c> (wchar_t*), <c>numChars @0x4</c>.
    /// </summary>
    public class CData
    {
        public const uint _Size = 0x8;

        public int BaseAddress;

        public CData(IntPtr address) => BaseAddress = address.ToInt32();
        public CData(int address) => BaseAddress = address;

        public IntPtr Chars
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x0);
        }

        public int NumChars
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + 0x4);
        }
    }

    /// <summary>
    /// CText wrapper (Vice City 1.0 EN). Size: <b>0x468</b>. Global instance
    /// <c>TheText</c> @ <b>0x94B220</b>.
    /// <para>Offsets verified against plugin-sdk (CText.h); <c>CText::Get</c> @ 0x584F30
    /// confirmed in the disassembly as the <c>call</c> target (it is the helper used by
    /// the string/PRINT opcodes and <c>CMessages</c>).</para>
    /// </summary>
    public class CText
    {
        public const uint _Size = 0x468;
        public const int TheTextAddress = 0x94B220;

        private static readonly CText _theText = new CText(TheTextAddress);

        public int BaseAddress;

        public CText(IntPtr address) => BaseAddress = address.ToInt32();
        public CText(int address) => BaseAddress = address;

        /// <summary>Global instance <c>TheText</c> @ 0x94B220.</summary>
        public static CText TheText => _theText;

        public CKeyArray KeyArray => new CKeyArray(BaseAddress + 0x0);
        public CData Data => new CData(BaseAddress + 0x8);
        public CKeyArray MissionKeyArray => new CKeyArray(BaseAddress + 0x10);
        public CData MissionData => new CData(BaseAddress + 0x18);

        public byte Encoding => Memory.ReadByte(BaseAddress + 0x20);
        public bool HasMissionTextOffsets => Memory.Read1bBool(BaseAddress + 0x21);
        public bool IsMissionTextLoaded => Memory.Read1bBool(BaseAddress + 0x22);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _GetFn(IntPtr _this, [MarshalAs(UnmanagedType.LPStr)] string key);

        /// <summary>
        /// CText::Get(char const* key) — 0x584F30 (thiscall). Returns the GXT text
        /// (UTF-16) associated with <paramref name="key"/>, or null if it does not exist.
        /// </summary>
        public string Get(string key)
        {
            IntPtr p = Memory.CallFunction<_GetFn>(0x584F30)((IntPtr)BaseAddress, key);
            return Memory.ReadUnicodeString(p);
        }

        /// <summary>Searches for a key in the main array (linear). Returns null if it is not there.</summary>
        public CKeyEntry FindKey(string key)
        {
            CKeyArray ka = KeyArray;
            int n = ka.Count;
            for (int i = 0; i < n; i++)
            {
                CKeyEntry e = ka[i];
                if (e != null && e.Key == key)
                    return e;
            }
            return null;
        }
    }
}
