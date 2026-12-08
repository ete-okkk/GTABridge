using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CPhone wrapper (Vice City 1.0 EN). Size: 0x34 . Public phone with messages. Addresses verified against plugin-sdk (CPhone.h/.cpp).</summary>
    public class CPhone
    {
        public const int _Size = 0x34;

        public int BaseAddress;
        public CPhone(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CPhone(int a) { BaseAddress = a; }

        public CVector Pos { get => Memory.ReadVector(BaseAddress + 0x0); set => Memory.WriteVector(BaseAddress + 0x0, value); }

        /// <summary>m_pMessages[i] (0xC, 6 wchar_t* pointers) — returns the message text.</summary>
        public string GetMessage(int i) { int p = Memory.ReadInt32(BaseAddress + 0xC + i * 4); return p != 0 ? Memory.ReadUnicodeString((IntPtr)p) : null; }
        public IntPtr GetMessagePtr(int i) => (IntPtr)Memory.ReadInt32(BaseAddress + 0xC + i * 4);
        public void SetMessagePtr(int i, IntPtr p) => Memory.WriteInt32(BaseAddress + 0xC + i * 4, p.ToInt32());

        public int StartTimer { get => Memory.ReadInt32(BaseAddress + 0x24); set => Memory.WriteInt32(BaseAddress + 0x24, value); }

        /// <summary>m_pEntity (CBuilding*) @0x28.</summary>
        public CBuilding Entity
        {
            get { int p = Memory.ReadInt32(BaseAddress + 0x28); return p != 0 ? new CBuilding(p) : null; }
            set => Memory.WriteInt32(BaseAddress + 0x28, value != null ? value.BaseAddress : 0);
        }

        public int State { get => Memory.ReadInt32(BaseAddress + 0x2C); set => Memory.WriteInt32(BaseAddress + 0x2C, value); }

        /// <summary>
        /// m_bVisibleToCam @0x30. The game only processes the cabin (shake and ring) when this
        /// byte is 1; it is set to 1 when approaching to less than 60 m and to 0 when going past 100 m.
        /// <para>
        /// The plugin-sdk header calls it <c>m_bPlayerIsClose</c>, but the VC reverse code
        /// (<c>CPhoneInfo::Update</c>) uses it as <c>m_visibleToCam</c> and there is no
        /// <c>m_bPlayerIsClose</c> in the binary.
        /// </para>
        /// </summary>
        public bool VisibleToCam { get => Memory.Read1bBool(BaseAddress + 0x30); set => Memory.Write1bBool(BaseAddress + 0x30, value); }

        /// <summary>Historical name of VisibleToCam (the plugin-sdk header calls it PlayerIsClose).</summary>
        [Obsolete("Byte 0x30 is m_bVisibleToCam; use VisibleToCam.")]
        public bool PlayerIsClose { get => VisibleToCam; set => VisibleToCam = value; }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CtorFn(IntPtr _this);

        /// <summary>CPhone::CPhone — 0x43CD40 (thiscall).</summary>
        public static void Construct(IntPtr address) => Memory.CallFunction<_CtorFn>(0x43CD40)(address);
    }
}
