using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CTrafficLights wrapper (Vice City 1.0 EN). Static functions only (cdecl).
    /// Addresses verified against plugin-sdk (CTrafficLights.h / meta.CTrafficLights.h).
    /// Note: the header declares <c>void ShouldCarStopForBridge()</c> with no arguments, but
    /// the binary uses the game's real signature (see meta.CTrafficLights.h).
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

        private static _PtrVoidFn Call_DisplayActualLightStorage;
        private static _PtrVoidFn Call_DisplayActualLight =>
            Call_DisplayActualLightStorage ?? (Call_DisplayActualLightStorage = Memory.CallFunction<_PtrVoidFn>(DisplayActualLightAddr));
        private static _NoArgVoidFn Call_LightForPedsStorage;
        private static _NoArgVoidFn Call_LightForPeds =>
            Call_LightForPedsStorage ?? (Call_LightForPedsStorage = Memory.CallFunction<_NoArgVoidFn>(LightForPedsAddr));
        private static _NoArgVoidFn Call_ScanForLightsOnMapStorage;
        private static _NoArgVoidFn Call_ScanForLightsOnMap =>
            Call_ScanForLightsOnMapStorage ?? (Call_ScanForLightsOnMapStorage = Memory.CallFunction<_NoArgVoidFn>(ScanForLightsOnMapAddr));
        private static _NoArgVoidFn Call_ShouldCarStopForBridgeStorage;
        private static _NoArgVoidFn Call_ShouldCarStopForBridge =>
            Call_ShouldCarStopForBridgeStorage ?? (Call_ShouldCarStopForBridgeStorage = Memory.CallFunction<_NoArgVoidFn>(ShouldCarStopForBridgeAddr));
        private static _PtrBoolVoidFn Call_ShouldCarStopForLightStorage;
        private static _PtrBoolVoidFn Call_ShouldCarStopForLight =>
            Call_ShouldCarStopForLightStorage ?? (Call_ShouldCarStopForLightStorage = Memory.CallFunction<_PtrBoolVoidFn>(ShouldCarStopForLightAddr));

        public static void DisplayActualLight(CEntity entity) => Call_DisplayActualLight((IntPtr)entity.BaseAddress);
        public static void LightForPeds() => Call_LightForPeds();
        public static void ScanForLightsOnMap() => Call_ScanForLightsOnMap();
        public static void ShouldCarStopForBridge() => Call_ShouldCarStopForBridge();

        public static void ShouldCarStopForLight(CVehicle vehicle, bool arg2)
            => Call_ShouldCarStopForLight((IntPtr)vehicle.BaseAddress, arg2);
    }
}
