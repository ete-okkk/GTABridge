using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CTrafficLights wrapper (Vice City 1.0 EN). Solo funciones estáticas (cdecl).
    /// Direcciones verificadas contra plugin-sdk (CTrafficLights.h / meta.CTrafficLights.h).
    /// Nota: el header declara <c>void ShouldCarStopForBridge()</c> sin argumentos, pero el
    /// binario usa la firma real del juego (ver meta.CTrafficLights.h).
    /// </summary>
    public static class CTrafficLights
    {
        private const int DisplayActualLightAddr = 0x463F90;
        private const int LightForPedsAddr = 0x465BE0;
        private const int ScanForLightsOnMapAddr = 0x4661C0;
        private const int ShouldCarStopForBridgeAddr = 0x463F80;
        private const int ShouldCarStopForLightAddr = 0x465C10;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrVoidFn(IntPtr entity);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _NoArgVoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrBoolVoidFn(IntPtr vehicle, [MarshalAs(UnmanagedType.U1)] bool arg2);

        private static readonly _PtrVoidFn Call_DisplayActualLight = Memory.CallFunction<_PtrVoidFn>(DisplayActualLightAddr);
        private static readonly _NoArgVoidFn Call_LightForPeds = Memory.CallFunction<_NoArgVoidFn>(LightForPedsAddr);
        private static readonly _NoArgVoidFn Call_ScanForLightsOnMap = Memory.CallFunction<_NoArgVoidFn>(ScanForLightsOnMapAddr);
        private static readonly _NoArgVoidFn Call_ShouldCarStopForBridge = Memory.CallFunction<_NoArgVoidFn>(ShouldCarStopForBridgeAddr);
        private static readonly _PtrBoolVoidFn Call_ShouldCarStopForLight = Memory.CallFunction<_PtrBoolVoidFn>(ShouldCarStopForLightAddr);

        public static void DisplayActualLight(CEntity entity) => Call_DisplayActualLight((IntPtr)entity.BaseAddress);
        public static void LightForPeds() => Call_LightForPeds();
        public static void ScanForLightsOnMap() => Call_ScanForLightsOnMap();
        public static void ShouldCarStopForBridge() => Call_ShouldCarStopForBridge();

        public static void ShouldCarStopForLight(CVehicle vehicle, bool arg2)
            => Call_ShouldCarStopForLight((IntPtr)vehicle.BaseAddress, arg2);
    }
}
