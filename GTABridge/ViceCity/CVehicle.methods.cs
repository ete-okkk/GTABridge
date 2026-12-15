using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace GTABridge.ViceCity
{
    public partial class CVehicle
    {
        public CVehicle(IntPtr Address) : base(Address) { }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr _New(int s);
        public static IntPtr New(int size)
        {
            return Memory.CallFunction<_New>(0x5BAB20)(size);
        }

        private const int GetVehicleAppearanceAddr = 0x5BAA80;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate int _GetVehicleAppearanceFn(IntPtr _this);

        private static _GetVehicleAppearanceFn Call_GetVehicleAppearanceStorage;
        private static _GetVehicleAppearanceFn Call_GetVehicleAppearance =>
            Call_GetVehicleAppearanceStorage ?? (Call_GetVehicleAppearanceStorage = Memory.CallFunction<_GetVehicleAppearanceFn>(GetVehicleAppearanceAddr));

        /// <summary>
        /// <c>CVehicle::GetVehicleAppearance</c> (VC 1.0 EN: 0x5BAA80): how the vehicle
        /// behaves, read from bits 16-19 of <c>tHandlingData::uFlags</c>
        /// (0 = car, 0x10000 = bike, 0x20000 = helicopter, 0x40000 = plane,
        /// 0x80000 = boat).
        ///
        /// <para>
        /// In Vice City this is what decides whether a model flies, <b>not</b> the class or the
        /// <c>.ide</c> type: <c>maverick</c> is declared as <c>car</c> and the
        /// game creates it as <see cref="CAutomobile"/>, but its handling flags
        /// make it fly as a helicopter (<see cref="eVehicleAppearance.VEHICLE_APPEARANCE_HELI"/>).
        /// </para>
        /// </summary>
        public eVehicleAppearance GetVehicleAppearance()
        {
            return (eVehicleAppearance)Call_GetVehicleAppearance((IntPtr)BaseAddress);
        }

        private const int IsLawEnforcementVehicleAddr = 0x5B7D60;

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        [return: MarshalAs(UnmanagedType.U1)]
        private delegate bool _IsLawEnforcementVehicleFn(IntPtr _this);

        private static _IsLawEnforcementVehicleFn Call_IsLawEnforcementVehicleStorage;
        private static _IsLawEnforcementVehicleFn Call_IsLawEnforcementVehicle =>
            Call_IsLawEnforcementVehicleStorage ?? (Call_IsLawEnforcementVehicleStorage = Memory.CallFunction<_IsLawEnforcementVehicleFn>(IsLawEnforcementVehicleAddr));

        /// <summary>
        /// <c>CVehicle::IsLawEnforcementVehicle</c> (VC 1.0 EN: 0x5B7D60): a switch over the
        /// <b>model</b> that returns true for the police cruiser, the VCPD Cheetah, the enforcer,
        /// the FBI Rancher, the barracks, the Rhino and the Predator.
        ///
        /// <para>
        /// It does not look at the driver, at the wanted level or at the <c>bIsLawEnforcer</c>
        /// flag (bit 0 of 0x1FC, which only says the car is chasing the player at this moment),
        /// so a parked police car created by a script is law enforcement.
        /// </para>
        /// </summary>
        public bool IsLawEnforcementVehicle()
        {
            return Call_IsLawEnforcementVehicle((IntPtr)BaseAddress);
        }

        /// <summary>
        /// Creates a vehicle of the <b>correct subclass</b> according to the model type
        /// (<see cref="eVehicleType"/>), following the game's class table
        /// (VC 1.0 EN: 0x6DB7C4, inside 0x621230).
        ///
        /// <para>
        /// That table is <b>not</b> the <c>CREATE_CAR</c> script handler (0x44A1F3): the
        /// handler only distinguishes boat and bike and creates <see cref="CAutomobile"/> for everything
        /// else, which blows up with <c>plane</c> models. This factory chooses by the
        /// <c>.ide</c> type: <c>bike</c> → <see cref="CBike"/>, <c>boat</c> →
        /// <see cref="CBoat"/>, <c>heli</c> → <see cref="CHeli"/>, <c>plane</c> →
        /// <see cref="CPlane"/>, <c>train</c> → <see cref="CTrain"/> and <c>car</c> →
        /// <see cref="CAutomobile"/>.
        /// </para>
        ///
        /// <para>
        /// <b>Why imitating <c>CREATE_CAR</c> does not work:</b> creating a <see cref="CAutomobile"/>
        /// with a <c>plane</c> model (e.g. <c>deaddodo</c>, #181) leaves the nodes that
        /// <see cref="CAutomobile"/> expects null and the game hits an AV (0xC0000005) already in the
        /// constructor — verified in game. The game creates planes as
        /// <see cref="CPlane"/> (0x5B1DEF does it with <c>deaddodo</c>) and ambient helicopters
        /// as <see cref="CHeli"/> (0x5ACB3E with <c>chopper</c>). Likewise,
        /// a bike as <see cref="CAutomobile"/> ends up in <c>CMatrix::Attach</c> (0x4DFB00)
        /// with a null pointer in the wheels.
        /// </para>
        ///
        /// <para>
        /// Note: the <c>.ide</c> type <b>does not</b> decide whether the vehicle flies. In Vice City
        /// <c>maverick</c>, <c>hunter</c>, <c>sparrow</c>… are declared <c>car</c> and are
        /// created as <see cref="CAutomobile"/>; what makes them fly are the handling
        /// flags, which are queried with <see cref="GetVehicleAppearance"/>.
        /// </para>
        /// </summary>
        /// <param name="modelIndex">Model id (see <see cref="CModelInfo"/>).</param>
        /// <param name="createdBy">Creation type (<c>eVehicleCreatedBy</c>: 1 = random traffic, 2 = script/mission, 3 = parked, 4 = permanent).</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// If <paramref name="modelIndex"/> is not a vehicle model: a managed exception is better
        /// than passing an invalid id to the native ctors (AV).
        /// </exception>
        public static CVehicle Create(int modelIndex, byte createdBy)
        {
            switch (CModelInfo.GetVehicleModelType(modelIndex))
            {
                case eVehicleType.VEHICLE_BIKE:       return new CBike(modelIndex, createdBy);
                case eVehicleType.VEHICLE_BOAT:       return new CBoat(modelIndex, createdBy);
                case eVehicleType.VEHICLE_HELI:       return new CHeli(modelIndex, createdBy);
                case eVehicleType.VEHICLE_PLANE:      return new CPlane(modelIndex, createdBy);
                case eVehicleType.VEHICLE_TRAIN:      return new CTrain(modelIndex, createdBy);
                case eVehicleType.VEHICLE_AUTOMOBILE: return new CAutomobile(modelIndex, createdBy);
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(modelIndex), modelIndex,
                        "Not a vehicle model (CModelInfo.GetVehicleModelType returned VEHICLE_INVALID).");
            }
        }

        /// <summary>
        /// Removes the vehicle from the world and frees it (<c>DELETE_CAR</c>, 0x00A6).
        ///
        /// <para>
        /// A raw wrapper has no SCM handle, so it is computed from the vehicle pool
        /// (<see cref="CPool.GetRef"/>) and the game's own delete command is used: that command
        /// calls <c>CWorld::Remove</c>, destroys the object and returns the slot to the pool.
        /// Calling only <see cref="CWorld.Remove"/> leaves the slot occupied and the game
        /// crashes on exit (§5.31 of <c>docs/gameplay-implementacion.md</c>).
        /// </para>
        ///
        /// <para>
        /// Only for vehicles this mod created and the game is not using (not the player's
        /// current car and not a mission-owned vehicle). Entities created through
        /// <c>GTABridge.Gameplay</c> should use <c>Car.Delete()</c> instead.
        /// </para>
        /// </summary>
        public void Delete()
        {
            int address = BaseAddress;
            if (address == 0 || !IsValid)
                return;

            CPool pool = CPools.VehiclePool;
            if (pool != null)
            {
                int index = pool.GetIndex((IntPtr)address);
                if (index >= 0 && index < pool.m_nSize && !pool.IsFreeSlotAtIndex(index))
                {
                    Scripting.InvokeVoid((short)ScriptCommands.DELETE_CAR,
                        pool.GetRef((IntPtr)address));
                    return;
                }
            }

            // Defensive fallback: the pointer is valid but not in the vehicle pool. At least
            // detach it so it stops being processed, without touching a pool that is not ours.
            CWorld.Remove(this);
        }
    }

}
