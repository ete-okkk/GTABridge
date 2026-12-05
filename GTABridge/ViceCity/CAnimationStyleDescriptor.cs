using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CAnimationStyleDescriptor wrapper (Vice City 1.0 EN). Size: <b>0x18</b>. Data-only.
    /// Layout verificado contra plugin-sdk (CAnimationStyleDescriptor.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CAnimationStyleDescriptor
    {
        public const uint _Size = 0x18;

        public IntPtr GroupName;   // 0x0 (char*)
        public IntPtr BlockName;   // 0x4 (char*)
        public int ModelIndex;     // 0x8
        public int AnimsCount;     // 0xC
        public IntPtr AnimNames;   // 0x10 (char**)
        public IntPtr AnimDesc;    // 0x14 (struct { int animId; int flags; }*)

        public string GroupNameString => Memory.ReadString(GroupName.ToInt32(), 32);
        public string BlockNameString => Memory.ReadString(BlockName.ToInt32(), 32);
    }
}
