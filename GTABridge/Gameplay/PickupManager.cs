using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// The native work behind <see cref="CustomPickup"/>. It is an interface only so the
    /// manager can be exercised outside the game with a fake backend; a mod never sees it.
    /// </summary>
    internal interface IPickupBackend
    {
        bool IsReady { get; }
        CVector PlayerPosition { get; }
        Model ResolveModel(CustomPickup pickup);
        int Spawn(CustomPickup pickup, Model model);
        void Despawn(CustomPickup pickup);
        void Forget(CustomPickup pickup);
        void Move(CustomPickup pickup, CVector position);
        void DrawAura(CustomPickup pickup);
        void ApplyEffect(CustomPickup pickup);
        /// <summary>The native requirement check (health/armour below the maximum).</summary>
        bool EffectIsUseful(CustomPickup pickup);
    }

    /// <summary>
    /// One manager for every <see cref="CustomPickup"/> in the process. It is subscribed to
    /// <c>GameTicking</c> once, checks the collection radius, draws the aura, dispatches the
    /// callbacks and owns the respawn timers. There is no timer or thread per pickup.
    /// </summary>
    internal sealed class PickupManager
    {
        private static readonly object Sync = new object();
        private static PickupManager _default;

        private readonly IPickupBackend _backend;
        private readonly List<CustomPickup> _pickups = new List<CustomPickup>();
        private readonly List<CoroutineRunner> _routines = new List<CoroutineRunner>();

        internal PickupManager(IPickupBackend backend)
        {
            if (backend == null)
                throw new ArgumentNullException(nameof(backend));
            _backend = backend;
        }

        /// <summary>
        /// The process-wide manager. The first call subscribes it to <c>GameTicking</c> and
        /// creates the native backend; tests use their own instance.
        /// </summary>
        internal static PickupManager Default
        {
            get
            {
                if (_default != null)
                    return _default;

                lock (Sync)
                {
                    if (_default == null)
                    {
                        PickupManager manager = new PickupManager(new NativePickupBackend());
                        VCPlugin.GameTicking += manager.OnGameTicking;
                        _default = manager;
                    }

                    return _default;
                }
            }
        }

        internal IPickupBackend Backend
        {
            get { return _backend; }
        }

        internal void Register(CustomPickup pickup)
        {
            pickup.WorldGeneration = GameEvents.GameGeneration;
            if (!_pickups.Contains(pickup))
                _pickups.Add(pickup);
        }

        internal bool Contains(CustomPickup pickup)
        {
            return _pickups.Contains(pickup);
        }

        internal void Unregister(CustomPickup pickup)
        {
            _pickups.Remove(pickup);
            _backend.Forget(pickup);
        }

        internal void Spawn(CustomPickup pickup)
        {
            if (!_backend.IsReady)
                throw new GameplayException(
                    "CustomPickup: there is no game in progress (or the layer is not attached).\n" +
                    "        Create pickups from a Script/OnTick after `Game.IsPlaying`.");

            Model model = _backend.ResolveModel(pickup);
            int visual = _backend.Spawn(pickup, model);
            if (visual == 0)
                throw new GameplayException(
                    "CustomPickup: the backend could not create the pickup object.\n" +
                    "        Check that the model is loaded and that the object pool is not full.");

            pickup.MarkSpawned(visual, model);
        }

        internal void Despawn(CustomPickup pickup)
        {
            if (pickup.Visual == 0)
                return;

            if (_backend.IsReady)
                _backend.Despawn(pickup);

            _backend.Forget(pickup);
            pickup.Visual = 0;
        }

        internal void Forget(CustomPickup pickup)
        {
            _backend.Forget(pickup);
        }

        internal void Move(CustomPickup pickup, CVector position)
        {
            if (_backend.IsReady)
                _backend.Move(pickup, position);
        }

        internal void CancelRoutine(CustomPickup pickup)
        {
            // The runner list is small (a handler only runs on collection); a routine is
            // matched by the pickup it belongs to through its name. Cancel is cheap and rare.
            for (int i = _routines.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_routines[i].Owner, pickup))
                {
                    _routines[i].Cancel();
                    _routines.RemoveAt(i);
                }
            }
        }

        private void OnGameTicking()
        {
            if (!GameplayRuntime.IsAttached)
                return;

            Tick(GameplayRuntime.NowMilliseconds);
        }

        /// <summary>Advances every pickup and every collected coroutine once.</summary>
        internal void Tick(int nowMilliseconds)
        {
            int generation = GameEvents.GameGeneration;

            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                CustomPickup pickup = _pickups[i];

                if (pickup.WorldGeneration != generation)
                {
                    pickup.OnWorldReset();
                    pickup.WorldGeneration = generation;

                    if (pickup.PickupState == CustomPickup.State.Removed)
                    {
                        _pickups.RemoveAt(i);
                        continue;
                    }
                }

                switch (pickup.PickupState)
                {
                    case CustomPickup.State.NeedsSpawn:
                        if (pickup.RespawnAt == 0 || (long)nowMilliseconds >= pickup.RespawnAt)
                            TrySpawn(pickup, nowMilliseconds);
                        break;

                    case CustomPickup.State.Collected:
                        if (pickup.Respawn.HasValue && (long)nowMilliseconds >= pickup.RespawnAt)
                            TrySpawn(pickup, nowMilliseconds);
                        break;

                    case CustomPickup.State.Alive:
                        TickAlive(pickup, nowMilliseconds);
                        break;
                }
            }

            for (int i = _routines.Count - 1; i >= 0; i--)
            {
                CoroutineRunner routine = _routines[i];
                routine.Tick(nowMilliseconds);
                if (routine.IsFinished)
                    _routines.RemoveAt(i);
            }

            // Purge at the end, never while iterating: a callback may call Remove() (or a
            // one-shot pickup may be collected) during the loop above.
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                if (_pickups[i].PickupState == CustomPickup.State.Removed)
                    _pickups.RemoveAt(i);
            }
        }

        private void TickAlive(CustomPickup pickup, int nowMilliseconds)
        {
            if (!_backend.IsReady)
                return;

            CVector player = _backend.PlayerPosition;
            CVector position = pickup.Position;
            float dx = player.X - position.X;
            float dy = player.Y - position.Y;
            float dz = player.Z - position.Z;
            float radius = pickup.Radius;

            if (dx * dx + dy * dy + dz * dz <= radius * radius && CanCollect(pickup))
            {
                Collect(pickup, nowMilliseconds, true);
                return;
            }

            _backend.DrawAura(pickup);
        }

        /// <summary>
        /// The options condition when it is set, otherwise the native requirement (health and
        /// armour are only taken below the maximum). A throwing condition is logged and the
        /// pickup stays in the world.
        /// </summary>
        private bool CanCollect(CustomPickup pickup)
        {
            Func<CustomPickup, bool> condition = pickup.Options.CanCollect;
            if (condition == null)
                return _backend.EffectIsUseful(pickup);

            try
            {
                return condition(pickup);
            }
            catch (Exception ex)
            {
                Diagnostics.Error("CustomPickup.CanCollect", ex);
                return false;
            }
        }

        private void Collect(CustomPickup pickup, int nowMilliseconds, bool applyEffect)
        {
            _backend.Despawn(pickup);
            _backend.Forget(pickup);

            long due = 0;
            if (pickup.Respawn.HasValue)
            {
                long milliseconds = (long)pickup.Respawn.Value.TotalMilliseconds;
                due = (long)nowMilliseconds + (milliseconds > 0 ? milliseconds : 1);
            }

            pickup.MarkCollected(due);

            if (applyEffect)
            {
                try
                {
                    _backend.ApplyEffect(pickup);
                }
                catch (Exception ex)
                {
                    Diagnostics.Error("CustomPickup.ApplyEffect", ex);
                }
            }

            PickupOptions options = pickup.Options;

            if (options.OnCollected != null)
            {
                try
                {
                    options.OnCollected(pickup);
                }
                catch (Exception ex)
                {
                    Diagnostics.Error("CustomPickup.OnCollected", ex);
                }
            }

            if (options.OnCollectedRoutine != null)
            {
                try
                {
                    System.Collections.IEnumerator routine = options.OnCollectedRoutine(pickup);
                    if (routine != null)
                        _routines.Add(new CoroutineRunner(routine,
                            "CustomPickup.OnCollectedRoutine(" + pickup.Kind + ")") { Owner = pickup });
                }
                catch (Exception ex)
                {
                    Diagnostics.Error("CustomPickup.OnCollectedRoutine", ex);
                }
            }

            CustomPickup.RaiseCollected(pickup);
        }

        private void TrySpawn(CustomPickup pickup, int nowMilliseconds)
        {
            if (!_backend.IsReady)
                return;

            try
            {
                Spawn(pickup);
            }
            catch (Exception ex)
            {
                Diagnostics.Error("CustomPickup respawn", ex);
                pickup.RespawnAt = (long)nowMilliseconds + 1000;
                if (pickup.PickupState != CustomPickup.State.Collected)
                    pickup.PickupState = CustomPickup.State.NeedsSpawn;
            }
        }
    }

    /// <summary>Native implementation: <c>CPickups::GenerateNewOne</c> plus a managed aura.</summary>
    internal sealed class NativePickupBackend : IPickupBackend
    {
        private sealed class Visual
        {
            public CObject Object;
            public CObject ExtraObject;
            public float ObjectScale = 1f;
            public float ExtraScale = 1f;
            public float ObjectLength;
            public float ExtraLength;
            public Blip Blip;
            public bool HasBlip;
        }

        [UnmanagedFunctionPointer(CallingConvention.ThisCall)]
        private delegate void _UpdateRwFrameFn(IntPtr self);

        // CEntity::UpdateRwFrame (0x489360). The generated partial method takes a CEntity
        // reference and the marshaler passes the managed object, not its BaseAddress: call the
        // native function with the real pointer instead.
        private static readonly _UpdateRwFrameFn UpdateRwFrame =
            Memory.CallFunction<_UpdateRwFrameFn>(0x489360);

        private readonly Dictionary<int, Visual> _visuals = new Dictionary<int, Visual>();
        private int _nextKey = 1;

        public bool IsReady
        {
            get { return GameplayRuntime.IsAttached && Game.IsPlaying; }
        }

        public CVector PlayerPosition
        {
            get
            {
                CPlayerPed player = Game.Player;
                return player == null ? default(CVector) : player.Placement.pos;
            }
        }

        public Model ResolveModel(CustomPickup pickup)
        {
            Model model = pickup.Options.Model;
            if (model.IsValid)
                return model;

            switch (pickup.Kind.Effect)
            {
                case PickupEffect.Health:
                    return Model.Find("health");
                case PickupEffect.Armour:
                    return Model.Find("bodyarmour");
                case PickupEffect.Money:
                    return Model.Find("Money");
                case PickupEffect.Collectable:
                    return Model.Find("package1");
                default:
                    throw new GameplayException(
                        "CustomPickup: PickupOptions.Model is required for " + pickup.Kind +
                        ".\n        Set Model = Model.Find(\"...\") and load it before creating the pickup.");
            }
        }

        public int Spawn(CustomPickup pickup, Model model)
        {
            if (!model.IsValid)
                throw GameplayException.BadModel(model.ToString());
            if (!CStreaming.HasModelLoaded(model.Id))
                throw GameplayException.ModelNotLoaded("CustomPickup", model);

            PickupOptions options = pickup.Options;
            int quantity = Quantity(options.Kind);

            Diagnostics.Breadcrumb("CustomPickup: GenerateNewOne(" + model + ")");
            int native = CPickups.GenerateNewOne(pickup.Position, model.Id, (byte)options.Type,
                (uint)quantity, 0, false, options.TextKey);
            if (native < 0)
                throw new GameplayException(
                    "CustomPickup: CPickups::GenerateNewOne returned -1: the 336-slot pickup " +
                    "table is full.\n        Remove a pickup or use a shorter respawn before " +
                    "creating another one.");

            int index = CPickups.GetActualPickupIndex(native);
            if (index < 0)
                throw new GameplayException(
                    "CustomPickup: the pickup was created but its native slot is not valid.");

            CPickup slot = CPickups.GetPickUp(index);
            IntPtr objectPointer;
            IntPtr extraPointer;
            slot.DetachObjects(out objectPointer, out extraPointer);
            // The manager owns the objects now; freeing the slot keeps the native update,
            // save and cleanup from touching them behind our back.
            slot.PickupType = 0;

            if (objectPointer == IntPtr.Zero)
                throw new GameplayException(
                    "CustomPickup: the native generator did not create the pickup object.");

            CObject objectWrapper = new CObject(objectPointer);
            // The native aura is indexed by model and would ignore options.AuraColor; the
            // manager draws its own corona every tick instead.
            objectWrapper.PreRenderEffects = false;

            float objectScale;
            float objectLength;
            ModelMetrics(objectWrapper, out objectScale, out objectLength);

            Visual visual = new Visual
            {
                Object = objectWrapper,
                ObjectScale = objectScale,
                ObjectLength = objectLength,
                ExtraObject = extraPointer == IntPtr.Zero ? null : new CObject(extraPointer),
            };

            if (visual.ExtraObject != null)
            {
                // The extra weapon object would otherwise keep the native rotation/aura and
                // fight the manager's own animation.
                visual.ExtraObject.PreRenderEffects = false;

                float extraScale;
                float extraLength;
                ModelMetrics(visual.ExtraObject, out extraScale, out extraLength);
                visual.ExtraScale = extraScale;
                visual.ExtraLength = extraLength;
            }

            if (options.Blip.HasValue)
            {
                MapObject mapObject = MapObject.From(objectWrapper);
                if (mapObject.Exists)
                {
                    visual.Blip = Blip.AddForObject(mapObject, options.Blip.Value);
                    visual.HasBlip = visual.Blip.Exists;
                }
            }

            int key = _nextKey++;
            _visuals[key] = visual;
            return key;
        }

        public void Despawn(CustomPickup pickup)
        {
            Visual visual;
            if (pickup.Visual == 0 || !_visuals.TryGetValue(pickup.Visual, out visual))
                return;

            if (visual.HasBlip)
            {
                try
                {
                    visual.Blip.Remove();
                }
                catch (Exception ex)
                {
                    Diagnostics.Error("CustomPickup.RemoveBlip", ex);
                }
            }

            DeleteObject(visual.Object);
            DeleteObject(visual.ExtraObject);
            _visuals.Remove(pickup.Visual);
        }

        public void Forget(CustomPickup pickup)
        {
            if (pickup.Visual != 0)
                _visuals.Remove(pickup.Visual);
        }

        public void Move(CustomPickup pickup, CVector position)
        {
            Visual visual;
            if (pickup.Visual == 0 || !_visuals.TryGetValue(pickup.Visual, out visual))
                return;

            MoveObject(visual.Object, position);
            MoveObject(visual.ExtraObject, position);
        }

        public void DrawAura(CustomPickup pickup)
        {
            Visual visual;
            if (pickup.Visual == 0 || !_visuals.TryGetValue(pickup.Visual, out visual))
                return;

            // DoPickUpEffects normally spins and scales the model every frame, and draws the
            // flickering rings and stars. The entity flag is cleared so the native aura does
            // not override AuraColor, so the manager reproduces both here.
            RotateObject(visual.Object, visual.ObjectScale);
            RotateObject(visual.ExtraObject, visual.ExtraScale);

            CRGBA color = pickup.Options.AuraColor ?? DefaultColor(pickup.Kind.Effect);
            CVector position = pickup.Position;
            float auraSize = pickup.Options.AuraSize;
            int coronaBase = visual.Object.BaseAddress;

            // Two rings that alternate every 512 ms, like DoPickUpEffects: the small and
            // bright one and the large and dim one. This is the native pickup "breathing".
            int phase = (CTimer.TimeInMilliseconds >> 9) & 7;
            if (phase >= 3)
                Ring(coronaBase, position, auraSize, color, 0.45f);
            if (((phase - 1) & 7) >= 3)
                Ring(coronaBase + 1, position, auraSize * 0.79f, color, 0.55f);

            // The four stars that climb the model axis, also from DoPickUpEffects.
            if (visual.ObjectLength > 0.01f)
            {
                float step = visual.ObjectLength * visual.ObjectScale / 3f;
                for (int i = 0; i < 4; i++)
                {
                    CVector star = position;
                    star.Z += step * i;
                    Star(coronaBase + 8 + i, star, color);
                }
            }
        }

        private static void Ring(int id, CVector position, float radius, CRGBA color, float factor)
        {
            CVector pos = position;
            CCoronas.RegisterCorona((uint)id,
                Channel(color.r, factor), Channel(color.g, factor), Channel(color.b, factor),
                255, ref pos, radius, 65f, (byte)CoronaType.Ring, (byte)FlareType.None,
                0, 0, 0, 0f, false, -0.4f);
        }

        private static void Star(int id, CVector position, CRGBA color)
        {
            CVector pos = position;
            CCoronas.RegisterCorona((uint)id,
                Channel(color.r, 0.15f), Channel(color.g, 0.15f), Channel(color.b, 0.15f),
                255, ref pos, 1f, 65f, (byte)CoronaType.Star, (byte)FlareType.None,
                0, 0, 0, 0f, false, -0.5f);
        }

        private static byte Channel(byte value, float factor)
        {
            int scaled = (int)(value * factor);
            if (scaled < 1)
                return 1;
            return scaled > 255 ? (byte)255 : (byte)scaled;
        }

        /// <summary>
        /// Same Z spin and scale the native pickup effects use (one turn every 2048 ms). The
        /// game timer drives it so the motion pauses with the game and matches the native
        /// pickups.
        /// </summary>
        private static void RotateObject(CObject objectWrapper, float scale)
        {
            if (objectWrapper == null || !objectWrapper.IsValid)
                return;

            float angle = (CTimer.TimeInMilliseconds & 0x7FF) *
                (float)(System.Math.PI * 2.0 / 2048.0);
            float c = (float)System.Math.Cos(angle) * scale;
            float s = (float)System.Math.Sin(angle) * scale;

            CMatrix matrix = objectWrapper.Placement;
            matrix.right = new CVector(c, s, 0f);
            matrix.at = new CVector(-s, c, 0f);
            matrix.up = new CVector(0f, 0f, scale);
            // Writing the CMatrix is not enough: the renderer draws the frame's RwMatrix and
            // the game copies the placement into it in CEntity::PreRender (CMatrix::UpdateRW).
            matrix.UpdateRW();
            UpdateRwFrame((IntPtr)objectWrapper.BaseAddress);
        }

        /// <summary>
        /// The scale and the main dimension <c>DoPickUpEffects</c> derives from the collision
        /// box, so small models (a heart, a dollar) still look like a pickup.
        /// </summary>
        private static void ModelMetrics(CObject objectWrapper, out float scale, out float length)
        {
            scale = 1f;
            length = 0f;

            short modelIndex = Memory.ReadInt16(objectWrapper.BaseAddress + 0x5C);
            CBaseModelInfo info = CModelInfo.GetModelInfo(modelIndex);
            if (info == null)
                return;

            IntPtr colPointer = info.GetColModel();
            if (colPointer == IntPtr.Zero)
                return;

            CBox box = new CColModel(colPointer).BoundBox;
            float lengthX = box.m_vecMax.X - box.m_vecMin.X;
            float lengthY = box.m_vecMax.Y - box.m_vecMin.Y;
            float lengthZ = box.m_vecMax.Z - box.m_vecMin.Z;
            length = System.Math.Max(lengthX, System.Math.Max(lengthY, lengthZ));

            if (modelIndex == 290 || modelIndex == 294) // minigun / minigun2
            {
                scale = 1.2f;
                return;
            }

            if (length <= 0.0001f)
                return;

            scale = (System.Math.Max(1f, 1.2f / length) - 1f) * 0.6f + 1f;
        }

        public bool EffectIsUseful(CustomPickup pickup)
        {
            switch (pickup.Kind.Effect)
            {
                case PickupEffect.Health:
                {
                    CPlayerInfo info = Game.PlayerInfo;
                    return info == null || Player.Local.Health < info.MaxHealth;
                }

                case PickupEffect.Armour:
                {
                    CPlayerInfo info = Game.PlayerInfo;
                    return info == null || Player.Local.Armour < info.MaxArmour;
                }

                default:
                    return true;
            }
        }

        public void ApplyEffect(CustomPickup pickup)
        {
            PickupKind kind = pickup.Kind;
            switch (kind.Effect)
            {
                case PickupEffect.Health:
                {
                    CPlayerInfo info = Game.PlayerInfo;
                    if (info != null)
                    {
                        Player player = Player.Local;
                        player.Health = info.MaxHealth;
                    }
                    break;
                }

                case PickupEffect.Armour:
                {
                    CPlayerInfo info = Game.PlayerInfo;
                    if (info != null)
                    {
                        Player player = Player.Local;
                        player.Armour = info.MaxArmour;
                    }
                    break;
                }

                case PickupEffect.Weapon:
                {
                    Player player = Player.Local;
                    player.GiveWeapon(kind.WeaponType, kind.Amount);
                    break;
                }

                case PickupEffect.Money:
                case PickupEffect.Collectable:
                    if (kind.Amount > 0)
                    {
                        Player player = Player.Local;
                        player.Money += kind.Amount;
                    }
                    break;
            }
        }

        private static int Quantity(PickupKind kind)
        {
            switch (kind.Effect)
            {
                case PickupEffect.Weapon:
                case PickupEffect.Money:
                case PickupEffect.Collectable:
                    return kind.Amount;
                default:
                    return 0;
            }
        }

        private static void DeleteObject(CObject objectWrapper)
        {
            if (objectWrapper == null || !objectWrapper.IsValid)
                return;

            try
            {
                MapObject mapObject = MapObject.From(objectWrapper);
                if (mapObject.Exists)
                {
                    mapObject.Delete();
                    return;
                }

                // No SCM handle could be resolved: remove it from the world. The pool slot
                // is reclaimed with the world.
                CWorld.Remove(objectWrapper);
            }
            catch (Exception ex)
            {
                Diagnostics.Error("CustomPickup.DeleteObject", ex);
            }
        }

        private static void MoveObject(CObject objectWrapper, CVector position)
        {
            if (objectWrapper == null || !objectWrapper.IsValid)
                return;

            MapObject mapObject = MapObject.From(objectWrapper);
            if (mapObject.Exists)
            {
                mapObject.SetPosition(position);
                return;
            }

            objectWrapper.Placement.pos = position;
        }

        private static CRGBA DefaultColor(PickupEffect effect)
        {
            switch (effect)
            {
                case PickupEffect.Health:
                    return new CRGBA(230, 40, 40);
                case PickupEffect.Armour:
                    return new CRGBA(80, 140, 255);
                case PickupEffect.Money:
                    return new CRGBA(60, 220, 90);
                case PickupEffect.Weapon:
                    return new CRGBA(255, 210, 80);
                case PickupEffect.Collectable:
                    return new CRGBA(255, 255, 255);
                default:
                    return new CRGBA(80, 220, 220);
            }
        }
    }
}
