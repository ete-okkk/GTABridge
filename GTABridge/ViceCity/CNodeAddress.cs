using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CNodeAddress wrapper (Vice City 1.0 EN). Size: 0x4.
    /// Offsets verificados contra plugin-sdk (CPathFind.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CNodeAddress
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x4;

        public short m_wAreaId; // 0x0
        public short m_wNodeId; // 0x2

        public CNodeAddress(short areaId, short nodeId)
        {
            m_wAreaId = areaId;
            m_wNodeId = nodeId;
        }
    }

    /// <summary>
    /// CCarPathLinkAddress wrapper (Vice City 1.0 EN). Size: 0x2.
    /// Bitfield empaquetado: bits 0..9 = car-path-link id, bits 10..15 = area id.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CCarPathLinkAddress
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x2;

        /// <summary>Valor crudo de 16 bits.</summary>
        public ushort Raw;

        /// <summary>m_wCarPathLinkId : 10 (bits 0..9).</summary>
        public int CarPathLinkId
        {
            get => Raw & 0x3FF;
            set => Raw = (ushort)((Raw & ~0x3FF) | (value & 0x3FF));
        }

        /// <summary>m_wAreaId : 6 (bits 10..15).</summary>
        public int AreaId
        {
            get => (Raw >> 10) & 0x3F;
            set => Raw = (ushort)((Raw & 0x3FF) | ((value & 0x3F) << 10));
        }
    }
}
