using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPedAttractorManager wrapper (Vice City 1.0 EN). Size: <b>0x54</b>.
    /// Global instance <c>pedAttrMgr</c> @ <b>0x786D80</b> (pointer). Layout and addresses verified
    /// against plugin-sdk (CPedAttractorManager.h/.cpp) and the binary (<c>GetPedAttractorManager</c> 0x62D030
    /// initialises the pointer and the flag 0x786D84).
    /// </summary>
    public class CPedAttractorManager
    {
        public const uint _Size = 0x54;

        /// <summary>pedAttrMgr (CPedAttractorManager*) @ 0x786D80.</summary>
        public const int PedAttrMgrAddress = 0x786D80;

        public int BaseAddress;

        public CPedAttractorManager(IntPtr address) => BaseAddress = address.ToInt32();
        public CPedAttractorManager(int address) => BaseAddress = address;

        /// <summary>Global pedAttrMgr pointer (can be 0 if it has not been initialised yet).</summary>
        public static IntPtr PedAttrMgr => (IntPtr)Memory.ReadInt32(PedAttrMgrAddress);

        /// <summary>Global instance via CPedAttractorManager::GetPedAttractorManager — 0x62D030.</summary>
        public static CPedAttractorManager GetPedAttractorManager()
        {
            IntPtr p = Memory.CallFunction<_NoArgPtrFn>(0x62D030)();
            return p == IntPtr.Zero ? null : new CPedAttractorManager(p);
        }

        // --- std::vector<...> fields (first/last/end = 3 pointers) ---
        private int VectorCount(int offset)
        {
            int first = Memory.ReadInt32(BaseAddress + offset);
            int last = Memory.ReadInt32(BaseAddress + offset + 4);
            if (first == 0 || last == 0 || last < first) return 0;
            return (last - first) / 4;
        }

        public int AtmAttractorCount => VectorCount(0x0);
        public int SeatAttractorCount => VectorCount(0xC);
        public int StopAttractorCount => VectorCount(0x18);
        public int PizzaAttractorCount => VectorCount(0x24);
        public int ShelterAttractorCount => VectorCount(0x30);
        public int IceCreamAttractorCount => VectorCount(0x3C);
        public int VehicleToEffectCount => VectorCount(0x48);

        /// <summary>Attractor i of the given vector (by offset), or null.</summary>
        public CPedAttractor GetAttractor(int vectorOffset, int index)
        {
            int first = Memory.ReadInt32(BaseAddress + vectorOffset);
            if (first == 0) return null;
            int p = Memory.ReadInt32(first + index * 4);
            return p == 0 ? null : new CPedAttractor(p);
        }

        // --- Methods (thiscall) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisPedAttrBoolFn(IntPtr _this, IntPtr ped, IntPtr attr);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisPtrBoolFn(IntPtr _this, IntPtr p);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisPedPtrMatFn(IntPtr _this, IntPtr ped, IntPtr effect, IntPtr matrix);

        /// <summary>CPedAttractorManager::BroadcastArrival — 0x62C1E0.</summary>
        public bool BroadcastArrival(CPed ped, CPedAttractor attr)
            => Memory.CallFunction<_ThisPedAttrBoolFn>(0x62C1E0)((IntPtr)BaseAddress, CPedAttractor.Ped(ped), Attr(attr));
        /// <summary>CPedAttractorManager::BroadcastDeparture — 0x62C100.</summary>
        public bool BroadcastDeparture(CPed ped, CPedAttractor attr)
            => Memory.CallFunction<_ThisPedAttrBoolFn>(0x62C100)((IntPtr)BaseAddress, CPedAttractor.Ped(ped), Attr(attr));
        /// <summary>CPedAttractorManager::DeRegisterPed — 0x62C2C0.</summary>
        public bool DeRegisterPed(CPed ped, CPedAttractor attr)
            => Memory.CallFunction<_ThisPedAttrBoolFn>(0x62C2C0)((IntPtr)BaseAddress, CPedAttractor.Ped(ped), Attr(attr));
        /// <summary>CPedAttractorManager::HasEmptySlot — 0x62B0F0.</summary>
        public bool HasEmptySlot(IntPtr effect)
            => Memory.CallFunction<_ThisPtrBoolFn>(0x62B0F0)((IntPtr)BaseAddress, effect);
        /// <summary>CPedAttractorManager::IsAtHeadOfQueue — 0x62BEF0.</summary>
        public bool IsAtHeadOfQueue(CPed ped, CPedAttractor attr)
            => Memory.CallFunction<_ThisPedAttrBoolFn>(0x62BEF0)((IntPtr)BaseAddress, CPedAttractor.Ped(ped), Attr(attr));
        /// <summary>CPedAttractorManager::IsInQueue — 0x62BC40.</summary>
        public bool IsInQueue(CPed ped, CPedAttractor attr)
            => Memory.CallFunction<_ThisPedAttrBoolFn>(0x62BC40)((IntPtr)BaseAddress, CPedAttractor.Ped(ped), Attr(attr));
        /// <summary>CPedAttractorManager::IsPedRegisteredWithEffect — 0x62B860.</summary>
        public bool IsPedRegisteredWithEffect(CPed ped)
            => Memory.CallFunction<_ThisPtrBoolFn>(0x62B860)((IntPtr)BaseAddress, CPedAttractor.Ped(ped));
        /// <summary>CPedAttractorManager::RegisterPedWithAttractor — 0x62C3A0.</summary>
        public CPedAttractor RegisterPedWithAttractor(CPed ped, IntPtr effect, CMatrix matrix)
        {
            IntPtr p = Memory.CallFunction<_ThisPedPtrMatFn>(0x62C3A0)((IntPtr)BaseAddress, CPedAttractor.Ped(ped), effect,
                matrix != null ? (IntPtr)matrix.BaseAddress : IntPtr.Zero);
            return p == IntPtr.Zero ? null : new CPedAttractor(p);
        }

        // --- Statics (cdecl) ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _NoArgPtrFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PedAttrVecBoolFn(IntPtr ped, IntPtr attr, IntPtr vec);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _EffectMatRefVecFn(IntPtr effect, IntPtr matrix, ref CVector pos);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _EffectMatIntPedBoolFn(IntPtr effect, IntPtr matrix, int unk, IntPtr ped);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _PedEffectMatVecPtrFn(IntPtr ped, IntPtr effect, IntPtr matrix, IntPtr vec);

        /// <summary>CPedAttractorManager::BroadcastArrival (static) — 0x62B370.</summary>
        public static bool BroadcastArrival(CPed ped, CPedAttractor attr, IntPtr vecAttractors)
            => Memory.CallFunction<_PedAttrVecBoolFn>(0x62B370)(CPedAttractor.Ped(ped), Attr(attr), vecAttractors);
        /// <summary>CPedAttractorManager::BroadcastDeparture (static) — 0x62B240.</summary>
        public static bool BroadcastDeparture(CPed ped, CPedAttractor attr, IntPtr vecAttractors)
            => Memory.CallFunction<_PedAttrVecBoolFn>(0x62B240)(CPedAttractor.Ped(ped), Attr(attr), vecAttractors);
        /// <summary>CPedAttractorManager::ComputeEffectPos (static) — 0x62AE20.</summary>
        public static void ComputeEffectPos(IntPtr effect, CMatrix matrix, ref CVector pos)
            => Memory.CallFunction<_EffectMatRefVecFn>(0x62AE20)(effect, matrix != null ? (IntPtr)matrix.BaseAddress : IntPtr.Zero, ref pos);
        /// <summary>CPedAttractorManager::DeRegisterPed (static) — 0x62B3D0.</summary>
        public static bool DeRegisterPed(CPed ped, CPedAttractor attr, IntPtr vecAttractors)
            => Memory.CallFunction<_PedAttrVecBoolFn>(0x62B3D0)(CPedAttractor.Ped(ped), Attr(attr), vecAttractors);
        /// <summary>CPedAttractorManager::IsApproachable (static) — 0x62AE80.</summary>
        public static bool IsApproachable(IntPtr effect, CMatrix matrix, int unk, CPed ped)
            => Memory.CallFunction<_EffectMatIntPedBoolFn>(0x62AE80)(effect, matrix != null ? (IntPtr)matrix.BaseAddress : IntPtr.Zero, unk, CPedAttractor.Ped(ped));
        /// <summary>CPedAttractorManager::RegisterPed (static) — 0x62B470.</summary>
        public static CPedAttractor RegisterPed(CPed ped, IntPtr effect, CMatrix matrix, IntPtr vecAttractors)
        {
            IntPtr p = Memory.CallFunction<_PedEffectMatVecPtrFn>(0x62B470)(CPedAttractor.Ped(ped), effect,
                matrix != null ? (IntPtr)matrix.BaseAddress : IntPtr.Zero, vecAttractors);
            return p == IntPtr.Zero ? null : new CPedAttractor(p);
        }

        internal static IntPtr Attr(CPedAttractor attr) => attr != null ? (IntPtr)attr.BaseAddress : IntPtr.Zero;
    }
}
