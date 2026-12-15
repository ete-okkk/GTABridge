using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>cTransmission wrapper (Vice City 1.0 EN). Size: 0x60 . Layout and addresses verified against plugin-sdk (cTransmission.h/.cpp).</summary>
    public class cTransmission
    {
        /// <summary>native sizeof(cTransmission).</summary>
        public const uint _Size = 0x60;

        public int BaseAddress;

        public cTransmission(IntPtr address) => BaseAddress = address.ToInt32();
        public cTransmission(int address) => BaseAddress = address;

        // --- Offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_aGearsOffset = 0x0;              // tTransmissionGear[6]
        private const int m_nDriveTypeOffset = 0x48;         // F/R/4
        private const int m_nEngineTypeOffset = 0x49;        // P/D/E
        private const int m_nNumberOfGearsOffset = 0x4A;     // 1..6
        private const int m_nHandlingFlagsOffset = 0x4B;
        private const int m_fEngineAccelerationOffset = 0x4C;
        private const int m_fMaxGearVelocityOffset = 0x50;
        private const int m_fMaxSpeedOffset = 0x54;
        private const int m_fMinGearVelocityOffset = 0x58;
        private const int m_fCurrentSpeedOffset = 0x5C;

        // --- Method addresses (VC 1.0 EN, thiscall) ---
        private const int CalculateDriveAccelerationAddr = 0x5B2E20;
        private const int CalculateGearForSimpleCarAddr = 0x5B2DC0;
        private const int InitGearRatiosAddr = 0x5B3120;
        private const int ConstructorAddr = 0x5B3240;

        /// <summary>Number of physical gears in the array.</summary>
        public const int NumGears = 6;

        // --- Fields ---
        public tTransmissionGear GetGear(int i)
            => Memory.ReadStruct<tTransmissionGear>(BaseAddress + m_aGearsOffset + i * (int)tTransmissionGear._Size);

        public void SetGear(int i, tTransmissionGear gear)
            => Memory.WriteStruct(BaseAddress + m_aGearsOffset + i * (int)tTransmissionGear._Size, gear);

        public byte DriveType
        {
            get => Memory.ReadByte(BaseAddress + m_nDriveTypeOffset);
            set => Memory.WriteByte(BaseAddress + m_nDriveTypeOffset, value);
        }

        public byte EngineType
        {
            get => Memory.ReadByte(BaseAddress + m_nEngineTypeOffset);
            set => Memory.WriteByte(BaseAddress + m_nEngineTypeOffset, value);
        }

        public byte NumberOfGears
        {
            get => Memory.ReadByte(BaseAddress + m_nNumberOfGearsOffset);
            set => Memory.WriteByte(BaseAddress + m_nNumberOfGearsOffset, value);
        }

        public byte HandlingFlags
        {
            get => Memory.ReadByte(BaseAddress + m_nHandlingFlagsOffset);
            set => Memory.WriteByte(BaseAddress + m_nHandlingFlagsOffset, value);
        }

        public float EngineAcceleration
        {
            get => Memory.ReadFloat(BaseAddress + m_fEngineAccelerationOffset);
            set => Memory.WriteFloat(BaseAddress + m_fEngineAccelerationOffset, value);
        }

        public float MaxGearVelocity
        {
            get => Memory.ReadFloat(BaseAddress + m_fMaxGearVelocityOffset);
            set => Memory.WriteFloat(BaseAddress + m_fMaxGearVelocityOffset, value);
        }

        public float MaxSpeed
        {
            get => Memory.ReadFloat(BaseAddress + m_fMaxSpeedOffset);
            set => Memory.WriteFloat(BaseAddress + m_fMaxSpeedOffset, value);
        }

        public float MinGearVelocity
        {
            get => Memory.ReadFloat(BaseAddress + m_fMinGearVelocityOffset);
            set => Memory.WriteFloat(BaseAddress + m_fMinGearVelocityOffset, value);
        }

        public float CurrentSpeed
        {
            get => Memory.ReadFloat(BaseAddress + m_fCurrentSpeedOffset);
            set => Memory.WriteFloat(BaseAddress + m_fCurrentSpeedOffset, value);
        }

        // --- Methods ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate float _CalcDriveAccelFn(IntPtr _this, ref float gasPedal, ref byte currentGear,
                                                 ref float arg2, ref float arg3,
                                                 [MarshalAs(UnmanagedType.U1)] bool arg4);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CalcGearFn(IntPtr _this, float velocity, ref byte currentGear);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        private static _CalcDriveAccelFn _CalculateDriveAccelerationStorage;
        private static _CalcDriveAccelFn _CalculateDriveAcceleration =>
            _CalculateDriveAccelerationStorage ?? (_CalculateDriveAccelerationStorage = Memory.CallFunction<_CalcDriveAccelFn>(CalculateDriveAccelerationAddr));
        private static _CalcGearFn _CalculateGearForSimpleCarStorage;
        private static _CalcGearFn _CalculateGearForSimpleCar =>
            _CalculateGearForSimpleCarStorage ?? (_CalculateGearForSimpleCarStorage = Memory.CallFunction<_CalcGearFn>(CalculateGearForSimpleCarAddr));
        private static _ThisVoidFn _InitGearRatiosStorage;
        private static _ThisVoidFn _InitGearRatios =>
            _InitGearRatiosStorage ?? (_InitGearRatiosStorage = Memory.CallFunction<_ThisVoidFn>(InitGearRatiosAddr));
        private static _ThisVoidFn _ConstructorStorage;
        private static _ThisVoidFn _Constructor =>
            _ConstructorStorage ?? (_ConstructorStorage = Memory.CallFunction<_ThisVoidFn>(ConstructorAddr));

        /// <summary>cTransmission::CalculateDriveAcceleration — 0x5B2E20.</summary>
        public float CalculateDriveAcceleration(ref float gasPedal, ref byte currentGear, ref float arg2, ref float arg3, bool arg4)
            => _CalculateDriveAcceleration((IntPtr)BaseAddress, ref gasPedal, ref currentGear, ref arg2, ref arg3, arg4);

        /// <summary>cTransmission::CalculateGearForSimpleCar — 0x5B2DC0.</summary>
        public void CalculateGearForSimpleCar(float velocity, ref byte currentGear)
            => _CalculateGearForSimpleCar((IntPtr)BaseAddress, velocity, ref currentGear);

        /// <summary>cTransmission::InitGearRatios — 0x5B3120.</summary>
        public void InitGearRatios() => _InitGearRatios((IntPtr)BaseAddress);

        /// <summary>cTransmission::cTransmission — 0x5B3240 (constructor over already-allocated memory).</summary>
        public void Construct() => _Constructor((IntPtr)BaseAddress);
    }
}
