using System;
using System.Collections.Generic;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// What <see cref="MissionScope"/> does with the entities it tracks when the scope closes.
    /// Models are always marked (there is no hard unload opcode); this only affects peds,
    /// vehicles and map objects, the three that Sanny can leave to the streaming system.
    /// </summary>
    public enum CleanupMode
    {
        /// <summary>Delete/remove immediately (<c>DELETE_CHAR</c>, <c>DELETE_CAR</c>, ...).</summary>
        Delete,

        /// <summary>
        /// <c>MARK_*_AS_NO_LONGER_NEEDED</c> (01C2–01C4): the entity stays in the world and the
        /// game recycles it when the player walks away. Peds, vehicles and objects only.
        /// </summary>
        MarkAsNoLongerNeeded,
    }

    /// <summary>
    /// Automatic cleanup for everything a mission creates:
    ///
    /// <code>
    /// using (MissionScope.Begin("Taxi"))
    /// {
    ///     yield return Streaming.LoadModel(Model.Taxi);
    ///     Car taxi = Car.Create(Model.Taxi, Player.Local.Position);
    ///     Ped driver = Ped.Create(Model.Male01, taxi.Position);
    ///     Blip blip = Blip.AddForCar(taxi, BlipColor.Yellow);
    ///     ...
    /// }
    /// // taxi, driver, blip and the model are gone: no finally, no bookkeeping.
    /// </code>
    ///
    /// <para>
    /// Entities created through <see cref="Ped.Create"/>, <see cref="Car.Create"/>,
    /// <see cref="MapObject.Create"/>, <see cref="Blip"/>, <see cref="Sphere"/>,
    /// <see cref="Pickup"/> and <see cref="World.CreateFire"/> register themselves while a
    /// scope owned by the current <see cref="Script"/> is active. Models requested by
    /// <see cref="Streaming.LoadModel"/> are released too.
    /// </para>
    ///
    /// <para>
    /// The scope is safe on a game restart or exit: <see cref="GameEvents.RestartGame"/> and
    /// <see cref="GameEvents.ExitGame"/> discard the handles without calling opcodes, because
    /// the old world is already gone. If a script ends while a scope is still open, the runtime
    /// cleans that scope before <see cref="Script.OnScriptStopped"/>.
    /// </para>
    ///
    /// <para>
    /// Scopes are per script. Two scripts can have a mission open at the same time; an entity
    /// created by script B is never captured by script A's scope. A scope opened outside a
    /// script (for example in <c>OnTick</c>) is synchronous and captures the current caller.
    /// </para>
    ///
    /// <para>
    /// <see cref="CleanupMode"/> chooses what happens at cleanup. The default
    /// (<see cref="GTABridge.Gameplay.CleanupMode.Delete"/>) removes everything at once; with
    /// <see cref="GTABridge.Gameplay.CleanupMode.MarkAsNoLongerNeeded"/> the entities are left to
    /// the streaming system, like a Sanny script does with
    /// <c>MARK_CHAR/CAR/OBJECT_AS_NO_LONGER_NEEDED</c>. <see cref="Keep(Ped)"/> and its
    /// siblings override the mode for one entity:
    /// </para>
    ///
    /// <code>
    /// using (MissionScope scope = MissionScope.Begin("Taxi",
    ///     CleanupMode.MarkAsNoLongerNeeded))
    /// {
    ///     Car taxi = Car.Create(Model.Taxi, Player.Local.Position);
    ///     Ped driver = Ped.Create(Model.Male01, taxi.Position);
    ///     scope.Keep(driver);   // the driver walks away; the taxi is recycled when far
    /// }
    /// </code>
    /// </summary>
    public sealed class MissionScope : IDisposable
    {
        private static readonly object Sync = new object();
        private static readonly List<MissionScope> ActiveScopes = new List<MissionScope>();

        private readonly object _owner;
        private readonly string _name;
        private readonly HashSet<int> _kept = new HashSet<int>();

        private readonly List<Ped> _peds = new List<Ped>();
        private readonly List<Car> _cars = new List<Car>();
        private readonly List<MapObject> _objects = new List<MapObject>();
        private readonly List<Blip> _blips = new List<Blip>();
        private readonly List<Sphere> _spheres = new List<Sphere>();
        private readonly List<Pickup> _pickups = new List<Pickup>();
        private readonly List<ScriptFire> _fires = new List<ScriptFire>();
        private readonly List<Marker> _markers = new List<Marker>();
        private readonly List<Model> _models = new List<Model>();
        private readonly List<Action> _custom = new List<Action>();

        private bool _disposed;
        private bool _worldGone;
        private CleanupMode _cleanupMode;

        static MissionScope()
        {
            // One handler for every scope. A scope never subscribes on its own, so forgetting
            // to dispose it cannot leave a plugin event subscription behind.
            GameEvents.RestartGame += OnWorldReset;
            GameEvents.ExitGame += OnWorldReset;
        }

        private MissionScope(string name, object owner, CleanupMode cleanupMode)
        {
            _name = string.IsNullOrEmpty(name) ? "mission" : name;
            _owner = owner;
            _cleanupMode = cleanupMode;
        }

        /// <summary>Opens a scope owned by the script that is running right now.</summary>
        /// <param name="name">Name shown in logs; <c>null</c> means "mission".</param>
        /// <param name="cleanupMode">
        /// What to do with tracked peds/vehicles/objects on cleanup. Defaults to
        /// <see cref="GTABridge.Gameplay.CleanupMode.Delete"/>; models are always marked.
        /// </param>
        public static MissionScope Begin(string name = null,
            CleanupMode cleanupMode = CleanupMode.Delete)
        {
            MissionScope scope = new MissionScope(name, ScriptContext.Current, cleanupMode);
            lock (Sync)
            {
                ActiveScopes.Add(scope);
            }
            return scope;
        }

        /// <summary>Innermost scope of the current script, or <c>null</c> when there is none.</summary>
        public static MissionScope Current
        {
            get
            {
                object owner = ScriptContext.Current;
                lock (Sync)
                {
                    for (int i = ActiveScopes.Count - 1; i >= 0; i--)
                    {
                        if (ReferenceEquals(ActiveScopes[i]._owner, owner))
                            return ActiveScopes[i];
                    }
                }
                return null;
            }
        }

        /// <summary>Name shown in logs and by <see cref="ToString"/>.</summary>
        public string Name
        {
            get { return _name; }
        }

        /// <summary>False after <see cref="Cleanup"/> or a world reset.</summary>
        public bool IsActive
        {
            get { return !_disposed; }
        }

        /// <summary>Entities (peds, cars, objects, blips...) currently tracked.</summary>
        public int EntityCount
        {
            get
            {
                return _peds.Count + _cars.Count + _objects.Count + _blips.Count +
                    _spheres.Count + _pickups.Count + _fires.Count + _markers.Count;
            }
        }

        /// <summary>Models that this scope will release on cleanup.</summary>
        public int ModelCount
        {
            get { return _models.Count; }
        }

        /// <summary>
        /// What cleanup does with peds, vehicles and objects. It can be changed while the scope
        /// is open; <see cref="Keep(Ped)"/> and its siblings take precedence for one entity.
        /// Models always use <c>MARK_MODEL_AS_NO_LONGER_NEEDED</c>, which is the only unload
        /// opcode the game exposes.
        /// </summary>
        public CleanupMode CleanupMode
        {
            get { return _cleanupMode; }
            set { _cleanupMode = value; }
        }

        /// <summary>
        /// At cleanup, leave this ped to the streaming system (<c>MARK_CHAR_AS_NO_LONGER_NEEDED</c>)
        /// instead of deleting it. The ped walks away and disappears when the player leaves,
        /// which is what a Sanny mission does with people that are not part of the objective.
        /// </summary>
        public MissionScope Keep(Ped ped)
        {
            if (ped.Exists)
                _kept.Add(ped.Handle);
            return this;
        }

        /// <summary>At cleanup, mark this vehicle as no longer needed instead of deleting it.</summary>
        public MissionScope Keep(Car car)
        {
            if (car.Exists)
                _kept.Add(car.Handle);
            return this;
        }

        /// <summary>At cleanup, mark this object as no longer needed instead of deleting it.</summary>
        public MissionScope Keep(MapObject mapObject)
        {
            if (mapObject.Exists)
                _kept.Add(mapObject.Handle);
            return this;
        }

        /// <summary>
        /// Registers a custom cleanup. It runs before the tracked entities are deleted, so it
        /// can still inspect them (save a position, award a score, remove a marker...). A
        /// restart/load skips it along with the native cleanup: the old world is gone.
        /// </summary>
        public MissionScope OnCleanup(Action cleanup)
        {
            if (cleanup == null)
                throw new ArgumentNullException(nameof(cleanup));

            if (!_disposed)
                _custom.Add(cleanup);
            return this;
        }

        /// <summary>
        /// Runs the cleanup now. It is idempotent: calling it twice (or letting <c>using</c>
        /// dispose the scope afterwards) does nothing the second time.
        /// </summary>
        public void Cleanup()
        {
            lock (Sync)
            {
                if (_disposed)
                    return;

                _disposed = true;
                ActiveScopes.Remove(this);
            }

            // Custom cleanup runs first, while the game entities still exist. It does not need
            // a game in progress (useful for restoring mod state after a load).
            for (int i = 0; i < _custom.Count; i++)
            {
                try
                {
                    _custom[i]();
                }
                catch (Exception ex)
                {
                    Diagnostics.Error("MissionScope(" + _name + ").OnCleanup", ex);
                }
            }

            // Automatic cleanup is invisible without this line: it is the first thing a modder
            // needs when a mission leaves something behind ("did the scope close at all?").
            int entities = _peds.Count + _cars.Count + _objects.Count + _blips.Count +
                _spheres.Count + _pickups.Count + _fires.Count + _markers.Count;
            if (entities > 0 || _models.Count > 0)
            {
                string reason = _worldGone
                    ? " (the world no longer exists)"
                    : (!GameplayRuntime.IsAttached || !Game.IsPlaying)
                        ? " (no playable game: references only)"
                        : string.Empty;
                Diagnostics.Info("MissionScope('" + _name + "') closed: " + entities +
                    " entities, " + _models.Count + " models" + reason);
            }

            if (_worldGone || !GameplayRuntime.IsAttached || !Game.IsPlaying)
            {
                // The pools were rebuilt, the runtime is not attached to a game (unit tests)
                // or the game is not in play: opcodes would be unsafe.
                ClearReferences();
                return;
            }

            // Blips always go: they are mission UI and a marker left behind would point at an
            // entity the streaming system may recycle at any moment. There is no MARK_BLIP.
            for (int i = 0; i < _blips.Count; i++)
                TryRemoveBlip(_blips[i]);

            // Vehicles before their occupants, then the rest of the entities.
            for (int i = 0; i < _cars.Count; i++)
                TryCleanupCar(_cars[i]);

            for (int i = 0; i < _peds.Count; i++)
                TryCleanupPed(_peds[i]);

            for (int i = 0; i < _objects.Count; i++)
                TryCleanupObject(_objects[i]);

            // Pickups, spheres and fires have no "no longer needed" opcode: a sphere or a fire
            // cannot be left to the streaming system, so they are always removed.

            for (int i = 0; i < _pickups.Count; i++)
                TryRemovePickup(_pickups[i]);

            for (int i = 0; i < _spheres.Count; i++)
                TryRemoveSphere(_spheres[i]);

            for (int i = 0; i < _fires.Count; i++)
                TryRemoveFire(_fires[i]);

            for (int i = 0; i < _markers.Count; i++)
                TryRemoveMarker(_markers[i]);

            // Models last: every entity that used them is already gone.
            for (int i = 0; i < _models.Count; i++)
            {
                try
                {
                    Streaming.ReleaseModel(_models[i]);
                }
                catch (Exception ex)
                {
                    Diagnostics.Error("MissionScope(" + _name + ").ReleaseModel", ex);
                }
            }

            ClearReferences();
        }

        public void Dispose()
        {
            Cleanup();
        }

        public override string ToString()
        {
            return IsActive
                ? "MissionScope('" + _name + "', " + EntityCount + " entities, " +
                    ModelCount + " models)"
                : "MissionScope('" + _name + "', closed)";
        }

        // -----------------------------------------------------------------
        // Automatic registration (called by the Create/Add methods)
        // -----------------------------------------------------------------

        internal static void Track(Ped ped)
        {
            MissionScope scope = ped.Exists ? ScopeForCurrentContext() : null;
            if (scope != null)
                scope._peds.Add(ped);
        }

        internal static void Track(Car car)
        {
            MissionScope scope = car.Exists ? ScopeForCurrentContext() : null;
            if (scope != null)
                scope._cars.Add(car);
        }

        internal static void Track(MapObject mapObject)
        {
            MissionScope scope = mapObject.Exists ? ScopeForCurrentContext() : null;
            if (scope != null)
                scope._objects.Add(mapObject);
        }

        internal static void Track(Blip blip)
        {
            MissionScope scope = blip.Exists ? ScopeForCurrentContext() : null;
            if (scope != null)
                scope._blips.Add(blip);
        }

        internal static void Track(Sphere sphere)
        {
            MissionScope scope = sphere.Exists ? ScopeForCurrentContext() : null;
            if (scope != null)
                scope._spheres.Add(sphere);
        }

        internal static void Track(Pickup pickup)
        {
            MissionScope scope = pickup.Exists ? ScopeForCurrentContext() : null;
            if (scope != null)
                scope._pickups.Add(pickup);
        }

        internal static void Track(ScriptFire fire)
        {
            MissionScope scope = fire.Exists ? ScopeForCurrentContext() : null;
            if (scope != null)
                scope._fires.Add(fire);
        }

        internal static void Track(Marker marker)
        {
            MissionScope scope = marker.Exists ? ScopeForCurrentContext() : null;
            if (scope != null)
                scope._markers.Add(marker);
        }

        internal static void TrackModel(Model model)
        {
            MissionScope scope = ScopeForCurrentContext();
            if (scope == null || !model.IsValid)
                return;

            if (!scope._models.Contains(model))
                scope._models.Add(model);
        }

        /// <summary>Test hook and plumbing for cleanup registered by other layers.</summary>
        internal static void TrackCleanup(Action cleanup)
        {
            MissionScope scope = ScopeForCurrentContext();
            if (scope != null && !scope._disposed)
                scope._custom.Add(cleanup);
        }

        /// <summary>Cleans every scope owned by a script that is stopping or failing.</summary>
        internal static void CleanupForScript(Script script)
        {
            MissionScope[] pending;
            lock (Sync)
            {
                int count = 0;
                for (int i = 0; i < ActiveScopes.Count; i++)
                {
                    if (ReferenceEquals(ActiveScopes[i]._owner, script))
                        count++;
                }

                if (count == 0)
                    return;

                pending = new MissionScope[count];
                int target = 0;
                for (int i = 0; i < ActiveScopes.Count; i++)
                {
                    if (ReferenceEquals(ActiveScopes[i]._owner, script))
                        pending[target++] = ActiveScopes[i];
                }
            }

            for (int i = 0; i < pending.Length; i++)
                pending[i].Cleanup();
        }

        private static MissionScope ScopeForCurrentContext()
        {
            object owner = ScriptContext.Current;
            lock (Sync)
            {
                for (int i = ActiveScopes.Count - 1; i >= 0; i--)
                {
                    if (ReferenceEquals(ActiveScopes[i]._owner, owner))
                        return ActiveScopes[i];
                }
            }
            return null;
        }

        private static void OnWorldReset()
        {
            MissionScope[] scopes;
            lock (Sync)
            {
                if (ActiveScopes.Count == 0)
                    return;

                scopes = ActiveScopes.ToArray();
                ActiveScopes.Clear();
            }

            for (int i = 0; i < scopes.Length; i++)
            {
                scopes[i]._worldGone = true;
                scopes[i]._disposed = true;
                scopes[i].ClearReferences();
            }
        }

        private void ClearReferences()
        {
            _peds.Clear();
            _cars.Clear();
            _objects.Clear();
            _blips.Clear();
            _spheres.Clear();
            _pickups.Clear();
            _fires.Clear();
            _markers.Clear();
            _models.Clear();
            _custom.Clear();
            _kept.Clear();
        }

        // -----------------------------------------------------------------
        // Individual cleanup helpers: one failure must not stop the others.
        // -----------------------------------------------------------------

        private void TryRemoveBlip(Blip blip)
        {
            try
            {
                if (blip.Exists)
                    blip.Remove();
            }
            catch (Exception ex)
            {
                Diagnostics.Error("MissionScope(" + _name + ").RemoveBlip", ex);
            }
        }

        private void TryCleanupCar(Car car)
        {
            try
            {
                if (!car.Exists)
                    return;

                if (MarksInsteadOfDeleting(car.Handle))
                    car.MarkAsNoLongerNeeded();
                else
                    car.Delete();
            }
            catch (Exception ex)
            {
                Diagnostics.Error("MissionScope(" + _name + ").CleanupCar", ex);
            }
        }

        private void TryCleanupPed(Ped ped)
        {
            try
            {
                if (!ped.Exists)
                    return;

                if (MarksInsteadOfDeleting(ped.Handle))
                    ped.MarkAsNoLongerNeeded();
                else
                    ped.Delete();
            }
            catch (Exception ex)
            {
                Diagnostics.Error("MissionScope(" + _name + ").CleanupPed", ex);
            }
        }

        private void TryCleanupObject(MapObject mapObject)
        {
            try
            {
                if (!mapObject.Exists)
                    return;

                if (MarksInsteadOfDeleting(mapObject.Handle))
                    mapObject.MarkAsNoLongerNeeded();
                else
                    mapObject.Delete();
            }
            catch (Exception ex)
            {
                Diagnostics.Error("MissionScope(" + _name + ").CleanupObject", ex);
            }
        }

        private bool MarksInsteadOfDeleting(int handle)
        {
            return _cleanupMode == CleanupMode.MarkAsNoLongerNeeded ||
                _kept.Contains(handle);
        }

        private void TryRemovePickup(Pickup pickup)
        {
            try
            {
                if (pickup.Exists)
                    pickup.Remove();
            }
            catch (Exception ex)
            {
                Diagnostics.Error("MissionScope(" + _name + ").RemovePickup", ex);
            }
        }

        private void TryRemoveSphere(Sphere sphere)
        {
            try
            {
                if (sphere.Exists)
                    sphere.Remove();
            }
            catch (Exception ex)
            {
                Diagnostics.Error("MissionScope(" + _name + ").RemoveSphere", ex);
            }
        }

        private void TryRemoveFire(ScriptFire fire)
        {
            try
            {
                if (fire.Exists)
                    fire.Remove();
            }
            catch (Exception ex)
            {
                Diagnostics.Error("MissionScope(" + _name + ").RemoveFire", ex);
            }
        }

        private void TryRemoveMarker(Marker marker)
        {
            try
            {
                if (marker.Exists)
                    marker.Remove();
            }
            catch (Exception ex)
            {
                Diagnostics.Error("MissionScope(" + _name + ").RemoveMarker", ex);
            }
        }
    }
}
