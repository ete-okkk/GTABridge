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
        /// Crea un vehículo con la <b>misma clase</b> que el handler <c>CREATE_CAR</c> del
        /// juego (VC 1.0 EN: 0x44A1F3): barco → <see cref="CBoat"/>, moto → <see cref="CBike"/>
        /// y <b>todo lo demás</b> → <see cref="CAutomobile"/>.
        ///
        /// <para>
        /// El handler real sólo llama a <c>CModelInfo::IsBoatModel</c> (0x55F540) y a
        /// <c>CModelInfo::IsBikeModel</c> (0x55F4E0); no hay ramas para coche, helicóptero,
        /// avión ni tren. En Vice City los helicópteros y aviones del script son
        /// <see cref="CAutomobile"/> y vuelan por los flags del handling (ver
        /// <see cref="GetVehicleAppearance"/>). <see cref="CHeli"/> y <see cref="CPlane"/>
        /// son las clases del sistema ambiental (helicópteros de policía/aleatorios y
        /// aviones con ruta), que el juego instancia con sus propios ctors. <see cref="CTrain"/>
        /// no se usa: Vice City no tiene modelos de tren en los <c>.ide</c>.
        /// </para>
        ///
        /// <para>
        /// Es imprescindible respetar el despacho: crear una moto como
        /// <see cref="CAutomobile"/> descuadra el layout y el juego acaba en
        /// <c>CMatrix::Attach</c> (0x4DFB00) con un puntero nulo en las ruedas →
        /// cuelgue (0xC0000005).
        /// </para>
        /// </summary>
        /// <param name="modelIndex">Id de modelo (ver <see cref="CModelInfo"/>).</param>
        /// <param name="createdBy">Tipo de creación (<c>eVehicleCreatedBy</c>: 1 = tráfico aleatorio, 2 = script/misión, 3 = aparcado, 4 = permanente).</param>
        public static CVehicle Create(int modelIndex, byte createdBy)
        {
            switch (CModelInfo.GetVehicleModelType(modelIndex))
            {
                case eVehicleType.VEHICLE_BIKE: return new CBike(modelIndex, createdBy);
                case eVehicleType.VEHICLE_BOAT: return new CBoat(modelIndex, createdBy);
                default:                        return new CAutomobile(modelIndex, createdBy);
            }
        }
    }

}
