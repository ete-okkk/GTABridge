using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CWeaponInfo wrapper (Vice City 1.0 EN). Size: 0x64.
    /// Array estático aWeaponInfo[37] (puntero en 0x782A14).
    /// Offsets verificados contra plugin-sdk (CWeaponInfo.h / CWeaponInfo.cpp).
    /// </summary>
    public class CWeaponInfo
    {
        private const int aWeaponInfoAddr = 0x782A14;      // CWeaponInfo aWeaponInfo[37]
        private const int WeaponInfoSize = 0x64;

        public int BaseAddress;

        public CWeaponInfo(IntPtr address) => BaseAddress = address.ToInt32();

        public CWeaponInfo(int address) => BaseAddress = address;

        // --- Direcciones de métodos (VC 1.0 EN) ---
        private const int GetWeaponInfoAddr = 0x5D5710;      // cdecl CWeaponInfo* (eWeaponType)
        private const int InitialiseAddr = 0x5D5750;         // cdecl
        private const int LoadWeaponDataAddr = 0x5D5250;     // cdecl
        private const int ShutdownAddr = 0x5D5730;           // cdecl

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _GetWeaponInfoFn(uint weaponType);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        private static readonly _GetWeaponInfoFn _GetWeaponInfo = Memory.CallFunction<_GetWeaponInfoFn>(GetWeaponInfoAddr);
        private static readonly _VoidFn _Initialise = Memory.CallFunction<_VoidFn>(InitialiseAddr);
        private static readonly _VoidFn _LoadWeaponData = Memory.CallFunction<_VoidFn>(LoadWeaponDataAddr);
        private static readonly _VoidFn _Shutdown = Memory.CallFunction<_VoidFn>(ShutdownAddr);

        // --- Offsets de campos (VALIDATE_OFFSET, VC 1.0 EN) ---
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

        /// <summary>Obtiene la info de un tipo de arma (llama al juego).</summary>
        public static CWeaponInfo GetWeaponInfo(eWeaponType weaponType)
        {
            IntPtr ptr = _GetWeaponInfo((uint)weaponType);
            return ptr != IntPtr.Zero ? new CWeaponInfo(ptr) : null;
        }

        /// <summary>Carga los datos de armas desde data/weapon.dat.</summary>
        public static void LoadWeaponData() => _LoadWeaponData();

        /// <summary>Inicializa el sistema de armas.</summary>
        public static void Initialise() => _Initialise();

        /// <summary>Apaga el sistema de armas.</summary>
        public static void Shutdown() => _Shutdown();

        /// <summary>
        /// Obtiene la info por índice del array aWeaponInfo (0..36). El array es estático en
        /// 0x782A14 (lo confirma <c>GetWeaponInfo</c> en 0x5D5710: <c>lea eax,[type*0x64+0x782A14]</c>);
        /// no hay un puntero intermedio que leer.
        /// </summary>
        public static CWeaponInfo GetByIndex(int index)
        {
            if (index < 0 || index >= 37) throw new ArgumentOutOfRangeException(nameof(index), "0..36");
            return new CWeaponInfo(aWeaponInfoAddr + index * WeaponInfoSize);
        }

        /// <summary>Tipo de disparo.</summary>
        public eWeaponFire WeaponFire
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eWeaponFire)Memory.ReadUInt32(BaseAddress + m_eWeaponFireOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_eWeaponFireOffset, (uint)value);
        }

        /// <summary>Alcance en metros.</summary>
        public float Range
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fRangeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fRangeOffset, value);
        }

        /// <summary>Cadencia de disparo (ms entre disparos).</summary>
        public uint FiringRate
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nFiringRateOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nFiringRateOffset, value);
        }

        /// <summary>Tiempo de recarga (ms).</summary>
        public uint ReloadTime
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nReloadOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nReloadOffset, value);
        }

        /// <summary>Municíón por cargador.</summary>
        public uint Ammunition
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nAmountofAmmunitionOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nAmountofAmmunitionOffset, value);
        }

        /// <summary>Daño por disparo.</summary>
        public uint Damage
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nDamageOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nDamageOffset, value);
        }

        /// <summary>Velocidad del proyectil.</summary>
        public float Speed
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fSpeedOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fSpeedOffset, value);
        }

        /// <summary>Radio de explosión (explosivos).</summary>
        public float Radius
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fRadiusOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fRadiusOffset, value);
        }

        /// <summary>Vida del proyectil.</summary>
        public float Lifespan
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fLifespanOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fLifespanOffset, value);
        }

        /// <summary>Dispersión (precisión).</summary>
        public float Spread
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fSpreadOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fSpreadOffset, value);
        }

        /// <summary>Offset de disparo respecto al ped/vehículo.</summary>
        public CVector FireOffset
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + m_vecFireOffsetOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + m_vecFireOffsetOffset, value);
        }

        /// <summary>Animación a reproducir.</summary>
        public int AnimToPlay
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nAnimToPlayOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nAnimToPlayOffset, value);
        }

        /// <summary>ID del modelo del arma.</summary>
        public int ModelId
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nModelIdOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nModelIdOffset, value);
        }

        /// <summary>ID del segundo modelo (doble empuñadura, etc.).</summary>
        public int Model2Id
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_nModel2IdOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_nModel2IdOffset, value);
        }

        /// <summary>Banderas del arma.</summary>
        public uint WeaponFlags
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nWeaponFlagsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nWeaponFlagsOffset, value);
        }

        /// <summary>Slot del arma (0-9).</summary>
        public uint WeaponSlot
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_WeaponSlotOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_WeaponSlotOffset, value);
        }
    }

    /// <summary>Tipo de disparo (from plugin-sdk eWeaponFire).</summary>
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
