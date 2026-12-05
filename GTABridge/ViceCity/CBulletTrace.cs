using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CBulletTrace wrapper (Vice City 1.0 EN). Size: <b>0x2C</b>.
    /// Layout verificado contra plugin-sdk (CBulletTrace.h) y el binario
    /// (<c>CBulletTraces::Init</c> 0x573E80 escribe <c>m_bExist</c>@0x18 con stride 0x2C sobre 0x8118D0).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct CBulletTrace
    {
        public const uint _Size = 0x2C;

        public CVector Origin;          // 0x0
        public CVector Target;          // 0xC
        public bool Exists;             // 0x18
        private byte _pad19;            // 0x19
        private byte _pad1A;            // 0x1A
        private byte _pad1B;            // 0x1B
        public uint CreationTime;       // 0x1C
        public uint LifeTime;           // 0x20
        public float Radius;            // 0x24
        public byte Transparency;       // 0x28
        private byte _pad29;            // 0x29
        private byte _pad2A;            // 0x2A
        private byte _pad2B;            // 0x2B
    }

    /// <summary>
    /// CBulletTraces wrapper (Vice City 1.0 EN). Todo estático (cdecl).
    /// Direcciones/globales verificados contra plugin-sdk (CBulletTraces.h/.cpp).
    /// </summary>
    public static class CBulletTraces
    {
        /// <summary>CBulletTraces::aTraces — CBulletTrace[16] @ 0x8118D0.</summary>
        public const int TracesAddress = 0x8118D0;
        public const int MaxTraces = 16;

        /// <summary>TraceIndexList (RwImVertexIndex[48]) @ 0x699078.</summary>
        public const int TraceIndexListAddress = 0x699078;
        /// <summary>TraceVertices (RwIm3DVertex[10]) @ 0x77EC54.</summary>
        public const int TraceVerticesAddress = 0x77EC54;

        public static CBulletTrace GetTrace(int i) => Memory.ReadStruct<CBulletTrace>(TracesAddress + i * (int)CBulletTrace._Size);

        // --- Funciones (cdecl) ---
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _AddTraceFrFn(ref CVector origin, ref CVector target, float radius, uint time, byte transparency);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _AddTraceEntityFn(ref CVector origin, ref CVector target, int weaponType, IntPtr entity);

        /// <summary>CBulletTraces::AddTrace (radio/tiempo) — 0x573910.</summary>
        public static void AddTrace(ref CVector origin, ref CVector target, float radius, uint time, byte transparency)
            => Memory.CallFunction<_AddTraceFrFn>(0x573910)(ref origin, ref target, radius, time, transparency);

        /// <summary>CBulletTraces::AddTrace (por arma/entidad) — 0x573D40.</summary>
        public static void AddTrace(ref CVector origin, ref CVector target, eWeaponType weaponType, CEntity entity)
            => Memory.CallFunction<_AddTraceEntityFn>(0x573D40)(ref origin, ref target, (int)weaponType,
                entity != null ? (IntPtr)entity.BaseAddress : IntPtr.Zero);

        /// <summary>CBulletTraces::Init — 0x573E80.</summary>
        public static void Init() => Memory.CallFunction<_VoidFn>(0x573E80)();

        /// <summary>CBulletTraces::Render — 0x5729F0.</summary>
        public static void Render() => Memory.CallFunction<_VoidFn>(0x5729F0)();
    }
}
