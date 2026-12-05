using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CMouseControllerState wrapper (Vice City 1.0 EN). Size: <b>0x10</b>.
    /// Estado de botones + posición del ratón. Layout verificado contra plugin-sdk (CMouseControllerState.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CMouseControllerState
    {
        public const int _Size = 0x10;

        public byte Lmb;        // 0x0
        public byte Rmb;        // 0x1
        public byte Mmb;        // 0x2
        public byte WheelUp;    // 0x3
        public byte WheelDown;  // 0x4
        public byte Bmx1;       // 0x5
        public byte Bmx2;       // 0x6
        private byte _pad7;     // 0x7
        public float X;         // 0x8
        public float Y;         // 0xC
    }
}
