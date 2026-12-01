using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTASDK.ViceCity
{
    /// <summary>Colores de blip (plugin-sdk CRadar.h).</summary>
    public enum eBlipColour : uint
    {
        BLIP_COLOUR_RED = 0,
        BLIP_COLOUR_GREEN = 1,
        BLIP_COLOUR_LIGHT_BLUE = 2,
        BLIP_COLOUR_GRAY = 3,
        BLIP_COLOUR_YELLOW = 4,
        BLIP_COLOUR_MAGENTA = 5,
        BLIP_COLOUR_CYAN = 6
    }

    /// <summary>Modo de visualización de un blip (plugin-sdk CRadar.h).</summary>
    public enum eBlipDisplay : ushort
    {
        BLIP_DISPLAY_NEITHER = 0,
        BLIP_DISPLAY_MARKER_ONLY = 1,
        BLIP_DISPLAY_BLIP_ONLY = 2,
        BLIP_DISPLAY_BOTH = 3
    }

    /// <summary>Tipo de blip (plugin-sdk CRadar.h).</summary>
    public enum eBlipType : uint
    {
        BLIP_NONE = 0,
        BLIP_CAR = 1,
        BLIP_CHAR = 2,
        BLIP_OBJECT = 3,
        BLIP_COORD = 4,
        BLIP_CONTACTPOINT = 5,
        BLIP_SPOTLIGHT = 6,
        BLIP_PICKUP = 7,
        BLIP_AIRSTRIP = 8
    }

    /// <summary>
    /// tRadarTrace wrapper (Vice City 1.0 EN). Size: 0x38.
    /// Offsets verificados contra plugin-sdk (CRadar.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct tRadarTrace
    {
        /// <summary>Size of this type in native code, in bytes.</summary>
        public const uint _Size = 0x38;

        public uint m_nColour;        // 0x0  see eBlipColour
        public uint m_nBlipType;      // 0x4  see eBlipType
        public int m_nEntityHandle;   // 0x8
        public CVector m_vec2DPos;    // 0xC  (3d)
        public CVector m_vecPos;      // 0x18
        public ushort m_nBlipIndex;   // 0x24
        public byte m_bBright;        // 0x26
        public byte m_bInUse;         // 0x27
        public byte m_bShortRange;    // 0x28
        public byte m_bUnk;           // 0x29
        public float m_fSphereRadius; // 0x2C
        public ushort m_nBlipSize;    // 0x30
        public ushort m_nBlipDisplay; // 0x32  see eBlipDisplay
        public ushort m_nRadarSprite; // 0x34  see eRadarSprite
    }

    /// <summary>
    /// CRadar wrapper (Vice City 1.0 EN). Solo datos estáticos y funciones (cdecl).
    /// Direcciones verificadas contra plugin-sdk (CRadar.cpp).
    /// </summary>
    public static class CRadar
    {
        private const int cachedCosAddr = 0x704840;
        private const int cachedSinAddr = 0x70483C;
        private const int MapLegendListAddr = 0xA10994;
        private const int MapLegendCounterAddr = 0xA10A40;
        private const int vec2DRadarOriginAddr = 0x704734;
        private const int m_radarRangeAddr = 0x974BEC;
        private const int ms_RadarTraceAddr = 0x7D7D38;

        /// <summary>float&amp; CRadar::cachedCos @ 0x704840.</summary>
        public static float CachedCos
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(cachedCosAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(cachedCosAddr, value);
        }

        /// <summary>float&amp; CRadar::cachedSin @ 0x70483C.</summary>
        public static float CachedSin
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(cachedSinAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(cachedSinAddr, value);
        }

        /// <summary>short CRadar::MapLegendCounter @ 0xA10A40.</summary>
        public static short MapLegendCounter
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(MapLegendCounterAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(MapLegendCounterAddr, value);
        }

        /// <summary>CVector2D&amp; CRadar::vec2DRadarOrigin @ 0x704734.</summary>
        public static CVector2D RadarOrigin
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector2D(vec2DRadarOriginAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector2D(vec2DRadarOriginAddr, value);
        }

        /// <summary>float&amp; CRadar::m_radarRange @ 0x974BEC.</summary>
        public static float RadarRange
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(m_radarRangeAddr);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(m_radarRangeAddr, value);
        }

        /// <summary>Base del array tRadarTrace ms_RadarTrace @ 0x7D7D38.</summary>
        public static int RadarTraceAddress => ms_RadarTraceAddr;

        /// <summary>Base del array short MapLegendList @ 0xA10994.</summary>
        public static int MapLegendListAddress => MapLegendListAddr;

        /// <summary>Devuelve el blip <paramref name="index"/> del array ms_RadarTrace.</summary>
        public static tRadarTrace GetTrace(int index)
            => Memory.ReadStruct<tRadarTrace>(ms_RadarTraceAddr + index * (int)tRadarTrace._Size);

        /// <summary>Escribe el blip <paramref name="index"/> del array ms_RadarTrace.</summary>
        public static void SetTrace(int index, tRadarTrace trace)
            => Memory.WriteStruct(ms_RadarTraceAddr + index * (int)tRadarTrace._Size, trace);

        // ---- Funciones estáticas (cdecl) ----

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _Void();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _Int(int i);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _IntInt(int i, int v);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _IntUInt(int i, uint v);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _IntDisplay(int i, eBlipDisplay display);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _TypeInt(eBlipType type, int handle);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate uint _UIntBool(uint colour, bool bright);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _TypeVecUIntDisplay(eBlipType type, CVector pos, uint colour, eBlipDisplay display);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _TypeIntUIntDisplay(eBlipType type, int handle, uint colour, eBlipDisplay display);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VecUIntFloat(CVector pos, uint colour, float radius);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ShowTrace(float x, float y, uint size, byte red, byte green, byte blue, byte alpha, byte type);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VecRef(ref CVector pos);

        public static void CalculateCachedSinCos() => Memory.CallFunction<_Void>(0x4C3D80)();
        public static void ChangeBlipBrightness(int i, int bright) => Memory.CallFunction<_IntInt>(0x4C38B0)(i, bright);
        public static void ChangeBlipColour(int i, uint colour) => Memory.CallFunction<_IntUInt>(0x4C3930)(i, colour);
        public static void ChangeBlipDisplay(int i, eBlipDisplay display) => Memory.CallFunction<_IntDisplay>(0x4C37E0)(i, display);
        public static void ChangeBlipScale(int i, int scale) => Memory.CallFunction<_IntInt>(0x4C3840)(i, scale);
        public static void ClearBlip(int i) => Memory.CallFunction<_Int>(0x4C3990)(i);
        public static void ClearBlipForEntity(eBlipType type, int handle) => Memory.CallFunction<_TypeInt>(0x4C3A70)(type, handle);
        public static void Draw3dMarkers() => Memory.CallFunction<_Void>(0x4C3F20)();
        public static void DrawBlips() => Memory.CallFunction<_Void>(0x4C4200)();
        public static void DrawMap() => Memory.CallFunction<_Void>(0x4C5C60)();
        public static void DrawRadarMap() => Memory.CallFunction<_Void>(0x4C17C0)();
        public static uint GetRadarTraceColour(uint colour, bool bright) => Memory.CallFunction<_UIntBool>(0x4C3050)(colour, bright);
        public static void Initialise() => Memory.CallFunction<_Void>(0x4C6200)();
        public static void LoadTextures() => Memory.CallFunction<_Void>(0x4C5DC0)();
        public static void RemoveRadarSections() => Memory.CallFunction<_Void>(0x4C2930)();
        public static void SetBlipSprite(int i, int icon) => Memory.CallFunction<_IntInt>(0x4C3780)(i, icon);
        /// <summary>CRadar::SetCoordBlip — 0x4C3C80. OJO: el CVector va <b>por valor</b> (12 bytes), no por referencia (plugin-sdk dice <c>CVector const&amp;</c> pero el binario lo pasa por valor).</summary>
        public static int SetCoordBlip(eBlipType type, CVector pos, uint colour, eBlipDisplay display)
            => Memory.CallFunction<_TypeVecUIntDisplay>(0x4C3C80)(type, pos, colour, display);
        public static void SetEntityBlip(eBlipType type, int handle, uint colour, eBlipDisplay display)
            => Memory.CallFunction<_TypeIntUIntDisplay>(0x4C3B40)(type, handle, colour, display);
        /// <summary>CRadar::SetShortRangeCoordBlip — 0x4C3C00 (CVector por valor).</summary>
        public static int SetShortRangeCoordBlip(eBlipType type, CVector pos, uint colour, eBlipDisplay display)
            => Memory.CallFunction<_TypeVecUIntDisplay>(0x4C3C00)(type, pos, colour, display);
        /// <summary>CRadar::ShowRadarMarker — 0x4C3100 (CVector por valor).</summary>
        public static void ShowRadarMarker(CVector pos, uint colour, float radius)
            => Memory.CallFunction<_VecUIntFloat>(0x4C3100)(pos, colour, radius);
        public static void ShowRadarTraceWithHeight(float x, float y, uint size, byte red, byte green, byte blue, byte alpha, byte type)
            => Memory.CallFunction<_ShowTrace>(0x4C32F0)(x, y, size, red, green, blue, alpha, type);
        public static void Shutdown() => Memory.CallFunction<_Void>(0x4C6030)();
        public static void StreamRadarSections(int x, int y) => Memory.CallFunction<_IntInt>(0x4C2870)(x, y);
        public static void StreamRadarSections(ref CVector pos) => Memory.CallFunction<_VecRef>(0x4C1960)(ref pos);

        // ---- Transformaciones (reimplementadas en C#, sólo usan cachedSin/Cos/range/origin) ----

        /// <summary>CRadar::TransformRealWorldPointToRadarSpace(CVector2D&amp;, CVector2D const&amp;)</summary>
        public static void TransformRealWorldPointToRadarSpace(out CVector2D result, CVector2D point)
        {
            float s = CachedSin;
            float c = CachedCos;
            float x = (point.X - RadarOrigin.X) * (1.0f / RadarRange);
            float y = (point.Y - RadarOrigin.Y) * (1.0f / RadarRange);
            result = new CVector2D(s * y + c * x, c * y - s * x);
        }

        /// <summary>CRadar::TransformRadarPointToRealWorldSpace(CVector2D&amp;, CVector2D const&amp;)</summary>
        public static void TransformRadarPointToRealWorldSpace(out CVector2D result, CVector2D point)
        {
            float s = -CachedSin;
            float c = CachedCos;
            result = new CVector2D(
                (s * point.Y + c * point.X) * RadarRange + RadarOrigin.X,
                (c * point.Y - s * point.X) * RadarRange + RadarOrigin.Y);
        }

        /// <summary>CRadar::LimitRadarPoint(CVector2D&amp;) — reimplementado en C#.</summary>
        public static float LimitRadarPoint(ref CVector2D point)
        {
            float dist = point.Magnitude();
            if (dist > 1.0f)
            {
                point.X *= 1.0f / dist;
                point.Y *= 1.0f / dist;
            }
            return dist;
        }
    }
}
