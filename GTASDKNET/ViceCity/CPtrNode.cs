using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTASDK.ViceCity
{
    /// <summary>
    /// CPtrNode wrapper (Vice City 1.0 EN): one node of a <see cref="CPtrList"/>.
    /// Layout (plugin-sdk CPtrNode.h): <c>m_pVoid</c> @0x0, <c>m_pNext</c> @0x4,
    /// <c>m_pPrev</c> @0x8; size 0xC.
    /// </summary>
    public class CPtrNode
    {
        public const int _Size = 0xC;

        public int BaseAddress;

        public CPtrNode(IntPtr baseAddress) { BaseAddress = baseAddress.ToInt32(); }
        public CPtrNode(int baseAddress) { BaseAddress = baseAddress; }

        /// <summary>Usually a pointer to a <c>CEntity</c>.</summary>
        public IntPtr m_pVoid
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x0);
            set => Memory.WriteInt32(BaseAddress + 0x0, value.ToInt32());
        }

        public CPtrNode m_pNext
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { int p = Memory.ReadInt32(BaseAddress + 0x4); return p != 0 ? new CPtrNode(p) : null; }
            set => Memory.WriteInt32(BaseAddress + 0x4, value != null ? value.BaseAddress : 0);
        }

        public CPtrNode m_pPrev
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { int p = Memory.ReadInt32(BaseAddress + 0x8); return p != 0 ? new CPtrNode(p) : null; }
            set => Memory.WriteInt32(BaseAddress + 0x8, value != null ? value.BaseAddress : 0);
        }

        // CPtrNode::operator new/delete (0x4C1520 / 0x4C1500), cdecl.
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _NewFn(uint size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _DeleteFn(IntPtr data);

        private static readonly _NewFn _New = Memory.CallFunction<_NewFn>(0x4C1520);
        private static readonly _DeleteFn _Delete = Memory.CallFunction<_DeleteFn>(0x4C1500);

        public static CPtrNode New()
        {
            IntPtr p = _New((uint)_Size);
            return p != IntPtr.Zero ? new CPtrNode(p) : null;
        }

        public static void Delete(CPtrNode node)
        {
            if (node != null) _Delete((IntPtr)node.BaseAddress);
        }
    }
}
