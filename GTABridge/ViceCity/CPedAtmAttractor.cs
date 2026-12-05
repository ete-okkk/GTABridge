using System;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPedAtmAttractor wrapper (Vice City 1.0 EN). Size: <b>0x64</b> (hereda <see cref="CPedAttractor"/>).
    /// Vtable @ 0x6DBED8: GetType 0x62DD50 (idx 2), UpdatePedStateOnDeparture 0x62ADB0 (idx 3).
    /// </summary>
    public class CPedAtmAttractor : CPedAttractor
    {
        public CPedAtmAttractor(IntPtr address) : base(address) { }
        public CPedAtmAttractor(int address) : base(address) { }
    }
}
