using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Generic CLink&lt;T&gt; wrapper (Vice City 1.0 EN). Node size: <b>0xC</b> for a
    /// <c>T</c> of 4 bytes (e.g. <c>void*</c>, which is what plugin-sdk validates:
    /// <c>VALIDATE_SIZE(CLink&lt;void*&gt;, 0xC)</c>).
    /// <para>
    /// Node of a doubly linked list used by <see cref="CLinkList{T}"/>.
    /// Layout: <c>T data</c> @0x0, <c>CLink&lt;T&gt;* prev</c> @0x4, <c>CLink&lt;T&gt;* next</c> @0x8.
    /// </para>
    /// </summary>
    public class CLink<T> where T : unmanaged
    {
        public const int _Size = 0xC;
        public const int PrevOffset = 0x4;
        public const int NextOffset = 0x8;

        public int BaseAddress;
        public CLink(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CLink(int a) { BaseAddress = a; }

        /// <summary>Stored data (0x0).</summary>
        public T Data
        {
            get => Memory.ReadStruct<T>(BaseAddress + 0x0);
            set => Memory.WriteStruct(BaseAddress + 0x0, value);
        }

        /// <summary>Previous node (0x4).</summary>
        public CLink<T> Prev
        {
            get { int p = Memory.ReadInt32(BaseAddress + PrevOffset); return p != 0 ? new CLink<T>(p) : null; }
            set => Memory.WriteInt32(BaseAddress + PrevOffset, value != null ? value.BaseAddress : 0);
        }

        /// <summary>Next node (0x8).</summary>
        public CLink<T> Next
        {
            get { int p = Memory.ReadInt32(BaseAddress + NextOffset); return p != 0 ? new CLink<T>(p) : null; }
            set => Memory.WriteInt32(BaseAddress + NextOffset, value != null ? value.BaseAddress : 0);
        }
    }
}
