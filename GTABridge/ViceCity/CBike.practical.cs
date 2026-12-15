using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical <see cref="CBike"/> methods (Vice City 1.0 EN, plugin-sdk <c>CBike.cpp</c>
    /// commit 15f15b6).
    /// </summary>
    public partial class CBike
    {
        private const int FixAddr = 0x609F00;
        private const int KnockOffRiderAddr = 0x613920;
        private const int DoDriveByShootingsAddr = 0x5C91E0;
        private const int VehicleDamageAddr = 0x614860;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _BikeThisVoid(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _BikeKnockOffRiderFn(IntPtr _this, eWeaponType weapon,
            byte arg1, IntPtr ped, [MarshalAs(UnmanagedType.U1)] bool arg3);

        private static _BikeThisVoid _FixStorage;
        private static _BikeThisVoid _Fix =>
            _FixStorage ?? (_FixStorage = Memory.CallFunction<_BikeThisVoid>(FixAddr));
        private static _BikeThisVoid _DoDriveByShootingsStorage;
        private static _BikeThisVoid _DoDriveByShootings =>
            _DoDriveByShootingsStorage ?? (_DoDriveByShootingsStorage = Memory.CallFunction<_BikeThisVoid>(DoDriveByShootingsAddr));
        private static _BikeThisVoid _VehicleDamageStorage;
        private static _BikeThisVoid _VehicleDamage =>
            _VehicleDamageStorage ?? (_VehicleDamageStorage = Memory.CallFunction<_BikeThisVoid>(VehicleDamageAddr));
        private static _BikeKnockOffRiderFn _KnockOffRiderStorage;
        private static _BikeKnockOffRiderFn _KnockOffRider =>
            _KnockOffRiderStorage ?? (_KnockOffRiderStorage = Memory.CallFunction<_BikeKnockOffRiderFn>(KnockOffRiderAddr));

        /// <summary><c>CBike::Fix</c> (0x609F00).</summary>
        public void Fix()
        {
            if (IsValid) _Fix((IntPtr)BaseAddress);
        }

        /// <summary>
        /// <c>CBike::DoDriveByShootings</c> (0x5C91E0). The native reads the driver/rider
        /// pointer at +0x1A8 without checking it, so an empty bike is a no-op here.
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

        /// <summary><c>CBike::VehicleDamage</c> (0x614860).</summary>
        public void VehicleDamage()
        {
            if (IsValid) _VehicleDamage((IntPtr)BaseAddress);
        }

        /// <summary><c>CBike::KnockOffRider</c> (0x613920); ped may be null.</summary>
        public CPed KnockOffRider(eWeaponType weapon, byte arg1, CPed ped, bool arg3)
        {
            if (!IsValid || (uint)weapon > (uint)eWeaponType.WEAPONTYPE_ANYWEAPON)
                return null;
            if (ped != null && !ped.IsValid)
                return null;
            IntPtr pedPtr = ped != null ? (IntPtr)ped.BaseAddress : IntPtr.Zero;
            IntPtr result = _KnockOffRider((IntPtr)BaseAddress, weapon, arg1, pedPtr, arg3);
            if (result == IntPtr.Zero || !CEntity.IsValidAddress(result.ToInt32()))
                return null;
            return new CPed(result);
        }
    }
}
