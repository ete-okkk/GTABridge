using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CStore&lt;T&gt; wrapper genérico (Vice City 1.0 EN).
    /// <para>
    /// En plugin-sdk VC <c>CStore</c> es una plantilla <c>CStore&lt;T, int n&gt;</c> (sin layout de
    /// runtime: <c>n</c> es de compilación). En C# no existen parámetros de tipo no-tipo, así que la
    /// capacidad se pasa al construir el wrapper. Layout: <c>int allocPtr</c> @ 0x0, <c>T store[n]</c>
    /// @ 0x4 con <c>stride = sizeof(T)</c>.
    /// </para>
    /// </summary>
    public class CStore<T> where T : unmanaged
    {
        /// <summary>Cabecera antes del array de elementos (<c>allocPtr</c>).</summary>
        public const int StoreOffset = 0x4;

        /// <summary>Tamaño de cada elemento <c>T</c>.</summary>
        public static readonly int ElementSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(T));

        public int BaseAddress;

        /// <summary>Capacidad (<c>n</c>); no se almacena en el objeto, la aporta el llamante.</summary>
        public int Capacity;

        public CStore(IntPtr address, int capacity) { BaseAddress = address.ToInt32(); Capacity = capacity; }
        public CStore(int address, int capacity) { BaseAddress = address; Capacity = capacity; }

        /// <summary>Índice del siguiente elemento libre (contador de asignación).</summary>
        public int AllocPtr
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadInt32(BaseAddress + 0x0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + 0x0, value);
        }

        /// <summary>Dirección del elemento <paramref name="index"/>.</summary>
        public IntPtr GetItem(int index)
        {
            if (index < 0 || index >= Capacity) throw new ArgumentOutOfRangeException(nameof(index));
            return (IntPtr)(BaseAddress + StoreOffset + index * ElementSize);
        }

        /// <summary>Dirección del siguiente elemento libre (incrementa <c>allocPtr</c>).</summary>
        public IntPtr Alloc()
        {
            if (AllocPtr >= Capacity) throw new InvalidOperationException("CStore lleno");
            return (IntPtr)(BaseAddress + StoreOffset + (AllocPtr++) * ElementSize);
        }

        /// <summary>Reinicia el contador de asignación.</summary>
        public void Clear() => AllocPtr = 0;

        /// <summary>Índice del elemento apuntado por <paramref name="item"/>.</summary>
        public int GetIndex(IntPtr item)
            => (item.ToInt32() - (BaseAddress + StoreOffset)) / ElementSize;
    }
}
