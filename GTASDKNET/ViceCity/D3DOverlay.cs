using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace GTASDK.ViceCity
{
    /// <summary>Handler of a per-device Direct3D event. The argument is the <c>IDirect3DDevice8*</c>.</summary>
    public delegate void D3DDeviceEventHandler(IntPtr device);

    /// <summary>
    /// Direct3D 8 overlay for Vice City 1.0 EN.
    ///
    /// Vice City renders through <b>Direct3D 8</b> (<c>gta-vc.exe</c> imports <c>Direct3DCreate8</c>
    /// from <c>d3d8.dll</c>), so the "D3D9 overlay" of the plan is really a D3D8 overlay.
    /// RenderWare keeps the live <c>IDirect3DDevice8*</c> in the global at
    /// <b>0x7897A8</b> (it releases it through its vtable when the renderer shuts down, and every
    /// RenderWare D3D8 call issues from that pointer), and the vtable follows the standard
    /// <c>d3d8.h</c> layout.
    ///
    /// The overlay detours three device methods; all use the COM <c>__stdcall</c> ABI, so
    /// <c>this</c> is the first stack argument:
    /// <list type="bullet">
    /// <item><b>EndScene</b> (slot 35) → <see cref="EndScene"/>: raised <b>before</b> the original,
    /// i.e. while the scene is still open, so a subscriber can draw on top of everything.</item>
    /// <item><b>Present</b> (slot 15) → <see cref="Present"/>: raised <b>before</b> the original.</item>
    /// <item><b>Reset</b> (slot 14) → <see cref="PreReset"/> / <see cref="PostReset"/>: the video mode
    /// changed; release/resources before the original and recreate them after it.</item>
    /// </list>
    ///
    /// The hooks are only installed when the vtable entries really point into <c>d3d8.dll</c>, so a
    /// wrong device pointer (or a foreign build) can never make the SDK detour random code.
    /// </summary>
    public static class D3D8Overlay
    {
        #region IDirect3DDevice8 vtable slots (d3d8.h)
        public const int VtblReset = 14;
        public const int VtblPresent = 15;
        public const int VtblBeginScene = 34;
        public const int VtblEndScene = 35;
        public const int VtblClear = 36;
        public const int VtblSetRenderState = 50;
        public const int VtblSetTexture = 61;
        public const int VtblSetTextureStageState = 63;
        public const int VtblDrawPrimitive = 70;
        public const int VtblDrawPrimitiveUP = 72;
        public const int VtblSetVertexShader = 76;
        #endregion

        /// <summary>Global that holds the game's <c>IDirect3DDevice8*</c> (ds:[0x7897A8]).</summary>
        public const int DeviceGlobal = 0x7897A8;
        #region Native signatures (COM __stdcall: 'this' is the first stack argument)
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int EndSceneFn(IntPtr device);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int PresentFn(IntPtr device, IntPtr srcRect, IntPtr dstRect, IntPtr hDestWindowOverride, IntPtr dirtyRegion);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ResetFn(IntPtr device, IntPtr presentationParameters);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetRenderStateFn(IntPtr device, int state, int value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetTextureFn(IntPtr device, int stage, IntPtr texture);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetTextureStageStateFn(IntPtr device, int stage, int type, int value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetVertexShaderFn(IntPtr device, int fvf);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int DrawPrimitiveUpFn(IntPtr device, int primitiveType, uint primitiveCount, IntPtr vertexData, uint stride);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ClearFn(IntPtr device, uint rectCount, IntPtr rects, uint flags, uint color, float z, uint stencil);
        #endregion

        #region Events
        /// <summary>Raised before <c>IDirect3DDevice8::EndScene</c> (the scene is still open: draw here).</summary>
        public static event D3DDeviceEventHandler EndScene;
        /// <summary>Raised before <c>IDirect3DDevice8::Present</c>.</summary>
        public static event D3DDeviceEventHandler Present;
        /// <summary>Raised before <c>IDirect3DDevice8::Reset</c> (release device resources here).</summary>
        public static event D3DDeviceEventHandler PreReset;
        /// <summary>Raised after <c>IDirect3DDevice8::Reset</c> (recreate device resources here).</summary>
        public static event D3DDeviceEventHandler PostReset;
        #endregion

        #region State
        private static readonly object Gate = new object();
        private static readonly List<Memory.HookHandle> Hooks = new List<Memory.HookHandle>();

        private static bool _installed;
        private static IntPtr _device;
        private static bool _invalidReported;

        private static EndSceneFn _origEndScene;
        private static PresentFn _origPresent;
        private static ResetFn _origReset;

        // Cached vtable methods used by the drawing helpers (bound once when the overlay installs).
        private static SetRenderStateFn _setRenderState;
        private static SetTextureFn _setTexture;
        private static SetTextureStageStateFn _setTextureStageState;
        private static SetVertexShaderFn _setVertexShader;
        private static DrawPrimitiveUpFn _drawPrimitiveUp;
        private static ClearFn _clear;

        [DllImport("kernel32", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetModuleHandleA(string name);
        #endregion

        /// <summary>The game's <c>IDirect3DDevice8*</c>, or <see cref="IntPtr.Zero"/> before the overlay installs.</summary>
        public static IntPtr Device { get { lock (Gate) return _device; } }

        /// <summary>True once the device was found and the vtable hooks are live.</summary>
        public static bool Installed { get { lock (Gate) return _installed; } }

        /// <summary>Reads the game's <c>IDirect3DDevice8*</c> straight from the RenderWare global.</summary>
        public static IntPtr GetDevice()
        {
            try { return (IntPtr)Memory.ReadInt32(DeviceGlobal); }
            catch { return IntPtr.Zero; }
        }

        /// <summary>
        /// Installs the overlay the first time the device exists. Call it once per frame until it
        /// returns true (the renderer is not up during the first frames). It never throws and
        /// installs nothing if the vtable entries do not belong to <c>d3d8.dll</c>.
        /// </summary>
        public static bool TryInstall()
        {
            lock (Gate)
            {
                if (_installed)
                    return true;

                IntPtr device = GetDevice();
                if (device == IntPtr.Zero)
                    return false;

                IntPtr vtable = (IntPtr)Memory.ReadInt32(device.ToInt32());
                if (vtable == IntPtr.Zero)
                    return false;

                IntPtr endScene = (IntPtr)Memory.ReadInt32(vtable.ToInt32() + VtblEndScene * 4);
                IntPtr present = (IntPtr)Memory.ReadInt32(vtable.ToInt32() + VtblPresent * 4);
                IntPtr reset = (IntPtr)Memory.ReadInt32(vtable.ToInt32() + VtblReset * 4);

                if (!IsInD3D8(endScene) || !IsInD3D8(present) || !IsInD3D8(reset))
                {
                    if (!_invalidReported)
                    {
                        _invalidReported = true;
                        PluginEventsManager.Report("D3D8Overlay",
                            string.Format("device 0x{0:X} found but its vtable is not d3d8.dll; overlay not installed.",
                                device.ToInt32()));
                    }
                    return false;
                }

                _device = device;
                try
                {
                    Memory.HookHandle hEnd = Memory.HookEx(endScene, new EndSceneFn(EndSceneHook),
                        delegate(Memory.HookHandle h) { _origEndScene = h.GetOriginal<EndSceneFn>(); });
                    Hooks.Add(hEnd);

                    Memory.HookHandle hPresent = Memory.HookEx(present, new PresentFn(PresentHook),
                        delegate(Memory.HookHandle h) { _origPresent = h.GetOriginal<PresentFn>(); });
                    Hooks.Add(hPresent);

                    Memory.HookHandle hReset = Memory.HookEx(reset, new ResetFn(ResetHook),
                        delegate(Memory.HookHandle h) { _origReset = h.GetOriginal<ResetFn>(); });
                    Hooks.Add(hReset);

                    // Cache the device methods used by the drawing helpers.
                    _setRenderState = Method<SetRenderStateFn>(vtable, VtblSetRenderState);
                    _setTexture = Method<SetTextureFn>(vtable, VtblSetTexture);
                    _setTextureStageState = Method<SetTextureStageStateFn>(vtable, VtblSetTextureStageState);
                    _setVertexShader = Method<SetVertexShaderFn>(vtable, VtblSetVertexShader);
                    _drawPrimitiveUp = Method<DrawPrimitiveUpFn>(vtable, VtblDrawPrimitiveUP);
                    _clear = Method<ClearFn>(vtable, VtblClear);
                }
                catch (Exception ex)
                {
                    PluginEventsManager.Report("D3D8Overlay", ex);
                    UninstallLocked();
                    return false;
                }

                _installed = true;
                PluginEventsManager.Report("D3D8Overlay", string.Format(
                    "D3D8 overlay on device 0x{0:X} (EndScene 0x{1:X}, Present 0x{2:X}, Reset 0x{3:X}).",
                    device.ToInt32(), endScene.ToInt32(), present.ToInt32(), reset.ToInt32()));
                return true;
            }
        }

        /// <summary>
        /// Removes the detours. Must never be called from inside one of the overlay handlers
        /// (EasyHook would remove the detour that is currently executing).
        /// </summary>
        public static void Uninstall()
        {
            lock (Gate)
                UninstallLocked();
        }

        private static void UninstallLocked()
        {
            foreach (Memory.HookHandle hook in Hooks)
            {
                try { hook.Dispose(); }
                catch (Exception ex) { PluginEventsManager.Report("D3D8Overlay.Uninstall", ex); }
            }
            Hooks.Clear();

            _origEndScene = null;
            _origPresent = null;
            _origReset = null;
            _setRenderState = null;
            _setTexture = null;
            _setTextureStageState = null;
            _setVertexShader = null;
            _drawPrimitiveUp = null;
            _clear = null;

            _installed = false;
            _device = IntPtr.Zero;
        }

        private static TDelegate Method<TDelegate>(IntPtr vtable, int index) where TDelegate : Delegate
        {
            IntPtr fn = (IntPtr)Memory.ReadInt32(vtable.ToInt32() + index * 4);
            return Marshal.GetDelegateForFunctionPointer<TDelegate>(fn);
        }

        private static bool IsInD3D8(IntPtr address)
        {
            IntPtr module = GetModuleHandleA("d3d8.dll");
            if (module == IntPtr.Zero)
                return false;

            long addr = address.ToInt64();
            long baseAddr = module.ToInt64();
            // d3d8.dll is far smaller than 4 MB; a cheap window is enough for a sanity check.
            return addr >= baseAddr && addr < baseAddr + 0x400000;
        }

        #region Handlers (game/render thread)
        private static int EndSceneHook(IntPtr device)
        {
            try { GameEvents.RaiseEvent(EndScene, device); }
            catch (Exception ex) { PluginEventsManager.Report("D3D8Overlay.EndScene", ex); }

            return _origEndScene != null ? _origEndScene(device) : 0;
        }

        private static int PresentHook(IntPtr device, IntPtr srcRect, IntPtr dstRect, IntPtr hDestWindowOverride, IntPtr dirtyRegion)
        {
            try { GameEvents.RaiseEvent(Present, device); }
            catch (Exception ex) { PluginEventsManager.Report("D3D8Overlay.Present", ex); }

            return _origPresent != null
                ? _origPresent(device, srcRect, dstRect, hDestWindowOverride, dirtyRegion)
                : 0;
        }

        private static int ResetHook(IntPtr device, IntPtr presentationParameters)
        {
            try { GameEvents.RaiseEvent(PreReset, device); }
            catch (Exception ex) { PluginEventsManager.Report("D3D8Overlay.PreReset", ex); }

            int hr = _origReset != null ? _origReset(device, presentationParameters) : 0;

            try { GameEvents.RaiseEvent(PostReset, device); }
            catch (Exception ex) { PluginEventsManager.Report("D3D8Overlay.PostReset", ex); }

            return hr;
        }
        #endregion

        #region Drawing helpers (operate on the game device)
        /// <summary><c>IDirect3DDevice8::SetRenderState</c>.</summary>
        public static void SetRenderState(int state, int value)
        {
            IntPtr device = Device;
            if (device == IntPtr.Zero || _setRenderState == null) return;
            _setRenderState(device, state, value);
        }

        /// <summary><c>IDirect3DDevice8::SetTexture(stage, texture)</c>.</summary>
        public static void SetTexture(int stage, IntPtr texture)
        {
            IntPtr device = Device;
            if (device == IntPtr.Zero || _setTexture == null) return;
            _setTexture(device, stage, texture);
        }

        /// <summary><c>IDirect3DDevice8::SetTextureStageState(stage, type, value)</c>.</summary>
        public static void SetTextureStageState(int stage, int type, int value)
        {
            IntPtr device = Device;
            if (device == IntPtr.Zero || _setTextureStageState == null) return;
            _setTextureStageState(device, stage, type, value);
        }

        /// <summary>
        /// <c>IDirect3DDevice8::SetVertexShader</c>. In D3D8 the fixed-function pipeline takes the
        /// FVF code here (e.g. <see cref="D3DFVF_XYZRHW"/> | <see cref="D3DFVF_DIFFUSE"/>).
        /// </summary>
        public static void SetVertexShader(int fvf)
        {
            IntPtr device = Device;
            if (device == IntPtr.Zero || _setVertexShader == null) return;
            _setVertexShader(device, fvf);
        }

        /// <summary><c>IDirect3DDevice8::DrawPrimitiveUP</c> (no vertex/index buffer needed).</summary>
        public static void DrawPrimitiveUP(int primitiveType, uint primitiveCount, IntPtr vertexData, uint stride)
        {
            IntPtr device = Device;
            if (device == IntPtr.Zero || _drawPrimitiveUp == null) return;
            _drawPrimitiveUp(device, primitiveType, primitiveCount, vertexData, stride);
        }

        /// <summary><c>IDirect3DDevice8::Clear</c>.</summary>
        public static void Clear(uint count, IntPtr rects, uint flags, uint color, float z, uint stencil)
        {
            IntPtr device = Device;
            if (device == IntPtr.Zero || _clear == null) return;
            _clear(device, count, rects, flags, color, z, stencil);
        }
        #endregion

        #region D3D8 constants
        // D3DPRIMITIVETYPE
        public const int D3DPT_POINTLIST = 1;
        public const int D3DPT_LINELIST = 2;
        public const int D3DPT_LINESTRIP = 3;
        public const int D3DPT_TRIANGLELIST = 4;
        public const int D3DPT_TRIANGLESTRIP = 5;
        public const int D3DPT_TRIANGLEFAN = 6;

        // FVF
        public const int D3DFVF_XYZ = 0x002;
        public const int D3DFVF_XYZRHW = 0x004;
        public const int D3DFVF_DIFFUSE = 0x040;
        public const int D3DFVF_TEX1 = 0x100;

        // D3DRENDERSTATETYPE
        public const int D3DRS_ZENABLE = 7;
        public const int D3DRS_ALPHATESTENABLE = 15;
        public const int D3DRS_SRCBLEND = 19;
        public const int D3DRS_DESTBLEND = 20;
        public const int D3DRS_CULLMODE = 22;
        public const int D3DRS_ALPHABLENDENABLE = 27;
        public const int D3DRS_FOGENABLE = 28;
        public const int D3DRS_LIGHTING = 137;

        // D3DTEXTURESTAGESTATETYPE
        public const int D3DTSS_COLOROP = 1;
        public const int D3DTSS_COLORARG1 = 2;
        public const int D3DTSS_ALPHAARG1 = 3;
        public const int D3DTSS_ALPHAOP = 4;

        // D3DTEXTUREOP / D3DTEXTUREARG
        public const int D3DTOP_DISABLE = 1;
        public const int D3DTOP_SELECTARG1 = 2;
        public const int D3DTA_DIFFUSE = 0;

        // D3DBLEND / D3DCULL
        public const int D3DBLEND_SRCALPHA = 5;
        public const int D3DBLEND_INVSRCALPHA = 6;
        public const int D3DCULL_NONE = 1;

        // Clear flags
        public const int D3DCLEAR_TARGET = 0x1;
        #endregion
    }
}
