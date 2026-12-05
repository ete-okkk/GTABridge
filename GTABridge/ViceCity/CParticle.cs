using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CParticle wrapper (Vice City 1.0 EN). Size: <b>0x58</b>.
    /// Partícula individual. Array global <c>gParticles[750]</c> @ <b>0x76E4EC</b> (stride 0x58).
    /// Direcciones verificadas contra plugin-sdk (CParticle.h/.cpp) y el binario.
    /// </summary>
    public class CParticle
    {
        public const int _Size = 0x58;

        // ---- Globales ----
        public const int RandTableAddress = 0x7D54A8;      // float[20]
        public const int CosTableAddress = 0x7EFE50;       // float[1024]
        public const int SinTableAddress = 0x943088;       // float[1024]
        public const int UnusedListHeadAddress = 0x98002C; // CParticle*
        public const int ParticlesAddress = 0x76E4EC;      // CParticle[750]
        public const int ParticleCreationIntervalAddress = 0x698300;
        public const int ParticleWindTestScaleAddress = 0x698304;
        public const int ParticleScaleLimitAddress = 0x698308;
        public const int ParticleFilenameAddress = 0x698780;
        public const int NumWaterDropOnScreenAddress = 0x9753BC;

        public static int NumWaterDropOnScreen { get => Memory.ReadInt32(NumWaterDropOnScreenAddress); set => Memory.WriteInt32(NumWaterDropOnScreenAddress, value); }
        public static CParticle GetParticle(int i) => new CParticle(ParticlesAddress + i * _Size);

        public int BaseAddress;
        public CParticle(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CParticle(int a) { BaseAddress = a; }

        public CVector Position { get => Memory.ReadVector(BaseAddress + 0x0); set => Memory.WriteVector(BaseAddress + 0x0, value); }
        public CVector Direction { get => Memory.ReadVector(BaseAddress + 0xC); set => Memory.WriteVector(BaseAddress + 0xC, value); }
        public int TimeWhenWillBeDestroyed { get => Memory.ReadInt32(BaseAddress + 0x18); set => Memory.WriteInt32(BaseAddress + 0x18, value); }
        public int TimeWhenColorWillBeChanged { get => Memory.ReadInt32(BaseAddress + 0x1C); set => Memory.WriteInt32(BaseAddress + 0x1C, value); }
        public float ZCoord { get => Memory.ReadFloat(BaseAddress + 0x20); set => Memory.WriteFloat(BaseAddress + 0x20, value); }
        public CVector ParticleMovementOffset { get => Memory.ReadVector(BaseAddress + 0x24); set => Memory.WriteVector(BaseAddress + 0x24, value); }
        public short CurrentZRotation { get => Memory.ReadInt16(BaseAddress + 0x30); set => Memory.WriteInt16(BaseAddress + 0x30, value); }
        public short ZRotationTimer { get => Memory.ReadInt16(BaseAddress + 0x32); set => Memory.WriteInt16(BaseAddress + 0x32, value); }
        public float CurrentZRadius { get => Memory.ReadFloat(BaseAddress + 0x34); set => Memory.WriteFloat(BaseAddress + 0x34, value); }
        public short ZRadiusTimer { get => Memory.ReadInt16(BaseAddress + 0x38); set => Memory.WriteInt16(BaseAddress + 0x38, value); }
        public byte FadeToBlackIntensity { get => Memory.ReadByte(BaseAddress + 0x3A); set => Memory.WriteByte(BaseAddress + 0x3A, value); }
        public byte FadeAlphaIntensity { get => Memory.ReadByte(BaseAddress + 0x3B); set => Memory.WriteByte(BaseAddress + 0x3B, value); }
        public float Size { get => Memory.ReadFloat(BaseAddress + 0x3C); set => Memory.WriteFloat(BaseAddress + 0x3C, value); }
        public float ExpansionRate { get => Memory.ReadFloat(BaseAddress + 0x40); set => Memory.WriteFloat(BaseAddress + 0x40, value); }
        public short FadeToBlackFadeAmount { get => Memory.ReadInt16(BaseAddress + 0x44); set => Memory.WriteInt16(BaseAddress + 0x44, value); }
        public short FadeAlphaFadeAmount { get => Memory.ReadInt16(BaseAddress + 0x46); set => Memory.WriteInt16(BaseAddress + 0x46, value); }
        public short Field48 { get => Memory.ReadInt16(BaseAddress + 0x48); set => Memory.WriteInt16(BaseAddress + 0x48, value); }
        public short RotationSpeed { get => Memory.ReadInt16(BaseAddress + 0x4A); set => Memory.WriteInt16(BaseAddress + 0x4A, value); }
        public short Rotation { get => Memory.ReadInt16(BaseAddress + 0x4C); set => Memory.WriteInt16(BaseAddress + 0x4C, value); }
        public byte CurrentFrame { get => Memory.ReadByte(BaseAddress + 0x4E); set => Memory.WriteByte(BaseAddress + 0x4E, value); }
        public CRGBA Color { get => Memory.ReadStruct<CRGBA>(BaseAddress + 0x4F); set => Memory.WriteStruct(BaseAddress + 0x4F, value); }
        public IntPtr Next { get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x54); set => Memory.WriteInt32(BaseAddress + 0x54, value.ToInt32()); }

        // ---- Métodos (cdecl) ----
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VoidFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _VecFloatFloatFn(ref CVector posn, float a, float b);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _AddParticleColorFn(uint particleType, ref CVector posn, ref CVector direction, IntPtr entity, float size, IntPtr color, int rotationSpeed, int rotation, int startFrame, int lifeSpan);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr _AddParticleFn(uint particleType, ref CVector posn, ref CVector direction, IntPtr entity, float size, int rotationSpeed, int rotation, int startFrame, int lifeSpan);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _AddParticlesAlongLineFn(uint particleType, IntPtr lineStart, IntPtr lineEnd, ref CVector direction, float step, IntPtr entity, float size, int rotationSpeed, int rotation, int startFrame, int lifeSpan);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _EntityVecFn(IntPtr entity, ref CVector posn);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _UIntVoidFn(uint particleType);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _RemoveParticleFn(IntPtr particle, IntPtr previousParticle, IntPtr particleSystem);
        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _CtorFn(IntPtr _this);

        /// <summary>CParticle::AddJetExplosion — 0x5604F0.</summary>
        public static void AddJetExplosion(ref CVector posn, float power, float size) => Memory.CallFunction<_VecFloatFloatFn>(0x5604F0)(ref posn, power, size);
        /// <summary>CParticle::AddParticle (con color) — 0x563CC0.</summary>
        public static CParticle AddParticle(tParticleType particleType, ref CVector posn, ref CVector direction, CEntity entity, float size, IntPtr color, int rotationSpeed, int rotation, int startFrame, int lifeSpan)
        {
            IntPtr p = Memory.CallFunction<_AddParticleColorFn>(0x563CC0)((uint)particleType, ref posn, ref direction, entity != null ? (IntPtr)entity.BaseAddress : IntPtr.Zero, size, color, rotationSpeed, rotation, startFrame, lifeSpan);
            return p != IntPtr.Zero ? new CParticle(p) : null;
        }
        /// <summary>CParticle::AddParticle (sin color) — 0x5648F0.</summary>
        public static CParticle AddParticle(tParticleType particleType, ref CVector posn, ref CVector direction, CEntity entity, float size, int rotationSpeed, int rotation, int startFrame, int lifeSpan)
        {
            IntPtr p = Memory.CallFunction<_AddParticleFn>(0x5648F0)((uint)particleType, ref posn, ref direction, entity != null ? (IntPtr)entity.BaseAddress : IntPtr.Zero, size, rotationSpeed, rotation, startFrame, lifeSpan);
            return p != IntPtr.Zero ? new CParticle(p) : null;
        }
        /// <summary>CParticle::AddParticlesAlongLine — 0x564940.</summary>
        public static void AddParticlesAlongLine(tParticleType particleType, IntPtr lineStart, IntPtr lineEnd, ref CVector direction, float step, CEntity entity, float size, int rotationSpeed, int rotation, int startFrame, int lifeSpan)
            => Memory.CallFunction<_AddParticlesAlongLineFn>(0x564940)((uint)particleType, lineStart, lineEnd, ref direction, step, entity != null ? (IntPtr)entity.BaseAddress : IntPtr.Zero, size, rotationSpeed, rotation, startFrame, lifeSpan);
        /// <summary>CParticle::HandleShipsAtHorizonStuff — 0x5BC440.</summary>
        public static void HandleShipsAtHorizonStuff() => Memory.CallFunction<_VoidFn>(0x5BC440)();
        /// <summary>CParticle::HandleShootableBirdsStuff — 0x5D0180.</summary>
        public static void HandleShootableBirdsStuff(CEntity entity, ref CVector posn) => Memory.CallFunction<_EntityVecFn>(0x5D0180)(entity != null ? (IntPtr)entity.BaseAddress : IntPtr.Zero, ref posn);
        /// <summary>CParticle::Initialise — 0x564EC0.</summary>
        public static void Initialise() => Memory.CallFunction<_VoidFn>(0x564EC0)();
        /// <summary>CParticle::ReloadConfig — 0x565940.</summary>
        public static void ReloadConfig() => Memory.CallFunction<_VoidFn>(0x565940)();
        /// <summary>CParticle::RemovePSystem — 0x560870.</summary>
        public static void RemovePSystem(tParticleType particleType) => Memory.CallFunction<_UIntVoidFn>(0x560870)((uint)particleType);
        /// <summary>CParticle::RemoveParticle — 0x560830.</summary>
        public static void RemoveParticle(CParticle particle, CParticle previousParticle, tParticleSystemData particleSystem)
            => Memory.CallFunction<_RemoveParticleFn>(0x560830)(particle != null ? (IntPtr)particle.BaseAddress : IntPtr.Zero, previousParticle != null ? (IntPtr)previousParticle.BaseAddress : IntPtr.Zero, particleSystem != null ? (IntPtr)particleSystem.BaseAddress : IntPtr.Zero);
        /// <summary>CParticle::Render — 0x5608C0.</summary>
        public static void Render() => Memory.CallFunction<_VoidFn>(0x5608C0)();
        /// <summary>CParticle::Shutdown — 0x564AE0.</summary>
        public static void Shutdown() => Memory.CallFunction<_VoidFn>(0x564AE0)();
        /// <summary>CParticle::Update — 0x561E10.</summary>
        public static void Update() => Memory.CallFunction<_VoidFn>(0x561E10)();

        /// <summary>CParticle::CParticle — 0x565A90 (thiscall).</summary>
        public static void Construct(IntPtr address) => Memory.CallFunction<_CtorFn>(0x565A90)(address);
    }
}
