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

        private static readonly _BoatThisVectorVoid _AddWakePoint =
            Memory.CallFunction<_BoatThisVectorVoid>(AddWakePointAddr);
        private static readonly _BoatThisVoid _ApplyWaterResistance =
            Memory.CallFunction<_BoatThisVoid>(ApplyWaterResistanceAddr);
        private static readonly _BoatThisVoid _DoDriveByShootings =
            Memory.CallFunction<_BoatThisVoid>(DoDriveByShootingsAddr);
        private static readonly _BoatThisVoid _PruneWakeTrail =
            Memory.CallFunction<_BoatThisVoid>(PruneWakeTrailAddr);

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

        /// <summary><c>CBoat::ApplyWaterResistance</c> (0x59FB30).</summary>
        public void ApplyWaterResistance()
        {
            if (IsValid) _ApplyWaterResistance((IntPtr)BaseAddress);
        }

        /// <summary><c>CBoat::DoDriveByShootings</c> (0x5C9540).</summary>
        public void DoDriveByShootings()
        {
            if (IsValid) _DoDriveByShootings((IntPtr)BaseAddress);
        }
    }
}
