using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// cParticleSystemMgr wrapper (Vice City 1.0 EN). Size: <b>0x2FFC</b>.
    /// Gestor de los 83 sistemas de partículas. Singleton global <c>mod_ParticleSystemManager</c> @ <b>0x975428</b>.
    /// Direcciones verificadas contra plugin-sdk (cParticleSystemMgr.h/.cpp).
    /// </summary>
    public class cParticleSystemMgr
    {
        public const int _Size = 0x2FFC;
        public const int NumSystems = 83;
        public const int InstanceAddress = 0x975428;

        public static cParticleSystemMgr Instance => new cParticleSystemMgr(InstanceAddress);

        public int BaseAddress;
        public cParticleSystemMgr(IntPtr a) { BaseAddress = a.ToInt32(); }
        public cParticleSystemMgr(int a) { BaseAddress = a; }

        /// <summary>m_systems[i] (0x0, stride 0x94, 83 entradas).</summary>
        public tParticleSystemData GetSystem(int i) => new tParticleSystemData(BaseAddress + i * tParticleSystemData._Size);

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _ThisVoidFn(IntPtr _this);

        /// <summary>cParticleSystemMgr::Initialise — 0x565F60 (thiscall).</summary>
        public void Initialise() => Memory.CallFunction<_ThisVoidFn>(0x565F60)((IntPtr)BaseAddress);
        /// <summary>cParticleSystemMgr::LoadParticleData — 0x565B00 (thiscall).</summary>
        public void LoadParticleData() => Memory.CallFunction<_ThisVoidFn>(0x565B00)((IntPtr)BaseAddress);
    }
}
