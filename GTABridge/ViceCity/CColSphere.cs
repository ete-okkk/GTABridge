using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CColSphere wrapper (Vice City 1.0 EN). Size: <b>0x14</b>.
    /// <para>
    /// <b>WARNING</b>: the plugin-sdk VC header declares <c>VALIDATE_SIZE(CColSphere, 0x10)</c> and
    /// <c>CColSphere : CSphere</c> with no fields, but that is <b>wrong</b>. The disassembly of
    /// <c>CColSphere::Set</c> (0x4173A0) writes <c>material</c> at <c>[this+0x10]</c> and
    /// <c>flags</c> at <c>[this+0x11]</c>, and the code that copies CColSphere arrays uses
    /// <c>stride 0x14</c> (see 0x48A45A). The fields go here as they are.
    /// </para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CColSphere
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x14;

        public CVector m_vecCenter; // 0x0
        public float m_fRadius;     // 0xC
        public byte m_nMaterial;    // 0x10
        public byte m_nFlags;       // 0x11
    }
}
