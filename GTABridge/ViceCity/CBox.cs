using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CBox wrapper (Vice City 1.0 EN). Size: 0x18.
    /// Offsets verified against plugin-sdk (CBox.h) and the disassembly.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CBox
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x18;

        public CVector m_vecMin; // 0x0
        public CVector m_vecMax; // 0xC

        /// <summary>
        /// <c>CBox::Set(CVector const&amp;, CVector const&amp;)</c> (0x410910). Although the
        /// plugin-sdk VC header declares it static, the native routine is thiscall and copies
        /// the two corners into the box; the managed setter is identical and allocation-free.
        /// </summary>
        public void Set(CVector min, CVector max)
        {
            m_vecMin = min;
            m_vecMax = max;
        }
    }
}
