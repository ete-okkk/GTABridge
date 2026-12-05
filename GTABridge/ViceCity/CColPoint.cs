using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CColPoint wrapper (Vice City 1.0 EN). Size: 0x28.
    /// Offsets verificados contra plugin-sdk (CColPoint.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CColPoint
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x28;

        public CVector m_vecPoint;   // 0x0
        public float field_C;        // 0xC
        public CVector m_vNormal;    // 0x10
        public float field_1C;       // 0x1C
        public byte m_nSurfaceTypeA; // 0x20
        public byte m_nPieceTypeA;   // 0x21
        public byte m_nSurfaceTypeB; // 0x22
        public byte m_nPieceTypeB;   // 0x23
        public int field_24;         // 0x24
    }
}
