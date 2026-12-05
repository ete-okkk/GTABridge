using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CFire wrapper (Vice City 1.0 EN). Size: <b>0x30</b>.
    /// Offsets y direcciones verificados contra plugin-sdk (CFire.h/.cpp).
    /// </summary>
    public class CFire
    {
        public const uint _Size = 0x30;

        public int BaseAddress;

        public CFire(IntPtr address) => BaseAddress = address.ToInt32();
        public CFire(int address) => BaseAddress = address;

        public bool Active
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x0);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x0, value);
        }

        public bool CreatedByScript
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x1);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x1, value);
        }

        public bool Moves
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x2);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x2, value);
        }

        public bool MakesNoise
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x3);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x3, value);
        }

        public CVector Position
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadVector(BaseAddress + 0x4);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteVector(BaseAddress + 0x4, value);
        }

        public IntPtr EntityTarget
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x10);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + 0x10, value.ToInt32());
        }

        public IntPtr EntityCreator
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x14);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteInt32(BaseAddress + 0x14, value.ToInt32());
        }

        public uint TimeToBurn
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + 0x18);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + 0x18, value);
        }

        public uint ShadowTimer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + 0x1C);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + 0x1C, value);
        }

        public uint PeriodTimer
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadUInt32(BaseAddress + 0x20);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteUInt32(BaseAddress + 0x20, value);
        }

        public float ParticleSize
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + 0x24);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + 0x24, value);
        }

        public float Strength
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.ReadFloat(BaseAddress + 0x28);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.WriteFloat(BaseAddress + 0x28, value);
        }

        public bool BeingExtinguished
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Memory.Read1bBool(BaseAddress + 0x2C);
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set => Memory.Write1bBool(BaseAddress + 0x2C, value);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        /// <summary>CFire::Extinguish() — 0x48E5D0.</summary>
        public void Extinguish() => Memory.CallFunction<_ThisVoidFn>(0x48E5D0)((IntPtr)BaseAddress);

        /// <summary>CFire::ProcessFire() — 0x48E690.</summary>
        public void ProcessFire() => Memory.CallFunction<_ThisVoidFn>(0x48E690)((IntPtr)BaseAddress);

        /// <summary>Construye un CFire en la memoria dada (ctor 0x48F290).</summary>
        public static CFire Create(IntPtr memory)
        {
            Memory.CallFunction<_ThisVoidFn>(0x48F290)(memory);
            return new CFire(memory);
        }
    }

    /// <summary>
    /// CFireManager wrapper (Vice City 1.0 EN). Size: <b>0xAE4</b> (58 CFire + m_nMaxFireGenerationsAllowed).
    /// Instancia global <c>gFireManager</c> @ <b>0x97F8A0</b>. Direcciones de plugin-sdk (CFireManager.cpp).
    /// </summary>
    public class CFireManager
    {
        public const uint _Size = 0xAE4;
        public const int MaxNumFires = 58;
        public const int FireManagerAddress = 0x97F8A0;

        private static readonly CFireManager _gFireManager = new CFireManager(FireManagerAddress);

        public int BaseAddress;

        public CFireManager(IntPtr address) => BaseAddress = address.ToInt32();
        public CFireManager(int address) => BaseAddress = address;

        /// <summary>Instancia global <c>gFireManager</c> @ 0x97F8A0.</summary>
        public static CFireManager FireManager => _gFireManager;

        public CFire GetFire(int index) => new CFire(BaseAddress + index * (int)CFire._Size);

        public uint MaxFireGenerationsAllowed
        {
            get => Memory.ReadUInt32(BaseAddress + 0xAE0);
            set => Memory.WriteUInt32(BaseAddress + 0xAE0, value);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _FindNearestFireFn(IntPtr _this, ref CVector position, IntPtr range);
        /// <summary>CFireManager::FindNearestFire(CVector const&amp;, float*) — 0x48F170.</summary>
        public CFire FindNearestFire(ref CVector position, IntPtr range)
        {
            IntPtr p = Memory.CallFunction<_FindNearestFireFn>(0x48F170)((IntPtr)BaseAddress, ref position, range);
            return p == IntPtr.Zero ? null : new CFire(p);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _FindFurthestFireFn(IntPtr _this, CVector posn, float range1, float range2);
        /// <summary>CFireManager::FindFurthestFire_NeverMindFireMen(CVector,float,float) — 0x48F0A0.</summary>
        public CFire FindFurthestFire_NeverMindFireMen(CVector posn, float range1, float range2)
        {
            IntPtr p = Memory.CallFunction<_FindFurthestFireFn>(0x48F0A0)((IntPtr)BaseAddress, posn, range1, range2);
            return p == IntPtr.Zero ? null : new CFire(p);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVecFloatVoidFn(IntPtr _this, CVector point, float range);
        /// <summary>CFireManager::ExtinguishPoint(CVector,float) — 0x48E520.</summary>
        public void ExtinguishPoint(CVector point, float range) => Memory.CallFunction<_ThisVecFloatVoidFn>(0x48E520)((IntPtr)BaseAddress, point, range);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisVecFloatBoolFn(IntPtr _this, CVector point, float range);
        /// <summary>CFireManager::ExtinguishPointWithWater(CVector,float) — 0x48E350.</summary>
        public bool ExtinguishPointWithWater(CVector point, float range) => Memory.CallFunction<_ThisVecFloatBoolFn>(0x48E350)((IntPtr)BaseAddress, point, range);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ThisShortBoolFn(IntPtr _this, short fireIndex);
        /// <summary>CFireManager::IsScriptFireExtinguished(short) — 0x48E190.</summary>
        public bool IsScriptFireExtinguished(short fireIndex) => Memory.CallFunction<_ThisShortBoolFn>(0x48E190)((IntPtr)BaseAddress, fireIndex);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisShortVoidFn(IntPtr _this, short fireIndex);
        /// <summary>CFireManager::RemoveScriptFire(short) — 0x48E170.</summary>
        public void RemoveScriptFire(short fireIndex) => Memory.CallFunction<_ThisShortVoidFn>(0x48E170)((IntPtr)BaseAddress, fireIndex);

        /// <summary>CFireManager::RemoveAllScriptFires() — 0x48E130.</summary>
        public void RemoveAllScriptFires() => Memory.CallFunction<_ThisVoidFn>(0x48E130)((IntPtr)BaseAddress);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _StartFirePointFn(IntPtr _this, CVector point, float size, bool bMoves);
        /// <summary>CFireManager::StartFire(CVector,float,bool) — 0x48EFE0.</summary>
        public CFire StartFire(CVector point, float size, bool bMoves)
        {
            IntPtr p = Memory.CallFunction<_StartFirePointFn>(0x48EFE0)((IntPtr)BaseAddress, point, size, bMoves);
            return p == IntPtr.Zero ? null : new CFire(p);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate IntPtr _StartFireEntityFn(IntPtr _this, IntPtr target, IntPtr creator, float size, bool bMoves);
        /// <summary>CFireManager::StartFire(CEntity*,CEntity*,float,bool) — 0x48EC30.</summary>
        public CFire StartFire(CEntity target, CEntity creator, float size, bool bMoves)
        {
            IntPtr p = Memory.CallFunction<_StartFireEntityFn>(0x48EC30)((IntPtr)BaseAddress,
                target != null ? (IntPtr)target.BaseAddress : IntPtr.Zero,
                creator != null ? (IntPtr)creator.BaseAddress : IntPtr.Zero, size, bMoves);
            return p == IntPtr.Zero ? null : new CFire(p);
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _StartScriptFireFn(IntPtr _this, ref CVector point, IntPtr target);
        /// <summary>CFireManager::StartScriptFire(CVector const&amp;,CEntity*) — 0x48E1B0.</summary>
        public int StartScriptFire(ref CVector point, CEntity target) => Memory.CallFunction<_StartScriptFireFn>(0x48E1B0)((IntPtr)BaseAddress, ref point, target != null ? (IntPtr)target.BaseAddress : IntPtr.Zero);

        /// <summary>CFireManager::Update() — 0x48F230.</summary>
        public void Update() => Memory.CallFunction<_ThisVoidFn>(0x48F230)((IntPtr)BaseAddress);
    }
}
