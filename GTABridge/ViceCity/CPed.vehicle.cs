using System;
using System.Runtime.CompilerServices;

namespace GTABridge.ViceCity
{
    /// <summary>
    /// Vehicle accessors for <see cref="CPed"/>.
    ///
    /// <para>
    /// In Vice City the ped does not keep a "current vehicle" pointer in a single place the way
    /// San Andreas does: <c>CPed::m_pVehicle</c> (@ 0x3A8) is the vehicle the ped is in or
    /// entering, and it can be stale while the ped is leaving it. Both facts are handled here
    /// instead of in every mod.
    /// </para>
    /// </summary>
    public partial class CPed
    {
        /// <summary><c>CPed::m_pVehicle</c> offset (Vice City 1.0 EN).</summary>
        private const int VehiclePointerOffset = 0x3A8;

        /// <summary><c>CPed::m_nPedFlags.bInVehicle</c>-adjacent byte (Vice City 1.0 EN).</summary>
        private const int InVehicleFlagOffset = 0x3AC;

        /// <summary>
        /// Vehicle the ped is inside, or null when the ped is on foot or the pointer is stale.
        /// </summary>
        public CVehicle Vehicle
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                int pointer;
                if (!Memory.TryReadPointer(BaseAddress + VehiclePointerOffset, out pointer))
                    return null;
                return new CVehicle((IntPtr)pointer);
            }
        }

        /// <summary>
        /// Raw byte the game sets while the ped is inside a vehicle. Unlike
        /// <see cref="Vehicle"/> it is a plain flag, so it also tells whether a null vehicle was
        /// expected ("on foot") or the pointer is temporarily empty ("getting out").
        /// </summary>
        public bool IsInVehicle
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get { return Memory.ReadByte(BaseAddress + InVehicleFlagOffset) != 0; }
        }
    }
}
