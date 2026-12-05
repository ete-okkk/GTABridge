using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CTrain wrapper (Vice City 1.0 EN). Extiende CVehicle (tamaño 0x2FC).
    /// Offsets/direcciones verificados contra plugin-sdk (CTrain.h/.cpp).
    /// </summary>
    public class CTrain : CVehicle
    {
        /// <summary>Tamaño del objeto en memoria (VALIDATE_SIZE(CTrain, 0x2FC)).</summary>
        public new const uint _Size = 0x2FC;

        public CTrain(IntPtr address) : base(address) { }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _Constructor(IntPtr _this, int modelIndex, byte createdBy);

        /// <summary>CTrain::CTrain(int modelIndex, uchar createdBy) — VC 1.0 EN: 0x5B2D00.</summary>
        public CTrain(int modelIndex, byte createdBy) : base(IntPtr.Zero)
        {
            IntPtr p = New(0x2FC);
            BaseAddress = Memory.CallFunction<_Constructor>(0x5B2D00)(p, modelIndex, createdBy).ToInt32();
        }
    }
}
