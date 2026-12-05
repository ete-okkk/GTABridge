using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Tipo de luces de un vehículo (plugin-sdk eVehicleLightsSize).</summary>
    public enum eVehicleLightsSize : byte
    {
        LIGHTS_LONG = 0,
        LIGHTS_SMALL = 1,
        LIGHTS_BIG = 2,
        LIGHTS_TALL = 3
    }

    /// <summary>
    /// tHandlingData wrapper (Vice City 1.0 EN). Size: <b>0xDC</b>.
    /// Layout verificado contra plugin-sdk (tHandlingData.h). Es un <c>class</c> (no struct)
    /// porque embebe un <see cref="cTransmission"/>, que es una clase con métodos nativos.
    /// </summary>
    public class tHandlingData
    {
        public const uint _Size = 0xDC;

        public int BaseAddress;

        public tHandlingData(IntPtr address) => BaseAddress = address.ToInt32();
        public tHandlingData(int address) => BaseAddress = address;

        public int VehicleId
        {
            get => Memory.ReadInt32(BaseAddress + 0x0);
            set => Memory.WriteInt32(BaseAddress + 0x0, value);
        }

        public float Mass
        {
            get => Memory.ReadFloat(BaseAddress + 0x4);
            set => Memory.WriteFloat(BaseAddress + 0x4, value);
        }

        public float MassInverted
        {
            get => Memory.ReadFloat(BaseAddress + 0x8);
            set => Memory.WriteFloat(BaseAddress + 0x8, value);
        }

        public float TurnMass
        {
            get => Memory.ReadFloat(BaseAddress + 0xC);
            set => Memory.WriteFloat(BaseAddress + 0xC, value);
        }

        public CVector Dimensions
        {
            get => Memory.ReadVector(BaseAddress + 0x10);
            set => Memory.WriteVector(BaseAddress + 0x10, value);
        }

        public CVector CentreOfMass
        {
            get => Memory.ReadVector(BaseAddress + 0x1C);
            set => Memory.WriteVector(BaseAddress + 0x1C, value);
        }

        public int PercentSubmerged
        {
            get => Memory.ReadInt32(BaseAddress + 0x28);
            set => Memory.WriteInt32(BaseAddress + 0x28, value);
        }

        public float BuoyancyForce
        {
            get => Memory.ReadFloat(BaseAddress + 0x2C);
            set => Memory.WriteFloat(BaseAddress + 0x2C, value);
        }

        public float TractionMultiplier
        {
            get => Memory.ReadFloat(BaseAddress + 0x30);
            set => Memory.WriteFloat(BaseAddress + 0x30, value);
        }

        /// <summary>Sub-bloque de transmisión @ 0x34 (tamaño 0x60).</summary>
        public cTransmission TransmissionData => new cTransmission(BaseAddress + 0x34);

        public float BrakeDeceleration
        {
            get => Memory.ReadFloat(BaseAddress + 0x94);
            set => Memory.WriteFloat(BaseAddress + 0x94, value);
        }

        public float BrakeBias
        {
            get => Memory.ReadFloat(BaseAddress + 0x98);
            set => Memory.WriteFloat(BaseAddress + 0x98, value);
        }

        public byte ABS
        {
            get => Memory.ReadByte(BaseAddress + 0x9C);
            set => Memory.WriteByte(BaseAddress + 0x9C, value);
        }

        public float SteeringLock
        {
            get => Memory.ReadFloat(BaseAddress + 0xA0);
            set => Memory.WriteFloat(BaseAddress + 0xA0, value);
        }

        public float TractionLoss
        {
            get => Memory.ReadFloat(BaseAddress + 0xA4);
            set => Memory.WriteFloat(BaseAddress + 0xA4, value);
        }

        public float TractionBias
        {
            get => Memory.ReadFloat(BaseAddress + 0xA8);
            set => Memory.WriteFloat(BaseAddress + 0xA8, value);
        }

        public float ABSForce
        {
            get => Memory.ReadFloat(BaseAddress + 0xAC);
            set => Memory.WriteFloat(BaseAddress + 0xAC, value);
        }

        public float SuspensionForceLevel
        {
            get => Memory.ReadFloat(BaseAddress + 0xB0);
            set => Memory.WriteFloat(BaseAddress + 0xB0, value);
        }

        public float SuspensionDampingLevel
        {
            get => Memory.ReadFloat(BaseAddress + 0xB4);
            set => Memory.WriteFloat(BaseAddress + 0xB4, value);
        }

        public float SuspUpperLimit
        {
            get => Memory.ReadFloat(BaseAddress + 0xB8);
            set => Memory.WriteFloat(BaseAddress + 0xB8, value);
        }

        public float SuspLowerLimit
        {
            get => Memory.ReadFloat(BaseAddress + 0xBC);
            set => Memory.WriteFloat(BaseAddress + 0xBC, value);
        }

        public float SuspBias
        {
            get => Memory.ReadFloat(BaseAddress + 0xC0);
            set => Memory.WriteFloat(BaseAddress + 0xC0, value);
        }

        public float SuspAntiDiveMultiplier
        {
            get => Memory.ReadFloat(BaseAddress + 0xC4);
            set => Memory.WriteFloat(BaseAddress + 0xC4, value);
        }

        public float CollisionDamageMultiplier
        {
            get => Memory.ReadFloat(BaseAddress + 0xC8);
            set => Memory.WriteFloat(BaseAddress + 0xC8, value);
        }

        public uint Flags
        {
            get => Memory.ReadUInt32(BaseAddress + 0xCC);
            set => Memory.WriteUInt32(BaseAddress + 0xCC, value);
        }

        public float SeatOffsetDistance
        {
            get => Memory.ReadFloat(BaseAddress + 0xD0);
            set => Memory.WriteFloat(BaseAddress + 0xD0, value);
        }

        public int MonetaryValue
        {
            get => Memory.ReadInt32(BaseAddress + 0xD4);
            set => Memory.WriteInt32(BaseAddress + 0xD4, value);
        }

        public eVehicleLightsSize FrontLights
        {
            get => (eVehicleLightsSize)Memory.ReadByte(BaseAddress + 0xD8);
            set => Memory.WriteByte(BaseAddress + 0xD8, (byte)value);
        }

        public eVehicleLightsSize RearLights
        {
            get => (eVehicleLightsSize)Memory.ReadByte(BaseAddress + 0xD9);
            set => Memory.WriteByte(BaseAddress + 0xD9, (byte)value);
        }
    }
}
