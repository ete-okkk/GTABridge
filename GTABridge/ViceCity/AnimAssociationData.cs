using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// AnimAssociationData wrapper (Vice City 1.0 EN). Size: <b>0x2C</b>. Data-only.
    /// Layout verificado contra plugin-sdk (AnimAssociationData.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct AnimAssociationData
    {
        public const uint _Size = 0x2C;

        public IntPtr LinkNext;         // 0x0 (RwLLLink.next)
        public IntPtr LinkPrev;         // 0x4 (RwLLLink.prev)
        public ushort NumBlendNodes;    // 0x8
        public ushort AnimGroup;        // 0xA
        public IntPtr NodeArray;        // 0xC (CAnimBlendNode*)
        public IntPtr Hierarchy;        // 0x10 (CAnimBlendHierarchy*)
        public float BlendAmount;       // 0x14
        public float BlendDelta;        // 0x18
        public float CurrentTime;       // 0x1C
        public float Speed;             // 0x20
        public float TimeStep;          // 0x24
        public short AnimId;            // 0x28
        public ushort Flags;            // 0x2A
    }
}
