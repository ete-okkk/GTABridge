using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Tipo de attractor de viandantes (plugin-sdk VC, CPedAttractor.h).</summary>
    public enum ePedAttractorType : uint
    {
        ATTRACTOR_ATM = 0,
        ATTRACTOR_SEAT = 1,
        ATTRACTOR_STOP = 2,
        ATTRACTOR_PIZZA = 3,
        ATTRACTOR_SHELTER = 4,
        ATTRACTOR_ICECREAM = 5
    }

    /// <summary>
    /// CPedAttractor wrapper (Vice City 1.0 EN). Size: <b>0x64</b>. Clase base polimórfica.
    /// Layout verificado contra plugin-sdk (CPedAttractor.h) y el binario:
    /// la vtable (0x6DBF00) tiene <c>[0]</c>=GetHeadOfQueueWaitTime (0x520EF0), <c>[1]</c>=dtor,
    /// <c>[4]</c>=IsAtHeadOfQueue (0x62D120). Los <c>std::vector</c> ocupan 3 punteros (0xC) cada uno.
    /// </summary>
    public class CPedAttractor
    {
        public const uint _Size = 0x64;

        public int BaseAddress;

        public CPedAttractor(IntPtr address) => BaseAddress = address.ToInt32();
        public CPedAttractor(int address) => BaseAddress = address;

        /// <summary>m_p2dEffect (C2dEffect*) @0x4.</summary>
        public IntPtr P2dEffect
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x4);
            set => Memory.WriteInt32(BaseAddress + 0x4, value.ToInt32());
        }

        // std::vector<CPed*> vApproachingQueue @0x8 (first/last/end)
        public IntPtr ApproachingQueueFirst => (IntPtr)Memory.ReadInt32(BaseAddress + 0x8);
        public IntPtr ApproachingQueueLast => (IntPtr)Memory.ReadInt32(BaseAddress + 0xC);
        public int ApproachingQueueCount => ApproachingQueueLast != IntPtr.Zero && ApproachingQueueFirst != IntPtr.Zero
            ? (ApproachingQueueLast.ToInt32() - ApproachingQueueFirst.ToInt32()) / 4 : 0;

        // std::vector<CPed*> vWaitingQueue @0x14
        public IntPtr WaitingQueueFirst => (IntPtr)Memory.ReadInt32(BaseAddress + 0x14);
        public IntPtr WaitingQueueLast => (IntPtr)Memory.ReadInt32(BaseAddress + 0x18);
        public int WaitingQueueCount => WaitingQueueLast != IntPtr.Zero && WaitingQueueFirst != IntPtr.Zero
            ? (WaitingQueueLast.ToInt32() - WaitingQueueFirst.ToInt32()) / 4 : 0;

        public int MaxPedsInAttractor
        {
            get => Memory.ReadInt32(BaseAddress + 0x20);
            set => Memory.WriteInt32(BaseAddress + 0x20, value);
        }
        public float QueueDistance
        {
            get => Memory.ReadFloat(BaseAddress + 0x24);
            set => Memory.WriteFloat(BaseAddress + 0x24, value);
        }
        public float TimeInWaitQueue
        {
            get => Memory.ReadFloat(BaseAddress + 0x28);
            set => Memory.WriteFloat(BaseAddress + 0x28, value);
        }
        public float TimeInApproachingQueue
        {
            get => Memory.ReadFloat(BaseAddress + 0x2C);
            set => Memory.WriteFloat(BaseAddress + 0x2C, value);
        }
        public float DistanceToUseAttractor
        {
            get => Memory.ReadFloat(BaseAddress + 0x30);
            set => Memory.WriteFloat(BaseAddress + 0x30, value);
        }
        public float AcceptableHeading
        {
            get => Memory.ReadFloat(BaseAddress + 0x34);
            set => Memory.WriteFloat(BaseAddress + 0x34, value);
        }
        public float MaxPositionDisplacement
        {
            get => Memory.ReadFloat(BaseAddress + 0x38);
            set => Memory.WriteFloat(BaseAddress + 0x38, value);
        }
        public float MaxHeadingDisplacement
        {
            get => Memory.ReadFloat(BaseAddress + 0x3C);
            set => Memory.WriteFloat(BaseAddress + 0x3C, value);
        }
        public CVector EffectPos
        {
            get => Memory.ReadVector(BaseAddress + 0x40);
            set => Memory.WriteVector(BaseAddress + 0x40, value);
        }
        public CVector QueueDir
        {
            get => Memory.ReadVector(BaseAddress + 0x4C);
            set => Memory.WriteVector(BaseAddress + 0x4C, value);
        }
        public CVector UseDir
        {
            get => Memory.ReadVector(BaseAddress + 0x58);
            set => Memory.WriteVector(BaseAddress + 0x58, value);
        }

        // --- Virtuales (vtable indices; 0=GetHeadOfQueueWaitTime, 1=dtor) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate float _ThisFloatFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate uint _ThisUIntFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisPedFn(IntPtr _this, IntPtr ped);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisPedBoolFn(IntPtr _this, IntPtr ped);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIntRefVecFn(IntPtr _this, int qid, ref CVector pos);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIntRefFloatFn(IntPtr _this, int qid, ref float heading);

        /// <summary>CPedAttractor::GetHeadOfQueueWaitTime — vtable[0].</summary>
        public float GetHeadOfQueueWaitTime() => Memory.CallVirtualFunction<_ThisFloatFn>(BaseAddress, 0)((IntPtr)BaseAddress);

        /// <summary>Equivale a plugin-sdk <c>GetType()</c> — vtable[2].</summary>
        public ePedAttractorType GetAttractorType() => (ePedAttractorType)Memory.CallVirtualFunction<_ThisUIntFn>(BaseAddress, 2)((IntPtr)BaseAddress);

        /// <summary>CPedAttractor::UpdatePedStateOnDeparture — vtable[3].</summary>
        public void UpdatePedStateOnDeparture(CPed ped) => Memory.CallVirtualFunction<_ThisPedFn>(BaseAddress, 3)((IntPtr)BaseAddress, Ped(ped));

        /// <summary>CPedAttractor::IsAtHeadOfQueue — vtable[4].</summary>
        public bool IsAtHeadOfQueue(CPed ped) => Memory.CallVirtualFunction<_ThisPedBoolFn>(BaseAddress, 4)((IntPtr)BaseAddress, Ped(ped));

        /// <summary>CPedAttractor::ComputeAttractPos — vtable[5].</summary>
        public void ComputeAttractPos(int qid, ref CVector pos) => Memory.CallVirtualFunction<_ThisIntRefVecFn>(BaseAddress, 5)((IntPtr)BaseAddress, qid, ref pos);

        /// <summary>CPedAttractor::ComputeAttractHeading — vtable[6].</summary>
        public void ComputeAttractHeading(int qid, ref float heading) => Memory.CallVirtualFunction<_ThisIntRefFloatFn>(BaseAddress, 6)((IntPtr)BaseAddress, qid, ref heading);

        /// <summary>CPedAttractor::BroadcastDeparture — vtable[7].</summary>
        public bool BroadcastDeparture(CPed ped) => Memory.CallVirtualFunction<_ThisPedBoolFn>(BaseAddress, 7)((IntPtr)BaseAddress, Ped(ped));

        // --- No virtuales (thiscall) ---
        /// <summary>CPedAttractor::BroadcastArrival — 0x62C940.</summary>
        public bool BroadcastArrival(CPed ped) => Memory.CallFunction<_ThisPedBoolFn>(0x62C940)((IntPtr)BaseAddress, Ped(ped));
        /// <summary>CPedAttractor::DeRegisterPed — 0x62CA40.</summary>
        public bool DeRegisterPed(CPed ped) => Memory.CallFunction<_ThisPedBoolFn>(0x62CA40)((IntPtr)BaseAddress, Ped(ped));
        /// <summary>CPedAttractor::GetNoOfRegisteredPeds — 0x62DD60.</summary>
        public int GetNoOfRegisteredPeds() => Memory.CallFunction<_ThisIntFn>(0x62DD60)((IntPtr)BaseAddress);
        /// <summary>CPedAttractor::RegisterPed — 0x62CB80.</summary>
        public bool RegisterPed(CPed ped) => Memory.CallFunction<_ThisPedBoolFn>(0x62CB80)((IntPtr)BaseAddress, Ped(ped));

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _ThisIntFn(IntPtr _this);

        internal static IntPtr Ped(CPed ped) => ped != null ? (IntPtr)ped.BaseAddress : IntPtr.Zero;
    }
}
