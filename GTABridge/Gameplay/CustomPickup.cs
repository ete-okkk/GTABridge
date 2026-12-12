using System;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// A pickup whose position, model, aura, collection radius, effect and respawn are owned
    /// by the mod instead of by the native table alone.
    ///
    /// <code>
    /// using (MissionScope.Begin("loot"))
    /// {
    ///     yield return Streaming.LoadModel(Model.Find("health"));
    ///     CustomPickup health = CustomPickup.SpawnAt(position, new PickupOptions
    ///     {
    ///         Kind = PickupKind.Health,
    ///         Radius = 2.5f,
    ///         AuraColor = new CRGBA(255, 40, 40),
    ///         Respawn = TimeSpan.FromSeconds(30),
    ///     });
    /// }
    /// </code>
    ///
    /// <para>
    /// The native object is created through <c>CPickups::GenerateNewOne</c> (so weapon models
    /// get their extra object and the flags match the game), then detached from the native
    /// pickup table. <see cref="PickupManager"/> draws the aura, reproduces the native model
    /// spin, checks the radius on <c>GameTicking</c>, applies the effect, runs the callbacks and
    /// owns the respawn timer.
    /// No native pickup slot is held while the pickup is alive, and nothing runs on a second
    /// thread.
    /// </para>
    ///
    /// <para>
    /// HUD and audio are not included: the effect and the callbacks are the mod's. The
    /// <see cref="PickupCollected"/> event (on <see cref="CustomPickup"/>) receives every
    /// pickup collected in the process, which is convenient for one global counter.
    /// </para>
    /// </summary>
    public sealed class CustomPickup
    {
        /// <summary>Raised on the game thread after any custom pickup is collected.</summary>
        public static event Action<CustomPickup> PickupCollected;

        internal enum State
        {
            Alive,
            Collected,
            NeedsSpawn,
            Removed,
        }

        private readonly PickupManager _manager;
        private readonly PickupOptions _options;

        private Model _model;
        private CVector _position;
        private float _radius;
        private State _state;
        private bool _hasBeenCollected;

        internal CustomPickup(PickupManager manager, PickupOptions options, Model model)
        {
            _manager = manager;
            _options = options;
            _model = model;
            _position = options.Position;
            _radius = options.Radius;
            _state = State.NeedsSpawn;
        }

        // -----------------------------------------------------------------
        // Creation
        // -----------------------------------------------------------------

        /// <summary>Creates a pickup at <see cref="PickupOptions.Position"/>.</summary>
        public static CustomPickup Create(PickupOptions options)
        {
            return Create(PickupManager.Default, options);
        }

        /// <summary>
        /// Creates a pickup at <paramref name="position"/>, using a copy of
        /// <paramref name="options"/> so the caller can reuse it.
        /// </summary>
        public static CustomPickup SpawnAt(CVector position, PickupOptions options)
        {
            if (options == null)
                throw new ArgumentNullException(nameof(options));

            PickupOptions copy = options.Clone();
            copy.Position = position;
            return Create(copy);
        }

        /// <summary>Test seam: create through an explicit manager (internal).</summary>
        internal static CustomPickup Create(PickupManager manager, PickupOptions options)
        {
            GameplayRuntime.EnsureGameThread();

            if (manager == null)
                throw new ArgumentNullException(nameof(manager));
            if (options == null)
                throw new ArgumentNullException(nameof(options));

            options.Validate();

            CustomPickup pickup = new CustomPickup(manager, options, options.Model);
            manager.Register(pickup);

            try
            {
                manager.Spawn(pickup);
            }
            catch
            {
                manager.Unregister(pickup);
                throw;
            }

            MissionScope.TrackCleanup(pickup.Remove);
            return pickup;
        }

        // -----------------------------------------------------------------
        // Public state
        // -----------------------------------------------------------------

        /// <summary>Options this pickup was created with (treat them as read-only).</summary>
        public PickupOptions Options
        {
            get { return _options; }
        }

        /// <summary>Model finally used for the object (resolved defaults included).</summary>
        public Model Model
        {
            get { return _model; }
        }

        /// <summary>Effect applied on collection.</summary>
        public PickupKind Kind
        {
            get { return _options.Kind; }
        }

        /// <summary>True while the pickup is in the world and can be collected.</summary>
        public bool IsAlive
        {
            get { return _state == State.Alive; }
        }

        /// <summary>True while the pickup waits for its respawn timer.</summary>
        public bool IsCollected
        {
            get { return _state == State.Collected; }
        }

        /// <summary>True when <see cref="Remove"/> or a non-respawning collection removed it.</summary>
        public bool IsRemoved
        {
            get { return _state == State.Removed; }
        }

        /// <summary>True after the player collected it at least once.</summary>
        public bool HasBeenCollected
        {
            get { return _hasBeenCollected; }
        }

        /// <summary>World position of the pickup.</summary>
        public CVector Position
        {
            get { return _position; }
            set
            {
                if (float.IsNaN(value.X) || float.IsNaN(value.Y) || float.IsNaN(value.Z) ||
                    float.IsInfinity(value.X) || float.IsInfinity(value.Y) || float.IsInfinity(value.Z))
                    throw new GameplayException("CustomPickup.Position: the position is not a finite vector.");

                _position = value;
                if (_state == State.Alive && WorldGeneration == GameEvents.GameGeneration)
                    _manager.Move(this, value);
            }
        }

        /// <summary>Collection radius in world units.</summary>
        public float Radius
        {
            get { return _radius; }
            set
            {
                if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f || value > 100f)
                    throw new GameplayException(
                        "CustomPickup.Radius: the radius must be greater than 0 and at most 100.");
                _radius = value;
            }
        }

        /// <summary>Respawn delay, or <c>null</c> when the pickup never comes back.</summary>
        public TimeSpan? Respawn
        {
            get { return _options.Respawn; }
        }

        /// <summary>True when the manager recreates the pickup after a save/new game.</summary>
        public bool Persistent
        {
            get { return _options.Persistent; }
        }

        // -----------------------------------------------------------------
        // Lifecycle
        // -----------------------------------------------------------------

        /// <summary>
        /// Removes the pickup and its blip. Idempotent: calling it twice does nothing the
        /// second time.
        /// </summary>
        public void Remove()
        {
            if (_state == State.Removed)
                return;

            // The world was replaced (InitGame/RestartGame) but the manager has not ticked
            // yet: the native objects belong to a world that no longer exists.
            if (WorldGeneration != GameEvents.GameGeneration)
            {
                _manager.Forget(this);
                Visual = 0;
                _state = State.Removed;
                _manager.CancelRoutine(this);
                return;
            }

            _manager.Despawn(this);
            _state = State.Removed;
            _manager.CancelRoutine(this);
        }

        /// <summary>
        /// Brings the pickup back now. It is idempotent while the pickup is alive; it also
        /// revives one removed with <see cref="Remove"/> or a non-respawning collection.
        /// </summary>
        public void RespawnNow()
        {
            if (_state == State.Alive)
                return;

            if (WorldGeneration != GameEvents.GameGeneration)
            {
                // A new world exists but the manager has not ticked yet. Spawn from the next
                // tick, when the pools are ready, instead of touching the old one here.
                WorldGeneration = GameEvents.GameGeneration;
                _state = State.NeedsSpawn;
                _manager.Register(this);
                return;
            }

            // A pickup purged after a one-shot collection must join the manager again.
            if (!_manager.Contains(this))
                _manager.Register(this);

            _manager.Spawn(this);
        }

        /// <summary>Readable state used by logs.</summary>
        public override string ToString()
        {
            return "CustomPickup(" + _state + ", " + _options.Kind + ", " +
                (_model.IsValid ? _model.Id.ToString() : "no-model") + ")";
        }

        // -----------------------------------------------------------------
        // Manager plumbing
        // -----------------------------------------------------------------

        internal int Visual
        {
            get;
            set;
        }

        internal long RespawnAt
        {
            get;
            set;
        }

        internal State PickupState
        {
            get { return _state; }
            set { _state = value; }
        }

        internal int WorldGeneration
        {
            get;
            set;
        }

        internal void MarkCollected(long respawnAt)
        {
            _hasBeenCollected = true;
            Visual = 0;
            RespawnAt = respawnAt;
            _state = respawnAt > 0 ? State.Collected : State.Removed;
        }

        internal void MarkSpawned(int visual, Model model)
        {
            Visual = visual;
            _model = model;
            RespawnAt = 0;
            _state = State.Alive;
        }

        internal void OnWorldReset()
        {
            // The old world is gone: no native call, no delete. The backend drops its
            // bookkeeping and a persistent pickup is recreated by the next tick.
            _manager.Forget(this);
            Visual = 0;
            RespawnAt = 0;
            _state = _options.Persistent ? State.NeedsSpawn : State.Removed;
        }

        internal static void RaiseCollected(CustomPickup pickup)
        {
            Action<CustomPickup> handler = PickupCollected;
            if (handler == null)
                return;

            try
            {
                handler(pickup);
            }
            catch (Exception ex)
            {
                Diagnostics.Error("CustomPickup.PickupCollected", ex);
            }
        }
    }
}
