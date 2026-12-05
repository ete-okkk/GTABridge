using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// COneSheet wrapper (Vice City 1.0 EN). Size: <b>0x44</b>.
    /// Layout verificado contra plugin-sdk (COneSheet.h).
    /// </summary>
    public class COneSheet
    {
        public const uint _Size = 0x44;

        public int BaseAddress;
        public COneSheet(IntPtr address) => BaseAddress = address.ToInt32();
        public COneSheet(int address) => BaseAddress = address;

        /// <summary>m_avPosn[2] @ 0x0 + i*0xC.</summary>
        public CVector GetPosn(int i) => Memory.ReadVector(BaseAddress + i * 0xC);
        public void SetPosn(int i, CVector v) => Memory.WriteVector(BaseAddress + i * 0xC, v);

        public float GroundZ
        {
            get => Memory.ReadFloat(BaseAddress + 0x18);
            set => Memory.WriteFloat(BaseAddress + 0x18, value);
        }
        public bool Active
        {
            get => Memory.Read1bBool(BaseAddress + 0x1C);
            set => Memory.Write1bBool(BaseAddress + 0x1C, value);
        }
        public bool MovementActive
        {
            get => Memory.Read1bBool(BaseAddress + 0x1D);
            set => Memory.Write1bBool(BaseAddress + 0x1D, value);
        }
        public uint Timer
        {
            get => Memory.ReadUInt32(BaseAddress + 0x20);
            set => Memory.WriteUInt32(BaseAddress + 0x20, value);
        }
        public uint Duration
        {
            get => Memory.ReadUInt32(BaseAddress + 0x24);
            set => Memory.WriteUInt32(BaseAddress + 0x24, value);
        }
        public CVector Offset
        {
            get => Memory.ReadVector(BaseAddress + 0x28);
            set => Memory.WriteVector(BaseAddress + 0x28, value);
        }
        public float Angle
        {
            get => Memory.ReadFloat(BaseAddress + 0x34);
            set => Memory.WriteFloat(BaseAddress + 0x34, value);
        }
        public bool ZoneVisible
        {
            get => Memory.Read1bBool(BaseAddress + 0x38);
            set => Memory.Write1bBool(BaseAddress + 0x38, value);
        }
        public IntPtr Next
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x3C);
            set => Memory.WriteInt32(BaseAddress + 0x3C, value.ToInt32());
        }
        public IntPtr Prev
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x40);
            set => Memory.WriteInt32(BaseAddress + 0x40, value.ToInt32());
        }
    }
}
