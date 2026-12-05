using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CEscalators wrapper (Vice City 1.0 EN). Todo estático/instancia (AddOne/Update son thiscall).
    /// Global `NumEscalators` @ <b>0x9786A4</b>. Direcciones de plugin-sdk (CEscalators.h/.cpp).
    /// </summary>
    public static class CEscalators
    {
        public const int NumEscalatorsAddress = 0x9786A4;

        public static int NumEscalators
        {
            get => Memory.ReadInt32(NumEscalatorsAddress);
            set => Memory.WriteInt32(NumEscalatorsAddress, value);
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _AddOneFn(IntPtr _this, ref CVector a0, ref CVector a1, ref CVector a2, ref CVector a3,
            [MarshalAs(UnmanagedType.U1)] bool a4);

        /// <summary>CEscalators::Init — 0x54B460.</summary>
        public static void Init() => Memory.CallFunction<_VoidFn>(0x54B460)();
        /// <summary>CEscalators::Shutdown — 0x54B3A0.</summary>
        public static void Shutdown() => Memory.CallFunction<_VoidFn>(0x54B3A0)();

        /// <summary>CEscalators::AddOne — 0x54B0A0 (thiscall).</summary>
        public static void AddOne(IntPtr _this, ref CVector a0, ref CVector a1, ref CVector a2, ref CVector a3, bool a4)
            => Memory.CallFunction<_AddOneFn>(0x54B0A0)(_this, ref a0, ref a1, ref a2, ref a3, a4);

        /// <summary>CEscalators::Update — 0x54A9B0 (thiscall).</summary>
        public static void Update(IntPtr _this) => Memory.CallFunction<_ThisVoidFn>(0x54A9B0)(_this);
    }
}
