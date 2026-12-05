using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// COnscreenTimerEntry wrapper (Vice City 1.0 EN). Size: <b>0x3C</b>.
    /// Linea de reloj en pantalla. Layout verificado contra plugin-sdk (COnscreenTimer.h).
    /// </summary>
    public class COnscreenTimerEntry
    {
        public const int _Size = 0x3C;

        public int BaseAddress;
        public COnscreenTimerEntry(IntPtr a) { BaseAddress = a.ToInt32(); }
        public COnscreenTimerEntry(int a) { BaseAddress = a; }

        public uint VarId { get => Memory.ReadUInt32(BaseAddress + 0x0); set => Memory.WriteUInt32(BaseAddress + 0x0, value); }
        public string DescriptionTextKey => Memory.ReadString(BaseAddress + 0x4, 10);
        public string DisplayedText => Memory.ReadString(BaseAddress + 0xE, 40);
        public bool Enabled { get => Memory.Read1bBool(BaseAddress + 0x38); set => Memory.Write1bBool(BaseAddress + 0x38, value); }
        public byte TimerDirection { get => Memory.ReadByte(BaseAddress + 0x39); set => Memory.WriteByte(BaseAddress + 0x39, value); }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        /// <summary>COnscreenTimerEntry::Process — 0x434DE0 (thiscall).</summary>
        public void Process() => Memory.CallFunction<_ThisVoidFn>(0x434DE0)((IntPtr)BaseAddress);
    }

    /// <summary>
    /// COnscreenCounterEntry wrapper (Vice City 1.0 EN). Size: <b>0x3C</b>.
    /// Linea de contador en pantalla. Layout verificado contra plugin-sdk (COnscreenTimer.h).
    /// </summary>
    public class COnscreenCounterEntry
    {
        public const int _Size = 0x3C;

        public int BaseAddress;
        public COnscreenCounterEntry(IntPtr a) { BaseAddress = a.ToInt32(); }
        public COnscreenCounterEntry(int a) { BaseAddress = a; }

        public uint VarId { get => Memory.ReadUInt32(BaseAddress + 0x0); set => Memory.WriteUInt32(BaseAddress + 0x0, value); }
        public string DescriptionTextKey => Memory.ReadString(BaseAddress + 0x4, 10);
        public ushort Type { get => Memory.ReadUInt16(BaseAddress + 0xE); set => Memory.WriteUInt16(BaseAddress + 0xE, value); }
        public string DisplayedText => Memory.ReadString(BaseAddress + 0x10, 40);
        public bool Enabled { get => Memory.Read1bBool(BaseAddress + 0x3A); set => Memory.Write1bBool(BaseAddress + 0x3A, value); }
    }

    /// <summary>
    /// COnscreenTimer wrapper (Vice City 1.0 EN). Size: <b>0xF4</b>.
    /// Timer/contadores de misión en pantalla. Direcciones verificadas contra plugin-sdk (COnscreenTimer.h/.cpp).
    /// </summary>
    public class COnscreenTimer
    {
        public const int _Size = 0xF4;

        public int BaseAddress;
        public COnscreenTimer(IntPtr a) { BaseAddress = a.ToInt32(); }
        public COnscreenTimer(int a) { BaseAddress = a; }

        /// <summary>m_aClocks[i] (0x0, stride 0x3C; 1 por defecto).</summary>
        public COnscreenTimerEntry GetClock(int i) => new COnscreenTimerEntry(BaseAddress + i * COnscreenTimerEntry._Size);
        /// <summary>m_aCounters[i] (0x3C, stride 0x3C; 3 por defecto).</summary>
        public COnscreenCounterEntry GetCounter(int i) => new COnscreenCounterEntry(BaseAddress + 0x3C + i * COnscreenCounterEntry._Size);

        public bool Display { get => Memory.Read1bBool(BaseAddress + 0xF0); set => Memory.Write1bBool(BaseAddress + 0xF0, value); }
        public bool TimerFrozen { get => Memory.Read1bBool(BaseAddress + 0xF1); set => Memory.Write1bBool(BaseAddress + 0xF1, value); }

        // ---- Métodos (thiscall) ----
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _AddClockFn(IntPtr _this, uint varId, IntPtr textKey, [MarshalAs(UnmanagedType.U1)] bool a2);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _AddCounterFn(IntPtr _this, uint varId, ushort type, IntPtr textKey, ushort a3);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisUIntFn(IntPtr _this, uint v);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        /// <summary>COnscreenTimer::AddClock — 0x434B30 (char* se guarda: usar buffer nativo persistente, regla 10).</summary>
        public void AddClock(uint varId, IntPtr textKey, bool a2) => Memory.CallFunction<_AddClockFn>(0x434B30)((IntPtr)BaseAddress, varId, textKey, a2);
        /// <summary>COnscreenTimer::AddCounter — 0x434AE0 (idem).</summary>
        public void AddCounter(uint varId, ushort type, IntPtr textKey, ushort a3) => Memory.CallFunction<_AddCounterFn>(0x434AE0)((IntPtr)BaseAddress, varId, type, textKey, a3);
        /// <summary>COnscreenTimer::ClearClock — 0x434AA0.</summary>
        public void ClearClock(uint varId) => Memory.CallFunction<_ThisUIntFn>(0x434AA0)((IntPtr)BaseAddress, varId);
        /// <summary>COnscreenTimer::ClearCounter — 0x434A60.</summary>
        public void ClearCounter(uint varId) => Memory.CallFunction<_ThisUIntFn>(0x434A60)((IntPtr)BaseAddress, varId);
        /// <summary>COnscreenTimer::Init — 0x434CE0.</summary>
        public void Init() => Memory.CallFunction<_ThisVoidFn>(0x434CE0)((IntPtr)BaseAddress);
        /// <summary>COnscreenTimer::Process — 0x434B90.</summary>
        public void Process() => Memory.CallFunction<_ThisVoidFn>(0x434B90)((IntPtr)BaseAddress);
        /// <summary>COnscreenTimer::ProcessForDisplay — 0x434BD0.</summary>
        public void ProcessForDisplay() => Memory.CallFunction<_ThisVoidFn>(0x434BD0)((IntPtr)BaseAddress);
    }
}
