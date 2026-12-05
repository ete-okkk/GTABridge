using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CTimeModelInfo wrapper (Vice City 1.0 EN). Size: 0x50.
    /// Offsets verificados contra plugin-sdk (CTimeModelInfo.h).
    /// </summary>
    public class CTimeModelInfo : CSimpleModelInfo
    {
        /// <summary>sizeof(CTimeModelInfo) nativo.</summary>
        public new const int Size = 0x50;

        public CTimeModelInfo(IntPtr address) : base(address) { }
        public CTimeModelInfo(int address) : base(address) { }

        // --- Offsets de campos (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_nStartHourOffset = 0x44;
        private const int m_nEndHourOffset = 0x48;
        private const int m_pPairedModelOffset = 0x4C;

        /// <summary>Hora de inicio (m_nStartHour).</summary>
        public uint StartHour
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nStartHourOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nStartHourOffset, value);
        }

        /// <summary>Hora de fin (m_nEndHour).</summary>
        public uint EndHour
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nEndHourOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nEndHourOffset, value);
        }

        /// <summary>Modelo emparejado (m_pPairedModel).</summary>
        public IntPtr PairedModel
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pPairedModelOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pPairedModelOffset, value.ToInt32());
        }
    }
}
