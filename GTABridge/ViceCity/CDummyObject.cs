using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CDummyObject wrapper (Vice City 1.0 EN). Size: <b>0x68</b> (extiende CDummy).
    /// Direcciones verificadas contra plugin-sdk (CDummyObject.h/.cpp).
    /// </summary>
    public class CDummyObject : CDummy
    {
        public new const uint _Size = 0x68;

        public CDummyObject(IntPtr address) : base(address) { }
        public CDummyObject(int address) : base(address) { }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisObjFn(IntPtr _this, IntPtr object_);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        /// <summary>CDummyObject::CDummyObject(CObject*) — 0x4E05D0.</summary>
        public static void Construct(IntPtr address, CObject object_)
            => Memory.CallFunction<_ThisObjFn>(0x4E05D0)(address, object_ != null ? (IntPtr)object_.BaseAddress : IntPtr.Zero);

        /// <summary>CDummyObject::CDummyObject() — 0x4E0640.</summary>
        public new static void Construct(IntPtr address) => Memory.CallFunction<_ThisVoidFn>(0x4E0640)(address);
    }
}
