using System;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPedStopAttractor wrapper (Vice City 1.0 EN). Size: <b>0x64</b> (hereda <see cref="CPedAttractor"/>).
    /// Vtable @ 0x6DBE88: GetType (idx 2), UpdatePedStateOnDeparture (idx 3).
    /// </summary>
    public class CPedStopAttractor : CPedAttractor
    {
        public CPedStopAttractor(IntPtr address) : base(address) { }
        public CPedStopAttractor(int address) : base(address) { }
    }
}
