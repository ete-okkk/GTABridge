using System;
using System.Text;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CFileLoader wrapper (Vice City 1.0 EN). Todo estático (cdecl). Size: <b>0x1</b>.
    /// Direcciones verificadas contra plugin-sdk (CFileLoader.h/.cpp).
    /// <para>
    /// AVISO: la mayoría de estos métodos cargan ficheros y mutan el mundo (modelos, colisiones,
    /// instancias de escena). No se invocan desde los tests; sólo se comprueba el enlace.
    /// </para>
    /// </summary>
    public static class CFileLoader
    {
        // --- Direcciones de métodos (VC 1.0 EN, cdecl) ---
        private const int LoadAtomicFile2ReturnAddr = 0x48D7C0;
        private const int FindRelatedModelInfoCBAddr = 0x48D810;
        private const int SetRelatedModelInfoCBAddr = 0x48D690;
        private const int LoadLevelAddr = 0x48D950;
        private const int LoadCollisionFileStrAddr = 0x48AAA0;
        private const int LoadCollisionFileBufAddr = 0x48A910;
        private const int LoadCollisionFileFirstTimeAddr = 0x48A7E0;
        private const int LoadAtomicFileAddr = 0x48D630;
        private const int LoadClumpFileStrAddr = 0x48D710;
        private const int LoadClumpFileStreamAddr = 0x48D5E0;
        private const int StartLoadClumpFileAddr = 0x48D590;
        private const int FinishLoadClumpFileAddr = 0x48D540;
        private const int LoadObjectTypesAddr = 0x48C810;
        private const int LoadSceneAddr = 0x48B050;
        private const int LoadObjectAddr = 0x48C530;
        private const int LoadTimeObjectAddr = 0x48C330;
        private const int LoadVehicleObjectAddr = 0x48BEA0;
        private const int LoadPedObjectAddr = 0x48BD80;
        private const int Load2dEffectAddr = 0x48BA80;
        private const int LoadObjectInstanceAddr = 0x48ABB0;
        private const int LoadCollisionModelAddr = 0x48A3A0;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _StrPtrFn(IntPtr s);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _AtomicCbFn(IntPtr atomic, IntPtr data);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _StrVoidFn(IntPtr s);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _StrByteVoidFn(IntPtr s, byte colId);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _StrIntFn(IntPtr s);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _BufSizeByteBoolFn(IntPtr buf, uint size, byte colId);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _StreamUIntBoolFn(IntPtr stream, uint id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _BufColModelStrFn(IntPtr buf, IntPtr model, IntPtr modelname);

        private static readonly _StrPtrFn _LoadAtomicFile2Return = Memory.CallFunction<_StrPtrFn>(LoadAtomicFile2ReturnAddr);
        private static readonly _AtomicCbFn _FindRelatedModelInfoCB = Memory.CallFunction<_AtomicCbFn>(FindRelatedModelInfoCBAddr);
        private static readonly _AtomicCbFn _SetRelatedModelInfoCB = Memory.CallFunction<_AtomicCbFn>(SetRelatedModelInfoCBAddr);
        private static readonly _StrVoidFn _LoadLevel = Memory.CallFunction<_StrVoidFn>(LoadLevelAddr);
        private static readonly _StrByteVoidFn _LoadCollisionFileStr = Memory.CallFunction<_StrByteVoidFn>(LoadCollisionFileStrAddr);
        private static readonly _BufSizeByteBoolFn _LoadCollisionFileBuf = Memory.CallFunction<_BufSizeByteBoolFn>(LoadCollisionFileBufAddr);
        private static readonly _BufSizeByteBoolFn _LoadCollisionFileFirstTime = Memory.CallFunction<_BufSizeByteBoolFn>(LoadCollisionFileFirstTimeAddr);
        private static readonly _StreamUIntBoolFn _LoadAtomicFile = Memory.CallFunction<_StreamUIntBoolFn>(LoadAtomicFileAddr);
        private static readonly _StrVoidFn _LoadClumpFileStr = Memory.CallFunction<_StrVoidFn>(LoadClumpFileStrAddr);
        private static readonly _StreamUIntBoolFn _LoadClumpFileStream = Memory.CallFunction<_StreamUIntBoolFn>(LoadClumpFileStreamAddr);
        private static readonly _StreamUIntBoolFn _StartLoadClumpFile = Memory.CallFunction<_StreamUIntBoolFn>(StartLoadClumpFileAddr);
        private static readonly _StreamUIntBoolFn _FinishLoadClumpFile = Memory.CallFunction<_StreamUIntBoolFn>(FinishLoadClumpFileAddr);
        private static readonly _StrVoidFn _LoadObjectTypes = Memory.CallFunction<_StrVoidFn>(LoadObjectTypesAddr);
        private static readonly _StrVoidFn _LoadScene = Memory.CallFunction<_StrVoidFn>(LoadSceneAddr);
        private static readonly _StrIntFn _LoadObject = Memory.CallFunction<_StrIntFn>(LoadObjectAddr);
        private static readonly _StrIntFn _LoadTimeObject = Memory.CallFunction<_StrIntFn>(LoadTimeObjectAddr);
        private static readonly _StrVoidFn _LoadVehicleObject = Memory.CallFunction<_StrVoidFn>(LoadVehicleObjectAddr);
        private static readonly _StrVoidFn _LoadPedObject = Memory.CallFunction<_StrVoidFn>(LoadPedObjectAddr);
        private static readonly _StrVoidFn _Load2dEffect = Memory.CallFunction<_StrVoidFn>(Load2dEffectAddr);
        private static readonly _StrVoidFn _LoadObjectInstance = Memory.CallFunction<_StrVoidFn>(LoadObjectInstanceAddr);
        private static readonly _BufColModelStrFn _LoadCollisionModel = Memory.CallFunction<_BufColModelStrFn>(LoadCollisionModelAddr);

        private static IntPtr AllocAscii(string s)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(s ?? string.Empty);
            IntPtr p = Memory.AllocateZeroed((uint)(bytes.Length + 1));
            Memory.WriteByteArray(p.ToInt32(), bytes);
            return p;
        }

        /// <summary>CFileLoader::LoadAtomicFile2Return — 0x48D7C0 (carga un .dff → RpClump*).</summary>
        public static IntPtr LoadAtomicFile2Return(string file) => _LoadAtomicFile2Return(AllocAscii(file));

        /// <summary>CFileLoader::FindRelatedModelInfoCB — 0x48D810 (callback RpAtomic).</summary>
        public static IntPtr FindRelatedModelInfoCB(IntPtr atomic, IntPtr data) => _FindRelatedModelInfoCB(atomic, data);

        /// <summary>CFileLoader::SetRelatedModelInfoCB — 0x48D690 (callback RpAtomic).</summary>
        public static IntPtr SetRelatedModelInfoCB(IntPtr atomic, IntPtr data) => _SetRelatedModelInfoCB(atomic, data);

        /// <summary>CFileLoader::LoadLevel — 0x48D950.</summary>
        public static void LoadLevel(string filename) => _LoadLevel(AllocAscii(filename));

        /// <summary>CFileLoader::LoadCollisionFile — 0x48AAA0.</summary>
        public static void LoadCollisionFile(string filename, byte colId) => _LoadCollisionFileStr(AllocAscii(filename), colId);

        /// <summary>CFileLoader::LoadCollisionFile (buffer) — 0x48A910.</summary>
        public static bool LoadCollisionFile(IntPtr buf, uint size, byte colId) => _LoadCollisionFileBuf(buf, size, colId);

        /// <summary>CFileLoader::LoadCollisionFileFirstTime — 0x48A7E0.</summary>
        public static bool LoadCollisionFileFirstTime(IntPtr buf, uint size, byte colId) => _LoadCollisionFileFirstTime(buf, size, colId);

        /// <summary>CFileLoader::LoadAtomicFile — 0x48D630.</summary>
        public static bool LoadAtomicFile(IntPtr stream, uint id) => _LoadAtomicFile(stream, id);

        /// <summary>CFileLoader::LoadClumpFile — 0x48D710.</summary>
        public static void LoadClumpFile(string filename) => _LoadClumpFileStr(AllocAscii(filename));

        /// <summary>CFileLoader::LoadClumpFile (stream) — 0x48D5E0.</summary>
        public static bool LoadClumpFile(IntPtr stream, uint id) => _LoadClumpFileStream(stream, id);

        /// <summary>CFileLoader::StartLoadClumpFile — 0x48D590.</summary>
        public static bool StartLoadClumpFile(IntPtr stream, uint id) => _StartLoadClumpFile(stream, id);

        /// <summary>CFileLoader::FinishLoadClumpFile — 0x48D540.</summary>
        public static bool FinishLoadClumpFile(IntPtr stream, uint id) => _FinishLoadClumpFile(stream, id);

        /// <summary>CFileLoader::LoadObjectTypes — 0x48C810.</summary>
        public static void LoadObjectTypes(string filename) => _LoadObjectTypes(AllocAscii(filename));

        /// <summary>CFileLoader::LoadScene — 0x48B050.</summary>
        public static void LoadScene(string filename) => _LoadScene(AllocAscii(filename));

        /// <summary>CFileLoader::LoadObject — 0x48C530.</summary>
        public static int LoadObject(string line) => _LoadObject(AllocAscii(line));

        /// <summary>CFileLoader::LoadTimeObject — 0x48C330.</summary>
        public static int LoadTimeObject(string line) => _LoadTimeObject(AllocAscii(line));

        /// <summary>CFileLoader::LoadVehicleObject — 0x48BEA0.</summary>
        public static void LoadVehicleObject(string line) => _LoadVehicleObject(AllocAscii(line));

        /// <summary>CFileLoader::LoadPedObject — 0x48BD80.</summary>
        public static void LoadPedObject(string line) => _LoadPedObject(AllocAscii(line));

        /// <summary>CFileLoader::Load2dEffect — 0x48BA80.</summary>
        public static void Load2dEffect(string line) => _Load2dEffect(AllocAscii(line));

        /// <summary>CFileLoader::LoadObjectInstance — 0x48ABB0.</summary>
        public static void LoadObjectInstance(string line) => _LoadObjectInstance(AllocAscii(line));

        /// <summary>CFileLoader::LoadCollisionModel — 0x48A3A0 (CColModel&amp; nativo).</summary>
        public static void LoadCollisionModel(IntPtr buf, IntPtr model, string modelname)
            => _LoadCollisionModel(buf, model, AllocAscii(modelname));
    }
}
