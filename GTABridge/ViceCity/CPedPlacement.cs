using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPedPlacement wrapper (Vice City 1.0 EN). Solo funciones estáticas.
    /// Direcciones verificadas contra plugin-sdk (CPedPlacement.cpp).
    /// </summary>
    public static class CPedPlacement
    {
        private const int FindZCoorForPedAddr = 0x52FA60;
        private const int IsPositionClearForPedAddr = 0x52FBD0;
        private const int IsPositionClearOfCarsAddr = 0x52FBA0;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _FindZCoorForPedFn(ref CVector posn);
        private static readonly _FindZCoorForPedFn _FindZCoorForPed = Memory.CallFunction<_FindZCoorForPedFn>(FindZCoorForPedAddr);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IsPositionClearForPedFn(ref CVector posn, float arg1, int arg2, out IntPtr entity);
        private static readonly _IsPositionClearForPedFn _IsPositionClearForPed = Memory.CallFunction<_IsPositionClearForPedFn>(IsPositionClearForPedAddr);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IsPositionClearOfCarsFn(ref CVector posn);
        private static readonly _IsPositionClearOfCarsFn _IsPositionClearOfCars = Memory.CallFunction<_IsPositionClearOfCarsFn>(IsPositionClearOfCarsAddr);

        /// <summary>Ajusta la coordenada Z para colocar un ped.</summary>
        public static bool FindZCoorForPed(ref CVector posn) => _FindZCoorForPed(ref posn);

        /// <summary>¿La posición está libre para un ped?</summary>
        public static bool IsPositionClearForPed(ref CVector posn, float arg1, int arg2, out IntPtr entity)
            => _IsPositionClearForPed(ref posn, arg1, arg2, out entity);

        /// <summary>¿La posición está libre de coches?</summary>
        public static bool IsPositionClearOfCars(ref CVector posn) => _IsPositionClearOfCars(ref posn);
    }
}
