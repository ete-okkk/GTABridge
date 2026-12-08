using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CTimeCycle wrapper (Vice City 1.0 EN). Everything is static (cdecl).
    /// Addresses verified against plugin-sdk (CTimeCycle.h/.cpp) and the binary
    /// (0x4CEA40 reads <c>CClock::ms_nGameClockSeconds</c> @0xA10A3C).
    /// </summary>
    public static class CTimeCycle
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _BoolArgFn([MarshalAs(UnmanagedType.U1)] bool arg1);

        /// <summary>CTimeCycle::Initialise — 0x4D05E0.</summary>
        public static void Initialise() => Memory.CallFunction<_VoidFn>(0x4D05E0)();

        /// <summary>CTimeCycle::StopExtraColour — 0x4CE9E0.</summary>
        public static void StopExtraColour(bool arg1) => Memory.CallFunction<_BoolArgFn>(0x4CE9E0)(arg1);

        /// <summary>CTimeCycle::Update — 0x4CEA40.</summary>
        public static void Update() => Memory.CallFunction<_VoidFn>(0x4CEA40)();
    }
}
