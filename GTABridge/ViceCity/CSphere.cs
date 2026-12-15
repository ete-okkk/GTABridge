using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CSphere wrapper (Vice City 1.0 EN). Size: 0x10.
    /// Offsets verified against plugin-sdk (CSphere.h) and the disassembly.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CSphere
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x10;

        public CVector m_vecCenter; // 0x0
        public float m_fRadius;     // 0xC

        /// <summary>
        /// <c>CSphere::Set(float, CVector const&amp;)</c> (0x4173D0): note the native order
        /// (radius first, center second). Managed equivalent, safe outside the game.
        /// </summary>
        public void Set(float radius, CVector center)
        {
            m_fRadius = radius;
            m_vecCenter = center;
        }
    }
}
