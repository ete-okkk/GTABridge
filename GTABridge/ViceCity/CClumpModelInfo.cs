using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CClumpModelInfo wrapper (Vice City 1.0 EN). Size: 0x30. Offsets verified against plugin-sdk (CClumpModelInfo.h) and method addresses against CClumpModelInfo.cpp (10en).</summary>
    public class CClumpModelInfo : CBaseModelInfo
    {
        /// <summary>native sizeof(CClumpModelInfo).</summary>
        public new const int Size = 0x30;

        public CClumpModelInfo(IntPtr address) : base(address) { }
        public CClumpModelInfo(int address) : base(address) { }

        // --- Method addresses (VC 1.0 EN) ---
        private const int FillFrameArrayAddr = 0x541100;          // cdecl
        private const int FindFrameFromIdCBAddr = 0x541160;       // cdecl
        private const int FindFrameFromNameCBAddr = 0x5411E0;     // cdecl
        private const int FindFrameFromNameWithoutIdCBAddr = 0x541190; // cdecl
        private const int GetFrameFromIdAddr = 0x541120;          // cdecl
        private const int SetAtomicRendererCBAddr = 0x5412A0;     // cdecl
        private const int SetFrameIdsAddr = 0x541090;             // thiscall

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ClumpFramesFn(IntPtr clump, IntPtr frames);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _ClumpPtrPtrFn(IntPtr frame, IntPtr searchData);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _ClumpIntPtrFn(IntPtr clump, int id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _PtrPtrVoidFn(IntPtr a, IntPtr b);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisPtrVoidFn(IntPtr _this, IntPtr data);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisClumpVoidFn(IntPtr _this, IntPtr clump);


        // --- Field offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_pClumpOffset = 0x28;           // RpClump*
        private const int m_pszAnimFileNameOffset = 0x2C;  // char* / int m_nAnimFileIndex

        /// <summary>vtable[9]: assign the clump.</summary>
        public void SetClump(IntPtr clump)
            => Memory.CallVirtualFunction<_ThisClumpVoidFn>(BaseAddress, 9)((IntPtr)BaseAddress, clump);

        public static void FillFrameArray(IntPtr clump, IntPtr frames) => Memory.CallFunction<_ClumpFramesFn>(FillFrameArrayAddr)(clump, frames);
        public static IntPtr FindFrameFromIdCB(IntPtr frame, IntPtr searchData) => Memory.CallFunction<_ClumpPtrPtrFn>(FindFrameFromIdCBAddr)(frame, searchData);
        public static IntPtr FindFrameFromNameCB(IntPtr frame, IntPtr searchData) => Memory.CallFunction<_ClumpPtrPtrFn>(FindFrameFromNameCBAddr)(frame, searchData);
        public static IntPtr FindFrameFromNameWithoutIdCB(IntPtr frame, IntPtr searchData) => Memory.CallFunction<_ClumpPtrPtrFn>(FindFrameFromNameWithoutIdCBAddr)(frame, searchData);
        public static IntPtr GetFrameFromId(IntPtr clump, int id) => Memory.CallFunction<_ClumpIntPtrFn>(GetFrameFromIdAddr)(clump, id);
        public static void SetAtomicRendererCB(IntPtr atomic, IntPtr renderFunc) => Memory.CallFunction<_PtrPtrVoidFn>(SetAtomicRendererCBAddr)(atomic, renderFunc);
        public void SetFrameIds(IntPtr data) => Memory.CallFunction<_ThisPtrVoidFn>(SetFrameIdsAddr)((IntPtr)BaseAddress, data);

        // --- GetFrameFromName (inline in plugin-sdk CClumpModelInfo.h) ---
        private const int RwFrameForAllChildrenAddr = 0x645060;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _RwFrameForAllChildrenFn(IntPtr frame, IntPtr callback, IntPtr data);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _RwFrameCallbackFn(IntPtr frame, IntPtr data);

        private static readonly _RwFrameCallbackFn _findFrameFromNameCallback = FindFrameFromNameCallback;
        private static readonly IntPtr _findFrameFromNameCallbackPtr =
            Marshal.GetFunctionPointerForDelegate(_findFrameFromNameCallback);

        private static IntPtr FindFrameFromNameCallback(IntPtr frame, IntPtr data)
        {
            if (frame == IntPtr.Zero || data == IntPtr.Zero)
                return frame;
            if (Marshal.ReadIntPtr(data, 4) != IntPtr.Zero)
                return IntPtr.Zero;

            IntPtr namePtr = Marshal.ReadIntPtr(data, 0);
            if (namePtr != IntPtr.Zero && NodeName.PluginOffset > 0)
            {
                string frameName = NodeName.GetFrameNodeNameStr(frame);
                string wanted = Marshal.PtrToStringAnsi(namePtr);
                if (frameName != null && wanted != null &&
                    string.Equals(frameName, wanted, StringComparison.OrdinalIgnoreCase))
                {
                    Marshal.WriteIntPtr(data, 4, frame);
                    return IntPtr.Zero;
                }
            }

            Memory.CallFunction<_RwFrameForAllChildrenFn>(RwFrameForAllChildrenAddr)(
                frame, _findFrameFromNameCallbackPtr, data);
            if (Marshal.ReadIntPtr(data, 4) != IntPtr.Zero)
                return IntPtr.Zero;
            return frame;
        }

        /// <summary>
        /// <c>CClumpModelInfo::GetFrameFromName(RpClump*, char const*)</c> (inline in
        /// plugin-sdk): walks the clump's frame hierarchy from <c>clump-&gt;object.parent</c>
        /// with <c>RwFrameForAllChildren</c> and compares the RenderWare node names
        /// case-insensitively. Returns the RwFrame* or zero; null/invalid inputs and runs
        /// without the game are rejected before any native call.
        /// </summary>
        public static IntPtr GetFrameFromName(IntPtr clump, string name)
        {
            if (clump == IntPtr.Zero || string.IsNullOrEmpty(name) || !Memory.IsReadable(clump, 8))
                return IntPtr.Zero;
            if (!Memory.IsViceCityImage())
                return IntPtr.Zero;
            IntPtr root = (IntPtr)Memory.ReadInt32(clump.ToInt32() + 4);
            if (root == IntPtr.Zero || !Memory.IsReadable(root.ToInt32(), 4))
                return IntPtr.Zero;

            IntPtr namePtr = Marshal.StringToHGlobalAnsi(name);
            IntPtr data = Marshal.AllocHGlobal(8);
            try
            {
                Marshal.WriteIntPtr(data, 0, namePtr);
                Marshal.WriteIntPtr(data, 4, IntPtr.Zero);
                Memory.CallFunction<_RwFrameForAllChildrenFn>(RwFrameForAllChildrenAddr)(
                    root, _findFrameFromNameCallbackPtr, data);
                return Marshal.ReadIntPtr(data, 4);
            }
            finally
            {
                Marshal.FreeHGlobal(data);
                Marshal.FreeHGlobal(namePtr);
            }
        }

        /// <summary>Pointer to the clump (m_pClump).</summary>
        public IntPtr Clump
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pClumpOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pClumpOffset, value.ToInt32());
        }

        /// <summary>Pointer to the animation file name (m_pszAnimFileName).</summary>
        public IntPtr AnimFileName
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pszAnimFileNameOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pszAnimFileNameOffset, value.ToInt32());
        }

        /// <summary>Animation file index (m_nAnimFileIndex, union with m_pszAnimFileName).</summary>
        public int AnimFileIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_pszAnimFileNameOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pszAnimFileNameOffset, value);
        }
    }
}
