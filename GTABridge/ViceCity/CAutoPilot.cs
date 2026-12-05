using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CAutoPilot wrapper (Vice City 1.0 EN). Size: <b>0x74</b>.
    /// Layout verificado contra plugin-sdk (CAutoPilot.h). Sin métodos nativos:
    /// es un bloque de datos embebido en <c>CVehicle</c>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct CAutoPilot
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x74;

        public CNodeAddress m_currentAddress;             // 0x0
        public CNodeAddress m_startingRouteNode;          // 0x4
        public CNodeAddress m_PreviousRouteNode;          // 0x8
        public uint m_nTotalSpeedScaleFactor;             // 0xC
        public uint m_nSpeedScaleFactor;                  // 0x10
        public uint m_nCurrentPathNodeInfo;               // 0x14
        public uint m_nNextPathNodeInfo;                  // 0x18
        public uint m_nPreviousPathNodeInfo;              // 0x1C
        public uint m_nTimeToStartMission;                // 0x20
        public uint m_nTimeSwitchedToRealPhysics;         // 0x24
        public sbyte m_nPreviousDirection;                // 0x28
        public sbyte m_nCurrentDirecton;                  // 0x29
        public sbyte m_nNextDirection;                    // 0x2A
        public sbyte m_nCurrentLane;                      // 0x2B
        public sbyte m_nNextLane;                         // 0x2C
        public eCarDrivingStyle m_nDrivingStyle;          // 0x2D
        public eCarMission m_nCarMission;                 // 0x2E
        public eCarTempAction m_nAnimationId;             // 0x2F
        public uint m_nAnimationTime;                     // 0x30
        public float m_fMaxTrafficSpeed;                  // 0x34
        public byte m_nCruiseSpeed;                       // 0x38
        public fixed byte unknown[11];                    // 0x39
        public CVector m_vecDestinationCoors;             // 0x44
        public CNodeAddress m_aPathFindNodesInfo0;        // 0x50
        public CNodeAddress m_aPathFindNodesInfo1;        // 0x54
        public CNodeAddress m_aPathFindNodesInfo2;        // 0x58
        public CNodeAddress m_aPathFindNodesInfo3;        // 0x5C
        public CNodeAddress m_aPathFindNodesInfo4;        // 0x60
        public CNodeAddress m_aPathFindNodesInfo5;        // 0x64
        public CNodeAddress m_aPathFindNodesInfo6;        // 0x68
        public CNodeAddress m_aPathFindNodesInfo7;        // 0x6C
        public short m_nPathFindNodesCount;               // 0x70
        public fixed byte _pad[2];                        // 0x72
    }
}
