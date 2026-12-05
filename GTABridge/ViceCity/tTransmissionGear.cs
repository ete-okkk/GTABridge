using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// tTransmissionGear wrapper (Vice City 1.0 EN). Size: <b>0xC</b>.
    /// Layout verificado contra plugin-sdk (tTransmissionGear.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct tTransmissionGear
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0xC;

        public float m_fMaxVelocity;        // 0x0
        public float m_fChangeUpVelocity;   // 0x4
        public float m_fChangeDownVelocity; // 0x8
    }
}
