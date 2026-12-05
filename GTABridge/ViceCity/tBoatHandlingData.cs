using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// tBoatHandlingData wrapper (Vice City 1.0 EN). Size: <b>0x3C</b>. Data-only.
    /// Layout verificado contra plugin-sdk (tBoatHandlingData.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct tBoatHandlingData
    {
        public const uint _Size = 0x3C;

        public int VehicleId;               // 0x0
        public float ThrustY;               // 0x4
        public float ThrustZ;               // 0x8
        public float ThrustAppZ;            // 0xC
        public float AqPlaneForce;          // 0x10
        public float AqPlaneLimit;          // 0x14
        public float AqPlaneOffset;         // 0x18
        public float WaveAudioMult;         // 0x1C
        public float LookLRBehindCamHeight; // 0x20
        public CVector MoveRes;             // 0x24
        public CVector TurnRes;             // 0x30
    }
}
