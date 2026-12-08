using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace GTABridge.ViceCity
{

    public class CPlaceable : CMatrix
    {
        public CPlaceable(IntPtr address)
        {
            BaseAddress = address.ToInt32();
        }

        private const int SetHeadingAddress = 0x4BBA80;   // CPlaceable::SetHeading (plugin-sdk VC)

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _SetHeadingFn(IntPtr _this, float heading);

        private static readonly _SetHeadingFn Call_SetHeading =
            Memory.CallFunction<_SetHeadingFn>(SetHeadingAddress);

        /// <summary>
        /// <c>CPlaceable::SetHeading</c> (VC 1.0 EN: 0x4BBA80): orients the matrix towards
        /// <paramref name="heading"/> (radians, like the rest of the game). The position does not change.
        /// </summary>
        public void SetHeading(float heading)
        {
            Call_SetHeading((IntPtr)BaseAddress, heading);
        }
    }
}
