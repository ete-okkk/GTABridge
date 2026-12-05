using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CWindModifier wrapper (Vice City 1.0 EN). Size: <b>0x10</b>.
    /// Zona que modifica la dirección/intensidad del viento. Layout verificado contra plugin-sdk (CWindModifiers.h).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CWindModifier
    {
        public const int _Size = 0x10;

        public CVector Pos;   // 0x0
        public int Type;      // 0xC
    }

    /// <summary>
    /// CWindModifiers wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Globales: <c>Array</c> (CWindModifier[16]) @ <b>0x7FFD38</b>, <c>Number</c> @ <b>0xA0D1F0</b>.
    /// Direcciones verificadas contra plugin-sdk (CWindModifiers.h/.cpp) y el binario.
    /// </summary>
    public static class CWindModifiers
    {
        public const int ArrayAddress = 0x7FFD38;   // CWindModifier[16]
        public const int NumberAddress = 0xA0D1F0;
        public const int MaxModifiers = 16;

        public static int Number { get => Memory.ReadInt32(NumberAddress); set => Memory.WriteInt32(NumberAddress, value); }

        public static CWindModifier GetModifier(int i) => Memory.ReadStruct<CWindModifier>(ArrayAddress + i * CWindModifier._Size);
        public static void SetModifier(int i, CWindModifier m) => Memory.WriteStruct(ArrayAddress + i * CWindModifier._Size, m);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _FindWindModifierFn(CVector pos, IntPtr x, IntPtr y);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _RegisterOneFn(CVector pos, int type);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CtorFn(IntPtr _this);

        /// <summary>
        /// CWindModifiers::FindWindModifier — 0x629C90 (<c>CVector</c> por valor; <paramref name="x"/>/<paramref name="y"/>
        /// son <c>float*</c> de salida, pueden ser nulos).
        /// </summary>
        public static bool FindWindModifier(CVector pos, IntPtr x, IntPtr y)
            => Memory.CallFunction<_FindWindModifierFn>(0x629C90)(pos, x, y);

        /// <summary>CWindModifiers::RegisterOne — 0x629E90 (<c>CVector</c> por valor).</summary>
        public static void RegisterOne(CVector pos, int type)
            => Memory.CallFunction<_RegisterOneFn>(0x629E90)(pos, type);

        /// <summary>CWindModifier::CWindModifier — 0x629F70 (thiscall).</summary>
        public static void ConstructModifier(IntPtr address) => Memory.CallFunction<_CtorFn>(0x629F70)(address);
    }
}
