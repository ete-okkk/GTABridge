using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CSphere wrapper (Vice City 1.0 EN). Size: 0x10.
    /// Offsets verificados contra plugin-sdk (CSphere.h) y el desensamblado.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CSphere
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x10;

        public CVector m_vecCenter; // 0x0
        public float m_fRadius;     // 0xC
    }
}
