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
    }
}
