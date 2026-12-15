using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPtrList wrapper (Vice City 1.0 EN): singly linked, reversed list of
    /// <see cref="CPtrNode"/>. Layout (plugin-sdk CPtrList.h): <c>m_pHead</c> @0x0; size 0x4.
    /// </summary>
    public class CPtrList
    {
        public const int _Size = 0x4;

        public int BaseAddress;

        public CPtrList(IntPtr baseAddress) { BaseAddress = baseAddress.ToInt32(); }
        public CPtrList(int baseAddress) { BaseAddress = baseAddress; }

        /// <summary>True when the list header address passes the pointer checks.</summary>
        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.IsValidPointer(BaseAddress, _Size);
        }

        public CPtrNode m_pHead
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int p;
                return Memory.TryReadPointer(BaseAddress + 0x0, CPtrNode._Size, out p)
                    ? new CPtrNode(p)
                    : null;
            }
            set
            {
                if (Memory.IsReadable(BaseAddress + 0x0, 4))
                    Memory.WriteInt32(BaseAddress + 0x0, value != null ? value.BaseAddress : 0);
            }
        }

        // CPtrList::Flush (0x4C14B0), thiscall.
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _FlushFn(IntPtr self);
        private static _FlushFn _FlushStorage;
        private static _FlushFn _Flush =>
            _FlushStorage ?? (_FlushStorage = Memory.CallFunction<_FlushFn>(0x4C14B0));

        /// <summary>Removes every node from the list.</summary>
        public void Flush() => _Flush((IntPtr)BaseAddress);

        /// <summary>Links a node at the head (inline in the header; ported verbatim).</summary>
        public void Add(CPtrNode node)
        {
            if (node == null)
                return;

            node.m_pNext = null;
            CPtrNode head = m_pHead;
            node.m_pPrev = head;
            if (head != null)
                head.m_pNext = node;
            m_pHead = node;
        }

        /// <summary>Unlinks a node (inline in the header; ported verbatim).</summary>
        public void Remove(CPtrNode node)
        {
            if (node == null)
                return;

            if (Memory.IsReadable(BaseAddress + 0x0, 4) &&
                Memory.ReadInt32(BaseAddress + 0x0) == node.BaseAddress)
            {
                m_pHead = node.m_pPrev;
            }

            CPtrNode next = node.m_pNext;
            CPtrNode prev = node.m_pPrev;
            if (next != null)
                next.m_pPrev = prev;
            if (prev != null)
                prev.m_pNext = next;
        }

        public CPtrNode GetNode() => m_pHead;

        /// <summary>
        /// Walks the list from the head following <c>m_pPrev</c>, which is the link
        /// <see cref="Add"/> maintains (the plugin-sdk list is built "backwards": the head is
        /// the newest node and <c>m_pPrev</c> reaches the older ones). Every node is validated
        /// and the walk stops on a corrupt link, a cycle or <see cref="Memory.DefaultMaxListNodes"/>.
        /// </summary>
        public IEnumerable<CPtrNode> Nodes()
        {
            int head;
            if (!Memory.TryReadPointer(BaseAddress + 0x0, CPtrNode._Size, out head))
                yield break;

            foreach (int node in Memory.WalkLinkedList(head, CPtrNode._Size, 0x8))
                yield return new CPtrNode(node);
        }
    }
}
