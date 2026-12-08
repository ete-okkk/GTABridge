using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Generic CLinkList&lt;T&gt; wrapper (Vice City 1.0 EN). Size: <b>0x34</b> for a <c>T</c> of
    /// 4 bytes (which is what plugin-sdk validates: <c>VALIDATE_SIZE(CLinkList&lt;void*&gt;, 0x34)</c>).
    /// <para>
    /// Doubly linked list with sentinel headers and a node pool (<see cref="Links"/>).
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

        /// <summary>Node pool (0x30).</summary>
        public IntPtr Links
        {
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x30);
            set => Memory.WriteInt32(BaseAddress + 0x30, value.ToInt32());
        }

        /// <summary>Pool node at index <paramref name="index"/> (stride = <see cref="CLink{T}._Size"/>).</summary>
        public CLink<T> GetLink(int index) => new CLink<T>(Links.ToInt32() + index * CLink<T>._Size);
    }
}
