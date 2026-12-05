using System;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPedPizzaAttractor wrapper (Vice City 1.0 EN). Size: <b>0x64</b> (hereda <see cref="CPedAttractor"/>).
    /// Vtable @ 0x6DBE60: GetHeadOfQueueWaitTime override 0x62DB00 (idx 0), GetType (idx 2),
    /// UpdatePedStateOnDeparture (idx 3).
    /// </summary>
    public class CPedPizzaAttractor : CPedAttractor
    {
        public CPedPizzaAttractor(IntPtr address) : base(address) { }
        public CPedPizzaAttractor(int address) : base(address) { }
    }
}
