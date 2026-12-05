using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// RwObjectNameIdAssocation wrapper (Vice City 1.0 EN). Size: <b>0xC</b>.
    /// Asociación nombre de frame ↔ id de jerarquía. Layout verificado contra plugin-sdk (RwObjectNameIdAssocation.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RwObjectNameIdAssocation
    {
        public const int _Size = 0xC;
        public IntPtr Name;         // 0x0 (char*)
        public uint HierarchyId;    // 0x4
        public uint Flags;          // 0x8
    }
}
