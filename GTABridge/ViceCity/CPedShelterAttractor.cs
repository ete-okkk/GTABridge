using System;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// CPedShelterAttractor wrapper (Vice City 1.0 EN). Size: <b>0x64</b> (hereda <see cref="CPedAttractor"/>).
    /// Global <c>ms_displacements</c> (std::vector&lt;CVector&gt;) @ <b>0x9B5F38</b>.
    /// Vtable @ 0x6DBE38. <c>GetDisplacement</c> (static, cdecl) — 0x62CD20.
    /// </summary>
    public class CPedShelterAttractor : CPedAttractor
    {
        /// <summary>ms_displacements — std::vector&lt;CVector&gt; @ 0x9B5F38 (first/last/end).</summary>
        public const int DisplacementsAddress = 0x9B5F38;

        public CPedShelterAttractor(IntPtr address) : base(address) { }
        public CPedShelterAttractor(int address) : base(address) { }

        public static int DisplacementCount
        {
            get
            {
                int first = Memory.ReadInt32(DisplacementsAddress);
                int last = Memory.ReadInt32(DisplacementsAddress + 4);
                return (first == 0 || last < first) ? 0 : (last - first) / 0xC;
            }
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void _GetDisplacementFn(IntPtr retbuf, int qid);

        /// <summary>CPedShelterAttractor::GetDisplacement (static) — 0x62CD20.</summary>
        public static CVector GetDisplacement(int qid)
        {
            IntPtr buf = Memory.AllocateZeroed(0xC);
            Memory.CallFunction<_GetDisplacementFn>(0x62CD20)(buf, qid);
            return Memory.ReadVector(buf.ToInt32());
        }
    }
}
