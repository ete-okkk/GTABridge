using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPool&lt;A, B&gt; wrapper (Vice City 1.0 EN), used by <see cref="CPools"/>.
    /// Layout (plugin-sdk CPool.h): <c>m_pObjects</c> @0x0, <c>m_byteMap</c> @0x4,
    /// <c>m_nSize</c> @0x8, <c>m_nFirstFree</c> @0xC; size 0x10.
    ///
    /// R* terminology: <c>JustIndex</c> = Index, <c>Index</c> = Id, <c>Ref</c> = handle.
    /// Every slot has a flag byte packing <c>nId</c> (bits 0..6) and <c>bEmpty</c> (bit 7);
    /// the SCM handle/ref is <c>(slotIndex &lt;&lt; 8) | flagByte</c>.
    ///
    /// C++ is templated by the object type, but a pool only ever stores raw pointers/
    /// counters, so this wrapper is non-generic; pass the object stride in
    /// <see cref="ObjectSize"/> when you need <see cref="GetAt"/>.
    /// </summary>
    public class CPool
    {
        public const int _Size = 0x10;

        /// <summary>Address of the CPool header (not of the pooled objects).</summary>
        public int BaseAddress;

        /// <summary>sizeof(B): stride of the <c>m_pObjects</c> array. Needed by <see cref="GetAt"/>.</summary>
        public int ObjectSize;

        public CPool(IntPtr baseAddress, int objectSize = 0) { BaseAddress = baseAddress.ToInt32(); ObjectSize = objectSize; }
        public CPool(int baseAddress, int objectSize = 0) { BaseAddress = baseAddress; ObjectSize = objectSize; }

        public IntPtr m_pObjects
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x0);
            set => Memory.WriteInt32(BaseAddress + 0x0, value.ToInt32());
        }

        public IntPtr m_byteMap
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x4);
            set => Memory.WriteInt32(BaseAddress + 0x4, value.ToInt32());
        }

        public int m_nSize
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + 0x8);
            set => Memory.WriteInt32(BaseAddress + 0x8, value);
        }

        public int m_nFirstFree
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + 0xC);
            set => Memory.WriteInt32(BaseAddress + 0xC, value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private byte FlagAt(int idx) => Memory.ReadByte(m_byteMap.ToInt32() + idx);

        /// <summary>True when the specified slot holds no object.</summary>
        public bool IsFreeSlotAtIndex(int idx) => (FlagAt(idx) & 0x80) != 0;

        public void SetFreeAt(int idx, bool free)
        {
            byte b = FlagAt(idx);
            Memory.WriteByte(m_byteMap.ToInt32() + idx, free ? (byte)(b | 0x80) : (byte)(b & 0x7F));
        }

        /// <summary>7-bit generation id of the slot.</summary>
        public byte GetIdAt(int idx) => (byte)(FlagAt(idx) & 0x7F);

        public void SetIdAt(int idx, byte id)
            => Memory.WriteByte(m_byteMap.ToInt32() + idx, (byte)((FlagAt(idx) & 0x80) | (id & 0x7F)));

        /// <summary>Slot index of the given object pointer.</summary>
        public int GetIndex(IntPtr pObject)
            => (pObject.ToInt32() - m_pObjects.ToInt32()) / (ObjectSize == 0 ? 1 : ObjectSize);

        /// <summary>Pointer to the object at the given index, or <see cref="IntPtr.Zero"/> if the slot is free.</summary>
        public IntPtr GetAt(int idx)
            => IsFreeSlotAtIndex(idx) ? IntPtr.Zero : (IntPtr)(m_pObjects.ToInt32() + idx * ObjectSize);

        /// <summary>Allocates a free object and returns its address (null when the pool is full).</summary>
        public IntPtr New()
        {
            bool reachedTop = false;
            do
            {
                if (++m_nFirstFree >= m_nSize)
                {
                    if (reachedTop)
                    {
                        m_nFirstFree = -1;
                        return IntPtr.Zero;
                    }
                    reachedTop = true;
                    m_nFirstFree = 0;
                }
            } while (!IsFreeSlotAtIndex(m_nFirstFree));

            SetFreeAt(m_nFirstFree, false);
            SetIdAt(m_nFirstFree, (byte)((GetIdAt(m_nFirstFree) + 1) & 0x7F));
            return (IntPtr)(m_pObjects.ToInt32() + m_nFirstFree * ObjectSize);
        }

        /// <summary>Marks the SCM handle slot as used and advances <c>m_nFirstFree</c>.</summary>
        public IntPtr New(int rRef)
        {
            IntPtr result = (IntPtr)(m_pObjects.ToInt32() + (rRef >> 8) * ObjectSize);
            int slot = rRef >> 8;
            SetFreeAt(slot, false);
            SetIdAt(slot, (byte)((GetIdAt(slot) + 1) & 0x7F));

            m_nFirstFree = 0;
            while (m_nFirstFree < m_nSize && !IsFreeSlotAtIndex(m_nFirstFree))
                ++m_nFirstFree;
            return result;
        }

        public void Delete(IntPtr pObject)
        {
            int idx = GetIndex(pObject);
            SetFreeAt(idx, true);
            if (idx < m_nFirstFree)
                m_nFirstFree = idx;
        }

        /// <summary>SCM handle/ref of the object: <c>(index &lt;&lt; 8) | flagByte</c>.</summary>
        public int GetRef(IntPtr pObject)
        {
            int idx = GetIndex(pObject);
            // A pointer that is not inside the pool (a ped just deleted, a script's stack
            // pointer...) would make FlagAt read past the byte map. Say "no handle" instead.
            if (idx < 0 || idx >= m_nSize)
                return -1;
            return (idx << 8) + FlagAt(idx);
        }

        /// <summary>Object pointer for the SCM handle, or <see cref="IntPtr.Zero"/> if stale.</summary>
        public IntPtr GetAtRef(int r)
        {
            int slot = r >> 8;
            if (slot < 0 || slot >= m_nSize || FlagAt(slot) != (r & 0xFF))
                return IntPtr.Zero;
            return (IntPtr)(m_pObjects.ToInt32() + slot * ObjectSize);
        }

        public uint GetNoOfUsedSpaces()
        {
            uint counter = 0;
            for (int i = 0; i < m_nSize; ++i)
                if (!IsFreeSlotAtIndex(i))
                    ++counter;
            return counter;
        }

        public uint GetNoOfFreeSpaces() => (uint)(m_nSize - GetNoOfUsedSpaces());

        /// <summary>Marks every slot as free (does not free the backing memory).</summary>
        public void Clear()
        {
            for (int i = 0; i < m_nSize; i++)
                SetFreeAt(i, true);
        }

        public bool IsObjectValid(IntPtr obj)
        {
            int slot = GetIndex(obj);
            return slot >= 0 && slot < m_nSize && !IsFreeSlotAtIndex(slot);
        }
    }
}
