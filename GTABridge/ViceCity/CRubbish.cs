using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CRubbish wrapper (Vice City 1.0 EN). Everything is static (cdecl).
    /// Globals: `aSheets` @ <b>0x7F92F8</b>, <c>Start/End*List</c> lists, `gpRubbishTexture` @ <b>0x7DC0B8</b>.
    /// Addresses verified against plugin-sdk (CRubbish.h/.cpp) and the binary.
    /// </summary>
    public static class CRubbish
    {
        public const int SheetsAddress = 0x7F92F8;
        public const int StartMoversListAddress = 0xA0D184;
        public const int EndMoversListAddress = 0xA0D244;
        public const int StartEmptyListAddress = 0xA0D334;
        public const int EndStaticsListAddress = 0xA0D8D4;
        public const int EndEmptyListAddress = 0xA0D9D0;
        public const int StartStaticsListAddress = 0xA0FCB0;
        public const int RubbishTextureAddress = 0x7DC0B8;

        /// <summary>aSheets — COneSheet[32] @ 0x7F92F8.</summary>
        public static COneSheet GetSheet(int i) => new COneSheet(SheetsAddress + i * (int)COneSheet._Size);

        public static COneSheet StartMoversList => new COneSheet(StartMoversListAddress);
        public static COneSheet EndMoversList => new COneSheet(EndMoversListAddress);
        public static COneSheet StartEmptyList => new COneSheet(StartEmptyListAddress);
        public static COneSheet EndStaticsList => new COneSheet(EndStaticsListAddress);
        public static COneSheet EndEmptyList => new COneSheet(EndEmptyListAddress);
        public static COneSheet StartStaticsList => new COneSheet(StartStaticsListAddress);

        /// <summary>gpRubbishTexture — int[4] @ 0x7DC0B8.</summary>
        public static IntPtr RubbishTexture => (IntPtr)RubbishTextureAddress;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _BoolFn([MarshalAs(UnmanagedType.U1)] bool b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VehFn(IntPtr vehicle);

        /// <summary>CRubbish::Render — 0x567F20.</summary>
        public static void Render() => Memory.CallFunction<_VoidFn>(0x567F20)();
        /// <summary>CRubbish::SetVisibility — 0x567AF0.</summary>
        public static void SetVisibility(bool visibility) => Memory.CallFunction<_BoolFn>(0x567AF0)(visibility);
        /// <summary>CRubbish::Shutdown — 0x568C00.</summary>
        public static void Shutdown() => Memory.CallFunction<_VoidFn>(0x568C00)();
        /// <summary>CRubbish::Update — 0x568550.</summary>
        public static void Update() => Memory.CallFunction<_VoidFn>(0x568550)();
        /// <summary>CRubbish::StirUp — 0x567B00.</summary>
        public static void StirUp(CVehicle vehicle)
            => Memory.CallFunction<_VehFn>(0x567B00)(vehicle != null ? (IntPtr)vehicle.BaseAddress : IntPtr.Zero);
    }
}
