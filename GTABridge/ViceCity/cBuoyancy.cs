using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// cBuoyancy wrapper (Vice City 1.0 EN). Size: <b>0xCC</b>.
    /// <para>
    /// Simulación de flotabilidad/boya para vehículos y objetos que caen al agua. Singleton global
    /// <c>mod_Buoyancy</c> @ <b>0x978940</b>. Layout y direcciones verificados contra plugin-sdk
    /// (cBuoyancy.h/.cpp).
    /// </para>
    /// </summary>
    public class cBuoyancy
    {
        public const int _Size = 0xCC;

        /// <summary>Singleton global <c>mod_Buoyancy</c> @ 0x978940.</summary>
        public const int InstanceAddress = 0x978940;
        public static cBuoyancy Instance => new cBuoyancy(InstanceAddress);

        public int BaseAddress;
        public cBuoyancy(IntPtr a) { BaseAddress = a.ToInt32(); }
        public cBuoyancy(int a) { BaseAddress = a; }

        public CVector Position { get => Memory.ReadVector(BaseAddress + 0x0); set => Memory.WriteVector(BaseAddress + 0x0, value); }
        public CMatrix Matrix => new CMatrix { BaseAddress = BaseAddress + 0xC };
        public int Field54 { get => Memory.ReadInt32(BaseAddress + 0x54); set => Memory.WriteInt32(BaseAddress + 0x54, value); }
        public CVector PositionZ { get => Memory.ReadVector(BaseAddress + 0x58); set => Memory.WriteVector(BaseAddress + 0x58, value); }
        public float WaterLevel { get => Memory.ReadFloat(BaseAddress + 0x64); set => Memory.WriteFloat(BaseAddress + 0x64, value); }
        public float WaterLevelInc { get => Memory.ReadFloat(BaseAddress + 0x68); set => Memory.WriteFloat(BaseAddress + 0x68, value); }
        public float Buoyancy { get => Memory.ReadFloat(BaseAddress + 0x6C); set => Memory.WriteFloat(BaseAddress + 0x6C, value); }
        public CVector DimMax { get => Memory.ReadVector(BaseAddress + 0x70); set => Memory.WriteVector(BaseAddress + 0x70, value); }
        public CVector DimMin { get => Memory.ReadVector(BaseAddress + 0x7C); set => Memory.WriteVector(BaseAddress + 0x7C, value); }
        public float NumPartialVolumes { get => Memory.ReadFloat(BaseAddress + 0x88); set => Memory.WriteFloat(BaseAddress + 0x88, value); }
        public int Field8C { get => Memory.ReadInt32(BaseAddress + 0x8C); set => Memory.WriteInt32(BaseAddress + 0x8C, value); }
        public int Field90 { get => Memory.ReadInt32(BaseAddress + 0x90); set => Memory.WriteInt32(BaseAddress + 0x90, value); }
        public int Field94 { get => Memory.ReadInt32(BaseAddress + 0x94); set => Memory.WriteInt32(BaseAddress + 0x94, value); }
        public bool HaveVolume { get => Memory.Read1bBool(BaseAddress + 0x98); set => Memory.Write1bBool(BaseAddress + 0x98, value); }
        public CVector Step { get => Memory.ReadVector(BaseAddress + 0x9C); set => Memory.WriteVector(BaseAddress + 0x9C, value); }
        public CVector StepRatio { get => Memory.ReadVector(BaseAddress + 0xA8); set => Memory.WriteVector(BaseAddress + 0xA8, value); }
        public float NumSteps { get => Memory.ReadFloat(BaseAddress + 0xB4); set => Memory.WriteFloat(BaseAddress + 0xB4, value); }
        public bool FlipAverage { get => Memory.Read1bBool(BaseAddress + 0xB8); set => Memory.Write1bBool(BaseAddress + 0xB8, value); }
        public byte FieldB9 { get => Memory.ReadByte(BaseAddress + 0xB9); set => Memory.WriteByte(BaseAddress + 0xB9, value); }
        public bool IsBoat { get => Memory.Read1bBool(BaseAddress + 0xBA); set => Memory.Write1bBool(BaseAddress + 0xBA, value); }
        public float VolumeUnderWater { get => Memory.ReadFloat(BaseAddress + 0xBC); set => Memory.WriteFloat(BaseAddress + 0xBC, value); }
        public CVector ImpulsePoint { get => Memory.ReadVector(BaseAddress + 0xC0); set => Memory.WriteVector(BaseAddress + 0xC0, value); }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _ProcessBuoyancyFn(IntPtr _this, IntPtr phys, float buoyancy, IntPtr point, IntPtr impulse);

        /// <summary>
        /// cBuoyancy::ProcessBuoyancy — 0x5AAC90 (thiscall).
        /// <paramref name="point"/> e <paramref name="impulse"/> son punteros a <see cref="CVector"/> (pueden ser nulos).
        /// </summary>
        public bool ProcessBuoyancy(CPhysical phys, float buoyancy, IntPtr point, IntPtr impulse)
            => Memory.CallFunction<_ProcessBuoyancyFn>(0x5AAC90)((IntPtr)BaseAddress, phys != null ? (IntPtr)phys.BaseAddress : IntPtr.Zero, buoyancy, point, impulse);
    }
}
