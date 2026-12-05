using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// tFlyingHandlingData wrapper (Vice City 1.0 EN). Size: <b>0x4C</b>. Data-only.
    /// Layout verificado contra plugin-sdk (tFlyingHandlingData.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct tFlyingHandlingData
    {
        public const uint _Size = 0x4C;

        public int VehicleId;       // 0x0
        public float Thrust;        // 0x4
        public float ThrustFallOff; // 0x8
        public float Yaw;           // 0xC
        public float YawStab;       // 0x10
        public float SideSlip;      // 0x14
        public float Roll;          // 0x18
        public float RollStab;      // 0x1C
        public float Pitch;         // 0x20
        public float PitchStab;     // 0x24
        public float FormLift;      // 0x28
        public float AttackLift;    // 0x2C
        public float MoveRes;       // 0x30
        public CVector TurnRes;     // 0x34
        public CVector SpeedRes;    // 0x40
    }
}
