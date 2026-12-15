using System;
using System.Text;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CFileMgr wrapper (Vice City 1.0 EN). Everything is static (cdecl). Size: <b>0x1</b>.
    /// Addresses verified against plugin-sdk (CFileMgr.h/.cpp).
    /// <para><c>FILESTREAM</c> is an <c>int</c> (the game's internal CRT handle).</para>
    /// </summary>
    public static class CFileMgr
    {
        // --- Globals (128-byte buffers; see CFileMgr.h) ---
        public const int DirNameAddress = 0x7F9C18;     // char ms_dirName[128]
        public const int RootDirNameAddress = 0x68BD50; // char ms_rootDirName[128]

        /// <summary>Current working directory of the game.</summary>
        public static string DirName => Memory.ReadString(DirNameAddress, 128);

        /// <summary>Game root directory.</summary>
        public static string RootDirName => Memory.ReadString(RootDirNameAddress, 128);

        // --- Method addresses (VC 1.0 EN, cdecl) ---
        private const int GetErrorReadWriteAddr = 0x48DE90;
        private const int CloseFileAddr = 0x48DEA0;
        private const int ReadLineAddr = 0x48DEB0;
        private const int SeekAddr = 0x48DEE0;
        private const int WriteAddr = 0x48DF30;
        private const int ReadAddr = 0x48DF50;
        private const int OpenFileForWritingAddr = 0x48DF70;
        private const int OpenFileAddr = 0x48DF90;
        private const int LoadFileAddr = 0x48DFB0;
        private const int SetDirMyDocumentsAddr = 0x48E020;
        private const int SetDirAddr = 0x48E030;
        private const int ChangeDirAddr = 0x48E090;
        private const int InitialiseAddr = 0x48E100;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _IntFn(int fileHandle);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _OpenFn(IntPtr filepath);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _OpenModeFn(IntPtr filepath, IntPtr mode);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _LoadFileFn(IntPtr filepath, IntPtr buffer, int size, IntPtr mode);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int _ReadWriteFn(int fileHandle, IntPtr buffer, int size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ReadLineFn(int fileHandle, IntPtr buffer, int maxSize);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _SeekFn(int fileHandle, int offset, int origin);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _StrFn(IntPtr dir);

        private static _IntFn _GetErrorReadWriteStorage;
        private static _IntFn _GetErrorReadWrite =>
            _GetErrorReadWriteStorage ?? (_GetErrorReadWriteStorage = Memory.CallFunction<_IntFn>(GetErrorReadWriteAddr));
        private static _IntFn _CloseFileStorage;
        private static _IntFn _CloseFile =>
            _CloseFileStorage ?? (_CloseFileStorage = Memory.CallFunction<_IntFn>(CloseFileAddr));
        private static _ReadLineFn _ReadLineStorage;
        private static _ReadLineFn _ReadLine =>
            _ReadLineStorage ?? (_ReadLineStorage = Memory.CallFunction<_ReadLineFn>(ReadLineAddr));
        private static _SeekFn _SeekStorage;
        private static _SeekFn _Seek =>
            _SeekStorage ?? (_SeekStorage = Memory.CallFunction<_SeekFn>(SeekAddr));
        private static _ReadWriteFn _WriteStorage;
        private static _ReadWriteFn _Write =>
            _WriteStorage ?? (_WriteStorage = Memory.CallFunction<_ReadWriteFn>(WriteAddr));
        private static _ReadWriteFn _ReadStorage;
        private static _ReadWriteFn _Read =>
            _ReadStorage ?? (_ReadStorage = Memory.CallFunction<_ReadWriteFn>(ReadAddr));
        private static _OpenFn _OpenFileForWritingStorage;
        private static _OpenFn _OpenFileForWriting =>
            _OpenFileForWritingStorage ?? (_OpenFileForWritingStorage = Memory.CallFunction<_OpenFn>(OpenFileForWritingAddr));
        private static _OpenModeFn _OpenFileStorage;
        private static _OpenModeFn _OpenFile =>
            _OpenFileStorage ?? (_OpenFileStorage = Memory.CallFunction<_OpenModeFn>(OpenFileAddr));
        private static _LoadFileFn _LoadFileStorage;
        private static _LoadFileFn _LoadFile =>
            _LoadFileStorage ?? (_LoadFileStorage = Memory.CallFunction<_LoadFileFn>(LoadFileAddr));
        private static _VoidFn _SetDirMyDocumentsStorage;
        private static _VoidFn _SetDirMyDocuments =>
            _SetDirMyDocumentsStorage ?? (_SetDirMyDocumentsStorage = Memory.CallFunction<_VoidFn>(SetDirMyDocumentsAddr));
        private static _StrFn _SetDirStorage;
        private static _StrFn _SetDir =>
            _SetDirStorage ?? (_SetDirStorage = Memory.CallFunction<_StrFn>(SetDirAddr));
        private static _StrFn _ChangeDirStorage;
        private static _StrFn _ChangeDir =>
            _ChangeDirStorage ?? (_ChangeDirStorage = Memory.CallFunction<_StrFn>(ChangeDirAddr));
        private static _VoidFn _InitialiseStorage;
        private static _VoidFn _Initialise =>
            _InitialiseStorage ?? (_InitialiseStorage = Memory.CallFunction<_VoidFn>(InitialiseAddr));

        /// <summary>
        /// Persistent native buffer with the NUL-terminated ASCII string <paramref name="s"/>.
        /// Used for game functions that store the pointer (rule 10). Allocated per
        /// call (file operations are infrequent).
        /// </summary>
        private static IntPtr AllocAscii(string s)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(s ?? string.Empty);
            IntPtr p = Memory.AllocateZeroed((uint)(bytes.Length + 1));
            Memory.WriteByteArray(p.ToInt32(), bytes);
            return p;
        }

        /// <summary>CFileMgr::GetErrorReadWrite — 0x48DE90.</summary>
        public static int GetErrorReadWrite(int fileHandle) => _GetErrorReadWrite(fileHandle);

        /// <summary>CFileMgr::CloseFile — 0x48DEA0.</summary>
        public static int CloseFile(int fileHandle) => _CloseFile(fileHandle);

        /// <summary>CFileMgr::ReadLine — 0x48DEB0 (native buffer).</summary>
        public static bool ReadLine(int fileHandle, IntPtr buffer, int maxSize) => _ReadLine(fileHandle, buffer, maxSize);

        /// <summary>CFileMgr::Seek — 0x48DEE0.</summary>
        public static bool Seek(int fileHandle, int offset, int origin) => _Seek(fileHandle, offset, origin);

        /// <summary>CFileMgr::Write — 0x48DF30.</summary>
        public static int Write(int fileHandle, IntPtr buffer, int size) => _Write(fileHandle, buffer, size);

        /// <summary>CFileMgr::Read — 0x48DF50.</summary>
        public static int Read(int fileHandle, IntPtr buffer, int size) => _Read(fileHandle, buffer, size);

        /// <summary>CFileMgr::OpenFileForWriting — 0x48DF70.</summary>
        public static int OpenFileForWriting(string filepath) => _OpenFileForWriting(AllocAscii(filepath));

        /// <summary>CFileMgr::OpenFile — 0x48DF90.</summary>
        public static int OpenFile(string filepath, string mode) => _OpenFile(AllocAscii(filepath), AllocAscii(mode));

        /// <summary>CFileMgr::LoadFile — 0x48DFB0 (reads a whole file into a native buffer).</summary>
        public static int LoadFile(string filepath, IntPtr buffer, int size, string mode)
            => _LoadFile(AllocAscii(filepath), buffer, size, AllocAscii(mode));

        /// <summary>CFileMgr::SetDirMyDocuments — 0x48E020.</summary>
        public static void SetDirMyDocuments() => _SetDirMyDocuments();

        /// <summary>CFileMgr::SetDir — 0x48E030.</summary>
        public static void SetDir(string dir) => _SetDir(AllocAscii(dir));

        /// <summary>CFileMgr::ChangeDir — 0x48E090.</summary>
        public static void ChangeDir(string dir) => _ChangeDir(AllocAscii(dir));

        /// <summary>CFileMgr::Initialise — 0x48E100.</summary>
        public static void Initialise() => _Initialise();
    }
}
