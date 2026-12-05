using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CMovie wrapper (Vice City 1.0 EN). Size: <b>0x24</b>.
    /// Comando del editor de escenas. Direcciones verificadas contra plugin-sdk (CMovie.h/.cpp).
    /// </summary>
    public class CMovie
    {
        public const int _Size = 0x24;

        public int BaseAddress;
        public CMovie(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CMovie(int a) { BaseAddress = a; }

        public int CurrentMovieCommand { get => Memory.ReadInt32(BaseAddress + 0x0); set => Memory.WriteInt32(BaseAddress + 0x0, value); }
        public CVector CurrentPosition { get => Memory.ReadVector(BaseAddress + 0x4); set => Memory.WriteVector(BaseAddress + 0x4, value); }
        public CVector GotoPosition { get => Memory.ReadVector(BaseAddress + 0x10); set => Memory.WriteVector(BaseAddress + 0x10, value); }
        public short Actor { get => Memory.ReadInt16(BaseAddress + 0x1C); set => Memory.WriteInt16(BaseAddress + 0x1C, value); }
        public short Actor2 { get => Memory.ReadInt16(BaseAddress + 0x1E); set => Memory.WriteInt16(BaseAddress + 0x1E, value); }
        public short Vehicle { get => Memory.ReadInt16(BaseAddress + 0x20); set => Memory.WriteInt16(BaseAddress + 0x20, value); }
        public short ModelId { get => Memory.ReadInt16(BaseAddress + 0x22); set => Memory.WriteInt16(BaseAddress + 0x22, value); }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CtorFn(IntPtr _this);

        /// <summary>CMovie::CMovie — 0x606720 (thiscall).</summary>
        public static void Construct(IntPtr address) => Memory.CallFunction<_CtorFn>(0x606720)(address);
    }
}
