using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// NodeName wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Plugin de RenderWare que da nombre a los frames. Global <c>gPluginOffset</c> @ <b>0x77F470</b>
    /// (verificado: <c>GetFrameNodeName</c> 0x580600 lee <c>[0x77F470]</c>).
    /// </summary>
    public static class NodeName
    {
        public const int PluginOffsetAddress = 0x77F470;

        public static int PluginOffset { get => Memory.ReadInt32(PluginOffsetAddress); set => Memory.WriteInt32(PluginOffsetAddress, value); }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _FramePtrFn(IntPtr frame);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _VoidIntFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _PtrIntIntIntFn(IntPtr obj, int offsetInObject, int sizeInObject);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _StreamReadFn(IntPtr stream, int binaryLength, IntPtr obj, int offsetInObject, int sizeInObject);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _StreamWriteFn(IntPtr stream, int binaryLength, IntPtr obj, int offsetInObject, int sizeInObject);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _CopyFn(IntPtr dstObject, IntPtr srcObject, int offsetInObject, int sizeInObject);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _ObjectIntIntFn(IntPtr obj, int offsetInObject, int sizeInObject);

        /// <summary>GetFrameNodeName — 0x580600 (devuelve char*).</summary>
        public static IntPtr GetFrameNodeName(IntPtr frame) => Memory.CallFunction<_FramePtrFn>(0x580600)(frame);
        /// <summary>GetFrameNodeName — 0x580600, como string.</summary>
        public static string GetFrameNodeNameStr(IntPtr frame) { IntPtr p = GetFrameNodeName(frame); return p != IntPtr.Zero ? Memory.ReadString(p.ToInt32(), 32) : null; }
        /// <summary>NodeNamePluginAttach — 0x580620 (RwBool).</summary>
        public static int NodeNamePluginAttach() => Memory.CallFunction<_VoidIntFn>(0x580620)();
        /// <summary>NodeNameStreamGetSize — 0x580670.</summary>
        public static int NodeNameStreamGetSize(IntPtr obj, int offsetInObject, int sizeInObject) => Memory.CallFunction<_PtrIntIntIntFn>(0x580670)(obj, offsetInObject, sizeInObject);
        /// <summary>NodeNameStreamRead — 0x5806A0.</summary>
        public static IntPtr NodeNameStreamRead(IntPtr stream, int binaryLength, IntPtr obj, int offsetInObject, int sizeInObject) => Memory.CallFunction<_StreamReadFn>(0x5806A0)(stream, binaryLength, obj, offsetInObject, sizeInObject);
        /// <summary>NodeNameStreamWrite — 0x5806D0.</summary>
        public static IntPtr NodeNameStreamWrite(IntPtr stream, int binaryLength, IntPtr obj, int offsetInObject, int sizeInObject) => Memory.CallFunction<_StreamWriteFn>(0x5806D0)(stream, binaryLength, obj, offsetInObject, sizeInObject);
        /// <summary>NodeNameCopy — 0x580700.</summary>
        public static IntPtr NodeNameCopy(IntPtr dstObject, IntPtr srcObject, int offsetInObject, int sizeInObject) => Memory.CallFunction<_CopyFn>(0x580700)(dstObject, srcObject, offsetInObject, sizeInObject);
        /// <summary>NodeNameDestructor — 0x580730.</summary>
        public static IntPtr NodeNameDestructor(IntPtr obj, int offsetInObject, int sizeInObject) => Memory.CallFunction<_ObjectIntIntFn>(0x580730)(obj, offsetInObject, sizeInObject);
        /// <summary>NodeNameConstructor — 0x580740.</summary>
        public static IntPtr NodeNameConstructor(IntPtr obj, int offsetInObject, int sizeInObject) => Memory.CallFunction<_ObjectIntIntFn>(0x580740)(obj, offsetInObject, sizeInObject);
    }
}
