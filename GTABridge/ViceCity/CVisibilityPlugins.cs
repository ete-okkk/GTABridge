using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CVisibilityPlugins wrapper (Vice City 1.0 EN). Static members only (cdecl). Addresses verified against plugin-sdk (CVisibilityPlugins.cpp).</summary>
    public static class CVisibilityPlugins
    {
        private const int SetAtomicRenderCallbackAddr = 0x581940;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrPtrVoidFn(IntPtr atomic, IntPtr callback);
        private static readonly _PtrPtrVoidFn Call_SetAtomicRenderCallback = Memory.CallFunction<_PtrPtrVoidFn>(SetAtomicRenderCallbackAddr);

        /// <summary>Assigns the render callback to an atomic.</summary>
        public static void SetAtomicRenderCallback(IntPtr atomic, IntPtr callback) => Call_SetAtomicRenderCallback(atomic, callback);
    }
}
