using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTASDK.ViceCity
{
    /// <summary>Tipo de zona (plugin-sdk CZone.h).</summary>
    public enum eZoneType : byte
    {
        ZONE_DEFAULT = 0,
        ZONE_NAVIG = 1,
        ZONE_INFO = 2,
        ZONE_MAPZONE = 3
    }

    /// <summary>
    /// CZone wrapper (Vice City 1.0 EN). Size: 0x20.
    /// Offsets verificados contra plugin-sdk (CZone.h) y el desensamblado.
    /// </summary>
    public class CZone
    {
        public int BaseAddress;

        public CZone(IntPtr address) => BaseAddress = address.ToInt32();
        public CZone(int address) => BaseAddress = address;

        private const int nameOffset = 0x0;
        private const int textOffset = 0x8;
        private const int x1Offset = 0x10;
        private const int y1Offset = 0x12;
        private const int z1Offset = 0x14;
        private const int x2Offset = 0x16;
        private const int y2Offset = 0x18;
        private const int z2Offset = 0x1A;
        private const int zoneExtraIndexInfoOffset = 0x1C;
        private const int typeOffset = 0x1E;
        private const int townNumberOffset = 0x1F;

        /// <summary>name[8] (GXT key).</summary>
        public string Name => Memory.ReadString(BaseAddress + nameOffset, 8);

        /// <summary>text[8].</summary>
        public string Text => Memory.ReadString(BaseAddress + textOffset, 8);

        public short X1
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + x1Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + x1Offset, value);
        }

        public short Y1
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + y1Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + y1Offset, value);
        }

        public short Z1
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + z1Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + z1Offset, value);
        }

        public short X2
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + x2Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + x2Offset, value);
        }

        public short Y2
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + y2Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + y2Offset, value);
        }

        public short Z2
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + z2Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + z2Offset, value);
        }

        public short ZoneExtraIndexInfo
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + zoneExtraIndexInfoOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + zoneExtraIndexInfoOffset, value);
        }

        public eZoneType Type
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eZoneType)Memory.ReadByte(BaseAddress + typeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + typeOffset, (byte)value);
        }

        public byte TownNumber
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + townNumberOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + townNumberOffset, value);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _GetTranslatedName(IntPtr _this);

        /// <summary>CZone::GetTranslatedName() — 0x4DE4B0 (devuelve wchar_t* al GXT).</summary>
        public string GetTranslatedName()
        {
            IntPtr p = Memory.CallFunction<_GetTranslatedName>(0x4DE4B0)((IntPtr)BaseAddress);
            return p == IntPtr.Zero ? null : Marshal.PtrToStringUni(p);
        }
    }
}
