using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTASDK.ViceCity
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

        public CPtrNode m_pHead
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { int p = Memory.ReadInt32(BaseAddress + 0x0); return p != 0 ? new CPtrNode(p) : null; }
            set => Memory.WriteInt32(BaseAddress + 0x0, value != null ? value.BaseAddress : 0);
        }

        // CPtrList::Flush (0x4C14B0), thiscall.
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _FlushFn(IntPtr self);
        private static readonly _FlushFn _Flush = Memory.CallFunction<_FlushFn>(0x4C14B0);

        /// <summary>Removes every node from the list.</summary>
        public void Flush() => _Flush((IntPtr)BaseAddress);

        /// <summary>Links a node at the head (inline in the header; ported verbatim).</summary>
        public void Add(CPtrNode node)
        {
            node.m_pNext = null;
            node.m_pPrev = m_pHead;
            if (m_pHead != null)
                m_pHead.m_pNext = node;
            m_pHead = node;
        }

        /// <summary>Unlinks a node (inline in the header; ported verbatim).</summary>
        public void Remove(CPtrNode node)
        {
            if (Memory.ReadInt32(BaseAddress + 0x0) == node.BaseAddress)
                m_pHead = node.m_pPrev;
            if (node.m_pNext != null)
                node.m_pNext.m_pPrev = node.m_pPrev;
            if (node.m_pPrev != null)
                node.m_pPrev.m_pNext = node.m_pNext;
        }

        public CPtrNode GetNode() => m_pHead;
    }
}
