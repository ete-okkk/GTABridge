using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical <see cref="CAutomobile"/> methods (Vice City 1.0 EN, addresses from plugin-sdk
    /// <c>CAutomobile.cpp</c> commit 15f15b6). Every entry point validates <c>this</c>, enum
    /// values, finite floats and any ped argument before calling the native method.
    /// </summary>
    public partial class CAutomobile
    {
        private const int DoDriveByShootingsAddr = 0x5C97B0;
        private const int FixAddr = 0x588530;
        private const int KnockPedOutCarAddr = 0x585F20;
        private const int PlaceOnRoadProperlyAddr = 0x586110;
        private const int PopBootAddr = 0x585E60;
        private const int SetBumperDamageAddr = 0x59B370;
        private const int SetDoorDamageAddr = 0x59B150;
        private const int SetPanelDamageAddr = 0x59B2A0;
        private const int SetTaxiLightAddr = 0x5882F0;
        private const int VehicleDamageAddr = 0x59B550;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _AutoThisVoid(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _AutoThisU1Void(IntPtr _this, [MarshalAs(UnmanagedType.U1)] bool flag);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _AutoThisIntPanelU1Void(IntPtr _this, int nodeIndex, ePanels panel,
            [MarshalAs(UnmanagedType.U1)] bool flag);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _AutoThisIntDoorU1Void(IntPtr _this, int nodeIndex, eDoors door,
            [MarshalAs(UnmanagedType.U1)] bool flag);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _AutoThisFloatIntVoid(IntPtr _this, float damageIntensity, int arg1);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _AutoThisWeaponUShortPedPtr(IntPtr _this, eWeaponType weapon,
            ushort arg1, IntPtr ped);

        private static _AutoThisVoid _DoDriveByShootingsStorage;
        private static _AutoThisVoid _DoDriveByShootings =>
            _DoDriveByShootingsStorage ?? (_DoDriveByShootingsStorage = Memory.CallFunction<_AutoThisVoid>(DoDriveByShootingsAddr));
        private static _AutoThisVoid _FixStorage;
        private static _AutoThisVoid _Fix =>
            _FixStorage ?? (_FixStorage = Memory.CallFunction<_AutoThisVoid>(FixAddr));
        private static _AutoThisWeaponUShortPedPtr _KnockPedOutCarStorage;
        private static _AutoThisWeaponUShortPedPtr _KnockPedOutCar =>
            _KnockPedOutCarStorage ?? (_KnockPedOutCarStorage = Memory.CallFunction<_AutoThisWeaponUShortPedPtr>(KnockPedOutCarAddr));
        private static _AutoThisVoid _PlaceOnRoadProperlyStorage;
        private static _AutoThisVoid _PlaceOnRoadProperly =>
            _PlaceOnRoadProperlyStorage ?? (_PlaceOnRoadProperlyStorage = Memory.CallFunction<_AutoThisVoid>(PlaceOnRoadProperlyAddr));
        private static _AutoThisVoid _PopBootStorage;
        private static _AutoThisVoid _PopBoot =>
            _PopBootStorage ?? (_PopBootStorage = Memory.CallFunction<_AutoThisVoid>(PopBootAddr));
        private static _AutoThisIntPanelU1Void _SetBumperDamageStorage;
        private static _AutoThisIntPanelU1Void _SetBumperDamage =>
            _SetBumperDamageStorage ?? (_SetBumperDamageStorage = Memory.CallFunction<_AutoThisIntPanelU1Void>(SetBumperDamageAddr));
        private static _AutoThisIntDoorU1Void _SetDoorDamageStorage;
        private static _AutoThisIntDoorU1Void _SetDoorDamage =>
            _SetDoorDamageStorage ?? (_SetDoorDamageStorage = Memory.CallFunction<_AutoThisIntDoorU1Void>(SetDoorDamageAddr));
        private static _AutoThisIntPanelU1Void _SetPanelDamageStorage;
        private static _AutoThisIntPanelU1Void _SetPanelDamage =>
            _SetPanelDamageStorage ?? (_SetPanelDamageStorage = Memory.CallFunction<_AutoThisIntPanelU1Void>(SetPanelDamageAddr));
        private static _AutoThisU1Void _SetTaxiLightStorage;
        private static _AutoThisU1Void _SetTaxiLight =>
            _SetTaxiLightStorage ?? (_SetTaxiLightStorage = Memory.CallFunction<_AutoThisU1Void>(SetTaxiLightAddr));
        private static _AutoThisFloatIntVoid _VehicleDamageStorage;
        private static _AutoThisFloatIntVoid _VehicleDamage =>
            _VehicleDamageStorage ?? (_VehicleDamageStorage = Memory.CallFunction<_AutoThisFloatIntVoid>(VehicleDamageAddr));

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool ValidNodeIndex(int nodeIndex)
        {
            return nodeIndex >= 0 && nodeIndex <= 19;
        }

        /// <summary><c>CAutomobile::Fix</c> (0x588530).</summary>
        public void Fix()
        {
            if (IsValid) _Fix((IntPtr)BaseAddress);
        }

        /// <summary>
        /// Closes the boot through the vehicle's virtual <c>OpenDoor</c> (boot node
        /// <c>CAR_BOOT=18</c>, <see cref="eDoors.BOOT"/>, ratio 0). The plugin-sdk symbol
        /// named <c>CloseBoot</c> at 0x585D80 is really the side-door closer (it only touches
        /// doors 2..5), so it does not close the boot.
        /// </summary>
        public void CloseBoot()
        {
            if (IsValid)
                OpenDoor(18, eDoors.BOOT, 0f);
        }

        /// <summary><c>CAutomobile::PopBoot</c> (0x585E60).</summary>
        public void PopBoot()
        {
            if (IsValid) _PopBoot((IntPtr)BaseAddress);
        }

        /// <summary><c>CAutomobile::PlaceOnRoadProperly</c> (0x586110).</summary>
        public void PlaceOnRoadProperly()
        {
            if (IsValid) _PlaceOnRoadProperly((IntPtr)BaseAddress);
        }

        /// <summary><c>CAutomobile::SetTaxiLight</c> (0x5882F0).</summary>
        public void SetTaxiLight(bool enable)
        {
            if (IsValid) _SetTaxiLight((IntPtr)BaseAddress, enable);
        }

        /// <summary><c>CAutomobile::SetDoorDamage</c> (0x59B150).</summary>
        public void SetDoorDamage(int nodeIndex, eDoors door, bool withoutVisualEffect)
        {
            if (!IsValid || !ValidNodeIndex(nodeIndex) || (int)door < 0 || (int)door > 5)
                return;
            _SetDoorDamage((IntPtr)BaseAddress, nodeIndex, door, withoutVisualEffect);
        }

        /// <summary><c>CAutomobile::SetBumperDamage</c> (0x59B370).</summary>
        public void SetBumperDamage(int nodeIndex, ePanels panel, bool withoutVisualEffect)
        {
            if (!IsValid || !ValidNodeIndex(nodeIndex) || (int)panel < 0 || (int)panel > 6)
                return;
            _SetBumperDamage((IntPtr)BaseAddress, nodeIndex, panel, withoutVisualEffect);
        }

        /// <summary><c>CAutomobile::SetPanelDamage</c> (0x59B2A0).</summary>
        public void SetPanelDamage(int nodeIndex, ePanels panel, bool createWindowGlass)
        {
            if (!IsValid || !ValidNodeIndex(nodeIndex) || (int)panel < 0 || (int)panel > 6)
                return;
            _SetPanelDamage((IntPtr)BaseAddress, nodeIndex, panel, createWindowGlass);
        }

        /// <summary><c>CAutomobile::KnockPedOutCar</c> (0x585F20); ped may be null.</summary>
        public CPed KnockPedOutCar(eWeaponType weapon, ushort arg1, CPed ped)
        {
            if (!IsValid || (uint)weapon > (uint)eWeaponType.WEAPONTYPE_ANYWEAPON)
                return null;
            if (ped != null && !ped.IsValid)
                return null;
            IntPtr pedPtr = ped != null ? (IntPtr)ped.BaseAddress : IntPtr.Zero;
            IntPtr result = _KnockPedOutCar((IntPtr)BaseAddress, weapon, arg1, pedPtr);
            if (result == IntPtr.Zero || !CEntity.IsValidAddress(result.ToInt32()))
                return null;
            return new CPed(result);
        }

        /// <summary>
        /// <c>CAutomobile::DoDriveByShootings</c> (0x5C97B0). The native reads the driver
        /// pointer at +0x1A8 without checking it, so an empty vehicle is a no-op here.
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

        /// <summary><c>CAutomobile::VehicleDamage</c> (0x59B550).</summary>
        public void VehicleDamage(float damageIntensity, int arg1)
        {
            if (IsValid && IsFinite(damageIntensity))
                _VehicleDamage((IntPtr)BaseAddress, damageIntensity, arg1);
        }
    }
}
