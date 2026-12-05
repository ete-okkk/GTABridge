using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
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
    /// <para>
    /// <b>OJO</b>: el header de plugin-sdk VC es engañoso con las arrays. El binario usa:
    /// </para>
    /// <list type="bullet">
    /// <item><c>NavigationZoneArray</c> @ 0x94B990 → <see cref="CZone"/>[N] con <b>stride 0x38</b>.</item>
    /// <item>Info zones @ 0x862508 → <see cref="CZone"/>[169] con <b>stride 0x38</b> (array sin nombre en plugin-sdk).</item>
    /// <item><c>MapZoneArray</c> @ 0x78BD20 → <see cref="CZone"/>[N] con <b>stride 0x38</b>.</item>
    /// <item><c>ZoneInfoArray</c> @ 0x7FA370 → <see cref="CZoneInfo"/>[N] con <b>stride 0x44</b> (¡NO es CZone!).</item>
    /// <item><c>AudioZoneArray</c> @ 0x9787B8 → <c>short</c>[N] (índices dentro de la array de navegación; -1 = libre).</item>
    /// </list>
    /// <para>
    /// Verificado en el desensamblado: <c>GetNavigationZone</c> (0x4DCC20) = <c>0x94B990 + i*0x38</c>;
    /// <c>GetZoneInfo</c> (0x4DCEA0) busca en 0x862508 (stride 0x38) y devuelve
    /// <c>0x7FA370 + índice*0x44</c> (un <see cref="CZoneInfo"/>*); <c>FindZoneByLabelAndReturnIndex</c>
    /// (0x4DD5F0) usa 0x94B990/0x862508/0x78BD20 con stride 0x38.
    /// </para>
    /// <para>
    /// <b>Cuidado con los retornos:</b> <c>FindInformationZoneForPosition</c> y
    /// <c>FindSmallestNavigationZoneForPosition</c> devuelven un <see cref="CZone"/>* (puntero a la
    /// array), no un índice; <c>FindAudioZone</c> devuelve un índice <c>short</c> dentro de
    /// <c>AudioZoneArray</c> (o -1). Tratar el puntero como índice hacía que
    /// <see cref="GTABridge.Gameplay.Zone.At"/> cayera siempre en zona inválida.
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
        /// <summary>Info zones @ 0x862508 (stride 0x38). No está en el header de plugin-sdk.</summary>
        public const int InfoZoneArrayAddress = 0x862508;
        /// <summary><c>short AudioZoneArray</c> @ 0x9787B8 (stride 0x2).</summary>
        public const int AudioZoneArrayAddress = 0x9787B8;

        /// <summary>Tamaño de un CZone (0x38).</summary>
        public const int ZoneSize = 0x38;
        /// <summary>Tamaño de un CZoneInfo (0x44).</summary>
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

        /// <summary>Zona de navegación i (NavigationZoneArray, stride 0x38).</summary>
        public static CZone GetNavigationZoneByIndex(int i) => new CZone(NavigationZoneArrayAddress + i * ZoneSize);
        /// <summary>Zona del mapa i (MapZoneArray, stride 0x38).</summary>
        public static CZone GetMapZoneByIndex(int i) => new CZone(MapZoneArrayAddress + i * ZoneSize);
        /// <summary>Info-zone i (0x862508, stride 0x38).</summary>
        public static CZone GetInfoZoneByIndex(int i) => new CZone(InfoZoneArrayAddress + i * ZoneSize);
        /// <summary>CZoneInfo i (ZoneInfoArray @ 0x7FA370, stride 0x44).</summary>
        public static CZoneInfo GetZoneInfoByIndex(int i) => new CZoneInfo(ZoneInfoArrayAddress + i * ZoneInfoSize);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _GetNavigationZone(ushort index);

        /// <summary>CTheZones::GetNavigationZone(ushort) — 0x4DCC20. Devuelve CZone* (0x94B990 + i*0x38).</summary>
        public static CZone GetNavigationZone(ushort index)
        {
            IntPtr p = Memory.CallFunction<_GetNavigationZone>(0x4DCC20)(index);
            return p == IntPtr.Zero ? null : new CZone(p);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _GetZoneInfo(ref CVector point, byte arg1);

        /// <summary>
        /// CTheZones::GetZoneInfo(CVector const*, uchar) — 0x4DCEA0.
        /// Devuelve un <see cref="CZoneInfo"/>* (NO un CZone*): indexa 0x7FA370 con stride 0x44.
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
        /// Devuelve un <see cref="CZone"/>* (nunca <c>null</c>: si el punto no cae en ninguna
        /// info-zone devuelve <c>InfoZoneArray[0]</c>, la zona <c>CITYINF</c> que cubre el mapa).
        /// </summary>
        public static CZone FindInformationZoneForPosition(ref CVector point)
        {
            IntPtr p = Memory.CallFunction<_FindInformationZoneForPosition>(0x4DD160)(ref point);
            return p == IntPtr.Zero ? null : new CZone(p);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate short _FindAudioZone(ref CVector point);

        /// <summary>
        /// CTheZones::FindAudioZone(CVector*) — 0x4DC370. Devuelve el índice dentro de
        /// <c>AudioZoneArray</c>, o -1. La zona se resuelve con <see cref="GetAudioZoneByIndex"/>.
        /// </summary>
        public static short FindAudioZoneIndex(ref CVector point)
            => Memory.CallFunction<_FindAudioZone>(0x4DC370)(ref point);

        /// <summary>Zona de navegación apuntada por <c>AudioZoneArray[i]</c> (índice -1 → <c>null</c>).</summary>
        public static CZone GetAudioZoneByIndex(int i)
        {
            short navigationIndex = Memory.ReadInt16(AudioZoneArrayAddress + i * 2);
            return navigationIndex < 0 ? null : GetNavigationZoneByIndex(navigationIndex);
        }

        /// <summary>Zona de audio que contiene el punto, o <c>null</c>.</summary>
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
