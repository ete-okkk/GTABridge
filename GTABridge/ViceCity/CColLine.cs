using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CColLine wrapper (Vice City 1.0 EN). Size: 0x1C.
    /// Offsets verificados contra plugin-sdk (CColLine.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CColLine
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x1C;

        public CVector m_vStart; // 0x0
        public uint gapC;        // 0xC
        public CVector m_vEnd;   // 0x10
    }
}
