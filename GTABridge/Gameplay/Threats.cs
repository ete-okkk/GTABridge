using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Typed overloads of the per-type threat table. The generated commands take an
    /// <c>int</c>; these accept the <see cref="PedThreat"/> mask so the bits have names.
    /// </summary>
    public static partial class GameRules
    {
        /// <summary>
        /// Makes <paramref name="type"/> treat the ped types and sources in
        /// <paramref name="threatMask"/> as threats (<c>SET_THREAT_FOR_PED_TYPE</c>).
        /// </summary>
        public static void SetThreatForPedType(PedType type, PedThreat threatMask)
        {
            SetThreatForPedType(type, (int)threatMask);
        }

        /// <summary>
        /// Removes from <paramref name="type"/> the threats in <paramref name="threatMask"/>
        /// (<c>CLEAR_THREAT_FOR_PED_TYPE</c>). The mask must match the one that was set.
        /// </summary>
        public static void ClearThreatForPedType(PedType type, PedThreat threatMask)
        {
            ClearThreatForPedType(type, (int)threatMask);
        }
    }
}
