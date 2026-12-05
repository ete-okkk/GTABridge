using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CShadowCamera wrapper (Vice City 1.0 EN). Size: <b>0x8</b>.
    /// Cámara de sombras (RenderWare). Direcciones verificadas contra plugin-sdk (CShadowCamera.h/.cpp).
    /// </summary>
    public class CShadowCamera
    {
        public const int _Size = 0x8;

        public int BaseAddress;
        public CShadowCamera(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CShadowCamera(int a) { BaseAddress = a; }

        /// <summary>m_pCamera (RwCamera*) @0x0.</summary>
        public IntPtr Camera { get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x0); set => Memory.WriteInt32(BaseAddress + 0x0, value.ToInt32()); }
        /// <summary>m_pTexture (RwTexture*) @0x4.</summary>
        public IntPtr Texture { get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x4); set => Memory.WriteInt32(BaseAddress + 0x4, value.ToInt32()); }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisIntPtrFn(IntPtr _this, int rasterSize);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisRefColorPtrFn(IntPtr _this, ref CRGBA color);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisPtrFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisRasterIntFn(IntPtr _this, IntPtr raster, int numPasses);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisRasterFn(IntPtr _this, IntPtr raster);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisAtomicFn(IntPtr _this, IntPtr atomic);

        /// <summary>CShadowCamera::Create — 0x626E70.</summary>
        public IntPtr Create(int rasterSize) => Memory.CallFunction<_ThisIntPtrFn>(0x626E70)((IntPtr)BaseAddress, rasterSize);
        /// <summary>CShadowCamera::Destroy — 0x626DE0.</summary>
        public void Destroy() => Memory.CallFunction<_ThisVoidFn>(0x626DE0)((IntPtr)BaseAddress);
        /// <summary>CShadowCamera::DrawOutlineBorder — 0x6264D0.</summary>
        public IntPtr DrawOutlineBorder(ref CRGBA color) => Memory.CallFunction<_ThisRefColorPtrFn>(0x6264D0)((IntPtr)BaseAddress, ref color);
        /// <summary>CShadowCamera::InvertRaster — 0x626BD0.</summary>
        public void InvertRaster() => Memory.CallFunction<_ThisVoidFn>(0x626BD0)((IntPtr)BaseAddress);
        /// <summary>CShadowCamera::MakeGradientRaster — 0x6269F0.</summary>
        public IntPtr MakeGradientRaster() => Memory.CallFunction<_ThisPtrFn>(0x6269F0)((IntPtr)BaseAddress);
        /// <summary>CShadowCamera::RasterBlur — 0x626780.</summary>
        public IntPtr RasterBlur(IntPtr raster, int numPasses) => Memory.CallFunction<_ThisRasterIntFn>(0x626780)((IntPtr)BaseAddress, raster, numPasses);
        /// <summary>CShadowCamera::RasterGradient — 0x6266A0.</summary>
        public IntPtr RasterGradient(IntPtr raster) => Memory.CallFunction<_ThisRasterFn>(0x6266A0)((IntPtr)BaseAddress, raster);
        /// <summary>CShadowCamera::RasterResample — 0x626900.</summary>
        public IntPtr RasterResample(IntPtr raster) => Memory.CallFunction<_ThisRasterFn>(0x626900)((IntPtr)BaseAddress, raster);
        /// <summary>CShadowCamera::Update — 0x626D00.</summary>
        public IntPtr Update(IntPtr atomic) => Memory.CallFunction<_ThisAtomicFn>(0x626D00)((IntPtr)BaseAddress, atomic);

        // ---- Free function ----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _AtomicDataFn(IntPtr atomic, IntPtr data);

        /// <summary>ShadowRenderCallBack — 0x626DA0.</summary>
        public static IntPtr ShadowRenderCallBack(IntPtr atomic, IntPtr data) => Memory.CallFunction<_AtomicDataFn>(0x626DA0)(atomic, data);
    }
}
