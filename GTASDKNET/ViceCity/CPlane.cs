using System;
using System.Runtime.InteropServices;

namespace GTASDK.ViceCity
{
    /// <summary>
    /// CPlane wrapper (Vice City 1.0 EN). Extiende CVehicle (tamaño 0x2B4).
    /// Offsets/direcciones verificados contra plugin-sdk (CPlane.h/.cpp).
    /// </summary>
    public class CPlane : CVehicle
    {
        /// <summary>Tamaño del objeto en memoria (VALIDATE_SIZE(CPlane, 0x2B4)).</summary>
        public new const uint _Size = 0x2B4;

        public CPlane(IntPtr address) : base(address) { }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _Constructor(IntPtr _this, int modelIndex, byte createdBy);

        /// <summary>CPlane::CPlane(int modelIndex, uchar createdBy) — VC 1.0 EN: 0x5B2B50.</summary>
        public CPlane(int modelIndex, byte createdBy) : base(IntPtr.Zero)
        {
            IntPtr p = New(0x2B4);
            BaseAddress = Memory.CallFunction<_Constructor>(0x5B2B50)(p, modelIndex, createdBy).ToInt32();
        }
    }
}
