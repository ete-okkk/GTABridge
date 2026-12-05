using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPager wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Mensajes del buscapersonas. Direcciones verificadas contra plugin-sdk (CPager.h/.cpp).
    /// (La instancia global vive en 0x978AA8; <c>CUserDisplay::Process</c> la usa.)
    /// </summary>
    public static class CPager
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        /// <summary>CPager::ClearMessages — 0x584B40.</summary>
        public static void ClearMessages() => Memory.CallFunction<_VoidFn>(0x584B40)();
        /// <summary>CPager::Display — 0x584B90.</summary>
        public static void Display() => Memory.CallFunction<_VoidFn>(0x584B90)();
        /// <summary>CPager::Init — 0x584DB0.</summary>
        public static void Init() => Memory.CallFunction<_VoidFn>(0x584DB0)();
        /// <summary>CPager::Process — 0x584C40.</summary>
        public static void Process() => Memory.CallFunction<_VoidFn>(0x584C40)();
    }
}
