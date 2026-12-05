using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>Resultado de <see cref="CPedIK.MoveLimb"/> (plugin-sdk VC, CPedIK.h).</summary>
    public enum MoveLimbResult
    {
        CANT_REACH_TARGET = 0,
        HAVENT_REACHED_TARGET = 1,
        REACHED_TARGET = 2
    }

    /// <summary>LimbOrientation (plugin-sdk VC). Size: <b>0x8</b>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct LimbOrientation
    {
        public float Yaw;    // 0x0
        public float Pitch;  // 0x4
    }

    /// <summary>LimbMovementInfo (plugin-sdk VC). Size: <b>0x18</b>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct LimbMovementInfo
    {
        public float MaxYaw;    // 0x0
        public float MinYaw;    // 0x4
        public float YawD;      // 0x8
        public float MaxPitch;  // 0xC
        public float MinPitch;  // 0x10
        public float PitchD;    // 0x14
    }

    /// <summary>RenderWare 3D vector (RwV3d). Size: <b>0xC</b>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RwV3d
    {
        public float X;
        public float Y;
        public float Z;
    }

    /// <summary>
    /// CPedIK wrapper (Vice City 1.0 EN). Size: <b>0x28</b>.
    /// Layout y direcciones verificados contra plugin-sdk (CPedIK.h/.cpp) y el binario.
    /// </summary>
    public class CPedIK
    {
        public const uint _Size = 0x28;

        // LimbMovementInfo globales.
        public const int HeadInfoAddress = 0x694670;
        public const int HeadRestoreInfoAddress = 0x694688;
        public const int TorsoInfoAddress = 0x6946A0;
        public const int UpperArmInfoAddress = 0x6946B8;
        public const int LowerArmInfoAddress = 0x6946D0;

        public static LimbMovementInfo HeadInfo => Memory.ReadStruct<LimbMovementInfo>(HeadInfoAddress);
        public static LimbMovementInfo HeadRestoreInfo => Memory.ReadStruct<LimbMovementInfo>(HeadRestoreInfoAddress);
        public static LimbMovementInfo TorsoInfo => Memory.ReadStruct<LimbMovementInfo>(TorsoInfoAddress);
        public static LimbMovementInfo UpperArmInfo => Memory.ReadStruct<LimbMovementInfo>(UpperArmInfoAddress);
        public static LimbMovementInfo LowerArmInfo => Memory.ReadStruct<LimbMovementInfo>(LowerArmInfoAddress);

        public int BaseAddress;

        public CPedIK(IntPtr address) => BaseAddress = address.ToInt32();
        public CPedIK(int address) => BaseAddress = address;

        /// <summary>m_pPed (CPed*) @0x0.</summary>
        public IntPtr Ped
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x0);
            set => Memory.WriteInt32(BaseAddress + 0x0, value.ToInt32());
        }

        /// <summary>m_sHead (LimbOrientation) @0x4.</summary>
        public LimbOrientation Head
        {
            get => Memory.ReadStruct<LimbOrientation>(BaseAddress + 0x4);
            set => Memory.WriteStruct(BaseAddress + 0x4, value);
        }
        /// <summary>m_sTorso (LimbOrientation) @0xC.</summary>
        public LimbOrientation Torso
        {
            get => Memory.ReadStruct<LimbOrientation>(BaseAddress + 0xC);
            set => Memory.WriteStruct(BaseAddress + 0xC, value);
        }
        /// <summary>m_sUpperArm (LimbOrientation) @0x14.</summary>
        public LimbOrientation UpperArm
        {
            get => Memory.ReadStruct<LimbOrientation>(BaseAddress + 0x14);
            set => Memory.WriteStruct(BaseAddress + 0x14, value);
        }
        /// <summary>m_sLowerArm (LimbOrientation) @0x1C.</summary>
        public LimbOrientation LowerArm
        {
            get => Memory.ReadStruct<LimbOrientation>(BaseAddress + 0x1C);
            set => Memory.WriteStruct(BaseAddress + 0x1C, value);
        }

        /// <summary>m_nFlags @0x24.</summary>
        public uint Flags
        {
            get => Memory.ReadUInt32(BaseAddress + 0x24);
            set => Memory.WriteUInt32(BaseAddress + 0x24, value);
        }

        public bool GunPointedSuccessfully
        {
            get => (Flags & 1) != 0;
            set => Flags = value ? (Flags | 1u) : (Flags & ~1u);
        }
        public bool LookaroundHeadOnly
        {
            get => (Flags & 2) != 0;
            set => Flags = value ? (Flags | 2u) : (Flags & ~2u);
        }
        public bool AimsWithArm
        {
            get => (Flags & 4) != 0;
            set => Flags = value ? (Flags | 4u) : (Flags & ~4u);
        }
        public bool SlopePitch
        {
            get => (Flags & 8) != 0;
            set => Flags = value ? (Flags | 8u) : (Flags & ~8u);
        }

        // --- Métodos (thiscall) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate MoveLimbResult _MoveLimbFn(IntPtr _this, ref LimbOrientation limb, float yaw, float pitch, ref LimbMovementInfo moveInfo);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _GetComponentPosFn(IntPtr _this, ref RwV3d returnedPos, uint boneIndex);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ExtractYawPitchFn(IntPtr _this, IntPtr matrix, ref float yaw, ref float pitch);

        /// <summary>CPedIK::MoveLimb — 0x52F6E0.</summary>
        public MoveLimbResult MoveLimb(ref LimbOrientation limb, float yaw, float pitch, ref LimbMovementInfo moveInfo)
            => Memory.CallFunction<_MoveLimbFn>(0x52F6E0)((IntPtr)BaseAddress, ref limb, yaw, pitch, ref moveInfo);

        /// <summary>CPedIK::GetComponentPosition — 0x52F9B0.</summary>
        public void GetComponentPosition(ref RwV3d returnedPos, uint boneIndex)
            => Memory.CallFunction<_GetComponentPosFn>(0x52F9B0)((IntPtr)BaseAddress, ref returnedPos, boneIndex);

        /// <summary>CPedIK::ExtractYawAndPitchWorld — 0x52F830.</summary>
        public void ExtractYawAndPitchWorld(IntPtr matrix, ref float yaw, ref float pitch)
            => Memory.CallFunction<_ExtractYawPitchFn>(0x52F830)((IntPtr)BaseAddress, matrix, ref yaw, ref pitch);
    }
}
