using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical <see cref="CVehicle"/> methods (Vice City 1.0 EN). Virtual entries follow
    /// plugin-sdk's vtable indices; non-virtual entries use their documented thiscall address
    /// from <c>CVehicle.cpp</c> (commit 15f15b6). Every call validates the vehicle pointer and
    /// any entity/ped argument before reaching the native method.
    /// </summary>
    public partial class CVehicle
    {
        // Vtable indices (0 is the destructor; see plugin-sdk CVehicle.cpp comments).
        private const uint VtProcessControlInputs = 18;
        private const uint VtGetComponentWorldPosition = 19;
        private const uint VtIsComponentPresent = 20;
        private const uint VtSetComponentRotation = 21;
        private const uint VtOpenDoor = 22;
        private const uint VtProcessOpenDoor = 23;
        private const uint VtIsDoorReady = 24;
        private const uint VtIsDoorFullyOpen = 25;
        private const uint VtIsDoorClosed = 26;
        private const uint VtIsDoorMissing = 27;
        private const uint VtIsDoorReadyUInt = 28;
        private const uint VtIsDoorMissingUInt = 29;
        private const uint VtIsOpenTopCar = 30;
        private const uint VtRemoveRefsToVehicle = 31;
        private const uint VtBlowUpCar = 32;
        private const uint VtSetUpWheelColModel = 33;
        private const uint VtBurstTyre = 34;
        private const uint VtIsRoomForPedToLeaveCar = 35;
        private const uint VtIsClearToDriveAway = 36;
        private const uint VtGetHeightAboveRoad = 37;
        private const uint VtPlayCarHorn = 38;

        // Non-virtual thiscall addresses.
        private const int CanPedExitCarAddr = 0x5B8180;
        private const int AddPassengerSeatAddr = 0x5B8D50;
        private const int AddPassengerAddr = 0x5B8E60;
        private const int RemovePassengerAddr = 0x5B8CE0;
        private const int SetDriverAddr = 0x5B89F0;
        private const int IsUpsideDownAddr = 0x5B84F0;
        private const int IsOnItsSideAddr = 0x5B84B0;
        private const int CanPedEnterCarAddr = 0x5B8370;
        private const int ExtinguishCarFireAddr = 0x5B7A80;
        private const int InflictDamageAddr = 0x5B9020;

        // --- Virtual delegates ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _VThisVoid(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VThisBool(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate float _VThisFloat(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _VThisEntityVoid(IntPtr _this, IntPtr entity);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _VThisIntRefVectorVoid(IntPtr _this, int componentId, ref CVector position);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VThisIntBool(IntPtr _this, int componentId);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _VThisIntVectorVoid(IntPtr _this, int componentId, CVector value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _VThisIntDoorFloatVoid(IntPtr _this, int componentId, eDoors door, float ratio);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VThisDoorBool(IntPtr _this, eDoors door);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VThisUIntBool(IntPtr _this, uint door);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VThisByteU1Bool(IntPtr _this, byte tyreComponentId,
            [MarshalAs(UnmanagedType.U1)] bool physicalEffect);

        // --- Non-virtual delegates ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VehicleThisU1Bool(IntPtr _this, [MarshalAs(UnmanagedType.U1)] bool flag);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VehicleThisPedBool(IntPtr _this, IntPtr ped);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _VehicleThisPedByteBool(IntPtr _this, IntPtr ped, byte seatNumber);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _VehicleThisPedVoid(IntPtr _this, IntPtr ped);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _VehicleThisEntityWeaponFloatVectorVoid(IntPtr _this, IntPtr damager,
            eWeaponType weapon, float intensity, CVector coords);

        private static _VehicleThisU1Bool _CanPedExitCarStorage;
        private static _VehicleThisU1Bool _CanPedExitCar =>
            _CanPedExitCarStorage ?? (_CanPedExitCarStorage = Memory.CallFunction<_VehicleThisU1Bool>(CanPedExitCarAddr));
        private static _VehicleThisPedByteBool _AddPassengerSeatStorage;
        private static _VehicleThisPedByteBool _AddPassengerSeat =>
            _AddPassengerSeatStorage ?? (_AddPassengerSeatStorage = Memory.CallFunction<_VehicleThisPedByteBool>(AddPassengerSeatAddr));
        private static _VehicleThisPedBool _AddPassengerStorage;
        private static _VehicleThisPedBool _AddPassenger =>
            _AddPassengerStorage ?? (_AddPassengerStorage = Memory.CallFunction<_VehicleThisPedBool>(AddPassengerAddr));
        private static _VehicleThisPedVoid _RemovePassengerStorage;
        private static _VehicleThisPedVoid _RemovePassenger =>
            _RemovePassengerStorage ?? (_RemovePassengerStorage = Memory.CallFunction<_VehicleThisPedVoid>(RemovePassengerAddr));
        private static _VehicleThisPedVoid _SetDriverStorage;
        private static _VehicleThisPedVoid _SetDriver =>
            _SetDriverStorage ?? (_SetDriverStorage = Memory.CallFunction<_VehicleThisPedVoid>(SetDriverAddr));
        private static _VThisBool _IsUpsideDownStorage;
        private static _VThisBool _IsUpsideDown =>
            _IsUpsideDownStorage ?? (_IsUpsideDownStorage = Memory.CallFunction<_VThisBool>(IsUpsideDownAddr));
        private static _VThisBool _IsOnItsSideStorage;
        private static _VThisBool _IsOnItsSide =>
            _IsOnItsSideStorage ?? (_IsOnItsSideStorage = Memory.CallFunction<_VThisBool>(IsOnItsSideAddr));
        private static _VThisBool _CanPedEnterCarStorage;
        private static _VThisBool _CanPedEnterCar =>
            _CanPedEnterCarStorage ?? (_CanPedEnterCarStorage = Memory.CallFunction<_VThisBool>(CanPedEnterCarAddr));
        private static _VThisVoid _ExtinguishCarFireStorage;
        private static _VThisVoid _ExtinguishCarFire =>
            _ExtinguishCarFireStorage ?? (_ExtinguishCarFireStorage = Memory.CallFunction<_VThisVoid>(ExtinguishCarFireAddr));
        private static _VehicleThisEntityWeaponFloatVectorVoid _InflictDamageStorage;
        private static _VehicleThisEntityWeaponFloatVectorVoid _InflictDamage =>
            _InflictDamageStorage ?? (_InflictDamageStorage = Memory.CallFunction<_VehicleThisEntityWeaponFloatVectorVoid>(InflictDamageAddr));

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsFiniteVector(CVector value)
        {
            return IsFinite(value.X) && IsFinite(value.Y) && IsFinite(value.Z);
        }

        private static bool IsValidPed(CPed ped)
        {
            return ped != null && ped.IsValid;
        }

        private static bool IsOptionalValidEntity(CEntity entity)
        {
            return entity == null || entity.IsValid;
        }

        private const int MaxComponentId = 19;

        /// <summary><c>CVehicle::GetComponentWorldPosition</c> (vtable[19]).</summary>
        public void GetComponentWorldPosition(int componentId, ref CVector position)
        {
            if (!IsValid || componentId < 0 || componentId > MaxComponentId)
                return;
            Memory.CallVirtualFunction<_VThisIntRefVectorVoid>(BaseAddress, VtGetComponentWorldPosition)(
                (IntPtr)BaseAddress, componentId, ref position);
        }

        /// <summary><c>CVehicle::IsComponentPresent</c> (vtable[20]).</summary>
        public bool IsComponentPresent(int componentId)
        {
            if (!IsValid || componentId < 0 || componentId > MaxComponentId)
                return false;
            return Memory.CallVirtualFunction<_VThisIntBool>(BaseAddress, VtIsComponentPresent)(
                (IntPtr)BaseAddress, componentId);
        }

        /// <summary><c>CVehicle::SetComponentRotation</c> (vtable[21]).</summary>
        public void SetComponentRotation(int componentId, CVector rotation)
        {
            if (!IsValid || componentId < 0 || componentId > MaxComponentId || !IsFiniteVector(rotation))
                return;
            Memory.CallVirtualFunction<_VThisIntVectorVoid>(BaseAddress, VtSetComponentRotation)(
                (IntPtr)BaseAddress, componentId, rotation);
        }

        /// <summary><c>CVehicle::OpenDoor</c> (vtable[22]).</summary>
        public void OpenDoor(int componentId, eDoors door, float doorOpenRatio)
        {
            if (!IsValid || componentId < 0 || componentId > MaxComponentId ||
                (int)door < 0 || (int)door > 5 || !IsFinite(doorOpenRatio))
                return;
            Memory.CallVirtualFunction<_VThisIntDoorFloatVoid>(BaseAddress, VtOpenDoor)(
                (IntPtr)BaseAddress, componentId, door, doorOpenRatio);
        }

        /// <summary><c>CVehicle::IsDoorReady(eDoors)</c> (vtable[24]).</summary>
        public bool IsDoorReady(eDoors door)
        {
            if (!IsValid || (int)door < 0 || (int)door > 5)
                return false;
            return Memory.CallVirtualFunction<_VThisDoorBool>(BaseAddress, VtIsDoorReady)(
                (IntPtr)BaseAddress, door);
        }

        /// <summary><c>CVehicle::IsDoorFullyOpen</c> (vtable[25]).</summary>
        public bool IsDoorFullyOpen(eDoors door)
        {
            if (!IsValid || (int)door < 0 || (int)door > 5)
                return false;
            return Memory.CallVirtualFunction<_VThisDoorBool>(BaseAddress, VtIsDoorFullyOpen)(
                (IntPtr)BaseAddress, door);
        }

        /// <summary><c>CVehicle::IsDoorClosed</c> (vtable[26]).</summary>
        public bool IsDoorClosed(eDoors door)
        {
            if (!IsValid || (int)door < 0 || (int)door > 5)
                return false;
            return Memory.CallVirtualFunction<_VThisDoorBool>(BaseAddress, VtIsDoorClosed)(
                (IntPtr)BaseAddress, door);
        }

        /// <summary><c>CVehicle::IsDoorMissing(eDoors)</c> (vtable[27]).</summary>
        public bool IsDoorMissing(eDoors door)
        {
            if (!IsValid || (int)door < 0 || (int)door > 5)
                return false;
            return Memory.CallVirtualFunction<_VThisDoorBool>(BaseAddress, VtIsDoorMissing)(
                (IntPtr)BaseAddress, door);
        }

        /// <summary><c>CVehicle::IsDoorReady(unsigned int)</c> (vtable[28]).</summary>
        public bool IsDoorReady(uint door)
        {
            if (!IsValid || door > 5)
                return false;
            return Memory.CallVirtualFunction<_VThisUIntBool>(BaseAddress, VtIsDoorReadyUInt)(
                (IntPtr)BaseAddress, door);
        }

        /// <summary><c>CVehicle::IsDoorMissing(unsigned int)</c> (vtable[29]).</summary>
        public bool IsDoorMissing(uint door)
        {
            if (!IsValid || door > 5)
                return false;
            return Memory.CallVirtualFunction<_VThisUIntBool>(BaseAddress, VtIsDoorMissingUInt)(
                (IntPtr)BaseAddress, door);
        }

        /// <summary><c>CVehicle::IsOpenTopCar</c> (vtable[30]).</summary>
        public bool IsOpenTopCar()
        {
            if (!IsValid)
                return false;
            return Memory.CallVirtualFunction<_VThisBool>(BaseAddress, VtIsOpenTopCar)((IntPtr)BaseAddress);
        }

        /// <summary><c>CVehicle::BlowUpCar</c> (vtable[32]); a null damager is accepted.</summary>
        public void BlowUpCar(CEntity damager)
        {
            if (!IsValid || !IsOptionalValidEntity(damager))
                return;
            IntPtr damagerPtr = damager != null ? (IntPtr)damager.BaseAddress : IntPtr.Zero;
            Memory.CallVirtualFunction<_VThisEntityVoid>(BaseAddress, VtBlowUpCar)(
                (IntPtr)BaseAddress, damagerPtr);
        }

        /// <summary>Blows up the vehicle with no damager entity.</summary>
        public void BlowUpCar()
        {
            BlowUpCar(null);
        }

        /// <summary><c>CVehicle::BurstTyre</c> (vtable[34]).</summary>
        public bool BurstTyre(byte tyreComponentId, bool physicalEffect)
        {
            if (!IsValid)
                return false;
            return Memory.CallVirtualFunction<_VThisByteU1Bool>(BaseAddress, VtBurstTyre)(
                (IntPtr)BaseAddress, tyreComponentId, physicalEffect);
        }

        /// <summary><c>CVehicle::GetHeightAboveRoad</c> (vtable[37]).</summary>
        public float GetHeightAboveRoad()
        {
            if (!IsValid)
                return 0f;
            return Memory.CallVirtualFunction<_VThisFloat>(BaseAddress, VtGetHeightAboveRoad)((IntPtr)BaseAddress);
        }

        /// <summary><c>CVehicle::PlayCarHorn</c> (vtable[38]).</summary>
        public void PlayCarHorn()
        {
            if (!IsValid)
                return;
            Memory.CallVirtualFunction<_VThisVoid>(BaseAddress, VtPlayCarHorn)((IntPtr)BaseAddress);
        }

        /// <summary><c>CVehicle::CanPedEnterCar</c> (0x5B8370).</summary>
        public bool CanPedEnterCar()
        {
            if (!IsValid)
                return false;
            return _CanPedEnterCar((IntPtr)BaseAddress);
        }

        /// <summary><c>CVehicle::CanPedExitCar</c> (0x5B8180).</summary>
        public bool CanPedExitCar(bool flag)
        {
            if (!IsValid)
                return false;
            return _CanPedExitCar((IntPtr)BaseAddress, flag);
        }

        /// <summary><c>CVehicle::IsUpsideDown</c> (0x5B84F0).</summary>
        public bool IsUpsideDown()
        {
            if (!IsValid)
                return false;
            return _IsUpsideDown((IntPtr)BaseAddress);
        }

        /// <summary><c>CVehicle::IsOnItsSide</c> (0x5B84B0).</summary>
        public bool IsOnItsSide()
        {
            if (!IsValid)
                return false;
            return _IsOnItsSide((IntPtr)BaseAddress);
        }

        /// <summary><c>CVehicle::ExtinguishCarFire</c> (0x5B7A80).</summary>
        public void ExtinguishCarFire()
        {
            if (IsValid)
                _ExtinguishCarFire((IntPtr)BaseAddress);
        }

        /// <summary><c>CVehicle::InflictDamage</c> (0x5B9020).</summary>
        public void InflictDamage(CEntity damager, eWeaponType weapon, float intensity, CVector coords)
        {
            if (!IsValid || !IsOptionalValidEntity(damager) ||
                (uint)weapon > (uint)eWeaponType.WEAPONTYPE_ANYWEAPON ||
                !IsFinite(intensity) || !IsFiniteVector(coords))
                return;
            IntPtr damagerPtr = damager != null ? (IntPtr)damager.BaseAddress : IntPtr.Zero;
            _InflictDamage((IntPtr)BaseAddress, damagerPtr, weapon, intensity, coords);
        }

        /// <summary><c>CVehicle::AddPassenger(CPed*)</c> (0x5B8E60).</summary>
        public bool AddPassenger(CPed passenger)
        {
            if (!IsValid || !IsValidPed(passenger))
                return false;
            return _AddPassenger((IntPtr)BaseAddress, (IntPtr)passenger.BaseAddress);
        }

        /// <summary><c>CVehicle::AddPassenger(CPed*, uchar)</c> (0x5B8D50).</summary>
        public bool AddPassenger(CPed passenger, byte seatNumber)
        {
            if (!IsValid || !IsValidPed(passenger) || seatNumber >= 8)
                return false;
            return _AddPassengerSeat((IntPtr)BaseAddress, (IntPtr)passenger.BaseAddress, seatNumber);
        }

        /// <summary><c>CVehicle::RemovePassenger</c> (0x5B8CE0).</summary>
        public void RemovePassenger(CPed passenger)
        {
            if (!IsValid || !IsValidPed(passenger))
                return;
            _RemovePassenger((IntPtr)BaseAddress, (IntPtr)passenger.BaseAddress);
        }

        /// <summary><c>CVehicle::SetDriver</c> (0x5B89F0).</summary>
        public void SetDriver(CPed driver)
        {
            if (!IsValid || !IsValidPed(driver))
                return;
            _SetDriver((IntPtr)BaseAddress, (IntPtr)driver.BaseAddress);
        }
    }
}
