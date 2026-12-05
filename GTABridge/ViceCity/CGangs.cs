using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CGangs wrapper (Vice City 1.0 EN). Size: <b>0x18</b>.
    /// Layout y direcciones verificados contra plugin-sdk (CGangs.h/.cpp).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CGangs
    {
        public const uint _Size = 0x18;

        public int nVehicleModel;   // 0x0
        public int nPedModel0;      // 0x4  (nPedModels[0])
        public int nPedModel1;      // 0x8  (nPedModels[1])
        public byte uUnknown;       // 0xC
        private byte _pad0D;        // 0xD
        private byte _pad0E;        // 0xE
        private byte _pad0F;        // 0xF
        public int nWeapon0;        // 0x10 (nWeapons[0])
        public int nWeapon1;        // 0x14 (nWeapons[1])

        /// <summary>CGangs::Gang — array global de 9 gángsters @ 0x7D9250.</summary>
        public const int GangAddress = 0x7D9250;
        /// <summary>CGangs::GangAttackWithCops — array global de 19 bools @ 0x691DC1.</summary>
        public const int GangAttackWithCopsAddress = 0x691DC1;
        public const int NumGangs = 9;
        public const int NumGangAttackWithCops = 19;

        public static CGangs GetGang(int i) => Memory.ReadStruct<CGangs>(GangAddress + i * (int)_Size);

        public static bool GetGangAttackWithCops(int i) => Memory.Read1bBool(GangAttackWithCopsAddress + i);
        public static void SetGangAttackWithCops(int i, bool v) => Memory.Write1bBool(GangAttackWithCopsAddress + i, v);

        // --- Funciones (cdecl) ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _SetWillAttackFn(ePedType pedtype, [MarshalAs(UnmanagedType.U1)] bool bAttack);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _SetGangWeaponsFn(short gangId, int weapon1, int weapon2);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _SetGangVehicleFn(short gangId, int vehicleModelId);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _SetGangPedModelsFn(short gangId, int pedModel1, int pedModel2);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _SaveAllFn(IntPtr arg0, IntPtr arg1);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _NoArgVoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _ShortIntFn(short gangId);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PedTypeBoolFn(ePedType pedtype);

        public static void SetWillAttackPlayerWithCops(ePedType pedtype, bool bAttackPlayerWithCops)
            => Memory.CallFunction<_SetWillAttackFn>(0x4EEF30)(pedtype, bAttackPlayerWithCops);

        public static void SetGangWeapons(short gangId, int weapon1_Id, int weapon2_Id)
            => Memory.CallFunction<_SetGangWeaponsFn>(0x4EED70)(gangId, weapon1_Id, weapon2_Id);

        public static void SetGangVehicleModel(short gangId, int vehicleModelId)
            => Memory.CallFunction<_SetGangVehicleFn>(0x4EEDD0)(gangId, vehicleModelId);

        public static void SetGangPedModels(short gangId, int pedModel1_Id, int pedModel2_Id)
            => Memory.CallFunction<_SetGangPedModelsFn>(0x4EEDA0)(gangId, pedModel1_Id, pedModel2_Id);

        public static void SaveAllGangData(IntPtr arg0, IntPtr arg1) => Memory.CallFunction<_SaveAllFn>(0x4EECA0)(arg0, arg1);
        public static void Initialise() => Memory.CallFunction<_NoArgVoidFn>(0x4EEDF0)();
        public static int ChooseGangPedModel(short gangId) => Memory.CallFunction<_ShortIntFn>(0x4EED20)(gangId);
        public static bool GetWillAttackPlayerWithCops(ePedType pedtype) => Memory.CallFunction<_PedTypeBoolFn>(0x18BB48)(pedtype);
    }
}
