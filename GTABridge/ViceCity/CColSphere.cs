using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CColSphere wrapper (Vice City 1.0 EN). Size: <b>0x14</b>.
    /// <para>
    /// <b>OJO</b>: el header de plugin-sdk VC declara <c>VALIDATE_SIZE(CColSphere, 0x10)</c> y
    /// <c>CColSphere : CSphere</c> sin campos, pero eso es <b>incorrecto</b>. El desensamblado de
    /// <c>CColSphere::Set</c> (0x4173A0) escribe <c>material</c> en <c>[this+0x10]</c> y
    /// <c>flags</c> en <c>[this+0x11]</c>, y el código que copia arrays de CColSphere usa
    /// <c>stride 0x14</c> (ver 0x48A45A). Los campos van aquí tal cual.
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
