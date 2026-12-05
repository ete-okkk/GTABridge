using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CClumpModelInfo wrapper (Vice City 1.0 EN). Size: 0x30.
    /// Offsets verificados contra plugin-sdk (CClumpModelInfo.h) y direcciones de
    /// métodos contra CClumpModelInfo.cpp (10en).
    /// </summary>
    public class CClumpModelInfo : CBaseModelInfo
    {
        /// <summary>sizeof(CClumpModelInfo) nativo.</summary>
        public new const int Size = 0x30;

        public CClumpModelInfo(IntPtr address) : base(address) { }
        public CClumpModelInfo(int address) : base(address) { }

        // --- Direcciones de métodos (VC 1.0 EN) ---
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

        private static readonly _ClumpFramesFn Call_FillFrameArray = Memory.CallFunction<_ClumpFramesFn>(FillFrameArrayAddr);
        private static readonly _ClumpPtrPtrFn Call_FindFrameFromIdCB = Memory.CallFunction<_ClumpPtrPtrFn>(FindFrameFromIdCBAddr);
        private static readonly _ClumpPtrPtrFn Call_FindFrameFromNameCB = Memory.CallFunction<_ClumpPtrPtrFn>(FindFrameFromNameCBAddr);
        private static readonly _ClumpPtrPtrFn Call_FindFrameFromNameWithoutIdCB = Memory.CallFunction<_ClumpPtrPtrFn>(FindFrameFromNameWithoutIdCBAddr);
        private static readonly _ClumpIntPtrFn Call_GetFrameFromId = Memory.CallFunction<_ClumpIntPtrFn>(GetFrameFromIdAddr);
        private static readonly _PtrPtrVoidFn Call_SetAtomicRendererCB = Memory.CallFunction<_PtrPtrVoidFn>(SetAtomicRendererCBAddr);
        private static readonly _ThisPtrVoidFn Call_SetFrameIds = Memory.CallFunction<_ThisPtrVoidFn>(SetFrameIdsAddr);

        // --- Offsets de campos (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_pClumpOffset = 0x28;           // RpClump*
        private const int m_pszAnimFileNameOffset = 0x2C;  // char* / int m_nAnimFileIndex

        /// <summary>vtable[9]: asignar clump.</summary>
        public void SetClump(IntPtr clump)
            => Memory.CallVirtualFunction<_ThisClumpVoidFn>(BaseAddress, 9)((IntPtr)BaseAddress, clump);

        public static void FillFrameArray(IntPtr clump, IntPtr frames) => Call_FillFrameArray(clump, frames);
        public static IntPtr FindFrameFromIdCB(IntPtr frame, IntPtr searchData) => Call_FindFrameFromIdCB(frame, searchData);
        public static IntPtr FindFrameFromNameCB(IntPtr frame, IntPtr searchData) => Call_FindFrameFromNameCB(frame, searchData);
        public static IntPtr FindFrameFromNameWithoutIdCB(IntPtr frame, IntPtr searchData) => Call_FindFrameFromNameWithoutIdCB(frame, searchData);
        public static IntPtr GetFrameFromId(IntPtr clump, int id) => Call_GetFrameFromId(clump, id);
        public static void SetAtomicRendererCB(IntPtr atomic, IntPtr renderFunc) => Call_SetAtomicRendererCB(atomic, renderFunc);
        public void SetFrameIds(IntPtr data) => Call_SetFrameIds((IntPtr)BaseAddress, data);

        /// <summary>Puntero al clump (m_pClump).</summary>
        public IntPtr Clump
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pClumpOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pClumpOffset, value.ToInt32());
        }

        /// <summary>Puntero al nombre de fichero de animación (m_pszAnimFileName).</summary>
        public IntPtr AnimFileName
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pszAnimFileNameOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pszAnimFileNameOffset, value.ToInt32());
        }

        /// <summary>Índice de fichero de animación (m_nAnimFileIndex, unión con m_pszAnimFileName).</summary>
        public int AnimFileIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_pszAnimFileNameOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pszAnimFileNameOffset, value);
        }
    }
}
