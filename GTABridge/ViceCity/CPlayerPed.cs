using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPlayerPed wrapper (Vice City 1.0 EN). Extiende CPed (tamaño 0x6D8).
    /// Offsets verificados contra plugin-sdk (CPlayerPed.h) y direcciones de
    /// métodos contra CPlayerPed.cpp (10en).
    /// </summary>
    public class CPlayerPed : CPed
    {
        public CPlayerPed(IntPtr address) : base(address) { }

        public CPlayerPed(int address) : base((IntPtr)address) { }

        // --- Offsets de campos (VALIDATE_OFFSET, VC 1.0 EN) ---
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
        private const int m_bDrunkVisualsWearOffOffset = 0x63D;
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

        // --- Direcciones de métodos (VC 1.0 EN) ---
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

        private static readonly _ThisVoidFn _ClearAdrenaline = Memory.CallFunction<_ThisVoidFn>(ClearAdrenalineAddr);
        private static readonly _ThisVoidFn _ClearWeaponTarget = Memory.CallFunction<_ThisVoidFn>(ClearWeaponTargetAddr);
        private static readonly _ThisRetPtrFn _GetPlayerInfoForThisPlayerPed = Memory.CallFunction<_ThisRetPtrFn>(GetPlayerInfoForThisPlayerPedAddr);
        private static readonly _ThisVoidFn _SetInitialState = Memory.CallFunction<_ThisVoidFn>(SetInitialStateAddr);
        private static readonly _ThisIntFn _SetWantedLevel = Memory.CallFunction<_ThisIntFn>(SetWantedLevelAddr);
        private static readonly _ThisIntFn _SetWantedLevelNoDrop = Memory.CallFunction<_ThisIntFn>(SetWantedLevelNoDropAddr);
        private static readonly _ThisRetIntFn _GetWantedLevel = Memory.CallFunction<_ThisRetIntFn>(GetWantedLevelAddr);
        private static readonly _ThisWeaponTypeFn _MakeChangesForNewWeaponType = Memory.CallFunction<_ThisWeaponTypeFn>(MakeChangesForNewWeaponTypeAddr);
        private static readonly _ThisIntFn _MakeChangesForNewWeaponSlot = Memory.CallFunction<_ThisIntFn>(MakeChangesForNewWeaponSlotAddr);

        // --- Propiedades de campos ---

        /// <summary>Gestor de nivel de búsqueda del jugador.</summary>
        public CWanted Wanted
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int p = Memory.ReadInt32(BaseAddress + m_pWantedOffset);
                return p != 0 ? new CWanted(p) : null;
            }
        }

        /// <summary>Policía que está arrestando al jugador.</summary>
        public CPed ArrestingCop
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CPed((IntPtr)Memory.ReadInt32(BaseAddress + m_pArrestingCopOffset));
        }

        /// <summary>Velocidad de movimiento actual.</summary>
        public new float MoveSpeed
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fMoveSpeedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fMoveSpeedOffset, value);
        }

        /// <summary>Estamina actual.</summary>
        public float CurrentStamina
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fCurrentStaminaOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fCurrentStaminaOffset, value);
        }

        /// <summary>Estamina máxima.</summary>
        public float MaxStamina
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fMaxStaminaOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fMaxStaminaOffset, value);
        }

        /// <summary>Progreso de estamina (0.0 - 1.0).</summary>
        public float StaminaProgress
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fStaminaProgressOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fStaminaProgressOffset, value);
        }

        /// <summary>Slot de arma seleccionado (0-9).</summary>
        public byte SelectedWepSlot
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nSelectedWepSlotOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nSelectedWepSlotOffset, value);
        }

        /// <summary>¿El jugador se ha detenido?</summary>
        public bool StoppedMoving
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bStoppedMovingOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bStoppedMovingOffset, value);
        }

        /// <summary>¿El jugador debe evadir?</summary>
        public bool ShouldEvade
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bShouldEvadeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bShouldEvadeOffset, value);
        }

        /// <summary>Temporizador de "quieto" (ms).</summary>
        public uint StandStillTimer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nStandStillTimerOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nStandStillTimerOffset, value);
        }

        /// <summary>Retardo de disparo.</summary>
        public int ShotDelay
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nShotDelayOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nShotDelayOffset, value);
        }

        /// <summary>Contador del botón de ataque (combos cuerpo a cuerpo).</summary>
        public float AttackButtonCounter
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fAttackButtonCounterOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fAttackButtonCounterOffset, value);
        }

        /// <summary>¿Tiene objetivo seleccionado?</summary>
        public bool HaveTargetSelected
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bHaveTargetSelectedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bHaveTargetSelectedOffset, value);
        }

        /// <summary>Entidad de la que el jugador escapa.</summary>
        public CEntity EvadingFrom
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => new CEntity((IntPtr)Memory.ReadInt32(BaseAddress + m_pEvadingFromOffset));
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pEvadingFromOffset, value?.BaseAddress ?? 0);
        }

        /// <summary>Adrenalina activa.</summary>
        public bool Adrenaline
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bAdrenalineOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bAdrenalineOffset, value);
        }

        /// <summary>Fin de la adrenalina (ms).</summary>
        public uint AdrenalineEndTime
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nAdrenalineEndTimeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nAdrenalineEndTimeOffset, value);
        }

        /// <summary>Nivel de embriaguez (0-255).</summary>
        public byte Drunkenness
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nDrunkennessOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nDrunkennessOffset, value);
        }

        /// <summary>Ángulo entre el rumbo y la dirección de caminar.</summary>
        public float WalkAngle
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fWalkAngleOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fWalkAngleOffset, value);
        }

        /// <summary>Rumbo de movimiento en primera persona.</summary>
        public float FPSMoveHeading
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fFPSMoveHeadingOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fFPSMoveHeadingOffset, value);
        }

        /// <summary>Obtiene un objeto objetivo por índice (0..3).</summary>
        public int GetTargettableObject(int index)
        {
            if (index < 0 || index >= 4) throw new ArgumentOutOfRangeException(nameof(index), "0..3");
            return Memory.ReadInt32(BaseAddress + m_nTargettableObjectsOffset + index * 4);
        }

        /// <summary>Obtiene una posición segura (0..5).</summary>
        public CVector GetSafePos(int index)
        {
            if (index < 0 || index >= 6) throw new ArgumentOutOfRangeException(nameof(index), "0..5");
            return Memory.ReadVector(BaseAddress + m_vecSafePosOffset + index * 12);
        }

        /// <summary>
        /// CPlayerInfo del jugador 1 (<c>CWorld::Players[0]</c>). En Vice City el jugador
        /// principal es siempre el índice 0; <see cref="GetPlayerInfo"/> hace lo mismo pero
        /// llamando a la función nativa.
        /// </summary>
        public CPlayerInfo PlayerInfo
        {
            get { return CPlayerInfo.Player1; }
        }

        /// <summary>Dinero del jugador 1 (atajo de <c>CWorld::Players[0].Money</c>).</summary>
        public int Money
        {
            get { return CPlayerInfo.Player1.Money; }
            set { CPlayerInfo.Player1.Money = value; }
        }

        // --- Métodos ---

        /// <summary>Obtiene el CPlayerInfo de este CPlayerPed.</summary>
        public CPlayerInfo GetPlayerInfo()
        {
            IntPtr ptr = _GetPlayerInfoForThisPlayerPed((IntPtr)BaseAddress);
            return ptr != IntPtr.Zero ? new CPlayerInfo(ptr) : null;
        }

        /// <summary>Fija el nivel de búsqueda (con bajada automática).</summary>
        public void SetWantedLevel(int level) => _SetWantedLevel((IntPtr)BaseAddress, level);

        /// <summary>Fija el nivel de búsqueda (sin bajada automática).</summary>
        public void SetWantedLevelNoDrop(int level) => _SetWantedLevelNoDrop((IntPtr)BaseAddress, level);

        /// <summary>Obtiene el nivel de búsqueda actual.</summary>
        public int GetWantedLevel() => _GetWantedLevel((IntPtr)BaseAddress);

        /// <summary>Limpia el efecto de adrenalina.</summary>
        public void ClearAdrenaline() => _ClearAdrenaline((IntPtr)BaseAddress);

        /// <summary>Limpia el objetivo de arma.</summary>
        public void ClearWeaponTarget() => _ClearWeaponTarget((IntPtr)BaseAddress);

        /// <summary>Estado inicial del jugador.</summary>
        public void SetInitialState() => _SetInitialState((IntPtr)BaseAddress);

        /// <summary>Aplica cambios para un nuevo tipo de arma.</summary>
        public void MakeChangesForNewWeapon(eWeaponType weaponType) => _MakeChangesForNewWeaponType((IntPtr)BaseAddress, weaponType);

        /// <summary>Aplica cambios para un nuevo slot de arma.</summary>
        public void MakeChangesForNewWeaponSlot(int weaponSlot) => _MakeChangesForNewWeaponSlot((IntPtr)BaseAddress, weaponSlot);
    }
}
