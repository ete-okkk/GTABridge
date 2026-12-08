using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CAnimBlendAssocGroup wrapper (Vice City 1.0 EN). Size: 0x14 . Data-only. Layout verified against plugin-sdk (CAnimBlendAssocGroup.h).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CAnimBlendAssocGroup
    {
        public const uint _Size = 0x14;

        public IntPtr AnimBlock;      // 0x0 (CAnimBlock*)
        public IntPtr Associations;   // 0x4 (CAnimBlendStaticAssociation*)
        public uint NumAnimations;    // 0x8
        public int IdOffset;          // 0xC
        public int GroupId;           // 0x10

        /// <summary>Animation block pointed to (CAnimBlock, 0x20). Null when there is no block.</summary>
        public CAnimBlock AnimBlockValue => AnimBlock == IntPtr.Zero ? null : new CAnimBlock(AnimBlock);

        /// <summary>Static association by index (stride <see cref="AnimAssociationData._Size"/>).</summary>
        public AnimAssociationData GetAssociation(int i)
            => Memory.ReadStruct<AnimAssociationData>(Associations.ToInt32() + i * (int)AnimAssociationData._Size);
    }
}
