using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{

    public partial class CPhysical : CEntity
    {
        public const float DefaultGravity = 0.008f;

        public CPhysical(IntPtr address) :base(address)
        {

        }
        public int AudioEntityId
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + 0x0064);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + 0x0064, value);
        }
        public float fUnknownX
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + 0x0068);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + 0x0068, value);
        }
        public float fUnknownY
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + 0x006C);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + 0x006C, value);
        }
        public CVector MoveSpeed
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + 0x0070);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + 0x0070, value);
        }
        public CVector TurnSpeed
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + 0x007C);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + 0x007C, value);
        }
        public CVector FrictionMoveForce
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + 0x0088);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + 0x0088, value);
        }
        public CVector FrictionTurnForce
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + 0x0094);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + 0x0094, value);
        }
        public CVector Force
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + 0x00A0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + 0x00A0, value);
        }
        public CVector Torque
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + 0x00AC);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + 0x00AC, value);
        }
        public float Mass
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + 0x00B8);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + 0x00B8, value);
        }
        public float TurnMass
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + 0x00BC);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + 0x00BC, value);
        }
        public float VelocityFrequency
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + 0x00C0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + 0x00C0, value);
        }
        public float AirResistance
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + 0x00C4);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + 0x00C4, value);
        }
        public float Elasticity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + 0x00C8);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + 0x00C8, value);
        }
        public float Buoyancy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + 0x00CC);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + 0x00CC, value);
        }
        public CVector CentreOfMass
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + 0x00D0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + 0x00D0, value);
        }
        /// <summary><c>m_collisionList</c> (CEntryInfoList, 0xDC).</summary>
        public CEntryInfoList CollisionList
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CEntryInfoList(BaseAddress + 0x00DC);
        }

        /// <summary><c>m_pMovingListNode</c> (CPtrNode*, 0xE0).</summary>
        public IntPtr MovingListNode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x00E0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + 0x00E0, value.ToInt32());
        }

        /// <summary><c>uCollideExtra</c> (0xE4).</summary>
        public byte CollideExtra
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + 0x00E4);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + 0x00E4, value);
        }

        /// <summary><c>uCollideInfo</c> (0xE5).</summary>
        public byte CollideInfo
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + 0x00E5);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + 0x00E5, value);
        }
        /// <summary><c>m_nNumCollisionRecords</c> (0xE6).</summary>
        public byte NumCollisionRecords
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + 0x00E6);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + 0x00E6, value);
        }
        public byte field_E7
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + 0x00E7);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + 0x00E7, value);
        }

        // CEntity *m_apCollisionRecords[6] at 0xE8; see GetCollisionRecord/TryGetCollisionRecord.

        public float TotalSpeed
        {
            get => Memory.ReadFloat(BaseAddress + 0x100);
            set => Memory.WriteFloat(BaseAddress + 0x100, value);
        }

        public float CollisionPower
        {
            get => Memory.ReadFloat(BaseAddress + 0x104);
            set => Memory.WriteFloat(BaseAddress + 0x104, value);
        }
        /// <summary><c>m_pPhysColliding</c> (CPhysical*, 0x108), or null.</summary>
        public CPhysical PhysColliding
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int pointer;
                if (!Memory.TryReadPointer(BaseAddress + 0x108, 0x120, out pointer))
                    return null;
                return new CPhysical((IntPtr)pointer);
            }
        }

        public CVector CollisionPowerVector
        {
            get => Memory.ReadVector(BaseAddress + 0x10C);
            set => Memory.WriteVector(BaseAddress + 0x10C, value);
        }

        public short ComponentCollision
        {
            get => Memory.ReadInt16(BaseAddress + 0x118);
            set => Memory.WriteInt16(BaseAddress + 0x118, value);
        }

        /// <summary><c>m_nMoveFlags</c> (0x11A).</summary>
        public byte MoveFlags
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + 0x11A);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + 0x11A, value);
        }

        /// <summary><c>m_nCollFlags</c> (0x11B): bit 0 is <c>bIsFrozen</c>.</summary>
        public byte CollFlags
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + 0x11B);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + 0x11B, value);
        }

        /// <summary><c>m_nLastCollType</c> (0x11C).</summary>
        public byte LastCollType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + 0x11C);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + 0x11C, value);
        }

        /// <summary><c>m_nZoneLevel</c> (0x11D).</summary>
        public byte ZoneLevel
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + 0x11D);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + 0x11D, value);
        }
    }

}
