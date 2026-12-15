using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CObject wrapper (Vice City 1.0 EN). Extends CPhysical. Size: 0x194. Offsets verified against plugin-sdk (CObject.h) and method addresses against CObject.cpp (10en).</summary>
    public class CObject : CPhysical
    {
        public CObject(IntPtr address) : base(address) { }

        public CObject(int address) : base((IntPtr)address) { }

        /// <summary>Address of the global nNoTempObjects counter.</summary>
        private const int nNoTempObjectsAddr = 0xA10A64;

        // --- Method addresses (VC 1.0 EN) ---
        private const int InitAddr = 0x4E3E50;
        private const int CanBeDeletedAddr = 0x4E3E20;
        private const int ObjectDamageAddr = 0x4E0990;
        private const int RefModelInfoAddr = 0x4E0970;
        private const int DeleteAllMissionObjectsAddr = 0x4E0820;
        private const int DeleteAllTempObjectsAddr = 0x4E08A0;
        private const int DeleteAllTempObjectsInAreaAddr = 0x4E0720;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisBoolFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisFloatFn(IntPtr _this, float value);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIntFn(IntPtr _this, int value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VectorFloatFn(CVector point, float radius);

        private static _ThisVoidFn _InitStorage;
        private static _ThisVoidFn _Init =>
            _InitStorage ?? (_InitStorage = Memory.CallFunction<_ThisVoidFn>(InitAddr));
        private static _ThisBoolFn _CanBeDeletedStorage;
        private static _ThisBoolFn _CanBeDeleted =>
            _CanBeDeletedStorage ?? (_CanBeDeletedStorage = Memory.CallFunction<_ThisBoolFn>(CanBeDeletedAddr));
        private static _ThisFloatFn _ObjectDamageStorage;
        private static _ThisFloatFn _ObjectDamage =>
            _ObjectDamageStorage ?? (_ObjectDamageStorage = Memory.CallFunction<_ThisFloatFn>(ObjectDamageAddr));
        private static _ThisIntFn _RefModelInfoStorage;
        private static _ThisIntFn _RefModelInfo =>
            _RefModelInfoStorage ?? (_RefModelInfoStorage = Memory.CallFunction<_ThisIntFn>(RefModelInfoAddr));
        private static _VoidFn _DeleteAllMissionObjectsStorage;
        private static _VoidFn _DeleteAllMissionObjects =>
            _DeleteAllMissionObjectsStorage ?? (_DeleteAllMissionObjectsStorage = Memory.CallFunction<_VoidFn>(DeleteAllMissionObjectsAddr));
        private static _VoidFn _DeleteAllTempObjectsStorage;
        private static _VoidFn _DeleteAllTempObjects =>
            _DeleteAllTempObjectsStorage ?? (_DeleteAllTempObjectsStorage = Memory.CallFunction<_VoidFn>(DeleteAllTempObjectsAddr));
        private static _VectorFloatFn _DeleteAllTempObjectsInAreaStorage;
        private static _VectorFloatFn _DeleteAllTempObjectsInArea =>
            _DeleteAllTempObjectsInAreaStorage ?? (_DeleteAllTempObjectsInAreaStorage = Memory.CallFunction<_VectorFloatFn>(DeleteAllTempObjectsInAreaAddr));

        // --- Field offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_matDummyInitialOffset = 0x120;      // CMatrix
        private const int m_fAttachForceOffset = 0x168;
        private const int m_nObjectTypeOffset = 0x16C;
        private const int m_nObjectFlagsOffset = 0x16D;         // 2 bytes (bitfield)
        private const int m_nBonusValueOffset = 0x16F;
        private const int m_wCostValueOffset = 0x170;
        private const int m_fDamageMultiplierOffset = 0x174;
        private const int m_CollisionDamageTypeOffset = 0x178;
        private const int m_nSpecialCollisionTypeOffset = 0x179;
        private const int m_bCameraAvoidsOffset = 0x17A;
        private const int m_nBounceScoreOffset = 0x17B;
        private const int m_dwObjectTimerOffset = 0x180;
        private const int m_wRefModelIdOffset = 0x184;
        private const int m_pInitialSurfaceOffset = 0x188;
        private const int m_pContactPhysicalOffset = 0x18C;
        private const int m_nCarColorOffset = 0x190;            // byte[2]

        /// <summary>Global count of temporary objects.</summary>
        public static byte NoTempObjects
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(nNoTempObjectsAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(nNoTempObjectsAddr, value);
        }

        /// <summary>Object type (eObjectType).</summary>
        public eObjectType ObjectType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eObjectType)Memory.ReadByte(BaseAddress + m_nObjectTypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nObjectTypeOffset, (byte)value);
        }

        /// <summary>Attachment force.</summary>
        public float AttachForce
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fAttachForceOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fAttachForceOffset, value);
        }

        /// <summary>Byte 0 of the object flags.</summary>
        public byte ObjectFlags
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nObjectFlagsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nObjectFlagsOffset, value);
        }

        // --- Bit helpers (byte 0) ---
        public bool IsPickupObject
        {
            get => (ObjectFlags & (1 << 0)) != 0;
            set => SetFlagBit(0, value);
        }
        public bool DoCircleEffect
        {
            get => (ObjectFlags & (1 << 1)) != 0;
            set => SetFlagBit(1, value);
        }
        public bool RenderPickupQuantity
        {
            get => (ObjectFlags & (1 << 2)) != 0;
            set => SetFlagBit(2, value);
        }
        public bool RenderPickupAvailability
        {
            get => (ObjectFlags & (1 << 3)) != 0;
            set => SetFlagBit(3, value);
        }
        public bool WindowMinorCollisionDamage
        {
            get => (ObjectFlags & (1 << 4)) != 0;
            set => SetFlagBit(4, value);
        }
        public bool HasWindowBeenBrokenByMelee
        {
            get => (ObjectFlags & (1 << 5)) != 0;
            set => SetFlagBit(5, value);
        }
        public bool HasObjectExplosionTriggered
        {
            get => (ObjectFlags & (1 << 6)) != 0;
            set => SetFlagBit(6, value);
        }
        public bool IsVehicleComponent
        {
            get => (ObjectFlags & (1 << 7)) != 0;
            set => SetFlagBit(7, value);
        }

        // --- CEntity flags (byte 5, offset 0x55) ---
        // CEntity: m_pRwObject 0x4C, type/state 0x50, flagsA 0x51 ... flagsE 0x55.
        // SetModelIndex (0x4898B0) sets bit 6 of byte 0x55, which is this flag.

        private const int m_nEntityFlagsEOffset = 0x55;

        /// <summary>
        /// <c>CEntity::bHasPreRenderEffects</c> (flagsE, bit 6). A pickup object sets it so
        /// <c>CPickups::DoPickUpEffects</c> draws the native aura and rotates the model. Clear
        /// it when the mod draws its own aura for the object.
        /// </summary>
        public bool PreRenderEffects
        {
            get => (Memory.ReadByte(BaseAddress + m_nEntityFlagsEOffset) & 0x40) != 0;
            set
            {
                byte flags = Memory.ReadByte(BaseAddress + m_nEntityFlagsEOffset);
                Memory.WriteByte(BaseAddress + m_nEntityFlagsEOffset,
                    value ? (byte)(flags | 0x40) : (byte)(flags & ~0x40));
            }
        }

        private void SetFlagBit(int bit, bool value)
        {
            byte f = ObjectFlags;
            if (value) f |= (byte)(1 << bit); else f &= (byte)~(1 << bit);
            ObjectFlags = f;
        }

        /// <summary>Bonus value (for pickups).</summary>
        public byte BonusValue
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nBonusValueOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nBonusValueOffset, value);
        }

        /// <summary>Cost value.</summary>
        public ushort CostValue
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + m_wCostValueOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + m_wCostValueOffset, value);
        }

        /// <summary>Damage multiplier.</summary>
        public float DamageMultiplier
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fDamageMultiplierOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fDamageMultiplierOffset, value);
        }

        /// <summary>Collision damage type.</summary>
        public byte CollisionDamageType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_CollisionDamageTypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_CollisionDamageTypeOffset, value);
        }

        /// <summary>Special collision type.</summary>
        public byte SpecialCollisionType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nSpecialCollisionTypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nSpecialCollisionTypeOffset, value);
        }

        /// <summary>The camera avoids this object.</summary>
        public bool CameraAvoids
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bCameraAvoidsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bCameraAvoidsOffset, value);
        }

        /// <summary>Bounce score.</summary>
        public byte BounceScore
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nBounceScoreOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nBounceScoreOffset, value);
        }

        /// <summary>Object timer (ms).</summary>
        public int ObjectTimer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_dwObjectTimerOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_dwObjectTimerOffset, value);
        }

        /// <summary>ID of the referenced model.</summary>
        public short RefModelId
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_wRefModelIdOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_wRefModelIdOffset, value);
        }

        /// <summary>Initial surface.</summary>
        public CEntity InitialSurface
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CEntity((IntPtr)Memory.ReadInt32(BaseAddress + m_pInitialSurfaceOffset));
        }

        /// <summary>Physical contact entity.</summary>
        public CPhysical ContactPhysical
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CPhysical((IntPtr)Memory.ReadInt32(BaseAddress + m_pContactPhysicalOffset));
        }

        /// <summary>Car colour 1 (for vehicle components).</summary>
        public byte CarColor1
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nCarColorOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nCarColorOffset, value);
        }

        /// <summary>Car colour 2.</summary>
        public byte CarColor2
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nCarColorOffset + 1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nCarColorOffset + 1, value);
        }

        // --- Methods ---

        /// <summary>Initialises the object (after creating it).</summary>
        public void Init() => _Init((IntPtr)BaseAddress);

        /// <summary>Can the object be deleted?</summary>
        public bool CanBeDeleted() => _CanBeDeleted((IntPtr)BaseAddress);

        /// <summary>Applies damage to the object.</summary>
        public void ObjectDamage(float damage) => _ObjectDamage((IntPtr)BaseAddress, damage);

        /// <summary>References the model info (increments the ref count).</summary>
        public void RefModelInfo(int modelIndex) => _RefModelInfo((IntPtr)BaseAddress, modelIndex);

        /// <summary>Deletes all mission objects.</summary>
        public static void DeleteAllMissionObjects() => _DeleteAllMissionObjects();

        /// <summary>Deletes all temporary objects.</summary>
        public static void DeleteAllTempObjects() => _DeleteAllTempObjects();

        /// <summary>Deletes all temporary objects in an area.</summary>
        public static void DeleteAllTempObjectsInArea(CVector point, float radius) => _DeleteAllTempObjectsInArea(point, radius);
    }

    /// <summary>Object type (from plugin-sdk eObjectType).</summary>
    public enum eObjectType : byte
    {
        OBJECT_NA = 0,
        OBJECT_MAP = 1,
        OBJECT_MISSION = 2,
        OBJECT_TEMPORARY = 3,
        OBJECT_CUTSCENE = 4,
        OBJECT_STINGER = 5
    }
}
