using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CCrane wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Direcciones verificadas contra plugin-sdk (CCrane.h/.cpp).
    /// </summary>
    public static class CCrane
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        /// <summary>CCrane::RotateCarriedCarProperly — 0x5A8310.</summary>
        public static void RotateCarriedCarProperly() => Memory.CallFunction<_VoidFn>(0x5A8310)();
        /// <summary>CCrane::SetHookMatrix — 0x5A7B00.</summary>
        public static void SetHookMatrix() => Memory.CallFunction<_VoidFn>(0x5A7B00)();
        /// <summary>CCrane::Update — 0x5A8460.</summary>
        public static void Update() => Memory.CallFunction<_VoidFn>(0x5A8460)();
    }
}
