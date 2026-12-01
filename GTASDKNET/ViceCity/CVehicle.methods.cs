using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace GTASDK.ViceCity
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

        /// <summary>
        /// Crea un vehículo del <b>tipo correcto</b> a partir del id de modelo,
        /// replicando el despacho por <see cref="eVehicleType"/> que hace el handler
        /// <c>CREATE_CAR</c> del juego (jump table 0x6DB7C4, VC 1.0 EN).
        /// <para>
        /// Es imprescindible: crear, por ejemplo, una moto como <see cref="CAutomobile"/>
        /// descuadra el layout y el juego acaba en <c>CMatrix::Attach</c> (0x4DFB00) con
        /// un puntero nulo en las ruedas → cuelgue (0xC0000005).
        /// </para>
        /// </summary>
        /// <param name="modelIndex">Id de modelo (ver <see cref="CModelInfo"/>).</param>
        /// <param name="createdBy">Tipo de creación (1 = normal, 2 = script/misión).</param>
        public static CVehicle Create(int modelIndex, byte createdBy)
        {
            switch (CModelInfo.GetVehicleModelType(modelIndex))
            {
                case eVehicleType.VEHICLE_BIKE:  return new CBike(modelIndex, createdBy);
                case eVehicleType.VEHICLE_BOAT:  return new CBoat(modelIndex, createdBy);
                case eVehicleType.VEHICLE_HELI:  return new CHeli(modelIndex, createdBy);
                case eVehicleType.VEHICLE_PLANE: return new CPlane(modelIndex, createdBy);
                case eVehicleType.VEHICLE_TRAIN: return new CTrain(modelIndex, createdBy);
                default:                         return new CAutomobile(modelIndex, createdBy);
            }
        }
    }

}
