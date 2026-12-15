using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CWeaponModelInfo wrapper (Vice City 1.0 EN). Size: 0x48. Offsets verified against plugin-sdk (CWeaponModelInfo.h) and method addresses against CWeaponModelInfo.cpp (10en).</summary>
    public class CWeaponModelInfo : CSimpleModelInfo
    {
        /// <summary>native sizeof(CWeaponModelInfo).</summary>
        public new const int Size = 0x48;

        public CWeaponModelInfo(IntPtr address) : base(address) { }
        public CWeaponModelInfo(int address) : base(address) { }

        // --- Method addresses (VC 1.0 EN, thiscall) ---
        private const int GetWeaponInfoAddr = 0x629C20;
        private const int InitAddr = 0x629C70;
        private const int SetWeaponInfoAddr = 0x629C30;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _ThisIntFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _ThisIntIntFn(IntPtr _this, int weaponType);

        private static _ThisIntFn Call_GetWeaponInfoStorage;
        private static _ThisIntFn Call_GetWeaponInfo =>
            Call_GetWeaponInfoStorage ?? (Call_GetWeaponInfoStorage = Memory.CallFunction<_ThisIntFn>(GetWeaponInfoAddr));
        private static _ThisVoidFn Call_InitStorage;
        private static _ThisVoidFn Call_Init =>
            Call_InitStorage ?? (Call_InitStorage = Memory.CallFunction<_ThisVoidFn>(InitAddr));
        private static _ThisIntIntFn Call_SetWeaponInfoStorage;
        private static _ThisIntIntFn Call_SetWeaponInfo =>
            Call_SetWeaponInfoStorage ?? (Call_SetWeaponInfoStorage = Memory.CallFunction<_ThisIntIntFn>(SetWeaponInfoAddr));

        // --- Field offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_pszAnimFileNameOffset = 0x44; // char* / int m_nAnimFileIndex

        public int GetWeaponInfo() => Call_GetWeaponInfo((IntPtr)BaseAddress);
        public new void Init() => Call_Init((IntPtr)BaseAddress);
        public int SetWeaponInfo(int weaponType) => Call_SetWeaponInfo((IntPtr)BaseAddress, weaponType);

        /// <summary>Pointer to the animation file name (m_pszAnimFileName).</summary>
        public IntPtr AnimFileName
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pszAnimFileNameOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pszAnimFileNameOffset, value.ToInt32());
        }

        /// <summary>Animation file index (m_nAnimFileIndex).</summary>
        public int AnimFileIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + m_pszAnimFileNameOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pszAnimFileNameOffset, value);
        }
    }
}
