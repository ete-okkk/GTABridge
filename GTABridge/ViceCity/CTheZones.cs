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
            => Memory.CallFunction<_FindAudioZone>(0x4DC370)(ref point);

        /// <summary>Navigation zone pointed to by <c>AudioZoneArray[i]</c> (index -1 → <c>null</c>).</summary>
        public static CZone GetAudioZoneByIndex(int i)
        {
            short navigationIndex = Memory.ReadInt16(AudioZoneArrayAddress + i * 2);
            return navigationIndex < 0 ? null : GetNavigationZoneByIndex(navigationIndex);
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
    }
}
