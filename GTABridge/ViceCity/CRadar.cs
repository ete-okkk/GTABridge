using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Blip colours (plugin-sdk CRadar.h).</summary>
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

    /// <summary>Blip display mode (plugin-sdk CRadar.h).</summary>
    public enum eBlipDisplay : ushort
    {
        BLIP_DISPLAY_NEITHER = 0,
        BLIP_DISPLAY_MARKER_ONLY = 1,
        BLIP_DISPLAY_BLIP_ONLY = 2,
        BLIP_DISPLAY_BOTH = 3
    }

    /// <summary>Blip type (plugin-sdk CRadar.h).</summary>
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

    /// <summary>tRadarTrace wrapper (Vice City 1.0 EN). Size: 0x38. Offsets verified against plugin-sdk (CRadar.h).</summary>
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

    /// <summary>CRadar wrapper (Vice City 1.0 EN). Static data and functions only (cdecl). Addresses verified against plugin-sdk (CRadar.cpp).</summary>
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

        /// <summary>Base of the tRadarTrace array ms_RadarTrace @ 0x7D7D38.</summary>
        public static int RadarTraceAddress => ms_RadarTraceAddr;

        /// <summary>Base of the short MapLegendList array @ 0xA10994.</summary>
        public static int MapLegendListAddress => MapLegendListAddr;

        /// <summary>Returns the blip <paramref name="index"/> from the ms_RadarTrace array.</summary>
        public static tRadarTrace GetTrace(int index)
            => Memory.ReadStruct<tRadarTrace>(ms_RadarTraceAddr + index * (int)tRadarTrace._Size);

        /// <summary>Writes the blip <paramref name="index"/> of the ms_RadarTrace array.</summary>
        public static void SetTrace(int index, tRadarTrace trace)
            => Memory.WriteStruct(ms_RadarTraceAddr + index * (int)tRadarTrace._Size, trace);

        // ---- Static functions (cdecl) ----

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
        /// <summary>CRadar::SetCoordBlip — 0x4C3C80. WARNING: the CVector is passed <b>by value</b> (12 bytes), not by reference (plugin-sdk says <c>CVector const&amp;</c> but the binary passes it by value).</summary>
        public static int SetCoordBlip(eBlipType type, CVector pos, uint colour, eBlipDisplay display)
            => Memory.CallFunction<_TypeVecUIntDisplay>(0x4C3C80)(type, pos, colour, display);
        public static void SetEntityBlip(eBlipType type, int handle, uint colour, eBlipDisplay display)
            => Memory.CallFunction<_TypeIntUIntDisplay>(0x4C3B40)(type, handle, colour, display);
        /// <summary>CRadar::SetShortRangeCoordBlip — 0x4C3C00 (CVector by value).</summary>
        public static int SetShortRangeCoordBlip(eBlipType type, CVector pos, uint colour, eBlipDisplay display)
            => Memory.CallFunction<_TypeVecUIntDisplay>(0x4C3C00)(type, pos, colour, display);
        /// <summary>CRadar::ShowRadarMarker — 0x4C3100 (CVector by value).</summary>
        public static void ShowRadarMarker(CVector pos, uint colour, float radius)
            => Memory.CallFunction<_VecUIntFloat>(0x4C3100)(pos, colour, radius);
        public static void ShowRadarTraceWithHeight(float x, float y, uint size, byte red, byte green, byte blue, byte alpha, byte type)
            => Memory.CallFunction<_ShowTrace>(0x4C32F0)(x, y, size, red, green, blue, alpha, type);
        public static void Shutdown() => Memory.CallFunction<_Void>(0x4C6030)();
        public static void StreamRadarSections(int x, int y) => Memory.CallFunction<_IntInt>(0x4C2870)(x, y);
        public static void StreamRadarSections(ref CVector pos) => Memory.CallFunction<_VecRef>(0x4C1960)(ref pos);

        // ---- Transformations (reimplemented in C#, using only cachedSin/Cos/range/origin) ----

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

        /// <summary>CRadar::LimitRadarPoint(CVector2D&amp;) — reimplemented in C#.</summary>
        public static float LimitRadarPoint(ref CVector2D point)
        {
            float dist = point.Magnitude();
            // With the big map open the point is not clamped (plugin-sdk CRadar.cpp).
            if (CMenuManager.FrontEndMenuManager.DrawRadarOrMap)
                return dist;
            if (dist > 1.0f)
            {
                point.X *= 1.0f / dist;
                point.Y *= 1.0f / dist;
            }
            return dist;
        }

        // ---- Layout constants (0x68FD0C..0x68FD34) and screen transforms ----

        /// <summary>
        /// Layout constant K of the radar/map (0x68FD0C + index*4). Indices used by
        /// <see cref="TransformRadarPointToScreenSpace"/>: 0..10.
        /// </summary>
        public static float LayoutConstant(int index) => Memory.ReadFloat(0x68FD0C + index * 4);

        /// <summary>
        /// CRadar::TransformRadarPointToScreenSpace(CVector2D&amp; out, CVector2D const&amp; in).
        /// Chooses the branch according to the current game state (<c>m_bDrawRadarOrMap</c>). To force
        /// a branch use <see cref="TransformRadarPointToScreenSpaceMap"/> or
        /// <see cref="TransformRadarPointToScreenSpaceRadar"/>.
        /// </summary>
        public static void TransformRadarPointToScreenSpace(out CVector2D result, CVector2D point)
        {
            if (CMenuManager.FrontEndMenuManager.DrawRadarOrMap)
                TransformRadarPointToScreenSpaceMap(out result, point);
            else
                TransformRadarPointToScreenSpaceRadar(out result, point);
        }

        /// <summary>
        /// <b>MAP</b> branch of the front-end (north-up). It does not depend on <c>m_bDrawRadarOrMap</c> (which
        /// is only 1 DURING <c>CMenuManager::PrintMap</c>), so it is the one to use when
        /// drawing on the map from a hook/event after PrintMap.
        ///
        /// <para><b>WARNING (measured in game, 27 zoom levels):</b> X uses the SAME scale
        /// factor as Y, <c>screenHeight * K5</c> (= height/448), and <b>not</b>
        /// <c>screenWidth * K2</c> (= width/640) as plugin-sdk says. At 1366x715 the ratio between
        /// both was exactly (715/448)/(1366/640) = 0.74775: with the SDK formula X came out
        /// ~34% wider and offset. The SDK's Y is correct.</para>
        /// </summary>
        public static void TransformRadarPointToScreenSpaceMap(out CVector2D result, CVector2D point)
        {
            CMenuManager menu = CMenuManager.FrontEndMenuManager;
            float zoom = menu.MapZoom, baseX = menu.MapBaseX, baseY = menu.MapBaseY;
            float scale = CScreen.Height * LayoutConstant(5); // K5 = 1/448 (uniform in X and Y)
            result = new CVector2D(
                (LayoutConstant(0) * zoom * point.X + LayoutConstant(1) * zoom + baseX) * scale,
                (baseY - LayoutConstant(4) * zoom - LayoutConstant(3) * zoom * point.Y) * scale);
        }

        /// <summary>
        /// <b>RADAR</b> in-game branch. The radar disc is a CIRCLE, so the vertical scale
        /// (<c>R</c>) applies to BOTH axes (rx == ry); with the plugin-sdk X the square
        /// got distorted and drifted when the camera rotated.
        /// </summary>
        public static void TransformRadarPointToScreenSpaceRadar(out CVector2D result, CVector2D point)
        {
            float sh = CScreen.Height;
            float r = LayoutConstant(9) * (sh * LayoutConstant(5)) * LayoutConstant(7);
            result = new CVector2D(
                point.X * r + r + LayoutConstant(8),
                r + sh - LayoutConstant(10) * (sh * LayoutConstant(5)) - point.Y * r);
        }

        /// <summary>
        /// World point → screen, using the current game state (menu map or in-game radar).
        /// Combines <see cref="TransformRealWorldPointToRadarSpace"/> with
        /// <see cref="TransformRadarPointToScreenSpace"/>.
        /// </summary>
        public static void TransformRealWorldPointToScreenSpace(out CVector2D result, CVector2D point)
        {
            CVector2D radar;
            TransformRealWorldPointToRadarSpace(out radar, point);
            TransformRadarPointToScreenSpace(out result, radar);
        }

        /// <summary>
        /// CRadar::ClipRadarPoly — 0x4C2280. Clips a polygon (<c>CVector2D*</c>) to the radar
        /// circle. <paramref name="outPoints"/>/<paramref name="inPoints"/> are pointers to arrays of
        /// CVector2D (8 bytes each); returns the number of vertices in the result.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _ClipRadarPolyFn(IntPtr outPoints, IntPtr inPoints);
        public static int ClipRadarPoly(IntPtr outPoints, IntPtr inPoints)
            => Memory.CallFunction<_ClipRadarPolyFn>(0x4C2280)(outPoints, inPoints);

        // --- Draw, unique blip, marker and save/load helpers (VC 1.0 EN) ---
        private const int MaxRadarTraces = 0x4B;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _DrawBlipsIntFn(int i);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _DrawLegendFn(int x, int y, int sprite);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _DrawSectionFn(int x, int y);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _DrawSpriteFn(ushort sprite, float x, float y, byte alpha);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _DrawRotatingSpriteFn(IntPtr sprite, float x, float y, float angle, byte alpha);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _DrawYouAreHereFn(float x, float y);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _RadarBufferFn(IntPtr buf, uint size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _RadarSaveFn(IntPtr buf, ref uint size);

        private static bool GameReady
        {
            get { return Memory.IsViceCityImage(); }
        }

        /// <summary>CRadar::DrawCoordBlip(int) - 0x4C5680.</summary>
        public static void DrawCoordBlip(int i)
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_DrawBlipsIntFn>(0x4C5680)(i);
        }

        /// <summary>CRadar::DrawEntityBlip(int) - 0x4C5170.</summary>
        public static void DrawEntityBlip(int i)
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_DrawBlipsIntFn>(0x4C5170)(i);
        }

        /// <summary>CRadar::DrawLegend(int x, int y, int sprite) - 0x4C4A10.</summary>
        public static void DrawLegend(int x, int y, int sprite)
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_DrawLegendFn>(0x4C4A10)(x, y, sprite);
        }

        /// <summary>CRadar::DrawRadarMask() - 0x4C1A20.</summary>
        public static void DrawRadarMask()
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_Void>(0x4C1A20)();
        }

        /// <summary>CRadar::DrawRadarSection(int x, int y) - 0x4C1D60.</summary>
        public static void DrawRadarSection(int x, int y)
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_DrawSectionFn>(0x4C1D60)(x, y);
        }

        /// <summary>CRadar::DrawRadarSprite(ushort sprite, float x, float y, uchar alpha) - 0x4C2D00.</summary>
        public static void DrawRadarSprite(ushort sprite, float x, float y, byte alpha)
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_DrawSpriteFn>(0x4C2D00)(sprite, x, y, alpha);
        }

        /// <summary>CRadar::DrawRotatingRadarSprite(CSprite2d*, float x, float y, float angle, uchar alpha) - 0x4C2E70.</summary>
        public static void DrawRotatingRadarSprite(CSprite2d sprite, float x, float y, float angle, byte alpha)
        {
            if (sprite == null)
                return;
            DrawRotatingRadarSprite((IntPtr)sprite.BaseAddress, x, y, angle, alpha);
        }

        /// <summary>CRadar::DrawRotatingRadarSprite(CSprite2d*, ...) with a raw sprite pointer.</summary>
        public static void DrawRotatingRadarSprite(IntPtr sprite, float x, float y, float angle, byte alpha)
        {
            if (sprite == IntPtr.Zero || !GameReady)
                return;
            Memory.CallFunction<_DrawRotatingSpriteFn>(0x4C2E70)(sprite, x, y, angle, alpha);
        }

        /// <summary>CRadar::DrawYouAreHereSprite(float x, float y) - 0x4C2980.</summary>
        public static void DrawYouAreHereSprite(float x, float y)
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_DrawYouAreHereFn>(0x4C2980)(x, y);
        }

        /// <summary>CRadar::InitFrontEndMap() - 0x4C5B30.</summary>
        public static void InitFrontEndMap()
        {
            if (!GameReady)
                return;
            Memory.CallFunction<_Void>(0x4C5B30)();
        }

        /// <summary>
        /// CRadar::GetActualBlipArrayIndex(int blipHandle) - 0x4C5D70. A handle carries the
        /// slot in the low 16 bits and its unique counter in the high 16 bits; returns the
        /// slot index (0..74) when both match, or -1. Reimplemented in managed code with
        /// bounds checking because the native routine does not validate the slot.
        /// </summary>
        public static int GetActualBlipArrayIndex(int blipHandle)
        {
            if (blipHandle == -1 || !GameReady)
                return -1;
            int slot = blipHandle & 0xFFFF;
            int counter = (blipHandle >> 16) & 0xFFFF;
            if (slot < 0 || slot >= MaxRadarTraces)
                return -1;
            int address = ms_RadarTraceAddr + slot * (int)tRadarTrace._Size + 0x24;
            if (!Memory.IsReadable(address, 2))
                return -1;
            return Memory.ReadUInt16(address) == counter ? slot : -1;
        }

        /// <summary>
        /// CRadar::GetNewUniqueBlipIndex(int blipArrId) - the allocation logic inlined in
        /// SetCoordBlip/SetEntityBlip: increments the trace slot's 16-bit counter (wrapping
        /// 0xFFFE back to 1) and returns <c>(counter &lt;&lt; 16) | slot</c>, or -1 when the
        /// slot is invalid or the radar array is not available.
        /// </summary>
        public static int GetNewUniqueBlipIndex(int blipArrId)
        {
            if (blipArrId < 0 || blipArrId >= MaxRadarTraces ||
                !Memory.IsReadable(ms_RadarTraceAddr, MaxRadarTraces * (int)tRadarTrace._Size))
                return -1;
            int address = ms_RadarTraceAddr + blipArrId * (int)tRadarTrace._Size + 0x24;
            ushort counter = Memory.ReadUInt16(address);
            if (counter >= 0xFFFE)
                counter = 1;
            else
                counter++;
            Memory.WriteUInt16(address, counter);
            return (counter << 16) | blipArrId;
        }

        /// <summary>
        /// CRadar::SetRadarMarkerState(int i, uchar flag): sets or clears <c>bHasBlip</c>
        /// (CEntity flags byte at 0x4E, bit 0x20) on the entity referenced by trace
        /// <paramref name="i"/>. The engine stopped calling this helper, so the managed
        /// implementation reproduces the III/VC semantics with bounds and pointer checks.
        /// </summary>
        public static void SetRadarMarkerState(int i, byte flag)
        {
            if (i < 0 || i >= MaxRadarTraces || !GameReady)
                return;
            int address = ms_RadarTraceAddr + i * (int)tRadarTrace._Size;
            if (!Memory.IsReadable(address, (int)tRadarTrace._Size))
                return;
            tRadarTrace trace = Memory.ReadStruct<tRadarTrace>(address);
            if (trace.m_bInUse == 0 || trace.m_nEntityHandle == 0)
                return;

            IntPtr entity = IntPtr.Zero;
            switch ((eBlipType)trace.m_nBlipType)
            {
                case eBlipType.BLIP_CAR:
                    CVehicle vehicle = CPools.GetVehicle(trace.m_nEntityHandle);
                    if (vehicle != null)
                        entity = (IntPtr)vehicle.BaseAddress;
                    break;
                case eBlipType.BLIP_CHAR:
                    CPed ped = CPools.GetPed(trace.m_nEntityHandle);
                    if (ped != null)
                        entity = (IntPtr)ped.BaseAddress;
                    break;
                case eBlipType.BLIP_OBJECT:
                    CObject mapObject = CPools.GetObject(trace.m_nEntityHandle);
                    if (mapObject != null)
                        entity = (IntPtr)mapObject.BaseAddress;
                    break;
            }
            if (entity == IntPtr.Zero)
                return;
            int flagsAddress = entity.ToInt32() + 0x4E;
            if (!Memory.IsReadable(flagsAddress, 1))
                return;
            byte bits = Memory.ReadByte(flagsAddress);
            bits = flag != 0 ? (byte)(bits | 0x20) : (byte)(bits & ~0x20);
            Memory.WriteByte(flagsAddress, bits);
        }

        /// <summary>
        /// CRadar::TransformRealWorldToTexCoordSpace(CVector2D&amp; out, CVector2D const&amp; in, int x, int y).
        /// VC uses 500-unit tiles and an 8x8 grid spanning -2000..+2000 (constants at
        /// 0x68fd00/0x68fd44 and the arithmetic in DrawRadarMap/DrawRadarSection).
        /// </summary>
        public static void TransformRealWorldToTexCoordSpace(out CVector2D result, CVector2D point, int x, int y)
        {
            const float tile = 500f;
            const float worldMin = 2000f;
            const int heightTiles = 8;
            result = new CVector2D(
                (point.X - ((tile * x) - worldMin)) / tile,
                -(point.Y - ((tile * (heightTiles - y)) - worldMin)) / tile);
        }

        /// <summary>CRadar::LoadAllRadarBlips(unsigned char* buf, unsigned int size) - 0x4C15D0.</summary>
        public static void LoadAllRadarBlips(IntPtr buf, uint size)
        {
            if (buf == IntPtr.Zero || size == 0 || size > 0x1000000 || !GameReady ||
                !Memory.IsReadable(buf, (int)size))
                return;
            Memory.CallFunction<_RadarBufferFn>(0x4C15D0)(buf, size);
        }

        /// <summary>CRadar::SaveAllRadarBlips(unsigned char* buf, unsigned int* size) - 0x4C16B0.</summary>
        public static void SaveAllRadarBlips(IntPtr buf, ref uint size)
        {
            if (buf == IntPtr.Zero || !GameReady || !Memory.IsReadable(buf, 4))
                return;
            Memory.CallFunction<_RadarSaveFn>(0x4C16B0)(buf, ref size);
        }
    }
}
