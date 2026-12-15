using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical <see cref="CPed"/> methods and typed flag accessors (Vice City 1.0 EN).
    /// Addresses come from <c>CPed.cpp</c> in plugin-sdk VC (commit 15f15b6).
    ///
    /// <para>
    /// Every entry point validates <c>this</c> (and any entity/vehicle/pointer argument)
    /// before calling the native method: a stale ped pointer is a native access violation,
    /// not a managed exception. Invalid calls return safely (no-op, <c>false</c>, <c>0</c>
    /// or <c>null</c>).
    /// </para>
    /// </summary>
    public partial class CPed
    {
        // --- Method addresses (VC 1.0 EN, thiscall) ---
        private const int AddWeaponModelAddr = 0x4FFE40;
        private const int AimGunAddr = 0x50B2C0;
        private const int AttachPedToEntityAddr = 0x4EF490;
        private const int AttackAddr = 0x52B070;
        private const int AvoidAddr = 0x4FA2E0;
        private const int CanSeeEntityAddr = 0x51C870;
        private const int CheckThreatValidityAddr = 0x50BD00;
        private const int ClearAimFlagAddr = 0x50B4A0;
        private const int ClearFollowPathAddr = 0x4F7920;
        private const int ClearLookFlagAddr = 0x50B9C0;
        private const int ClearObjectiveAddr = 0x521720;
        private const int ClearWaitStateAddr = 0x4F3130;
        private const int ClearWeaponsAddr = 0x4FF740;
        private const int DettachPedFromEntityAddr = 0x4EF370;
        private const int DressAddr = 0x4EEFD0;
        private const int FleeAddr = 0x4FB130;
        private const int GetNearestDoorAddr = 0x5160E0;
        private const int GetWeaponSlotAddr = 0x4FFA10;
        private const int GiveDelayedWeaponAddr = 0x4FFC30;
        private const int GrantAmmoAddr = 0x4FF840;
        private const int IdleAddr = 0x4FDEB0;
        private const int InflictDamageAddr = 0x525B20;
        private const int IsGangMemberAddr = 0x4F4910;
        private const int IsPedShootableAddr = 0x501930;
        private const int KillPedWithCarAddr = 0x523CD0;
        private const int OurPedCanSeeThisOneAddr = 0x50D360;
        private const int PauseAddr = 0x4FDE80;
        private const int PlacePedOnDryLandAddr = 0x5256A0;
        private const int PositionPedOutOfCollisionAddr = 0x511B10;
        private const int ReactToAttackAddr = 0x51BDA0;
        private const int ReactToPointGunAddr = 0x51C1E0;
        private const int SetAimFlagEntityAddr = 0x50B510;
        private const int SetAimFlagHeadingAddr = 0x50B5B0;
        private const int SetAmmoAddr = 0x4FF780;
        private const int SetAttackAddr = 0x52D1C0;
        private const int SetAttackTimerAddr = 0x4FCAB0;
        private const int SetCurrentWeaponTypeAddr = 0x4FF8E0;
        private const int SetCurrentWeaponSlotAddr = 0x4FF900;
        private const int SetFleeEntityAddr = 0x4FB820;
        private const int SetFleePosAddr = 0x4FBA90;
        private const int SetIdleAddr = 0x4FDFD0;
        private const int SetLookAddr = 0x4FCB10;
        private const int SetLookFlagEntityAddr = 0x50BB70;
        private const int SetLookFlagHeadingAddr = 0x50BC40;
        private const int SetMoveStateAddr = 0x50D110;
        private const int SetObjectiveAddr = 0x5224B0;
        private const int SetObjectiveVectorAddr = 0x521840;
        private const int SetObjectiveAngleVectorAddr = 0x5217E0;
        private const int SetObjectiveShortsAddr = 0x521D10;
        private const int SetObjectivePointerAddr = 0x521F10;
        private const int SetPedStatsAddr = 0x50D8E0;
        private const int UndressAddr = 0x4EF030;
        private const int WarpPedIntoCarAddr = 0x4EF8B0;

        // --- Delegates ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisVoid(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PedThisBool(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate byte _PedThisByte(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate uint _PedThisUInt(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _PedThisInt(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisIntVoid(IntPtr _this, int value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisUIntVoid(IntPtr _this, uint value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisFloatVoid(IntPtr _this, float value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisWeaponTypeVoid(IntPtr _this, eWeaponType weaponType);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisWeaponUIntVoid(IntPtr _this, eWeaponType weaponType, uint value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _PedThisWeaponInt(IntPtr _this, eWeaponType weaponType);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisObjectiveVoid(IntPtr _this, Objectives objective);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisMoveStateVoid(IntPtr _this, MoveState state);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisEntityVoid(IntPtr _this, IntPtr entity);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisEntityIntVoid(IntPtr _this, IntPtr entity, int value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PedThisEntityFloatBool(IntPtr _this, IntPtr entity, float value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PedThisEntityU1Bool(IntPtr _this, IntPtr entity, [MarshalAs(UnmanagedType.U1)] bool value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisEntityU1U1Void(IntPtr _this, IntPtr entity,
            [MarshalAs(UnmanagedType.U1)] bool first, [MarshalAs(UnmanagedType.U1)] bool second);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisFloatU1U1Void(IntPtr _this, float heading,
            [MarshalAs(UnmanagedType.U1)] bool first, [MarshalAs(UnmanagedType.U1)] bool second);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisVehicleFloatVoid(IntPtr _this, IntPtr vehicle, float value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _PedThisVehicleRefVectorInt(IntPtr _this, IntPtr vehicle, ref CVector position);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _PedThisEntityFloatsUShortFloatWeaponPtr(IntPtr _this, IntPtr entity,
            float offsetX, float offsetY, float offsetZ, ushort position, float angle, eWeaponType weaponType);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisRefVector2DIntVoid(IntPtr _this, ref CVector2D position, int value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisObjectiveVectorVoid(IntPtr _this, Objectives objective, CVector value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisFloatRefVectorVoid(IntPtr _this, Objectives objective, float angle, ref CVector value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisObjectiveShortsVoid(IntPtr _this, Objectives objective, short first, short second);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisObjectivePtrVoid(IntPtr _this, Objectives objective, IntPtr value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisPtrWeaponFloatIntByteVoid(IntPtr _this, IntPtr attacker,
            eWeaponType weaponType, float damage, int pieceType, byte flags);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisStrVoid(IntPtr _this, [MarshalAs(UnmanagedType.LPStr)] string modelName);

        // --- Cached function pointers ---
        private static _PedThisIntVoid _AddWeaponModelStorage;
        private static _PedThisIntVoid _AddWeaponModel =>
            _AddWeaponModelStorage ?? (_AddWeaponModelStorage = Memory.CallFunction<_PedThisIntVoid>(AddWeaponModelAddr));
        private static _PedThisByte _AimGunStorage;
        private static _PedThisByte _AimGun =>
            _AimGunStorage ?? (_AimGunStorage = Memory.CallFunction<_PedThisByte>(AimGunAddr));
        private static _PedThisEntityFloatsUShortFloatWeaponPtr _AttachPedToEntityStorage;
        private static _PedThisEntityFloatsUShortFloatWeaponPtr _AttachPedToEntity =>
            _AttachPedToEntityStorage ?? (_AttachPedToEntityStorage = Memory.CallFunction<_PedThisEntityFloatsUShortFloatWeaponPtr>(AttachPedToEntityAddr));
        private static _PedThisUInt _AttackStorage;
        private static _PedThisUInt _Attack =>
            _AttackStorage ?? (_AttackStorage = Memory.CallFunction<_PedThisUInt>(AttackAddr));
        private static _PedThisVoid _AvoidStorage;
        private static _PedThisVoid _Avoid =>
            _AvoidStorage ?? (_AvoidStorage = Memory.CallFunction<_PedThisVoid>(AvoidAddr));
        private static _PedThisEntityFloatBool _CanSeeEntityStorage;
        private static _PedThisEntityFloatBool _CanSeeEntity =>
            _CanSeeEntityStorage ?? (_CanSeeEntityStorage = Memory.CallFunction<_PedThisEntityFloatBool>(CanSeeEntityAddr));
        private static _PedThisInt _CheckThreatValidityStorage;
        private static _PedThisInt _CheckThreatValidity =>
            _CheckThreatValidityStorage ?? (_CheckThreatValidityStorage = Memory.CallFunction<_PedThisInt>(CheckThreatValidityAddr));
        private static _PedThisVoid _ClearAimFlagStorage;
        private static _PedThisVoid _ClearAimFlag =>
            _ClearAimFlagStorage ?? (_ClearAimFlagStorage = Memory.CallFunction<_PedThisVoid>(ClearAimFlagAddr));
        private static _PedThisVoid _ClearFollowPathStorage;
        private static _PedThisVoid _ClearFollowPath =>
            _ClearFollowPathStorage ?? (_ClearFollowPathStorage = Memory.CallFunction<_PedThisVoid>(ClearFollowPathAddr));
        private static _PedThisVoid _ClearLookFlagStorage;
        private static _PedThisVoid _ClearLookFlag =>
            _ClearLookFlagStorage ?? (_ClearLookFlagStorage = Memory.CallFunction<_PedThisVoid>(ClearLookFlagAddr));
        private static _PedThisVoid _ClearObjectiveStorage;
        private static _PedThisVoid _ClearObjective =>
            _ClearObjectiveStorage ?? (_ClearObjectiveStorage = Memory.CallFunction<_PedThisVoid>(ClearObjectiveAddr));
        private static _PedThisVoid _ClearWaitStateStorage;
        private static _PedThisVoid _ClearWaitState =>
            _ClearWaitStateStorage ?? (_ClearWaitStateStorage = Memory.CallFunction<_PedThisVoid>(ClearWaitStateAddr));
        private static _PedThisVoid _ClearWeaponsStorage;
        private static _PedThisVoid _ClearWeapons =>
            _ClearWeaponsStorage ?? (_ClearWeaponsStorage = Memory.CallFunction<_PedThisVoid>(ClearWeaponsAddr));
        private static _PedThisVoid _DettachPedFromEntityStorage;
        private static _PedThisVoid _DettachPedFromEntity =>
            _DettachPedFromEntityStorage ?? (_DettachPedFromEntityStorage = Memory.CallFunction<_PedThisVoid>(DettachPedFromEntityAddr));
        private static _PedThisVoid _DressStorage;
        private static _PedThisVoid _Dress =>
            _DressStorage ?? (_DressStorage = Memory.CallFunction<_PedThisVoid>(DressAddr));
        private static _PedThisVoid _FleeStorage;
        private static _PedThisVoid _Flee =>
            _FleeStorage ?? (_FleeStorage = Memory.CallFunction<_PedThisVoid>(FleeAddr));
        private static _PedThisVehicleRefVectorInt _GetNearestDoorStorage;
        private static _PedThisVehicleRefVectorInt _GetNearestDoor =>
            _GetNearestDoorStorage ?? (_GetNearestDoorStorage = Memory.CallFunction<_PedThisVehicleRefVectorInt>(GetNearestDoorAddr));
        private static _PedThisWeaponInt _GetWeaponSlotStorage;
        private static _PedThisWeaponInt _GetWeaponSlot =>
            _GetWeaponSlotStorage ?? (_GetWeaponSlotStorage = Memory.CallFunction<_PedThisWeaponInt>(GetWeaponSlotAddr));
        private static _PedThisWeaponUIntVoid _GiveDelayedWeaponStorage;
        private static _PedThisWeaponUIntVoid _GiveDelayedWeapon =>
            _GiveDelayedWeaponStorage ?? (_GiveDelayedWeaponStorage = Memory.CallFunction<_PedThisWeaponUIntVoid>(GiveDelayedWeaponAddr));
        private static _PedThisWeaponUIntVoid _GrantAmmoStorage;
        private static _PedThisWeaponUIntVoid _GrantAmmo =>
            _GrantAmmoStorage ?? (_GrantAmmoStorage = Memory.CallFunction<_PedThisWeaponUIntVoid>(GrantAmmoAddr));
        private static _PedThisVoid _IdleStorage;
        private static _PedThisVoid _Idle =>
            _IdleStorage ?? (_IdleStorage = Memory.CallFunction<_PedThisVoid>(IdleAddr));
        private static _PedThisPtrWeaponFloatIntByteVoid _InflictDamageStorage;
        private static _PedThisPtrWeaponFloatIntByteVoid _InflictDamage =>
            _InflictDamageStorage ?? (_InflictDamageStorage = Memory.CallFunction<_PedThisPtrWeaponFloatIntByteVoid>(InflictDamageAddr));
        private static _PedThisBool _IsGangMemberStorage;
        private static _PedThisBool _IsGangMember =>
            _IsGangMemberStorage ?? (_IsGangMemberStorage = Memory.CallFunction<_PedThisBool>(IsGangMemberAddr));
        private static _PedThisBool _IsPedShootableStorage;
        private static _PedThisBool _IsPedShootable =>
            _IsPedShootableStorage ?? (_IsPedShootableStorage = Memory.CallFunction<_PedThisBool>(IsPedShootableAddr));
        private static _PedThisVehicleFloatVoid _KillPedWithCarStorage;
        private static _PedThisVehicleFloatVoid _KillPedWithCar =>
            _KillPedWithCarStorage ?? (_KillPedWithCarStorage = Memory.CallFunction<_PedThisVehicleFloatVoid>(KillPedWithCarAddr));
        private static _PedThisEntityU1Bool _OurPedCanSeeThisOneStorage;
        private static _PedThisEntityU1Bool _OurPedCanSeeThisOne =>
            _OurPedCanSeeThisOneStorage ?? (_OurPedCanSeeThisOneStorage = Memory.CallFunction<_PedThisEntityU1Bool>(OurPedCanSeeThisOneAddr));
        private static _PedThisVoid _PauseStorage;
        private static _PedThisVoid _Pause =>
            _PauseStorage ?? (_PauseStorage = Memory.CallFunction<_PedThisVoid>(PauseAddr));
        private static _PedThisBool _PlacePedOnDryLandStorage;
        private static _PedThisBool _PlacePedOnDryLand =>
            _PlacePedOnDryLandStorage ?? (_PlacePedOnDryLandStorage = Memory.CallFunction<_PedThisBool>(PlacePedOnDryLandAddr));
        private static _PedThisBool _PositionPedOutOfCollisionStorage;
        private static _PedThisBool _PositionPedOutOfCollision =>
            _PositionPedOutOfCollisionStorage ?? (_PositionPedOutOfCollisionStorage = Memory.CallFunction<_PedThisBool>(PositionPedOutOfCollisionAddr));
        private static _PedThisEntityVoid _ReactToAttackStorage;
        private static _PedThisEntityVoid _ReactToAttack =>
            _ReactToAttackStorage ?? (_ReactToAttackStorage = Memory.CallFunction<_PedThisEntityVoid>(ReactToAttackAddr));
        private static _PedThisEntityVoid _ReactToPointGunStorage;
        private static _PedThisEntityVoid _ReactToPointGun =>
            _ReactToPointGunStorage ?? (_ReactToPointGunStorage = Memory.CallFunction<_PedThisEntityVoid>(ReactToPointGunAddr));
        private static _PedThisEntityVoid _SetAimFlagEntityStorage;
        private static _PedThisEntityVoid _SetAimFlagEntity =>
            _SetAimFlagEntityStorage ?? (_SetAimFlagEntityStorage = Memory.CallFunction<_PedThisEntityVoid>(SetAimFlagEntityAddr));
        private static _PedThisFloatVoid _SetAimFlagHeadingStorage;
        private static _PedThisFloatVoid _SetAimFlagHeading =>
            _SetAimFlagHeadingStorage ?? (_SetAimFlagHeadingStorage = Memory.CallFunction<_PedThisFloatVoid>(SetAimFlagHeadingAddr));
        private static _PedThisWeaponUIntVoid _SetAmmoStorage;
        private static _PedThisWeaponUIntVoid _SetAmmo =>
            _SetAmmoStorage ?? (_SetAmmoStorage = Memory.CallFunction<_PedThisWeaponUIntVoid>(SetAmmoAddr));
        private static _PedThisEntityVoid _SetAttackStorage;
        private static _PedThisEntityVoid _SetAttack =>
            _SetAttackStorage ?? (_SetAttackStorage = Memory.CallFunction<_PedThisEntityVoid>(SetAttackAddr));
        private static _PedThisUIntVoid _SetAttackTimerStorage;
        private static _PedThisUIntVoid _SetAttackTimer =>
            _SetAttackTimerStorage ?? (_SetAttackTimerStorage = Memory.CallFunction<_PedThisUIntVoid>(SetAttackTimerAddr));
        private static _PedThisWeaponTypeVoid _SetCurrentWeaponTypeStorage;
        private static _PedThisWeaponTypeVoid _SetCurrentWeaponType =>
            _SetCurrentWeaponTypeStorage ?? (_SetCurrentWeaponTypeStorage = Memory.CallFunction<_PedThisWeaponTypeVoid>(SetCurrentWeaponTypeAddr));
        private static _PedThisIntVoid _SetCurrentWeaponSlotStorage;
        private static _PedThisIntVoid _SetCurrentWeaponSlot =>
            _SetCurrentWeaponSlotStorage ?? (_SetCurrentWeaponSlotStorage = Memory.CallFunction<_PedThisIntVoid>(SetCurrentWeaponSlotAddr));
        private static _PedThisEntityIntVoid _SetFleeEntityStorage;
        private static _PedThisEntityIntVoid _SetFleeEntity =>
            _SetFleeEntityStorage ?? (_SetFleeEntityStorage = Memory.CallFunction<_PedThisEntityIntVoid>(SetFleeEntityAddr));
        private static _PedThisRefVector2DIntVoid _SetFleePosStorage;
        private static _PedThisRefVector2DIntVoid _SetFleePos =>
            _SetFleePosStorage ?? (_SetFleePosStorage = Memory.CallFunction<_PedThisRefVector2DIntVoid>(SetFleePosAddr));
        private static _PedThisVoid _SetIdleStorage;
        private static _PedThisVoid _SetIdle =>
            _SetIdleStorage ?? (_SetIdleStorage = Memory.CallFunction<_PedThisVoid>(SetIdleAddr));
        private static _PedThisEntityVoid _SetLookStorage;
        private static _PedThisEntityVoid _SetLook =>
            _SetLookStorage ?? (_SetLookStorage = Memory.CallFunction<_PedThisEntityVoid>(SetLookAddr));
        private static _PedThisEntityU1U1Void _SetLookFlagEntityStorage;
        private static _PedThisEntityU1U1Void _SetLookFlagEntity =>
            _SetLookFlagEntityStorage ?? (_SetLookFlagEntityStorage = Memory.CallFunction<_PedThisEntityU1U1Void>(SetLookFlagEntityAddr));
        private static _PedThisFloatU1U1Void _SetLookFlagHeadingStorage;
        private static _PedThisFloatU1U1Void _SetLookFlagHeading =>
            _SetLookFlagHeadingStorage ?? (_SetLookFlagHeadingStorage = Memory.CallFunction<_PedThisFloatU1U1Void>(SetLookFlagHeadingAddr));
        private static _PedThisMoveStateVoid _SetMoveStateStorage;
        private static _PedThisMoveStateVoid _SetMoveState =>
            _SetMoveStateStorage ?? (_SetMoveStateStorage = Memory.CallFunction<_PedThisMoveStateVoid>(SetMoveStateAddr));
        private static _PedThisObjectiveVoid _SetObjectiveStorage;
        private static _PedThisObjectiveVoid _SetObjective =>
            _SetObjectiveStorage ?? (_SetObjectiveStorage = Memory.CallFunction<_PedThisObjectiveVoid>(SetObjectiveAddr));
        private static _PedThisObjectiveVectorVoid _SetObjectiveVectorStorage;
        private static _PedThisObjectiveVectorVoid _SetObjectiveVector =>
            _SetObjectiveVectorStorage ?? (_SetObjectiveVectorStorage = Memory.CallFunction<_PedThisObjectiveVectorVoid>(SetObjectiveVectorAddr));
        private static _PedThisFloatRefVectorVoid _SetObjectiveAngleVectorStorage;
        private static _PedThisFloatRefVectorVoid _SetObjectiveAngleVector =>
            _SetObjectiveAngleVectorStorage ?? (_SetObjectiveAngleVectorStorage = Memory.CallFunction<_PedThisFloatRefVectorVoid>(SetObjectiveAngleVectorAddr));
        private static _PedThisObjectiveShortsVoid _SetObjectiveShortsStorage;
        private static _PedThisObjectiveShortsVoid _SetObjectiveShorts =>
            _SetObjectiveShortsStorage ?? (_SetObjectiveShortsStorage = Memory.CallFunction<_PedThisObjectiveShortsVoid>(SetObjectiveShortsAddr));
        private static _PedThisObjectivePtrVoid _SetObjectivePointerStorage;
        private static _PedThisObjectivePtrVoid _SetObjectivePointer =>
            _SetObjectivePointerStorage ?? (_SetObjectivePointerStorage = Memory.CallFunction<_PedThisObjectivePtrVoid>(SetObjectivePointerAddr));
        private static _PedThisIntVoid _SetPedStatsStorage;
        private static _PedThisIntVoid _SetPedStats =>
            _SetPedStatsStorage ?? (_SetPedStatsStorage = Memory.CallFunction<_PedThisIntVoid>(SetPedStatsAddr));
        private static _PedThisStrVoid _UndressStorage;
        private static _PedThisStrVoid _Undress =>
            _UndressStorage ?? (_UndressStorage = Memory.CallFunction<_PedThisStrVoid>(UndressAddr));
        private static _PedThisEntityVoid _WarpPedIntoCarStorage;
        private static _PedThisEntityVoid _WarpPedIntoCar =>
            _WarpPedIntoCarStorage ?? (_WarpPedIntoCarStorage = Memory.CallFunction<_PedThisEntityVoid>(WarpPedIntoCarAddr));

        private const uint LastWeaponType = (uint)eWeaponType.WEAPONTYPE_ANYWEAPON;
        private const uint LastRealWeaponType = (uint)eWeaponType.WEAPONTYPE_CAMERA;

        private static bool IsValidEntity(CEntity entity)
        {
            return entity != null && entity.IsValid;
        }

        private static bool IsValidVehicle(CVehicle vehicle)
        {
            return vehicle != null && vehicle.IsValid;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        /// <summary><c>CPed::AimGun</c> (0x50B2C0): runs the aim-gun state, returns the native char.</summary>
        public byte AimGun()
        {
            return IsValid ? _AimGun((IntPtr)BaseAddress) : (byte)0;
        }

        /// <summary><c>CPed::Attack</c> (0x52B070): runs the attack state, returns the native uint.</summary>
        public uint Attack()
        {
            return IsValid ? _Attack((IntPtr)BaseAddress) : 0u;
        }

        /// <summary><c>CPed::Avoid</c> (0x4FA2E0): runs the avoid state.</summary>
        public void Avoid()
        {
            if (IsValid) _Avoid((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::Flee</c> (0x4FB130): runs the flee state.</summary>
        public void Flee()
        {
            if (IsValid) _Flee((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::Idle</c> (0x4FDEB0): runs the idle state.</summary>
        public void Idle()
        {
            if (IsValid) _Idle((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::Pause</c> (0x4FDE80): runs the pause state.</summary>
        public void Pause()
        {
            if (IsValid) _Pause((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::SetIdle</c> (0x4FDFD0): switches the ped to idle.</summary>
        public void SetIdle()
        {
            if (IsValid) _SetIdle((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::ClearObjective</c> (0x521720): clears the current objective.</summary>
        public void ClearObjective()
        {
            if (IsValid) _ClearObjective((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::ClearFollowPath</c> (0x4F7920): clears the current follow path.</summary>
        public void ClearFollowPath()
        {
            if (IsValid) _ClearFollowPath((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::ClearWaitState</c> (0x4F3130): clears the current wait state.</summary>
        public void ClearWaitState()
        {
            if (IsValid) _ClearWaitState((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::SetMoveState</c> (0x50D110): sets the ped movement state.</summary>
        public void SetMoveState(MoveState state)
        {
            if (IsValid) _SetMoveState((IntPtr)BaseAddress, state);
        }

        /// <summary><c>CPed::SetAttackTimer</c> (0x4FCAB0): sets the attack timer.</summary>
        public void SetAttackTimer(uint time)
        {
            if (IsValid) _SetAttackTimer((IntPtr)BaseAddress, time);
        }

        /// <summary><c>CPed::SetPedStats</c> (0x50D8E0): sets the ped stats entry (0..39).</summary>
        public void SetPedStats(int statsType)
        {
            if (statsType < 0 || statsType >= 40)
                return;
            if (IsValid) _SetPedStats((IntPtr)BaseAddress, statsType);
        }

        /// <summary><c>CPed::SetObjective</c> (0x5224B0).</summary>
        public void SetObjective(Objectives objective)
        {
            if (IsValid) _SetObjective((IntPtr)BaseAddress, objective);
        }

        /// <summary><c>CPed::SetObjective(eObjective, CVector)</c> (0x521840).</summary>
        public void SetObjective(Objectives objective, CVector position)
        {
            if (IsValid) _SetObjectiveVector((IntPtr)BaseAddress, objective, position);
        }

        /// <summary><c>CPed::SetObjective(eObjective, float, CVector const&amp;)</c> (0x5217E0).</summary>
        public void SetObjective(Objectives objective, float angle, ref CVector position)
        {
            if (!IsValid || !IsFinite(angle))
                return;
            _SetObjectiveAngleVector((IntPtr)BaseAddress, objective, angle, ref position);
        }

        /// <summary><c>CPed::SetObjective(eObjective, short, short)</c> (0x521D10).</summary>
        public void SetObjective(Objectives objective, short first, short second)
        {
            if (IsValid) _SetObjectiveShorts((IntPtr)BaseAddress, objective, first, second);
        }

        /// <summary>
        /// <c>CPed::SetObjective(eObjective, void*)</c> (0x521F10). The native stores the
        /// pointer without copying it; a non-null pointer must be readable.
        /// </summary>
        public void SetObjective(Objectives objective, IntPtr target)
        {
            if (!IsValid)
                return;
            if (target != IntPtr.Zero && !Memory.IsReadable(target, 4))
                return;
            _SetObjectivePointer((IntPtr)BaseAddress, objective, target);
        }

        /// <summary><c>CPed::CanSeeEntity</c> (0x51C870).</summary>
        public bool CanSeeEntity(CEntity entity, float limitAngle)
        {
            if (!IsValid || !IsValidEntity(entity) || !IsFinite(limitAngle))
                return false;
            return _CanSeeEntity((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress, limitAngle);
        }

        /// <summary><c>CPed::OurPedCanSeeThisOne</c> (0x50D360).</summary>
        public bool OurPedCanSeeThisOne(CEntity entity, bool arg1)
        {
            if (!IsValid || !IsValidEntity(entity))
                return false;
            return _OurPedCanSeeThisOne((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress, arg1);
        }

        /// <summary><c>CPed::CheckThreatValidity</c> (0x50BD00).</summary>
        public int CheckThreatValidity()
        {
            return IsValid ? _CheckThreatValidity((IntPtr)BaseAddress) : 0;
        }

        /// <summary><c>CPed::ReactToAttack</c> (0x51BDA0).</summary>
        public void ReactToAttack(CEntity entity)
        {
            if (IsValid && IsValidEntity(entity))
                _ReactToAttack((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress);
        }

        /// <summary><c>CPed::ReactToPointGun</c> (0x51C1E0).</summary>
        public void ReactToPointGun(CEntity entity)
        {
            if (IsValid && IsValidEntity(entity))
                _ReactToPointGun((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress);
        }

        /// <summary><c>CPed::SetAttack</c> (0x52D1C0).</summary>
        public void SetAttack(CEntity entity)
        {
            if (IsValid && IsValidEntity(entity))
                _SetAttack((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress);
        }

        /// <summary><c>CPed::SetLook</c> (0x4FCB10).</summary>
        public void SetLook(CEntity entity)
        {
            if (IsValid && IsValidEntity(entity))
                _SetLook((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress);
        }

        /// <summary><c>CPed::SetLookFlag(CEntity*, bool, bool)</c> (0x50BB70).</summary>
        public void SetLookFlag(CEntity entity, bool likeUnused, bool arg2)
        {
            if (IsValid && IsValidEntity(entity))
                _SetLookFlagEntity((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress, likeUnused, arg2);
        }

        /// <summary><c>CPed::SetLookFlag(float, bool, bool)</c> (0x50BC40).</summary>
        public void SetLookFlag(float lookHeading, bool likeUnused, bool arg2)
        {
            if (IsValid && IsFinite(lookHeading))
                _SetLookFlagHeading((IntPtr)BaseAddress, lookHeading, likeUnused, arg2);
        }

        /// <summary><c>CPed::ClearLookFlag</c> (0x50B9C0).</summary>
        public void ClearLookFlag()
        {
            if (IsValid) _ClearLookFlag((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::SetAimFlag(CEntity*)</c> (0x50B510).</summary>
        public void SetAimFlag(CEntity aimingTo)
        {
            if (IsValid && IsValidEntity(aimingTo))
                _SetAimFlagEntity((IntPtr)BaseAddress, (IntPtr)aimingTo.BaseAddress);
        }

        /// <summary><c>CPed::SetAimFlag(float)</c> (0x50B5B0).</summary>
        public void SetAimFlag(float heading)
        {
            if (IsValid && IsFinite(heading))
                _SetAimFlagHeading((IntPtr)BaseAddress, heading);
        }

        /// <summary><c>CPed::ClearAimFlag</c> (0x50B4A0).</summary>
        public void ClearAimFlag()
        {
            if (IsValid) _ClearAimFlag((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::SetFlee(CEntity*, int)</c> (0x4FB820).</summary>
        public void SetFlee(CEntity entity, int duration)
        {
            if (IsValid && IsValidEntity(entity))
                _SetFleeEntity((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress, duration);
        }

        /// <summary><c>CPed::SetFlee(CVector2D const&amp;, int)</c> (0x4FBA90).</summary>
        public void SetFlee(ref CVector2D position, int duration)
        {
            if (IsValid) _SetFleePos((IntPtr)BaseAddress, ref position, duration);
        }

        /// <summary>
        /// <c>CPed::AddWeaponModel</c> (0x4FFE40): streams and attaches the weapon model.
        /// The model index must be inside <c>CModelInfo</c>.
        /// </summary>
        public void AddWeaponModel(int modelIndex)
        {
            if (!IsValid || modelIndex < 0 || modelIndex >= CModelInfo.ModelInfoCount)
                return;
            _AddWeaponModel((IntPtr)BaseAddress, modelIndex);
        }

        /// <summary><c>CPed::GiveDelayedWeapon</c> (0x4FFC30).</summary>
        public void GiveDelayedWeapon(eWeaponType weaponType, uint ammo)
        {
            if (IsValid && (uint)weaponType <= LastRealWeaponType)
                _GiveDelayedWeapon((IntPtr)BaseAddress, weaponType, ammo);
        }

        /// <summary><c>CPed::GrantAmmo</c> (0x4FF840).</summary>
        public void GrantAmmo(eWeaponType weaponType, uint ammo)
        {
            if (IsValid && (uint)weaponType <= LastRealWeaponType)
                _GrantAmmo((IntPtr)BaseAddress, weaponType, ammo);
        }

        /// <summary><c>CPed::SetAmmo</c> (0x4FF780).</summary>
        public void SetAmmo(eWeaponType weaponType, uint ammo)
        {
            if (IsValid && (uint)weaponType <= LastRealWeaponType)
                _SetAmmo((IntPtr)BaseAddress, weaponType, ammo);
        }

        /// <summary><c>CPed::GetWeaponSlot</c> (0x4FFA10); returns -1 for an invalid ped or weapon.</summary>
        public int GetWeaponSlot(eWeaponType weaponType)
        {
            if (!IsValid || (uint)weaponType > LastRealWeaponType)
                return -1;
            return _GetWeaponSlot((IntPtr)BaseAddress, weaponType);
        }

        /// <summary><c>CPed::SetCurrentWeapon(eWeaponType)</c> (0x4FF8E0).</summary>
        public void SetCurrentWeapon(eWeaponType weaponType)
        {
            if (IsValid && (uint)weaponType <= LastRealWeaponType)
                _SetCurrentWeaponType((IntPtr)BaseAddress, weaponType);
        }

        /// <summary>
        /// <c>CPed::SetCurrentWeapon(int slot)</c> (0x4FF900). <c>-1</c> is accepted by the
        /// native (it clears the current weapon), as are slots <c>0..9</c>.
        /// </summary>
        public void SetCurrentWeapon(int slot)
        {
            if (IsValid && slot >= -1 && slot < WeaponSlots)
                _SetCurrentWeaponSlot((IntPtr)BaseAddress, slot);
        }

        /// <summary>
        /// <c>CPed::InflictDamage</c> (0x525B20). <paramref name="pieceType"/> is the native
        /// <c>ePedPieceTypes</c> value (4-byte enum; plugin-sdk VC leaves the enum empty).
        /// </summary>
        public void InflictDamage(IntPtr attacker, eWeaponType weaponType, float damage, int pieceType, byte flags)
        {
            if (!IsValid || !IsFinite(damage) || (uint)weaponType > LastWeaponType)
                return;
            if (attacker != IntPtr.Zero && !Memory.IsValidObject(attacker.ToInt32()))
                return;
            _InflictDamage((IntPtr)BaseAddress, attacker, weaponType, damage, pieceType, flags);
        }

        /// <summary>Convenience overload of <see cref="InflictDamage(IntPtr, eWeaponType, float, int, byte)"/>.</summary>
        public void InflictDamage(CEntity attacker, eWeaponType weaponType, float damage, int pieceType, byte flags)
        {
            InflictDamage(attacker != null ? (IntPtr)attacker.BaseAddress : IntPtr.Zero,
                weaponType, damage, pieceType, flags);
        }

        /// <summary><c>CPed::ClearWeapons</c> (0x4FF740).</summary>
        public void ClearWeapons()
        {
            if (IsValid) _ClearWeapons((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::Dress</c> (0x4EEFD0).</summary>
        public void Dress()
        {
            if (IsValid) _Dress((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::Undress</c> (0x4EF030): <paramref name="modelName"/> is passed as ANSI.</summary>
        public void Undress(string modelName)
        {
            if (!IsValid || string.IsNullOrEmpty(modelName))
                return;
            _Undress((IntPtr)BaseAddress, modelName);
        }

        /// <summary><c>CPed::AttachPedToEntity</c> (0x4EF490); returns null for an invalid call.</summary>
        public CEntity AttachPedToEntity(CEntity entity, float offsetX, float offsetY, float offsetZ,
            ushort position, float angle, eWeaponType weaponType)
        {
            if (!IsValid || !IsValidEntity(entity) || !IsFinite(angle) ||
                !IsFinite(offsetX) || !IsFinite(offsetY) || !IsFinite(offsetZ) ||
                (uint)weaponType > LastWeaponType)
                return null;

            IntPtr ptr = _AttachPedToEntity((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress,
                offsetX, offsetY, offsetZ, position, angle, weaponType);
            if (ptr == IntPtr.Zero || !CEntity.IsValidAddress(ptr.ToInt32()))
                return null;
            return new CEntity(ptr);
        }

        /// <summary><c>CPed::DettachPedFromEntity</c> (0x4EF370).</summary>
        public void DettachPedFromEntity()
        {
            if (IsValid) _DettachPedFromEntity((IntPtr)BaseAddress);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PedThisPositionAttachedFn(IntPtr _this);

        /// <summary><c>CPed::PositionAttachedPed</c> (0x4EF0A0): recomputes the ped transform from the attached entity.</summary>
        public void PositionAttachedPed()
        {
            if (!IsValid)
                return;
            Memory.CallFunction<_PedThisPositionAttachedFn>(0x4EF0A0)((IntPtr)BaseAddress);
        }

        /// <summary>
        /// <c>CPed::m_pAttachedTo</c> (0x5A0) as a validated <see cref="CEntity"/>, or null when
        /// the ped is not attached (or the stored pointer is unreadable).
        /// </summary>
        public CEntity AttachedTo
        {
            get
            {
                if (!IsValid)
                    return null;
                int pointer = pAttachedTo;
                if (pointer == 0 || !CEntity.IsValidAddress(pointer))
                    return null;
                return new CEntity((IntPtr)pointer);
            }
        }

        /// <summary><c>CPed::PositionPedOutOfCollision</c> (0x511B10).</summary>
        public bool PositionPedOutOfCollision()
        {
            return IsValid && _PositionPedOutOfCollision((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::PlacePedOnDryLand</c> (0x5256A0).</summary>
        public bool PlacePedOnDryLand()
        {
            return IsValid && _PlacePedOnDryLand((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::IsPedShootable</c> (0x501930).</summary>
        public bool IsPedShootable()
        {
            return IsValid && _IsPedShootable((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::IsGangMember</c> (0x4F4910).</summary>
        public bool IsGangMember()
        {
            return IsValid && _IsGangMember((IntPtr)BaseAddress);
        }

        /// <summary><c>CPed::GetNearestDoor</c> (0x5160E0); returns -1 for an invalid call.</summary>
        public int GetNearestDoor(CVehicle vehicle, ref CVector position)
        {
            if (!IsValid || !IsValidVehicle(vehicle))
                return -1;
            return _GetNearestDoor((IntPtr)BaseAddress, (IntPtr)vehicle.BaseAddress, ref position);
        }

        /// <summary><c>CPed::KillPedWithCar</c> (0x523CD0).</summary>
        public void KillPedWithCar(CVehicle vehicle, float damage)
        {
            if (IsValid && IsValidVehicle(vehicle) && IsFinite(damage))
                _KillPedWithCar((IntPtr)BaseAddress, (IntPtr)vehicle.BaseAddress, damage);
        }

        /// <summary><c>CPed::WarpPedIntoCar</c> (0x4EF8B0).</summary>
        public void WarpPedIntoCar(CVehicle vehicle)
        {
            if (IsValid && IsValidVehicle(vehicle))
                _WarpPedIntoCar((IntPtr)BaseAddress, (IntPtr)vehicle.BaseAddress);
        }

        // --- Typed ped flags (CPed::bfFlagsA..M, 0x14C..0x158) ---

        private const int PedFlagsOffset = 0x14C;

        private bool GetPedFlag(int bit)
        {
            if (!IsValid)
                return false;
            return Memory.ReadBit(BaseAddress + PedFlagsOffset + (bit >> 3), (byte)(bit & 7));
        }

        private void SetPedFlag(int bit, bool value)
        {
            if (!IsValid)
                return;
            Memory.WriteBit(BaseAddress + PedFlagsOffset + (bit >> 3), (byte)(bit & 7), value);
        }

        public bool IsStanding { get => GetPedFlag(0); set => SetPedFlag(0, value); }
        public bool WasStanding { get => GetPedFlag(1); set => SetPedFlag(1, value); }
        public bool IsPointingGunAt { get => GetPedFlag(3); set => SetPedFlag(3, value); }
        public bool IsLooking { get => GetPedFlag(4); set => SetPedFlag(4, value); }
        public bool IsRestoringLook { get => GetPedFlag(6); set => SetPedFlag(6, value); }
        public bool IsAimingGun { get => GetPedFlag(7); set => SetPedFlag(7, value); }
        public bool IsRestoringGun { get => GetPedFlag(8); set => SetPedFlag(8, value); }
        public bool CanPointGunAtTarget { get => GetPedFlag(9); set => SetPedFlag(9, value); }
        public bool IsTalking { get => GetPedFlag(10); set => SetPedFlag(10, value); }
        public bool IsInAir { get => GetPedFlag(11); set => SetPedFlag(11, value); }
        public bool IsLanding { get => GetPedFlag(12); set => SetPedFlag(12, value); }
        public bool IsRunning { get => GetPedFlag(13); set => SetPedFlag(13, value); }
        public bool CanPedEnterSeekedCar { get => GetPedFlag(16); set => SetPedFlag(16, value); }
        public bool RespondsToThreats { get => GetPedFlag(17); set => SetPedFlag(17, value); }
        public bool RenderPedInCar { get => GetPedFlag(18); set => SetPedFlag(18, value); }
        public bool UpdateAnimHeading { get => GetPedFlag(20); set => SetPedFlag(20, value); }
        public bool RemoveHead { get => GetPedFlag(21); set => SetPedFlag(21, value); }
        public bool IsFiringWeapon { get => GetPedFlag(22); set => SetPedFlag(22, value); }
        public bool IsBleeding { get => GetPedFlag(26); set => SetPedFlag(26, value); }
        public bool StopAndShoot { get => GetPedFlag(27); set => SetPedFlag(27, value); }
        public bool IsPedDieAnimPlaying { get => GetPedFlag(28); set => SetPedFlag(28, value); }
        public bool HasObjectiveCompleted { get => GetPedFlag(31); set => SetPedFlag(31, value); }
        public bool StaysInSamePlace { get => GetPedFlag(32); set => SetPedFlag(32, value); }
        public bool BeingChasedByPolice { get => GetPedFlag(33); set => SetPedFlag(33, value); }
        public bool NotAllowedToDuck { get => GetPedFlag(34); set => SetPedFlag(34, value); }
        public bool CrouchWhenShooting { get => GetPedFlag(35); set => SetPedFlag(35, value); }
        public bool IsDucking { get => GetPedFlag(36); set => SetPedFlag(36, value); }
        public bool GetUpAnimStarted { get => GetPedFlag(37); set => SetPedFlag(37, value); }
        public bool DoBloodyFootprints { get => GetPedFlag(38); set => SetPedFlag(38, value); }
        public bool IsBeingJacked { get => GetPedFlag(54); set => SetPedFlag(54, value); }
        public bool FadeOut { get => GetPedFlag(55); set => SetPedFlag(55, value); }
        public bool HasClearObjectiveFlag { get => GetPedFlag(59); set => SetPedFlag(59, value); }
        public bool TryingToReachDryLand { get => GetPedFlag(60); set => SetPedFlag(60, value); }
        public bool ShakeFist { get => GetPedFlag(64); set => SetPedFlag(64, value); }
        public bool NoCriticalHits { get => GetPedFlag(65); set => SetPedFlag(65, value); }
        public bool HasAlreadyBeenRecorded { get => GetPedFlag(67); set => SetPedFlag(67, value); }
        public bool IsFallenDown { get => GetPedFlag(68); set => SetPedFlag(68, value); }
        public bool UpdateMatricesRequired { get => GetPedFlag(69); set => SetPedFlag(69, value); }
        public bool IsMiamiViceCop { get => GetPedFlag(77); set => SetPedFlag(77, value); }
        public bool MoneyHasBeenGivenByScript { get => GetPedFlag(78); set => SetPedFlag(78, value); }
        public bool HasBeenPhotographed { get => GetPedFlag(79); set => SetPedFlag(79, value); }
        public bool IsDrowning { get => GetPedFlag(80); set => SetPedFlag(80, value); }
        public bool DrownsInWater { get => GetPedFlag(81); set => SetPedFlag(81, value); }
        public bool StayBehindIfLeaderTooFar { get => GetPedFlag(82); set => SetPedFlag(82, value); }
        public bool UsingExitCarTimer { get => GetPedFlag(83); set => SetPedFlag(83, value); }
        public bool IsPlayerFriend { get => GetPedFlag(84); set => SetPedFlag(84, value); }
        public bool KnockedUpIntoAir { get => GetPedFlag(85); set => SetPedFlag(85, value); }
        public bool DeadPedInFrontOfCar { get => GetPedFlag(86); set => SetPedFlag(86, value); }
        public bool StaysInCarOnJack { get => GetPedFlag(87); set => SetPedFlag(87, value); }
        public bool DoomAim { get => GetPedFlag(89); set => SetPedFlag(89, value); }
        public bool CanBeShotInVehicle { get => GetPedFlag(90); set => SetPedFlag(90, value); }
        public bool CrouchWhenScared { get => GetPedFlag(97); set => SetPedFlag(97, value); }
        public bool WasSetOutOfCollision { get => GetPedFlag(102); set => SetPedFlag(102, value); }
        public bool GangMemberReturnsFire { get => GetPedFlag(103); set => SetPedFlag(103, value); }

        // --- Typed path node accessors (CPed::m_pNextPathNode / m_pLastPathNode, 0x338/0x33C) ---

        /// <summary>
        /// <c>CPed::m_pNextPathNode</c> as a value, or null when the pointer is null or unreadable.
        /// </summary>
        public CPathNode? NextPathNode
        {
            get
            {
                if (!IsValid)
                    return null;
                int pointer = pNextPathNode;
                if (pointer == 0 || !Memory.IsValidPointer(pointer, (int)CPathNode._Size, 1))
                    return null;
                return Memory.ReadStruct<CPathNode>(pointer);
            }
        }

        /// <summary>
        /// <c>CPed::m_pLastPathNode</c> as a value, or null when the pointer is null or unreadable.
        /// </summary>
        public CPathNode? LastPathNode
        {
            get
            {
                if (!IsValid)
                    return null;
                int pointer = pLastPathNode;
                if (pointer == 0 || !Memory.IsValidPointer(pointer, (int)CPathNode._Size, 1))
                    return null;
                return Memory.ReadStruct<CPathNode>(pointer);
            }
        }

        /// <summary>Inline path node state <c>m_aPathNodeStates[index]</c> (0x290, 0..7).</summary>
        public CPathNode GetPathNodeState(int index)
        {
            if (index < 0 || index >= 8)
                throw new ArgumentOutOfRangeException(nameof(index), "0..7");
            if (!IsValid)
                return default(CPathNode);
            return Memory.ReadStruct<CPathNode>(BaseAddress + 0x290 + index * (int)CPathNode._Size);
        }
    }
}
