using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>CPedModelInfo wrapper (Vice City 1.0 EN). Size: 0x48. Offsets verified against plugin-sdk (CPedModelInfo.h) and method addresses against CPedModelInfo.cpp (10en).</summary>
    public class CPedModelInfo : CClumpModelInfo
    {
        /// <summary>native sizeof(CPedModelInfo).</summary>
        public new const int Size = 0x48;

        public CPedModelInfo(IntPtr address) : base(address) { }
        public CPedModelInfo(int address) : base(address) { }

        // --- Method addresses (VC 1.0 EN, thiscall) ---
        private const int AnimatePedColModelSkinnedAddr = 0x566150;
        private const int AnimatePedColModelSkinnedWorldAddr = 0x566060;
        private const int CreateHitColModelSkinnedAddr = 0x566300;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisClumpVoidFn(IntPtr _this, IntPtr clump);

        private static _ThisClumpVoidFn Call_AnimatePedColModelSkinnedStorage;
        private static _ThisClumpVoidFn Call_AnimatePedColModelSkinned =>
            Call_AnimatePedColModelSkinnedStorage ?? (Call_AnimatePedColModelSkinnedStorage = Memory.CallFunction<_ThisClumpVoidFn>(AnimatePedColModelSkinnedAddr));
        private static _ThisClumpVoidFn Call_AnimatePedColModelSkinnedWorldStorage;
        private static _ThisClumpVoidFn Call_AnimatePedColModelSkinnedWorld =>
            Call_AnimatePedColModelSkinnedWorldStorage ?? (Call_AnimatePedColModelSkinnedWorldStorage = Memory.CallFunction<_ThisClumpVoidFn>(AnimatePedColModelSkinnedWorldAddr));
        private static _ThisClumpVoidFn Call_CreateHitColModelSkinnedStorage;
        private static _ThisClumpVoidFn Call_CreateHitColModelSkinned =>
            Call_CreateHitColModelSkinnedStorage ?? (Call_CreateHitColModelSkinnedStorage = Memory.CallFunction<_ThisClumpVoidFn>(CreateHitColModelSkinnedAddr));

        // --- Field offsets (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_nAnigGroupIdOffset = 0x30;
        private const int m_nPedTypeOffset = 0x34;
        private const int m_nPedStatTypeOffset = 0x38;
        private const int m_nCarsCanDriveMaskOffset = 0x3C;
        private const int m_pHitColModelOffset = 0x40;
        private const int m_anPreferredRadioStationsOffset = 0x44; // char[2]

        public void AnimatePedColModelSkinned(IntPtr clump) => Call_AnimatePedColModelSkinned((IntPtr)BaseAddress, clump);
        public void AnimatePedColModelSkinnedWorld(IntPtr clump) => Call_AnimatePedColModelSkinnedWorld((IntPtr)BaseAddress, clump);
        public void CreateHitColModelSkinned(IntPtr clump) => Call_CreateHitColModelSkinned((IntPtr)BaseAddress, clump);

        /// <summary>Animation group ID (m_nAnigGroupId).</summary>
        public uint AnimGroupId
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nAnigGroupIdOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nAnigGroupIdOffset, value);
        }

        /// <summary>Ped type (m_nPedType).</summary>
        public uint PedType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nPedTypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nPedTypeOffset, value);
        }

        /// <summary>Ped stats type (m_nPedStatType).</summary>
        public uint PedStatType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nPedStatTypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nPedStatTypeOffset, value);
        }

        /// <summary>Mask of cars it can drive (m_nCarsCanDriveMask).</summary>
        public uint CarsCanDriveMask
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nCarsCanDriveMaskOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nCarsCanDriveMaskOffset, value);
        }

        /// <summary>Pointer to the hit colmodel (m_pHitColModel).</summary>
        public IntPtr HitColModel
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pHitColModelOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pHitColModelOffset, value.ToInt32());
        }
    }
}
