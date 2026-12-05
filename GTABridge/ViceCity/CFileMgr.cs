using System;
using System.Text;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CFileMgr wrapper (Vice City 1.0 EN). Todo estático (cdecl). Size: <b>0x1</b>.
    /// Direcciones verificadas contra plugin-sdk (CFileMgr.h/.cpp).
    /// <para><c>FILESTREAM</c> es un <c>int</c> (handle del CRT interno del juego).</para>
    /// </summary>
    public static class CFileMgr
    {
        // --- Globales (buffers de 128 bytes; ver CFileMgr.h) ---
        public const int DirNameAddress = 0x7F9C18;     // char ms_dirName[128]
        public const int RootDirNameAddress = 0x68BD50; // char ms_rootDirName[128]

        /// <summary>Directorio de trabajo actual del juego.</summary>
        public static string DirName => Memory.ReadString(DirNameAddress, 128);

        /// <summary>Directorio raíz del juego.</summary>
        public static string RootDirName => Memory.ReadString(RootDirNameAddress, 128);

        // --- Direcciones de métodos (VC 1.0 EN, cdecl) ---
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

        private static readonly _IntFn _GetErrorReadWrite = Memory.CallFunction<_IntFn>(GetErrorReadWriteAddr);
        private static readonly _IntFn _CloseFile = Memory.CallFunction<_IntFn>(CloseFileAddr);
        private static readonly _ReadLineFn _ReadLine = Memory.CallFunction<_ReadLineFn>(ReadLineAddr);
        private static readonly _SeekFn _Seek = Memory.CallFunction<_SeekFn>(SeekAddr);
        private static readonly _ReadWriteFn _Write = Memory.CallFunction<_ReadWriteFn>(WriteAddr);
        private static readonly _ReadWriteFn _Read = Memory.CallFunction<_ReadWriteFn>(ReadAddr);
        private static readonly _OpenFn _OpenFileForWriting = Memory.CallFunction<_OpenFn>(OpenFileForWritingAddr);
        private static readonly _OpenModeFn _OpenFile = Memory.CallFunction<_OpenModeFn>(OpenFileAddr);
        private static readonly _LoadFileFn _LoadFile = Memory.CallFunction<_LoadFileFn>(LoadFileAddr);
        private static readonly _VoidFn _SetDirMyDocuments = Memory.CallFunction<_VoidFn>(SetDirMyDocumentsAddr);
        private static readonly _StrFn _SetDir = Memory.CallFunction<_StrFn>(SetDirAddr);
        private static readonly _StrFn _ChangeDir = Memory.CallFunction<_StrFn>(ChangeDirAddr);
        private static readonly _VoidFn _Initialise = Memory.CallFunction<_VoidFn>(InitialiseAddr);

        /// <summary>
        /// Buffer nativo persistente con la cadena ASCII <paramref name="s"/> terminada en NUL.
        /// Se usa para las funciones del juego que guardan el puntero (regla 10). Se asigna por
        /// llamada (operaciones de fichero poco frecuentes).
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

        /// <summary>CFileMgr::ReadLine — 0x48DEB0 (buffer nativo).</summary>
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

        /// <summary>CFileMgr::LoadFile — 0x48DFB0 (lee un fichero completo en un buffer nativo).</summary>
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
