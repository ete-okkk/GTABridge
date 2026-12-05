using GTABridge.ViceCity;

namespace GTABridge
{
    /// <summary>
    /// Radar blips, exposed as <see cref="Game.Radar"/>.
    ///
    /// <para>
    /// A blip is a slot of <c>CRadar::ms_RadarTrace</c>; <see cref="AddCoordBlip"/> returns
    /// the index so it can be changed or removed later. Keep the index: the game reuses slots
    /// and clearing the wrong one hides somebody else's marker.
    /// </para>
    /// </summary>
    public sealed class GameRadar
    {
        /// <summary>
        /// Adds a blip at a world position and returns its index (or -1 if the game has no free
        /// slot). <paramref name="colour"/> is one of the <c>BLIP_COLOUR_*</c> values of
        /// <see cref="eBlipColour"/>.
        /// </summary>
        public int AddCoordBlip(CVector position,
            uint colour = (uint)eBlipColour.BLIP_COLOUR_RED,
            eBlipDisplay display = eBlipDisplay.BLIP_DISPLAY_BOTH)
        {
            return CRadar.SetCoordBlip(eBlipType.BLIP_COORD, position, colour, display);
        }

        /// <summary>Adds a blip that follows an entity, identified by its handle.</summary>
        public void AddEntityBlip(eBlipType type, int handle,
            uint colour = (uint)eBlipColour.BLIP_COLOUR_RED,
            eBlipDisplay display = eBlipDisplay.BLIP_DISPLAY_BOTH)
        {
            CRadar.SetEntityBlip(type, handle, colour, display);
        }

        /// <summary>Removes the blip at <paramref name="index"/>.</summary>
        public void RemoveBlip(int index)
        {
            CRadar.ClearBlip(index);
        }
    }
}
