using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CColBox wrapper (Vice City 1.0 EN). Size: <b>0x1C</b>.
    /// <para>
    /// <b>WARNING</b>: the plugin-sdk VC header declares <c>VALIDATE_SIZE(CColBox, 0x18)</c>, but the
    /// disassembly of <c>CColBox::Set</c> (0x4108D0) writes <c>material</c> at <c>[this+0x18]</c>
    /// and <c>flags</c> at <c>[this+0x19]</c>; the code that copies arrays uses <c>stride 0x1C</c>
    /// (see 0x48A510).
    /// </para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CColBox
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x1C;

        public CVector m_vecMin;   // 0x0
        public CVector m_vecMax;   // 0xC
        public byte m_nMaterial;   // 0x18
        public byte m_nFlags;      // 0x19

        /// <summary>
        /// <c>CColBox::Set(CVector const&amp; sup, CVector const&amp; inf, uchar material, uchar flags)</c>
        /// (0x4108D0): copies the first corner to <see cref="m_vecMin"/> and the second to
        /// <see cref="m_vecMax"/> plus the two bytes. Managed equivalent, safe outside the game.
        /// </summary>
        public void Set(CVector min, CVector max, byte material, byte flags)
        {
            m_vecMin = min;
            m_vecMax = max;
            m_nMaterial = material;
            m_nFlags = flags;
        }

        /// <summary><c>CColBox::operator=</c> (0x410890), managed copy.</summary>
        public void CopyFrom(CColBox right)
        {
            m_vecMin = right.m_vecMin;
            m_vecMax = right.m_vecMax;
            m_nMaterial = right.m_nMaterial;
            m_nFlags = right.m_nFlags;
        }
    }
}
