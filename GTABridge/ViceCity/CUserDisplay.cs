using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CUserDisplay wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Globales: <c>OnscnTimer</c> @ <b>0x9B6CF8</b>, <c>CurrentVehicle</c> @ <b>0x9B6A80</b>
    /// (verificado en el binario: <c>Process</c> 0x4D1400 y <c>Init</c> 0x4D1490 los usan).
    /// </summary>
    public static class CUserDisplay
    {
        public const int OnscnTimerAddress = 0x9B6CF8;
        public const int CurrentVehicleAddress = 0x9B6A80;

        public static COnscreenTimer OnscnTimer => new COnscreenTimer(OnscnTimerAddress);
        public static CCurrentVehicle CurrentVehicle => new CCurrentVehicle(CurrentVehicleAddress);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        /// <summary>CUserDisplay::Init — 0x4D1490.</summary>
        public static void Init() => Memory.CallFunction<_VoidFn>(0x4D1490)();
        /// <summary>CUserDisplay::Process — 0x4D1400.</summary>
        public static void Process() => Memory.CallFunction<_VoidFn>(0x4D1400)();
    }
}
