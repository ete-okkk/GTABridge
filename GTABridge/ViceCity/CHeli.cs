using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CHeli wrapper (Vice City 1.0 EN). Extiende CVehicle (tamaño 0x360).
    /// Offsets/direcciones verificados contra plugin-sdk (CHeli.h/.cpp).
    /// </summary>
    public class CHeli : CVehicle
    {
        /// <summary>Tamaño del objeto en memoria (VALIDATE_SIZE(CHeli, 0x360)).</summary>
        public new const uint _Size = 0x360;

        public CHeli(IntPtr address) : base(address) { }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _Constructor(IntPtr _this, int modelIndex, byte createdBy);

        /// <summary>CHeli::CHeli(int modelIndex, uchar createdBy) — VC 1.0 EN: 0x5AF7F0.</summary>
        public CHeli(int modelIndex, byte createdBy) : base(IntPtr.Zero)
        {
            IntPtr p = New(0x360);
            BaseAddress = Memory.CallFunction<_Constructor>(0x5AF7F0)(p, modelIndex, createdBy).ToInt32();
        }
    }
}
