using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CTreadable wrapper (Vice City 1.0 EN). Size: <b>0x64</b> (extiende <see cref="CBuilding"/>).
    /// Direcciones verificadas contra plugin-sdk (CTreadable.h/.cpp) y el binario
    /// (<c>operator new</c> 0x407FF0 usa el pool de buildings @0x97F240).
    /// </summary>
    public class CTreadable : CBuilding
    {
        public new const uint _Size = 0x64;

        public CTreadable(IntPtr address) : base(address) { }
        public CTreadable(int address) : base((IntPtr)address) { }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _NewFn(uint size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ThisCtorFn(IntPtr _this);

        /// <summary>CTreadable::operator new — 0x407FF0.</summary>
        public new static IntPtr OperatorNew(uint size) => Memory.CallFunction<_NewFn>(0x407FF0)(size);

        /// <summary>CTreadable::CTreadable — 0x408020 (thiscall via cdecl shim).</summary>
        public new static void Construct(IntPtr address) => Memory.CallFunction<_ThisCtorFn>(0x408020)(address);
    }
}
