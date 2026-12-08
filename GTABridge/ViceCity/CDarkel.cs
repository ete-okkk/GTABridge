using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CDarkel wrapper (Vice City 1.0 EN). Everything is static (cdecl).
    /// "Kill frenzies" (timed killing sprees). Addresses verified against plugin-sdk (CDarkel.h/.cpp)
    /// and the binary (<c>FrenzyOnGoing</c> 0x429FC0 / <c>Update</c> 0x42A650 read <c>Status</c>@0xA10A72).
    /// </summary>
    public static class CDarkel
    {
        public const int RegisteredKillsAddress = 0x7D8E30;
        public const int PreviousTimeAddress = 0x974AFC;
        public const int ModelToKillAddress = 0x97F2C8;
        public const int ModelToKill2Address = 0x974B24;
        public const int ModelToKill3Address = 0x974B20;
        public const int ModelToKill4Address = 0x974B14;
        public const int TimeLimitAddress = 0x974BE0;
        public const int AmmoInterruptedWeaponAddress = 0x9751A4;
        public const int KillsNeededAddress = 0x978628;
        public const int StartMessageAddress = 0x97F248;
        public const int InterruptedWeaponTypeSelectedAddress = 0x9B6DFC;
        public const int InterruptedWeaponTypeAddress = 0xA0D37C;
        public const int TimeOfFrenzyStartAddress = 0xA0FDE0;
        public const int WeaponTypeAddress = 0xA10244;
        public const int StatusAddress = 0xA10A72;
        public const int ProperKillFrenzyAddress = 0xA10B55;
        public const int StandardSoundAndMessagesAddress = 0xA10B80;
        public const int NeedHeadShotAddress = 0xA10B94;

        public static short RegisteredKills { get => Memory.ReadInt16(RegisteredKillsAddress); set => Memory.WriteInt16(RegisteredKillsAddress, value); }
        public static int PreviousTime { get => Memory.ReadInt32(PreviousTimeAddress); set => Memory.WriteInt32(PreviousTimeAddress, value); }
        public static int ModelToKill { get => Memory.ReadInt32(ModelToKillAddress); set => Memory.WriteInt32(ModelToKillAddress, value); }
        public static int ModelToKill2 { get => Memory.ReadInt32(ModelToKill2Address); set => Memory.WriteInt32(ModelToKill2Address, value); }
        public static int ModelToKill3 { get => Memory.ReadInt32(ModelToKill3Address); set => Memory.WriteInt32(ModelToKill3Address, value); }
        public static int ModelToKill4 { get => Memory.ReadInt32(ModelToKill4Address); set => Memory.WriteInt32(ModelToKill4Address, value); }
        public static int TimeLimit { get => Memory.ReadInt32(TimeLimitAddress); set => Memory.WriteInt32(TimeLimitAddress, value); }
        public static int AmmoInterruptedWeapon { get => Memory.ReadInt32(AmmoInterruptedWeaponAddress); set => Memory.WriteInt32(AmmoInterruptedWeaponAddress, value); }
        public static int KillsNeeded { get => Memory.ReadInt32(KillsNeededAddress); set => Memory.WriteInt32(KillsNeededAddress, value); }
        public static int StartMessage { get => Memory.ReadInt32(StartMessageAddress); set => Memory.WriteInt32(StartMessageAddress, value); }
        public static int InterruptedWeaponTypeSelected { get => Memory.ReadInt32(InterruptedWeaponTypeSelectedAddress); set => Memory.WriteInt32(InterruptedWeaponTypeSelectedAddress, value); }
        public static int InterruptedWeaponType { get => Memory.ReadInt32(InterruptedWeaponTypeAddress); set => Memory.WriteInt32(InterruptedWeaponTypeAddress, value); }
        public static int TimeOfFrenzyStart { get => Memory.ReadInt32(TimeOfFrenzyStartAddress); set => Memory.WriteInt32(TimeOfFrenzyStartAddress, value); }
        public static int WeaponType { get => Memory.ReadInt32(WeaponTypeAddress); set => Memory.WriteInt32(WeaponTypeAddress, value); }
        public static short Status { get => Memory.ReadInt16(StatusAddress); set => Memory.WriteInt16(StatusAddress, value); }
        public static bool ProperKillFrenzy { get => Memory.Read1bBool(ProperKillFrenzyAddress); set => Memory.Write1bBool(ProperKillFrenzyAddress, value); }
        public static bool StandardSoundAndMessages { get => Memory.Read1bBool(StandardSoundAndMessagesAddress); set => Memory.Write1bBool(StandardSoundAndMessagesAddress, value); }
        public static sbyte NeedHeadShot { get => (sbyte)Memory.ReadByte(NeedHeadShotAddress); set => Memory.WriteByte(NeedHeadShotAddress, (byte)value); }

        // ---- Methods (cdecl) ----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _BoolFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate short _IntShortFn(int arg0);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate short _ShortFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _VehIntFn(IntPtr vehicle);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _KillByPlayerFn(IntPtr ped, eWeaponType weapon, [MarshalAs(UnmanagedType.U1)] bool arg2);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _KillNotByPlayerFn(IntPtr ped, eWeaponType weapon);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _StartFrenzyFn(eWeaponType weapon, int arg1, ushort arg2, int arg3, IntPtr arg4, int arg5, int arg6, int arg7,
            [MarshalAs(UnmanagedType.U1)] bool arg8, [MarshalAs(UnmanagedType.U1)] bool arg9);

        /// <summary>CDarkel::DealWithWeaponChangeAtEndOfFrenzy — 0x429910.</summary>
        public static void DealWithWeaponChangeAtEndOfFrenzy() => Memory.CallFunction<_VoidFn>(0x429910)();
        /// <summary>CDarkel::DrawMessages — 0x429FE0.</summary>
        public static void DrawMessages() => Memory.CallFunction<_VoidFn>(0x429FE0)();
        /// <summary>CDarkel::FrenzyOnGoing — 0x429FC0.</summary>
        public static bool FrenzyOnGoing() => Memory.CallFunction<_BoolFn>(0x429FC0)();
        /// <summary>CDarkel::Init — 0x42A7A0.</summary>
        public static void Init() => Memory.CallFunction<_VoidFn>(0x42A7A0)();
        /// <summary>CDarkel::QueryModelsKilledByPlayer — 0x429AF0.</summary>
        public static short QueryModelsKilledByPlayer(int arg0) => Memory.CallFunction<_IntShortFn>(0x429AF0)(arg0);
        /// <summary>CDarkel::ReadStatus — 0x429FD0.</summary>
        public static short ReadStatus() => Memory.CallFunction<_ShortFn>(0x429FD0)();
        /// <summary>CDarkel::RegisterCarBlownUpByPlayer — 0x429DF0.</summary>
        public static int RegisterCarBlownUpByPlayer(CVehicle vehicle) => Memory.CallFunction<_VehIntFn>(0x429DF0)(vehicle != null ? (IntPtr)vehicle.BaseAddress : IntPtr.Zero);
        /// <summary>CDarkel::RegisterKillByPlayer — 0x429E90.</summary>
        public static void RegisterKillByPlayer(CPed ped, eWeaponType weaponType, bool arg2) => Memory.CallFunction<_KillByPlayerFn>(0x429E90)(ped != null ? (IntPtr)ped.BaseAddress : IntPtr.Zero, weaponType, arg2);
        /// <summary>CDarkel::RegisterKillNotByPlayer — 0x429E80.</summary>
        public static void RegisterKillNotByPlayer(CPed ped, eWeaponType weaponType) => Memory.CallFunction<_KillNotByPlayerFn>(0x429E80)(ped != null ? (IntPtr)ped.BaseAddress : IntPtr.Zero, weaponType);
        /// <summary>CDarkel::ResetModelsKilledByPlayer — 0x429B00.</summary>
        public static void ResetModelsKilledByPlayer() => Memory.CallFunction<_VoidFn>(0x429B00)();
        /// <summary>CDarkel::ResetOnPlayerDeath — 0x429F90.</summary>
        public static void ResetOnPlayerDeath() => Memory.CallFunction<_VoidFn>(0x429F90)();
        /// <summary>CDarkel::StartFrenzy — 0x429B60.</summary>
        public static void StartFrenzy(eWeaponType weaponType, int arg1, ushort arg2, int arg3, IntPtr arg4, int arg5, int arg6, int arg7, bool arg8, bool arg9)
            => Memory.CallFunction<_StartFrenzyFn>(0x429B60)(weaponType, arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8, arg9);
        /// <summary>CDarkel::Update — 0x42A650.</summary>
        public static void Update() => Memory.CallFunction<_VoidFn>(0x42A650)();
    }
}
