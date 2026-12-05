using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CWeaponModelInfo wrapper (Vice City 1.0 EN). Size: 0x48.
    /// Offsets verificados contra plugin-sdk (CWeaponModelInfo.h) y direcciones de
    /// métodos contra CWeaponModelInfo.cpp (10en).
    /// </summary>
    public class CWeaponModelInfo : CSimpleModelInfo
    {
        /// <summary>sizeof(CWeaponModelInfo) nativo.</summary>
        public new const int Size = 0x48;

        public CWeaponModelInfo(IntPtr address) : base(address) { }
        public CWeaponModelInfo(int address) : base(address) { }

        // --- Direcciones de métodos (VC 1.0 EN, thiscall) ---
        private const int GetWeaponInfoAddr = 0x629C20;
        private const int InitAddr = 0x629C70;
        private const int SetWeaponInfoAddr = 0x629C30;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _ThisIntFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _ThisIntIntFn(IntPtr _this, int weaponType);

        private static readonly _ThisIntFn Call_GetWeaponInfo = Memory.CallFunction<_ThisIntFn>(GetWeaponInfoAddr);
        private static readonly _ThisVoidFn Call_Init = Memory.CallFunction<_ThisVoidFn>(InitAddr);
        private static readonly _ThisIntIntFn Call_SetWeaponInfo = Memory.CallFunction<_ThisIntIntFn>(SetWeaponInfoAddr);

        // --- Offsets de campos (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_pszAnimFileNameOffset = 0x44; // char* / int m_nAnimFileIndex

        public int GetWeaponInfo() => Call_GetWeaponInfo((IntPtr)BaseAddress);
        public new void Init() => Call_Init((IntPtr)BaseAddress);
        public int SetWeaponInfo(int weaponType) => Call_SetWeaponInfo((IntPtr)BaseAddress, weaponType);

        /// <summary>Puntero al nombre de fichero de animación (m_pszAnimFileName).</summary>
        public IntPtr AnimFileName
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pszAnimFileNameOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pszAnimFileNameOffset, value.ToInt32());
        }

        /// <summary>Índice de fichero de animación (m_nAnimFileIndex).</summary>
        public int AnimFileIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_pszAnimFileNameOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pszAnimFileNameOffset, value);
        }
    }
}
