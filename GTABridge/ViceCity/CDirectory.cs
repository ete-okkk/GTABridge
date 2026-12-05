using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CDirectory wrapper (Vice City 1.0 EN). Size: <b>0xC</b>.
    /// Direcciones verificadas contra plugin-sdk (CDirectory.h/.cpp).
    /// </summary>
    public class CDirectory
    {
        public const uint _Size = 0xC;

        public int BaseAddress;

        public CDirectory(IntPtr address) => BaseAddress = address.ToInt32();
        public CDirectory(int address) => BaseAddress = address;

        /// <summary>Entrada de un fichero de directorio (VC 1.0 EN). Size: <b>0x20</b>.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public unsafe struct DirectoryInfo
        {
            public const uint _Size = 0x20;

            public uint Offset;             // 0x0
            public uint Size;               // 0x4
            public fixed byte Name[24];     // 0x8 (char[24])

            /// <summary>Nombre como cadena ASCII (termina en NUL).</summary>
            public string NameString
            {
                get
                {
                    fixed (byte* p = Name)
                    {
                        int len = 0;
                        while (len < 24 && p[len] != 0) len++;
                        return System.Text.Encoding.ASCII.GetString(p, len);
                    }
                }
            }
        }

        /// <summary>Puntero al array de entradas (DirectoryInfo*).</summary>
        public IntPtr Entries
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + 0x0, value.ToInt32());
        }

        /// <summary>Capacidad del array de entradas.</summary>
        public uint Capacity
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + 0x4);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + 0x4, value);
        }

        /// <summary>Número de entradas usadas.</summary>
        public uint NumEntries
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + 0x8);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + 0x8, value);
        }

        /// <summary>Entrada por índice.</summary>
        public DirectoryInfo GetEntry(int i)
            => Memory.ReadStruct<DirectoryInfo>(Entries.ToInt32() + i * (int)DirectoryInfo._Size);

        // --- Métodos (VC 1.0 EN) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIntVoidFn(IntPtr _this, int capacity);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisPtrVoidFn(IntPtr _this, IntPtr entry);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _FindItemFn(IntPtr _this, IntPtr name, IntPtr outOffset, IntPtr outSize);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisStrVoidFn(IntPtr _this, IntPtr filename);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisStrBoolFn(IntPtr _this, IntPtr filename);

        private static readonly _ThisIntVoidFn _Ctor = Memory.CallFunction<_ThisIntVoidFn>(0x487430);
        private static readonly _ThisPtrVoidFn _AddItem = Memory.CallFunction<_ThisPtrVoidFn>(0x4873F0);
        private static readonly _FindItemFn _FindItem = Memory.CallFunction<_FindItemFn>(0x487220);
        private static readonly _ThisStrVoidFn _ReadDirFile = Memory.CallFunction<_ThisStrVoidFn>(0x487370);
        private static readonly _ThisStrBoolFn _WriteDirFile = Memory.CallFunction<_ThisStrBoolFn>(0x487320);

        private static readonly IntPtr _nameBuffer = Memory.AllocateZeroed(64);

        /// <summary>CDirectory::CDirectory — 0x487430.</summary>
        public void Construct(int capacity) => _Ctor((IntPtr)BaseAddress, capacity);

        /// <summary>CDirectory::AddItem — 0x4873F0 (copia una entrada al array).</summary>
        public void AddItem(IntPtr entry) => _AddItem((IntPtr)BaseAddress, entry);

        /// <summary>CDirectory::FindItem — 0x487220 (buffer de nombre persistente, regla 10).</summary>
        public bool FindItem(string name, out uint outOffset, out uint outSize)
        {
            byte[] bytes = System.Text.Encoding.ASCII.GetBytes(name ?? string.Empty);
            if (bytes.Length > 62) Array.Resize(ref bytes, 62);
            Memory.WriteByteArray(_nameBuffer.ToInt32(), bytes);
            Memory.WriteByte(_nameBuffer.ToInt32() + bytes.Length, 0);

            IntPtr pOff = Memory.AllocateZeroed(4);
            IntPtr pSize = Memory.AllocateZeroed(4);
            bool ok = _FindItem((IntPtr)BaseAddress, _nameBuffer, pOff, pSize);
            outOffset = (uint)Memory.ReadInt32(pOff.ToInt32());
            outSize = (uint)Memory.ReadInt32(pSize.ToInt32());
            return ok;
        }

        /// <summary>CDirectory::ReadDirFile — 0x487370.</summary>
        public void ReadDirFile(string filename)
        {
            IntPtr p = Memory.AllocateZeroed((uint)((filename ?? string.Empty).Length + 1));
            Memory.WriteByteArray(p.ToInt32(), System.Text.Encoding.ASCII.GetBytes(filename ?? string.Empty));
            _ReadDirFile((IntPtr)BaseAddress, p);
        }

        /// <summary>CDirectory::WriteDirFile — 0x487320.</summary>
        public bool WriteDirFile(string filename)
        {
            IntPtr p = Memory.AllocateZeroed((uint)((filename ?? string.Empty).Length + 1));
            Memory.WriteByteArray(p.ToInt32(), System.Text.Encoding.ASCII.GetBytes(filename ?? string.Empty));
            return _WriteDirFile((IntPtr)BaseAddress, p);
        }
    }
}
