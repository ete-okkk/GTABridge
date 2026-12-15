using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CTxdStore wrapper (Vice City 1.0 EN). Static members only (cdecl). Addresses verified against plugin-sdk (CTxdStore.h/.cpp). ms_pTxdPool IS a pointer variable (the global is at 0x9B6A4C): its value (a CPool&lt;TxdDef&gt;*) is read with ReadInt32.</summary>
    public static class CTxdStore
    {
        /// <summary>Address of the global variable CPool&lt;TxdDef&gt;* ms_pTxdPool.</summary>
        public const int TxdPoolPointerAddress = 0x9B6A4C;

        // --- Method addresses (VC 1.0 EN, cdecl) ---
        private const int AddRefAddr = 0x580A60;
        private const int AddTxdSlotAddr = 0x580F00;
        private const int CreateAddr = 0x580B60;
        private const int FindTxdSlotAddr = 0x580D70;
        private const int FinishLoadTxdAddr = 0x580BA0;
        private const int GameShutdownAddr = 0x580F40;
        private const int GetNumRefsAddr = 0x580990;
        private const int GetTxdNameAddr = 0x580E50;
        private const int LoadTxdStreamAddr = 0x580C60;
        private const int LoadTxdFileAddr = 0x580CD0;
        private const int PopCurrentTxdAddr = 0x580AA0;
        private const int PushCurrentTxdAddr = 0x580AC0;
        private const int RemoveRefAddr = 0x580A10;
        private const int RemoveRefWithoutDeleteAddr = 0x5809D0;
        private const int RemoveTxdAddr = 0x580B10;
        private const int RemoveTxdSlotAddr = 0x580E90;
        private const int SetCurrentTxdAddr = 0x580AD0;
        private const int ShutdownAddr = 0x580FF0;
        private const int StartLoadTxdAddr = 0x580BF0;
        private const int InitialiseAddr = 0x581010;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _IPtrFn(int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _IVoidFn(int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IFn(int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _StrFn(string name);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IStreamBoolFn(int index, IntPtr stream);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IStrBoolFn(int index, string filename);

        private static _IPtrFn Call_AddRefStorage;
        private static _IPtrFn Call_AddRef =>
            Call_AddRefStorage ?? (Call_AddRefStorage = Memory.CallFunction<_IPtrFn>(AddRefAddr));
        private static _StrFn Call_AddTxdSlotStorage;
        private static _StrFn Call_AddTxdSlot =>
            Call_AddTxdSlotStorage ?? (Call_AddTxdSlotStorage = Memory.CallFunction<_StrFn>(AddTxdSlotAddr));
        private static _IVoidFn Call_CreateStorage;
        private static _IVoidFn Call_Create =>
            Call_CreateStorage ?? (Call_CreateStorage = Memory.CallFunction<_IVoidFn>(CreateAddr));
        private static _StrFn Call_FindTxdSlotStorage;
        private static _StrFn Call_FindTxdSlot =>
            Call_FindTxdSlotStorage ?? (Call_FindTxdSlotStorage = Memory.CallFunction<_StrFn>(FindTxdSlotAddr));
        private static _IStreamBoolFn Call_FinishLoadTxdStorage;
        private static _IStreamBoolFn Call_FinishLoadTxd =>
            Call_FinishLoadTxdStorage ?? (Call_FinishLoadTxdStorage = Memory.CallFunction<_IStreamBoolFn>(FinishLoadTxdAddr));
        private static _VoidFn Call_GameShutdownStorage;
        private static _VoidFn Call_GameShutdown =>
            Call_GameShutdownStorage ?? (Call_GameShutdownStorage = Memory.CallFunction<_VoidFn>(GameShutdownAddr));
        private static _IFn Call_GetNumRefsStorage;
        private static _IFn Call_GetNumRefs =>
            Call_GetNumRefsStorage ?? (Call_GetNumRefsStorage = Memory.CallFunction<_IFn>(GetNumRefsAddr));
        private static _IFn Call_GetTxdNameStorage;
        private static _IFn Call_GetTxdName =>
            Call_GetTxdNameStorage ?? (Call_GetTxdNameStorage = Memory.CallFunction<_IFn>(GetTxdNameAddr));
        private static _IStreamBoolFn Call_LoadTxdStreamStorage;
        private static _IStreamBoolFn Call_LoadTxdStream =>
            Call_LoadTxdStreamStorage ?? (Call_LoadTxdStreamStorage = Memory.CallFunction<_IStreamBoolFn>(LoadTxdStreamAddr));
        private static _IStrBoolFn Call_LoadTxdFileStorage;
        private static _IStrBoolFn Call_LoadTxdFile =>
            Call_LoadTxdFileStorage ?? (Call_LoadTxdFileStorage = Memory.CallFunction<_IStrBoolFn>(LoadTxdFileAddr));
        private static _VoidFn Call_PopCurrentTxdStorage;
        private static _VoidFn Call_PopCurrentTxd =>
            Call_PopCurrentTxdStorage ?? (Call_PopCurrentTxdStorage = Memory.CallFunction<_VoidFn>(PopCurrentTxdAddr));
        private static _VoidFn Call_PushCurrentTxdStorage;
        private static _VoidFn Call_PushCurrentTxd =>
            Call_PushCurrentTxdStorage ?? (Call_PushCurrentTxdStorage = Memory.CallFunction<_VoidFn>(PushCurrentTxdAddr));
        private static _IVoidFn Call_RemoveRefStorage;
        private static _IVoidFn Call_RemoveRef =>
            Call_RemoveRefStorage ?? (Call_RemoveRefStorage = Memory.CallFunction<_IVoidFn>(RemoveRefAddr));
        private static _IPtrFn Call_RemoveRefWithoutDeleteStorage;
        private static _IPtrFn Call_RemoveRefWithoutDelete =>
            Call_RemoveRefWithoutDeleteStorage ?? (Call_RemoveRefWithoutDeleteStorage = Memory.CallFunction<_IPtrFn>(RemoveRefWithoutDeleteAddr));
        private static _IVoidFn Call_RemoveTxdStorage;
        private static _IVoidFn Call_RemoveTxd =>
            Call_RemoveTxdStorage ?? (Call_RemoveTxdStorage = Memory.CallFunction<_IVoidFn>(RemoveTxdAddr));
        private static _IVoidFn Call_RemoveTxdSlotStorage;
        private static _IVoidFn Call_RemoveTxdSlot =>
            Call_RemoveTxdSlotStorage ?? (Call_RemoveTxdSlotStorage = Memory.CallFunction<_IVoidFn>(RemoveTxdSlotAddr));
        private static _IVoidFn Call_SetCurrentTxdStorage;
        private static _IVoidFn Call_SetCurrentTxd =>
            Call_SetCurrentTxdStorage ?? (Call_SetCurrentTxdStorage = Memory.CallFunction<_IVoidFn>(SetCurrentTxdAddr));
        private static _VoidFn Call_ShutdownStorage;
        private static _VoidFn Call_Shutdown =>
            Call_ShutdownStorage ?? (Call_ShutdownStorage = Memory.CallFunction<_VoidFn>(ShutdownAddr));
        private static _IStreamBoolFn Call_StartLoadTxdStorage;
        private static _IStreamBoolFn Call_StartLoadTxd =>
            Call_StartLoadTxdStorage ?? (Call_StartLoadTxdStorage = Memory.CallFunction<_IStreamBoolFn>(StartLoadTxdAddr));
        private static _VoidFn Call_InitialiseStorage;
        private static _VoidFn Call_Initialise =>
            Call_InitialiseStorage ?? (Call_InitialiseStorage = Memory.CallFunction<_VoidFn>(InitialiseAddr));

        /// <summary>Address of the CPool&lt;TxdDef&gt; (value of ms_pTxdPool), or 0 if not initialised.</summary>
        public static int TxdPoolAddress => Memory.ReadInt32(TxdPoolPointerAddress);

        /// <summary>Pool size (CPool::m_nSize, offset 0x8).</summary>
        public static int TxdPoolSize
        {
            get
            {
                int pool = TxdPoolAddress;
                return pool == 0 ? 0 : Memory.ReadInt32(pool + 0x8);
            }
        }

        /// <summary>Gets the TxdDef of a pool slot (or null if free/invalid).</summary>
        public static TxdDef GetTxd(int index)
        {
            int pool = TxdPoolAddress;
            if (pool == 0 || index < 0 || index >= TxdPoolSize)
                return null;

            int objects = Memory.ReadInt32(pool + 0x0); // CPool::m_pObjects
            int byteMap = Memory.ReadInt32(pool + 0x4); // CPool::m_byteMap
            if (objects == 0 || byteMap == 0)
                return null;

            // tPoolObjectFlags: bit 7 = bEmpty
            byte flags = Memory.ReadByte(byteMap + index);
            if ((flags & 0x80) != 0)
                return null;

            return new TxdDef(objects + index * TxdDef.Size);
        }

        public static TxdDef AddRef(int index) => Wrap(Call_AddRef(index));
        public static int AddTxdSlot(string name) => Call_AddTxdSlot(name);
        public static void Create(int index) => Call_Create(index);
        public static int FindTxdSlot(string name) => Call_FindTxdSlot(name);
        public static bool FinishLoadTxd(int index, IntPtr stream) => Call_FinishLoadTxd(index, stream);
        public static void GameShutdown() => Call_GameShutdown();
        public static int GetNumRefs(int index) => Call_GetNumRefs(index);
        public static int GetTxdName(int index) => Call_GetTxdName(index);
        public static bool LoadTxd(int index, IntPtr stream) => Call_LoadTxdStream(index, stream);
        public static bool LoadTxd(int index, string filename) => Call_LoadTxdFile(index, filename);
        public static void PopCurrentTxd() => Call_PopCurrentTxd();
        public static void PushCurrentTxd() => Call_PushCurrentTxd();
        public static void RemoveRef(int index) => Call_RemoveRef(index);
        public static TxdDef RemoveRefWithoutDelete(int index) => Wrap(Call_RemoveRefWithoutDelete(index));
        public static void RemoveTxd(int index) => Call_RemoveTxd(index);
        public static void RemoveTxdSlot(int index) => Call_RemoveTxdSlot(index);
        public static void SetCurrentTxd(int index) => Call_SetCurrentTxd(index);
        public static void Shutdown() => Call_Shutdown();
        public static bool StartLoadTxd(int index, IntPtr stream) => Call_StartLoadTxd(index, stream);
        public static void Initialise() => Call_Initialise();

        private static TxdDef Wrap(IntPtr ptr) => ptr == IntPtr.Zero ? null : new TxdDef(ptr.ToInt32());
    }
}
