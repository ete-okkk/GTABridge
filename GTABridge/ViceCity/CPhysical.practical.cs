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


        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        /// <summary><c>CPhysical::ApplyMoveForce</c> (0x4BADC0).</summary>
        public void ApplyMoveForce(float x, float y, float z)
        {
            if (!IsValid || !IsFinite(x) || !IsFinite(y) || !IsFinite(z))
                return;
            Memory.CallFunction<_PhysThisThreeFloats>(ApplyMoveForceAddr)((IntPtr)BaseAddress, x, y, z);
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
            Memory.CallFunction<_PhysThisSixFloats>(ApplyTurnForceAddr)((IntPtr)BaseAddress, arg0, arg1, arg2, arg3, arg4, arg5);
        }

        /// <summary><c>CPhysical::ApplyMoveSpeed</c> (0x4BAC70).</summary>
        public void ApplyMoveSpeed()
        {
            if (IsValid) Memory.CallFunction<_PhysThisVoid>(ApplyMoveSpeedAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CPhysical::ApplyTurnSpeed</c> (0x4B8EC0).</summary>
        public void ApplyTurnSpeed()
        {
            if (IsValid) Memory.CallFunction<_PhysThisVoid>(ApplyTurnSpeedAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CPhysical::ApplyAirResistance</c> (0x4BAB00).</summary>
        public void ApplyAirResistance()
        {
            if (IsValid) Memory.CallFunction<_PhysThisVoid>(ApplyAirResistanceAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CPhysical::ApplyFriction(float, CColPoint&amp;)</c> (0x4B5200).</summary>
        public bool ApplyFriction(float arg0, ref CColPoint colPoint)
        {
            if (!IsValid || !IsFinite(arg0))
                return false;
            return Memory.CallFunction<_PhysThisFloatRefColBool>(ApplyFrictionAddr)((IntPtr)BaseAddress, arg0, ref colPoint);
        }

        /// <summary><c>CPhysical::ApplyFriction(CPhysical*, float, CColPoint&amp;)</c> (0x4B39F0).</summary>
        public bool ApplyFriction(CPhysical phys, float arg1, ref CColPoint colPoint)
        {
            if (!IsValid || phys == null || !phys.IsValid || !IsFinite(arg1))
                return false;
            return Memory.CallFunction<_PhysThisPhysFloatRefColBool>(ApplyFrictionPhysicalAddr)((IntPtr)BaseAddress, (IntPtr)phys.BaseAddress, arg1, ref colPoint);
        }

        /// <summary><c>CPhysical::CheckCollision</c> (0x4B9450).</summary>
        public bool CheckCollision()
        {
            return IsValid && Memory.CallFunction<_PhysThisBool>(CheckCollisionAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CPhysical::GetHasCollidedWith</c> (0x4B9010).</summary>
        public bool GetHasCollidedWith(CEntity entity)
        {
            if (!IsValid || entity == null || !entity.IsValid)
                return false;
            return Memory.CallFunction<_PhysThisEntityBool>(GetHasCollidedWithAddr)((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress);
        }

        /// <summary><c>CPhysical::AddCollisionRecord</c> (0x4B9050).</summary>
        public void AddCollisionRecord(CEntity entity)
        {
            if (!IsValid || entity == null || !entity.IsValid)
                return;
            Memory.CallFunction<_PhysThisEntityVoid>(AddCollisionRecordAddr)((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress);
        }

        /// <summary><c>CPhysical::AddToMovingList</c> (0x4BAE90).</summary>
        public void AddToMovingList()
        {
            if (IsValid) Memory.CallFunction<_PhysThisVoid>(AddToMovingListAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CPhysical::RemoveFromMovingList</c> (0x4BAE30).</summary>
        public void RemoveFromMovingList()
        {
            if (IsValid) Memory.CallFunction<_PhysThisVoid>(RemoveFromMovingListAddr)((IntPtr)BaseAddress);
        }

        /// <summary><c>CPhysical::RemoveAndAdd</c> (0x4BAEE0).</summary>
        public void RemoveAndAdd()
        {
            if (IsValid) Memory.CallFunction<_PhysThisVoid>(RemoveAndAddAddr)((IntPtr)BaseAddress);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PhysPlaceRelativeFn(IntPtr phys1, IntPtr phys2, CVector offset);

        /// <summary>
        /// <c>CPhysical::PlacePhysicalRelativeToOtherPhysical(CPhysical*, CPhysical*, CVector)</c>
        /// (0x4AF100, cdecl static): positions <paramref name="phys1"/> at
        /// <paramref name="offset"/> relative to <paramref name="phys2"/>. Rejects null/invalid
        /// physicals and non-finite offsets.
        /// </summary>
        public static void PlacePhysicalRelativeToOtherPhysical(CPhysical phys1, CPhysical phys2, CVector offset)
        {
            if (phys1 == null || phys2 == null || !phys1.IsValid || !phys2.IsValid ||
                !IsFinite(offset.X) || !IsFinite(offset.Y) || !IsFinite(offset.Z))
                return;
            Memory.CallFunction<_PhysPlaceRelativeFn>(0x4AF100)(
                (IntPtr)phys1.BaseAddress, (IntPtr)phys2.BaseAddress, offset);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _PhysThisEntityPtrVoid(IntPtr _this, IntPtr entity);

        /// <summary><c>CPhysical::RemoveRefsToEntity(CEntity*)</c> (0x4AF1D0).</summary>
        public void RemoveRefsToEntity(CEntity entity)
        {
            if (!IsValid || entity == null || !entity.IsValid)
                return;
            Memory.CallFunction<_PhysThisEntityPtrVoid>(0x4AF1D0)((IntPtr)BaseAddress, (IntPtr)entity.BaseAddress);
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
