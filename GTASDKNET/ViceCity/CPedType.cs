using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTASDK.ViceCity
{
    /// <summary>
    /// CPedType wrapper (Vice City 1.0 EN). Size: 0x20.
    /// Offsets y direcciones verificados contra plugin-sdk (CPedType.h/.cpp).
    /// El campo m_Type/m_Threat/m_Avoid son bitfields de 32 bits; aquí se
    /// exponen como uint crudo.
    /// </summary>
    public class CPedType
    {
        /// <summary>sizeof(CPedType) nativo.</summary>
        public const int Size = 0x20;

        /// <summary>Puntero al array CPedType* ms_apPedType[23].</summary>
        private const int ms_apPedTypePtrAddr = 0xA0DA64;

        public int BaseAddress;

        public CPedType(IntPtr address) => BaseAddress = address.ToInt32();

        public CPedType(int address) => BaseAddress = address;

        // --- Direcciones de métodos (VC 1.0 EN, cdecl) ---
        private const int InitialiseAddr = 0x530F00;
        private const int ShutdownAddr = 0x530EC0;
        private const int LoadPedDataAddr = 0x530B90;
        private const int FindPedTypeAddr = 0x530860;
        private const int FindPedFlagAddr = 0x530480;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void CPedType__Initialise();
        private static readonly CPedType__Initialise Call_CPedType__Initialise = Memory.CallFunction<CPedType__Initialise>(InitialiseAddr);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void CPedType__Shutdown();
        private static readonly CPedType__Shutdown Call_CPedType__Shutdown = Memory.CallFunction<CPedType__Shutdown>(ShutdownAddr);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void CPedType__LoadPedData();
        private static readonly CPedType__LoadPedData Call_CPedType__LoadPedData = Memory.CallFunction<CPedType__LoadPedData>(LoadPedDataAddr);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate uint CPedType__FindPedType(string pedName);
        private static readonly CPedType__FindPedType Call_CPedType__FindPedType = Memory.CallFunction<CPedType__FindPedType>(FindPedTypeAddr);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate uint CPedType__FindPedFlag(string flagName);
        private static readonly CPedType__FindPedFlag Call_CPedType__FindPedFlag = Memory.CallFunction<CPedType__FindPedFlag>(FindPedFlagAddr);

        // --- Offsets de campos (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_TypeOffset = 0x0;
        private const int field_4Offset = 0x4;
        private const int field_8Offset = 0x8;
        private const int field_COffset = 0xC;
        private const int field_10Offset = 0x10;
        private const int field_14Offset = 0x14;
        private const int m_ThreatOffset = 0x18;
        private const int m_AvoidOffset = 0x1C;

        /// <summary>Obtiene el CPedType por índice del array ms_apPedType (0..22).</summary>
        public static CPedType GetByIndex(int index)
        {
            if (index < 0 || index >= 23) throw new ArgumentOutOfRangeException(nameof(index), "0..22");
            int arrayBase = Memory.ReadInt32(ms_apPedTypePtrAddr);
            if (arrayBase == 0) return null;
            int ptr = Memory.ReadInt32(arrayBase + index * 4);
            return ptr != 0 ? new CPedType(ptr) : null;
        }

        public static void Initialise() => Call_CPedType__Initialise();
        public static void Shutdown() => Call_CPedType__Shutdown();
        public static void LoadPedData() => Call_CPedType__LoadPedData();
        public static uint FindPedType(string pedName) => Call_CPedType__FindPedType(pedName);
        public static uint FindPedFlag(string flagName) => Call_CPedType__FindPedFlag(flagName);

        /// <summary>Banderas del tipo (bitfield uint).</summary>
        public uint Type
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_TypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_TypeOffset, value);
        }

        public float Field_4
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + field_4Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + field_4Offset, value);
        }

        public float Field_8
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + field_8Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + field_8Offset, value);
        }

        public float Field_C
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + field_COffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + field_COffset, value);
        }

        public float Field_10
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + field_10Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + field_10Offset, value);
        }

        public float Field_14
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + field_14Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + field_14Offset, value);
        }

        /// <summary>Banderas de amenaza (bitfield uint).</summary>
        public uint Threat
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_ThreatOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_ThreatOffset, value);
        }

        /// <summary>Banderas de evitación (bitfield uint).</summary>
        public uint Avoid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_AvoidOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_AvoidOffset, value);
        }
    }
}
