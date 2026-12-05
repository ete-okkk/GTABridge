using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CBox wrapper (Vice City 1.0 EN). Size: 0x18.
    /// Offsets verificados contra plugin-sdk (CBox.h) y el desensamblado.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CBox
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x18;

        public CVector m_vecMin; // 0x0
        public CVector m_vecMax; // 0xC
    }
}
