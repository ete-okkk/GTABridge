using System;
using System.Runtime.InteropServices;

namespace GTASDK.ViceCity
{
    /// <summary>
    /// CAnimBlendClumpData wrapper (Vice City 1.0 EN). Size: <b>0x14</b>. Data-only.
    /// Layout verificado contra plugin-sdk (CAnimBlendClumpData.h).
    /// (<c>RwLinkList</c> = 8 bytes: next/prev.)
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CAnimBlendClumpData
    {
        public const uint _Size = 0x14;

        public IntPtr AssociationsNext; // 0x0
        public IntPtr AssociationsPrev; // 0x4
        public int NumFrames;           // 0x8
        public IntPtr PedPositionPtr;   // 0xC (CVector*)
        public IntPtr FramesPtr;        // 0x10 (AnimBlendFrameData*)

        public CVector GetPedPosition(int i) => Memory.ReadVector(PedPositionPtr.ToInt32() + i * 0xC);
        public AnimBlendFrameData GetFrame(int i)
            => Memory.ReadStruct<AnimBlendFrameData>(FramesPtr.ToInt32() + i * (int)AnimBlendFrameData._Size);
    }
}
