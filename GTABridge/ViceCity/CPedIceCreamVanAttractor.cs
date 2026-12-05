using System;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPedIceCreamVanAttractor wrapper (Vice City 1.0 EN). Size: <b>0x64</b> (hereda <see cref="CPedAttractor"/>).
    /// Vtable @ 0x6DBE10: GetType 0x62DD70 (idx 2), UpdatePedStateOnDeparture 0x62AD70 (idx 3).
    /// </summary>
    public class CPedIceCreamVanAttractor : CPedAttractor
    {
        public CPedIceCreamVanAttractor(IntPtr address) : base(address) { }
        public CPedIceCreamVanAttractor(int address) : base(address) { }
    }
}
