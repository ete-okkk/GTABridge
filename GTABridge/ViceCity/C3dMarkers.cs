using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Tipos de marcador 3D (plugin-sdk VC, C3dMarkers.h).</summary>
    public enum e3dMarkerType
    {
        MARKERTYPE_0 = 0,
        MARKERTYPE_ARROW = 1,
        MARKERTYPE_2 = 2,
        MARKERTYPE_3 = 3,
        MARKERTYPE_CYLINDER = 4
    }

    /// <summary>
    /// C3dMarkers wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Direcciones/globales verificados contra plugin-sdk (C3dMarkers.h/.cpp) y el binario
    /// (<c>Init</c> 0x570CA0 toca el array @0x814018; <c>Render</c> 0x570BA0 resetea 0x978E10).
    /// </summary>
    public static class C3dMarkers
    {
        /// <summary>C3dMarkers::m_aMarkerArray — C3dMarker[32] @ 0x814018.</summary>
        public const int MarkerArrayAddress = 0x814018;
        /// <summary>C3dMarkers::m_pRpClumpArray — RpClump** @ 0x974C10.</summary>
        public const int RpClumpArrayAddress = 0x974C10;
        /// <summary>C3dMarkers::NumActiveMarkers — int @ 0x978E10.</summary>
        public const int NumActiveMarkersAddress = 0x978E10;
        public const int MaxMarkers = 32;

        public static int NumActiveMarkers
        {
            get => Memory.ReadInt32(NumActiveMarkersAddress);
            set => Memory.WriteInt32(NumActiveMarkersAddress, value);
        }

        /// <summary>Puntero al array de clumps (RpClump** @ 0x974C10).</summary>
        public static IntPtr RpClumpArray => (IntPtr)Memory.ReadInt32(RpClumpArrayAddress);

        /// <summary>Acceso al marcador i del array global.</summary>
        public static C3dMarker GetMarker(int i) => new C3dMarker(MarkerArrayAddress + i * (int)C3dMarker._Size);

        // --- Funciones (cdecl) ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _PlaceMarkerFn(uint id, ushort type, ref CVector pos, float size,
            byte r, byte g, byte b, byte a, ushort pulsePeriod, float pulseFraction, short rotateRate);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PlaceMarkerSetFn(uint id, ushort type, ref CVector pos, float size,
            byte r, byte g, byte b, byte a, ushort pulsePeriod, float pulseFraction, short rotateRate);

        /// <summary>C3dMarkers::Init — 0x570CA0.</summary>
        public static void Init() => Memory.CallFunction<_VoidFn>(0x570CA0)();

        /// <summary>C3dMarkers::Render — 0x570BA0.</summary>
        public static void Render() => Memory.CallFunction<_VoidFn>(0x570BA0)();

        /// <summary>C3dMarkers::PlaceMarkerSet — 0x570270.</summary>
        public static void PlaceMarkerSet(uint id, ushort type, ref CVector pos, float size,
            byte r, byte g, byte b, byte a, ushort pulsePeriod, float pulseFraction, short rotateRate)
            => Memory.CallFunction<_PlaceMarkerSetFn>(0x570270)(id, type, ref pos, size, r, g, b, a, pulsePeriod, pulseFraction, rotateRate);

        /// <summary>C3dMarkers::PlaceMarker — 0x570340 (devuelve el marcador creado).</summary>
        public static C3dMarker PlaceMarker(uint id, ushort type, ref CVector pos, float size,
            byte r, byte g, byte b, byte a, ushort pulsePeriod, float pulseFraction, short rotateRate)
        {
            IntPtr p = Memory.CallFunction<_PlaceMarkerFn>(0x570340)(id, type, ref pos, size, r, g, b, a, pulsePeriod, pulseFraction, rotateRate);
            return p == IntPtr.Zero ? null : new C3dMarker(p);
        }
    }
}
