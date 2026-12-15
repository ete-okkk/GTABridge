using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CPlayerPed wrapper (Vice City 1.0 EN). Extends CPed (size 0x6D8). Offsets verified against plugin-sdk (CPlayerPed.h) and method addresses against CPlayerPed.cpp (10en).</summary>
    public partial class CPlayerPed : CPed
    {
        public CPlayerPed(IntPtr address) : base(address) { }

        public CPlayerPed(int address) : base((IntPtr)address) { }

        // --- Field offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_pWantedOffset = 0x5F4;
        private const int m_pArrestingCopOffset = 0x5F8;
        private const int m_fMoveSpeedOffset = 0x5FC;
        private const int m_fCurrentStaminaOffset = 0x600;
        private const int m_fMaxStaminaOffset = 0x604;
        private const int m_fStaminaProgressOffset = 0x608;
        private const int m_nSelectedWepSlotOffset = 0x60C;
        private const int m_bStoppedMovingOffset = 0x60D;
        private const int m_bShouldEvadeOffset = 0x60E;
        private const int m_nStandStillTimerOffset = 0x610;
        private const int m_nShotDelayOffset = 0x614;
        private const int m_fAttackButtonCounterOffset = 0x618;
        private const int m_bHaveTargetSelectedOffset = 0x61C;
        private const int m_pEvadingFromOffset = 0x620;
        private const int m_nTargettableObjectsOffset = 0x624;   // int[4]
        private const int m_nAdrenalineEndTimeOffset = 0x634;
        private const int m_nDrunkennessOffset = 0x638;
        private const int m_nFadeDrunkennessOffset = 0x639;
        private const int m_nDrunkCountdownOffset = 0x63A;
        private const int m_bAdrenalineOffset = 0x63B;
        private const int m_bHasLockOnTargetOffset = 0x63C;
        // reVC: m_bCanBeDamaged (MakePlayerSafe toggles it and InflictDamage/SetDie return early
        // for the player while it is false). plugin-sdk labels this same byte m_bDrunkVisualsWearOff.
        private const int m_bCanBeDamagedOffset = 0x63D;
        private const int m_checkPlayerFlagOffset = 0x63E;
        private const int m_vecSafePosOffset = 0x640;            // CVector[6]
        private const int m_pPedAtSafePosOffset = 0x688;         // CPed*[6]
        private const int m_pCheckPlayersOffset = 0x6A0;         // CPlayerPed*[6]
        private const int m_nCheckPlayersIndexOffset = 0x6B8;
        private const int m_fWalkAngleOffset = 0x6BC;
        private const int m_fFPSMoveHeadingOffset = 0x6C0;
        private const int m_pMinigunTopAtomicOffset = 0x6C4;
        private const int m_fGunSpinSpeedOffset = 0x6C8;
        private const int m_fGunSpinAngleOffset = 0x6CC;
        private const int m_nPadDownPressedInMillisecondsOffset = 0x6D0;
        private const int m_nPadUpPressedInMillisecondsOffset = 0x6D4;

        // --- Method addresses (VC 1.0 EN) ---
        private const int ClearAdrenalineAddr = 0x531CC0;
        private const int ClearWeaponTargetAddr = 0x533B30;
        private const int GetPlayerInfoForThisPlayerPedAddr = 0x531D40;
        private const int SetInitialStateAddr = 0x5381F0;
        private const int SetWantedLevelAddr = 0x532090;
        private const int SetWantedLevelNoDropAddr = 0x532070;
        private const int GetWantedLevelAddr = 0x599B20;
        private const int MakeChangesForNewWeaponTypeAddr = 0x534450;
        private const int MakeChangesForNewWeaponSlotAddr = 0x534580;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIntFn(IntPtr _this, int value);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisWeaponTypeFn(IntPtr _this, eWeaponType weaponType);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _ThisRetIntFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisRetPtrFn(IntPtr _this);

        private static _ThisVoidFn _ClearAdrenalineStorage;
        private static _ThisVoidFn _ClearAdrenaline =>
            _ClearAdrenalineStorage ?? (_ClearAdrenalineStorage = Memory.CallFunction<_ThisVoidFn>(ClearAdrenalineAddr));
        private static _ThisVoidFn _ClearWeaponTargetStorage;
        private static _ThisVoidFn _ClearWeaponTarget =>
            _ClearWeaponTargetStorage ?? (_ClearWeaponTargetStorage = Memory.CallFunction<_ThisVoidFn>(ClearWeaponTargetAddr));
        private static _ThisRetPtrFn _GetPlayerInfoForThisPlayerPedStorage;
        private static _ThisRetPtrFn _GetPlayerInfoForThisPlayerPed =>
            _GetPlayerInfoForThisPlayerPedStorage ?? (_GetPlayerInfoForThisPlayerPedStorage = Memory.CallFunction<_ThisRetPtrFn>(GetPlayerInfoForThisPlayerPedAddr));
        private static _ThisVoidFn _SetInitialStateStorage;
        private static _ThisVoidFn _SetInitialState =>
            _SetInitialStateStorage ?? (_SetInitialStateStorage = Memory.CallFunction<_ThisVoidFn>(SetInitialStateAddr));
        private static _ThisIntFn _SetWantedLevelStorage;
        private static _ThisIntFn _SetWantedLevel =>
            _SetWantedLevelStorage ?? (_SetWantedLevelStorage = Memory.CallFunction<_ThisIntFn>(SetWantedLevelAddr));
        private static _ThisIntFn _SetWantedLevelNoDropStorage;
        private static _ThisIntFn _SetWantedLevelNoDrop =>
            _SetWantedLevelNoDropStorage ?? (_SetWantedLevelNoDropStorage = Memory.CallFunction<_ThisIntFn>(SetWantedLevelNoDropAddr));
        private static _ThisRetIntFn _GetWantedLevelStorage;
        private static _ThisRetIntFn _GetWantedLevel =>
            _GetWantedLevelStorage ?? (_GetWantedLevelStorage = Memory.CallFunction<_ThisRetIntFn>(GetWantedLevelAddr));
        private static _ThisWeaponTypeFn _MakeChangesForNewWeaponTypeStorage;
        private static _ThisWeaponTypeFn _MakeChangesForNewWeaponType =>
            _MakeChangesForNewWeaponTypeStorage ?? (_MakeChangesForNewWeaponTypeStorage = Memory.CallFunction<_ThisWeaponTypeFn>(MakeChangesForNewWeaponTypeAddr));
        private static _ThisIntFn _MakeChangesForNewWeaponSlotStorage;
        private static _ThisIntFn _MakeChangesForNewWeaponSlot =>
            _MakeChangesForNewWeaponSlotStorage ?? (_MakeChangesForNewWeaponSlotStorage = Memory.CallFunction<_ThisIntFn>(MakeChangesForNewWeaponSlotAddr));

        // --- Field properties ---

        /// <summary>Player wanted level manager.</summary>
        public CWanted Wanted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int p = Memory.ReadInt32(BaseAddress + m_pWantedOffset);
                return p != 0 ? new CWanted(p) : null;
            }
        }

        /// <summary>Cop that is arresting the player.</summary>
        public CPed ArrestingCop
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CPed((IntPtr)Memory.ReadInt32(BaseAddress + m_pArrestingCopOffset));
        }

        /// <summary>Current movement speed.</summary>
        public new float MoveSpeed
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fMoveSpeedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fMoveSpeedOffset, value);
        }

        /// <summary>Current stamina.</summary>
        public float CurrentStamina
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fCurrentStaminaOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fCurrentStaminaOffset, value);
        }

        /// <summary>Maximum stamina.</summary>
        public float MaxStamina
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fMaxStaminaOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fMaxStaminaOffset, value);
        }

        /// <summary>Stamina progress (0.0 - 1.0).</summary>
        public float StaminaProgress
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fStaminaProgressOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fStaminaProgressOffset, value);
        }

        /// <summary>Selected weapon slot (0-9).</summary>
        public byte SelectedWepSlot
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nSelectedWepSlotOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nSelectedWepSlotOffset, value);
        }

        /// <summary>Has the player stopped moving?</summary>
        public bool StoppedMoving
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bStoppedMovingOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bStoppedMovingOffset, value);
        }

        /// <summary>Should the player evade?</summary>
        public bool ShouldEvade
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bShouldEvadeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bShouldEvadeOffset, value);
        }

        /// <summary>Stand-still timer (ms).</summary>
        public uint StandStillTimer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nStandStillTimerOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nStandStillTimerOffset, value);
        }

        /// <summary>Fire delay.</summary>
        public int ShotDelay
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nShotDelayOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nShotDelayOffset, value);
        }

        /// <summary>Attack button counter (melee combos).</summary>
        public float AttackButtonCounter
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fAttackButtonCounterOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fAttackButtonCounterOffset, value);
        }

        /// <summary>Does it have a target selected?</summary>
        public bool HaveTargetSelected
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bHaveTargetSelectedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bHaveTargetSelectedOffset, value);
        }

        /// <summary>Entity the player is escaping from.</summary>
        public CEntity EvadingFrom
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CEntity((IntPtr)Memory.ReadInt32(BaseAddress + m_pEvadingFromOffset));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pEvadingFromOffset, value?.BaseAddress ?? 0);
        }

        /// <summary>Adrenaline active.</summary>
        public bool Adrenaline
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bAdrenalineOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bAdrenalineOffset, value);
        }

        /// <summary>Adrenaline end (ms).</summary>
        public uint AdrenalineEndTime
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nAdrenalineEndTimeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nAdrenalineEndTimeOffset, value);
        }

        /// <summary>
        /// False while the player cannot take damage (reVC: <c>m_bCanBeDamaged</c>). It is the
        /// gate <c>CPed::InflictDamage</c> and <c>CPed::SetDie</c> check for the player, so it
        /// blocks every damage source (bullets, fire, explosions, collisions, falls, drowning)
        /// without touching the input, the proof flags or the wanted level.
        ///
        /// <para>
        /// The script opcode <c>SET_PLAYER_CONTROL 0</c> (<c>CPlayerInfo::MakePlayerSafe</c>) sets
        /// it to false along with the five proofs and <c>bOnlyDamagedByPlayer</c>; this field is
        /// the piece that actually prevents the death. plugin-sdk names this byte
        /// <c>m_bDrunkVisualsWearOff</c>, but the game reads it as the damage gate (reVC).
        /// </para>
        /// </summary>
        public bool CanBeDamaged
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bCanBeDamagedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bCanBeDamagedOffset, value);
        }

        /// <summary>Drunkenness level (0-255).</summary>
        public byte Drunkenness
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nDrunkennessOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nDrunkennessOffset, value);
        }

        /// <summary>Angle between the heading and the walking direction.</summary>
        public float WalkAngle
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fWalkAngleOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fWalkAngleOffset, value);
        }

        /// <summary>First-person movement heading.</summary>
        public float FPSMoveHeading
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fFPSMoveHeadingOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fFPSMoveHeadingOffset, value);
        }

        /// <summary>Gets a targettable object by index (0..3).</summary>
        public int GetTargettableObject(int index)
        {
            if (index < 0 || index >= 4) throw new ArgumentOutOfRangeException(nameof(index), "0..3");
            return Memory.ReadInt32(BaseAddress + m_nTargettableObjectsOffset + index * 4);
        }

        /// <summary>Gets a safe position (0..5).</summary>
        public CVector GetSafePos(int index)
        {
            if (index < 0 || index >= 6) throw new ArgumentOutOfRangeException(nameof(index), "0..5");
            return Memory.ReadVector(BaseAddress + m_vecSafePosOffset + index * 12);
        }

        /// <summary>
        /// CPlayerInfo of player 1 (<c>CWorld::Players[0]</c>). In Vice City the main
        /// player is always index 0; <see cref="GetPlayerInfo"/> does the same but
        /// by calling the native function.
        /// </summary>
        public CPlayerInfo PlayerInfo
        {
            get { return CPlayerInfo.Player1; }
        }

        /// <summary>Player 1 money (shortcut for <c>CWorld::Players[0].Money</c>).</summary>
        public int Money
        {
            get { return CPlayerInfo.Player1.Money; }
            set { CPlayerInfo.Player1.Money = value; }
        }

        // --- Methods ---

        /// <summary>Gets the CPlayerInfo of this CPlayerPed.</summary>
        public CPlayerInfo GetPlayerInfo()
        {
            if (!IsValid) return null;
            IntPtr ptr = _GetPlayerInfoForThisPlayerPed((IntPtr)BaseAddress);
            return ptr != IntPtr.Zero ? new CPlayerInfo(ptr) : null;
        }

        /// <summary>Sets the wanted level (with automatic decay).</summary>
        public void SetWantedLevel(int level) => _SetWantedLevel((IntPtr)BaseAddress, level);

        /// <summary>Sets the wanted level (without automatic drop).</summary>
        public void SetWantedLevelNoDrop(int level) => _SetWantedLevelNoDrop((IntPtr)BaseAddress, level);

        /// <summary>Gets the current wanted level.</summary>
        public int GetWantedLevel() => _GetWantedLevel((IntPtr)BaseAddress);

        /// <summary>Clears the adrenaline effect.</summary>
        public void ClearAdrenaline() => _ClearAdrenaline((IntPtr)BaseAddress);

        /// <summary>Clears the weapon target.</summary>
        public void ClearWeaponTarget() => _ClearWeaponTarget((IntPtr)BaseAddress);

        /// <summary>Initial state of the player.</summary>
        public void SetInitialState() => _SetInitialState((IntPtr)BaseAddress);

        /// <summary>Applies the changes for a new weapon type.</summary>
        public void MakeChangesForNewWeapon(eWeaponType weaponType) => _MakeChangesForNewWeaponType((IntPtr)BaseAddress, weaponType);

        /// <summary>Applies changes for a new weapon slot.</summary>
        public void MakeChangesForNewWeaponSlot(int weaponSlot) => _MakeChangesForNewWeaponSlot((IntPtr)BaseAddress, weaponSlot);
    }
}
