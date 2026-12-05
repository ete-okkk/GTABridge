using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CMousePointerStateHelper wrapper (Vice City 1.0 EN). Size: <b>0x2</b> (<c>#pragma pack(1)</c>).
    /// Singleton global <c>MousePointerStateHelper</c> @ <b>0xA10A4C</b>.
    /// Direcciones verificadas contra plugin-sdk (CMousePointerStateHelper.h/.cpp) y el binario.
    /// </summary>
    public class CMousePointerStateHelper
    {
        public const int _Size = 0x2;
        public const int InstanceAddress = 0xA10A4C;

        public static CMousePointerStateHelper Instance => new CMousePointerStateHelper(InstanceAddress);

        public int BaseAddress;
        public CMousePointerStateHelper(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CMousePointerStateHelper(int a) { BaseAddress = a; }

        public bool InvertV { get => Memory.Read1bBool(BaseAddress + 0x0); set => Memory.Write1bBool(BaseAddress + 0x0, value); }
        public bool InvertH { get => Memory.Read1bBool(BaseAddress + 0x1); set => Memory.Write1bBool(BaseAddress + 0x1, value); }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _GetMouseSetUpFn(IntPtr _this, ref CMouseControllerState ret);

        /// <summary>CMousePointerStateHelper::GetMouseSetUp — 0x4ADA20 (retorno oculto por puntero).</summary>
        public CMouseControllerState GetMouseSetUp()
        {
            var ret = new CMouseControllerState();
            Memory.CallFunction<_GetMouseSetUpFn>(0x4ADA20)((IntPtr)BaseAddress, ref ret);
            return ret;
        }
    }
}
