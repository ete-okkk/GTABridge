using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CProjectile wrapper (Vice City 1.0 EN). Size: <b>0x194</b> (extiende <see cref="CObject"/>).
    /// Dirección del constructor verificada contra plugin-sdk (CProjectile.h/.cpp) y el binario.
    /// </summary>
    public class CProjectile : CObject
    {
        public new const uint _Size = 0x194;

        public CProjectile(IntPtr address) : base(address) { }
        public CProjectile(int address) : base((IntPtr)address) { }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CtorFn(IntPtr _this, int arg0);

        /// <summary>CProjectile::CProjectile(int) — 0x4E8D30 (thiscall).</summary>
        public static void Construct(IntPtr address, int arg0) => Memory.CallFunction<_CtorFn>(0x4E8D30)(address, arg0);
    }
}
