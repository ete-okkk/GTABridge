using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CWanted wrapper (Vice City 1.0 EN). Size: 0x210.
    /// Offsets verificados contra plugin-sdk (plugin_vc/game_vc/CWanted.h).
    /// </summary>
    public class CWanted
    {
        public int BaseAddress;

        public CWanted(IntPtr address) => BaseAddress = address.ToInt32();

        public CWanted(int address) => BaseAddress = address;

        private const int m_nChaosLevelOffset = 0x0;
        private const int m_nChaosLevelBeforeParoleOffset = 0x4;
        private const int m_nLastTimeWantedDecreasedOffset = 0x8;
        private const int m_nLastTimeWantedLevelChangedOffset = 0xC;
        private const int m_dwTimeOfParoleOffset = 0x10;
        private const int m_fMultiplierOffset = 0x14;
        private const int m_nCopsInPursuitOffset = 0x18;
        private const int m_nMaxCopsInPursuitOffset = 0x19;
        private const int m_nMaxCopCarsInPursuitOffset = 0x1A;
        private const int m_nCopsBeatingSuspectOffset = 0x1B;
        private const int m_nChanceOnRoadBlockOffset = 0x1C;
        private const int m_nWantedFlagsOffset = 0x1E;
        private const int m_nWantedLevelOffset = 0x20;
        private const int m_nWantedLevelBeforeParoleOffset = 0x24;

        /// <summary>Nivel de caos (puntos de búsqueda).</summary>
        public uint ChaosLevel
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nChaosLevelOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nChaosLevelOffset, value);
        }

        public uint ChaosLevelBeforeParole
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nChaosLevelBeforeParoleOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nChaosLevelBeforeParoleOffset, value);
        }

        public uint TimeOfParole
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_dwTimeOfParoleOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_dwTimeOfParoleOffset, value);
        }

        public float Multiplier
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fMultiplierOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fMultiplierOffset, value);
        }

        public byte CopsInPursuit
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nCopsInPursuitOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nCopsInPursuitOffset, value);
        }

        public byte MaxCopsInPursuit
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nMaxCopsInPursuitOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nMaxCopsInPursuitOffset, value);
        }

        public byte ChanceOnRoadBlock
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nChanceOnRoadBlockOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nChanceOnRoadBlockOffset, value);
        }

        /// <summary>Nivel de búsqueda (estrellas).</summary>
        public uint WantedLevel
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nWantedLevelOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nWantedLevelOffset, value);
        }

        public uint WantedLevelBeforeParole
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nWantedLevelBeforeParoleOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nWantedLevelBeforeParoleOffset, value);
        }
    }
}
