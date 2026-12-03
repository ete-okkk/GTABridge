using GTASDK.ViceCity;

namespace GTASDK.Gameplay
{
    /// <summary>
    /// A script fire (<c>START_SCRIPT_FIRE</c>). Keep the handle to extinguish it; a fire that
    /// is never removed is a leaked script fire.
    /// </summary>
    public readonly partial struct ScriptFire
    {
        private readonly bool _bound;

        /// <summary>Fire handle returned by the opcode.</summary>
        public readonly int Handle;

        private ScriptFire(int handle)
        {
            Handle = handle;
            _bound = true;
        }

        /// <summary>
        /// <c>true</c> while the handle was created by this API. The game exposes whether the
        /// fire was extinguished, not whether it still exists.
        /// </summary>
        public bool Exists
        {
            get { return _bound && Handle >= 0; }
        }

        /// <summary>True after the fire went out by itself.</summary>
        public bool IsExtinguished
        {
            get
            {
                return Exists && ScriptCall.Condition(ScriptCommands.IS_SCRIPT_FIRE_EXTINGUISHED, Handle);
            }
        }

        internal static ScriptFire FromHandle(int handle)
        {
            return handle < 0 ? default(ScriptFire) : new ScriptFire(handle);
        }

        /// <summary>Extinguishes the fire.</summary>
        public void Remove()
        {
            if (Exists)
                ScriptCall.Call(ScriptCommands.REMOVE_SCRIPT_FIRE, Handle);
        }

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("fuego", action);
        }

        public override string ToString()
        {
            return Exists ? "ScriptFire(" + Handle + ")" : "ScriptFire(invalid)";
        }
    }

    /// <summary>
    /// World-level commands: time, weather, density, ground, explosions and area cleanup.
    /// They are global and therefore static; they do not need an entity handle.
    /// </summary>
    public static partial class World
    {
        /// <summary>Current game time in milliseconds.</summary>
        public static int GameTimeMs
        {
            get { return GameplayRuntime.NowMilliseconds; }
        }

        /// <summary>Changes the game speed (1 = normal).</summary>
        public static void SetTimeScale(float scale)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_TIME_SCALE, scale);
        }

        /// <summary>Traffic density multiplier (1 = normal).</summary>
        public static void SetCarDensity(float multiplier)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_CAR_DENSITY_MULTIPLIER, multiplier);
        }

        /// <summary>Pedestrian density multiplier (1 = normal).</summary>
        public static void SetPedDensity(float multiplier)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.SET_PED_DENSITY_MULTIPLIER, multiplier);
        }

        /// <summary>Forces a weather type with a smooth transition.</summary>
        public static void SetWeather(Weather weather)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.FORCE_WEATHER, (int)weather);
        }

        /// <summary>Forces a weather type immediately.</summary>
        public static void SetWeatherNow(Weather weather)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.FORCE_WEATHER_NOW, (int)weather);
        }

        /// <summary>Releases the forced weather.</summary>
        public static void ReleaseWeather()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.RELEASE_WEATHER);
        }

        /// <summary>Ground Z for a 2D coordinate (native query).</summary>
        public static float GroundZ(float x, float y)
        {
            GameplayRuntime.EnsureGameThread();
            return CWorld.FindGroundZForCoord(x, y);
        }

        /// <summary>Ground Z for a 3D coordinate through the SCM opcode.</summary>
        public static float GroundZ(float x, float y, float z)
        {
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.GET_GROUND_Z_FOR_3D_COORD,
                x, y, z, new LocalVar(0));
            return ScriptCall.FloatAt(locals, 0);
        }

        /// <summary>True when there is a clear line of sight between two points.</summary>
        public static bool HasLineOfSight(CVector from, CVector to, bool buildings = true,
            bool vehicles = true, bool peds = true, bool objects = true)
        {
            GameplayRuntime.EnsureGameThread();
            return CWorld.GetIsLineOfSightClear(ref from, ref to, buildings, vehicles, peds,
                objects, true, true, true);
        }

        /// <summary>Creates an explosion.</summary>
        public static void Explosion(CVector position, eExplosionType type)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.ADD_EXPLOSION, position.X, position.Y, position.Z,
                (int)type);
        }

        /// <summary>Creates an explosion with the typed Sanny <see cref="ExplosionType"/>.</summary>
        public static void Explosion(CVector position, ExplosionType type)
        {
            Explosion(position, (eExplosionType)(int)type);
        }

        /// <summary>Creates a silent explosion.</summary>
        public static void ExplosionNoSound(CVector position, eExplosionType type)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.ADD_EXPLOSION_NO_SOUND, position.X, position.Y,
                position.Z, (int)type);
        }

        /// <summary>Creates a silent explosion with the typed enum.</summary>
        public static void ExplosionNoSound(CVector position, ExplosionType type)
        {
            ExplosionNoSound(position, (eExplosionType)(int)type);
        }

        /// <summary>Starts a script fire and returns its handle.</summary>
        public static ScriptFire CreateFire(CVector position)
        {
            GameplayRuntime.EnsureGameThread();
            int[] locals = ScriptCall.Run(ScriptCommands.START_SCRIPT_FIRE,
                position.X, position.Y, position.Z, new LocalVar(0));
            ScriptFire fire = ScriptFire.FromHandle(ScriptCall.IntAt(locals, 0));
            MissionScope.Track(fire);
            return fire;
        }

        /// <summary>Removes every script fire.</summary>
        public static void RemoveAllFires()
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.REMOVE_ALL_SCRIPT_FIRES);
        }

        /// <summary>Clears everything inside a radius.</summary>
        public static void ClearArea(CVector position, float radius, bool clearParticles = true)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.CLEAR_AREA, position.X, position.Y, position.Z,
                radius, clearParticles);
        }

        /// <summary>Removes cars inside a box.</summary>
        public static void ClearCars(CVector min, CVector max)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.CLEAR_AREA_OF_CARS,
                min.X, min.Y, min.Z, max.X, max.Y, max.Z);
        }

        /// <summary>Removes peds inside a box.</summary>
        public static void ClearPeds(CVector min, CVector max)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.CLEAR_AREA_OF_CHARS,
                min.X, min.Y, min.Z, max.X, max.Y, max.Z);
        }

        /// <summary>Draws a debug sphere for one frame.</summary>
        public static void DrawSphere(CVector position, float diameter)
        {
            GameplayRuntime.EnsureGameThread();
            ScriptCall.Call(ScriptCommands.DRAW_SPHERE,
                position.X, position.Y, position.Z, diameter);
        }

        /// <summary>True when an area contains something the flags select.</summary>
        public static bool IsAreaOccupied(CVector min, CVector max, bool solid = true,
            bool cars = true, bool peds = true, bool objects = true, bool particles = false)
        {
            GameplayRuntime.EnsureGameThread();
            return ScriptCall.Condition(ScriptCommands.IS_AREA_OCCUPIED,
                min.X, min.Y, min.Z, max.X, max.Y, max.Z, solid, cars, peds, objects, particles);
        }

        /// <summary>Picks a random car of a model inside a box.</summary>
        public static Car RandomCar(CVector min, CVector max, Model model)
        {
            GameplayRuntime.EnsureGameThread();
            if (!model.IsValid || !model.IsVehicle)
                return default(Car);

            int[] locals = ScriptCall.Run(ScriptCommands.GET_RANDOM_CAR_OF_TYPE_IN_AREA,
                min.X, min.Y, max.X, max.Y, model.Id, new LocalVar(0));
            return Car.FromHandle(ScriptCall.IntAt(locals, 0));
        }
    }
}
