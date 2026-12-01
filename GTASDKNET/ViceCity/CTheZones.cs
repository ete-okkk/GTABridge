using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTASDK.ViceCity
{
    /// <summary>Nivel/isla (plugin-sdk eLevelName.h).</summary>
    public enum eLevelName
    {
        LEVEL_GENERIC = 0,
        LEVEL_BEACH = 1,
        LEVEL_MAINLAND = 2
    }

    /// <summary>
    /// CTheZones wrapper (Vice City 1.0 EN). Solo datos y funciones estáticas (cdecl).
    /// Direcciones verificadas contra plugin-sdk (CTheZones.h/.cpp).
    /// <para>
    /// Los parámetros <c>CVector const*</c> del original se exponen como <c>ref CVector</c>
    /// (pointer), NO por valor.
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

        /// <summary>CZone* CTheZones::ZoneInfoArray @ 0x7FA370.</summary>
        public const int ZoneInfoArrayAddress = 0x7FA370;
        /// <summary>CZone* CTheZones::MapZoneArray @ 0x78BD20.</summary>
        public const int MapZoneArrayAddress = 0x78BD20;
        /// <summary>CZone* CTheZones::NavigationZoneArray @ 0x94B990.</summary>
        public const int NavigationZoneArrayAddress = 0x94B990;
        /// <summary>CZone* CTheZones::AudioZoneArray @ 0x9787B8.</summary>
        public const int AudioZoneArrayAddress = 0x9787B8;

        /// <summary>Tamaño de un CZone.</summary>
        public const int ZoneSize = 0x20;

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

        /// <summary>Devuelve la zona de información i del array estático.</summary>
        public static CZone GetZoneInfoByIndex(int i) => new CZone(ZoneInfoArrayAddress + i * ZoneSize);
        /// <summary>Devuelve la zona del mapa i del array estático.</summary>
        public static CZone GetMapZoneByIndex(int i) => new CZone(MapZoneArrayAddress + i * ZoneSize);
        /// <summary>Devuelve la zona de navegación i del array estático.</summary>
        public static CZone GetNavigationZoneByIndex(int i) => new CZone(NavigationZoneArrayAddress + i * ZoneSize);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _GetZoneInfo(ref CVector point, byte arg1);

        /// <summary>CTheZones::GetZoneInfo(CVector const*, uchar) — 0x4DCEA0. Devuelve CZone*.</summary>
        public static CZone GetZoneInfo(ref CVector point, byte arg1)
        {
            IntPtr p = Memory.CallFunction<_GetZoneInfo>(0x4DCEA0)(ref point, arg1);
            return p == IntPtr.Zero ? null : new CZone(p);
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
        private delegate IntPtr _FindAudioZone(ref CVector point);

        /// <summary>CTheZones::FindAudioZone(CVector*) — 0x4DC370.</summary>
        public static CZone FindAudioZone(ref CVector point)
        {
            IntPtr p = Memory.CallFunction<_FindAudioZone>(0x4DC370)(ref point);
            return p == IntPtr.Zero ? null : new CZone(p);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate short _FindZoneByLabel([MarshalAs(UnmanagedType.LPStr)] string name, eZoneType type);

        /// <summary>CTheZones::FindZoneByLabelAndReturnIndex(char*, eZoneType) — 0x4DD5F0.</summary>
        public static short FindZoneByLabelAndReturnIndex(string name, eZoneType type)
            => Memory.CallFunction<_FindZoneByLabel>(0x4DD5F0)(name, type);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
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
