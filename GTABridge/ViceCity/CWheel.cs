using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CWheel wrapper (Vice City 1.0 EN). Size: 0x28.
    /// Offsets verificados contra plugin-sdk (CWheel.h). Sin métodos nativos.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CWheel
    {
        public const uint _Size = 0x28;

        public CVector vecWheelPos;     // 0x0
        private int _pad000C;           // 0xC
        public CVector vecWheelAngle;   // 0x10
        private int _pad001C0;          // 0x1C
        private int _pad001C1;          // 0x20
        private int _pad001C2;          // 0x24
    }
}
