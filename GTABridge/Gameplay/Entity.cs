using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// Family of a world entity. It is the SDK's own enum (not an engine value): the handle
    /// spaces of peds, vehicles and objects are separate, so a kind plus a handle identifies one.
    /// </summary>
    public enum EntityKind
    {
        /// <summary>Not an entity (a default <see cref="Entity"/>).</summary>
        None = 0,

        /// <summary>A ped (<see cref="Ped"/>).</summary>
        Ped = 1,

        /// <summary>A vehicle (<see cref="Car"/>).</summary>
        Car = 2,

        /// <summary>A dynamic map object (<see cref="MapObject"/>).</summary>
        Object = 3
    }

    /// <summary>
    /// One world entity, whatever its family: the common shape of <see cref="Ped"/>,
    /// <see cref="Car"/> and <see cref="MapObject"/> for code that does not care which one it is
    /// (a radar, a cleanup pass, a "delete everything in the area").
    ///
    /// <code>
    /// Entity entity = Entity.FromPed(Ped.FromHandle(handle));
    /// if (entity.Exists)
    ///     entity.Delete();
    /// </code>
    ///
    /// <para>
    /// The value is a kind plus an SCM handle, so it stays small and can go stale like the
    /// wrappers; <see cref="Exists"/> re-reads the pool. Every property dispatches to the
    /// matching wrapper, so there is no duplicated native code here. Heading is in
    /// <b>degrees</b> (the Sanny convention the rest of the easy layer uses) and
    /// <see cref="Model"/> is read-only: use <c>entity.AsPed().Model = ...</c> when the ped is
    /// the one that has to change skin.
    /// </para>
    ///
    /// <para>
    /// There is no <c>IEntity</c> on purpose: casting these structs to an interface would box
    /// them, which is exactly what a per-frame query must not do. Use <see cref="EntityKind"/>
    /// and the <c>As*</c> methods instead.
    /// </para>
    /// </summary>
    public readonly struct Entity : IEquatable<Entity>
    {
        private readonly bool _bound;
        private readonly int _generation;

        /// <summary>Family of the entity.</summary>
        public readonly EntityKind Kind;

        /// <summary>SCM handle used by every opcode. <c>-1</c> when it could not be resolved.</summary>
        public readonly int Handle;

        private Entity(EntityKind kind, int handle)
        {
            Kind = kind;
            Handle = handle;
            _generation = GameplayRuntime.WorldGeneration;
            _bound = true;
        }

        /// <summary>True for a value built from a live wrapper (not <c>default</c>).</summary>
        public bool IsValid
        {
            get { return _bound && Kind != EntityKind.None && Handle >= 0; }
        }

        /// <summary>True while this value belongs to the world the game is running now.</summary>
        private bool InWorld
        {
            get { return _bound && GameplayRuntime.IsCurrentWorld(_generation); }
        }

        /// <summary>
        /// True while the entity still exists in its pool <b>and</b> belongs to the current
        /// world. After a save load every value built before it reports <c>false</c>, even when
        /// the engine reused the same pool slot and address.
        /// </summary>
        public bool Exists
        {
            get
            {
                if (!InWorld)
                    return false;

                switch (Kind)
                {
                    case EntityKind.Ped: return AsPed().Exists;
                    case EntityKind.Car: return AsCar().Exists;
                    case EntityKind.Object: return AsObject().Exists;
                    default: return false;
                }
            }
        }

        /// <summary>World position. Setting it moves the entity.</summary>
        public CVector Position
        {
            get
            {
                if (!InWorld)
                    return default(CVector);

                switch (Kind)
                {
                    case EntityKind.Ped: return AsPed().Position;
                    case EntityKind.Car: return AsCar().Position;
                    case EntityKind.Object: return AsObject().Position;
                    default: return default(CVector);
                }
            }
            set
            {
                switch (Kind)
                {
                    case EntityKind.Ped:
                        Ped ped = AsPed();
                        ped.Position = value;
                        return;
                    case EntityKind.Car:
                        Car car = AsCar();
                        car.Position = value;
                        return;
                    case EntityKind.Object:
                        MapObject mapObject = AsObject();
                        mapObject.Position = value;
                        return;
                }
            }
        }

        /// <summary>
        /// Model of the entity, or an invalid model when the handle is stale. Read it from the
        /// wrapper when you need to change it (<c>AsPed().Model = ...</c>).
        /// </summary>
        public Model Model
        {
            get
            {
                if (!InWorld)
                    return default(Model);

                switch (Kind)
                {
                    case EntityKind.Ped: return AsPed().Model;
                    case EntityKind.Car: return AsCar().Model;
                    case EntityKind.Object: return AsObject().Model;
                    default: return default(Model);
                }
            }
        }

        /// <summary>Heading in degrees (Sanny convention), like the wrappers.</summary>
        public float Heading
        {
            get
            {
                if (!InWorld)
                    return 0f;

                switch (Kind)
                {
                    case EntityKind.Ped: return AsPed().Heading;
                    case EntityKind.Car: return AsCar().Heading;
                    case EntityKind.Object: return AsObject().Heading;
                    default: return 0f;
                }
            }
            set
            {
                switch (Kind)
                {
                    case EntityKind.Ped:
                        Ped ped = AsPed();
                        ped.Heading = value;
                        return;
                    case EntityKind.Car:
                        Car car = AsCar();
                        car.Heading = value;
                        return;
                    case EntityKind.Object:
                        MapObject mapObject = AsObject();
                        mapObject.Heading = value;
                        return;
                }
            }
        }

        /// <summary>True when the entity is inside the camera view.</summary>
        public bool IsOnScreen
        {
            get
            {
                if (!InWorld)
                    return false;

                switch (Kind)
                {
                    case EntityKind.Ped: return AsPed().IsOnScreen;
                    case EntityKind.Car: return AsCar().IsOnScreen;
                    case EntityKind.Object: return AsObject().IsOnScreen;
                    default: return false;
                }
            }
        }

        /// <summary>Deletes the entity through the matching opcode. A stale handle is a no-op.</summary>
        public void Delete()
        {
            if (!InWorld)
                return;

            switch (Kind)
            {
                case EntityKind.Ped: AsPed().Delete(); return;
                case EntityKind.Car: AsCar().Delete(); return;
                case EntityKind.Object: AsObject().Delete(); return;
            }
        }

        /// <summary>The ped, or throws when this entity is a car or an object.</summary>
        public Ped AsPed()
        {
            Require(EntityKind.Ped);
            return Ped.FromHandle(Handle);
        }

        /// <summary>The vehicle, or throws when this entity is a ped or an object.</summary>
        public Car AsCar()
        {
            Require(EntityKind.Car);
            return Car.FromHandle(Handle);
        }

        /// <summary>The object, or throws when this entity is a ped or a vehicle.</summary>
        public MapObject AsObject()
        {
            Require(EntityKind.Object);
            return MapObject.FromHandle(Handle);
        }

        /// <summary>Wraps a ped, or returns an invalid entity when the wrapper is default.</summary>
        public static Entity FromPed(Ped ped)
        {
            return ped.IsBound ? new Entity(EntityKind.Ped, ped.Handle) : default(Entity);
        }

        /// <summary>Wraps a vehicle, or returns an invalid entity when the wrapper is default.</summary>
        public static Entity FromCar(Car car)
        {
            return car.IsBound ? new Entity(EntityKind.Car, car.Handle) : default(Entity);
        }

        /// <summary>Wraps a map object, or returns an invalid entity when the wrapper is default.</summary>
        public static Entity FromObject(MapObject mapObject)
        {
            return mapObject.IsBound ? new Entity(EntityKind.Object, mapObject.Handle) : default(Entity);
        }

        private void Require(EntityKind kind)
        {
            if (!IsValid)
                throw new GameplayException(
                    "Entity: this value is not bound to an entity.\n" +
                    "        Build it with Entity.FromPed/FromCar/FromObject.");
            if (!GameplayRuntime.IsCurrentWorld(_generation))
                throw new GameplayException(
                    "Entity: this value belongs to a world that no longer exists (a save was " +
                    "loaded or a new game started).\n" +
                    "        Re-resolve it with World.TryGetPed/TryGetCar/TryGetObject; do not " +
                    "keep entity values across saves.");
            if (Kind != kind)
                throw new GameplayException(
                    "Entity: this is a " + Kind + ", not a " + kind + ".\n" +
                    "        Check Entity.Kind before calling As" + kind + ".");
        }

        /// <summary>True when both values point at the same kind and handle in the same world.</summary>
        public bool Equals(Entity other)
        {
            return _bound == other._bound && _generation == other._generation &&
                Kind == other.Kind && Handle == other.Handle;
        }

        public override bool Equals(object obj)
        {
            return obj is Entity other && Equals(other);
        }

        public override int GetHashCode()
        {
            return ((int)Kind * 397) ^ Handle;
        }

        public override string ToString()
        {
            return Kind + "#" + Handle;
        }

        public static bool operator ==(Entity a, Entity b) => a.Equals(b);

        public static bool operator !=(Entity a, Entity b) => !a.Equals(b);
    }
}
