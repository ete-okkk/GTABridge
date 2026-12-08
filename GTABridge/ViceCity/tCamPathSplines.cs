using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>tCamPathSplines wrapper (Vice City 1.0 EN). Size: 0x4 . Pointer to the camera spline data array (800 floats). Layout verified against plugin-sdk (tCamPathSplines.h).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct tCamPathSplines
    {
        public const int _Size = 0x4;
        public IntPtr PathData; // 0x0
    }
}
