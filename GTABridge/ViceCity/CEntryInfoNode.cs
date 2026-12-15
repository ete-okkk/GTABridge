using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CEntryInfoNode wrapper (Vice City 1.0 EN): a node of a <see cref="CEntryInfoList"/>
    /// that records "this node lives in that sector". Layout (plugin-sdk CEntryInfoNode.h):
    /// <c>m_pPtrList</c> @0x0, <c>m_pPtrNode</c> @0x4, <c>m_pSector</c> @0x8,
    /// <c>m_pNext</c> @0xC, <c>m_pPrev</c> @0x10; size 0x14.
    /// </summary>
    public class CEntryInfoNode
    {
        public const int _Size = 0x14;

        public int BaseAddress;

        public CEntryInfoNode(IntPtr baseAddress) { BaseAddress = baseAddress.ToInt32(); }
        public CEntryInfoNode(int baseAddress) { BaseAddress = baseAddress; }

        /// <summary>True when this node address passes the pointer checks (size 0x14 readable).</summary>
        public bool IsValid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.IsValidPointer(BaseAddress, _Size);
        }

        public CPtrList m_pPtrList
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int p;
                return Memory.TryReadPointer(BaseAddress + 0x0, CPtrList._Size, out p)
                    ? new CPtrList(p)
                    : null;
            }
            set
            {
                if (Memory.IsReadable(BaseAddress + 0x0, 4))
                    Memory.WriteInt32(BaseAddress + 0x0, value != null ? value.BaseAddress : 0);
            }
        }

        public CPtrNode m_pPtrNode
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int p;
                return Memory.TryReadPointer(BaseAddress + 0x4, CPtrNode._Size, out p)
                    ? new CPtrNode(p)
                    : null;
            }
            set
            {
                if (Memory.IsReadable(BaseAddress + 0x4, 4))
                    Memory.WriteInt32(BaseAddress + 0x4, value != null ? value.BaseAddress : 0);
            }
        }

        /// <summary>Pointer to the owning <c>CSector</c> (raw address; CSector is a plain aggregate).</summary>
        public IntPtr m_pSector
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int p;
                return Memory.TryReadPointer(BaseAddress + 0x8, CSector._Size, out p)
                    ? (IntPtr)p
                    : IntPtr.Zero;
            }
            set
            {
                if (Memory.IsReadable(BaseAddress + 0x8, 4))
                    Memory.WriteInt32(BaseAddress + 0x8, value.ToInt32());
            }
        }

        public CEntryInfoNode m_pNext
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int p;
                return Memory.TryReadPointer(BaseAddress + 0xC, _Size, out p)
                    ? new CEntryInfoNode(p)
                    : null;
            }
            set
            {
                if (Memory.IsReadable(BaseAddress + 0xC, 4))
                    Memory.WriteInt32(BaseAddress + 0xC, value != null ? value.BaseAddress : 0);
            }
        }

        public CEntryInfoNode m_pPrev
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int p;
                return Memory.TryReadPointer(BaseAddress + 0x10, _Size, out p)
                    ? new CEntryInfoNode(p)
                    : null;
            }
            set
            {
                if (Memory.IsReadable(BaseAddress + 0x10, 4))
                    Memory.WriteInt32(BaseAddress + 0x10, value != null ? value.BaseAddress : 0);
            }
        }

        // CEntryInfoNode::operator new/delete (0x489BD0 / 0x489BB0), cdecl.
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _NewFn(uint size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _DeleteFn(IntPtr data);

        private static _NewFn _NewStorage;
        private static _NewFn _New =>
            _NewStorage ?? (_NewStorage = Memory.CallFunction<_NewFn>(0x489BD0));
        private static _DeleteFn _DeleteStorage;
        private static _DeleteFn _Delete =>
            _DeleteStorage ?? (_DeleteStorage = Memory.CallFunction<_DeleteFn>(0x489BB0));

        public static CEntryInfoNode New()
        {
            IntPtr p = _New((uint)_Size);
            return p != IntPtr.Zero ? new CEntryInfoNode(p) : null;
        }

        public static void Delete(CEntryInfoNode node)
        {
            if (node != null) _Delete((IntPtr)node.BaseAddress);
        }
    }
}
