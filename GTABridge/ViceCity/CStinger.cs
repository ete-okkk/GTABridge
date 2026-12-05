using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CStinger wrapper (Vice City 1.0 EN). Size: <b>0x234</b>.
    /// Layout verificado contra plugin-sdk (CStinger.h). Direcciones de plugin-sdk (CStinger.cpp).
    /// </summary>
    public class CStinger
    {
        public const uint _Size = 0x234;

        public int BaseAddress;

        public CStinger(IntPtr address) => BaseAddress = address.ToInt32();
        public CStinger(int address) => BaseAddress = address;

        /// <summary>bIsDeployed @0x0.</summary>
        public bool IsDeployed
        {
            get => Memory.Read1bBool(BaseAddress + 0x0);
            set => Memory.Write1bBool(BaseAddress + 0x0, value);
        }

        /// <summary>m_nTimeOfDeploy @0x4.</summary>
        public uint TimeOfDeploy
        {
            get => Memory.ReadUInt32(BaseAddress + 0x4);
            set => Memory.WriteUInt32(BaseAddress + 0x4, value);
        }

        /// <summary>m_vPos (CVector) @0x8.</summary>
        public CVector Pos
        {
            get => Memory.ReadVector(BaseAddress + 0x8);
            set => Memory.WriteVector(BaseAddress + 0x8, value);
        }

        /// <summary>m_fMax_Z @0x14.</summary>
        public float MaxZ
        {
            get => Memory.ReadFloat(BaseAddress + 0x14);
            set => Memory.WriteFloat(BaseAddress + 0x14, value);
        }

        /// <summary>m_fMin_Z @0x18.</summary>
        public float MinZ
        {
            get => Memory.ReadFloat(BaseAddress + 0x18);
            set => Memory.WriteFloat(BaseAddress + 0x18, value);
        }

        /// <summary>m_vPositions[i] (CVector2D) @ 0x1C + i*8.</summary>
        public CVector2D GetPosition(int i) => Memory.ReadVector2D(BaseAddress + 0x1C + i * 8);
        public void SetPosition(int i, CVector2D v) => Memory.WriteVector2D(BaseAddress + 0x1C + i * 8, v);

        /// <summary>pSpikes[i] (CObject*) @ 0x1FC + i*4.</summary>
        public IntPtr GetSpike(int i) => (IntPtr)Memory.ReadInt32(BaseAddress + 0x1FC + i * 4);

        /// <summary>pOwner (CPed*) @0x22C.</summary>
        public IntPtr Owner
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x22C);
            set => Memory.WriteInt32(BaseAddress + 0x22C, value.ToInt32());
        }

        /// <summary>m_nSpikeState @0x230.</summary>
        public byte SpikeState
        {
            get => Memory.ReadByte(BaseAddress + 0x230);
            set => Memory.WriteByte(BaseAddress + 0x230, value);
        }

        // --- Métodos nativos (thiscall) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisPedFn(IntPtr _this, IntPtr ped);

        /// <summary>CStinger::Deploy — 0x628EF0.</summary>
        public void Deploy(CPed pPed) => Memory.CallFunction<_ThisPedFn>(0x628EF0)((IntPtr)BaseAddress,
            pPed != null ? (IntPtr)pPed.BaseAddress : IntPtr.Zero);
        /// <summary>CStinger::CheckForBurstTyres — 0x628F70.</summary>
        public void CheckForBurstTyres() => Memory.CallFunction<_ThisVoidFn>(0x628F70)((IntPtr)BaseAddress);
        /// <summary>CStinger::Init — 0x6298D0.</summary>
        public void Init(CPed pPed) => Memory.CallFunction<_ThisPedFn>(0x6298D0)((IntPtr)BaseAddress,
            pPed != null ? (IntPtr)pPed.BaseAddress : IntPtr.Zero);
        /// <summary>CStinger::Process — 0x629380.</summary>
        public void Process() => Memory.CallFunction<_ThisVoidFn>(0x629380)((IntPtr)BaseAddress);
        /// <summary>CStinger::Remove — 0x629880.</summary>
        public void Remove() => Memory.CallFunction<_ThisVoidFn>(0x629880)((IntPtr)BaseAddress);

        /// <summary>CStinger::CStinger — 0x629B50 (thiscall).</summary>
        public static void Construct(IntPtr address) => Memory.CallFunction<_ThisVoidFn>(0x629B50)(address);
    }
}
