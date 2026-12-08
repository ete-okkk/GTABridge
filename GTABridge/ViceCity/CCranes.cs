using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CCranes wrapper (Vice City 1.0 EN). Everything is static (cdecl).
    /// Addresses verified against plugin-sdk (CCranes.h/.cpp) and the binary
    /// (<c>InitCranes</c> 0x5A94B0 writes 0x9B6CE4; <c>IsThisCarBeingTargetted</c> 0x5A7A80 uses 0x974C34).
    /// </summary>
    public static class CCranes
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _PtrIntFn(IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _UShortVoidFn(ushort v);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _UShortBoolFn(ushort v);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VehBoolFn(IntPtr vehicle);

        /// <summary>CCranes::InitCranes — 0x5A94B0.</summary>
        public static void InitCranes() => Memory.CallFunction<_VoidFn>(0x5A94B0)();
        /// <summary>CCranes::UpdateCranes — 0x5A92E0.</summary>
        public static void UpdateCranes() => Memory.CallFunction<_VoidFn>(0x5A92E0)();
        /// <summary>CCranes::AddThisOneCrane — 0x5A93C0.</summary>
        public static int AddThisOneCrane(CEntity entity)
            => Memory.CallFunction<_PtrIntFn>(0x5A93C0)(entity != null ? (IntPtr)entity.BaseAddress : IntPtr.Zero);
        /// <summary>CCranes::DoesMilitaryCraneHaveThisOneAlready — 0x5A7F90.</summary>
        public static bool DoesMilitaryCraneHaveThisOneAlready(ushort v) => Memory.CallFunction<_UShortBoolFn>(0x5A7F90)(v);
        /// <summary>CCranes::RegisterCarForMilitaryCrane — 0x5A7EF0.</summary>
        public static void RegisterCarForMilitaryCrane(ushort v) => Memory.CallFunction<_UShortVoidFn>(0x5A7EF0)(v);
        /// <summary>CCranes::IsThisCarBeingCarriedByAnyCrane — 0x5A7AB0.</summary>
        public static bool IsThisCarBeingCarriedByAnyCrane(CVehicle vehicle)
            => Memory.CallFunction<_VehBoolFn>(0x5A7AB0)(vehicle != null ? (IntPtr)vehicle.BaseAddress : IntPtr.Zero);
        /// <summary>CCranes::IsThisCarBeingTargettedByAnyCrane — 0x5A7A80.</summary>
        public static bool IsThisCarBeingTargettedByAnyCrane(CVehicle vehicle)
            => Memory.CallFunction<_VehBoolFn>(0x5A7A80)(vehicle != null ? (IntPtr)vehicle.BaseAddress : IntPtr.Zero);
    }
}
