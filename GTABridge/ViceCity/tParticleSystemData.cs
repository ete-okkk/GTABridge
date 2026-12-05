using System;

namespace GTABridge.ViceCity
{
    /// <summary>Flags de un sistema de partículas (plugin-sdk VC tParticleSystemData.h).</summary>
    [Flags]
    public enum eParticleSystemDataFlags : uint
    {
        PSYSTEM_Z_CHECK_FIRST = 0x1,
        PSYSTEM_Z_CHECK_STEP = 0x2,
        PSYSTEM_DRAW_OPAQUE = 0x4,
        PSYSTEM_SCREEN_TRAIL = 0x8,
        PSYSTEM_SPEED_TRAIL = 0x10,
        PSYSTEM_RAND_VERT_V = 0x20,
        PSYSTEM_CYCLE_ANIM = 0x40,
        PSYSTEM_DRAW_DARK = 0x80,
        PSYSTEM_VERT_TRAIL = 0x100,
        PSYSTEM_DRAW_TOP_2_D = 0x400,
        PSYSTEM_CLIP_OUT_2_D = 0x800,
        PSYSTEM_Z_CHECK_BUMP = 0x1000,
        PSYSTEM_Z_CHECK_BUMP_FIRST = 0x2000
    }

    /// <summary>
    /// tParticleSystemData wrapper (Vice City 1.0 EN). Size: <b>0x94</b>.
    /// Datos de configuración de un sistema de partículas. Layout verificado contra plugin-sdk (tParticleSystemData.h).
    /// </summary>
    public class tParticleSystemData
    {
        public const int _Size = 0x94;

        public int BaseAddress;
        public tParticleSystemData(IntPtr a) { BaseAddress = a.ToInt32(); }
        public tParticleSystemData(int a) { BaseAddress = a; }

        public uint Id { get => Memory.ReadUInt32(BaseAddress + 0x0); set => Memory.WriteUInt32(BaseAddress + 0x0, value); }
        public string Name => Memory.ReadString(BaseAddress + 0x4, 20);
        public float ParticleCreateRange { get => Memory.ReadFloat(BaseAddress + 0x18); set => Memory.WriteFloat(BaseAddress + 0x18, value); }
        public float DefaultInitialRadius { get => Memory.ReadFloat(BaseAddress + 0x1C); set => Memory.WriteFloat(BaseAddress + 0x1C, value); }
        public float ExpansionRate { get => Memory.ReadFloat(BaseAddress + 0x20); set => Memory.WriteFloat(BaseAddress + 0x20, value); }
        public ushort ZRotationInitialAngle { get => Memory.ReadUInt16(BaseAddress + 0x24); set => Memory.WriteUInt16(BaseAddress + 0x24, value); }
        public short ZRotationAngleChangeAmount { get => Memory.ReadInt16(BaseAddress + 0x26); set => Memory.WriteInt16(BaseAddress + 0x26, value); }
        public ushort ZRotationChangeTime { get => Memory.ReadUInt16(BaseAddress + 0x28); set => Memory.WriteUInt16(BaseAddress + 0x28, value); }
        public ushort ZRadiusChangeTime { get => Memory.ReadUInt16(BaseAddress + 0x2A); set => Memory.WriteUInt16(BaseAddress + 0x2A, value); }
        public float InitialZRadius { get => Memory.ReadFloat(BaseAddress + 0x2C); set => Memory.WriteFloat(BaseAddress + 0x2C, value); }
        public float ZRadiusChangeAmount { get => Memory.ReadFloat(BaseAddress + 0x30); set => Memory.WriteFloat(BaseAddress + 0x30, value); }
        public ushort FadeToBlackFadeTime { get => Memory.ReadUInt16(BaseAddress + 0x34); set => Memory.WriteUInt16(BaseAddress + 0x34, value); }
        public byte FadeToBlackInitialIntensity { get => Memory.ReadByte(BaseAddress + 0x36); set => Memory.WriteByte(BaseAddress + 0x36, value); }
        public short FadeToBlackFadeAmount { get => Memory.ReadInt16(BaseAddress + 0x38); set => Memory.WriteInt16(BaseAddress + 0x38, value); }
        public byte FadeAlphaInitialIntensity { get => Memory.ReadByte(BaseAddress + 0x3A); set => Memory.WriteByte(BaseAddress + 0x3A, value); }
        public ushort FadeAlphaFadeTime { get => Memory.ReadUInt16(BaseAddress + 0x3C); set => Memory.WriteUInt16(BaseAddress + 0x3C, value); }
        public short FadeAlphaFadeAmount { get => Memory.ReadInt16(BaseAddress + 0x3E); set => Memory.WriteInt16(BaseAddress + 0x3E, value); }
        public byte StartAnimationFrame { get => Memory.ReadByte(BaseAddress + 0x40); set => Memory.WriteByte(BaseAddress + 0x40, value); }
        public byte FinalAnimationFrame { get => Memory.ReadByte(BaseAddress + 0x41); set => Memory.WriteByte(BaseAddress + 0x41, value); }
        public ushort AnimationSpeed { get => Memory.ReadUInt16(BaseAddress + 0x42); set => Memory.WriteUInt16(BaseAddress + 0x42, value); }
        public ushort RotationSpeed { get => Memory.ReadUInt16(BaseAddress + 0x44); set => Memory.WriteUInt16(BaseAddress + 0x44, value); }
        public float GravitationAcceleration { get => Memory.ReadFloat(BaseAddress + 0x48); set => Memory.WriteFloat(BaseAddress + 0x48, value); }
        public uint DragFrictionDeceleration { get => Memory.ReadUInt32(BaseAddress + 0x4C); set => Memory.WriteUInt32(BaseAddress + 0x4C, value); }
        public uint DefaultLifeSpan { get => Memory.ReadUInt32(BaseAddress + 0x50); set => Memory.WriteUInt32(BaseAddress + 0x50, value); }
        public float PositionRandomError { get => Memory.ReadFloat(BaseAddress + 0x54); set => Memory.WriteFloat(BaseAddress + 0x54, value); }
        public float VelocityRandomError { get => Memory.ReadFloat(BaseAddress + 0x58); set => Memory.WriteFloat(BaseAddress + 0x58, value); }
        public float ExpansionRateError { get => Memory.ReadFloat(BaseAddress + 0x5C); set => Memory.WriteFloat(BaseAddress + 0x5C, value); }
        public uint RotationRateError { get => Memory.ReadUInt32(BaseAddress + 0x60); set => Memory.WriteUInt32(BaseAddress + 0x60, value); }
        public uint LifeSpanErrorShape { get => Memory.ReadUInt32(BaseAddress + 0x64); set => Memory.WriteUInt32(BaseAddress + 0x64, value); }
        public float TrailLengthMultiplier { get => Memory.ReadFloat(BaseAddress + 0x68); set => Memory.WriteFloat(BaseAddress + 0x68, value); }
        public eParticleSystemDataFlags Flags { get => (eParticleSystemDataFlags)Memory.ReadUInt32(BaseAddress + 0x6C); set => Memory.WriteUInt32(BaseAddress + 0x6C, (uint)value); }
        public byte Red { get => Memory.ReadByte(BaseAddress + 0x70); set => Memory.WriteByte(BaseAddress + 0x70, value); }
        public byte Green { get => Memory.ReadByte(BaseAddress + 0x71); set => Memory.WriteByte(BaseAddress + 0x71, value); }
        public byte Blue { get => Memory.ReadByte(BaseAddress + 0x72); set => Memory.WriteByte(BaseAddress + 0x72, value); }
        public byte Alpha { get => Memory.ReadByte(BaseAddress + 0x73); set => Memory.WriteByte(BaseAddress + 0x73, value); }
        public byte InitialColorVariation { get => Memory.ReadByte(BaseAddress + 0x74); set => Memory.WriteByte(BaseAddress + 0x74, value); }
        public byte FadeDestRed { get => Memory.ReadByte(BaseAddress + 0x75); set => Memory.WriteByte(BaseAddress + 0x75, value); }
        public byte FadeDestGreen { get => Memory.ReadByte(BaseAddress + 0x76); set => Memory.WriteByte(BaseAddress + 0x76, value); }
        public byte FadeDestBlue { get => Memory.ReadByte(BaseAddress + 0x77); set => Memory.WriteByte(BaseAddress + 0x77, value); }
        public int Field78 { get => Memory.ReadInt32(BaseAddress + 0x78); set => Memory.WriteInt32(BaseAddress + 0x78, value); }
        public uint ColorFadeTime { get => Memory.ReadUInt32(BaseAddress + 0x7C); set => Memory.WriteUInt32(BaseAddress + 0x7C, value); }
        public float TextureStretchValueX { get => Memory.ReadFloat(BaseAddress + 0x80); set => Memory.WriteFloat(BaseAddress + 0x80, value); }
        public float TextureStretchValueY { get => Memory.ReadFloat(BaseAddress + 0x84); set => Memory.WriteFloat(BaseAddress + 0x84, value); }
        public float WindFactor { get => Memory.ReadFloat(BaseAddress + 0x88); set => Memory.WriteFloat(BaseAddress + 0x88, value); }
        public IntPtr Raster { get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x8C); set => Memory.WriteInt32(BaseAddress + 0x8C, value.ToInt32()); }
        public IntPtr Field90 { get => (IntPtr)Memory.ReadInt32(BaseAddress + 0x90); set => Memory.WriteInt32(BaseAddress + 0x90, value.ToInt32()); }
    }
}
