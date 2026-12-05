using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// tBikeHandlingData wrapper (Vice City 1.0 EN). Size: <b>0x40</b>. Data-only.
    /// Layout verificado contra plugin-sdk (tBikeHandlingData.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct tBikeHandlingData
    {
        public const uint _Size = 0x40;

        public int VehicleId;           // 0x0
        public float LeanFwdCOM;        // 0x4
        public float LeanFwdForce;      // 0x8
        public float LeanBakCOM;        // 0xC
        public float LeanBakForce;      // 0x10
        public float MaxLean;           // 0x14
        public float FullAnimLean;      // 0x18
        public float DesLean;           // 0x1C
        public float SpeedSteer;        // 0x20
        public float SlipSteer;         // 0x24
        public float NoPlayerCOMz;      // 0x28
        public float WheelieAng;        // 0x2C
        public float StoppieAng;        // 0x30
        public float WheelieSteer;      // 0x34
        public float WheelieStabMult;   // 0x38
        public float StoppieStabMult;   // 0x3C
    }
}
