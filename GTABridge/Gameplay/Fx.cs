using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Visual effects: explosions, coronas, big gun flashes and simple particles. They are
    /// one-frame/one-shot effects; the game owns their lifetime.
    /// </summary>
    public static partial class Fx
    {
        /// <summary>Creates an explosion (alias of <see cref="World.Explosion"/>).</summary>
        public static void Explosion(CVector position, eExplosionType type)
        {
            World.Explosion(position, type);
        }

        /// <summary>Creates a silent explosion.</summary>
        public static void ExplosionNoSound(CVector position, eExplosionType type)
        {
            World.ExplosionNoSound(position, type);
        }

        /// <summary>Draws a corona at a world position.</summary>
        public static void Corona(CVector position, float size, int coronaType, int flareType,
            int red, int green, int blue)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.DRAW_CORONA,
                position.X, position.Y, position.Z, size, coronaType, flareType,
                red, green, blue);
        }

        /// <summary>Draws a big gun flash between two points.</summary>
        public static void BigGunFlash(CVector from, CVector to)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.ADD_BIG_GUN_FLASH,
                from.X, from.Y, from.Z, to.X, to.Y, to.Z);
        }

        /// <summary>Creates a single particle with a force vector.</summary>
        public static void Particle(int particleType, CVector position, CVector strength,
            float scale)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.CREATE_SINGLE_PARTICLE, particleType,
                position.X, position.Y, position.Z,
                strength.X, strength.Y, strength.Z, scale);
        }

        /// <summary>Removes particle effects inside a box.</summary>
        public static void RemoveParticles(CVector min, CVector max)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.REMOVE_PARTICLE_EFFECTS_IN_AREA,
                min.X, min.Y, min.Z, max.X, max.Y, max.Z);
        }
    }
}
