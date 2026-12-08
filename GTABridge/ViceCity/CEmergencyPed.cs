using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CEmergencyPed wrapper (Vice City 1.0 EN). Size: <b>0x60C</b> (extends CPed).
    /// Layout and addresses verified against plugin-sdk (CEmergencyPed.h/.cpp) and the binary
    /// (<c>FiremanAI</c> 0x4EDA80 reads <c>[ebx+0x5F8]</c>).
    /// </summary>
    public class CEmergencyPed : CPed
    {
        public new const uint _Size = 0x60C;

        public CEmergencyPed(IntPtr address) : base(address) { }
        public CEmergencyPed(int address) : base((IntPtr)address) { }

        public int Field5F4
        {
            get => Memory.ReadInt32(BaseAddress + 0x5F4);
            set => Memory.WriteInt32(BaseAddress + 0x5F4, value);
        }
        public int Field5F8
        {
            get => Memory.ReadInt32(BaseAddress + 0x5F8);
            set => Memory.WriteInt32(BaseAddress + 0x5F8, value);
        }
        public int Field5FC
        {
            get => Memory.ReadInt32(BaseAddress + 0x5FC);
            set => Memory.WriteInt32(BaseAddress + 0x5FC, value);
        }
        public byte Field604
        {
            get => Memory.ReadByte(BaseAddress + 0x604);
            set => Memory.WriteByte(BaseAddress + 0x604, value);
        }
        public int Field608
        {
            get => Memory.ReadInt32(BaseAddress + 0x608);
            set => Memory.WriteInt32(BaseAddress + 0x608, value);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        /// <summary>CEmergencyPed::FiremanAI — 0x4EDA80.</summary>
        public void FiremanAI() => Memory.CallFunction<_ThisVoidFn>(0x4EDA80)((IntPtr)BaseAddress);
        /// <summary>CEmergencyPed::MedicAI — 0x4EDC90.</summary>
        public void MedicAI() => Memory.CallFunction<_ThisVoidFn>(0x4EDC90)((IntPtr)BaseAddress);

        /// <summary>CEmergencyPed::CEmergencyPed - 0x4EEB40 (thiscall). emergencyType: 16=medic, 17=fireman.</summary>
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CtorFn(IntPtr _this, uint emergencyType);
        public static void Construct(IntPtr address, uint emergencyType)
            => Memory.CallFunction<_CtorFn>(0x4EEB40)(address, emergencyType);
    }
}
