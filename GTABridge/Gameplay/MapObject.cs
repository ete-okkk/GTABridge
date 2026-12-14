using System;
using System.Collections.Generic;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>Visits a live map object. Return <c>false</c> to stop the scan early.</summary>
    public delegate bool MapObjectVisitor(MapObject mapObject);

    /// <summary>
    /// A dynamic map object. It is the task-oriented counterpart of <see cref="CObject"/>
    /// (Sanny calls these "objects"). Like <see cref="Ped.Create(Model, CVector, float)"/> and
    /// <see cref="Car.Create(Model, CVector, float)"/>, <see cref="Create"/> does not load the
    /// model: request it first with <see cref="Streaming"/>.
    /// </summary>
    public readonly partial struct MapObject : IEquatable<MapObject>
    {
        private readonly bool _bound;
        private readonly int _generation;

        /// <summary>The raw <c>CObject</c> wrapper, or <c>null</c> when the handle is stale.</summary>
        public readonly CObject Raw;

        /// <summary>SCM handle used by every opcode. <c>-1</c> when it could not be resolved.</summary>
        public readonly int Handle;

        private MapObject(CObject raw, int handle)
        {
            Raw = raw;
            Handle = handle;
            _generation = GameplayRuntime.WorldGeneration;
            _bound = true;
        }

        /// <summary>True when the value came from a constructor or a factory (not <c>default</c>).</summary>
        internal bool IsBound
        {
            get { return _bound; }
        }

        /// <summary>
        /// True while the object still exists in the pool and belongs to the current world: a
        /// save load rebuilds the pool, so a handle from before the load reports <c>false</c>
        /// even if the engine reused its slot and address.
        /// </summary>
        public bool Exists
        {
            get
            {
                if (!_bound || !GameplayRuntime.IsCurrentWorld(_generation))
                    return false;

                CPool pool = CPools.ObjectPool;
                if (pool != null && Handle >= 0)
                {
                    IntPtr pointer = pool.GetAtRef(Handle);
                    if (pointer == IntPtr.Zero && Handle < pool.m_nSize)
                        pointer = pool.GetAt(Handle);

                    if (pointer == IntPtr.Zero)
                        return false;

                    return Raw == null || pointer.ToInt32() == Raw.BaseAddress;
                }

                return Raw != null && Raw.IsValid;
            }
        }

        /// <summary>World position.</summary>
        public CVector Position
        {
            get
            {
                Ensure("MapObject.Position");
                return Raw.Placement.pos;
            }
            set
            {
                Ensure("MapObject.Position");
                Raw.Placement.pos = value;
            }
        }

        /// <summary>Heading in degrees (Sanny convention).</summary>
        public float Heading
        {
            get
            {
                if (!Exists || Handle < 0)
                    return 0f;

                int[] locals = ScriptCall.Run(ScriptCommands.GET_OBJECT_HEADING, Handle, new LocalVar(0));
                return ScriptCall.FloatAt(locals, 0);
            }
            set
            {
                Ensure("MapObject.Heading");
                if (Handle >= 0)
                    ScriptCall.Call(ScriptCommands.SET_OBJECT_HEADING, Handle, value);
                else
                    Raw.Placement.SetHeading(value * (float)System.Math.PI / 180f);
            }
        }

        /// <summary>
        /// Model the object is using, or an invalid model when the handle is stale. It reads the
        /// engine field directly (objects have no <c>SET_OBJECT_MODEL</c>: change the model by
        /// creating the object again).
        /// </summary>
        public Model Model
        {
            get
            {
                if (!Exists || Raw == null)
                    return default(Model);

                int id = Raw.ModelIndex;
                return id >= 0 && CModelInfo.GetModelInfo(id) != null ? Model.FromId(id) : default(Model);
            }
        }

        /// <summary>True when the object is in water.</summary>
        public bool IsInWater
        {
            get { return Check(ScriptCommands.IS_OBJECT_IN_WATER); }
        }

        /// <summary>True when the object is visible on screen.</summary>
        public bool IsOnScreen
        {
            get { return Check(ScriptCommands.IS_OBJECT_ON_SCREEN); }
        }

        /// <summary>True when the object has received damage.</summary>
        public bool HasBeenDamaged
        {
            get { return Check(ScriptCommands.HAS_OBJECT_BEEN_DAMAGED); }
        }

        /// <summary>True when the object has collided with something.</summary>
        public bool HasCollided
        {
            get { return Check(ScriptCommands.HAS_OBJECT_COLLIDED_WITH_ANYTHING); }
        }

        /// <summary>
        /// True when the engine treats the object as static map geometry
        /// (<c>CEntity::bIsStatic</c>, 0x51 bit 2). <see cref="Create"/> makes a static object;
        /// a collision can move it and <see cref="SetDynamic"/>(true) clears the bit.
        /// </summary>
        public bool IsStatic
        {
            get { return Exists && Raw != null && Raw.IsStatic; }
        }

        /// <summary>
        /// True when the object takes part in collisions (<c>CEntity::bUsesCollision</c>,
        /// 0x51 bit 0, the bit <c>SET_OBJECT_COLLISION</c> writes).
        /// </summary>
        public bool HasCollision
        {
            get { return Exists && Raw != null && Raw.UseCollision; }
        }

        /// <summary>
        /// Applies damage through <c>CObject::ObjectDamage</c> (0x4E0990), the native the engine
        /// calls when something hits the object. Vice City keeps no health for objects: what
        /// happens depends on the model's entry in <c>data/object.dat</c> (the
        /// <i>collision damage effect</i> column). A smashable model (a <c>woodenbox</c>, a
        /// <c>cardbox</c>, a <c>trafficcone</c>...) plays its effect and disappears, while a
        /// model without an effect ignores the hit. A value of 0 or less does nothing.
        /// </summary>
        public void Damage(float amount)
        {
            Ensure("MapObject.Damage");
            if (amount <= 0f)
                return;

            Raw.ObjectDamage(amount);
        }

        /// <summary>
        /// Breaks the object with the heaviest hit the native understands
        /// (<c>CObject::ObjectDamage(1000)</c>, the value the engine uses by default). It is the
        /// closest thing to Sanny's <c>BREAK_OBJECT</c>, which Vice City does not have: a model
        /// with a smash effect in <c>object.dat</c> breaks, a static prop ignores it. After the
        /// call the handle can already be stale, so check <see cref="Exists"/>.
        /// </summary>
        public void Break()
        {
            Ensure("MapObject.Break");
            Raw.ObjectDamage(1000f);
        }

        /// <summary>
        /// Creates an object. The model must already be loaded.
        /// </summary>
        public static MapObject Create(Model model, CVector position, float headingDegrees = 0f)
        {
            GameplayRuntime.EnsureGameThread();

            if (!model.IsValid)
                throw GameplayException.BadModel(model.ToString());

            if (!CStreaming.HasModelLoaded(model.Id))
                throw GameplayException.ModelNotLoaded("MapObject.Create", model);

            Diagnostics.Breadcrumb("GTABridge.Gameplay MapObject.Create: model #" + model.Id);
            int[] locals = ScriptCall.Run(ScriptCommands.CREATE_OBJECT, model.Id,
                position.X, position.Y, position.Z, new LocalVar(0));

            int handle = ScriptCall.IntAt(locals, 0);
            if (handle < 0)
                throw new GameplayException(
                    "MapObject.Create: the game could not create object " + model + ".\n" +
                    "        Check that the object pool is not full and that the model is valid.");

            MapObject mapObject = FromHandle(handle);
            if (!mapObject.Exists)
                throw new GameplayException(
                    "MapObject.Create: the game returned handle " + handle +
                    " but there is no CObject in the pool.");

            if (headingDegrees != 0f)
                ScriptCall.Call(ScriptCommands.SET_OBJECT_HEADING, handle, headingDegrees);

            MissionScope.Track(mapObject);
            return mapObject;
        }

        /// <summary>Wraps an SCM object handle.</summary>
        public static MapObject FromHandle(int handle)
        {
            return new MapObject(GameplayRuntime.ResolveObject(handle), handle);
        }

        /// <summary>Wraps a <see cref="CObject"/> obtained from the SDK.</summary>
        public static MapObject From(CObject raw)
        {
            if (raw == null || !raw.IsValid)
                return default(MapObject);
            return new MapObject(raw, GameplayRuntime.HandleFor(raw));
        }

        /// <summary>Wraps a handle and reports whether it still points to a live object.</summary>
        public static bool TryFromHandle(int handle, out MapObject mapObject)
        {
            mapObject = FromHandle(handle);
            return mapObject.Exists;
        }

        /// <summary>
        /// Live objects in the pool. It scans every slot, so use it for a one-off query and not
        /// every frame; <see cref="ForEach"/> and <see cref="InSphere"/> are the per-frame forms.
        /// </summary>
        public static int Count
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                CPool pool = CPools.ObjectPool;
                return pool == null ? 0 : (int)pool.GetNoOfUsedSpaces();
            }
        }

        /// <summary>
        /// A snapshot of every live object. It allocates one array per call: use it for a one-off
        /// query (a command, an event), not every frame.
        /// </summary>
        public static MapObject[] All()
        {
            GameplayRuntime.EnsureGameThread();
            CPool pool = CPools.ObjectPool;
            if (pool == null)
                return Array.Empty<MapObject>();

            var result = new List<MapObject>(pool.m_nSize);
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CObject raw = new CObject(pointer);
                if (!raw.IsValid)
                    continue;

                result.Add(From(raw));
            }

            return result.ToArray();
        }

        /// <summary>
        /// Scans the pool and calls <paramref name="visitor"/> for each live object until it
        /// returns <c>false</c>. It does not allocate per object; the visitor is the only delegate.
        /// Returns how many objects were visited.
        /// </summary>
        public static int ForEach(MapObjectVisitor visitor)
        {
            if (visitor == null)
                throw new ArgumentNullException(nameof(visitor));

            GameplayRuntime.EnsureGameThread();
            CPool pool = CPools.ObjectPool;
            if (pool == null)
                return 0;

            int visited = 0;
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CObject raw = new CObject(pointer);
                if (!raw.IsValid)
                    continue;

                visited++;
                if (!visitor(From(raw)))
                    break;
            }

            return visited;
        }

        /// <summary>
        /// Live objects within <paramref name="radius"/> of <paramref name="center"/>. It
        /// allocates one array per call.
        /// </summary>
        public static MapObject[] InSphere(CVector center, float radius)
        {
            GameplayRuntime.EnsureGameThread();
            if (radius <= 0f)
                return Array.Empty<MapObject>();

            CPool pool = CPools.ObjectPool;
            if (pool == null)
                return Array.Empty<MapObject>();

            var result = new List<MapObject>();
            float radiusSquared = radius * radius;
            for (int i = 0; i < pool.m_nSize; i++)
            {
                IntPtr pointer = pool.GetAt(i);
                if (pointer == IntPtr.Zero)
                    continue;

                CObject raw = new CObject(pointer);
                if (!raw.IsValid)
                    continue;
                if (World.DistanceSquared(raw.Placement.pos, center) > radiusSquared)
                    continue;

                result.Add(From(raw));
            }

            return result.ToArray();
        }

        /// <summary>Moves the object.</summary>
        public void SetPosition(CVector position)
        {
            Ensure("MapObject.SetPosition");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_OBJECT_COORDINATES, Handle,
                    position.X, position.Y, position.Z);
            else
                Raw.Placement.pos = position;
        }

        /// <summary>Sets the 3D rotation (Euler angles, radians).</summary>
        public void SetRotation(CVector rotation)
        {
            Ensure("MapObject.SetRotation");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_OBJECT_ROTATION, Handle,
                    rotation.X, rotation.Y, rotation.Z);
        }

        /// <summary>Sets the object velocity in world units per frame.</summary>
        public void SetVelocity(CVector velocity)
        {
            Ensure("MapObject.SetVelocity");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_OBJECT_VELOCITY, Handle,
                    velocity.X, velocity.Y, velocity.Z);
        }

        /// <summary>Adds to the current velocity.</summary>
        public void AddVelocity(CVector velocity)
        {
            Ensure("MapObject.AddVelocity");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.ADD_TO_OBJECT_VELOCITY, Handle,
                    velocity.X, velocity.Y, velocity.Z);
        }

        /// <summary>Enables or disables collision.</summary>
        public void SetCollision(bool state)
        {
            Ensure("MapObject.SetCollision");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_OBJECT_COLLISION, Handle, state);
        }

        /// <summary>Makes the object dynamic (affected by physics).</summary>
        public void SetDynamic(bool state)
        {
            Ensure("MapObject.SetDynamic");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_OBJECT_DYNAMIC, Handle, state);
        }

        /// <summary>Freezes the object in place.</summary>
        public void Freeze(bool state = true)
        {
            Ensure("MapObject.Freeze");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.FREEZE_OBJECT_POSITION, Handle, state);
        }

        /// <summary>Draws the object after the rest of the scene.</summary>
        public void SetDrawLast(bool state)
        {
            Ensure("MapObject.SetDrawLast");
            if (Handle >= 0)
                ScriptCall.Call(ScriptCommands.SET_OBJECT_DRAW_LAST, Handle, state);
        }

        /// <summary>Adds a radar blip for this object.</summary>
        public Blip AddBlip(BlipColor color = BlipColor.Red, BlipDisplay display = BlipDisplay.Both)
        {
            return Blip.AddForObject(this, color, display);
        }

        /// <summary>Lets the game delete the object when it is far away.</summary>
        public void MarkAsNoLongerNeeded()
        {
            if (Exists && Handle >= 0)
                ScriptCall.Call(ScriptCommands.MARK_OBJECT_AS_NO_LONGER_NEEDED, Handle);
        }

        /// <summary>Deletes the object.</summary>
        public void Delete()
        {
            if (!Exists)
                return;

            if (Handle >= 0)
            {
                ScriptCall.Call(ScriptCommands.DELETE_OBJECT, Handle);
                return;
            }

            CWorld.Remove(Raw);
        }

        private bool Check(ScriptCommands opcode)
        {
            return Exists && Handle >= 0 && ScriptCall.Condition(opcode, Handle);
        }

        private void Ensure(string action)
        {
            if (!Exists)
                throw GameplayException.Stale("object", action);
        }

        public static implicit operator CObject(MapObject mapObject) => mapObject.Raw;

        public static implicit operator MapObject(CObject raw) => From(raw);

        public bool Equals(MapObject other)
        {
            if (_bound != other._bound || _generation != other._generation)
                return false;
            if (Handle >= 0 && other.Handle >= 0)
                return Handle == other.Handle;

            int a = Raw == null ? 0 : Raw.BaseAddress;
            int b = other.Raw == null ? 0 : other.Raw.BaseAddress;
            return a == b;
        }

        public override bool Equals(object obj) => obj is MapObject other && Equals(other);

        public override int GetHashCode() => Handle >= 0 ? Handle : (Raw == null ? 0 : Raw.BaseAddress);

        public static bool operator ==(MapObject a, MapObject b) => a.Equals(b);

        public static bool operator !=(MapObject a, MapObject b) => !a.Equals(b);

        public override string ToString()
        {
            return Exists ? "MapObject(" + Handle + ")" : "MapObject(invalid)";
        }
    }
}
