using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTASDK.ViceCity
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

        public CEntryInfoNode m_pLastEntry
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { int p = Memory.ReadInt32(BaseAddress + 0x0); return p != 0 ? new CEntryInfoNode(p) : null; }
            set => Memory.WriteInt32(BaseAddress + 0x0, value != null ? value.BaseAddress : 0);
        }

        // CEntryInfoList::Flush (0x489B60), thiscall.
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _FlushFn(IntPtr self);
        private static readonly _FlushFn _Flush = Memory.CallFunction<_FlushFn>(0x489B60);

        /// <summary>Removes every entry node (the entry info data is left untouched).</summary>
        public void Flush() => _Flush((IntPtr)BaseAddress);

        /// <summary>Links a node at the tail (inline in the header; ported verbatim).</summary>
        public void Add(CEntryInfoNode node)
        {
            node.m_pNext = null;
            node.m_pPrev = m_pLastEntry;
            if (m_pLastEntry != null)
                m_pLastEntry.m_pNext = node;
            m_pLastEntry = node;
        }

        /// <summary>Unlinks a node (inline in the header; ported verbatim).</summary>
        public void Remove(CEntryInfoNode node)
        {
            if (Memory.ReadInt32(BaseAddress + 0x0) == node.BaseAddress)
                m_pLastEntry = node.m_pPrev;
            if (node.m_pNext != null)
                node.m_pNext.m_pPrev = node.m_pPrev;
            if (node.m_pPrev != null)
                node.m_pPrev.m_pNext = node.m_pNext;
        }
    }
}
