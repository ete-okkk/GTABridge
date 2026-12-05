using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CLinkList&lt;T&gt; wrapper genérico (Vice City 1.0 EN). Tamaño: <b>0x34</b> para <c>T</c> de
    /// 4 bytes (lo que valida plugin-sdk: <c>VALIDATE_SIZE(CLinkList&lt;void*&gt;, 0x34)</c>).
    /// <para>
    /// Lista doblemente enlazada con cabeceras centinela y un pool de nodos (<see cref="Links"/>).
    /// Layout: <c>usedListHead</c> @0x0, <c>usedListTail</c> @0xC, <c>freeListHead</c> @0x18,
    /// <c>freeListTail</c> @0x24, <c>CLink&lt;T&gt;* links</c> @0x30.
    /// </para>
    /// </summary>
    public class CLinkList<T> where T : unmanaged
    {
        public const int _Size = 0x34;

        public int BaseAddress;
        public CLinkList(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CLinkList(int a) { BaseAddress = a; }

        public CLink<T> UsedListHead => new CLink<T>(BaseAddress + 0x0);
        public CLink<T> UsedListTail => new CLink<T>(BaseAddress + 0xC);
        public CLink<T> FreeListHead => new CLink<T>(BaseAddress + 0x18);
        public CLink<T> FreeListTail => new CLink<T>(BaseAddress + 0x24);

        /// <summary>Pool de nodos (0x30).</summary>
        public IntPtr Links
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x30);
            set => Memory.WriteInt32(BaseAddress + 0x30, value.ToInt32());
        }

        /// <summary>Nodo del pool en el índice <paramref name="index"/> (stride = <see cref="CLink{T}._Size"/>).</summary>
        public CLink<T> GetLink(int index) => new CLink<T>(Links.ToInt32() + index * CLink<T>._Size);
    }
}
