using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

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
        public const int VtblBeginStateBlock = 52;
        public const int VtblEndStateBlock = 53;
        public const int VtblApplyStateBlock = 54;
        public const int VtblCaptureStateBlock = 55;
        public const int VtblDeleteStateBlock = 56;
        public const int VtblCreateStateBlock = 57;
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
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int CreateStateBlockFn(IntPtr device, int type, ref uint token);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int CaptureStateBlockFn(IntPtr device, uint token);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ApplyStateBlockFn(IntPtr device, uint token);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int DeleteStateBlockFn(IntPtr device, uint token);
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
        private static readonly HashSet<int> _hookedAddresses = new HashSet<int>();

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
        private static CreateStateBlockFn _createStateBlock;
        private static CaptureStateBlockFn _captureStateBlock;
        private static ApplyStateBlockFn _applyStateBlock;
        private static DeleteStateBlockFn _deleteStateBlock;
        private static uint _stateBlockToken;
        private static IntPtr _quadVertices = IntPtr.Zero;
        private static bool? _runtimeEnabledCache;

        [DllImport("kernel32", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetModuleHandleA(string name);

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORY_BASIC_INFORMATION
        {
            public IntPtr BaseAddress;
            public IntPtr AllocationBase;
            public uint AllocationProtect;
            public IntPtr RegionSize;
            public uint State;
            public uint Protect;
            public uint Type;
        }

        [DllImport("kernel32")]
        private static extern int VirtualQuery(IntPtr lpAddress, ref MEMORY_BASIC_INFORMATION lpBuffer, int dwLength);

        private const uint MEM_COMMIT = 0x1000;
        private const uint PAGE_NOACCESS = 0x01;
        private const uint PAGE_GUARD = 0x100;

        /// <summary>
        /// True when [address, address+size) is committed and readable. A native access violation
        /// is a corrupted-state exception that .NET 4 cannot catch, so every read of a pointer we
        /// did not create is checked here first.
        /// </summary>
        private static bool IsReadable(IntPtr address, int size)
        {
            long a = address.ToInt64();
            if (a < 0x10000 || a > 0x7FFFFFFF)
                return false;

            var mbi = new MEMORY_BASIC_INFORMATION();
            if (VirtualQuery(address, ref mbi, Marshal.SizeOf(typeof(MEMORY_BASIC_INFORMATION))) == 0)
                return false;
            if (mbi.State != MEM_COMMIT || (mbi.Protect & PAGE_NOACCESS) != 0 || (mbi.Protect & PAGE_GUARD) != 0)
                return false;

            long end = mbi.BaseAddress.ToInt64() + mbi.RegionSize.ToInt64();
            return a + size <= end;
        }

        /// <summary>Reads a 32-bit pointer, returning <see cref="IntPtr.Zero"/> if it is not readable.</summary>
        private static IntPtr SafeReadPointer(int address)
        {
            return IsReadable((IntPtr)address, 4) ? (IntPtr)Memory.ReadInt32(address) : IntPtr.Zero;
        }
        #endregion

        /// <summary>The game's <c>IDirect3DDevice8*</c>, or <see cref="IntPtr.Zero"/> before the overlay installs.</summary>
        public static IntPtr Device { get { lock (Gate) return _device; } }

        /// <summary>True once the device was found and the vtable hooks are live.</summary>
        public static bool Installed { get { lock (Gate) return _installed; } }

        /// <summary>
        /// Whether the overlay may install its D3D8 detours. Some setups (notably windowed-mode
        /// mods that reset/recreate the device on resize) interact badly with hooking
        /// <c>IDirect3DDevice8::Reset</c>/<c>Present</c>/<c>EndScene</c>; this lets the user opt out
        /// without recompiling.
        /// <list type="bullet">
        /// <item>Environment variable <c>GTASDK_D3D8_OVERLAY</c> = <c>0</c>/<c>off</c>/<c>false</c>.</item>
        /// <item>A marker file named <c>d3d8_overlay.off</c> next to <c>GTASDKNET.dll</c>.</item>
        /// </list>
        /// </summary>
        public static bool RuntimeEnabled
        {
            get
            {
                if (_runtimeEnabledCache.HasValue)
                    return _runtimeEnabledCache.Value;

                bool enabled = true;
                try
                {
                    string env = Environment.GetEnvironmentVariable("GTASDK_D3D8_OVERLAY");
                    if (!string.IsNullOrEmpty(env) &&
                        (env == "0" || env.Equals("off", StringComparison.OrdinalIgnoreCase) ||
                         env.Equals("false", StringComparison.OrdinalIgnoreCase)))
                    {
                        enabled = false;
                    }

                    string asmDir = System.IO.Path.GetDirectoryName(
                        System.Reflection.Assembly.GetExecutingAssembly().Location);
                    if (!string.IsNullOrEmpty(asmDir) &&
                        System.IO.File.Exists(System.IO.Path.Combine(asmDir, "d3d8_overlay.off")))
                    {
                        enabled = false;
                    }
                }
                catch { }

                _runtimeEnabledCache = enabled;
                return enabled;
            }
        }

        /// <summary>
        /// The game's <c>IDirect3DDevice8*</c> once the overlay installed, otherwise the raw
        /// RenderWare pointer (non-null as soon as the renderer is up).
        /// </summary>
        public static IntPtr GetDevice()
        {
            lock (Gate)
            {
                if (_device != IntPtr.Zero)
                    return _device;
            }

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

                if (!RuntimeEnabled)
                    return false;

                string how;
                IntPtr device = FindRenderDevice(out how);
                if (device == IntPtr.Zero)
                {
                    // Report once, as soon as the renderer is up but no D3D8 device could be found.
                    if (!_invalidReported && GetDevice() != IntPtr.Zero)
                    {
                        _invalidReported = true;
                        PluginEventsManager.Report("D3D8Overlay",
                            "no IDirect3DDevice8 found. Diagnostics:\r\n" + Describe());
                    }
                    return false;
                }

                _device = device;
                var report = new StringBuilder();
                report.AppendLine("  device found at " + how + ".");

                try
                {
                    IntPtr dvtable = SafeReadPointer(device.ToInt32());

                    // EndScene(35) is raised before the original: the scene is still open.
                    HookSlot(device, dvtable, VtblEndScene, "EndScene",
                        new EndSceneFn(EndSceneHook),
                        delegate(Memory.HookHandle h) { _origEndScene = h.GetOriginal<EndSceneFn>(); },
                        report);

                    HookSlot(device, dvtable, VtblPresent, "Present",
                        new PresentFn(PresentHook),
                        delegate(Memory.HookHandle h) { _origPresent = h.GetOriginal<PresentFn>(); },
                        report);

                    HookSlot(device, dvtable, VtblReset, "Reset",
                        new ResetFn(ResetHook),
                        delegate(Memory.HookHandle h) { _origReset = h.GetOriginal<ResetFn>(); },
                        report);

                    // Cache the device methods used by the drawing helpers.
                    _setRenderState = Method<SetRenderStateFn>(dvtable, VtblSetRenderState);
                    _setTexture = Method<SetTextureFn>(dvtable, VtblSetTexture);
                    _setTextureStageState = Method<SetTextureStageStateFn>(dvtable, VtblSetTextureStageState);
                    _setVertexShader = Method<SetVertexShaderFn>(dvtable, VtblSetVertexShader);
                    _drawPrimitiveUp = Method<DrawPrimitiveUpFn>(dvtable, VtblDrawPrimitiveUP);
                    _clear = Method<ClearFn>(dvtable, VtblClear);

                    // State block used to save/restore the device around the overlay drawing.
                    _createStateBlock = Method<CreateStateBlockFn>(dvtable, VtblCreateStateBlock);
                    _captureStateBlock = Method<CaptureStateBlockFn>(dvtable, VtblCaptureStateBlock);
                    _applyStateBlock = Method<ApplyStateBlockFn>(dvtable, VtblApplyStateBlock);
                    _deleteStateBlock = Method<DeleteStateBlockFn>(dvtable, VtblDeleteStateBlock);

                    CreateStateBlock();
                    if (_stateBlockToken == 0)
                        report.AppendLine("  (warning: could not create the state block; drawing may alter game state)");
                }
                catch (Exception ex)
                {
                    PluginEventsManager.Report("D3D8Overlay", ex);
                    UninstallLocked();
                    return false;
                }

                if (_hookedAddresses.Count == 0)
                {
                    if (!_invalidReported)
                    {
                        _invalidReported = true;
                        PluginEventsManager.Report("D3D8Overlay",
                            "device found but no native d3d8 Present/EndScene/Reset to hook.\r\n" + report);
                    }
                    UninstallLocked();
                    return false;
                }

                _installed = true;
                PluginEventsManager.Report("D3D8Overlay", string.Format(
                    "D3D8 overlay installed (device 0x{0:X}).\r\n{1}", _device.ToInt32(), report));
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
            _hookedAddresses.Clear();

            ReleaseStateBlock();

            _origEndScene = null;
            _origPresent = null;
            _origReset = null;
            _setRenderState = null;
            _setTexture = null;
            _setTextureStageState = null;
            _setVertexShader = null;
            _drawPrimitiveUp = null;
            _clear = null;
            _createStateBlock = null;
            _captureStateBlock = null;
            _applyStateBlock = null;
            _deleteStateBlock = null;

            _installed = false;
            _device = IntPtr.Zero;
        }

        private static TDelegate Method<TDelegate>(IntPtr vtable, int index) where TDelegate : Delegate
        {
            IntPtr fn = (IntPtr)Memory.ReadInt32(vtable.ToInt32() + index * 4);
            return Marshal.GetDelegateForFunctionPointer<TDelegate>(fn);
        }

        /// <summary>
        /// (Re)binds the device methods used by the drawing helpers from the live device's vtable.
        /// Safe to call after a <c>Reset</c>, when the device object may have been replaced.
        /// </summary>
        private static void RebindDeviceMethods()
        {
            try
            {
                IntPtr dvtable = SafeReadPointer(_device.ToInt32());
                if (dvtable == IntPtr.Zero)
                    return;

                _setRenderState = Method<SetRenderStateFn>(dvtable, VtblSetRenderState);
                _setTexture = Method<SetTextureFn>(dvtable, VtblSetTexture);
                _setTextureStageState = Method<SetTextureStageStateFn>(dvtable, VtblSetTextureStageState);
                _setVertexShader = Method<SetVertexShaderFn>(dvtable, VtblSetVertexShader);
                _drawPrimitiveUp = Method<DrawPrimitiveUpFn>(dvtable, VtblDrawPrimitiveUP);
                _clear = Method<ClearFn>(dvtable, VtblClear);
                _createStateBlock = Method<CreateStateBlockFn>(dvtable, VtblCreateStateBlock);
                _captureStateBlock = Method<CaptureStateBlockFn>(dvtable, VtblCaptureStateBlock);
                _applyStateBlock = Method<ApplyStateBlockFn>(dvtable, VtblApplyStateBlock);
                _deleteStateBlock = Method<DeleteStateBlockFn>(dvtable, VtblDeleteStateBlock);
            }
            catch (Exception ex)
            {
                PluginEventsManager.Report("D3D8Overlay.RebindDeviceMethods", ex);
            }
        }

        /// <summary>
        /// Releases the overlay's D3D8 state block. A state block is a device resource, so it must
        /// be released <b>before</b> <c>IDirect3DDevice8::Reset</c> and recreated afterwards.
        /// </summary>
        private static void ReleaseStateBlock()
        {
            if (_deleteStateBlock != null && _stateBlockToken != 0)
            {
                try { _deleteStateBlock(_device, _stateBlockToken); }
                catch (Exception ex) { PluginEventsManager.Report("D3D8Overlay.ReleaseStateBlock", ex); }
            }
            _stateBlockToken = 0;
        }

        /// <summary>Creates the overlay's <c>D3DSBT_ALL</c> state block on the current device.</summary>
        private static void CreateStateBlock()
        {
            _stateBlockToken = 0;
            if (_createStateBlock == null || _device == IntPtr.Zero)
                return;

            try
            {
                uint token = 0;
                if (_createStateBlock(_device, D3DSBT_ALL, ref token) >= 0 && token != 0)
                    _stateBlockToken = token;
            }
            catch (Exception ex)
            {
                PluginEventsManager.Report("D3D8Overlay.CreateStateBlock", ex);
            }
        }

        private static long _d3d8Base;
        private static long _d3d8End;
        private static bool _d3d8RangeKnown;

        /// <summary>
        /// Resolves the real [base, base+size) window of <c>d3d8.dll</c> once. Using a fixed
        /// window is not safe: other modules (e.g. <c>apphelp.dll</c>) can be loaded right above
        /// it and would be mistaken for d3d8 code.
        /// </summary>
        private static void EnsureD3D8Range()
        {
            if (_d3d8RangeKnown)
                return;
            _d3d8RangeKnown = true;

            try
            {
                long baseAddr = GetModuleHandleA("d3d8.dll").ToInt64();
                _d3d8Base = baseAddr;
                _d3d8End = baseAddr;
                if (baseAddr == 0)
                    return;

                foreach (ProcessModule module in Process.GetCurrentProcess().Modules)
                {
                    if (module.BaseAddress.ToInt64() == baseAddr)
                    {
                        _d3d8End = baseAddr + module.ModuleMemorySize;
                        break;
                    }
                }

                if (_d3d8End <= _d3d8Base)
                    _d3d8End = _d3d8Base + 0x100000;
            }
            catch
            {
                // Leave the range empty; IsInD3D8 then always returns false.
            }
        }

        private static bool IsInD3D8(IntPtr address)
        {
            EnsureD3D8Range();
            long addr = address.ToInt64();
            return _d3d8Base != 0 && addr >= _d3d8Base && addr < _d3d8End;
        }

        /// <summary>
        /// RenderWare keeps a handful of D3D8 pointers in consecutive globals (the raw
        /// <c>IDirect3DDevice8*</c> plus wrapper/adapter objects). These are the candidates.
        /// </summary>
        private static readonly int[] CandidateGlobals =
        {
            0x7897A8, 0x7897A4, 0x7897AC, 0x7897B4, 0x7897B0, 0x7897C8, 0x789BF0, 0x789BF4, 0x789BF8
        };

        /// <summary>
        /// True when the pointer looks like a Direct3D object of this process: its vtable lives in
        /// <c>d3d8.dll</c>. Individual vtable slots may be replaced by the Windows AppCompat shim
        /// (<c>apphelp.dll</c>), so only the vtable itself is required to be in d3d8.dll.
        /// </summary>
        private static bool IsD3D8Object(IntPtr obj)
        {
            if (obj == IntPtr.Zero)
                return false;

            IntPtr vtable = SafeReadPointer(obj.ToInt32());
            return vtable != IntPtr.Zero && IsInD3D8(vtable);
        }

        /// <summary>
        /// Finds the game's <c>IDirect3DDevice8*</c>: the first candidate object whose vtable lives
        /// in <c>d3d8.dll</c> and whose <c>Present</c>(15) and <c>EndScene</c>(35) slots are real
        /// d3d8 entries. (Individual other slots may be AppCompat shims and are handled later.)
        /// </summary>
        private static IntPtr FindRenderDevice(out string how)
        {
            foreach (int global in CandidateGlobals)
            {
                IntPtr obj = SafeReadPointer(global);
                if (obj == IntPtr.Zero)
                    continue;

                if (IsRenderDevice(obj))
                {
                    how = string.Format("global 0x{0:X}", global);
                    return obj;
                }

                // The global may hold a wrapper; look for the device inside its first fields.
                for (int offset = 0; offset < 0x400; offset += 4)
                {
                    IntPtr inner = SafeReadPointer(obj.ToInt32() + offset);
                    if (IsRenderDevice(inner))
                    {
                        how = string.Format("global 0x{0:X}+0x{1:X}", global, offset);
                        return inner;
                    }
                }
            }

            how = null;
            return IntPtr.Zero;
        }

        private static bool IsRenderDevice(IntPtr obj)
        {
            if (!IsD3D8Object(obj))
                return false;

            IntPtr vtable = SafeReadPointer(obj.ToInt32());
            return IsInD3D8(SafeReadPointer(vtable.ToInt32() + VtblPresent * 4))
                && IsInD3D8(SafeReadPointer(vtable.ToInt32() + VtblEndScene * 4));
        }

        /// <summary>
        /// Detours one vtable slot of a device object. Slots whose function is not a real d3d8
        /// entry (AppCompat shims) are reported and skipped. Each function is hooked only once.
        /// </summary>
        private static void HookSlot(IntPtr device, IntPtr vtable, int slot, string name,
            Delegate handler, Action<Memory.HookHandle> bindOriginal, StringBuilder report)
        {
            IntPtr fn = SafeReadPointer(vtable.ToInt32() + slot * 4);
            if (!IsInD3D8(fn))
            {
                report.AppendLine(string.Format("  {0} (slot {1}) on 0x{2:X} is not d3d8 ({3}); skipped.",
                    name, slot, device.ToInt32(), ModuleOf(fn)));
                return;
            }

            if (!_hookedAddresses.Add(fn.ToInt32()))
            {
                report.AppendLine(string.Format("  {0} already hooked at 0x{1:X}.", name, fn.ToInt32()));
                return;
            }

            Memory.HookHandle hook = Memory.HookEx(fn, handler, bindOriginal);
            Hooks.Add(hook);
            report.AppendLine(string.Format("  {0} hooked at 0x{1:X} (device 0x{2:X}).", name, fn.ToInt32(), device.ToInt32()));
        }

        /// <summary>Human-readable dump of the D3D8 globals for the console (debug aid).</summary>
        public static string Describe()
        {
            var sb = new StringBuilder();
            try
            {
                IntPtr d3d8 = GetModuleHandleA("d3d8.dll");
                sb.AppendLine(string.Format("d3d8.dll base = 0x{0:X} ({1})", d3d8.ToInt32(), ModuleOf(d3d8)));

                foreach (int global in CandidateGlobals)
                {
                    IntPtr obj = SafeReadPointer(global);
                    sb.AppendLine(string.Format("global 0x{0:X} = 0x{1:X} ({2})", global, obj.ToInt32(), ModuleOf(obj)));
                    if (obj == IntPtr.Zero)
                        continue;

                    IntPtr vtable = SafeReadPointer(obj.ToInt32());
                    sb.AppendLine(string.Format("    vtable = 0x{0:X} ({1})", vtable.ToInt32(), ModuleOf(vtable)));
                    if (vtable == IntPtr.Zero)
                        continue;

                    foreach (int slot in new[] { 0, 2, 3, 14, 15, 34, 35, 36, 50, 72, 76 })
                    {
                        IntPtr fn = SafeReadPointer(vtable.ToInt32() + slot * 4);
                        sb.AppendLine(string.Format("    vtbl[{0}] = 0x{1:X} ({2})", slot, fn.ToInt32(), ModuleOf(fn)));
                    }
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine("describe error: " + ex.Message);
            }
            return sb.ToString();
        }

        /// <summary>Name of the loaded module that contains <paramref name="address"/> ("?" when none).</summary>
        private static string ModuleOf(IntPtr address)
        {
            try
            {
                long a = address.ToInt64();
                if (a == 0)
                    return "null";

                foreach (ProcessModule m in Process.GetCurrentProcess().Modules)
                {
                    long b = m.BaseAddress.ToInt64();
                    if (a >= b && a < b + m.ModuleMemorySize)
                        return m.ModuleName;
                }
            }
            catch { }
            return "?";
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
            // A D3D8 state block is a device resource: drop it before the device is reset. It is
            // recreated lazily by SaveState() on the next draw, so no device work happens here.
            ReleaseStateBlock();

            try { GameEvents.RaiseEvent(PreReset, device); }
            catch (Exception ex) { PluginEventsManager.Report("D3D8Overlay.PreReset", ex); }

            int hr = _origReset != null ? _origReset(device, presentationParameters) : 0;

            // The device object (or its vtable) may have been recreated by the reset: refresh the
            // cached pointer, but only if it still looks like a real D3D8 device (never touch freed
            // memory after a renderer teardown).
            IntPtr live = SafeReadPointer(DeviceGlobal);
            if (live != IntPtr.Zero && IsRenderDevice(live))
            {
                _device = live;
                RebindDeviceMethods();
            }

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

        /// <summary>
        /// Saves the whole device state into the overlay's state block so a drawing routine can
        /// change it freely and undo it with <see cref="RestoreState"/>. Skipping this leaves
        /// RenderWare's assumptions broken (depth test off, culling off, texture stages changed…)
        /// and corrupts the game's rendering.
        /// </summary>
        public static void SaveState()
        {
            IntPtr device = Device;
            if (device == IntPtr.Zero || _captureStateBlock == null) return;
            if (_stateBlockToken == 0)
                CreateStateBlock();           // lazily (re)create after a Reset
            if (_stateBlockToken == 0) return;
            _captureStateBlock(device, _stateBlockToken);
        }

        /// <summary>Restores the state captured by the last <see cref="SaveState"/>.</summary>
        public static void RestoreState()
        {
            IntPtr device = Device;
            if (device == IntPtr.Zero || _applyStateBlock == null || _stateBlockToken == 0) return;
            _applyStateBlock(device, _stateBlockToken);
        }

        /// <summary>
        /// Draws a solid, screen-space, alpha-blended rectangle. The device state is saved and
        /// restored around the draw, so the game's rendering is left untouched.
        /// </summary>
        public static void FillRect(float x, float y, float width, float height, int argb)
        {
            IntPtr device = Device;
            if (device == IntPtr.Zero || _drawPrimitiveUp == null)
                return;

            if (_quadVertices == IntPtr.Zero)
                _quadVertices = Marshal.AllocHGlobal(4 * 20);

            float right = x + width, bottom = y + height;
            WriteVertex(_quadVertices, 0, x, y, argb);
            WriteVertex(_quadVertices, 1, right, y, argb);
            WriteVertex(_quadVertices, 2, x, bottom, argb);
            WriteVertex(_quadVertices, 3, right, bottom, argb);

            SaveState();

            _setRenderState(device, D3DRS_LIGHTING, 0);
            _setRenderState(device, D3DRS_ZENABLE, 0);
            _setRenderState(device, D3DRS_CULLMODE, D3DCULL_NONE);
            _setRenderState(device, D3DRS_FOGENABLE, 0);
            _setRenderState(device, D3DRS_ALPHABLENDENABLE, 1);
            _setRenderState(device, D3DRS_SRCBLEND, D3DBLEND_SRCALPHA);
            _setRenderState(device, D3DRS_DESTBLEND, D3DBLEND_INVSRCALPHA);
            _setTextureStageState(device, 0, D3DTSS_COLOROP, D3DTOP_SELECTARG1);
            _setTextureStageState(device, 0, D3DTSS_COLORARG1, D3DTA_DIFFUSE);
            _setTextureStageState(device, 0, D3DTSS_ALPHAOP, D3DTOP_SELECTARG1);
            _setTextureStageState(device, 0, D3DTSS_ALPHAARG1, D3DTA_DIFFUSE);
            _setVertexShader(device, D3DFVF_XYZRHW | D3DFVF_DIFFUSE);
            _drawPrimitiveUp(device, D3DPT_TRIANGLESTRIP, 2, _quadVertices, 20);

            RestoreState();
        }

        private static void WriteVertex(IntPtr baseAddress, int index, float x, float y, int argb)
        {
            int p = baseAddress.ToInt32() + index * 20;
            Memory.WriteFloat(p, x);        // x
            Memory.WriteFloat(p + 4, y);    // y
            Memory.WriteFloat(p + 8, 0f);   // z
            Memory.WriteFloat(p + 12, 1f);  // rhw
            Memory.WriteInt32(p + 16, argb);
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

        // D3DSTATEBLOCKTYPE
        public const int D3DSBT_ALL = 1;
        #endregion
    }
}
