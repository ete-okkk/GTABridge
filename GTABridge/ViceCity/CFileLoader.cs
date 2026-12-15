using System;
using System.Text;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CFileLoader wrapper (Vice City 1.0 EN). All static (cdecl). Size: 0x1 . Addresses verified against plugin-sdk (CFileLoader.h/.cpp). WARNING: most of these methods load files and mutate the world (models, collisions, scene instances). They are not invoked from the tests; only the binding is checked.</summary>
    public static class CFileLoader
    {
        // --- Method addresses (VC 1.0 EN, cdecl) ---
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


        private static IntPtr AllocAscii(string s)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(s ?? string.Empty);
            IntPtr p = Memory.AllocateZeroed((uint)(bytes.Length + 1));
            Memory.WriteByteArray(p.ToInt32(), bytes);
            return p;
        }

        /// <summary>CFileLoader::LoadAtomicFile2Return — 0x48D7C0 (loads a .dff → RpClump*).</summary>
        public static IntPtr LoadAtomicFile2Return(string file) => Memory.CallFunction<_StrPtrFn>(LoadAtomicFile2ReturnAddr)(AllocAscii(file));

        /// <summary>CFileLoader::FindRelatedModelInfoCB — 0x48D810 (callback RpAtomic).</summary>
        public static IntPtr FindRelatedModelInfoCB(IntPtr atomic, IntPtr data) => Memory.CallFunction<_AtomicCbFn>(FindRelatedModelInfoCBAddr)(atomic, data);

        /// <summary>CFileLoader::SetRelatedModelInfoCB — 0x48D690 (RpAtomic callback).</summary>
        public static IntPtr SetRelatedModelInfoCB(IntPtr atomic, IntPtr data) => Memory.CallFunction<_AtomicCbFn>(SetRelatedModelInfoCBAddr)(atomic, data);

        /// <summary>CFileLoader::LoadLevel — 0x48D950.</summary>
        public static void LoadLevel(string filename) => Memory.CallFunction<_StrVoidFn>(LoadLevelAddr)(AllocAscii(filename));

        /// <summary>CFileLoader::LoadCollisionFile — 0x48AAA0.</summary>
        public static void LoadCollisionFile(string filename, byte colId) => Memory.CallFunction<_StrByteVoidFn>(LoadCollisionFileStrAddr)(AllocAscii(filename), colId);

        /// <summary>CFileLoader::LoadCollisionFile (buffer) — 0x48A910.</summary>
        public static bool LoadCollisionFile(IntPtr buf, uint size, byte colId) => Memory.CallFunction<_BufSizeByteBoolFn>(LoadCollisionFileBufAddr)(buf, size, colId);

        /// <summary>CFileLoader::LoadCollisionFileFirstTime — 0x48A7E0.</summary>
        public static bool LoadCollisionFileFirstTime(IntPtr buf, uint size, byte colId) => Memory.CallFunction<_BufSizeByteBoolFn>(LoadCollisionFileFirstTimeAddr)(buf, size, colId);

        /// <summary>CFileLoader::LoadAtomicFile — 0x48D630.</summary>
        public static bool LoadAtomicFile(IntPtr stream, uint id) => Memory.CallFunction<_StreamUIntBoolFn>(LoadAtomicFileAddr)(stream, id);

        /// <summary>CFileLoader::LoadClumpFile — 0x48D710.</summary>
        public static void LoadClumpFile(string filename) => Memory.CallFunction<_StrVoidFn>(LoadClumpFileStrAddr)(AllocAscii(filename));

        /// <summary>CFileLoader::LoadClumpFile (stream) — 0x48D5E0.</summary>
        public static bool LoadClumpFile(IntPtr stream, uint id) => Memory.CallFunction<_StreamUIntBoolFn>(LoadClumpFileStreamAddr)(stream, id);

        /// <summary>CFileLoader::StartLoadClumpFile — 0x48D590.</summary>
        public static bool StartLoadClumpFile(IntPtr stream, uint id) => Memory.CallFunction<_StreamUIntBoolFn>(StartLoadClumpFileAddr)(stream, id);

        /// <summary>CFileLoader::FinishLoadClumpFile — 0x48D540.</summary>
        public static bool FinishLoadClumpFile(IntPtr stream, uint id) => Memory.CallFunction<_StreamUIntBoolFn>(FinishLoadClumpFileAddr)(stream, id);

        /// <summary>CFileLoader::LoadObjectTypes — 0x48C810.</summary>
        public static void LoadObjectTypes(string filename) => Memory.CallFunction<_StrVoidFn>(LoadObjectTypesAddr)(AllocAscii(filename));

        /// <summary>CFileLoader::LoadScene — 0x48B050.</summary>
        public static void LoadScene(string filename) => Memory.CallFunction<_StrVoidFn>(LoadSceneAddr)(AllocAscii(filename));

        /// <summary>CFileLoader::LoadObject — 0x48C530.</summary>
        public static int LoadObject(string line) => Memory.CallFunction<_StrIntFn>(LoadObjectAddr)(AllocAscii(line));

        /// <summary>CFileLoader::LoadTimeObject — 0x48C330.</summary>
        public static int LoadTimeObject(string line) => Memory.CallFunction<_StrIntFn>(LoadTimeObjectAddr)(AllocAscii(line));

        /// <summary>CFileLoader::LoadVehicleObject — 0x48BEA0.</summary>
        public static void LoadVehicleObject(string line) => Memory.CallFunction<_StrVoidFn>(LoadVehicleObjectAddr)(AllocAscii(line));

        /// <summary>CFileLoader::LoadPedObject — 0x48BD80.</summary>
        public static void LoadPedObject(string line) => Memory.CallFunction<_StrVoidFn>(LoadPedObjectAddr)(AllocAscii(line));

        /// <summary>CFileLoader::Load2dEffect — 0x48BA80.</summary>
        public static void Load2dEffect(string line) => Memory.CallFunction<_StrVoidFn>(Load2dEffectAddr)(AllocAscii(line));

        /// <summary>CFileLoader::LoadObjectInstance — 0x48ABB0.</summary>
        public static void LoadObjectInstance(string line) => Memory.CallFunction<_StrVoidFn>(LoadObjectInstanceAddr)(AllocAscii(line));

        /// <summary>CFileLoader::LoadCollisionModel — 0x48A3A0 (native CColModel&amp;).</summary>
        public static void LoadCollisionModel(IntPtr buf, IntPtr model, string modelname)
            => Memory.CallFunction<_BufColModelStrFn>(LoadCollisionModelAddr)(buf, model, AllocAscii(modelname));

        // --- RenderWare texture dictionary helpers (inline in plugin-sdk CFileLoader.h) ---
        private const int RwStreamOpenAddr = 0x6459C0;
        private const int RwStreamCloseAddr = 0x6458F0;
        private const int RwStreamFindChunkAddr = 0x64FAC0;
        private const int RwTexDictionaryCreateAddr = 0x64DCF0;
        private const int RwTexDictionaryDestroyAddr = 0x64DD90;
        private const int RwTexDictionaryStreamReadAddr = 0x61E710;
        private const int RwTexDictionaryStreamWriteAddr = 0x650CD0;
        private const int RwTexDictionaryAddTextureAddr = 0x64E020;
        private const int RwTexDictionaryForAllTexturesAddr = 0x64DE20;

        private const int RwStreamFilename = 2; // rwSTREAMFILENAME
        private const int RwStreamRead = 1;     // rwSTREAMREAD
        private const int RwStreamWrite = 2;    // rwSTREAMWRITE
        private const uint RwIdTexDictionary = 0x16;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _RwStreamOpenFn(int type, int access, [MarshalAs(UnmanagedType.LPStr)] string filename);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _RwStreamCloseFn(IntPtr stream, IntPtr data);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _RwStreamFindChunkFn(IntPtr stream, uint type, IntPtr length, IntPtr version);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _RwVoidPtrFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _RwStreamPtrFn(IntPtr stream);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _RwDictDestroyFn(IntPtr dict);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _RwDictStreamWriteFn(IntPtr dict, IntPtr stream);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _RwDictAddTextureFn(IntPtr dict, IntPtr texture);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _RwDictForAllTexturesFn(IntPtr dict, IntPtr callback, IntPtr data);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _RwTextureCallbackFn(IntPtr texture, IntPtr data);

        private static readonly _RwTextureCallbackFn _moveTextureCallback = MoveTextureCB;
        private static readonly IntPtr _moveTextureCallbackPtr =
            Marshal.GetFunctionPointerForDelegate(_moveTextureCallback);

        private static bool RenderWareReady
        {
            get { return Memory.IsViceCityImage(); }
        }

        private static IntPtr MoveTextureCB(IntPtr texture, IntPtr data)
        {
            if (texture != IntPtr.Zero && data != IntPtr.Zero)
                Memory.CallFunction<_RwDictAddTextureFn>(RwTexDictionaryAddTextureAddr)(data, texture);
            return texture;
        }

        /// <summary>
        /// <c>CFileLoader::LoadTexDictionary(char const*)</c> (inline in plugin-sdk, the same
        /// code as 0x48DA46 in LoadLevel): opens the .txd, finds the RwID_TEXDICTIONARY chunk
        /// (0x16), reads the dictionary and closes the stream. Returns a new empty dictionary
        /// when the file cannot be loaded, or zero for an empty name/without the game.
        /// </summary>
        public static IntPtr LoadTexDictionary(string filename)
        {
            if (string.IsNullOrEmpty(filename) || !RenderWareReady)
                return IntPtr.Zero;
            IntPtr stream = Memory.CallFunction<_RwStreamOpenFn>(RwStreamOpenAddr)(
                RwStreamFilename, RwStreamRead, filename);
            if (stream != IntPtr.Zero)
            {
                int found = Memory.CallFunction<_RwStreamFindChunkFn>(RwStreamFindChunkAddr)(
                    stream, RwIdTexDictionary, IntPtr.Zero, IntPtr.Zero);
                if (found != 0)
                {
                    IntPtr dict = Memory.CallFunction<_RwStreamPtrFn>(RwTexDictionaryStreamReadAddr)(stream);
                    if (dict != IntPtr.Zero)
                    {
                        Memory.CallFunction<_RwStreamCloseFn>(RwStreamCloseAddr)(stream, IntPtr.Zero);
                        return dict;
                    }
                }
                Memory.CallFunction<_RwStreamCloseFn>(RwStreamCloseAddr)(stream, IntPtr.Zero);
            }
            return Memory.CallFunction<_RwVoidPtrFn>(RwTexDictionaryCreateAddr)();
        }

        /// <summary>
        /// <c>CFileLoader::SaveTexDictionary(RwTexDictionary const*, char const*)</c> (inline
        /// in plugin-sdk): writes the dictionary to a .txd file through a RenderWare stream.
        /// </summary>
        public static void SaveTexDictionary(IntPtr dictionary, string filename)
        {
            if (dictionary == IntPtr.Zero || string.IsNullOrEmpty(filename) || !RenderWareReady)
                return;
            IntPtr stream = Memory.CallFunction<_RwStreamOpenFn>(RwStreamOpenAddr)(
                RwStreamFilename, RwStreamWrite, filename);
            if (stream == IntPtr.Zero)
                return;
            Memory.CallFunction<_RwDictStreamWriteFn>(RwTexDictionaryStreamWriteAddr)(dictionary, stream);
            Memory.CallFunction<_RwStreamCloseFn>(RwStreamCloseAddr)(stream, IntPtr.Zero);
        }

        /// <summary><c>RwTexDictionaryDestroy</c> (0x64DD90): frees a texture dictionary created by <see cref="LoadTexDictionary"/>.</summary>
        public static void DestroyTexDictionary(IntPtr dictionary)
        {
            if (dictionary == IntPtr.Zero || !RenderWareReady)
                return;
            Memory.CallFunction<_RwDictDestroyFn>(RwTexDictionaryDestroyAddr)(dictionary);
        }

        /// <summary>
        /// <c>CFileLoader::AddTexDictionaries(RwTexDictionary* dst, RwTexDictionary* src)</c>:
        /// moves every texture of <paramref name="src"/> into <paramref name="dst"/> using
        /// <c>RwTexDictionaryForAllTextures</c> and <c>RwTexDictionaryAddTexture</c>.
        /// </summary>
        public static void AddTexDictionaries(IntPtr dst, IntPtr src)
        {
            if (dst == IntPtr.Zero || src == IntPtr.Zero || !RenderWareReady)
                return;
            Memory.CallFunction<_RwDictForAllTexturesFn>(RwTexDictionaryForAllTexturesAddr)(
                src, _moveTextureCallbackPtr, dst);
        }
    }
}
