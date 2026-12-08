using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Zone type. Verified in the jump tables of <c>CreateZone</c> (0x69152C) and
    /// <c>FindZoneByLabelAndReturnIndex</c> (0x69151C): indices 0 and 1 both point to the
    /// navigation array (0x94B990), 2 to the info-zones one (0x862508) and 3 to the map one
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
    /// <b>WARNING</b>: the plugin-sdk VC header (<c>CZone.h</c>) is <b>incorrect</b> for
    /// Vice City (it declares <c>name[8]+text[8]</c> and <c>short</c> bounds at 0x10..0x1A,
    /// size 0x20). The binary uses a <c>CZone</c> of <b>0x38</b> bytes with <b>float</b>
    /// bounds:
    /// </para>
    /// <list type="bullet">
    /// <item><c>CZone::PointLiesWithinZone</c> (0x4DD750) compares the point against floats at
    /// <c>[this+0x8],[this+0xC],[this+0x10]</c> and <c>[this+0x14],[this+0x18],[this+0x1C]</c>.</item>
    /// <item><c>CTheZones::GetNavigationZone</c> (0x4DCC20) = <c>0x94B990 + i*0x38</c>.</item>
    /// <item><c>CTheZones::FindZoneByLabelAndReturnIndex</c> (0x4DD5F0) compares the 8-byte
    /// name at <c>[this]</c>/<c>[this+4]</c>.</item>
    /// <item><c>CTheZones::LoadOneZone</c> (0x4DBB80) writes floats at +0x8..+0x1C and fields
    /// up to +0x34 (stride 0x38 in all the arrays).</item>
    /// <item>Full layout: <c>name[8]</c> at 0x0, <c>float</c> bounds 0x8..0x1C,
    /// <c>eZoneType</c> 0x20, <c>eLevelName</c> 0x24, <c>zoneinfoDay/Night</c> 0x28/0x2A and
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

        /// <summary>name[8] — zone label (compared by FindZoneByLabelAndReturnIndex).</summary>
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

        /// <summary><c>eZoneType</c> at 0x20 (4 bytes): 0/1 navigation, 2 info, 3 map.</summary>
        public eZoneType Type
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eZoneType)Memory.ReadUInt32(BaseAddress + typeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + typeOffset, (uint)value);
        }

        /// <summary><c>eLevelName</c> at 0x24: island the zone belongs to.</summary>
        public eLevelName Level
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eLevelName)Memory.ReadUInt32(BaseAddress + levelOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + levelOffset, (uint)value);
        }

        /// <summary><c>zoneinfoDay</c> at 0x28: index into <c>ZoneInfoArray</c> for the day.</summary>
        public ushort ZoneInfoDay
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + zoneInfoDayOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + zoneInfoDayOffset, value);
        }

        /// <summary><c>zoneinfoNight</c> at 0x2A: index into <c>ZoneInfoArray</c> for the night.</summary>
        public ushort ZoneInfoNight
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + zoneInfoNightOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + zoneInfoNightOffset, value);
        }

        /// <summary><c>child</c> (CZone*) at 0x2C: first child zone in the hierarchy.</summary>
        public IntPtr Child
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + childOffset);
        }

        /// <summary><c>parent</c> (CZone*) at 0x30.</summary>
        public IntPtr Parent
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + parentOffset);
        }

        /// <summary><c>next</c> (CZone*) at 0x34: next sibling within the parent.</summary>
        public IntPtr Next
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + nextOffset);
        }
    }
}
