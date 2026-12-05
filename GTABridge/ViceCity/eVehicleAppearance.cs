namespace GTABridge.ViceCity
{
    /// <summary>
    /// Cómo se comporta un vehículo, según plugin-sdk VC (<c>eVehicleApperance</c>, con la
    /// errata original corregida). Lo devuelve <see cref="CVehicle.GetVehicleAppearance"/>
    /// leyendo los bits 16-19 de <c>tHandlingData::uFlags</c>.
    ///
    /// <para>
    /// No confundir con <see cref="eVehicleType"/>, que es el tipo declarado en el <c>.ide</c>
    /// (<c>car</c>/<c>boat</c>/<c>bike</c>/<c>heli</c>/<c>plane</c>). En Vice City los
    /// helicópteros y aviones están declarados como <c>car</c>: lo que los hace volar es este
    /// valor.
    /// </para>
    /// </summary>
    public enum eVehicleAppearance
    {
        VEHICLE_APPEARANCE_AUTOMOBILE = 1,
        VEHICLE_APPEARANCE_BIKE = 2,
        VEHICLE_APPEARANCE_HELI = 3,
        VEHICLE_APPEARANCE_BOAT = 4,
        VEHICLE_APPEARANCE_PLANE = 5,
    }
}
