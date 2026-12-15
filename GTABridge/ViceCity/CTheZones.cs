using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Level/island (plugin-sdk eLevelName.h).</summary>
    public enum eLevelName
    {
        LEVEL_GENERIC = 0,
        LEVEL_BEACH = 1,
        LEVEL_MAINLAND = 2
    }

    /// <summary>
    /// CTheZones wrapper (Vice City 1.0 EN). Data and static functions only (cdecl).
    /// <para>
    /// <b>WARNING</b>: the plugin-sdk VC header is misleading about the arrays. The binary uses:
    /// </para>
    /// <list type="bullet">
    /// <item><c>NavigationZoneArray</c> @ 0x94B990 → <see cref="CZone"/>[N] with <b>stride 0x38</b>.</item>
    /// <item>Info zones @ 0x862508 → <see cref="CZone"/>[169] with <b>stride 0x38</b> (unnamed array in plugin-sdk).</item>
    /// <item><c>MapZoneArray</c> @ 0x78BD20 → <see cref="CZone"/>[N] with <b>stride 0x38</b>.</item>
    /// <item><c>ZoneInfoArray</c> @ 0x7FA370 → <see cref="CZoneInfo"/>[N] with <b>stride 0x44</b> (it is NOT a CZone!).</item>
    /// <item><c>AudioZoneArray</c> @ 0x9787B8 → <c>short</c>[N] (indices into the navigation array; -1 = free).</item>
    /// </list>
    /// <para>
    /// Verified in the disassembly: <c>GetNavigationZone</c> (0x4DCC20) = <c>0x94B990 + i*0x38</c>;
    /// <c>GetZoneInfo</c> (0x4DCEA0) searches at 0x862508 (stride 0x38) and returns
    /// <c>0x7FA370 + index*0x44</c> (a <see cref="CZoneInfo"/>*); <c>FindZoneByLabelAndReturnIndex</c>
    /// (0x4DD5F0) uses 0x94B990/0x862508/0x78BD20 with stride 0x38.
    /// </para>
    /// <para>
    /// <b>Mind the returns:</b> <c>FindInformationZoneForPosition</c> and
    /// <c>FindSmallestNavigationZoneForPosition</c> return a <see cref="CZone"/>* (pointer to the
    /// array), not an index; <c>FindAudioZone</c> returns a <c>short</c> index into
    /// <c>AudioZoneArray</c> (or -1). Treating the pointer as an index made
    /// <see cref="GTABridge.Gameplay.Zone.At"/> always fall into an invalid zone.
    /// </para>
    /// </summary>
    public static class CTheZones
    {
        private const int ZoneSerializedSize = 0x38;
        private const int m_CurrLevelAddr = 0x97F204;
        private const int TotalNumberOfMapZonesAddr = 0xA10A32;
        private const int TotalNumberOfInfoZonesAddr = 0xA1096A;
        private const int TotalNumberOfNavigationZonesAddr = 0xA10A58;
        private const int NumberOfAudioZonesAddr = 0xA10A46;
        private const int FindIndexAddr = 0xA1096C;

        /// <summary><c>CZoneInfo* ZoneInfoArray</c> @ 0x7FA370 (stride 0x44).</summary>
        public const int ZoneInfoArrayAddress = 0x7FA370;
        /// <summary><c>CZone* MapZoneArray</c> @ 0x78BD20 (stride 0x38).</summary>
        public const int MapZoneArrayAddress = 0x78BD20;
        /// <summary><c>CZone* NavigationZoneArray</c> @ 0x94B990 (stride 0x38).</summary>
        public const int NavigationZoneArrayAddress = 0x94B990;
        /// <summary>Info zones @ 0x862508 (stride 0x38). Not in the plugin-sdk header.</summary>
        public const int InfoZoneArrayAddress = 0x862508;
        /// <summary><c>short AudioZoneArray</c> @ 0x9787B8 (stride 0x2).</summary>
        public const int AudioZoneArrayAddress = 0x9787B8;

        /// <summary>Size of a CZone (0x38).</summary>
        public const int ZoneSize = 0x38;
        /// <summary>Size of a CZoneInfo (0x44).</summary>
        public const int ZoneInfoSize = 0x44;

        public static eLevelName CurrLevel
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eLevelName)Memory.ReadInt32(m_CurrLevelAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(m_CurrLevelAddr, (int)value);
        }

        public static short TotalNumberOfMapZones
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(TotalNumberOfMapZonesAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(TotalNumberOfMapZonesAddr, value);
        }

        public static short TotalNumberOfInfoZones
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(TotalNumberOfInfoZonesAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(TotalNumberOfInfoZonesAddr, value);
        }

        public static short TotalNumberOfNavigationZones
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(TotalNumberOfNavigationZonesAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(TotalNumberOfNavigationZonesAddr, value);
        }

        public static short NumberOfAudioZones
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(NumberOfAudioZonesAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(NumberOfAudioZonesAddr, value);
        }

        public static short FindIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(FindIndexAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(FindIndexAddr, value);
        }

        /// <summary>Navigation zone i (NavigationZoneArray, stride 0x38).</summary>
        public static CZone GetNavigationZoneByIndex(int i) => new CZone(NavigationZoneArrayAddress + i * ZoneSize);
        /// <summary>Map zone i (MapZoneArray, stride 0x38).</summary>
        public static CZone GetMapZoneByIndex(int i) => new CZone(MapZoneArrayAddress + i * ZoneSize);
        /// <summary>Info-zone i (0x862508, stride 0x38).</summary>
        public static CZone GetInfoZoneByIndex(int i) => new CZone(InfoZoneArrayAddress + i * ZoneSize);
        /// <summary>CZoneInfo i (ZoneInfoArray @ 0x7FA370, stride 0x44).</summary>
        public static CZoneInfo GetZoneInfoByIndex(int i) => new CZoneInfo(ZoneInfoArrayAddress + i * ZoneInfoSize);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _GetNavigationZone(ushort index);

        /// <summary>CTheZones::GetNavigationZone(ushort) — 0x4DCC20. Returns CZone* (0x94B990 + i*0x38).</summary>
        public static CZone GetNavigationZone(ushort index)
        {
            IntPtr p = Memory.CallFunction<_GetNavigationZone>(0x4DCC20)(index);
            return p == IntPtr.Zero ? null : new CZone(p);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _GetZoneInfo(ref CVector point, byte arg1);

        /// <summary>
        /// CTheZones::GetZoneInfo(CVector const*, uchar) — 0x4DCEA0.
        /// Returns a <see cref="CZoneInfo"/>* (NOT a CZone*): it indexes 0x7FA370 with stride 0x44.
        /// </summary>
        public static CZoneInfo GetZoneInfo(ref CVector point, byte arg1)
        {
            IntPtr p = Memory.CallFunction<_GetZoneInfo>(0x4DCEA0)(ref point, arg1);
            return p == IntPtr.Zero ? null : new CZoneInfo(p);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _GetLevelFromPosition(ref CVector point);

        /// <summary>CTheZones::GetLevelFromPosition(CVector const*) — 0x4DD300.</summary>
        public static eLevelName GetLevelFromPosition(ref CVector point)
            => (eLevelName)Memory.CallFunction<_GetLevelFromPosition>(0x4DD300)(ref point);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _FindSmallestNavigationZoneForPosition(ref CVector point, bool findDef, bool findNavig);

        /// <summary>CTheZones::FindSmallestNavigationZoneForPosition(CVector const*, bool, bool) — 0x4DD060.</summary>
        public static CZone FindSmallestNavigationZoneForPosition(ref CVector point, bool findDef, bool findNavig)
        {
            IntPtr p = Memory.CallFunction<_FindSmallestNavigationZoneForPosition>(0x4DD060)(ref point, findDef, findNavig);
            return p == IntPtr.Zero ? null : new CZone(p);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _FindInformationZoneForPosition(ref CVector point);

        /// <summary>
        /// CTheZones::FindInformationZoneForPosition(CVector const*) — 0x4DD160.
        /// Returns a <see cref="CZone"/>* (never <c>null</c>: if the point does not fall in any
        /// info-zone it returns <c>InfoZoneArray[0]</c>, the <c>CITYINF</c> zone that covers the map).
        /// </summary>
        public static CZone FindInformationZoneForPosition(ref CVector point)
        {
            IntPtr p = Memory.CallFunction<_FindInformationZoneForPosition>(0x4DD160)(ref point);
            return p == IntPtr.Zero ? null : new CZone(p);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate short _FindAudioZone(ref CVector point);

        /// <summary>
        /// CTheZones::FindAudioZone(CVector*) — 0x4DC370. Returns the index into
        /// <c>AudioZoneArray</c>, or -1. The zone is resolved with <see cref="GetAudioZoneByIndex"/>.
        /// </summary>
        public static short FindAudioZoneIndex(ref CVector point)
        {
            if (!Memory.IsViceCityImage())
                return -1;
            return Memory.CallFunction<_FindAudioZone>(0x4DC370)(ref point);
        }

        /// <summary>Navigation zone pointed to by <c>AudioZoneArray[i]</c> (out of range or -1 results in null).</summary>
        public static CZone GetAudioZoneByIndex(int i)
        {
            if (i < 0 || i >= 256 || !Memory.IsViceCityImage())
                return null;
            short audioZones = Memory.ReadInt16(NumberOfAudioZonesAddr);
            if (audioZones > 0 && i >= audioZones)
                return null;
            if (!Memory.IsReadable(AudioZoneArrayAddress + i * 2, 2))
                return null;
            short navigationIndex = Memory.ReadInt16(AudioZoneArrayAddress + i * 2);
            short navZones = Memory.ReadInt16(TotalNumberOfNavigationZonesAddr);
            if (navigationIndex < 0 || (navZones > 0 && navigationIndex >= navZones))
                return null;
            return GetNavigationZoneByIndex(navigationIndex);
        }

        /// <summary>Audio zone containing the point, or <c>null</c>.</summary>
        public static CZone FindAudioZone(ref CVector point)
        {
            short index = FindAudioZoneIndex(ref point);
            return index < 0 ? null : GetAudioZoneByIndex(index);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate short _FindZoneByLabel([MarshalAs(UnmanagedType.LPStr)] string name, eZoneType type);

        /// <summary>CTheZones::FindZoneByLabelAndReturnIndex(char*, eZoneType) — 0x4DD5F0.</summary>
        public static short FindZoneByLabelAndReturnIndex(string name, eZoneType type)
            => Memory.CallFunction<_FindZoneByLabel>(0x4DD5F0)(name, type);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PointLiesWithinZone(ref CVector point, IntPtr zone);

        /// <summary>CTheZones::PointLiesWithinZone(CVector const*, CZone*) — 0x4DD750.</summary>
        public static bool PointLiesWithinZone(ref CVector point, CZone zone)
            => Memory.CallFunction<_PointLiesWithinZone>(0x4DD750)(ref point, (IntPtr)zone.BaseAddress);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate short _GetZoneInfoForTimeOfDay(ref CVector point, IntPtr zoneInfo);

        /// <summary>CTheZones::GetZoneInfoForTimeOfDay(CVector const*, CZoneInfo*) — 0x4DC500.</summary>
        public static short GetZoneInfoForTimeOfDay(ref CVector point, CZoneInfo zoneInfo)
            => Memory.CallFunction<_GetZoneInfoForTimeOfDay>(0x4DC500)(ref point, (IntPtr)zoneInfo.BaseAddress);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _Update();

        /// <summary>CTheZones::Update() — 0x4DDDF0.</summary>
        public static void Update() => Memory.CallFunction<_Update>(0x4DDDF0)();

        // --- Remaining CTheZones helpers (plugin-sdk CTheZones.cpp, VC 1.0 EN) ---

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CreateZoneFn(IntPtr name, eZoneType type,
            float posX1, float posY1, float posZ1, float posX2, float posY2, float posZ2,
            eLevelName island);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate short _FindNextZoneFn(IntPtr name, eZoneType type);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _CdeclZonesVoid();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ZonesTwoZoneBool(IntPtr first, IntPtr second);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ZonesPtrUInt(IntPtr data, uint size);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ZonesOneZoneFn(IntPtr zone, ref IntPtr data, ref uint size, eZoneType type);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate byte _ZonesPostCreationFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ZonesSaveAllFn(IntPtr data, ref uint size);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ZonesSetPedGroupFn(ushort zoneIndex, byte dayOrNight, ushort group);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ZonesSetCarInfoFn(int zoneIndex, byte dayOrNight,
            short density, short copThreshold, IntPtr carThresholds);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ZonesSetCivilianCarInfoFn(int zoneIndex, byte dayOrNight,
            IntPtr carThresholds, IntPtr boatThresholds);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ZonesSetPedInfoFn(int zoneIndex, byte dayOrNight,
            short p0, short p1, short p2, short p3, short p4,
            short p5, short p6, short p7, short p8, short p9, short p10);

        private static readonly object ZoneNameLock = new object();
        private static IntPtr _zoneNameBuffer;

        private static IntPtr PinZoneName(string name)
        {
            if (_zoneNameBuffer == IntPtr.Zero)
                _zoneNameBuffer = Memory.AllocateZeroed(32);
            int length = name == null ? 0 : name.Length;
            if (length > 7)
                length = 7;
            lock (ZoneNameLock)
            {
                Memory.ZeroMemory(_zoneNameBuffer, 32);
                for (int i = 0; i < length; i++)
                    Marshal.WriteByte(_zoneNameBuffer, i, (byte)name[i]);
            }
            return _zoneNameBuffer;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool ValidZone(CZone zone)
        {
            return zone != null && Memory.IsValidPointer(zone.BaseAddress, (int)CZone._Size, 1);
        }

        private static bool ValidInfoZoneIndex(int index)
        {
            return index >= 0 && index < 169;
        }

        private static bool ValidZoneType(eZoneType type)
        {
            return (int)type >= 0 && (int)type <= 3;
        }

        /// <summary><c>CTheZones::CreateZone</c> (0x4DDB80). Name is limited to 7 chars.</summary>
        public static void CreateZone(string name, eZoneType type,
            float posX1, float posY1, float posZ1, float posX2, float posY2, float posZ2,
            eLevelName island)
        {
            if (string.IsNullOrEmpty(name) || !ValidZoneType(type) || (int)island < 0 || (int)island > 2)
                return;
            if (!IsFinite(posX1) || !IsFinite(posY1) || !IsFinite(posZ1) ||
                !IsFinite(posX2) || !IsFinite(posY2) || !IsFinite(posZ2))
                return;
            lock (ZoneNameLock)
            {
                IntPtr buffer = PinZoneName(name);
                Memory.CallFunction<_CreateZoneFn>(0x4DDB80)(buffer, type,
                    posX1, posY1, posZ1, posX2, posY2, posZ2, island);
            }
        }

        /// <summary><c>CTheZones::FindNextZoneByLabelAndReturnIndex</c> (0x4DD4A0).</summary>
        public static short FindNextZoneByLabelAndReturnIndex(string name, eZoneType type)
        {
            if (string.IsNullOrEmpty(name) || !ValidZoneType(type))
                return -1;
            lock (ZoneNameLock)
            {
                IntPtr buffer = PinZoneName(name);
                return Memory.CallFunction<_FindNextZoneFn>(0x4DD4A0)(buffer, type);
            }
        }

        /// <summary><c>CTheZones::Init</c> (0x4DDFA0).</summary>
        public static void Init() => Memory.CallFunction<_CdeclZonesVoid>(0x4DDFA0)();

        /// <summary><c>CTheZones::InitialiseAudioZoneArray</c> (0x4DC430).</summary>
        public static void InitialiseAudioZoneArray() => Memory.CallFunction<_CdeclZonesVoid>(0x4DC430)();

        /// <summary><c>CTheZones::InsertZoneIntoZoneHierRecursive</c> (0x4DD9D0).</summary>
        public static bool InsertZoneIntoZoneHierRecursive(CZone currentZone, CZone otherZone)
        {
            if (!ValidZone(currentZone) || !ValidZone(otherZone))
                return false;
            return Memory.CallFunction<_ZonesTwoZoneBool>(0x4DD9D0)(
                (IntPtr)currentZone.BaseAddress, (IntPtr)otherZone.BaseAddress);
        }

        /// <summary><c>CTheZones::ZoneIsEntirelyContainedWithinOtherZone</c> (0x4DD7D0).</summary>
        public static bool ZoneIsEntirelyContainedWithinOtherZone(CZone currentZone, CZone otherZone)
        {
            if (!ValidZone(currentZone) || !ValidZone(otherZone))
                return false;
            return Memory.CallFunction<_ZonesTwoZoneBool>(0x4DD7D0)(
                (IntPtr)currentZone.BaseAddress, (IntPtr)otherZone.BaseAddress);
        }

        /// <summary><c>CTheZones::LoadAllZones</c> (0x4DBCB0).</summary>
        public static void LoadAllZones(IntPtr data, uint size)
        {
            if (data == IntPtr.Zero || size == 0 || size > 0x1000000 || !Memory.IsReadable(data, (int)size))
                return;
            Memory.CallFunction<_ZonesPtrUInt>(0x4DBCB0)(data, size);
        }

        /// <summary>
        /// <c>CTheZones::LoadOneZone</c> (0x4DBB80). Advances <paramref name="data"/> and
        /// increments <paramref name="size"/> by the 56 serialized bytes of one zone; the native
        /// reads those bytes unconditionally, so <paramref name="size"/> is a running counter
        /// (which may start at 0), not a remaining-capacity limit.
        /// </summary>
        public static void LoadOneZone(CZone zone, ref IntPtr data, ref uint size, eZoneType type)
        {
            if (!ValidZone(zone) || data == IntPtr.Zero || !ValidZoneType(type))
                return;
            if (size > uint.MaxValue - ZoneSerializedSize)
                return;
            if (!Memory.IsReadable(data, ZoneSerializedSize))
                return;
            Memory.CallFunction<_ZonesOneZoneFn>(0x4DBB80)(
                (IntPtr)zone.BaseAddress, ref data, ref size, type);
        }

        /// <summary>
        /// <c>CTheZones::SaveAllZones</c> (0x4DC090). Writes the whole zone block (35808 bytes in
        /// vanilla VC) to <paramref name="data"/> and overwrites <paramref name="size"/> with the
        /// byte count (0x8BE0); the native does not check the input size as a capacity, so the
        /// buffer must be large enough.
        /// </summary>
        public static void SaveAllZones(IntPtr data, ref uint size)
        {
            if (data == IntPtr.Zero || size > 0x1000000 || !Memory.IsReadable(data, 1))
                return;
            Memory.CallFunction<_ZonesSaveAllFn>(0x4DC090)(data, ref size);
        }

        /// <summary>
        /// <c>CTheZones::SaveOneZone</c> (0x4DBF30). Writes the 56 serialized bytes of
        /// <paramref name="zone"/> at <paramref name="data"/> and advances <paramref name="data"/>
        /// by 56 while incrementing <paramref name="size"/> by 56. <paramref name="size"/> is an
        /// in/out running byte counter (it may start at 0); the native does not use it as a
        /// capacity limit.
        /// </summary>
        public static void SaveOneZone(CZone zone, ref IntPtr data, ref uint size, eZoneType type)
        {
            if (!ValidZone(zone) || data == IntPtr.Zero || !ValidZoneType(type))
                return;
            if (size > uint.MaxValue - ZoneSerializedSize)
                return;
            if (!Memory.IsReadable(data, ZoneSerializedSize))
                return;
            Memory.CallFunction<_ZonesOneZoneFn>(0x4DBF30)(
                (IntPtr)zone.BaseAddress, ref data, ref size, type);
        }

        /// <summary><c>CTheZones::PostZoneCreation</c> (0x4DDA90).</summary>
        public static byte PostZoneCreation()
        {
            return Memory.CallFunction<_ZonesPostCreationFn>(0x4DDA90)();
        }

        /// <summary><c>CTheZones::SetPedGroup</c> (0x4DCC30).</summary>
        public static void SetPedGroup(ushort zoneIndex, byte dayOrNight, ushort group)
        {
            if (!ValidInfoZoneIndex(zoneIndex))
                return;
            Memory.CallFunction<_ZonesSetPedGroupFn>(0x4DCC30)(zoneIndex, dayOrNight, group);
        }

        /// <summary>
        /// <c>CTheZones::SetZoneCarInfo</c> (0x4DCDF0). <paramref name="carThresholds"/> must
        /// contain 9 short values (the native car-threshold table).
        /// </summary>
        public static void SetZoneCarInfo(int zoneIndex, byte dayOrNight, short density,
            short copThreshold, short[] carThresholds)
        {
            if (!ValidInfoZoneIndex(zoneIndex) || carThresholds == null || carThresholds.Length < 9)
                return;
            IntPtr buffer = Memory.Allocate(18);
            try
            {
                Marshal.Copy(carThresholds, 0, buffer, 9);
                Memory.CallFunction<_ZonesSetCarInfoFn>(0x4DCDF0)(
                    zoneIndex, dayOrNight, density, copThreshold, buffer);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// <c>CTheZones::SetZoneCivilianCarInfo</c> (0x4DCD40). <paramref name="carThresholds"/>
        /// has 9 shorts and <paramref name="boatThresholds"/> has 2 shorts.
        /// </summary>
        public static void SetZoneCivilianCarInfo(int zoneIndex, byte dayOrNight,
            short[] carThresholds, short[] boatThresholds)
        {
            if (!ValidInfoZoneIndex(zoneIndex) || carThresholds == null || carThresholds.Length < 9 ||
                boatThresholds == null || boatThresholds.Length < 2)
                return;
            IntPtr carBuffer = Memory.Allocate(18);
            IntPtr boatBuffer = Memory.Allocate(4);
            try
            {
                Marshal.Copy(carThresholds, 0, carBuffer, 9);
                Marshal.Copy(boatThresholds, 0, boatBuffer, 2);
                Memory.CallFunction<_ZonesSetCivilianCarInfoFn>(0x4DCD40)(
                    zoneIndex, dayOrNight, carBuffer, boatBuffer);
            }
            finally
            {
                Marshal.FreeHGlobal(carBuffer);
                Marshal.FreeHGlobal(boatBuffer);
            }
        }

        /// <summary><c>CTheZones::SetZonePedInfo</c> (0x4DCC70).</summary>
        public static void SetZonePedInfo(int zoneIndex, byte dayOrNight,
            short p0, short p1, short p2, short p3, short p4,
            short p5, short p6, short p7, short p8, short p9, short p10)
        {
            if (!ValidInfoZoneIndex(zoneIndex))
                return;
            Memory.CallFunction<_ZonesSetPedInfoFn>(0x4DCC70)(zoneIndex, dayOrNight,
                p0, p1, p2, p3, p4, p5, p6, p7, p8, p9, p10);
        }
    }
}
