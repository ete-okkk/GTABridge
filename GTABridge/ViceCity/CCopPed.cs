using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Tipo de policía (plugin-sdk VC, enums/eCopType.h).</summary>
    public enum eCopType : uint
    {
        COP_TYPE_COP = 0,
        COP_TYPE_FBI = 1,
        COP_TYPE_SWAT1 = 2,
        COP_TYPE_SWAT2 = 3,
        COP_TYPE_ARMY = 4,
        COP_TYPE_VICE = 5
    }

    /// <summary>
    /// CCopPed wrapper (Vice City 1.0 EN). Size: <b>0x62C</b> (extiende CPed).
    /// Layout y direcciones verificados contra plugin-sdk (CCopPed.h/.cpp) y el binario
    /// (<c>CCopPed::ArrestPlayer</c> 0x4EB470 escribe <c>[ebx+0x1F8]</c>).
    /// </summary>
    public class CCopPed : CPed
    {
        public new const uint _Size = 0x62C;

        public CCopPed(IntPtr address) : base(address) { }
        public CCopPed(int address) : base((IntPtr)address) { }

        public int Field5F4
        {
            get => Memory.ReadInt32(BaseAddress + 0x5F4);
            set => Memory.WriteInt32(BaseAddress + 0x5F4, value);
        }
        public float Field5F8
        {
            get => Memory.ReadFloat(BaseAddress + 0x5F8);
            set => Memory.WriteFloat(BaseAddress + 0x5F8, value);
        }
        public float AbseilPos
        {
            get => Memory.ReadFloat(BaseAddress + 0x604);
            set => Memory.WriteFloat(BaseAddress + 0x604, value);
        }
        public uint CopType
        {
            get => Memory.ReadUInt32(BaseAddress + 0x608);
            set => Memory.WriteUInt32(BaseAddress + 0x608, value);
        }
        public bool ThrowsSpikeTrap
        {
            get => Memory.Read1bBool(BaseAddress + 0x60C);
            set => Memory.Write1bBool(BaseAddress + 0x60C, value);
        }
        public IntPtr HeliAbseil
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x610);
            set => Memory.WriteInt32(BaseAddress + 0x610, value.ToInt32());
        }
        public uint RopeIdentifier
        {
            get => Memory.ReadUInt32(BaseAddress + 0x614);
            set => Memory.WriteUInt32(BaseAddress + 0x614, value);
        }
        public IntPtr Field618
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x618);
            set => Memory.WriteInt32(BaseAddress + 0x618, value.ToInt32());
        }
        public IntPtr Field61C
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x61C);
            set => Memory.WriteInt32(BaseAddress + 0x61C, value.ToInt32());
        }

        /// <summary>m_pStinger (CStinger*) @0x620.</summary>
        public CStinger Stinger
        {
            get { int p = Memory.ReadInt32(BaseAddress + 0x620); return p != 0 ? new CStinger(p) : null; }
            set => Memory.WriteInt32(BaseAddress + 0x620, value != null ? value.BaseAddress : 0);
        }

        // --- Métodos (thiscall) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisPedFn(IntPtr _this, IntPtr ped);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisBoolFn(IntPtr _this, [MarshalAs(UnmanagedType.U1)] bool b);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _ThisIntFn(IntPtr _this);

        /// <summary>CCopPed::ArrestPlayer — 0x4EB470.</summary>
        public void ArrestPlayer() => Memory.CallFunction<_ThisVoidFn>(0x4EB470)((IntPtr)BaseAddress);
        /// <summary>CCopPed::ClearPursuit — 0x4EB770.</summary>
        public void ClearPursuit() => Memory.CallFunction<_ThisVoidFn>(0x4EB770)((IntPtr)BaseAddress);
        /// <summary>CCopPed::CopAI — 0x4EBC10.</summary>
        public void CopAI() => Memory.CallFunction<_ThisVoidFn>(0x4EBC10)((IntPtr)BaseAddress);
        /// <summary>CCopPed::ProcessHeliSwat — 0x4EB280.</summary>
        public void ProcessHeliSwat() => Memory.CallFunction<_ThisVoidFn>(0x4EB280)((IntPtr)BaseAddress);
        /// <summary>CCopPed::ProcessStingerCop — 0x4EB010.</summary>
        public void ProcessStingerCop() => Memory.CallFunction<_ThisVoidFn>(0x4EB010)((IntPtr)BaseAddress);
        /// <summary>CCopPed::ScanForCrimes — 0x4EBAD0.</summary>
        public int ScanForCrimes() => Memory.CallFunction<_ThisIntFn>(0x4EBAD0)((IntPtr)BaseAddress);
        /// <summary>CCopPed::SetArrestPlayer — 0x4EB5F0.</summary>
        public void SetArrestPlayer(CPed ped)
            => Memory.CallFunction<_ThisPedFn>(0x4EB5F0)((IntPtr)BaseAddress, ped != null ? (IntPtr)ped.BaseAddress : IntPtr.Zero);
        /// <summary>CCopPed::SetPursuit — 0x4EB9C0.</summary>
        public void SetPursuit(bool value) => Memory.CallFunction<_ThisBoolFn>(0x4EB9C0)((IntPtr)BaseAddress, value);

        /// <summary>CCopPed::CCopPed — 0x4ED720 (thiscall).</summary>
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CtorFn(IntPtr _this, eCopType copType, int arg1);
        public static void Construct(IntPtr address, eCopType copType, int arg1)
            => Memory.CallFunction<_CtorFn>(0x4ED720)(address, copType, arg1);
    }
}
