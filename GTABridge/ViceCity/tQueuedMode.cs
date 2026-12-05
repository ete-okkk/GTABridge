using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// tQueuedMode wrapper (Vice City 1.0 EN). Size: <b>0xC</b>.
    /// Modo de cámara en cola. Layout verificado contra plugin-sdk (tQueuedMode.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct tQueuedMode
    {
        public const int _Size = 0xC;
        public short Mode;      // 0x0
        private short _pad2;    // 0x2
        public float Duration;  // 0x4
        public short MinZoom;   // 0x8
        public short MaxZoom;   // 0xA
    }
}
