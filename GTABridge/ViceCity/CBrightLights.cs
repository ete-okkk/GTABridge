using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CBrightLight wrapper (Vice City 1.0 EN). Size: <b>0x38</b>.
    /// Luz "brillante" orientada a cámara. Layout verificado contra plugin-sdk (CBrightLights.h).
    /// </summary>
    public class CBrightLight
    {
        public const int _Size = 0x38;

        public int BaseAddress;
        public CBrightLight(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CBrightLight(int a) { BaseAddress = a; }

        public CVector Position { get => Memory.ReadVector(BaseAddress + 0x0); set => Memory.WriteVector(BaseAddress + 0x0, value); }
        public CVector Right { get => Memory.ReadVector(BaseAddress + 0xC); set => Memory.WriteVector(BaseAddress + 0xC, value); }
        public CVector Up { get => Memory.ReadVector(BaseAddress + 0x18); set => Memory.WriteVector(BaseAddress + 0x18, value); }
        public CVector At { get => Memory.ReadVector(BaseAddress + 0x24); set => Memory.WriteVector(BaseAddress + 0x24, value); }
        public float DistanceToCamera { get => Memory.ReadFloat(BaseAddress + 0x30); set => Memory.WriteFloat(BaseAddress + 0x30, value); }
        public CRGBA Color { get => Memory.ReadStruct<CRGBA>(BaseAddress + 0x34); set => Memory.WriteStruct(BaseAddress + 0x34, value); }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CtorFn(IntPtr _this);

        /// <summary>CBrightLight::CBrightLight — 0x575140 (trivial).</summary>
        public static void Construct(IntPtr address) => Memory.CallFunction<_CtorFn>(0x575140)(address);
    }

    /// <summary>
    /// CBrightLights wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Globales: <c>aBrightLights</c> (CBrightLight[32]) @ <b>0x818848</b>, <c>NumBrightLights</c> @ <b>0x97F2BC</b>
    /// (verificado: <c>Render</c> 0x5719B0 compara <c>[0x97F2BC]</c> con 0).
    /// </summary>
    public static class CBrightLights
    {
        public const int BrightLightsAddress = 0x818848; // CBrightLight[32]
        public const int NumBrightLightsAddress = 0x97F2BC;
        public const uint MaxNumBrightLights = 32;

        public static uint NumBrightLights { get => Memory.ReadUInt32(NumBrightLightsAddress); set => Memory.WriteUInt32(NumBrightLightsAddress, value); }
        public static CBrightLight GetBrightLight(int i) => new CBrightLight(BrightLightsAddress + i * CBrightLight._Size);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _RegisterOneFn(CVector posn, CVector right, CVector up, CVector at, byte red, byte green, byte blue, byte alpha);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        /// <summary>CBrightLights::RegisterOne — 0x571820 (los 4 <c>CVector</c> van por valor según plugin-sdk).</summary>
        public static void RegisterOne(CVector posn, CVector right, CVector up, CVector at, byte red, byte green, byte blue, byte alpha)
            => Memory.CallFunction<_RegisterOneFn>(0x571820)(posn, right, up, at, red, green, blue, alpha);

        /// <summary>CBrightLights::Render — 0x5719B0.</summary>
        public static void Render() => Memory.CallFunction<_VoidFn>(0x5719B0)();
    }
}
