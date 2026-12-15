using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CPedPlacement wrapper (Vice City 1.0 EN). Static functions only. Addresses verified against plugin-sdk (CPedPlacement.cpp).</summary>
    public static class CPedPlacement
    {
        private const int FindZCoorForPedAddr = 0x52FA60;
        private const int IsPositionClearForPedAddr = 0x52FBD0;
        private const int IsPositionClearOfCarsAddr = 0x52FBA0;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _FindZCoorForPedFn(ref CVector posn);
        private static _FindZCoorForPedFn _FindZCoorForPedStorage;
        private static _FindZCoorForPedFn _FindZCoorForPed =>
            _FindZCoorForPedStorage ?? (_FindZCoorForPedStorage = Memory.CallFunction<_FindZCoorForPedFn>(FindZCoorForPedAddr));

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IsPositionClearForPedFn(ref CVector posn, float arg1, int arg2, out IntPtr entity);
        private static _IsPositionClearForPedFn _IsPositionClearForPedStorage;
        private static _IsPositionClearForPedFn _IsPositionClearForPed =>
            _IsPositionClearForPedStorage ?? (_IsPositionClearForPedStorage = Memory.CallFunction<_IsPositionClearForPedFn>(IsPositionClearForPedAddr));

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IsPositionClearOfCarsFn(ref CVector posn);
        private static _IsPositionClearOfCarsFn _IsPositionClearOfCarsStorage;
        private static _IsPositionClearOfCarsFn _IsPositionClearOfCars =>
            _IsPositionClearOfCarsStorage ?? (_IsPositionClearOfCarsStorage = Memory.CallFunction<_IsPositionClearOfCarsFn>(IsPositionClearOfCarsAddr));

        /// <summary>Adjusts the Z coordinate to place a ped.</summary>
        public static bool FindZCoorForPed(ref CVector posn) => _FindZCoorForPed(ref posn);

        /// <summary>Is the position clear for a ped?</summary>
        public static bool IsPositionClearForPed(ref CVector posn, float arg1, int arg2, out IntPtr entity)
            => _IsPositionClearForPed(ref posn, arg1, arg2, out entity);

        /// <summary>Is the position free of cars?</summary>
        public static bool IsPositionClearOfCars(ref CVector posn) => _IsPositionClearOfCars(ref posn);
    }
}
