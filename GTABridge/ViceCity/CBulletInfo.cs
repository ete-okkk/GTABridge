using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CBulletInfo wrapper (Vice City 1.0 EN). Size: <b>0x2C</b>.
    /// Layout y direcciones verificados contra plugin-sdk (CBulletInfo.h/.cpp).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CBulletInfo
    {
        public const uint _Size = 0x2C;

        public eWeaponType WeaponType;  // 0x0
        public IntPtr Creator;          // 0x4
        public uint DestroyTime;        // 0x8
        public bool Exists;             // 0xC
        private byte _pad0D;            // 0xD
        private byte _pad0E;            // 0xE
        private byte _pad0F;            // 0xF
        public CVector Position;        // 0x10
        public CVector Velocity;        // 0x1C
        public short Damage;            // 0x28
        private byte _pad2A;            // 0x2A
        private byte _pad2B;            // 0x2B

        /// <summary>CBulletInfo::aBulletInfos — array global de 100 @ 0x77FB58.</summary>
        public const int BulletInfosAddress = 0x77FB58;
        public const int MaxBulletInfos = 100;

        public static CBulletInfo GetBulletInfo(int i) => Memory.ReadStruct<CBulletInfo>(BulletInfosAddress + i * (int)_Size);

        // --- Funciones (cdecl) ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _AddBulletFn(IntPtr creator, eWeaponType weaponType, CVector position, CVector velocity);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _NoArgVoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _SixFloatFn(float x1, float y1, float z1, float x2, float y2, float z2);

        /// <summary>CBulletInfo::AddBullet - 0x5C47C0.</summary>
        public static void AddBullet(CEntity creator, eWeaponType weaponType, CVector position, CVector velocity)
            => TryAddBullet(creator, weaponType, position, velocity);

        /// <summary>
        /// CBulletInfo::AddBullet - 0x5C47C0. The native function returns false when the
        /// 100-slot table is full; this form exposes that result.
        /// </summary>
        public static bool TryAddBullet(CEntity creator, eWeaponType weaponType, CVector position, CVector velocity)
            => Memory.CallFunction<_AddBulletFn>(0x5C47C0)(
                creator != null ? (IntPtr)creator.BaseAddress : IntPtr.Zero, weaponType, position, velocity);

        /// <summary>CBulletInfo::Initialise — 0x5C48C0.</summary>
        public static void Initialise() => Memory.CallFunction<_NoArgVoidFn>(0x5C48C0)();

        /// <summary>CBulletInfo::Shutdown — 0x5C48A0.</summary>
        public static void Shutdown() => Memory.CallFunction<_NoArgVoidFn>(0x5C48A0)();

        /// <summary>CBulletInfo::TestForSniperBullet — 0x5C3B20.</summary>
        public static void TestForSniperBullet(float x1, float y1, float z1, float x2, float y2, float z2)
            => Memory.CallFunction<_SixFloatFn>(0x5C3B20)(x1, y1, z1, x2, y2, z2);

        /// <summary>CBulletInfo::Update — 0x5C3DE0.</summary>
        public static void Update() => Memory.CallFunction<_NoArgVoidFn>(0x5C3DE0)();
    }
}
