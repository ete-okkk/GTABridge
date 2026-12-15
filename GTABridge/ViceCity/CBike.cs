using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CBike wrapper (Vice City 1.0 EN). Extends CVehicle (size 0x4EC). Offsets/addresses verified against plugin-sdk (CBike.h/.cpp).</summary>
    public partial class CBike : CVehicle
    {
        /// <summary>Size of the object in memory (VALIDATE_SIZE(CBike, 0x4EC)).</summary>
        public new const uint _Size = 0x4EC;

        public CBike(IntPtr address) : base(address) { }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _Constructor(IntPtr _this, int modelIndex, byte createdBy);

        /// <summary>CBike::CBike(int modelIndex, uchar createdBy) â€” VC 1.0 EN: 0x615740.</summary>
        public CBike(int modelIndex, byte createdBy) : base(IntPtr.Zero)
        {
            IntPtr p = New(0x4EC);
            BaseAddress = Memory.CallFunction<_Constructor>(0x615740)(p, modelIndex, createdBy).ToInt32();
        }
    }
}
