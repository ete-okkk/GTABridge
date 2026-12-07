using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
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

        public CVector GetPedPosition(int i)
        {
            if (i < 0)
                throw new ArgumentOutOfRangeException(nameof(i));
            int address = PedPositionPtr.ToInt32() + i * 0xC;
            if (!Memory.IsReadable(address, 0xC))
                throw new ArgumentOutOfRangeException(nameof(i), "m_pvecPedPosition is not readable at that index.");
            return Memory.ReadVector(address);
        }

        public AnimBlendFrameData GetFrame(int i)
        {
            if (i < 0 || i >= NumFrames)
                throw new ArgumentOutOfRangeException(nameof(i), "The index must be within 0..m_nNumFrames-1.");
            int address = FramesPtr.ToInt32() + i * (int)AnimBlendFrameData._Size;
            if (!Memory.IsReadable(address, (int)AnimBlendFrameData._Size))
                throw new ArgumentOutOfRangeException(nameof(i), "m_pFrames is not readable at that index.");
            return Memory.ReadStruct<AnimBlendFrameData>(address);
        }
    }
}
