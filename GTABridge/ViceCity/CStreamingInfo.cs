using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>Estado de carga de un modelo (plugin-sdk CStreamingInfo.h).</summary>
    public enum StreamingLoadState
    {
        NotLoaded = 0,
        Loaded = 1,
        Requested = 2,
        Channeled = 3,
        Finishing = 4
    }

    /// <summary>
    /// Flags de streaming (plugin-sdk CStreamingInfo.h, <c>eStreamingFlags</c>).
    /// <para><b>OJO</b>: los valores anteriores del wrapper (0x1/0x2/0x8/0x10) eran incorrectos.
    /// Los reales son los de plugin-sdk: GAME_REQUIRED=0x2, MISSION_REQUIRED=0x4,
    /// KEEP_IN_MEMORY=0x8, PRIORITY_REQUEST=0x10, SCM_COMMAND_FLAG=0x16.</para>
    /// </summary>
    public enum StreamingFlags
    {
        GameRequired = 0x2,
        MissionRequired = 0x4,
        KeepInMemory = 0x8,
        PriorityRequest = 0x10,
        ScmCommand = 0x16
    }

    /// <summary>
    /// CStreamingInfo wrapper (Vice City 1.0 EN). Size: <b>0x14</b>.
    /// Layout verificado contra plugin-sdk (CStreamingInfo.h) y contra el desensamblado
    /// (<c>CStreaming::LoadAllRequestedModels</c> 0x40B5F0 lee flags en base+0x9, CdPosn en
    /// base+0xC y CdSize en base+0x10, con base = <see cref="CStreaming.InfoForModelAddress"/>).
    /// <para><b>Corregido</b>: los offsets anteriores (ModelIndex 0xB, CdPosn 0xD, CdSize 0x11)
    /// estaban desplazados +1.</para>
    /// </summary>
    public class CStreamingInfo
    {
        public const uint _Size = 0x14;

        public int BaseAddress;

        public CStreamingInfo(IntPtr Address) => BaseAddress = Address.ToInt32();
        public CStreamingInfo(int Address) => BaseAddress = Address;

        /// <summary>True when this streaming entry address passes the pointer checks.</summary>
        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.IsValidPointer(BaseAddress, (int)_Size);
        }

        public CStreamingInfo Next
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int p;
                return Memory.TryReadPointer(BaseAddress + 0x0, (int)_Size, out p)
                    ? new CStreamingInfo(p)
                    : null;
            }
        }

        public CStreamingInfo Previous
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int p;
                return Memory.TryReadPointer(BaseAddress + 0x4, (int)_Size, out p)
                    ? new CStreamingInfo(p)
                    : null;
            }
        }

        /// <summary>uchar @ 0x8 (ver <see cref="StreamingLoadState"/>).</summary>
        public StreamingLoadState LoadState
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (StreamingLoadState)Memory.ReadByte(BaseAddress + 0x8);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + 0x8, (byte)value);
        }

        /// <summary>uchar @ 0x9 (ver <see cref="StreamingFlags"/>).</summary>
        public byte Flags
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + 0x9);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + 0x9, value);
        }

        /// <summary>short @ 0xA.</summary>
        public short ModelIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + 0xA);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + 0xA, value);
        }

        /// <summary>uint @ 0xC.</summary>
        public uint CDPosition
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + 0xC);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + 0xC, value);
        }

        /// <summary>uint @ 0x10.</summary>
        public uint CDSize
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + 0x10);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + 0x10, value);
        }
    }
}
