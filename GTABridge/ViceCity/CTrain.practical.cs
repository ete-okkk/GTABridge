using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical <see cref="CTrain"/> methods (Vice City 1.0 EN, plugin-sdk <c>CTrain.cpp</c>
    /// commit 15f15b6).
    /// </summary>
    public partial class CTrain
    {
        private const int AddPassengerAddr = 0x5B2C60;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _TrainThisPedVoid(IntPtr _this, IntPtr ped);

        private static _TrainThisPedVoid _AddPassengerStorage;
        private static _TrainThisPedVoid _AddPassenger =>
            _AddPassengerStorage ?? (_AddPassengerStorage = Memory.CallFunction<_TrainThisPedVoid>(AddPassengerAddr));

        /// <summary>
        /// <c>CTrain::AddPassenger</c> (0x5B2C60). The native implementation is empty; it is
        /// wrapped for API parity with the plugin-sdk header and hides
        /// <see cref="CVehicle.AddPassenger(CPed)"/>.
        /// </summary>
        public new void AddPassenger(CPed ped)
        {
            if (!IsValid || ped == null || !ped.IsValid)
                return;
            _AddPassenger((IntPtr)BaseAddress, (IntPtr)ped.BaseAddress);
        }
    }
}
