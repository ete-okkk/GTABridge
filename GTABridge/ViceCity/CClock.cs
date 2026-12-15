using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CClock wrapper (Vice City 1.0 EN). The in-game clock. Globals and method addresses
    /// from plugin-sdk (plugin_vc/game_vc/CClock.cpp), all cdecl.
    /// </summary>
    public static class CClock
    {
        // --- Globals (VC 1.0 EN) ---
        private const int ms_nMillisecondsPerGameMinuteAddr = 0x97F2B4;
        private const int ms_nLastClockTickAddr = 0xA0FDEC;
        private const int ms_nGameClockSecondsAddr = 0xA10A3C;
        private const int ms_Stored_nGameClockSecondsAddr = 0xA10A5E;
        private const int ms_Stored_nGameClockHoursAddr = 0xA10B33;
        private const int bClockHasBeenStoredAddr = 0xA10B3C;
        private const int ms_Stored_nGameClockMinutesAddr = 0xA10B5D;
        private const int ms_nGameClockHoursAddr = 0xA10B6B;
        private const int ms_nGameClockMinutesAddr = 0xA10B92;

        // --- Methods (VC 1.0 EN, cdecl) ---
        private const int GetGameClockMinutesUntilAddr = 0x487130;
        private const int GetIsTimeInRangeAddr = 0x4870F0;
        private const int InitialiseAddr = 0x4871B0;
        private const int RestoreClockAddr = 0x486FB0;
        private const int SetGameClockAddr = 0x487160;
        private const int StoreClockAddr = 0x486FE0;
        private const int UpdateAddr = 0x487010;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidUIntFn(uint value);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidByteByteFn(byte a, byte b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate uint _UIntByteByteFn(byte a, byte b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _BoolByteByteFn(byte a, byte b);

        private static _UIntByteByteFn _GetGameClockMinutesUntilStorage;
        private static _UIntByteByteFn _GetGameClockMinutesUntil =>
            _GetGameClockMinutesUntilStorage ?? (_GetGameClockMinutesUntilStorage = Memory.CallFunction<_UIntByteByteFn>(GetGameClockMinutesUntilAddr));
        private static _BoolByteByteFn _GetIsTimeInRangeStorage;
        private static _BoolByteByteFn _GetIsTimeInRange =>
            _GetIsTimeInRangeStorage ?? (_GetIsTimeInRangeStorage = Memory.CallFunction<_BoolByteByteFn>(GetIsTimeInRangeAddr));
        private static _VoidUIntFn _InitialiseStorage;
        private static _VoidUIntFn _Initialise =>
            _InitialiseStorage ?? (_InitialiseStorage = Memory.CallFunction<_VoidUIntFn>(InitialiseAddr));
        private static _VoidFn _RestoreClockStorage;
        private static _VoidFn _RestoreClock =>
            _RestoreClockStorage ?? (_RestoreClockStorage = Memory.CallFunction<_VoidFn>(RestoreClockAddr));
        private static _VoidByteByteFn _SetGameClockStorage;
        private static _VoidByteByteFn _SetGameClock =>
            _SetGameClockStorage ?? (_SetGameClockStorage = Memory.CallFunction<_VoidByteByteFn>(SetGameClockAddr));
        private static _VoidFn _StoreClockStorage;
        private static _VoidFn _StoreClock =>
            _StoreClockStorage ?? (_StoreClockStorage = Memory.CallFunction<_VoidFn>(StoreClockAddr));
        private static _VoidFn _UpdateStorage;
        private static _VoidFn _Update =>
            _UpdateStorage ?? (_UpdateStorage = Memory.CallFunction<_VoidFn>(UpdateAddr));

        public static uint MillisecondsPerGameMinute
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(ms_nMillisecondsPerGameMinuteAddr);
            set => Memory.WriteUInt32(ms_nMillisecondsPerGameMinuteAddr, value);
        }

        public static uint LastClockTick
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(ms_nLastClockTickAddr);
            set => Memory.WriteUInt32(ms_nLastClockTickAddr, value);
        }

        public static ushort GameClockSeconds
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(ms_nGameClockSecondsAddr);
            set => Memory.WriteUInt16(ms_nGameClockSecondsAddr, value);
        }

        public static ushort StoredGameClockSeconds
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(ms_Stored_nGameClockSecondsAddr);
            set => Memory.WriteUInt16(ms_Stored_nGameClockSecondsAddr, value);
        }

        public static byte StoredGameClockHours
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(ms_Stored_nGameClockHoursAddr);
            set => Memory.WriteByte(ms_Stored_nGameClockHoursAddr, value);
        }

        public static bool ClockHasBeenStored
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(bClockHasBeenStoredAddr);
            set => Memory.Write1bBool(bClockHasBeenStoredAddr, value);
        }

        public static byte StoredGameClockMinutes
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(ms_Stored_nGameClockMinutesAddr);
            set => Memory.WriteByte(ms_Stored_nGameClockMinutesAddr, value);
        }

        public static byte GameClockHours
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(ms_nGameClockHoursAddr);
            set => Memory.WriteByte(ms_nGameClockHoursAddr, value);
        }

        public static byte GameClockMinutes
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(ms_nGameClockMinutesAddr);
            set => Memory.WriteByte(ms_nGameClockMinutesAddr, value);
        }

        /// <summary>Number of minutes until the specified hour/minute.</summary>
        public static uint GetGameClockMinutesUntil(byte hours, byte minutes) => _GetGameClockMinutesUntil(hours, minutes);

        /// <summary>True when the current hour is within [hourA, hourB].</summary>
        public static bool GetIsTimeInRange(byte hourA, byte hourB) => _GetIsTimeInRange(hourA, hourB);

        public static void Initialise(uint millisecondsPerGameMinute) => _Initialise(millisecondsPerGameMinute);
        public static void RestoreClock() => _RestoreClock();
        public static void SetGameClock(byte hours, byte minutes) => _SetGameClock(hours, minutes);
        public static void StoreClock() => _StoreClock();
        public static void Update() => _Update();
    }
}
