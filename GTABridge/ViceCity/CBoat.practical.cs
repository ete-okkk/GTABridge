using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical <see cref="CBoat"/> methods (Vice City 1.0 EN, plugin-sdk <c>CBoat.cpp</c>
    /// commit 15f15b6).
    /// </summary>
    public partial class CBoat
    {
        private const int AddWakePointAddr = 0x59F580;
        private const int ApplyWaterResistanceAddr = 0x59FB30;
        private const int DoDriveByShootingsAddr = 0x5C9540;
        private const int PruneWakeTrailAddr = 0x59F6F0;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _BoatThisVoid(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _BoatThisVectorVoid(IntPtr _this, CVector position);

        private static _BoatThisVectorVoid _AddWakePointStorage;
        private static _BoatThisVectorVoid _AddWakePoint =>
            _AddWakePointStorage ?? (_AddWakePointStorage = Memory.CallFunction<_BoatThisVectorVoid>(AddWakePointAddr));
        private static _BoatThisVoid _ApplyWaterResistanceStorage;
        private static _BoatThisVoid _ApplyWaterResistance =>
            _ApplyWaterResistanceStorage ?? (_ApplyWaterResistanceStorage = Memory.CallFunction<_BoatThisVoid>(ApplyWaterResistanceAddr));
        private static _BoatThisVoid _DoDriveByShootingsStorage;
        private static _BoatThisVoid _DoDriveByShootings =>
            _DoDriveByShootingsStorage ?? (_DoDriveByShootingsStorage = Memory.CallFunction<_BoatThisVoid>(DoDriveByShootingsAddr));
        private static _BoatThisVoid _PruneWakeTrailStorage;
        private static _BoatThisVoid _PruneWakeTrail =>
            _PruneWakeTrailStorage ?? (_PruneWakeTrailStorage = Memory.CallFunction<_BoatThisVoid>(PruneWakeTrailAddr));

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        /// <summary><c>CBoat::AddWakePoint</c> (0x59F580).</summary>
        public void AddWakePoint(CVector position)
        {
            if (!IsValid || !IsFinite(position.X) || !IsFinite(position.Y) || !IsFinite(position.Z))
                return;
            _AddWakePoint((IntPtr)BaseAddress, position);
        }

        /// <summary><c>CBoat::PruneWakeTrail</c> (0x59F6F0).</summary>
        public void PruneWakeTrail()
        {
            if (IsValid) _PruneWakeTrail((IntPtr)BaseAddress);
        }

        /// <summary>
        /// <c>CBoat::ApplyWaterResistance</c> (0x59FB30). The native dereferences
        /// <c>m_pBoatHandling</c> (+0x2F0), so a missing handling block is a no-op here.
        /// </summary>
        public void ApplyWaterResistance()
        {
            if (!IsValid)
                return;
            int boatHandling;
            if (!Memory.TryReadPointer(BaseAddress + 0x2F0, out boatHandling) ||
                boatHandling == 0)
                return;
            _ApplyWaterResistance((IntPtr)BaseAddress);
        }

        /// <summary>
        /// <c>CBoat::DoDriveByShootings</c> (0x5C9540). The native reads the driver pointer
        /// at +0x1A8 without checking it, so an empty boat is a no-op here.
        /// </summary>
        public void DoDriveByShootings()
        {
            if (!IsValid)
                return;
            CPed driver = Driver;
            if (driver == null || !driver.IsValid)
                return;
            _DoDriveByShootings((IntPtr)BaseAddress);
        }
    }
}
