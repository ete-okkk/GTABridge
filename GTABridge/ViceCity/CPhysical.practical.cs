using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Practical <see cref="CPhysical"/> physics/collision methods (Vice City 1.0 EN, plugin-sdk
    /// <c>CPhysical.cpp</c> commit 15f15b6) and the collision-record array accessors. Calls
    /// validate <c>this</c> and any entity/physical argument; forces require finite values.
    /// </summary>
    public partial class CPhysical
    {
        private const int ApplyFrictionPhysicalAddr = 0x4B39F0;
        private const int ApplyFrictionAddr = 0x4B5200;
        private const int ApplyTurnSpeedAddr = 0x4B8EC0;
        private const int GetHasCollidedWithAddr = 0x4B9010;
        private const int AddCollisionRecordAddr = 0x4B9050;
        private const int CheckCollisionAddr = 0x4B9450;
        private const int ApplyAirResistanceAddr = 0x4BAB00;
        private const int ApplyMoveSpeedAddr = 0x4BAC70;
        private const int ApplyTurnForceAddr = 0x4BACC0;
        private const int ApplyMoveForceAddr = 0x4BADC0;
        private const int RemoveFromMovingListAddr = 0x4BAE30;
        private const int AddToMovingListAddr = 0x4BAE90;
        private const int RemoveAndAddAddr = 0x4BAEE0;
        private const uint ProcessEntityCollisionVtableIndex = 17; // first CPhysical virtual after CEntity
        private const int CollisionRecordsOffset = 0xE8;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PhysThisVoid(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PhysThisBool(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PhysThisVectorVoid(IntPtr _this, CVector value);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PhysThisThreeFloats(IntPtr _this, float x, float y, float z);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PhysThisSixFloats(IntPtr _this,
            float a, float b, float c, float d, float e, float f);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PhysThisFloatRefColBool(IntPtr _this, float value, ref CColPoint colPoint);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PhysThisPhysFloatRefColBool(IntPtr _this, IntPtr phys, float value,
            ref CColPoint colPoint);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PhysThisEntityBool(IntPtr _this, IntPtr entity);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PhysThisEntityVoid(IntPtr _this, IntPtr entity);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PhysThisEntityRefColVoid(IntPtr _this, IntPtr entity, ref CColPoint colPoint);

        private static readonly _PhysThisVoid _ApplyTurnSpeed =
            Memory.CallFunction<_PhysThisVoid>(ApplyTurnSpeedAddr);
        private static readonly _PhysThisBool _CheckCollision =
            Memory.CallFunction<_PhysThisBool>(CheckCollisionAddr);
        private static readonly _PhysThisEntityBool _GetHasCollidedWith =
            Memory.CallFunction<_PhysThisEntityBool>(GetHasCollidedWithAddr);
        private static readonly _PhysThisEntityVoid _AddCollisionRecord =
            Memory.CallFunction<_PhysThisEntityVoid>(AddCollisionRecordAddr);
        private static readonly _PhysThisFloatRefColBool _ApplyFriction =
            Memory.CallFunction<_PhysThisFloatRefColBool>(ApplyFrictionAddr);
        private static readonly _PhysThisPhysFloatRefColBool _ApplyFrictionPhysical =
            Memory.CallFunction<_PhysThisPhysFloatRefColBool>(ApplyFrictionPhysicalAddr);
        private static readonly _PhysThisVoid _ApplyAirResistance =
            Memory.CallFunction<_PhysThisVoid>(ApplyAirResistanceAddr);
        private static readonly _PhysThisVoid _ApplyMoveSpeed =
            Memory.CallFunction<_PhysThisVoid>(ApplyMoveSpeedAddr);
        private static readonly _PhysThisSixFloats _ApplyTurnForce =
            Memory.CallFunction<_PhysThisSixFloats>(ApplyTurnForceAddr);
        private static readonly _PhysThisThreeFloats _ApplyMoveForce =
            Memory.CallFunction<_PhysThisThreeFloats>(ApplyMoveForceAddr);
        private static readonly _PhysThisVoid _RemoveFromMovingList =
            Memory.CallFunction<_PhysThisVoid>(RemoveFromMovingListAddr);
        private static readonly _PhysThisVoid _AddToMovingList =
            Memory.CallFunction<_PhysThisVoid>(AddToMovingListAddr);
        private static readonly _PhysThisVoid _RemoveAndAdd =
            Memory.CallFunction<_PhysThisVoid>(RemoveAndAddAddr);

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        /// <summary><c>CPhysical::ApplyMoveForce</c> (0x4BADC0).</summary>
        public void ApplyMoveForce(float x, float y, float z)
        {
            if (!IsValid || !IsFinite(x) || !IsFinite(y) || !IsFinite(z))
                return;
            _ApplyMoveForce((IntPtr)BaseAddress, x, y, z);
        }

        /// <summary><c>CPhysical::ApplyMoveForce</c> overload taking a vector.</summary>
        public void ApplyMoveForce(CVector force)
        {
            ApplyMoveForce(force.X, force.Y, force.Z);
        }

        /// <summary><c>CPhysical::ApplyTurnForce</c> (0x4BACC0).</summary>
        public void ApplyTurnForce(float arg0, float arg1, float arg2, float arg3, float arg4, float arg5)
        {
            if (!IsValid || !IsFinite(arg0) || !IsFinite(arg1) || !IsFinite(arg2) ||
                !IsFinite(arg3) || !IsFinite(arg4) || !IsFinite(arg5))
                return;
            _ApplyTurnForce((IntPtr)BaseAddress, arg0, arg1, arg2, arg3, arg4, arg5);
        }

        /// <summary><c>CPhysical::ApplyMoveSpeed</c> (0x4BAC70).</summary>
        public void ApplyMoveSpeed()
        {
            if (IsValid) _ApplyMoveSpeed((IntPtr)BaseAddress);
        }

        /// <summary><c>CPhysical::ApplyTurnSpeed</c> (0x4B8EC0).</summary>
        public void ApplyTurnSpeed()
        {
            if (IsValid) _ApplyTurnSpeed((IntPtr)BaseAddress);
        }

        /// <summary><c>CPhysical::ApplyAirResistance</c> (0x4BAB00).</summary>
        public void ApplyAirResistance()
        {
            if (IsValid) _ApplyAirResistance((IntPtr)BaseAddress);
        }

        /// <summary><c>CPhysical::ApplyFriction(float, CColPoint&amp;)</c> (0x4B5200).</summary>
        public bool ApplyFriction(float arg0, ref CColPoint colPoint)
        {
            if (!IsValid || !IsFinite(arg0))
                return false;
            return _ApplyFriction((IntPtr)BaseAddress, arg0, ref colPoint);
        }

        /// <summary><c>CPhysical::ApplyFriction(CPhysical*, float, CColPoint&amp;)</c> (0x4B39F0).</summary>
        public bool ApplyFriction(CPhysical phys, float arg1, ref CColPoint colPoint)
        {
            if (!IsValid || phys == null || !phys.IsValid || !IsFinite(arg1))
                return false;
            return _ApplyFrictionPhysical((IntPtr)BaseAddress, (IntPtr)phys.BaseAddress, arg1, ref colPoint);
        }

        /// <summary><c>CPhysical::CheckCollision</c> (0x4B9450).</summary>
        public bool CheckCollision()
        {
            return IsValid && _CheckCollision((IntPtr)BaseAddress);
        }

        /// <summary><c>CPhysical::GetHasCollidedWith</c> (0x4B9010).</summary>
        public bool GetHasCollidedWith(CEntity entity)
        {
            if (!IsValid || entity == null || !entity.IsValid)
                return false;
            return _GetHasCollidedWith((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress);
        }

        /// <summary><c>CPhysical::AddCollisionRecord</c> (0x4B9050).</summary>
        public void AddCollisionRecord(CEntity entity)
        {
            if (!IsValid || entity == null || !entity.IsValid)
                return;
            _AddCollisionRecord((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress);
        }

        /// <summary><c>CPhysical::AddToMovingList</c> (0x4BAE90).</summary>
        public void AddToMovingList()
        {
            if (IsValid) _AddToMovingList((IntPtr)BaseAddress);
        }

        /// <summary><c>CPhysical::RemoveFromMovingList</c> (0x4BAE30).</summary>
        public void RemoveFromMovingList()
        {
            if (IsValid) _RemoveFromMovingList((IntPtr)BaseAddress);
        }

        /// <summary><c>CPhysical::RemoveAndAdd</c> (0x4BAEE0).</summary>
        public void RemoveAndAdd()
        {
            if (IsValid) _RemoveAndAdd((IntPtr)BaseAddress);
        }

        /// <summary>
        /// <c>CPhysical::ProcessEntityCollision</c> (virtual slot 17). Dispatches through the
        /// live vtable so the concrete override (ped, vehicle, object) runs.
        /// </summary>
        public void ProcessEntityCollision(CEntity entity, ref CColPoint colPoint)
        {
            if (!IsValid || entity == null || !entity.IsValid)
                return;
            Memory.CallVirtualFunction<_PhysThisEntityRefColVoid>(
                BaseAddress, ProcessEntityCollisionVtableIndex)(
                (IntPtr)BaseAddress, (IntPtr)entity.BaseAddress, ref colPoint);
        }

        /// <summary>
        /// Collision record <paramref name="index"/> (0..5) from <c>m_apCollisionRecords</c>
        /// (0xE8), or null when the slot is empty or its pointer is not a valid entity.
        /// </summary>
        public CEntity GetCollisionRecord(int index)
        {
            if (index < 0 || index >= 6 || !IsValid)
                throw new ArgumentOutOfRangeException(nameof(index), "0..5");
            int pointer;
            if (!Memory.TryReadPointer(BaseAddress + CollisionRecordsOffset + index * 4, out pointer))
                return null;
            return CEntity.IsValidAddress(pointer) ? new CEntity((IntPtr)pointer) : null;
        }

        /// <summary>Non-throwing form of <see cref="GetCollisionRecord(int)"/>.</summary>
        public bool TryGetCollisionRecord(int index, out CEntity entity)
        {
            entity = null;
            if (index < 0 || index >= 6 || !IsValid)
                return false;
            int pointer;
            if (!Memory.TryReadPointer(BaseAddress + CollisionRecordsOffset + index * 4, out pointer))
                return false;
            if (!CEntity.IsValidAddress(pointer))
                return false;
            entity = new CEntity((IntPtr)pointer);
            return true;
        }
    }
}
