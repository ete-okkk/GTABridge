using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPhone wrapper (Vice City 1.0 EN). Size: <b>0x34</b>.
    /// Teléfono público con mensajes. Direcciones verificadas contra plugin-sdk (CPhone.h/.cpp).
    /// </summary>
    public class CPhone
    {
        public const int _Size = 0x34;

        public int BaseAddress;
        public CPhone(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CPhone(int a) { BaseAddress = a; }

        public CVector Pos { get => Memory.ReadVector(BaseAddress + 0x0); set => Memory.WriteVector(BaseAddress + 0x0, value); }

        /// <summary>m_pMessages[i] (0xC, 6 punteros wchar_t*) — devuelve el texto del mensaje.</summary>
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
        /// m_bVisibleToCam @0x30. El juego solo procesa la cabina (sacudida y timbre) cuando este
        /// byte está a 1; se pone a 1 al acercarse a menos de 60 m y a 0 al pasar de 100 m.
        /// <para>
        /// El header de plugin-sdk lo llama <c>m_bPlayerIsClose</c>, pero el código reverso de VC
        /// (<c>CPhoneInfo::Update</c>) lo usa como <c>m_visibleToCam</c> y no existe ningún
        /// <c>m_bPlayerIsClose</c> en el binario.
        /// </para>
        /// </summary>
        public bool VisibleToCam { get => Memory.Read1bBool(BaseAddress + 0x30); set => Memory.Write1bBool(BaseAddress + 0x30, value); }

        /// <summary>Nombre histórico de VisibleToCam (el header de plugin-sdk lo llama PlayerIsClose).</summary>
        [Obsolete("El byte 0x30 es m_bVisibleToCam; usa VisibleToCam.")]
        public bool PlayerIsClose { get => VisibleToCam; set => VisibleToCam = value; }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CtorFn(IntPtr _this);

        /// <summary>CPhone::CPhone — 0x43CD40 (thiscall).</summary>
        public static void Construct(IntPtr address) => Memory.CallFunction<_CtorFn>(0x43CD40)(address);
    }
}
