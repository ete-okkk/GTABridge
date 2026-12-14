using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Explosion type (plugin-sdk VC, eExplosionType.h). For <see cref="CWorld.TriggerExplosion"/>.</summary>
    public enum eExplosionType
    {
        EXPLOSION_GRENADE = 0,
        EXPLOSION_MOLOTOV = 1,
        EXPLOSION_ROCKET = 2,
        EXPLOSION_CAR = 3,
        EXPLOSION_CAR_QUICK = 4,
        EXPLOSION_BOAT = 5,
        EXPLOSION_HELI = 6,
        EXPLOSION_HELI2 = 7,
        EXPLOSION_MINE = 8,
        EXPLOSION_BARREL = 9,
        EXPLOSION_TANK_GRENADE = 10,
        EXPLOSION_HELI_BOMB = 11
    }

    /// <summary>
    /// CProjectileInfo wrapper (Vice City 1.0 EN). Size: <b>0x1C</b>.
    /// Array global <c>ms_apProjectile</c> @ <b>0x7DB888</b> (32 entries). Addresses from plugin-sdk (CProjectileInfo.cpp).
    /// </summary>
    public class CProjectileInfo
    {
        public const uint _Size = 0x1C;
        /// <summary>CProjectileInfo ms_apProjectile[32] @ 0x7DB888.</summary>
        public const int ProjectileArrayAddress = 0x7DB888;

        /// <summary>Number of entries in the global projectile array (32).</summary>
        public const int MaxProjectiles = 32;

        public int BaseAddress;

        public CProjectileInfo(IntPtr address) => BaseAddress = address.ToInt32();
        public CProjectileInfo(int address) => BaseAddress = address;

        public int WeaponId
        {
            get => Memory.ReadInt32(BaseAddress + 0x0);
            set => Memory.WriteInt32(BaseAddress + 0x0, value);
        }

        public IntPtr Source
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x4);
            set => Memory.WriteInt32(BaseAddress + 0x4, value.ToInt32());
        }

        public uint Timer
        {
            get => Memory.ReadUInt32(BaseAddress + 0x8);
            set => Memory.WriteUInt32(BaseAddress + 0x8, value);
        }

        public bool InUse
        {
            get => Memory.Read1bBool(BaseAddress + 0xC);
            set => Memory.Write1bBool(BaseAddress + 0xC, value);
        }

        public CVector Position
        {
            get => Memory.ReadVector(BaseAddress + 0x10);
            set => Memory.WriteVector(BaseAddress + 0x10, value);
        }

        /// <summary>Entry i of the global projectile array.</summary>
        public static CProjectileInfo GetByIndex(int index) => new CProjectileInfo(ProjectileArrayAddress + index * (int)_Size);

        #region Statics (cdecl)
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _EntityWeaponPosVoidFn(IntPtr entity, eWeaponType weapon, CVector posn);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _IntPtrFn(int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _PtrPtrFn(IntPtr p);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PtrBoolFn(IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _EntityWeaponPosFloatBoolFn(IntPtr entity, eWeaponType weapon, CVector posn, float power);

        public static void Shutdown() => Memory.CallFunction<_VoidFn>(0x5C7C10)();
        public static void Update() => Memory.CallFunction<_VoidFn>(0x5C6A20)();
        public static void RemoveNotAdd(CEntity entity, eWeaponType weaponType, CVector posn)
            => Memory.CallFunction<_EntityWeaponPosVoidFn>(0x5C7180)(entity != null ? (IntPtr)entity.BaseAddress : IntPtr.Zero, weaponType, posn);
        public static bool RemoveIfThisIsAProjectile(CObject obj)
            => Memory.CallFunction<_PtrBoolFn>(0x5C6970)(obj != null ? (IntPtr)obj.BaseAddress : IntPtr.Zero);
        public static void RemoveDetonatorProjectiles() => Memory.CallFunction<_VoidFn>(0x5C71D0)();
        public static void RemoveAllProjectiles() => Memory.CallFunction<_VoidFn>(0x5C69D0)();
        public static void Initialise() => Memory.CallFunction<_VoidFn>(0x5C7C30)();

        /// <summary>CProjectileInfo::GetProjectileInfo(int) — 0x5C7BF0.</summary>
        public static CProjectileInfo GetProjectileInfo(int projectileIndex)
        {
            IntPtr p = Memory.CallFunction<_IntPtrFn>(0x5C7BF0)(projectileIndex);
            return p == IntPtr.Zero ? null : new CProjectileInfo(p);
        }

        /// <summary>CProjectileInfo::AddProjectile(CEntity*,eWeaponType,CVector,float) — 0x5C7250.</summary>
        public static bool AddProjectile(CEntity entity, eWeaponType weaponType, CVector posn, float power)
            => Memory.CallFunction<_EntityWeaponPosFloatBoolFn>(0x5C7250)(entity != null ? (IntPtr)entity.BaseAddress : IntPtr.Zero, weaponType, posn, power);
        #endregion
    }
}
