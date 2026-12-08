using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Generic CStore&lt;T&gt; wrapper (Vice City 1.0 EN).
    /// <para>
    /// In plugin-sdk VC <c>CStore</c> is a template <c>CStore&lt;T, int n&gt;</c> (no runtime
    /// layout: <c>n</c> is compile-time). C# has no non-type type parameters, so the
    /// capacity is passed when constructing the wrapper. Layout: <c>int allocPtr</c> @ 0x0, <c>T store[n]</c>
    /// @ 0x4 with <c>stride = sizeof(T)</c>.
    /// </para>
    /// </summary>
    public class CStore<T> where T : unmanaged
    {
        /// <summary>Header before the element array (<c>allocPtr</c>).</summary>
        public const int StoreOffset = 0x4;

        /// <summary>Size of each element <c>T</c>.</summary>
        public static readonly int ElementSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(T));

        public int BaseAddress;

        /// <summary>Capacity (<c>n</c>); it is not stored in the object, the caller provides it.</summary>
        public int Capacity;

        public CStore(IntPtr address, int capacity) { BaseAddress = address.ToInt32(); Capacity = capacity; }
        public CStore(int address, int capacity) { BaseAddress = address; Capacity = capacity; }

        /// <summary>Index of the next free element (allocation counter).</summary>
        public int AllocPtr
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + 0x0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + 0x0, value);
        }

        /// <summary>Address of element <paramref name="index"/>.</summary>
        public IntPtr GetItem(int index)
        {
            if (index < 0 || index >= Capacity) throw new ArgumentOutOfRangeException(nameof(index));
            return (IntPtr)(BaseAddress + StoreOffset + index * ElementSize);
        }

        /// <summary>Address of the next free element (increments <c>allocPtr</c>).</summary>
        public IntPtr Alloc()
        {
            if (AllocPtr >= Capacity) throw new InvalidOperationException("CStore is full");
            return (IntPtr)(BaseAddress + StoreOffset + (AllocPtr++) * ElementSize);
        }

        /// <summary>Resets the allocation counter.</summary>
        public void Clear() => AllocPtr = 0;

        /// <summary>Index of the element pointed to by <paramref name="item"/>.</summary>
        public int GetIndex(IntPtr item)
            => (item.ToInt32() - (BaseAddress + StoreOffset)) / ElementSize;
    }
}
