using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CDoor wrapper (Vice City 1.0 EN). Size: 0x24.
    /// Offsets verificados contra plugin-sdk (CDoor.h). Sin métodos nativos.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CDoor
    {
        public const uint _Size = 0x24;

        public float fAngleInPosOne;   // 0x0
        public float fAngleInPosTwo;   // 0x4
        public byte nAxisDirection;    // 0x8
        public byte nAxis;             // 0x9
        public byte nState;            // 0xA
        public byte __f000B;           // 0xB
        public float fAngle;           // 0xC
        public float fPrevAngle;       // 0x10
        public float fVelAngle;        // 0x14
        public CVector vecVelocity;    // 0x18
    }
}
