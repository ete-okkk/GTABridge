using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Particle types of <c>CParticle::AddParticle</c> (the <c>tParticleType</c> table). This is
    /// the table <c>CREATE_SINGLE_PARTICLE</c> indexes, and it is <b>not</b> the particle-object
    /// table (<see cref="ParticleObject"/>, used by <see cref="Fx.MovingParticle"/>). Values
    /// come from the reversed VC 1.0 source (<c>src/renderer/ParticleType.h</c>) and are pinned
    /// by the unit tests.
    /// </summary>
    public enum ParticleType
    {
        Spark = 0,
        SparkSmall = 1,
        WaterSpark = 2,
        WheelDirt = 3,
        Sand = 4,
        WheelWater = 5,
        Blood = 6,
        BloodSmall = 7,
        BloodSpurt = 8,
        Debris = 9,
        Debris2 = 10,
        Flyers = 11,
        Water = 12,
        Flame = 13,
        Fireball = 14,
        Gunflash = 15,
        GunflashNoanim = 16,
        Gunsmoke = 17,
        Gunsmoke2 = 18,
        CigaretteSmoke = 19,
        Smoke = 20,
        SmokeSlowmotion = 21,
        DryIce = 22,
        Teargas = 23,
        GaragepaintSpray = 24,
        Shard = 25,
        Splash = 26,
        Carflame = 27,
        Steam = 28,
        Steam2 = 29,
        SteamNy = 30,
        SteamNySlowmotion = 31,
        GroundSteam = 32,
        EngineSteam = 33,
        Raindrop = 34,
        RaindropSmall = 35,
        RainSplash = 36,
        RainSplashBiggrow = 37,
        RainSplashup = 38,
        Waterspray = 39,
        Waterdrop = 40,
        Blooddrop = 41,
        ExplosionMedium = 42,
        ExplosionLarge = 43,
        ExplosionMfast = 44,
        ExplosionLfast = 45,
        CarSplash = 46,
        BoatSplash = 47,
        BoatThrustjet = 48,
        WaterHydrant = 49,
        WaterCannon = 50,
        ExtinguishSteam = 51,
        PedSplash = 52,
        PedfootDust = 53,
        CarDust = 54,
        HeliDust = 55,
        HeliAttack = 56,
        EngineSmoke = 57,
        EngineSmoke2 = 58,
        CarflameSmoke = 59,
        FireballSmoke = 60,
        PaintSmoke = 61,
        TreeLeaves = 62,
        CarcollisionDust = 63,
        CarDebris = 64,
        BirdDebris = 65,
        HeliDebris = 66,
        ExhaustFumes = 67,
        RubberSmoke = 68,
        BurningrubberSmoke = 69,
        BullethitSmoke = 70,
        GunshellFirst = 71,
        Gunshell = 72,
        GunshellBump1 = 73,
        GunshellBump2 = 74,
        RocketSmoke = 75,
        Test = 76,
        BirdFront = 77,
        ShipSide = 78,
        Beastie = 79,
        Raindrop2D = 80,
        Heathaze = 81,
        HeathazeInDist = 82,
    }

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

        /// <summary>Creates an explosion with the typed Sanny <see cref="ExplosionType"/>.</summary>
        public static void Explosion(CVector position, ExplosionType type)
        {
            World.Explosion(position, type);
        }

        /// <summary>Creates a silent explosion.</summary>
        public static void ExplosionNoSound(CVector position, eExplosionType type)
        {
            World.ExplosionNoSound(position, type);
        }

        /// <summary>Creates a silent explosion with the typed enum.</summary>
        public static void ExplosionNoSound(CVector position, ExplosionType type)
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

        /// <summary>
        /// Draws a corona with the typed <see cref="CoronaType"/> and <see cref="FlareType"/>. It
        /// is a single-frame draw: call it again every frame while the glow must stay visible.
        /// </summary>
        public static void Corona(CVector position, float size, CoronaType coronaType,
            FlareType flareType, int red, int green, int blue)
        {
            Corona(position, size, (int)coronaType, (int)flareType, red, green, blue);
        }

        /// <summary>Draws the corona of a weapon shop (typed overload).</summary>
        public static void WeaponshopCorona(CVector position, float size, CoronaType coronaType,
            FlareType flareType, int red, int green, int blue)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.DRAW_WEAPONSHOP_CORONA,
                position.X, position.Y, position.Z, size, (int)coronaType, (int)flareType,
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
            if (particleType < 0 || particleType > MaxParticleType)
                throw new GameplayException(
                    "Fx.Particle: particle type " + particleType + " is outside the tParticleType " +
                    "table (0.." + MaxParticleType + ").\n" +
                    "        Use the ParticleType enum. ParticleObject is a different table " +
                    "(MovingParticle).");
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.CREATE_SINGLE_PARTICLE, particleType,
                position.X, position.Y, position.Z,
                strength.X, strength.Y, strength.Z, scale);
        }

        /// <summary>Last valid value of the <c>tParticleType</c> table (HeathazeInDist).</summary>
        private const int MaxParticleType = 82;

        /// <summary>Last valid value of the <c>eParticleObjectType</c> table.</summary>
        private const int MaxParticleObject = 21;

        /// <summary>
        /// Creates a single particle with the typed <see cref="ParticleType"/> table. This is the
        /// <c>tParticleType</c> table (spark, smoke, flame...), not the particle-object table of
        /// <see cref="MovingParticle"/>.
        /// </summary>
        public static void Particle(ParticleType particle, CVector position, CVector strength,
            float scale)
        {
            Particle((int)particle, position, strength, scale);
        }

        /// <summary>
        /// Creates a moving particle effect with a force, scale, colour and duration. The typed
        /// variant of <c>ADD_MOVING_PARTICLE_EFFECT</c>.
        /// </summary>
        public static void MovingParticle(ParticleObject particle, CVector position,
            CVector strength, float scale, int red, int green, int blue, int durationMs)
        {
            int id = (int)particle;
            if (id < 0 || id > MaxParticleObject)
                throw new GameplayException(
                    "Fx.MovingParticle: particle object " + id + " is outside the " +
                    "eParticleObjectType table (0.." + MaxParticleObject + ").\n" +
                    "        Use the ParticleObject enum. ParticleType is a different table " +
                    "(Fx.Particle).");

            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.ADD_MOVING_PARTICLE_EFFECT, id,
                position.X, position.Y, position.Z,
                strength.X, strength.Y, strength.Z, scale, red, green, blue, durationMs);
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
