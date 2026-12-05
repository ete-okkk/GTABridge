using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CShotInfo wrapper (Vice City 1.0 EN). Size: <b>0x2C</b>.
    /// Layout y direcciones verificados contra plugin-sdk (CShotInfo.h/.cpp).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CShotInfo
    {
        public const uint _Size = 0x2C;

        public eWeaponType WeaponType;      // 0x0
        public CVector Origin;              // 0x4
        public CVector TargetOffset;        // 0x10
        public float Range;                 // 0x1C
        public IntPtr Creator;              // 0x20
        public float FlameVar;              // 0x24
        public bool InUse;                  // 0x28
        private byte _pad29;                // 0x29
        private byte _pad2A;                // 0x2A
        private byte _pad2B;                // 0x2B

        /// <summary>CShotInfo::aShotInfos — array global de 100 @ 0x781710.</summary>
        public const int ShotInfosAddress = 0x781710;
        public const int MaxShotInfos = 100;

        public static CShotInfo GetShotInfo(int i) => Memory.ReadStruct<CShotInfo>(ShotInfosAddress + i * (int)_Size);

        // --- Funciones (cdecl) ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _NoArgVoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _AddShotFn(IntPtr creator, eWeaponType weaponType, CVector origin, CVector target);

        /// <summary>CShotInfo::Initialise — 0x5C83B0.</summary>
        public static void Initialise() => Memory.CallFunction<_NoArgVoidFn>(0x5C83B0)();

        /// <summary>CShotInfo::Shutdown — 0x5C8390 (dummy).</summary>
        public static void Shutdown() => Memory.CallFunction<_NoArgVoidFn>(0x5C8390)();

        /// <summary>CShotInfo::AddShot — 0x5C8110.</summary>
        public static bool AddShot(CEntity creator, eWeaponType weaponType, CVector origin, CVector target)
            => Memory.CallFunction<_AddShotFn>(0x5C8110)((IntPtr)creator.BaseAddress, weaponType, origin, target);

        /// <summary>CShotInfo::Update — 0x5C7E60.</summary>
        public static void Update() => Memory.CallFunction<_NoArgVoidFn>(0x5C7E60)();
    }
}
