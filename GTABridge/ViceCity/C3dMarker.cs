using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// C3dMarker wrapper (Vice City 1.0 EN). Size: <b>0x78</b>.
    /// Layout verified against plugin-sdk (C3dMarker.h) and the binary
    /// (<c>C3dMarkers::Init</c> 0x570CA0 writes <c>m_pAtomic</c>@0x48 and <c>m_nType</c>@0x50;
    /// <c>C3dMarker::AddMarker</c> 0x570E90 writes <c>m_nIdentifier</c>@0x54).
    /// The markers live in the global array <see cref="C3dMarkers.MarkerArrayAddress"/>.
    /// </summary>
    public class C3dMarker
    {
        public const uint _Size = 0x78;

        public int BaseAddress;

        public C3dMarker(IntPtr address) => BaseAddress = address.ToInt32();
        public C3dMarker(int address) => BaseAddress = address;

        /// <summary>m_Matrix (CMatrix, 0x48 bytes) @0x0.</summary>
        public CMatrix Matrix => new CMatrix { BaseAddress = BaseAddress + 0x0 };

        /// <summary>m_pAtomic (RpAtomic*) @0x48.</summary>
        public IntPtr Atomic
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x48);
            set => Memory.WriteInt32(BaseAddress + 0x48, value.ToInt32());
        }

        /// <summary>m_pMaterial (RpMaterial*) @0x4C.</summary>
        public IntPtr Material
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x4C);
            set => Memory.WriteInt32(BaseAddress + 0x4C, value.ToInt32());
        }

        /// <summary>m_nType @0x50.</summary>
        public ushort Type
        {
            get => Memory.ReadUInt16(BaseAddress + 0x50);
            set => Memory.WriteUInt16(BaseAddress + 0x50, value);
        }

        /// <summary>m_bIsUsed @0x52.</summary>
        public bool IsUsed
        {
            get => Memory.Read1bBool(BaseAddress + 0x52);
            set => Memory.Write1bBool(BaseAddress + 0x52, value);
        }

        /// <summary>m_bIsActive @0x53.</summary>
        public bool IsActive
        {
            get => Memory.Read1bBool(BaseAddress + 0x53);
            set => Memory.Write1bBool(BaseAddress + 0x53, value);
        }

        /// <summary>m_nIdentifier @0x54.</summary>
        public uint Identifier
        {
            get => Memory.ReadUInt32(BaseAddress + 0x54);
            set => Memory.WriteUInt32(BaseAddress + 0x54, value);
        }

        /// <summary>m_colour (CRGBA) @0x58.</summary>
        public CRGBA Colour
        {
            get => new CRGBA(Memory.ReadUInt32(BaseAddress + 0x58));
            set => Memory.WriteUInt32(BaseAddress + 0x58, value.ToInt());
        }

        /// <summary>m_nPulsePeriod @0x5C.</summary>
        public ushort PulsePeriod
        {
            get => Memory.ReadUInt16(BaseAddress + 0x5C);
            set => Memory.WriteUInt16(BaseAddress + 0x5C, value);
        }

        /// <summary>m_nRotateRate @0x5E.</summary>
        public ushort RotateRate
        {
            get => Memory.ReadUInt16(BaseAddress + 0x5E);
            set => Memory.WriteUInt16(BaseAddress + 0x5E, value);
        }

        /// <summary>m_nStartTime @0x60.</summary>
        public uint StartTime
        {
            get => Memory.ReadUInt32(BaseAddress + 0x60);
            set => Memory.WriteUInt32(BaseAddress + 0x60, value);
        }

        /// <summary>m_fPulseFraction @0x64.</summary>
        public float PulseFraction
        {
            get => Memory.ReadFloat(BaseAddress + 0x64);
            set => Memory.WriteFloat(BaseAddress + 0x64, value);
        }

        /// <summary>m_fStdSize @0x68.</summary>
        public float StdSize
        {
            get => Memory.ReadFloat(BaseAddress + 0x68);
            set => Memory.WriteFloat(BaseAddress + 0x68, value);
        }

        /// <summary>m_fSize @0x6C.</summary>
        public float Size
        {
            get => Memory.ReadFloat(BaseAddress + 0x6C);
            set => Memory.WriteFloat(BaseAddress + 0x6C, value);
        }

        /// <summary>m_fBrightness @0x70.</summary>
        public float Brightness
        {
            get => Memory.ReadFloat(BaseAddress + 0x70);
            set => Memory.WriteFloat(BaseAddress + 0x70, value);
        }

        /// <summary>m_fCameraRange @0x74.</summary>
        public float CameraRange
        {
            get => Memory.ReadFloat(BaseAddress + 0x74);
            set => Memory.WriteFloat(BaseAddress + 0x74, value);
        }

        // --- Native methods (thiscall) ---
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _AddMarkerFn(IntPtr _this, uint nId, ushort nType, float fSize,
            byte bRed, byte bGreen, byte bBlue, byte bAlpha, uint nPulsePeriod, float fPulseFraction, ushort nRotateRate);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        /// <summary>C3dMarker::AddMarker — 0x570E90.</summary>
        public void AddMarker(uint nId, ushort nType, float fSize, byte bRed, byte bGreen, byte bBlue, byte bAlpha,
            uint nPulsePeriod, float fPulseFraction, ushort nRotateRate)
            => Memory.CallFunction<_AddMarkerFn>(0x570E90)((IntPtr)BaseAddress, nId, nType, fSize,
                bRed, bGreen, bBlue, bAlpha, nPulsePeriod, fPulseFraction, nRotateRate);

        /// <summary>C3dMarker::Render — 0x570DA0.</summary>
        public void Render() => Memory.CallFunction<_ThisVoidFn>(0x570DA0)((IntPtr)BaseAddress);

        /// <summary>Frees the marker's RenderWare object and marks it as unused (inline in plugin-sdk).</summary>
        public void DeleteMarkerObject()
        {
            Identifier = 0;
            StartTime = 0;
            IsUsed = false;
            IsActive = false;
            Type = 0x101;
            // We do not destroy the RpAtomic (it would require RpAtomicDestroy/RwFrameDestroy).
            Atomic = IntPtr.Zero;
        }
    }
}
