using System;
using System.Runtime.CompilerServices;

namespace GTASDK.ViceCity
{
    /// <summary>
    /// Occupants and the handful of fields a mod reads on almost every vehicle, taken from
    /// plugin-sdk's <c>CVehicle.h</c> (Vice City 1.0 EN). Only the part of the class the SDK
    /// already documented is exposed here; the rest of the layout stays in the plugin-sdk
    /// wrapper set.
    /// </summary>
    public partial class CVehicle
    {
        // --- Offsets (VALIDATE_OFFSET, plugin-sdk CVehicle.h, VC 1.0 EN) ---
        private const int m_nPrimaryColorOffset = 0x1A0;
        private const int m_nSecondaryColorOffset = 0x1A1;
        private const int m_pDriverOffset = 0x1A8;
        private const int m_apPassengersOffset = 0x1AC;   // CPed*[8]
        private const int m_nNumPassengersOffset = 0x1CC;
        private const int m_nMaxPassengersOffset = 0x1D0;
        private const int m_nCreatedByOffset = 0x1F8;
        private const int m_fHealthOffset = 0x204;
        private const int m_nCurrentGearOffset = 0x208;

        /// <summary>Driver of the vehicle, or null when there is none or the pointer is stale.</summary>
        public CPed Driver
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int pointer;
                if (!Memory.TryReadPointer(BaseAddress + m_pDriverOffset, out pointer))
                    return null;
                return new CPed((IntPtr)pointer);
            }
        }

        /// <summary>Passenger at <paramref name="index"/> (0..7), or null when there is none.</summary>
        public CPed GetPassenger(int index)
        {
            if (index < 0 || index >= 8)
                throw new ArgumentOutOfRangeException(nameof(index), "0..7");

            int pointer;
            if (!Memory.TryReadPointer(BaseAddress + m_apPassengersOffset + index * 4, out pointer))
                return null;
            return new CPed((IntPtr)pointer);
        }

        /// <summary>Number of passengers currently inside (the driver is not counted).</summary>
        public byte NumPassengers
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { return Memory.ReadByte(BaseAddress + m_nNumPassengersOffset); }
        }

        /// <summary>Maximum number of passengers the model allows.</summary>
        public byte MaxPassengers
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { return Memory.ReadByte(BaseAddress + m_nMaxPassengersOffset); }
        }

        /// <summary>Who created the vehicle (<c>eVehicleCreatedBy</c>): random traffic, mission, parked or permanent.</summary>
        public byte CreatedBy
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { return Memory.ReadByte(BaseAddress + m_nCreatedByOffset); }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { Memory.WriteByte(BaseAddress + m_nCreatedByOffset, value); }
        }

        /// <summary>Vehicle health (<c>CVehicle::m_fHealth</c>).</summary>
        public float Health
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { return Memory.ReadFloat(BaseAddress + m_fHealthOffset); }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { Memory.WriteFloat(BaseAddress + m_fHealthOffset, value); }
        }

        /// <summary>Colour slot painted on the primary body work (0..255).</summary>
        public byte PrimaryColor
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { return Memory.ReadByte(BaseAddress + m_nPrimaryColorOffset); }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { Memory.WriteByte(BaseAddress + m_nPrimaryColorOffset, value); }
        }

        /// <summary>Colour slot painted on the secondary body work (0..255).</summary>
        public byte SecondaryColor
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { return Memory.ReadByte(BaseAddress + m_nSecondaryColorOffset); }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set { Memory.WriteByte(BaseAddress + m_nSecondaryColorOffset, value); }
        }

        /// <summary>Gear the transmission is in (only meaningful while the engine runs).</summary>
        public byte CurrentGear
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { return Memory.ReadByte(BaseAddress + m_nCurrentGearOffset); }
        }
    }
}
