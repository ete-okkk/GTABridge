using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CDummy wrapper (Vice City 1.0 EN). Size: <b>0x68</b> (extiende CEntity).
    /// Direcciones verificadas contra plugin-sdk (CDummy.h/.cpp) y el binario
    /// (<c>operator new</c> 0x4877B0 usa el pool de dummies @0x97F25C).
    /// </summary>
    public class CDummy : CEntity
    {
        public new const uint _Size = 0x68;

        public CDummy(IntPtr address) : base(address) { }
        public CDummy(int address) : base((IntPtr)address) { }

        /// <summary>m_collisionList (CEntryInfoList, 0x4) @0x64.</summary>
        public CEntryInfoList CollisionList => new CEntryInfoList(BaseAddress + 0x64);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _NewFn(uint size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _ThisCtorFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _PtrBoolFn(IntPtr p);

        /// <summary>CDummy::operator new — 0x4877B0.</summary>
        public static IntPtr OperatorNew(uint size) => Memory.CallFunction<_NewFn>(0x4877B0)(size);

        /// <summary>CDummy::CDummy — 0x4877E0.</summary>
        public static void Construct(IntPtr address) => Memory.CallFunction<_ThisCtorFn>(0x4877E0)(address);

        /// <summary>IsDummyPointerValid — 0x487460.</summary>
        public static bool IsDummyPointerValid(CDummy dummy)
            => Memory.CallFunction<_PtrBoolFn>(0x487460)(dummy != null ? (IntPtr)dummy.BaseAddress : IntPtr.Zero);
    }
}
