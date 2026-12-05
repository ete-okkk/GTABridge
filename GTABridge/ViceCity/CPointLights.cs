using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPointLights wrapper (Vice City 1.0 EN). Todo estático (cdecl) + globales.
    /// Direcciones verificadas contra plugin-sdk (CPointLights.h/.cpp).
    /// </summary>
    public static class CPointLights
    {
        public const int MaxLights = 32;

        // --- Globales ---
        public const int CachedMapReadsAddress = 0x78CD80;     // CVector[32]
        public const int LightsAddress = 0x7E4FE0;             // CPointLight[32]
        public const int CachedMapReadResultsAddress = 0x945850; // float[32]
        public const int NumLightsAddress = 0x9751B0;          // uint
        public const int NextCachedValueAddress = 0x9B5F20;    // uint

        private const int VectorSize = 0xC;

        public static CVector GetCachedMapRead(int i) => Memory.ReadVector(CachedMapReadsAddress + i * VectorSize);
        public static void SetCachedMapRead(int i, CVector v) => Memory.WriteVector(CachedMapReadsAddress + i * VectorSize, v);

        public static CPointLight GetLight(int i) => Memory.ReadStruct<CPointLight>(LightsAddress + i * (int)CPointLight._Size);

        public static float GetCachedMapReadResult(int i) => Memory.ReadFloat(CachedMapReadResultsAddress + i * 4);
        public static void SetCachedMapReadResult(int i, float v) => Memory.WriteFloat(CachedMapReadResultsAddress + i * 4, v);

        public static uint NumLights
        {
            get => Memory.ReadUInt32(NumLightsAddress);
            set => Memory.WriteUInt32(NumLightsAddress, value);
        }

        public static uint NextCachedValue
        {
            get => Memory.ReadUInt32(NextCachedValueAddress);
            set => Memory.WriteUInt32(NextCachedValueAddress, value);
        }

        // --- Funciones (cdecl) ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _AddLightFn(byte lightType, CVector point, CVector direction, float range,
            float red, float green, float blue, byte fogType, [MarshalAs(UnmanagedType.U1)] bool generateExtraShadows);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float _GenerateLightsFn(ref CVector point);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _NoArgVoidFn();

        /// <summary>CPointLights::AddLight — 0x567700.</summary>
        public static void AddLight(byte lightType, CVector point, CVector direction, float range,
            float red, float green, float blue, byte fogType, bool generateExtraShadows)
            => Memory.CallFunction<_AddLightFn>(0x567700)(lightType, point, direction, range, red, green, blue, fogType, generateExtraShadows);

        /// <summary>CPointLights::GenerateLightsAffectingObject — 0x567440.</summary>
        public static float GenerateLightsAffectingObject(ref CVector point)
            => Memory.CallFunction<_GenerateLightsFn>(0x567440)(ref point);

        /// <summary>CPointLights::Init — 0x5678D0.</summary>
        public static void Init() => Memory.CallFunction<_NoArgVoidFn>(0x5678D0)();

        /// <summary>CPointLights::RenderFogEffect — 0x566640.</summary>
        public static void RenderFogEffect() => Memory.CallFunction<_NoArgVoidFn>(0x566640)();
    }
}
