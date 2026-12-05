using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CBuilding wrapper (Vice City 1.0 EN). Size: <b>0x64</b> (extiende CEntity).
    /// Direcciones verificadas contra plugin-sdk (CBuilding.h/.cpp) y el binario
    /// (<c>operator new</c> 0x407E10 usa el pool de buildings @0x97F240).
    /// </summary>
    public class CBuilding : CEntity
    {
        public new const uint _Size = 0x64;

        public CBuilding(IntPtr address) : base(address) { }
        public CBuilding(int address) : base((IntPtr)address) { }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisPtrFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIntFn(IntPtr _this, int modelIndex);

        /// <summary>CBuilding::GetIsATreadable — vtable[17] (devuelve CTreadable* o null).</summary>
        public IntPtr GetIsATreadable() => Memory.CallVirtualFunction<_ThisPtrFn>(BaseAddress, 17)((IntPtr)BaseAddress);

        /// <summary>CBuilding::ReplaceWithNewModel — 0x407DB0.</summary>
        public void ReplaceWithNewModel(int modelIndex) => Memory.CallFunction<_ThisIntFn>(0x407DB0)((IntPtr)BaseAddress, modelIndex);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _NewFn(uint size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _NoArgVoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ThisCtorFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PtrBoolFn(IntPtr p);

        /// <summary>CBuilding::operator new — 0x407E10.</summary>
        public static IntPtr OperatorNew(uint size) => Memory.CallFunction<_NewFn>(0x407E10)(size);

        /// <summary>CBuilding::CBuilding — 0x407E40 (thiscall via cdecl shim).</summary>
        public static void Construct(IntPtr address) => Memory.CallFunction<_ThisCtorFn>(0x407E40)(address);

        /// <summary>IsBuildingPointerValid — 0x407D30.</summary>
        public static bool IsBuildingPointerValid(CBuilding building)
            => Memory.CallFunction<_PtrBoolFn>(0x407D30)(building != null ? (IntPtr)building.BaseAddress : IntPtr.Zero);
    }
}
