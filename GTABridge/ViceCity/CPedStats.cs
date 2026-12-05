using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Personalidad de ped (from plugin-sdk ePersonalityType, VC).
    /// </summary>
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

    /// <summary>
    /// CPedStats wrapper (Vice City 1.0 EN). Size: 0x34.
    /// Offsets y direcciones verificados contra plugin-sdk (CPedStats.h/.cpp).
    /// </summary>
    public class CPedStats
    {
        /// <summary>sizeof(CPedStats) nativo.</summary>
        public const int Size = 0x34;

        // NOTA: aunque plugin-sdk declara ms_apPedStats como referencia a array,
        // el binario (gta-vc.exe 1.0 EN) la indexa DIRECTAMENTE:
        //   mov dword ptr [ecx*4 + 0x938828], eax   (en CPedStats::Initialise 0x530260)
        // Por eso el array de punteros CPedStats*[40] está EN 0x938828 (sin indirección).
        /// <summary>Base del array CPedStats* ms_apPedStats[40] (dirección directa).</summary>
        private const int ms_apPedStatsAddr = 0x938828;

        public int BaseAddress;

        public CPedStats(IntPtr address) => BaseAddress = address.ToInt32();

        public CPedStats(int address) => BaseAddress = address;

        // --- Direcciones de métodos (VC 1.0 EN, cdecl) ---
        private const int InitialiseAddr = 0x530260;
        private const int ShutdownAddr = 0x530220;
        private const int LoadPedStatsAddr = 0x530020;
        private const int GetPedStatTypeAddr = 0x52FFC0;

        [UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
        public delegate void CPedStats__Initialise();
        private static readonly CPedStats__Initialise Call_CPedStats__Initialise = Memory.CallFunction<CPedStats__Initialise>(InitialiseAddr);

        [UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
        public delegate void CPedStats__Shutdown();
        private static readonly CPedStats__Shutdown Call_CPedStats__Shutdown = Memory.CallFunction<CPedStats__Shutdown>(ShutdownAddr);

        [UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
        public delegate void CPedStats__LoadPedStats();
        private static readonly CPedStats__LoadPedStats Call_CPedStats__LoadPedStats = Memory.CallFunction<CPedStats__LoadPedStats>(LoadPedStatsAddr);

        [UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
        public delegate uint CPedStats__GetPedStatType(string pedStatName);
        private static readonly CPedStats__GetPedStatType Call_CPedStats__GetPedStatType = Memory.CallFunction<CPedStats__GetPedStatType>(GetPedStatTypeAddr);

        // --- Offsets de campos (VALIDATE_OFFSET, VC 1.0 EN) ---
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

        /// <summary>Obtiene la stats por índice del array ms_apPedStats (0..39).</summary>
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

        /// <summary>Personalidad.</summary>
        public ePersonalityType Personality
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (ePersonalityType)Memory.ReadUInt32(BaseAddress + m_PersonalityOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_PersonalityOffset, (uint)value);
        }

        /// <summary>Nombre de la stats.</summary>
        public string Name
        {
            get => Memory.ReadString(BaseAddress + m_aszNameOffset, 24);
            set => Memory.WriteString(BaseAddress + m_aszNameOffset, value, 24);
        }

        /// <summary>Distancia de huida.</summary>
        public float FleeDistance
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fFleeDistanceOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fFleeDistanceOffset, value);
        }

        /// <summary>Tasa de cambio de rumbo.</summary>
        public float HeadingChangeRate
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fHeadingChangeRateOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fHeadingChangeRateOffset, value);
        }

        /// <summary>Miedo.</summary>
        public byte Fear
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nFearOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nFearOffset, value);
        }

        /// <summary>Carácter.</summary>
        public byte Temper
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nTemperOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nTemperOffset, value);
        }

        /// <summary>Legalidad.</summary>
        public byte Lawfullness
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nLawfullnessOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nLawfullnessOffset, value);
        }

        /// <summary>Atractivo.</summary>
        public byte Sexiness
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nSexinessOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nSexinessOffset, value);
        }

        /// <summary>Fuerza de ataque.</summary>
        public float AttackStrength
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fAttackStrengthOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fAttackStrengthOffset, value);
        }

        /// <summary>Debilidad al defenderse.</summary>
        public float DefendWeakness
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fDefendWeaknessOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fDefendWeaknessOffset, value);
        }

        /// <summary>Banderas (byte).</summary>
        public byte Flags
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nFlagsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nFlagsOffset, value);
        }
    }
}
