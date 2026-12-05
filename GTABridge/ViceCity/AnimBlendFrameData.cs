using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// AnimBlendFrameData wrapper (Vice City 1.0 EN). Size: <b>0x18</b>. Data-only.
    /// Layout verificado contra plugin-sdk (AnimBlendFrameData.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AnimBlendFrameData
    {
        public const uint _Size = 0x18;

        public uint Flags;      // 0x0
        public CVector Offset;  // 0x4
        public IntPtr Frame;    // 0x10 (RwFrame*)
        public uint NodeId;     // 0x14
    }
}
