using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Tipo de cámara de sombra (plugin-sdk VC CCutsceneShadow.h).</summary>
    public enum eShadowCameraType : uint
    {
        RASTER = 0,
        RESAMPLE = 1,
        BLUR = 2,
        GRADIENT = 3
    }

    /// <summary>RwSphere (RenderWare): centro + radio. Size: <b>0x10</b>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RwSphere
    {
        public const int _Size = 0x10;
        public CVector Center; // 0x0
        public float Radius;   // 0xC
    }

    /// <summary>
    /// CCutsceneShadow wrapper (Vice City 1.0 EN). Size: <b>0x58</b>.
    /// Sombra proyectada de un objeto durante un cutscene. Layout y direcciones verificados contra
    /// plugin-sdk (CCutsceneShadow.h/.cpp).
    /// </summary>
    public class CCutsceneShadow
    {
        public const int _Size = 0x58;

        public int BaseAddress;
        public CCutsceneShadow(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CCutsceneShadow(int a) { BaseAddress = a; }

        public CShadowCamera Camera => new CShadowCamera(BaseAddress + 0x0);
        public bool Resample { get => Memory.Read1bBool(BaseAddress + 0x8); set => Memory.Write1bBool(BaseAddress + 0x8, value); }
        public CShadowCamera ResampleCamera => new CShadowCamera(BaseAddress + 0xC);
        public int BlurPasses { get => Memory.ReadInt32(BaseAddress + 0x14); set => Memory.WriteInt32(BaseAddress + 0x14, value); }
        public CShadowCamera BlurCamera => new CShadowCamera(BaseAddress + 0x18);
        public bool Gradient { get => Memory.Read1bBool(BaseAddress + 0x20); set => Memory.Write1bBool(BaseAddress + 0x20, value); }
        public CShadowCamera GradientCamera => new CShadowCamera(BaseAddress + 0x24);
        public IntPtr Atomic { get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x2C); set => Memory.WriteInt32(BaseAddress + 0x2C, value.ToInt32()); }
        public int RwObjectType { get => Memory.ReadInt32(BaseAddress + 0x30); set => Memory.WriteInt32(BaseAddress + 0x30, value); }
        public IntPtr Light { get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x34); set => Memory.WriteInt32(BaseAddress + 0x34, value.ToInt32()); }
        public RwSphere BoundingSphere { get => Memory.ReadStruct<RwSphere>(BaseAddress + 0x38); set => Memory.WriteStruct(BaseAddress + 0x38, value); }
        public RwSphere BaseSphere { get => Memory.ReadStruct<RwSphere>(BaseAddress + 0x48); set => Memory.WriteStruct(BaseAddress + 0x48, value); }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CtorFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _CreateFn(IntPtr _this, IntPtr obj, int rasterSize, [MarshalAs(UnmanagedType.U1)] bool resample, int blurPasses, [MarshalAs(UnmanagedType.U1)] bool gradient);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _RefColorVoidFn(IntPtr _this, ref CRGBA color);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisIntPtrFn(IntPtr _this, int camType);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisPtrFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisBoolFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _SetLightFn(IntPtr _this, float angleY, float angleX, [MarshalAs(UnmanagedType.U1)] bool setLight);

        /// <summary>CCutsceneShadow::CCutsceneShadow — 0x626470 (thiscall).</summary>
        public static void Construct(IntPtr address) => Memory.CallFunction<_CtorFn>(0x626470)(address);
        /// <summary>CCutsceneShadow::Create — 0x625E60.</summary>
        public bool Create(IntPtr obj, int rasterSize, bool resample, int blurPasses, bool gradient)
            => Memory.CallFunction<_CreateFn>(0x625E60)((IntPtr)BaseAddress, obj, rasterSize, resample, blurPasses, gradient);
        /// <summary>CCutsceneShadow::DrawBorderAroundTexture — 0x625B60.</summary>
        public void DrawBorderAroundTexture(ref CRGBA color) => Memory.CallFunction<_RefColorVoidFn>(0x625B60)((IntPtr)BaseAddress, ref color);
        /// <summary>CCutsceneShadow::GetShadowCamera — 0x625D50.</summary>
        public CShadowCamera GetShadowCamera(int camType) => new CShadowCamera(Memory.CallFunction<_ThisIntPtrFn>(0x625D50)((IntPtr)BaseAddress, camType));
        /// <summary>CCutsceneShadow::GetShadowRwTexture — 0x625B80.</summary>
        public IntPtr GetShadowRwTexture() => Memory.CallFunction<_ThisPtrFn>(0x625B80)((IntPtr)BaseAddress);
        /// <summary>CCutsceneShadow::IsInitialized — 0x625D80.</summary>
        public bool IsInitialized() => Memory.CallFunction<_ThisBoolFn>(0x625D80)((IntPtr)BaseAddress);
        /// <summary>CCutsceneShadow::SetLightProperties — 0x625D90.</summary>
        public IntPtr SetLightProperties(float angleY, float angleX, bool setLight) => Memory.CallFunction<_SetLightFn>(0x625D90)((IntPtr)BaseAddress, angleY, angleX, setLight);
        /// <summary>CCutsceneShadow::Update — 0x625BC0.</summary>
        public IntPtr Update() => Memory.CallFunction<_ThisPtrFn>(0x625BC0)((IntPtr)BaseAddress);
        /// <summary>CCutsceneShadow::UpdateForCutscene — 0x625BA0.</summary>
        public IntPtr UpdateForCutscene() => Memory.CallFunction<_ThisPtrFn>(0x625BA0)((IntPtr)BaseAddress);
    }
}
