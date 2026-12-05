using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CCarGenerator wrapper (Vice City 1.0 EN). Size: <b>0x2C</b>.
    /// Layout y direcciones verificados contra plugin-sdk (CCarGenerator.h/.cpp).
    /// </summary>
    public class CCarGenerator
    {
        /// <summary>sizeof(CCarGenerator) nativo.</summary>
        public const uint _Size = 0x2C;

        /// <summary>
        /// Dirección del array global de generadores (<c>CCarGenerator::aCarGenerators</c>, stride 0x2C).
        /// Confirmado en el desensamblado (indexado con <c>imul ...,2Ch</c> + <c>add ...,0A0DC94h</c>).
        /// </summary>
        public const int CarGeneratorsAddress = 0xA0DC94;

        /// <summary>Dirección del contador global de generadores (<c>CCarGenerator::NumCarGenerators</c>).</summary>
        public const int NumCarGeneratorsAddress = 0x975360;

        /// <summary>Número actual de generadores (los que el juego ha registrado).</summary>
        public static int NumCarGenerators
        {
            get => Memory.ReadInt32(NumCarGeneratorsAddress);
            set => Memory.WriteInt32(NumCarGeneratorsAddress, value);
        }

        /// <summary>Generador i del array global (aCarGenerators @ 0xA0DC94).</summary>
        public static CCarGenerator GetCarGenerator(int index)
            => new CCarGenerator(CarGeneratorsAddress + index * (int)_Size);

        public int BaseAddress;

        public CCarGenerator(IntPtr address) => BaseAddress = address.ToInt32();
        public CCarGenerator(int address) => BaseAddress = address;

        // --- Offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_nModelIdOffset = 0x0;
        private const int m_vPosOffset = 0x4;
        private const int m_fAngleOffset = 0x10;
        private const int m_nPrimaryColorOffset = 0x14;
        private const int m_nSecondaryColorOffset = 0x16;
        private const int m_nForceSpawnOffset = 0x18;
        private const int m_nAlarmOffset = 0x19;
        private const int m_nDoorLockOffset = 0x1A;
        private const int field_1BOffset = 0x1B;
        private const int m_nMinDelayOffset = 0x1C;
        private const int m_nMaxDelayOffset = 0x1E;
        private const int m_nTimeNextGenOffset = 0x20;
        private const int m_nVehicleHandleOffset = 0x24;
        private const int m_nEnabledOffset = 0x28;
        private const int field_2AOffset = 0x2A;
        private const int field_2BOffset = 0x2B;

        // --- Direcciones de métodos (VC 1.0 EN, thiscall) ---
        private const int CheckForBlockageAddr = 0x5A6FC0;
        private const int CheckIfWithinRangeOfAnyPlayersAddr = 0x5A6D00;
        private const int DoInternalProcessingAddr = 0x5A71C0;
        private const int ProcessAddr = 0x5A7130;
        private const int SetupAddr = 0x5A70B0;
        private const int SwitchOffAddr = 0x5A7670;
        private const int SwitchOnAddr = 0x5A7650;

        // --- Campos ---
        public int ModelId
        {
            get => Memory.ReadInt32(BaseAddress + m_nModelIdOffset);
            set => Memory.WriteInt32(BaseAddress + m_nModelIdOffset, value);
        }

        public CVector Position
        {
            get => Memory.ReadVector(BaseAddress + m_vPosOffset);
            set => Memory.WriteVector(BaseAddress + m_vPosOffset, value);
        }

        public float Angle
        {
            get => Memory.ReadFloat(BaseAddress + m_fAngleOffset);
            set => Memory.WriteFloat(BaseAddress + m_fAngleOffset, value);
        }

        public short PrimaryColor
        {
            get => Memory.ReadInt16(BaseAddress + m_nPrimaryColorOffset);
            set => Memory.WriteInt16(BaseAddress + m_nPrimaryColorOffset, value);
        }

        public short SecondaryColor
        {
            get => Memory.ReadInt16(BaseAddress + m_nSecondaryColorOffset);
            set => Memory.WriteInt16(BaseAddress + m_nSecondaryColorOffset, value);
        }

        public byte ForceSpawn
        {
            get => Memory.ReadByte(BaseAddress + m_nForceSpawnOffset);
            set => Memory.WriteByte(BaseAddress + m_nForceSpawnOffset, value);
        }

        public byte Alarm
        {
            get => Memory.ReadByte(BaseAddress + m_nAlarmOffset);
            set => Memory.WriteByte(BaseAddress + m_nAlarmOffset, value);
        }

        public byte DoorLock
        {
            get => Memory.ReadByte(BaseAddress + m_nDoorLockOffset);
            set => Memory.WriteByte(BaseAddress + m_nDoorLockOffset, value);
        }

        public ushort MinDelay
        {
            get => Memory.ReadUInt16(BaseAddress + m_nMinDelayOffset);
            set => Memory.WriteUInt16(BaseAddress + m_nMinDelayOffset, value);
        }

        public ushort MaxDelay
        {
            get => Memory.ReadUInt16(BaseAddress + m_nMaxDelayOffset);
            set => Memory.WriteUInt16(BaseAddress + m_nMaxDelayOffset, value);
        }

        public uint TimeNextGen
        {
            get => Memory.ReadUInt32(BaseAddress + m_nTimeNextGenOffset);
            set => Memory.WriteUInt32(BaseAddress + m_nTimeNextGenOffset, value);
        }

        public uint VehicleHandle
        {
            get => Memory.ReadUInt32(BaseAddress + m_nVehicleHandleOffset);
            set => Memory.WriteUInt32(BaseAddress + m_nVehicleHandleOffset, value);
        }

        public short Enabled
        {
            get => Memory.ReadInt16(BaseAddress + m_nEnabledOffset);
            set => Memory.WriteInt16(BaseAddress + m_nEnabledOffset, value);
        }

        public byte Field2A
        {
            get => Memory.ReadByte(BaseAddress + field_2AOffset);
            set => Memory.WriteByte(BaseAddress + field_2AOffset, value);
        }

        public byte Field2B
        {
            get => Memory.ReadByte(BaseAddress + field_2BOffset);
            set => Memory.WriteByte(BaseAddress + field_2BOffset, value);
        }

        // --- Métodos ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisIntBoolFn(IntPtr _this, int modelId);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisBoolFn(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate uint _SetupFn(IntPtr _this, float x, float y, float z, float angle, int modelId,
                                       short primaryColor, short secondaryColor,
                                       byte forceSpawn, byte alarm, byte doorLock,
                                       ushort minDelay, ushort maxDelay);

        private static readonly _ThisIntBoolFn _CheckForBlockage = Memory.CallFunction<_ThisIntBoolFn>(CheckForBlockageAddr);
        private static readonly _ThisBoolFn _CheckIfWithinRangeOfAnyPlayers = Memory.CallFunction<_ThisBoolFn>(CheckIfWithinRangeOfAnyPlayersAddr);
        private static readonly _ThisVoidFn _DoInternalProcessing = Memory.CallFunction<_ThisVoidFn>(DoInternalProcessingAddr);
        private static readonly _ThisVoidFn _Process = Memory.CallFunction<_ThisVoidFn>(ProcessAddr);
        private static readonly _SetupFn _Setup = Memory.CallFunction<_SetupFn>(SetupAddr);
        private static readonly _ThisVoidFn _SwitchOff = Memory.CallFunction<_ThisVoidFn>(SwitchOffAddr);
        private static readonly _ThisVoidFn _SwitchOn = Memory.CallFunction<_ThisVoidFn>(SwitchOnAddr);

        /// <summary>CCarGenerator::CheckForBlockage — 0x5A6FC0.</summary>
        public bool CheckForBlockage(int modelId) => _CheckForBlockage((IntPtr)BaseAddress, modelId);

        /// <summary>CCarGenerator::CheckIfWithinRangeOfAnyPlayers — 0x5A6D00.</summary>
        public bool CheckIfWithinRangeOfAnyPlayers() => _CheckIfWithinRangeOfAnyPlayers((IntPtr)BaseAddress);

        /// <summary>CCarGenerator::DoInternalProcessing — 0x5A71C0.</summary>
        public void DoInternalProcessing() => _DoInternalProcessing((IntPtr)BaseAddress);

        /// <summary>CCarGenerator::Process — 0x5A7130.</summary>
        public void Process() => _Process((IntPtr)BaseAddress);

        /// <summary>CCarGenerator::Setup — 0x5A70B0.</summary>
        public uint Setup(float x, float y, float z, float angle, int modelId,
                          short primaryColor, short secondaryColor,
                          byte forceSpawn, byte alarm, byte doorLock,
                          ushort minDelay, ushort maxDelay)
            => _Setup((IntPtr)BaseAddress, x, y, z, angle, modelId, primaryColor, secondaryColor,
                      forceSpawn, alarm, doorLock, minDelay, maxDelay);

        /// <summary>CCarGenerator::SwitchOff — 0x5A7670.</summary>
        public void SwitchOff() => _SwitchOff((IntPtr)BaseAddress);

        /// <summary>CCarGenerator::SwitchOn — 0x5A7650.</summary>
        public void SwitchOn() => _SwitchOn((IntPtr)BaseAddress);
    }
}
