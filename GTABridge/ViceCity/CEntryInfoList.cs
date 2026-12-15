using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CEntryInfoList wrapper (Vice City 1.0 EN): reversed list of
    /// <see cref="CEntryInfoNode"/>. Layout (plugin-sdk CEntryInfoList.h):
    /// <c>m_pLastEntry</c> @0x0; size 0x4.
    /// </summary>
    public class CEntryInfoList
    {
        public const int _Size = 0x4;

        public int BaseAddress;

        public CEntryInfoList(IntPtr baseAddress) { BaseAddress = baseAddress.ToInt32(); }
        public CEntryInfoList(int baseAddress) { BaseAddress = baseAddress; }

        /// <summary>True when the list header address passes the pointer checks.</summary>
        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.IsValidPointer(BaseAddress, _Size);
        }

        public CEntryInfoNode m_pLastEntry
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int p;
                return Memory.TryReadPointer(BaseAddress + 0x0, CEntryInfoNode._Size, out p)
                    ? new CEntryInfoNode(p)
                    : null;
            }
            set
            {
                if (Memory.IsReadable(BaseAddress + 0x0, 4))
                    Memory.WriteInt32(BaseAddress + 0x0, value != null ? value.BaseAddress : 0);
            }
        }

        // CEntryInfoList::Flush (0x489B60), thiscall.
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _FlushFn(IntPtr self);
        private static _FlushFn _FlushStorage;
        private static _FlushFn _Flush =>
            _FlushStorage ?? (_FlushStorage = Memory.CallFunction<_FlushFn>(0x489B60));

        /// <summary>Removes every entry node (the entry info data is left untouched).</summary>
        public void Flush() => _Flush((IntPtr)BaseAddress);

        /// <summary>Links a node at the tail (inline in the header; ported verbatim).</summary>
        public void Add(CEntryInfoNode node)
        {
            if (node == null)
                return;

            CEntryInfoNode last = m_pLastEntry;
            node.m_pNext = null;
            node.m_pPrev = last;
            if (last != null)
                last.m_pNext = node;
            m_pLastEntry = node;
        }

        /// <summary>Unlinks a node (inline in the header; ported verbatim).</summary>
        public void Remove(CEntryInfoNode node)
        {
            if (node == null)
                return;

            if (Memory.IsReadable(BaseAddress + 0x0, 4) &&
                Memory.ReadInt32(BaseAddress + 0x0) == node.BaseAddress)
            {
                m_pLastEntry = node.m_pPrev;
            }

            CEntryInfoNode next = node.m_pNext;
            CEntryInfoNode prev = node.m_pPrev;
            if (next != null)
                next.m_pPrev = prev;
            if (prev != null)
                prev.m_pNext = next;
        }

        /// <summary>
        /// Walks the list from the tail following <c>m_pPrev</c>, which is the link
        /// <see cref="Add"/> maintains. Every node is validated and the walk stops on a corrupt
        /// link, a cycle or <see cref="Memory.DefaultMaxListNodes"/>.
        /// </summary>
        public IEnumerable<CEntryInfoNode> Nodes()
        {
            int head;
            if (!Memory.TryReadPointer(BaseAddress + 0x0, CEntryInfoNode._Size, out head))
                yield break;

            foreach (int node in Memory.WalkLinkedList(head, CEntryInfoNode._Size, 0x10))
                yield return new CEntryInfoNode(node);
        }
    }
}
