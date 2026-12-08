namespace GTABridge.ViceCity
{
    /// <summary>
    /// How a vehicle behaves, according to plugin-sdk VC (<c>eVehicleApperance</c>, with the
    /// original typo fixed). Returned by <see cref="CVehicle.GetVehicleAppearance"/>
    /// by reading bits 16-19 of <c>tHandlingData::uFlags</c>.
    ///
    /// <para>
    /// Not to be confused with <see cref="eVehicleType"/>, which is the type declared in the <c>.ide</c>
    /// (<c>car</c>/<c>boat</c>/<c>bike</c>/<c>heli</c>/<c>plane</c>). In Vice City
    /// helicopters and planes are declared as <c>car</c>: what makes them fly is this
    /// value.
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
