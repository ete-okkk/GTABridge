using System;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CCurrentVehicle wrapper (Vice City 1.0 EN). Size: <b>0x4</b>.
    /// Guarda el vehículo actual del jugador. Layout verificado contra plugin-sdk (CCurrentVehicle.h).
    /// </summary>
    public class CCurrentVehicle
    {
        public const int _Size = 0x4;

        public int BaseAddress;
        public CCurrentVehicle(IntPtr a) { BaseAddress = a.ToInt32(); }
        public CCurrentVehicle(int a) { BaseAddress = a; }

        /// <summary>m_pCurrentVehicle (CVehicle*) @0x0.</summary>
        public CVehicle CurrentVehicle
        {
            get { int p = Memory.ReadInt32(BaseAddress + 0x0); return p != 0 ? new CVehicle((IntPtr)p) : null; }
            set => Memory.WriteInt32(BaseAddress + 0x0, value != null ? value.BaseAddress : 0);
        }
    }
}
