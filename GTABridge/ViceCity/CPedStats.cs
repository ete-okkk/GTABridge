using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Ped personality (from plugin-sdk ePersonalityType, VC).</summary>
    public enum ePersonalityType : uint
    {
        PERSONALITY_PLAYER = 0,
        PERSONALITY_COP = 1,
        PERSONALITY_MEDIC = 2,
        PERSONALITY_FIREMAN = 3,
        PERSONALITY_GANG1 = 4,
        PERSONALITY_GANG2 = 5,
        PERSONALITY_GANG3 = 6,
        PERSONALITY_GANG4 = 7,
        PERSONALITY_GANG5 = 8,
        PERSONALITY_GANG6 = 9,
        PERSONALITY_GANG7 = 10,
        PERSONALITY_STREET_GUY = 11,
        PERSONALITY_SUIT_GUY = 12,
        PERSONALITY_SENSIBLE_GUY = 13,
        PERSONALITY_GEEK_GUY = 14,
        PERSONALITY_OLD_GUY = 15,
        PERSONALITY_TOUGH_GUY = 16,
        PERSONALITY_STREET_GIRL = 17,
        PERSONALITY_SUIT_GIRL = 18,
        PERSONALITY_SENSIBLE_GIRL = 19,
        PERSONALITY_GEEK_GIRL = 20,
        PERSONALITY_OLD_GIRL = 21,
        PERSONALITY_TOUGH_GIRL = 22,
        PERSONALITY_TRAMP_MALE = 23,
        PERSONALITY_TRAMP_FEMALE = 24,
        PERSONALITY_TOURIST = 25,
        PERSONALITY_PROSTITUTE = 26,
        PERSONALITY_CRIMINAL = 27,
        PERSONALITY_BUSKER = 28,
        PERSONALITY_TAXIDRIVER = 29,
        PERSONALITY_PSYCHO = 30,
        PERSONALITY_STEWARD = 31,
        PERSONALITY_SPORTSFAN = 32,
        PERSONALITY_SHOPPER = 33,
        PERSONALITY_OLDSHOPPER = 34,
        PERSONALITY_BEACH_GUY = 35,
        PERSONALITY_BEACH_GIRL = 36,
        PERSONALITY_SKATER = 37,
        PERSONALITY_STD_MISSION = 38,
        PERSONALITY_COWARD = 39
    }

    /// <summary>CPedStats wrapper (Vice City 1.0 EN). Size: 0x34. Offsets and addresses verified against plugin-sdk (CPedStats.h/.cpp).</summary>
    public class CPedStats
    {
        /// <summary>Native sizeof(CPedStats).</summary>
        public const int Size = 0x34;

        // NOTE: although plugin-sdk declares ms_apPedStats as a reference to an array,
        // the binary (gta-vc.exe 1.0 EN) indexes it DIRECTLY:
        //   mov dword ptr [ecx*4 + 0x938828], eax   (in CPedStats::Initialise 0x530260)
        // That is why the CPedStats*[40] pointer array is AT 0x938828 (without indirection).
        /// <summary>Base of the CPedStats* ms_apPedStats[40] array (direct address).</summary>
        private const int ms_apPedStatsAddr = 0x938828;

        public int BaseAddress;

        public CPedStats(IntPtr address) => BaseAddress = address.ToInt32();

        public CPedStats(int address) => BaseAddress = address;

        // --- Method addresses (VC 1.0 EN, cdecl) ---
        private const int InitialiseAddr = 0x530260;
        private const int ShutdownAddr = 0x530220;
        private const int LoadPedStatsAddr = 0x530020;
        private const int GetPedStatTypeAddr = 0x52FFC0;

        [UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
        public delegate void CPedStats__Initialise();
        private static CPedStats__Initialise Call_CPedStats__InitialiseStorage;
        private static CPedStats__Initialise Call_CPedStats__Initialise =>
            Call_CPedStats__InitialiseStorage ?? (Call_CPedStats__InitialiseStorage = Memory.CallFunction<CPedStats__Initialise>(InitialiseAddr));

        [UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
        public delegate void CPedStats__Shutdown();
        private static CPedStats__Shutdown Call_CPedStats__ShutdownStorage;
        private static CPedStats__Shutdown Call_CPedStats__Shutdown =>
            Call_CPedStats__ShutdownStorage ?? (Call_CPedStats__ShutdownStorage = Memory.CallFunction<CPedStats__Shutdown>(ShutdownAddr));

        [UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
        public delegate void CPedStats__LoadPedStats();
        private static CPedStats__LoadPedStats Call_CPedStats__LoadPedStatsStorage;
        private static CPedStats__LoadPedStats Call_CPedStats__LoadPedStats =>
            Call_CPedStats__LoadPedStatsStorage ?? (Call_CPedStats__LoadPedStatsStorage = Memory.CallFunction<CPedStats__LoadPedStats>(LoadPedStatsAddr));

        [UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
        public delegate uint CPedStats__GetPedStatType(string pedStatName);
        private static CPedStats__GetPedStatType Call_CPedStats__GetPedStatTypeStorage;
        private static CPedStats__GetPedStatType Call_CPedStats__GetPedStatType =>
            Call_CPedStats__GetPedStatTypeStorage ?? (Call_CPedStats__GetPedStatTypeStorage = Memory.CallFunction<CPedStats__GetPedStatType>(GetPedStatTypeAddr));

        // --- Field offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_PersonalityOffset = 0x0;
        private const int m_aszNameOffset = 0x4;         // char[24]
        private const int m_fFleeDistanceOffset = 0x1C;
        private const int m_fHeadingChangeRateOffset = 0x20;
        private const int m_nFearOffset = 0x24;
        private const int m_nTemperOffset = 0x25;
        private const int m_nLawfullnessOffset = 0x26;
        private const int m_nSexinessOffset = 0x27;
        private const int m_fAttackStrengthOffset = 0x28;
        private const int m_fDefendWeaknessOffset = 0x2C;
        private const int m_nFlagsOffset = 0x30;

        /// <summary>Gets the stats by index from the ms_apPedStats array (0..39).</summary>
        public static CPedStats GetByIndex(int index)
        {
            if (index < 0 || index >= 40) throw new ArgumentOutOfRangeException(nameof(index), "0..39");
            int ptr = Memory.ReadInt32(ms_apPedStatsAddr + index * 4);
            return ptr != 0 ? new CPedStats(ptr) : null;
        }

        public static void Initialise() => Call_CPedStats__Initialise();
        public static void Shutdown() => Call_CPedStats__Shutdown();
        public static void LoadPedStats() => Call_CPedStats__LoadPedStats();
        public static uint GetPedStatType(string pedStatName) => Call_CPedStats__GetPedStatType(pedStatName);

        /// <summary>Personality.</summary>
        public ePersonalityType Personality
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (ePersonalityType)Memory.ReadUInt32(BaseAddress + m_PersonalityOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_PersonalityOffset, (uint)value);
        }

        /// <summary>Stats name.</summary>
        public string Name
        {
            get => Memory.ReadString(BaseAddress + m_aszNameOffset, 24);
            set => Memory.WriteString(BaseAddress + m_aszNameOffset, value, 24);
        }

        /// <summary>Flee distance.</summary>
        public float FleeDistance
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fFleeDistanceOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fFleeDistanceOffset, value);
        }

        /// <summary>Rate of heading change.</summary>
        public float HeadingChangeRate
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fHeadingChangeRateOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fHeadingChangeRateOffset, value);
        }

        /// <summary>Fear.</summary>
        public byte Fear
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nFearOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nFearOffset, value);
        }

        /// <summary>Temperament.</summary>
        public byte Temper
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nTemperOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nTemperOffset, value);
        }

        /// <summary>Lawfulness.</summary>
        public byte Lawfullness
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nLawfullnessOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nLawfullnessOffset, value);
        }

        /// <summary>Attractiveness.</summary>
        public byte Sexiness
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nSexinessOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nSexinessOffset, value);
        }

        /// <summary>Attack strength.</summary>
        public float AttackStrength
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fAttackStrengthOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fAttackStrengthOffset, value);
        }

        /// <summary>Weakness when defending.</summary>
        public float DefendWeakness
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fDefendWeaknessOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fDefendWeaknessOffset, value);
        }

        /// <summary>Flags (byte).</summary>
        public byte Flags
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nFlagsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nFlagsOffset, value);
        }
    }
}
