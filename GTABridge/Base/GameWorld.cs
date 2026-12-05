using GTABridge.ViceCity;

namespace GTABridge
{
    /// <summary>
    /// The handful of <see cref="CWorld"/> operations a mod needs day to day, exposed as
    /// <see cref="Game.World"/>.
    ///
    /// <para>
    /// These are thin wrappers, not a second implementation: every method forwards to the
    /// documented <see cref="CWorld"/> function. They exist so the common case (ground height
    /// under the player, is there a wall between two points, add or remove an entity) does not
    /// require the caller to remember the flags of the full signatures.
    /// </para>
    /// </summary>
    public sealed class GameWorld
    {
        /// <summary>
        /// World position of the player, or <c>default</c> (0,0,0) when there is no player.
        /// Check <see cref="Game.IsPlaying"/> if (0,0,0) is a meaningful position for you.
        /// </summary>
        public CVector PlayerPosition
        {
            get
            {
                CPlayerPed player;
                return Game.TryGetPlayer(out player) ? player.Placement.pos : default(CVector);
            }
        }

        /// <summary>Height of the ground at (x, y), as the game computes it.</summary>
        public float FindGroundZ(float x, float y)
        {
            return CWorld.FindGroundZForCoord(x, y);
        }

        /// <summary>
        /// True when nothing blocks the straight line between <paramref name="origin"/> and
        /// <paramref name="target"/>. Checks buildings, vehicles, peds and objects (the flags
        /// the missions use most).
        /// </summary>
        public bool HasLineOfSight(CVector origin, CVector target)
        {
            return CWorld.GetIsLineOfSightClear(ref origin, ref target,
                true, true, true, true, false, false, false);
        }

        /// <summary>
        /// Adds an entity to the world so the game processes and renders it. The wrapper is
        /// checked first: handing a stale pointer to the game is a native access violation.
        /// </summary>
        /// <returns>False when the entity pointer is not valid.</returns>
        public bool Add(CEntity entity)
        {
            if (entity == null || !entity.IsValid)
                return false;
            CWorld.Add(entity);
            return true;
        }

        /// <summary>Removes an entity from the world. Same validation as <see cref="Add"/>.</summary>
        /// <returns>False when the entity pointer is not valid.</returns>
        public bool Remove(CEntity entity)
        {
            if (entity == null || !entity.IsValid)
                return false;
            CWorld.Remove(entity);
            return true;
        }
    }
}
