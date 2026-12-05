using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CCoronas wrapper (Vice City 1.0 EN). Todo estático (cdecl) + globales.
    /// Direcciones verificadas contra plugin-sdk (CCoronas.h/.cpp).
    /// </summary>
    public static class CCoronas
    {
        // --- Globales ---
        public const int SunBlockedByCloudsAddress = 0xA10B25;      // bool
        public const int ChangeBrightnessImmediatelyAddress = 0x975380; // int
        public const int CoronasAddress = 0x815128;                 // CRegisteredCorona* (array)
        public const int LastCamLookAddress = 0x709230;             // int
        public const int LightsMultAddress = 0x69567C;              // float (default 1.0f)
        public const int CoronaTextureAddress = 0x695538;           // RwTexture**

        public static bool SunBlockedByClouds
        {
            get => Memory.Read1bBool(SunBlockedByCloudsAddress);
            set => Memory.Write1bBool(SunBlockedByCloudsAddress, value);
        }

        public static int ChangeBrightnessImmediately
        {
            get => Memory.ReadInt32(ChangeBrightnessImmediatelyAddress);
            set => Memory.WriteInt32(ChangeBrightnessImmediatelyAddress, value);
        }

        /// <summary>Puntero base al array de coronas registradas (CRegisteredCorona[] @ 0x815128).</summary>
        public static IntPtr Coronas => (IntPtr)Memory.ReadInt32(CoronasAddress);

        public static int LastCamLook
        {
            get => Memory.ReadInt32(LastCamLookAddress);
            set => Memory.WriteInt32(LastCamLookAddress, value);
        }

        public static float LightsMult
        {
            get => Memory.ReadFloat(LightsMultAddress);
            set => Memory.WriteFloat(LightsMultAddress, value);
        }

        /// <summary>Puntero a la tabla de texturas de coronas (RwTexture** @ 0x695538).</summary>
        public static IntPtr CoronaTexture => (IntPtr)Memory.ReadInt32(CoronaTextureAddress);

        // --- Funciones (cdecl) ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _NoArgVoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _UpdateCoronaCoorsFn(uint id, ref CVector posn, float farClip, float angle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _RegisterCoronaTexFn(uint coronaId, byte red, byte green, byte blue, byte alpha,
            ref CVector pos, float radius, float farClip, IntPtr texture, byte flare, byte reflection,
            byte arg11, byte arg12, float normalAngle, [MarshalAs(UnmanagedType.U1)] bool arg14, float arg15);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _RegisterCoronaTypeFn(uint coronaId, byte red, byte green, byte blue, byte alpha,
            ref CVector pos, float radius, float farClip, byte arg8, byte flare, byte reflection,
            byte arg11, byte arg12, float normalAngle, [MarshalAs(UnmanagedType.U1)] bool arg14, float arg15);

        public static void DoSunAndMoon() => Memory.CallFunction<_NoArgVoidFn>(0x542210)();

        /// <summary>CCoronas::UpdateCoronaCoors — 0x5423E0.</summary>
        public static void UpdateCoronaCoors(uint id, ref CVector posn, float farClip, float angle)
            => Memory.CallFunction<_UpdateCoronaCoorsFn>(0x5423E0)(id, ref posn, farClip, angle);

        /// <summary>CCoronas::RegisterCorona (por textura) — 0x542490.</summary>
        public static void RegisterCorona(uint coronaId, byte red, byte green, byte blue, byte alpha, ref CVector pos,
            float radius, float farClip, IntPtr texture, byte flare, byte reflection, byte arg11, byte arg12,
            float normalAngle, bool arg14, float arg15)
            => Memory.CallFunction<_RegisterCoronaTexFn>(0x542490)(coronaId, red, green, blue, alpha, ref pos,
                radius, farClip, texture, flare, reflection, arg11, arg12, normalAngle, arg14, arg15);

        /// <summary>CCoronas::RegisterCorona (por tipo) — 0x5427A0.</summary>
        public static void RegisterCorona(uint coronaId, byte red, byte green, byte blue, byte alpha, ref CVector pos,
            float radius, float farClip, byte arg8, byte flare, byte reflection, byte arg11, byte arg12,
            float normalAngle, bool arg14, float arg15)
            => Memory.CallFunction<_RegisterCoronaTypeFn>(0x5427A0)(coronaId, red, green, blue, alpha, ref pos,
                radius, farClip, arg8, flare, reflection, arg11, arg12, normalAngle, arg14, arg15);

        public static void Shutdown() => Memory.CallFunction<_NoArgVoidFn>(0x542800)();
        public static void Init() => Memory.CallFunction<_NoArgVoidFn>(0x542830)();
        public static void RenderSunReflection() => Memory.CallFunction<_NoArgVoidFn>(0x542970)();
        public static void RenderReflections() => Memory.CallFunction<_NoArgVoidFn>(0x542FF0)();
        public static void Render() => Memory.CallFunction<_NoArgVoidFn>(0x543500)();
        public static void Update() => Memory.CallFunction<_NoArgVoidFn>(0x544130)();
    }
}
