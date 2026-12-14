using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// A script fire (<c>START_SCRIPT_FIRE</c>). Keep the handle to extinguish it; a fire that
    /// is never removed is a leaked script fire.
    /// </summary>
    public readonly partial struct ScriptFire
    {
        private readonly bool _bound;
        private readonly int _generation;

        /// <summary>Fire handle returned by the opcode.</summary>
        public readonly int Handle;

        private ScriptFire(int handle)
        {
            Handle = handle;
            _generation = GameplayRuntime.WorldGeneration;
            _bound = true;
        }

        /// <summary>
        /// <c>true</c> while the handle was created by this API in the current world. The game
        /// exposes whether the fire was extinguished, not whether it still exists.
        /// </summary>
        public bool Exists
        {
            get { return _bound && Handle >= 0 && GameplayRuntime.IsCurrentWorld(_generation); }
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
                throw GameplayException.Stale("fire", action);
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

        // Reservoir sampling over the live pool. It is the same shape as CLEO's
        // GET_RANDOM_*_IN_SPHERE: one uniform pick, without allocating a list of candidates.
        private static readonly Random RandomSource = new Random();

        /// <summary>
        /// The current weather type (<c>CWeather::NewWeather</c>). CLEO's
        /// <c>GET_CURRENT_WEATHER</c>.
        /// </summary>
        public static Weather CurrentWeather
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CWeather.NewWeather;
            }
        }

        /// <summary>
        /// The weather the engine is blending away from (<c>CWeather::OldWeather</c>): during a
        /// transition it is the previous type, and <see cref="CurrentWeather"/> is the target.
        /// </summary>
        public static Weather PreviousWeather
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CWeather.OldWeather;
            }
        }

        /// <summary>
        /// The weather pinned by <see cref="SetWeather"/>/<see cref="SetWeatherNow"/>, or
        /// <see cref="Weather.None"/> when nothing is forced (<c>CWeather::ForcedWeather</c>
        /// holds -1 in that case).
        /// </summary>
        public static Weather ForcedWeather
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CWeather.ForcedWeather;
            }
        }

        /// <summary>
        /// A live ped within <paramref name="radius"/> of <paramref name="center"/>, or an
        /// invalid handle when there is none. <paramref name="skipDead"/> ignores peds with no
        /// health (CLEO's default) and the player is always excluded: this picks population,
        /// not the player.
        /// </summary>
        public static Ped RandomCharInSphere(CVector center, float radius, bool skipDead = true)
        {
            GameplayRuntime.EnsureGameThread();
            if (radius <= 0f)
                return default(Ped);

            CPool pool = CPools.PedPool;
            if (pool == null)
                return default(Ped);

            int found = 0;
            CPed chosen = null;
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CPed ped = new CPed(pointer);
                if (!ped.IsValid)
                    continue;
                if (Ped.IsPlayerType(ped.PedType))
                    continue;
                if (skipDead && ped.Health <= 0f)
                    continue;
                if (DistanceSquared(ped.Placement.pos, center) > radius * radius)
                    continue;

                found++;
                if (RandomSource.Next(found) == 0)
                    chosen = ped;
            }

            return chosen == null ? default(Ped) : Ped.From(chosen);
        }

        /// <summary>A live car within a sphere, or an invalid handle when there is none.</summary>
        public static Car RandomCarInSphere(CVector center, float radius, bool skipWrecked = true)
        {
            GameplayRuntime.EnsureGameThread();
            if (radius <= 0f)
                return default(Car);

            CPool pool = CPools.VehiclePool;
            if (pool == null)
                return default(Car);

            int found = 0;
            CVehicle chosen = null;
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CVehicle vehicle = new CVehicle(pointer);
                if (!vehicle.IsValid)
                    continue;
                if (skipWrecked && vehicle.Health <= 0f)
                    continue;
                if (DistanceSquared(vehicle.Placement.pos, center) > radius * radius)
                    continue;

                found++;
                if (RandomSource.Next(found) == 0)
                    chosen = vehicle;
            }

            return chosen == null ? default(Car) : Car.From(chosen);
        }

        /// <summary>A live object within a sphere, or an invalid handle when there is none.</summary>
        public static MapObject RandomObjectInSphere(CVector center, float radius)
        {
            GameplayRuntime.EnsureGameThread();
            if (radius <= 0f)
                return default(MapObject);

            CPool pool = CPools.ObjectPool;
            if (pool == null)
                return default(MapObject);

            int found = 0;
            CObject chosen = null;
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CObject mapObject = new CObject(pointer);
                if (!mapObject.IsValid)
                    continue;
                if (DistanceSquared(mapObject.Placement.pos, center) > radius * radius)
                    continue;

                found++;
                if (RandomSource.Next(found) == 0)
                    chosen = mapObject;
            }

            return chosen == null ? default(MapObject) : MapObject.From(chosen);
        }

        /// <summary>
        /// Resolves an SCM handle to a ped, a vehicle or an object, in that order, and reports
        /// whether it points to a live entity. The handle spaces are separate, so a ped and a
        /// car can share the number: the first family that matches wins, which is why
        /// <see cref="TryGetEntity(int, EntityKind, out Entity)"/> also exists.
        /// </summary>
        public static bool TryGetEntity(int handle, out Entity entity)
        {
            Ped ped;
            if (Ped.TryFromHandle(handle, out ped))
            {
                entity = Entity.FromPed(ped);
                return true;
            }

            Car car;
            if (Car.TryFromHandle(handle, out car))
            {
                entity = Entity.FromCar(car);
                return true;
            }

            MapObject mapObject;
            if (MapObject.TryFromHandle(handle, out mapObject))
            {
                entity = Entity.FromObject(mapObject);
                return true;
            }

            entity = default(Entity);
            return false;
        }

        /// <summary>Resolves an SCM handle when the caller already knows the family.</summary>
        public static bool TryGetEntity(int handle, EntityKind kind, out Entity entity)
        {
            switch (kind)
            {
                case EntityKind.Ped:
                    Ped ped;
                    if (Ped.TryFromHandle(handle, out ped))
                    {
                        entity = Entity.FromPed(ped);
                        return true;
                    }
                    break;

                case EntityKind.Car:
                    Car car;
                    if (Car.TryFromHandle(handle, out car))
                    {
                        entity = Entity.FromCar(car);
                        return true;
                    }
                    break;

                case EntityKind.Object:
                    MapObject mapObject;
                    if (MapObject.TryFromHandle(handle, out mapObject))
                    {
                        entity = Entity.FromObject(mapObject);
                        return true;
                    }
                    break;
            }

            entity = default(Entity);
            return false;
        }

        /// <summary>Wraps a ped handle; false when it is stale.</summary>
        public static bool TryGetPed(int handle, out Ped ped)
        {
            return Ped.TryFromHandle(handle, out ped);
        }

        /// <summary>Wraps a vehicle handle; false when it is stale.</summary>
        public static bool TryGetCar(int handle, out Car car)
        {
            return Car.TryFromHandle(handle, out car);
        }

        /// <summary>Wraps a map-object handle; false when it is stale.</summary>
        public static bool TryGetObject(int handle, out MapObject mapObject)
        {
            return MapObject.TryFromHandle(handle, out mapObject);
        }

        /// <summary>Live entities of one family.</summary>
        public static int Count(EntityKind kind)
        {
            switch (kind)
            {
                case EntityKind.Ped: return Ped.Count;
                case EntityKind.Car: return Car.Count;
                case EntityKind.Object: return MapObject.Count;
                default: return 0;
            }
        }

        /// <summary>
        /// Live entities of one family by type: <c>World.Count&lt;Ped&gt;()</c>. It rejects any
        /// other type with a <see cref="GameplayException"/> (there is no reflection here: every
        /// branch is a direct call).
        /// </summary>
        public static int Count<T>() where T : struct
        {
            if (typeof(T) == typeof(Ped))
                return Ped.Count;
            if (typeof(T) == typeof(Car))
                return Car.Count;
            if (typeof(T) == typeof(MapObject))
                return MapObject.Count;

            throw new GameplayException(
                "World.Count<T>: T must be Ped, Car or MapObject.\n" +
                "        Use World.Count(EntityKind.Ped/Car/Object) for a runtime value.");
        }

        /// <summary>Peds within a sphere (same as <see cref="Ped.InSphere"/>).</summary>
        public static Ped[] PedsInSphere(CVector center, float radius, bool skipDead = true,
            bool skipPlayer = true)
        {
            return Ped.InSphere(center, radius, skipDead, skipPlayer);
        }

        /// <summary>Vehicles within a sphere (same as <see cref="Car.InSphere"/>).</summary>
        public static Car[] CarsInSphere(CVector center, float radius, bool skipWrecked = true)
        {
            return Car.InSphere(center, radius, skipWrecked);
        }

        /// <summary>Map objects within a sphere (same as <see cref="MapObject.InSphere"/>).</summary>
        public static MapObject[] ObjectsInSphere(CVector center, float radius)
        {
            return MapObject.InSphere(center, radius);
        }

        /// <summary>
        /// Nearest live ped to <paramref name="position"/> within <paramref name="maxDistance"/>,
        /// or an invalid handle. <paramref name="predicate"/> filters while scanning. It scans
        /// the pool in place: no array and no closure of its own.
        /// </summary>
        public static Ped NearestPed(CVector position, float maxDistance,
            Func<Ped, bool> predicate = null)
        {
            GameplayRuntime.EnsureGameThread();
            if (maxDistance <= 0f)
                return default(Ped);

            CPool pool = CPools.PedPool;
            if (pool == null)
                return default(Ped);

            float best = maxDistance * maxDistance;
            CPed chosen = null;
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CPed raw = new CPed(pointer);
                if (!raw.IsValid)
                    continue;

                Ped ped = Ped.From(raw);
                if (!ped.Exists)
                    continue;
                if (predicate != null && !predicate(ped))
                    continue;

                float distance = DistanceSquared(raw.Placement.pos, position);
                if (distance > best)
                    continue;

                best = distance;
                chosen = raw;
            }

            return chosen == null ? default(Ped) : Ped.From(chosen);
        }

        /// <summary>Nearest live vehicle within a distance, or an invalid handle.</summary>
        public static Car NearestCar(CVector position, float maxDistance,
            Func<Car, bool> predicate = null)
        {
            GameplayRuntime.EnsureGameThread();
            if (maxDistance <= 0f)
                return default(Car);

            CPool pool = CPools.VehiclePool;
            if (pool == null)
                return default(Car);

            float best = maxDistance * maxDistance;
            CVehicle chosen = null;
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CVehicle raw = new CVehicle(pointer);
                if (!raw.IsValid)
                    continue;

                Car car = Car.From(raw);
                if (!car.Exists)
                    continue;
                if (predicate != null && !predicate(car))
                    continue;

                float distance = DistanceSquared(raw.Placement.pos, position);
                if (distance > best)
                    continue;

                best = distance;
                chosen = raw;
            }

            return chosen == null ? default(Car) : Car.From(chosen);
        }

        /// <summary>Nearest live map object within a distance, or an invalid handle.</summary>
        public static MapObject NearestObject(CVector position, float maxDistance,
            Func<MapObject, bool> predicate = null)
        {
            GameplayRuntime.EnsureGameThread();
            if (maxDistance <= 0f)
                return default(MapObject);

            CPool pool = CPools.ObjectPool;
            if (pool == null)
                return default(MapObject);

            float best = maxDistance * maxDistance;
            CObject chosen = null;
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CObject raw = new CObject(pointer);
                if (!raw.IsValid)
                    continue;

                MapObject mapObject = MapObject.From(raw);
                if (!mapObject.Exists)
                    continue;
                if (predicate != null && !predicate(mapObject))
                    continue;

                float distance = DistanceSquared(raw.Placement.pos, position);
                if (distance > best)
                    continue;

                best = distance;
                chosen = raw;
            }

            return chosen == null ? default(MapObject) : MapObject.From(chosen);
        }

        internal static float DistanceSquared(CVector a, CVector b)
        {
            float x = a.X - b.X;
            float y = a.Y - b.Y;
            float z = a.Z - b.Z;
            return x * x + y * y + z * z;
        }
    }
}
