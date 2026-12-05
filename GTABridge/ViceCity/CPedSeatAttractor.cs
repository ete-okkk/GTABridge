using System;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPedSeatAttractor wrapper (Vice City 1.0 EN). Size: <b>0x64</b> (hereda <see cref="CPedAttractor"/>).
    /// Vtable @ 0x6DBEB0: GetType (idx 2), UpdatePedStateOnDeparture (idx 3).
    /// </summary>
    public class CPedSeatAttractor : CPedAttractor
    {
        public CPedSeatAttractor(IntPtr address) : base(address) { }
        public CPedSeatAttractor(int address) : base(address) { }
    }
}
