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

        private static readonly _GetVehicleAppearanceFn Call_GetVehicleAppearance =
            Memory.CallFunction<_GetVehicleAppearanceFn>(GetVehicleAppearanceAddr);

        /// <summary>
        /// <c>CVehicle::GetVehicleAppearance</c> (VC 1.0 EN: 0x5BAA80): cómo se comporta
        /// el vehículo, leído de los bits 16-19 de <c>tHandlingData::uFlags</c>
        /// (0 = coche, 0x10000 = moto, 0x20000 = helicóptero, 0x40000 = avión,
        /// 0x80000 = barco).
        ///
        /// <para>
        /// En Vice City esto es lo que decide si un modelo vuela, <b>no</b> la clase ni el
        /// tipo del <c>.ide</c>: el <c>maverick</c> está declarado como <c>car</c> y el
        /// juego lo crea como <see cref="CAutomobile"/>, pero sus flags de handling lo
        /// hacen volar como helicóptero (<see cref="eVehicleAppearance.VEHICLE_APPEARANCE_HELI"/>).
        /// </para>
        /// </summary>
        public eVehicleAppearance GetVehicleAppearance()
        {
            return (eVehicleAppearance)Call_GetVehicleAppearance((IntPtr)BaseAddress);
        }

        /// <summary>
        /// Crea un vehículo de la <b>subclase correcta</b> según el tipo del modelo
        /// (<see cref="eVehicleType"/>), siguiendo la tabla de clases del juego
        /// (VC 1.0 EN: 0x6DB7C4, dentro de 0x621230).
        ///
        /// <para>
        /// Esa tabla <b>no</b> es el handler de script <c>CREATE_CAR</c> (0x44A1F3): el
        /// handler sólo distingue barco y moto y crea <see cref="CAutomobile"/> para todo lo
        /// demás, lo que revienta con los modelos <c>plane</c>. Esta fábrica elige por el
        /// tipo del <c>.ide</c>: <c>bike</c> → <see cref="CBike"/>, <c>boat</c> →
        /// <see cref="CBoat"/>, <c>heli</c> → <see cref="CHeli"/>, <c>plane</c> →
        /// <see cref="CPlane"/>, <c>train</c> → <see cref="CTrain"/> y <c>car</c> →
        /// <see cref="CAutomobile"/>.
        /// </para>
        ///
        /// <para>
        /// <b>Por qué no vale imitar <c>CREATE_CAR</c>:</b> crear un <see cref="CAutomobile"/>
        /// con un modelo <c>plane</c> (p. ej. <c>deaddodo</c>, #181) deja nulos los nodos que
        /// <see cref="CAutomobile"/> espera y el juego hace una AV (0xC0000005) ya en el
        /// constructor — verificado en partida. El juego crea los aviones como
        /// <see cref="CPlane"/> (0x5B1DEF lo hace con <c>deaddodo</c>) y los helicópteros
        /// ambientales como <see cref="CHeli"/> (0x5ACB3E con <c>chopper</c>). Del mismo modo,
        /// una moto como <see cref="CAutomobile"/> acaba en <c>CMatrix::Attach</c> (0x4DFB00)
        /// con un puntero nulo en las ruedas.
        /// </para>
        ///
        /// <para>
        /// Ojo: el tipo del <c>.ide</c> <b>no</b> decide si el vehículo vuela. En Vice City
        /// <c>maverick</c>, <c>hunter</c>, <c>sparrow</c>… están declarados <c>car</c> y se
        /// crean como <see cref="CAutomobile"/>; lo que los hace volar son los flags del
        /// handling, que se consultan con <see cref="GetVehicleAppearance"/>.
        /// </para>
        /// </summary>
        /// <param name="modelIndex">Id de modelo (ver <see cref="CModelInfo"/>).</param>
        /// <param name="createdBy">Tipo de creación (<c>eVehicleCreatedBy</c>: 1 = tráfico aleatorio, 2 = script/misión, 3 = aparcado, 4 = permanente).</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Si <paramref name="modelIndex"/> no es un modelo de vehículo: mejor una excepción
        /// gestionada que pasar un id inválido a los ctors nativos (AV).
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
                        "No es un modelo de vehículo (CModelInfo.GetVehicleModelType devolvió VEHICLE_INVALID).");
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
