using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// tCamPathSplines wrapper (Vice City 1.0 EN). Size: <b>0x4</b>.
    /// Puntero al array de datos de la spline de cámara (800 floats). Layout verificado contra plugin-sdk (tCamPathSplines.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct tCamPathSplines
    {
        public const int _Size = 0x4;
        public IntPtr PathData; // 0x0
    }
}
