using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPathNode wrapper (Vice City 1.0 EN). Size: 0x14.
    /// Offsets verified against plugin-sdk (CPathNode.h).
    /// The position is compressed to 1/8 of a unit (<see cref="GetPosition"/>).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CPathNode
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x14;

        public short m_wPathData1; // 0x0
        public short m_wPathData2; // 0x2
        public short m_wPosX;      // 0x4
        public short m_wPosY;      // 0x6
        public short m_wPosZ;      // 0x8
        public short field_A;      // 0xA (char[2])
        public short field_C;      // 0xC
        public short field_E0;     // 0xE (char[6] → 3 shorts)
        public short field_E1;     // 0x10
        public short field_E2;     // 0x12

        /// <summary>Position in the world (<c>wPos / 8.0f</c>).</summary>
        public CVector GetPosition()
            => new CVector(m_wPosX / 8.0f, m_wPosY / 8.0f, m_wPosZ / 8.0f);
    }
}
