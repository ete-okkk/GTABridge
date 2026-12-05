using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CZoneInfo wrapper (Vice City 1.0 EN). Size: 0x44.
    /// Offsets verificados contra plugin-sdk (CZoneInfo.h).
    /// </summary>
    public class CZoneInfo
    {
        public int BaseAddress;

        public CZoneInfo(IntPtr address) => BaseAddress = address.ToInt32();
        public CZoneInfo(int address) => BaseAddress = address;

        public ushort CarDensity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + 0x0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + 0x0, value);
        }

        /// <summary>carThreshold[9] @ 0x2.</summary>
        public ushort GetCarThreshold(int i) => Memory.ReadUInt16(BaseAddress + 0x2 + i * 2);
        public void SetCarThreshold(int i, ushort value) => Memory.WriteUInt16(BaseAddress + 0x2 + i * 2, value);

        /// <summary>boatThreshold[2] @ 0x14.</summary>
        public ushort GetBoatThreshold(int i) => Memory.ReadUInt16(BaseAddress + 0x14 + i * 2);
        public void SetBoatThreshold(int i, ushort value) => Memory.WriteUInt16(BaseAddress + 0x14 + i * 2, value);

        /// <summary>gangThreshold[9] @ 0x18.</summary>
        public ushort GetGangThreshold(int i) => Memory.ReadUInt16(BaseAddress + 0x18 + i * 2);
        public void SetGangThreshold(int i, ushort value) => Memory.WriteUInt16(BaseAddress + 0x18 + i * 2, value);

        public ushort CopThreshold
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + 0x2A);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + 0x2A, value);
        }

        public ushort PedDensity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + 0x2C);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + 0x2C, value);
        }

        /// <summary>gangPedThreshold[9] @ 0x2E.</summary>
        public ushort GetGangPedThreshold(int i) => Memory.ReadUInt16(BaseAddress + 0x2E + i * 2);
        public void SetGangPedThreshold(int i, ushort value) => Memory.WriteUInt16(BaseAddress + 0x2E + i * 2, value);

        public ushort CopPedThreshold
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + 0x40);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + 0x40, value);
        }

        public ushort PedGroup
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + 0x42);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + 0x42, value);
        }
    }
}
