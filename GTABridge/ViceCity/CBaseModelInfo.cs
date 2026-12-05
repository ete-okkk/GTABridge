using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CBaseModelInfo wrapper (Vice City 1.0 EN). Size: 0x28.
    /// Offsets verificados contra plugin-sdk (CBaseModelInfo.h) y direcciones de
    /// métodos contra CBaseModelInfo.cpp (10en). Clase base abstracta del original.
    /// </summary>
    public class CBaseModelInfo
    {
        /// <summary>sizeof(CBaseModelInfo) nativo.</summary>
        public const int Size = 0x28;

        public int BaseAddress;

        public CBaseModelInfo(IntPtr address) => BaseAddress = address.ToInt32();

        public CBaseModelInfo(int address) => BaseAddress = address;

        // --- Direcciones de métodos (VC 1.0 EN, thiscall salvo indicación) ---
        private const int RemoveRefAddr = 0x53F1A0;
        private const int AddRefAddr = 0x53F1B0;
        private const int RemoveTexDictionaryRefAddr = 0x53F1C0;
        private const int AddTexDictionaryRefAddr = 0x53F1D0;
        private const int ClearTexDictionaryAddr = 0x53F1E0;
        private const int SetTexDictionaryAddr = 0x53F1F0;
        private const int Add2dEffectAddr = 0x53F220;
        private const int Get2dEffectAddr = 0x53F260;
        private const int GetColModelAddr = 0x4739B2;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisStrFn(IntPtr _this, string txdName);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisPtrFn(IntPtr _this, IntPtr arg);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisIntPtrFn(IntPtr _this, int arg);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _ThisNoArgPtrFn(IntPtr _this);

        private static readonly _ThisVoidFn Call_RemoveRef = Memory.CallFunction<_ThisVoidFn>(RemoveRefAddr);
        private static readonly _ThisVoidFn Call_AddRef = Memory.CallFunction<_ThisVoidFn>(AddRefAddr);
        private static readonly _ThisVoidFn Call_RemoveTexDictionaryRef = Memory.CallFunction<_ThisVoidFn>(RemoveTexDictionaryRefAddr);
        private static readonly _ThisVoidFn Call_AddTexDictionaryRef = Memory.CallFunction<_ThisVoidFn>(AddTexDictionaryRefAddr);
        private static readonly _ThisVoidFn Call_ClearTexDictionary = Memory.CallFunction<_ThisVoidFn>(ClearTexDictionaryAddr);
        private static readonly _ThisStrFn Call_SetTexDictionary = Memory.CallFunction<_ThisStrFn>(SetTexDictionaryAddr);
        private static readonly _ThisPtrFn Call_Add2dEffect = Memory.CallFunction<_ThisPtrFn>(Add2dEffectAddr);
        private static readonly _ThisIntPtrFn Call_Get2dEffect = Memory.CallFunction<_ThisIntPtrFn>(Get2dEffectAddr);
        private static readonly _ThisNoArgPtrFn Call_GetColModel = Memory.CallFunction<_ThisNoArgPtrFn>(GetColModelAddr);

        // --- Offsets de campos (VALIDATE_OFFSET, VC 1.0 EN) ---
        private const int m_szNameOffset = 0x4;              // char[21]
        private const int m_nTypeOffset = 0x19;              // eModelInfoType (int8)
        private const int m_nNum2dEffectsOffset = 0x1A;      // unsigned char
        private const int m_bDoWeOwnTheColModelOffset = 0x1B; // bool
        private const int m_pColModelOffset = 0x1C;          // CColModel*
        private const int m_n2dEffectIndexOffset = 0x20;     // short
        private const int m_nObjectDataIndexOffset = 0x22;   // short
        private const int m_nRefCountOffset = 0x24;          // unsigned short
        private const int m_nTxdIndexOffset = 0x26;          // short

        // --- Métodos no virtuales ---
        public void RemoveRef() => Call_RemoveRef((IntPtr)BaseAddress);
        public void AddRef() => Call_AddRef((IntPtr)BaseAddress);
        public void RemoveTexDictionaryRef() => Call_RemoveTexDictionaryRef((IntPtr)BaseAddress);
        public void AddTexDictionaryRef() => Call_AddTexDictionaryRef((IntPtr)BaseAddress);
        public void ClearTexDictionary() => Call_ClearTexDictionary((IntPtr)BaseAddress);
        public void SetTexDictionary(string txdName) => Call_SetTexDictionary((IntPtr)BaseAddress, txdName);
        public void Add2dEffect(IntPtr effect) => Call_Add2dEffect((IntPtr)BaseAddress, effect);
        public IntPtr Get2dEffect(int effectNumber) => Call_Get2dEffect((IntPtr)BaseAddress, effectNumber);
        public IntPtr GetColModel() => Call_GetColModel((IntPtr)BaseAddress);

        /// <summary>inline en el original: devuelve m_nType.</summary>
        public eModelInfoType GetModelType() => (eModelInfoType)Memory.ReadSByte(BaseAddress + m_nTypeOffset);

        // --- Métodos virtuales (vtable). El índice 0 es el destructor. ---
        public void Shutdown() => Memory.CallVirtualFunction<_ThisVoidFn>(BaseAddress, 1)((IntPtr)BaseAddress);
        public void DeleteRwObject() => Memory.CallVirtualFunction<_ThisVoidFn>(BaseAddress, 2)((IntPtr)BaseAddress);
        public IntPtr CreateInstance() => Memory.CallVirtualFunction<_ThisNoArgPtrFn>(BaseAddress, 3)((IntPtr)BaseAddress);
        public IntPtr GetRwObject() => Memory.CallVirtualFunction<_ThisNoArgPtrFn>(BaseAddress, 5)((IntPtr)BaseAddress);
        public void SetAnimFile(string filename) => Memory.CallVirtualFunction<_ThisStrFn>(BaseAddress, 6)((IntPtr)BaseAddress, filename);
        public void ConvertAnimFileIndex() => Memory.CallVirtualFunction<_ThisVoidFn>(BaseAddress, 7)((IntPtr)BaseAddress);
        public int GetAnimFileIndex() => Memory.CallVirtualFunction<_ThisNoArgPtrFn>(BaseAddress, 8)((IntPtr)BaseAddress).ToInt32();

        /// <summary>Nombre del modelo (m_szName, char[21]).</summary>
        public string Name
        {
            get => Memory.ReadString(BaseAddress + m_szNameOffset, 21);
            set => Memory.WriteString(BaseAddress + m_szNameOffset, value, 21);
        }

        /// <summary>Tipo de modelo (m_nType).</summary>
        public eModelInfoType ModelType
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (eModelInfoType)Memory.ReadSByte(BaseAddress + m_nTypeOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteSByte(BaseAddress + m_nTypeOffset, (sbyte)value);
        }

        /// <summary>Número de efectos 2D (m_nNum2dEffects).</summary>
        public byte Num2dEffects
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadByte(BaseAddress + m_nNum2dEffectsOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteByte(BaseAddress + m_nNum2dEffectsOffset, value);
        }

        /// <summary>¿Es dueño del colmodel? (m_bDoWeOwnTheColModel).</summary>
        public bool DoWeOwnTheColModel
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + m_bDoWeOwnTheColModelOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + m_bDoWeOwnTheColModelOffset, value);
        }

        /// <summary>Puntero al colmodel (m_pColModel).</summary>
        public IntPtr ColModel
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + m_pColModelOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + m_pColModelOffset, value.ToInt32());
        }

        /// <summary>Índice de efecto 2D (m_n2dEffectIndex).</summary>
        public short Effect2dIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_n2dEffectIndexOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_n2dEffectIndexOffset, value);
        }

        /// <summary>Índice de object.dat (m_nObjectDataIndex).</summary>
        public short ObjectDataIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_nObjectDataIndexOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_nObjectDataIndexOffset, value);
        }

        /// <summary>Contador de referencias (m_nRefCount).</summary>
        public ushort RefCount
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt16(BaseAddress + m_nRefCountOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt16(BaseAddress + m_nRefCountOffset, value);
        }

        /// <summary>Índice del TXD (m_nTxdIndex).</summary>
        public short TxdIndex
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt16(BaseAddress + m_nTxdIndexOffset);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt16(BaseAddress + m_nTxdIndexOffset, value);
        }
    }
}
