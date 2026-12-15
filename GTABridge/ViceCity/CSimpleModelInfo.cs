using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CSimpleModelInfo wrapper (Vice City 1.0 EN). Size: 0x44. Offsets verified against plugin-sdk (CSimpleModelInfo.h) and method addresses against CSimpleModelInfo.cpp (10en).</summary>
    public class CSimpleModelInfo : CBaseModelInfo
    {
        /// <summary>Native sizeof(CSimpleModelInfo).</summary>
        public new const int Size = 0x44;

        public CSimpleModelInfo(IntPtr address) : base(address) { }
        public CSimpleModelInfo(int address) : base(address) { }

        // --- Method addresses (VC 1.0 EN, thiscall) ---
        private const int GetAtomicFromDistanceAddr = 0x56F690;
        private const int GetLargestLodDistanceAddr = 0x56F660;
        private const int GetLastAtomicAddr = 0x56F620;
        private const int GetLodDistanceAddr = 0x56F6F0;
        private const int InitAddr = 0x56F770;
        private const int SetLodDistancesAddr = 0x56F600;
        private const int SetupBigBuildingAddr = 0x56F420;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisFloatPtrFn(IntPtr _this, float distance);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate float _ThisFloatFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate float _ThisIntFloatFn(IntPtr _this, int lodIndex);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisPtrFn(IntPtr _this, IntPtr arg);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIIFn(IntPtr _this, int a, int b);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisIntPtrVoidFn(IntPtr _this, int atomicIndex, IntPtr atomic);

        private static _ThisFloatPtrFn Call_GetAtomicFromDistanceStorage;
        private static _ThisFloatPtrFn Call_GetAtomicFromDistance =>
            Call_GetAtomicFromDistanceStorage ?? (Call_GetAtomicFromDistanceStorage = Memory.CallFunction<_ThisFloatPtrFn>(GetAtomicFromDistanceAddr));
        private static _ThisFloatFn Call_GetLargestLodDistanceStorage;
        private static _ThisFloatFn Call_GetLargestLodDistance =>
            Call_GetLargestLodDistanceStorage ?? (Call_GetLargestLodDistanceStorage = Memory.CallFunction<_ThisFloatFn>(GetLargestLodDistanceAddr));
        private static _ThisFloatPtrFn Call_GetLastAtomicStorage;
        private static _ThisFloatPtrFn Call_GetLastAtomic =>
            Call_GetLastAtomicStorage ?? (Call_GetLastAtomicStorage = Memory.CallFunction<_ThisFloatPtrFn>(GetLastAtomicAddr));
        private static _ThisIntFloatFn Call_GetLodDistanceStorage;
        private static _ThisIntFloatFn Call_GetLodDistance =>
            Call_GetLodDistanceStorage ?? (Call_GetLodDistanceStorage = Memory.CallFunction<_ThisIntFloatFn>(GetLodDistanceAddr));
        private static _ThisVoidFn Call_InitStorage;
        private static _ThisVoidFn Call_Init =>
            Call_InitStorage ?? (Call_InitStorage = Memory.CallFunction<_ThisVoidFn>(InitAddr));
        private static _ThisPtrFn Call_SetLodDistancesStorage;
        private static _ThisPtrFn Call_SetLodDistances =>
            Call_SetLodDistancesStorage ?? (Call_SetLodDistancesStorage = Memory.CallFunction<_ThisPtrFn>(SetLodDistancesAddr));
        private static _ThisIIFn Call_SetupBigBuildingStorage;
        private static _ThisIIFn Call_SetupBigBuilding =>
            Call_SetupBigBuildingStorage ?? (Call_SetupBigBuildingStorage = Memory.CallFunction<_ThisIIFn>(SetupBigBuildingAddr));

        // --- Field offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_apAtomicsOffset = 0x28;        // RpAtomic*[2]
        private const int m_pLodModelInfoOffset = 0x30;    // CSimpleModelInfo* / int m_nWeaponType
        private const int m_afLodDistancesOffset = 0x34;   // float[2]
        private const int m_fLodModelDistanceOffset = 0x3C; // float
        private const int m_nNumAtomicsOffset = 0x40;      // unsigned char
        private const int m_nVisibilityOffset = 0x41;      // unsigned char (0 hidden, 255 visible)
        private const int m_nFlagsOffset = 0x42;           // unsigned short (bitfield)

        /// <summary>vtable[9]: assigns the atomic by index.</summary>
        public void SetAtomic(int atomicIndex, IntPtr atomic)
            => Memory.CallVirtualFunction<_ThisIntPtrVoidFn>(BaseAddress, 9)((IntPtr)BaseAddress, atomicIndex, atomic);

        public IntPtr GetAtomic(int index)
        {
            if (index < 0 || index >= 2) throw new ArgumentOutOfRangeException(nameof(index), "0..1");
            return (IntPtr)Memory.ReadInt32(BaseAddress + m_apAtomicsOffset + index * 4);
        }

        public IntPtr GetAtomicFromDistance(float distance) => Call_GetAtomicFromDistance((IntPtr)BaseAddress, distance);
        public float GetLargestLodDistance() => Call_GetLargestLodDistance((IntPtr)BaseAddress);
        public IntPtr GetLastAtomic(float distance) => Call_GetLastAtomic((IntPtr)BaseAddress, distance);
        public float GetLodDistance(int lodIndex) => Call_GetLodDistance((IntPtr)BaseAddress, lodIndex);
        public void Init() => Call_Init((IntPtr)BaseAddress);
        public void SetLodDistances(IntPtr distances) => Call_SetLodDistances((IntPtr)BaseAddress, distances);
        public void SetupBigBuilding(int minLineIndex, int maxLineIndex) => Call_SetupBigBuilding((IntPtr)BaseAddress, minLineIndex, maxLineIndex);

        /// <summary>Pointer to the LOD model (m_pLodModelInfo).</summary>
        public IntPtr LodModelInfo
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pLodModelInfoOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pLodModelInfoOffset, value.ToInt32());
        }

        /// <summary>LOD distance 0/1 (m_afLodDistances[i]).</summary>
        public float GetLodDistanceValue(int i)
        {
            if (i < 0 || i >= 2) throw new ArgumentOutOfRangeException(nameof(i), "0..1");
            return Memory.ReadFloat(BaseAddress + m_afLodDistancesOffset + i * 4);
        }

        /// <summary>LOD distance of the model (m_fLodModelDistance).</summary>
        public float LodModelDistance
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + m_fLodModelDistanceOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + m_fLodModelDistanceOffset, value);
        }

        /// <summary>Number of atomics (m_nNumAtomics).</summary>
        public byte NumAtomics
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nNumAtomicsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nNumAtomicsOffset, value);
        }

        /// <summary>Visibility (m_nVisibility): 0 invisible, 255 fully visible.</summary>
        public byte Visibility
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nVisibilityOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nVisibilityOffset, value);
        }

        /// <summary>Bitfield flags (m_nFlags).</summary>
        public ushort Flags
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + m_nFlagsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + m_nFlagsOffset, value);
        }
    }
}
