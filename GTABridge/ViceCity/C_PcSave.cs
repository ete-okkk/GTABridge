using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Estado de una ranura de guardado (plugin-sdk eSaveSlot).</summary>
    public enum eSaveSlot : byte
    {
        SLOT_OK = 0,
        SLOT_EMPTY = 1,
        SLOT_CORRUPTED = 2
    }

    /// <summary>Código de error de guardado (plugin-sdk eSaveStatus).</summary>
    public enum eSaveStatus : uint
    {
        SAVESTATUS_SUCCESSFUL = 0,
        SAVESTATUS_ERR_SAVE_CREATE = 1,
        SAVESTATUS_ERR_SAVE_WRITE = 2,
        SAVESTATUS_ERR_SAVE_CLOSE = 3,
        SAVESTATUS_ERR_LOAD_OPEN = 4,
        SAVESTATUS_ERR_LOAD_READ = 5,
        SAVESTATUS_ERR_LOAD_CLOSE = 6,
        SAVESTATUS_ERR_DATA_INVALID = 7,
        SAVESTATUS_DELETEFAILED8 = 8,
        SAVESTATUS_DELETEFAILED9 = 9,
        SAVESTATUS_DELETEFAILED10 = 10
    }

    /// <summary>
    /// C_PcSave wrapper (Vice City 1.0 EN). Size: <b>0x4</b>.
    /// Singleton global <c>PcSaveHelper</c> @ 0x9753C4.
    /// Direcciones verificadas contra plugin-sdk (C_PcSave.h/.cpp).
    /// </summary>
    public class C_PcSave
    {
        public const uint _Size = 0x4;

        /// <summary>Dirección del singleton global <c>PcSaveHelper</c>.</summary>
        public const int InstanceAddress = 0x9753C4;

        public int BaseAddress;

        public C_PcSave(IntPtr address) => BaseAddress = address.ToInt32();
        public C_PcSave(int address) => BaseAddress = address;

        /// <summary>Singleton global <c>PcSaveHelper</c>.</summary>
        public static C_PcSave Instance => new C_PcSave(InstanceAddress);

        /// <summary>Último código de error de guardado/carga.</summary>
        public eSaveStatus ErrorCode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eSaveStatus)Memory.ReadUInt32(BaseAddress + 0x0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + 0x0, (uint)value);
        }

        // --- Métodos (VC 1.0 EN) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisIntBoolFn(IntPtr _this, int slot);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _SaveRoutineFn(IntPtr _this, int file, IntPtr data, uint size);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate byte _ThisIntByteFn(IntPtr _this, int slot);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _StrVoidFn(IntPtr path);

        private static readonly _ThisIntBoolFn _DeleteSlot = Memory.CallFunction<_ThisIntBoolFn>(0x61D430);
        private static readonly _SaveRoutineFn _PcClassSaveRoutine = Memory.CallFunction<_SaveRoutineFn>(0x61D7A0);
        private static readonly _ThisVoidFn _PopulateSlotInfo = Memory.CallFunction<_ThisVoidFn>(0x61D4A0);
        private static readonly _ThisIntByteFn _SaveSlot = Memory.CallFunction<_ThisIntByteFn>(0x61D8B0);
        private static readonly _StrVoidFn _SetSaveDirectory = Memory.CallFunction<_StrVoidFn>(0x61D930);

        /// <summary>C_PcSave::DeleteSlot — 0x61D430 (side-effects: borra un fichero de guardado).</summary>
        public bool DeleteSlot(int slot) => _DeleteSlot((IntPtr)BaseAddress, slot);

        /// <summary>C_PcSave::PcClassSaveRoutine — 0x61D7A0.</summary>
        public bool PcClassSaveRoutine(int file, IntPtr data, uint size)
            => _PcClassSaveRoutine((IntPtr)BaseAddress, file, data, size);

        /// <summary>C_PcSave::PopulateSlotInfo — 0x61D4A0 (side-effects).</summary>
        public void PopulateSlotInfo() => _PopulateSlotInfo((IntPtr)BaseAddress);

        /// <summary>C_PcSave::SaveSlot — 0x61D8B0 (side-effects: escribe un guardado).</summary>
        public eSaveSlot SaveSlot(int slot) => (eSaveSlot)_SaveSlot((IntPtr)BaseAddress, slot);

        /// <summary>C_PcSave::SetSaveDirectory — 0x61D930 (cdecl, estático).</summary>
        public static void SetSaveDirectory(string path)
        {
            byte[] bytes = System.Text.Encoding.ASCII.GetBytes(path ?? string.Empty);
            IntPtr p = Memory.AllocateZeroed((uint)(bytes.Length + 1));
            Memory.WriteByteArray(p.ToInt32(), bytes);
            _SetSaveDirectory(p);
        }
    }
}
