using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// TxdDef wrapper (Vice City 1.0 EN). Size: 0x1C.
    /// Offsets verificados contra plugin-sdk (TxdDef.h).
    /// </summary>
    public class TxdDef
    {
        /// <summary>sizeof(TxdDef) nativo.</summary>
        public const int Size = 0x1C;

        public int BaseAddress;

        public TxdDef(IntPtr address) => BaseAddress = address.ToInt32();

        public TxdDef(int address) => BaseAddress = address;

        private const int m_pRwDictionaryOffset = 0x0;
        private const int m_nRefCountOffset = 0x4;
        private const int m_szNameOffset = 0x6; // char[20]

        /// <summary>Diccionario de texturas RenderWare (m_pRwDictionary).</summary>
        public IntPtr RwDictionary
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pRwDictionaryOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pRwDictionaryOffset, value.ToInt32());
        }

        /// <summary>Contador de referencias (m_nRefCount).</summary>
        public ushort RefCount
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + m_nRefCountOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + m_nRefCountOffset, value);
        }

        /// <summary>Nombre del TXD (m_szName, char[20]).</summary>
        public string Name
        {
            get => Memory.ReadString(BaseAddress + m_szNameOffset, 20);
            set => Memory.WriteString(BaseAddress + m_szNameOffset, value, 20);
        }
    }
}
