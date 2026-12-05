using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPedModelInfo wrapper (Vice City 1.0 EN). Size: 0x48.
    /// Offsets verificados contra plugin-sdk (CPedModelInfo.h) y direcciones de
    /// métodos contra CPedModelInfo.cpp (10en).
    /// </summary>
    public class CPedModelInfo : CClumpModelInfo
    {
        /// <summary>sizeof(CPedModelInfo) nativo.</summary>
        public new const int Size = 0x48;

        public CPedModelInfo(IntPtr address) : base(address) { }
        public CPedModelInfo(int address) : base(address) { }

        // --- Direcciones de métodos (VC 1.0 EN, thiscall) ---
        private const int AnimatePedColModelSkinnedAddr = 0x566150;
        private const int AnimatePedColModelSkinnedWorldAddr = 0x566060;
        private const int CreateHitColModelSkinnedAddr = 0x566300;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisClumpVoidFn(IntPtr _this, IntPtr clump);

        private static readonly _ThisClumpVoidFn Call_AnimatePedColModelSkinned = Memory.CallFunction<_ThisClumpVoidFn>(AnimatePedColModelSkinnedAddr);
        private static readonly _ThisClumpVoidFn Call_AnimatePedColModelSkinnedWorld = Memory.CallFunction<_ThisClumpVoidFn>(AnimatePedColModelSkinnedWorldAddr);
        private static readonly _ThisClumpVoidFn Call_CreateHitColModelSkinned = Memory.CallFunction<_ThisClumpVoidFn>(CreateHitColModelSkinnedAddr);

        // --- Offsets de campos (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_nAnigGroupIdOffset = 0x30;
        private const int m_nPedTypeOffset = 0x34;
        private const int m_nPedStatTypeOffset = 0x38;
        private const int m_nCarsCanDriveMaskOffset = 0x3C;
        private const int m_pHitColModelOffset = 0x40;
        private const int m_anPreferredRadioStationsOffset = 0x44; // char[2]

        public void AnimatePedColModelSkinned(IntPtr clump) => Call_AnimatePedColModelSkinned((IntPtr)BaseAddress, clump);
        public void AnimatePedColModelSkinnedWorld(IntPtr clump) => Call_AnimatePedColModelSkinnedWorld((IntPtr)BaseAddress, clump);
        public void CreateHitColModelSkinned(IntPtr clump) => Call_CreateHitColModelSkinned((IntPtr)BaseAddress, clump);

        /// <summary>ID del grupo de animación (m_nAnigGroupId).</summary>
        public uint AnimGroupId
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nAnigGroupIdOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nAnigGroupIdOffset, value);
        }

        /// <summary>Tipo de ped (m_nPedType).</summary>
        public uint PedType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nPedTypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nPedTypeOffset, value);
        }

        /// <summary>Tipo de stats de ped (m_nPedStatType).</summary>
        public uint PedStatType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nPedStatTypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nPedStatTypeOffset, value);
        }

        /// <summary>Máscara de coches que puede conducir (m_nCarsCanDriveMask).</summary>
        public uint CarsCanDriveMask
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + m_nCarsCanDriveMaskOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + m_nCarsCanDriveMaskOffset, value);
        }

        /// <summary>Puntero al colmodel de golpes (m_pHitColModel).</summary>
        public IntPtr HitColModel
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pHitColModelOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pHitColModelOffset, value.ToInt32());
        }
    }
}
