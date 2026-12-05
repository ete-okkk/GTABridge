using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CWeapon wrapper (Vice City 1.0 EN). Size: 0x18.
    /// Parte de los slots de arma de CPed.
    /// Offsets verificados contra plugin-sdk (CWeapon.h).
    /// </summary>
    public class CWeapon
    {
        /// <summary>sizeof(CWeapon) nativo.</summary>
        public const int Size = 0x18;

        public int BaseAddress;

        public CWeapon(IntPtr address) => BaseAddress = address.ToInt32();

        public CWeapon(int address) => BaseAddress = address;

        // --- Offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_eWeaponTypeOffset = 0x0;
        private const int m_eWeaponStateOffset = 0x4;
        private const int m_nAmmoInClipOffset = 0x8;
        private const int m_nAmmoTotalOffset = 0xC;
        private const int m_nNextShotTimeOffset = 0x10;
        private const int m_bAddRotOffsetOffset = 0x14;

        // --- Direcciones de métodos (VC 1.0 EN, thiscall) ---
        private const int HasWeaponAmmoToBeUsedAddr = 0x5C8AB0;
        private const int IsTypeMeleeAddr = 0x5C9B90;
        private const int IsType2HandedAddr = 0x5C9B50;
        private const int ReloadAddr = 0x5CA3C0;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisBoolFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        private static readonly _ThisBoolFn _HasWeaponAmmoToBeUsed = Memory.CallFunction<_ThisBoolFn>(HasWeaponAmmoToBeUsedAddr);
        private static readonly _ThisBoolFn _IsTypeMelee = Memory.CallFunction<_ThisBoolFn>(IsTypeMeleeAddr);
        private static readonly _ThisBoolFn _IsType2Handed = Memory.CallFunction<_ThisBoolFn>(IsType2HandedAddr);
        private static readonly _ThisVoidFn _Reload = Memory.CallFunction<_ThisVoidFn>(ReloadAddr);

        /// <summary>Tipo de arma (eWeaponType).</summary>
        public eWeaponType WeaponType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eWeaponType)Memory.ReadUInt32(BaseAddress + m_eWeaponTypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_eWeaponTypeOffset, (uint)value);
        }

        /// <summary>Estado del arma.</summary>
        public eWeaponState WeaponState
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eWeaponState)Memory.ReadUInt32(BaseAddress + m_eWeaponStateOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_eWeaponStateOffset, (uint)value);
        }

        /// <summary>Municíón en el cargador.</summary>
        public uint AmmoInClip
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nAmmoInClipOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nAmmoInClipOffset, value);
        }

        /// <summary>Municíón total (incluye cargador).</summary>
        public uint AmmoTotal
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nAmmoTotalOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nAmmoTotalOffset, value);
        }

        /// <summary>Momento del próximo disparo (ms).</summary>
        public uint NextShotTime
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nNextShotTimeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nNextShotTimeOffset, value);
        }

        /// <summary>Añadir offset de rotación.</summary>
        public bool AddRotOffset
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bAddRotOffsetOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bAddRotOffsetOffset, value);
        }

        /// <summary>¿Tiene munición para usar?</summary>
        public bool HasWeaponAmmoToBeUsed() => _HasWeaponAmmoToBeUsed((IntPtr)BaseAddress);

        /// <summary>¿Es un arma cuerpo a cuerpo?</summary>
        public bool IsTypeMelee() => _IsTypeMelee((IntPtr)BaseAddress);

        /// <summary>¿Es un arma a dos manos?</summary>
        public bool IsType2Handed() => _IsType2Handed((IntPtr)BaseAddress);

        /// <summary>Recarga el arma.</summary>
        public void Reload() => _Reload((IntPtr)BaseAddress);
    }

    /// <summary>Estado del arma (from plugin-sdk eWeaponState).</summary>
    public enum eWeaponState : uint
    {
        WEAPONSTATE_READY = 0,
        WEAPONSTATE_FIRING = 1,
        WEAPONSTATE_RELOADING = 2,
        WEAPONSTATE_OUT_OF_AMMO = 3
    }

    /// <summary>Tipo de arma (from plugin-sdk eWeaponType, VC).</summary>
    public enum eWeaponType : uint
    {
        WEAPONTYPE_UNARMED = 0,
        WEAPONTYPE_BRASSKNUCKLE = 1,
        WEAPONTYPE_SCREWDRIVER = 2,
        WEAPONTYPE_GOLFCLUB = 3,
        WEAPONTYPE_NIGHTSTICK = 4,
        WEAPONTYPE_KNIFE = 5,
        WEAPONTYPE_BASEBALLBAT = 6,
        WEAPONTYPE_HAMMER = 7,
        WEAPONTYPE_CLEAVER = 8,
        WEAPONTYPE_MACHETE = 9,
        WEAPONTYPE_KATANA = 10,
        WEAPONTYPE_CHAINSAW = 11,
        WEAPONTYPE_GRENADE = 12,
        WEAPONTYPE_DETONATOR_GRENADE = 13,
        WEAPONTYPE_TEARGAS = 14,
        WEAPONTYPE_MOLOTOV = 15,
        WEAPONTYPE_ROCKET = 16,
        WEAPONTYPE_PISTOL = 17,
        WEAPONTYPE_PYTHON = 18,
        WEAPONTYPE_SHOTGUN = 19,
        WEAPONTYPE_SPAS12_SHOTGUN = 20,
        WEAPONTYPE_STUBBY_SHOTGUN = 21,
        WEAPONTYPE_TEC9 = 22,
        WEAPONTYPE_UZI = 23,
        WEAPONTYPE_SILENCED_INGRAM = 24,
        WEAPONTYPE_MP5 = 25,
        WEAPONTYPE_M4 = 26,
        WEAPONTYPE_RUGER = 27,
        WEAPONTYPE_SNIPERRIFLE = 28,
        WEAPONTYPE_LASERSCOPE = 29,
        WEAPONTYPE_ROCKETLAUNCHER = 30,
        WEAPONTYPE_FLAMETHROWER = 31,
        WEAPONTYPE_M60 = 32,
        WEAPONTYPE_MINIGUN = 33,
        WEAPONTYPE_DETONATOR = 34,
        WEAPONTYPE_HELICANNON = 35,
        WEAPONTYPE_CAMERA = 36,
        WEAPONTYPE_PAD37 = 37,
        WEAPONTYPE_ARMOUR = 38,
        WEAPONTYPE_RAMMEDBYCAR = 39,
        WEAPONTYPE_RUNOVERBYCAR = 40,
        WEAPONTYPE_EXPLOSION = 41,
        WEAPONTYPE_UZI_DRIVEBY = 42,
        WEAPONTYPE_DROWNING = 43,
        WEAPONTYPE_FALL = 44,
        WEAPONTYPE_UNIDENTIFIED = 45,
        WEAPONTYPE_ANYMELEE = 46,
        WEAPONTYPE_ANYWEAPON = 47
    }
}
