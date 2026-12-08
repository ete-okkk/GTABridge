using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CRegisteredMotionBlurStreak wrapper (Vice City 1.0 EN). Size: <b>0x54</b>.
    /// Layout verified against plugin-sdk (CRegisteredMotionBlurStreak.h) and the binary
    /// (<c>Render</c> 0x572660 checks <c>m_bExists</c>@0x50).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CRegisteredMotionBlurStreak
    {
        public const uint _Size = 0x54;

        public int Id;                  // 0x0
        public CRGBA Color;             // 0x4
        public CVector LeftPoint0;      // 0x8
        public CVector LeftPoint1;      // 0x14
        public CVector LeftPoint2;      // 0x20
        public CVector RightPoint0;     // 0x2C
        public CVector RightPoint1;     // 0x38
        public CVector RightPoint2;     // 0x44
        public bool Exists;             // 0x50
        public byte Field51;            // 0x51
        public byte Field52;            // 0x52
        public byte Field53;            // 0x53

        /// <summary>CRegisteredMotionBlurStreak::Render — 0x572660 (thiscall).</summary>
        public static void RenderAt(int baseAddress)
            => Memory.CallFunction<_RenderFn>(0x572660)((IntPtr)baseAddress);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _RenderFn(IntPtr _this);
    }

    /// <summary>
    /// CMotionBlurStreaks wrapper (Vice City 1.0 EN). Everything is static (cdecl).
    /// Global <c>aStreaks</c> @ <b>0x94D798</b> (4 entries). Addresses from plugin-sdk (CMotionBlurStreaks.cpp).
    /// </summary>
    public static class CMotionBlurStreaks
    {
        public const int StreaksAddress = 0x94D798;
        public const int MaxStreaks = 4;

        public static CRegisteredMotionBlurStreak GetStreak(int i)
            => Memory.ReadStruct<CRegisteredMotionBlurStreak>(StreaksAddress + i * (int)CRegisteredMotionBlurStreak._Size);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _RegisterStreakFn(uint id, byte red, byte green, byte blue, CVector leftPoint, CVector rightPoint);

        /// <summary>CMotionBlurStreaks::RegisterStreak — 0x572800 (<c>CVector</c> by value).</summary>
        public static void RegisterStreak(uint id, byte red, byte green, byte blue, CVector leftPoint, CVector rightPoint)
            => Memory.CallFunction<_RegisterStreakFn>(0x572800)(id, red, green, blue, leftPoint, rightPoint);

        /// <summary>CMotionBlurStreaks::Render — 0x572920.</summary>
        public static void Render() => Memory.CallFunction<_VoidFn>(0x572920)();
    }
}
