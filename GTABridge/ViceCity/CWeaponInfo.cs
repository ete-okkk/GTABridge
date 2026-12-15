using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CWeaponInfo wrapper (Vice City 1.0 EN). Size: 0x64. Static array aWeaponInfo[37] (pointer at 0x782A14). Offsets verified against plugin-sdk (CWeaponInfo.h / CWeaponInfo.cpp).</summary>
    public partial class CWeaponInfo
    {
        private const int aWeaponInfoAddr = 0x782A14;      // CWeaponInfo aWeaponInfo[37]
        private const int WeaponInfoSize = 0x64;

        public int BaseAddress;

        public CWeaponInfo(IntPtr address) => BaseAddress = address.ToInt32();

        public CWeaponInfo(int address) => BaseAddress = address;

        // --- Method addresses (VC 1.0 EN) ---
        private const int GetWeaponInfoAddr = 0x5D5710;      // cdecl CWeaponInfo* (eWeaponType)
        private const int InitialiseAddr = 0x5D5750;         // cdecl
        private const int LoadWeaponDataAddr = 0x5D5250;     // cdecl
        private const int ShutdownAddr = 0x5D5730;           // cdecl

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _GetWeaponInfoFn(uint weaponType);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        private static _GetWeaponInfoFn _GetWeaponInfoStorage;
        private static _GetWeaponInfoFn _GetWeaponInfo =>
            _GetWeaponInfoStorage ?? (_GetWeaponInfoStorage = Memory.CallFunction<_GetWeaponInfoFn>(GetWeaponInfoAddr));
        private static _VoidFn _InitialiseStorage;
        private static _VoidFn _Initialise =>
            _InitialiseStorage ?? (_InitialiseStorage = Memory.CallFunction<_VoidFn>(InitialiseAddr));
        private static _VoidFn _LoadWeaponDataStorage;
        private static _VoidFn _LoadWeaponData =>
            _LoadWeaponDataStorage ?? (_LoadWeaponDataStorage = Memory.CallFunction<_VoidFn>(LoadWeaponDataAddr));
        private static _VoidFn _ShutdownStorage;
        private static _VoidFn _Shutdown =>
            _ShutdownStorage ?? (_ShutdownStorage = Memory.CallFunction<_VoidFn>(ShutdownAddr));

        // --- Field offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_eWeaponFireOffset = 0x0;
        private const int m_fRangeOffset = 0x4;
        private const int m_nFiringRateOffset = 0x8;
        private const int m_nReloadOffset = 0xC;
        private const int m_nAmountofAmmunitionOffset = 0x10;
        private const int m_nDamageOffset = 0x14;
        private const int m_fSpeedOffset = 0x18;
        private const int m_fRadiusOffset = 0x1C;
        private const int m_fLifespanOffset = 0x20;
        private const int m_fSpreadOffset = 0x24;
        private const int m_vecFireOffsetOffset = 0x28;
        private const int m_nAnimToPlayOffset = 0x34;
        private const int m_fAnimLoopStartOffset = 0x38;
        private const int m_fAnimLoopEndOffset = 0x3C;
        private const int m_fAnimFrameFireOffset = 0x40;
        private const int m_fAnim2LoopStartOffset = 0x44;
        private const int m_fAnim2LoopEndOffset = 0x48;
        private const int m_fAnim2FrameFireOffset = 0x4C;
        private const int m_fAnimBreakoutOffset = 0x50;
        private const int m_nModelIdOffset = 0x54;
        private const int m_nModel2IdOffset = 0x58;
        private const int m_nWeaponFlagsOffset = 0x5C;
        private const int m_WeaponSlotOffset = 0x60;

        /// <summary>Gets the info of a weapon type (calls the game).</summary>
        public static CWeaponInfo GetWeaponInfo(eWeaponType weaponType)
        {
            IntPtr ptr = _GetWeaponInfo((uint)weaponType);
            return ptr != IntPtr.Zero ? new CWeaponInfo(ptr) : null;
        }

        /// <summary>Loads the weapon data from data/weapon.dat.</summary>
        public static void LoadWeaponData() => _LoadWeaponData();

        /// <summary>Initialises the weapon system.</summary>
        public static void Initialise() => _Initialise();

        /// <summary>Shuts down the weapon system.</summary>
        public static void Shutdown() => _Shutdown();

        /// <summary>
        /// Gets the info by index of the aWeaponInfo array (0..36). The array is static at
        /// 0x782A14 (confirmed by <c>GetWeaponInfo</c> at 0x5D5710: <c>lea eax,[type*0x64+0x782A14]</c>);
        /// there is no intermediate pointer to read.
        /// </summary>
        public static CWeaponInfo GetByIndex(int index)
        {
            if (index < 0 || index >= 37) throw new ArgumentOutOfRangeException(nameof(index), "0..36");
            return new CWeaponInfo(aWeaponInfoAddr + index * WeaponInfoSize);
        }

        /// <summary>Fire type.</summary>
        public eWeaponFire WeaponFire
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eWeaponFire)Memory.ReadUInt32(BaseAddress + m_eWeaponFireOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_eWeaponFireOffset, (uint)value);
        }

        /// <summary>Range in metres.</summary>
        public float Range
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fRangeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fRangeOffset, value);
        }

        /// <summary>Rate of fire (ms between shots).</summary>
        public uint FiringRate
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nFiringRateOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nFiringRateOffset, value);
        }

        /// <summary>Reload time (ms).</summary>
        public uint ReloadTime
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nReloadOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nReloadOffset, value);
        }

        /// <summary>Ammo per clip.</summary>
        public uint Ammunition
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nAmountofAmmunitionOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nAmountofAmmunitionOffset, value);
        }

        /// <summary>Damage per shot.</summary>
        public uint Damage
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nDamageOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nDamageOffset, value);
        }

        /// <summary>Projectile speed.</summary>
        public float Speed
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fSpeedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fSpeedOffset, value);
        }

        /// <summary>Explosion radius (explosives).</summary>
        public float Radius
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fRadiusOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fRadiusOffset, value);
        }

        /// <summary>Projectile life.</summary>
        public float Lifespan
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fLifespanOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fLifespanOffset, value);
        }

        /// <summary>Spread (accuracy).</summary>
        public float Spread
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fSpreadOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fSpreadOffset, value);
        }

        /// <summary>Fire offset relative to the ped/vehicle.</summary>
        public CVector FireOffset
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + m_vecFireOffsetOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + m_vecFireOffsetOffset, value);
        }

        /// <summary>Animation to play.</summary>
        public int AnimToPlay
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nAnimToPlayOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nAnimToPlayOffset, value);
        }

        /// <summary>Weapon model id.</summary>
        public int ModelId
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nModelIdOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nModelIdOffset, value);
        }

        /// <summary>Second model id (dual wield, etc.).</summary>
        public int Model2Id
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nModel2IdOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nModel2IdOffset, value);
        }

        /// <summary>Weapon flags.</summary>
        public uint WeaponFlags
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nWeaponFlagsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nWeaponFlagsOffset, value);
        }

        /// <summary>Weapon slot (0-9).</summary>
        public uint WeaponSlot
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_WeaponSlotOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_WeaponSlotOffset, value);
        }
    }

    /// <summary>Fire type (from plugin-sdk eWeaponFire).</summary>
    public enum eWeaponFire : uint
    {
        WEAPON_FIRE_MELEE = 0,
        WEAPON_FIRE_INSTANT_HIT = 1,
        WEAPON_FIRE_PROJECTILE = 2,
        WEAPON_FIRE_AREA_EFFECT = 3,
        WEAPON_FIRE_CAMERA = 4,
        WEAPON_FIRE_USE = 5
    }
}
