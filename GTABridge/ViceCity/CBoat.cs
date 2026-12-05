using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CBoat wrapper (Vice City 1.0 EN). Extiende CVehicle (tamaño 0x4C0).
    /// Offsets/direcciones verificados contra plugin-sdk (CBoat.h/.cpp).
    /// </summary>
    public class CBoat : CVehicle
    {
        /// <summary>Tamaño del objeto en memoria (VALIDATE_SIZE(CBoat, 0x4C0)).</summary>
        public new const uint _Size = 0x4C0;

        public CBoat(IntPtr address) : base(address) { }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _Constructor(IntPtr _this, int modelIndex, byte createdBy);

        /// <summary>CBoat::CBoat(int modelIndex, uchar createdBy) — VC 1.0 EN: 0x5A6470.</summary>
        public CBoat(int modelIndex, byte createdBy) : base(IntPtr.Zero)
        {
            IntPtr p = New(0x4C0);
            BaseAddress = Memory.CallFunction<_Constructor>(0x5A6470)(p, modelIndex, createdBy).ToInt32();
        }
    }
}
