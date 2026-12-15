using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical <see cref="CHeli"/> methods (Vice City 1.0 EN, plugin-sdk <c>CHeli.cpp</c>
    /// commit 15f15b6).
    /// </summary>
    public partial class CHeli
    {
        private const int SendDownSwatAddr = 0x5ABE20;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _HeliThisBool(IntPtr _this);

        private static _HeliThisBool _SendDownSwatStorage;
        private static _HeliThisBool _SendDownSwat =>
            _SendDownSwatStorage ?? (_SendDownSwatStorage = Memory.CallFunction<_HeliThisBool>(SendDownSwatAddr));

        /// <summary><c>CHeli::SendDownSwat</c> (0x5ABE20).</summary>
        public bool SendDownSwat()
        {
            return IsValid && _SendDownSwat((IntPtr)BaseAddress);
        }
    }
}
