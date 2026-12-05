using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CTxdStore wrapper (Vice City 1.0 EN). Solo miembros estáticos (cdecl).
    /// Direcciones verificadas contra plugin-sdk (CTxdStore.h/.cpp).
    ///
    /// ms_pTxdPool SÍ es una variable puntero (la global está en 0x9B6A4C):
    /// su valor (un CPool&lt;TxdDef&gt;*) se lee con ReadInt32.
    /// </summary>
    public static class CTxdStore
    {
        /// <summary>Dirección de la variable global CPool&lt;TxdDef&gt;* ms_pTxdPool.</summary>
        public const int TxdPoolPointerAddress = 0x9B6A4C;

        // --- Direcciones de métodos (VC 1.0 EN, cdecl) ---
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

        private static readonly _IPtrFn Call_AddRef = Memory.CallFunction<_IPtrFn>(AddRefAddr);
        private static readonly _StrFn Call_AddTxdSlot = Memory.CallFunction<_StrFn>(AddTxdSlotAddr);
        private static readonly _IVoidFn Call_Create = Memory.CallFunction<_IVoidFn>(CreateAddr);
        private static readonly _StrFn Call_FindTxdSlot = Memory.CallFunction<_StrFn>(FindTxdSlotAddr);
        private static readonly _IStreamBoolFn Call_FinishLoadTxd = Memory.CallFunction<_IStreamBoolFn>(FinishLoadTxdAddr);
        private static readonly _VoidFn Call_GameShutdown = Memory.CallFunction<_VoidFn>(GameShutdownAddr);
        private static readonly _IFn Call_GetNumRefs = Memory.CallFunction<_IFn>(GetNumRefsAddr);
        private static readonly _IFn Call_GetTxdName = Memory.CallFunction<_IFn>(GetTxdNameAddr);
        private static readonly _IStreamBoolFn Call_LoadTxdStream = Memory.CallFunction<_IStreamBoolFn>(LoadTxdStreamAddr);
        private static readonly _IStrBoolFn Call_LoadTxdFile = Memory.CallFunction<_IStrBoolFn>(LoadTxdFileAddr);
        private static readonly _VoidFn Call_PopCurrentTxd = Memory.CallFunction<_VoidFn>(PopCurrentTxdAddr);
        private static readonly _VoidFn Call_PushCurrentTxd = Memory.CallFunction<_VoidFn>(PushCurrentTxdAddr);
        private static readonly _IVoidFn Call_RemoveRef = Memory.CallFunction<_IVoidFn>(RemoveRefAddr);
        private static readonly _IPtrFn Call_RemoveRefWithoutDelete = Memory.CallFunction<_IPtrFn>(RemoveRefWithoutDeleteAddr);
        private static readonly _IVoidFn Call_RemoveTxd = Memory.CallFunction<_IVoidFn>(RemoveTxdAddr);
        private static readonly _IVoidFn Call_RemoveTxdSlot = Memory.CallFunction<_IVoidFn>(RemoveTxdSlotAddr);
        private static readonly _IVoidFn Call_SetCurrentTxd = Memory.CallFunction<_IVoidFn>(SetCurrentTxdAddr);
        private static readonly _VoidFn Call_Shutdown = Memory.CallFunction<_VoidFn>(ShutdownAddr);
        private static readonly _IStreamBoolFn Call_StartLoadTxd = Memory.CallFunction<_IStreamBoolFn>(StartLoadTxdAddr);
        private static readonly _VoidFn Call_Initialise = Memory.CallFunction<_VoidFn>(InitialiseAddr);

        /// <summary>Dirección del CPool&lt;TxdDef&gt; (valor de ms_pTxdPool), o 0 si no inicializado.</summary>
        public static int TxdPoolAddress => Memory.ReadInt32(TxdPoolPointerAddress);

        /// <summary>Tamaño del pool (CPool::m_nSize, offset 0x8).</summary>
        public static int TxdPoolSize
        {
            get
            {
                int pool = TxdPoolAddress;
                return pool == 0 ? 0 : Memory.ReadInt32(pool + 0x8);
            }
        }

        /// <summary>Obtiene el TxdDef de un slot del pool (o null si libre/inválido).</summary>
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
