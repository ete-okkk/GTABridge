using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Tipo de zona. Verificado en las jump-tables de <c>CreateZone</c> (0x69152C) y
    /// <c>FindZoneByLabelAndReturnIndex</c> (0x69151C): los índices 0 y 1 apuntan ambos a la
    /// array de navegación (0x94B990), el 2 a la de info-zones (0x862508) y el 3 a la del mapa
    /// (0x78BD20).
    /// </summary>
    public enum eZoneType : byte
    {
        ZONE_DEFAULT = 0,
        ZONE_NAVIG = 1,
        ZONE_INFO = 2,
        ZONE_MAPZONE = 3
    }

    /// <summary>
    /// CZone wrapper (Vice City 1.0 EN). Size: <b>0x38</b>.
    /// <para>
    /// <b>OJO</b>: el header de plugin-sdk VC (<c>CZone.h</c>) es <b>incorrecto</b> para
    /// Vice City (declara <c>name[8]+text[8]</c> y límites <c>short</c> en 0x10..0x1A,
    /// tamaño 0x20). El binario usa un <c>CZone</c> de <b>0x38</b> bytes con límites en
    /// <b>float</b>:
    /// </para>
    /// <list type="bullet">
    /// <item><c>CZone::PointLiesWithinZone</c> (0x4DD750) compara el punto contra floats en
    /// <c>[this+0x8],[this+0xC],[this+0x10]</c> y <c>[this+0x14],[this+0x18],[this+0x1C]</c>.</item>
    /// <item><c>CTheZones::GetNavigationZone</c> (0x4DCC20) = <c>0x94B990 + i*0x38</c>.</item>
    /// <item><c>CTheZones::FindZoneByLabelAndReturnIndex</c> (0x4DD5F0) compara el nombre de
    /// 8 bytes en <c>[this]</c>/<c>[this+4]</c>.</item>
    /// <item><c>CTheZones::LoadOneZone</c> (0x4DBB80) escribe floats en +0x8..+0x1C y campos
    /// hasta +0x34 (stride 0x38 en todas las arrays).</item>
    /// <item>Layout completo: <c>name[8]</c> en 0x0, límites <c>float</c> 0x8..0x1C,
    /// <c>eZoneType</c> 0x20, <c>eLevelName</c> 0x24, <c>zoneinfoDay/Night</c> 0x28/0x2A y
    /// <c>child/parent/next</c> 0x2C/0x30/0x34.</item>
    /// </list>
    /// </summary>
    public class CZone
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x38;

        public int BaseAddress;

        public CZone(IntPtr address) => BaseAddress = address.ToInt32();
        public CZone(int address) => BaseAddress = address;

        private const int nameOffset = 0x0;
        private const int x1Offset = 0x8;
        private const int y1Offset = 0xC;
        private const int z1Offset = 0x10;
        private const int x2Offset = 0x14;
        private const int y2Offset = 0x18;
        private const int z2Offset = 0x1C;
        private const int typeOffset = 0x20;
        private const int levelOffset = 0x24;
        private const int zoneInfoDayOffset = 0x28;
        private const int zoneInfoNightOffset = 0x2A;
        private const int childOffset = 0x2C;
        private const int parentOffset = 0x30;
        private const int nextOffset = 0x34;

        /// <summary>name[8] — etiqueta de la zona (comparada por FindZoneByLabelAndReturnIndex).</summary>
        public string Name => Memory.ReadString(BaseAddress + nameOffset, 8);

        public float X1
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + x1Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + x1Offset, value);
        }

        public float Y1
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + y1Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + y1Offset, value);
        }

        public float Z1
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + z1Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + z1Offset, value);
        }

        public float X2
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + x2Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + x2Offset, value);
        }

        public float Y2
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + y2Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + y2Offset, value);
        }

        public float Z2
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + z2Offset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + z2Offset, value);
        }

        /// <summary><c>eZoneType</c> en 0x20 (4 bytes): 0/1 navegación, 2 info, 3 mapa.</summary>
        public eZoneType Type
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eZoneType)Memory.ReadUInt32(BaseAddress + typeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + typeOffset, (uint)value);
        }

        /// <summary><c>eLevelName</c> en 0x24: isla a la que pertenece la zona.</summary>
        public eLevelName Level
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eLevelName)Memory.ReadUInt32(BaseAddress + levelOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + levelOffset, (uint)value);
        }

        /// <summary><c>zoneinfoDay</c> en 0x28: índice dentro de <c>ZoneInfoArray</c> para el día.</summary>
        public ushort ZoneInfoDay
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + zoneInfoDayOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + zoneInfoDayOffset, value);
        }

        /// <summary><c>zoneinfoNight</c> en 0x2A: índice dentro de <c>ZoneInfoArray</c> para la noche.</summary>
        public ushort ZoneInfoNight
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + zoneInfoNightOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + zoneInfoNightOffset, value);
        }

        /// <summary><c>child</c> (CZone*) en 0x2C: primera zona hija en la jerarquía.</summary>
        public IntPtr Child
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + childOffset);
        }

        /// <summary><c>parent</c> (CZone*) en 0x30.</summary>
        public IntPtr Parent
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + parentOffset);
        }

        /// <summary><c>next</c> (CZone*) en 0x34: siguiente hermana dentro del padre.</summary>
        public IntPtr Next
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + nextOffset);
        }
    }
}
