using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GTABridge.ViceCity;

namespace GTABridge.Gameplay
{
    /// <summary>
    /// A read-only snapshot of the ped pool, split by origin and by engine type. It is what
    /// <see cref="Population.Stats"/> returns: one scan, no per-ped allocation.
    /// </summary>
    public readonly struct PopulationStats
    {
        /// <summary>Live peds in the pool, including the players.</summary>
        public readonly int Total;

        /// <summary>Peds created by the ambient population (<see cref="Ped.IsAmbient"/>).</summary>
        public readonly int Ambient;

        /// <summary>Peds created by a script or a mission (<see cref="Ped.IsMission"/>).</summary>
        public readonly int Mission;

        /// <summary>Live peds that are neither the player, ambient nor mission (rare).</summary>
        public readonly int Other;

        /// <summary>Player slots (<see cref="Ped.IsPlayer"/>).</summary>
        public readonly int Players;

        /// <summary>Civilian males, whatever their origin.</summary>
        public readonly int CivMale;

        /// <summary>Civilian females, whatever their origin.</summary>
        public readonly int CivFemale;

        /// <summary>Police peds (<see cref="Ped.IsCop"/>).</summary>
        public readonly int Cops;

        /// <summary>Gang members, <c>GANG1</c>..<c>GANG9</c> (<see cref="Ped.IsGang"/>).</summary>
        public readonly int Gangs;

        /// <summary>Emergency and fireman peds (<see cref="Ped.IsEmergency"/>).</summary>
        public readonly int Emergency;

        /// <summary>Special peds (<see cref="Ped.IsSpecial"/>).</summary>
        public readonly int Special;

        /// <summary>Anything else, including criminals and prostitutes.</summary>
        public readonly int OtherType;

        internal PopulationStats(int total, int ambient, int mission, int other, int players,
            int civMale, int civFemale, int cops, int gangs, int emergency, int special,
            int otherType)
        {
            Total = total;
            Ambient = ambient;
            Mission = mission;
            Other = other;
            Players = players;
            CivMale = civMale;
            CivFemale = civFemale;
            Cops = cops;
            Gangs = gangs;
            Emergency = emergency;
            Special = special;
            OtherType = otherType;
        }

        /// <summary>One-line summary for a log or a debug label.</summary>
        public override string ToString()
        {
            return "total=" + Total + " ambient=" + Ambient + " mission=" + Mission +
                " other=" + Other + " players=" + Players +
                " | civM=" + CivMale + " civF=" + CivFemale + " cop=" + Cops +
                " gang=" + Gangs + " emergency=" + Emergency + " special=" + Special +
                " otherType=" + OtherType;
        }
    }

    /// <summary>
    /// Controls the ambient pedestrian population: density, caps, forced type, spawn
    /// suppression and cleanup. Settings are applied to the engine and, when
    /// <see cref="ApplyPersistent"/> is called, re-applied after a new game, a save load and the
    /// end of a mission, because the engine resets density and the forced type on those events.
    ///
    /// <para>
    /// The class does not spawn peds; it changes what the engine generates. For a specific ped use
    /// <see cref="Ped.Create(Model, CVector, float)"/> and for an existing one
    /// <see cref="Ped.SetModel(Model)"/>.
    /// </para>
    /// </summary>
    public static class Population
    {
        /// <summary>Normal pedestrian density (<c>CPopulation.PedDensityMultiplier</c>).</summary>
        public const float DefaultDensity = 1f;

        /// <summary>Engine default for <see cref="MaxPeds"/> (25).</summary>
        public const int DefaultMaxPeds = 25;

        /// <summary>Engine default for <see cref="MaxPedsInterior"/> (40).</summary>
        public const int DefaultMaxPedsInterior = 40;

        /// <summary>Highest density <see cref="Density"/> accepts (the game uses up to 2).</summary>
        public const float MaxDensity = 3f;

        /// <summary>Ped pool size: the highest value the caps accept.</summary>
        public const int PedPoolSize = 140;

        /// <summary><c>CPopulation.AllRandomPedsThisType</c> when no type is forced.</summary>
        private const int NoForcedType = -1;

        /// <summary><c>CPopulation::AddToPopulation</c> (Vice City 1.0 EN).</summary>
        private const int AddToPopulationAddress = 0x53BA80;

        /// <summary><c>CPopulation::AddPed</c> (Vice City 1.0 EN).</summary>
        private const int AddPedAddress = 0x53B600;

        // Ped models used when the spawner hands out model 0 (PLAYER1, the player's skin):
        // a zero in the zone group table would otherwise spawn a clone of the player.
        private static readonly int[] FallbackModels = { 7, 9, 21, 33, 56, 13, 31, 12, 11, 67 };

        private static float _density = DefaultDensity;
        private static int _maxPeds = DefaultMaxPeds;
        private static int _maxPedsInterior = DefaultMaxPedsInterior;
        private static int _forcedType = NoForcedType;

        private static bool _customDensity;
        private static bool _customMaxPeds;
        private static bool _customMaxPedsInterior;
        private static bool _customForcedType;
        private static Model _modelOverride;
        private static bool _customModelOverride;
        private static int _fallbackModel = -1;

        private static bool _spawning = true;
        private static bool _fallbackSuppression;
        private static float _fallbackDensity = DefaultDensity;
        private static int _fallbackMaxPeds = DefaultMaxPeds;
        private static int _fallbackMaxPedsInterior = DefaultMaxPedsInterior;

        private static bool _persistent;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void AddToPopulationFn(float minDist, float maxDist, float minDistOffScreen,
            float maxDistOffScreen);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr AddPedFn(int pedType, uint modelIndex, IntPtr posn, int arg3);

        private static Memory.HookHandle _spawnHook;
        private static AddToPopulationFn _originalAddToPopulation;
        private static bool _spawnHookTried;
        private static bool _insideAmbientSpawn;

        private static Memory.HookHandle _addPedHook;
        private static AddPedFn _originalAddPed;
        private static bool _addPedHookTried;

        /// <summary>
        /// Pedestrian density multiplier (1 = normal). 0 stops new ambient peds but does not
        /// remove the ones already in the world: use <see cref="ClearAmbient()"/> or
        /// <see cref="Spawning"/> for that.
        /// </summary>
        public static float Density
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return CPopulation.PedDensityMultiplier;
            }
            set
            {
                GameplayRuntime.EnsureGameThread();
                _density = ClampDensity(value);
                _customDensity = true;
                if (!(_fallbackSuppression && !_spawning))
                    CPopulation.PedDensityMultiplier = _density;
            }
        }

        /// <summary>
        /// Highest number of ambient peds the engine keeps alive. 0 is the sticky "no peds"
        /// lever: <c>CPopulation::Initialise</c> does not reset it, so it survives a save load.
        /// </summary>
        public static int MaxPeds
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return (int)CPopulation.MaxNumberOfPedsInUse;
            }
            set
            {
                GameplayRuntime.EnsureGameThread();
                _maxPeds = ClampMaxPeds(value);
                _customMaxPeds = true;
                if (!(_fallbackSuppression && !_spawning))
                    CPopulation.MaxNumberOfPedsInUse = (uint)_maxPeds;
            }
        }

        /// <summary>Highest number of ambient peds inside an interior (default 40).</summary>
        public static int MaxPedsInterior
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return (int)CPopulation.MaxNumberOfPedsInUseInterior;
            }
            set
            {
                GameplayRuntime.EnsureGameThread();
                _maxPedsInterior = ClampMaxPeds(value);
                _customMaxPedsInterior = true;
                if (!(_fallbackSuppression && !_spawning))
                    CPopulation.MaxNumberOfPedsInUseInterior = (uint)_maxPedsInterior;
            }
        }

        /// <summary>
        /// Type the ambient population gives to new peds, or <c>null</c> for the normal mix. The
        /// value is applied inside <c>CPopulation::AddPed</c> (only for the peds that
        /// <c>AddToPopulation</c> is spawning, never for a script's <c>CREATE_CHAR</c>), so it
        /// does not touch <c>CPopulation.AllRandomPedsThisType</c> and cannot change the model
        /// nor the placement the engine chose.
        ///
        /// <para>
        /// The ped keeps the model of the zone: the gang, criminal and prostitute types change
        /// the behaviour and how the police reacts, but the ped looks the same. <c>Cop</c>,
        /// <c>Emergency</c> and <c>Fireman</c> are rejected: their constructors take a cop
        /// subtype or switch to model 5/6, which the ambient population did not stream, and the
        /// game crashes (0x4BB5C0 and 0x640D0B). To change the skin use
        /// <see cref="ModelOverride"/>; for cops or medics use the wanted level,
        /// <c>Ped.Create</c> or <c>Ped.SetModel</c> with the model loaded.
        /// </para>
        /// </summary>
        public static PedType? ForcedType
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return _customForcedType ? (PedType?)_forcedType : null;
            }
            set
            {
                GameplayRuntime.EnsureGameThread();
                if (value == PedType.Cop)
                    throw new GameplayException(
                        "Population.ForcedType: Cop cannot be forced by the ambient spawner.\n" +
                        "        CCopPed's constructor takes a cop subtype (0 to 5) instead of " +
                        "the model\n        the population picked, so the ped ends up with model " +
                        "-1 and CWorld::Add\n        crashes (0x4BB5C0). Use " +
                        "World.SetWantedLevel(...) or Ped.Create with a cop model.");

                if (value == PedType.Emergency || value == PedType.Fireman)
                    throw new GameplayException(
                        "Population.ForcedType: Emergency and Fireman cannot be forced by the " +
                        "ambient\n        spawner. Their constructor switches the ped to model 5 " +
                        "(medic) or 6 (fireman),\n        which the population did not stream; " +
                        "CPed::SetModelIndex then builds the\n        clump from a null model " +
                        "and crashes (0x640D0B). Load that model and use\n        Ped.SetModel, " +
                        "or Ped.Create.");

                if (value.HasValue && !IsForceablePedType(value.Value))
                    throw new GameplayException(
                        "Population.ForcedType: '" + value.Value + "' cannot be spawned by the " +
                        "ambient population.\n" +
                        "        Use CivMale, CivFemale, Gang1..Gang9, Criminal or Prostitute, " +
                        "or null for the normal mix.");

                if (value.HasValue && !EnsureAddPedHook())
                    throw new GameplayException(
                        "Population.ForcedType: the AddPed detour is not available (is this " +
                        "Vice City 1.0 EN?).");

                _forcedType = value.HasValue ? (int)value.Value : NoForcedType;
                _customForcedType = value.HasValue;
                if (!value.HasValue)
                {
                    // Clear anything a previous version or a script left in the engine variable.
                    CPopulation.AllRandomPedsThisType = NoForcedType;
                }
            }
        }

        /// <summary>
        /// Model that the ambient population gives to new peds, or <c>null</c> for the one the
        /// zone picked. It is applied inside <c>CPopulation::AddPed</c> only while
        /// <c>AddToPopulation</c> runs, so it does not touch script-created peds. The model must
        /// be a ped model and loaded at spawn time: use <c>Streaming.KeepLoaded</c> (the setter
        /// does it) and <c>Streaming.LoadModel</c> before the first spawn.
        ///
        /// <para>
        /// This is what makes a zombie mode persistent: every new ambient ped is created with
        /// <c>Model.Male01</c> instead of the zone model. It also replaces model 0 (PLAYER1,
        /// the player's skin), which the zone group table can hand out and would spawn a clone
        /// of the player.
        /// </para>
        /// </summary>
        public static Model? ModelOverride
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return _customModelOverride ? _modelOverride : (Model?)null;
            }
            set
            {
                GameplayRuntime.EnsureGameThread();
                if (value.HasValue)
                {
                    if (!value.Value.IsValid || !value.Value.IsPed)
                        throw new GameplayException(
                            "Population.ModelOverride: '" + value.Value + "' is not a ped model.\n" +
                            "        Use a model from peds.ide (Model.IsPed) or a custom ped.");
                    if (!EnsureAddPedHook())
                        throw new GameplayException(
                            "Population.ModelOverride: the AddPed detour is not available (is " +
                            "this Vice City 1.0 EN?).");

                    Streaming.KeepLoaded(value.Value);
                }

                _customModelOverride = value.HasValue;
                _modelOverride = value.HasValue ? value.Value : default(Model);
            }
        }

        /// <summary>
        /// Live peds in the pool, including the players. It scans the 140 slots: cache it or use
        /// <see cref="Stats"/> when you also need the split.
        /// </summary>
        public static int Total
        {
            get { return Ped.Count; }
        }

        /// <summary>Ambient peds currently alive (on foot and inside vehicles).</summary>
        public static int AmbientCount
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                int count = 0;
                Ped.ForEach(delegate(Ped ped)
                {
                    if (ped.IsAmbient)
                        count++;
                    return true;
                });
                return count;
            }
        }

        /// <summary>
        /// True while the engine is allowed to generate ambient peds. Setting it to false
        /// detours <c>CPopulation::AddToPopulation</c> (0x53BA80), so no on-foot ped is generated
        /// and the peds already in the world are left alone; combine it with
        /// <see cref="ClearAmbient()"/> to empty the street. Setting it back to true passes every
        /// call through again. Peds inside vehicles are created by the traffic code and are not
        /// covered by this switch.
        /// </summary>
        public static bool Spawning
        {
            get { return _spawning; }
            set
            {
                GameplayRuntime.EnsureGameThread();
                if (value)
                    ResumeSpawning();
                else
                    SuspendSpawning();
            }
        }

        /// <summary>True when the settings are re-applied after a load or a mission.</summary>
        public static bool Persistent
        {
            get { return _persistent; }
        }

        /// <summary>
        /// Applies the current settings and subscribes to <c>InitGame</c>, <c>RestartGame</c> and
        /// <c>MissionEnd</c> once, so a load or a mission cleanup does not revert the density, the
        /// caps or the forced type. Call it once after the first <see cref="Density"/>,
        /// <see cref="MaxPeds"/> or <see cref="ForcedType"/> assignment. It is idempotent.
        /// </summary>
        public static void ApplyPersistent()
        {
            GameplayRuntime.EnsureGameThread();
            if (!_persistent)
            {
                _persistent = true;
                GameEvents.InitGame += Reapply;
                GameEvents.RestartGame += Reapply;
                GameEvents.MissionEnd += Reapply;
            }

            Apply();
        }

        /// <summary>Writes the configured density and caps to the engine now. The forced type and
        /// the model override are applied per spawn by the <c>AddPed</c> detour, so they need no
        /// reapply.</summary>
        public static void Apply()
        {
            GameplayRuntime.EnsureGameThread();

            if (!_spawning && _fallbackSuppression)
            {
                CPopulation.PedDensityMultiplier = 0f;
                CPopulation.MaxNumberOfPedsInUse = 0u;
                CPopulation.MaxNumberOfPedsInUseInterior = 0u;
            }
            else
            {
                if (_customDensity)
                    CPopulation.PedDensityMultiplier = _density;
                if (_customMaxPeds)
                    CPopulation.MaxNumberOfPedsInUse = (uint)_maxPeds;
                if (_customMaxPedsInterior)
                    CPopulation.MaxNumberOfPedsInUseInterior = (uint)_maxPedsInterior;
            }
        }

        /// <summary>
        /// Returns density, caps, forced type and the model override to the defaults (1, 25, 40,
        /// none), turns spawning back on and forgets the persistence flags. It does not remove
        /// peds: call <see cref="ClearAmbient()"/> for that.
        /// </summary>
        public static void Reset()
        {
            GameplayRuntime.EnsureGameThread();

            _spawning = true;
            _fallbackSuppression = false;
            _density = DefaultDensity;
            _maxPeds = DefaultMaxPeds;
            _maxPedsInterior = DefaultMaxPedsInterior;
            _forcedType = NoForcedType;
            _customDensity = false;
            _customMaxPeds = false;
            _customMaxPedsInterior = false;
            _customForcedType = false;
            _customModelOverride = false;
            _modelOverride = default(Model);

            CPopulation.PedDensityMultiplier = DefaultDensity;
            CPopulation.MaxNumberOfPedsInUse = DefaultMaxPeds;
            CPopulation.MaxNumberOfPedsInUseInterior = DefaultMaxPedsInterior;
            CPopulation.AllRandomPedsThisType = NoForcedType;
        }

        /// <summary>
        /// One scan of the pool, split by origin and type. Use it for a report or a debug panel,
        /// not every frame: it visits every live ped once.
        /// </summary>
        public static PopulationStats Stats()
        {
            GameplayRuntime.EnsureGameThread();

            int total = 0, ambient = 0, mission = 0, other = 0, players = 0;
            int civMale = 0, civFemale = 0, cops = 0, gangs = 0, emergency = 0, special = 0;
            int otherType = 0;

            Ped.ForEach(delegate(Ped ped)
            {
                total++;
                if (ped.IsPlayer)
                {
                    players++;
                    return true;
                }

                if (ped.IsAmbient)
                {
                    ambient++;
                }
                else if (ped.IsMission)
                {
                    mission++;
                }
                else
                {
                    other++;
                }

                if (ped.IsGang)
                    gangs++;
                else if (ped.IsCop)
                    cops++;
                else if (ped.IsEmergency)
                    emergency++;
                else if (ped.IsSpecial)
                    special++;
                else if (ped.Type == PedType.CivMale)
                    civMale++;
                else if (ped.Type == PedType.CivFemale)
                    civFemale++;
                else
                    otherType++;

                return true;
            });

            return new PopulationStats(total, ambient, mission, other, players, civMale,
                civFemale, cops, gangs, emergency, special, otherType);
        }

        /// <summary>
        /// Snapshot of the ambient peds. <paramref name="aliveOnly"/> (default) leaves out the
        /// corpses; they are included when it is false, which is what
        /// <see cref="ClearAmbient()"/> uses to clean them too. It allocates one array per call.
        /// </summary>
        public static Ped[] Ambient(bool aliveOnly = true)
        {
            GameplayRuntime.EnsureGameThread();
            var result = new List<Ped>();
            Ped.ForEach(delegate(Ped ped)
            {
                if (ped.IsAmbient && (!aliveOnly || ped.IsAlive))
                    result.Add(ped);
                return true;
            });
            return result.ToArray();
        }

        /// <summary>
        /// Removes every ambient ped that is on foot, including corpses, with
        /// <c>CPopulation::RemovePed</c> (0x53B160): the engine's own path
        /// (<c>CWorld::Remove</c> + delete). Peds inside a vehicle are left alone, because the
        /// vehicle still points at them; they go away with the car. The player and mission peds
        /// are never touched (<c>Ped.Origin</c> and <c>Ped.IsAmbient</c>).
        /// <c>IsPlayerFriend</c> is not used as a filter: it is
        /// <c>bScriptPedIsPlayerAlly</c> (0x156 bit 4, the same flag as
        /// <c>SET_CHAR_AS_PLAYER_FRIEND</c>) and scripts or other mods may have it set on every
        /// ped, which would make this method a no-op. Returns how many were removed.
        /// </summary>
        public static int ClearAmbient()
        {
            return ClearAmbientCore(false, default(CVector), 0f);
        }

        /// <summary>
        /// <see cref="ClearAmbient()"/> limited to a sphere. Peds beyond <paramref name="radius"/>
        /// are left in place; a radius of 0 or less removes nothing.
        /// </summary>
        public static int ClearAmbient(CVector center, float radius)
        {
            if (radius <= 0f)
                return 0;

            return ClearAmbientCore(true, center, radius * radius);
        }

        private static int ClearAmbientCore(bool limited, CVector center, float radiusSquared)
        {
            GameplayRuntime.EnsureGameThread();

            Ped[] peds = Ambient(false);
            int removed = 0;
            foreach (Ped ped in peds)
            {
                if (!ped.Exists || ped.IsInCar || ped.Raw.IsInVehicle)
                    continue;
                if (limited && World.DistanceSquared(ped.Position, center) > radiusSquared)
                    continue;

                Diagnostics.Breadcrumb(
                    "GTABridge.Gameplay Population.ClearAmbient: RemovePed handle " + ped.Handle);
                CPopulation.RemovePed(ped.Raw);
                removed++;
            }

            return removed;
        }

        private static void SuspendSpawning()
        {
            if (!_spawning)
                return;

            _spawning = false;

            // The detour is the mechanism: AddToPopulation is the only place the engine creates
            // ambient peds on foot (CPopulation::Update and GeneratePedsAtStartOfGame call it).
            if (EnsureSpawnHook())
                return;

            // No hook (wrong build, hook rejected): fall back to the caps, which also stop the
            // engine before it creates anything. The values are restored on resume.
            Diagnostics.Once("Gameplay.Population.NoHook", LogLevel.Warn,
                "Population.Spawning: the AddToPopulation detour is not available; falling back " +
                "to MaxPeds = 0 and density 0.");
            _fallbackSuppression = true;
            _fallbackDensity = CPopulation.PedDensityMultiplier;
            _fallbackMaxPeds = (int)CPopulation.MaxNumberOfPedsInUse;
            _fallbackMaxPedsInterior = (int)CPopulation.MaxNumberOfPedsInUseInterior;
            CPopulation.PedDensityMultiplier = 0f;
            CPopulation.MaxNumberOfPedsInUse = 0u;
            CPopulation.MaxNumberOfPedsInUseInterior = 0u;
        }

        private static void ResumeSpawning()
        {
            if (_spawning)
                return;

            _spawning = true;
            if (!_fallbackSuppression)
                return;

            _fallbackSuppression = false;
            CPopulation.PedDensityMultiplier = _customDensity ? _density : _fallbackDensity;
            CPopulation.MaxNumberOfPedsInUse =
                (uint)(_customMaxPeds ? _maxPeds : _fallbackMaxPeds);
            CPopulation.MaxNumberOfPedsInUseInterior =
                (uint)(_customMaxPedsInterior ? _maxPedsInterior : _fallbackMaxPedsInterior);
        }

        /// <summary>
        /// Installs the <c>AddToPopulation</c> detour once. The detour forwards to the original
        /// unless <see cref="Spawning"/> is false; the hook is kept alive for the process.
        /// </summary>
        private static bool EnsureSpawnHook()
        {
            if (_spawnHook != null)
                return true;
            if (_spawnHookTried)
                return false;

            _spawnHookTried = true;
            try
            {
                if (!Memory.IsReadable(AddToPopulationAddress, 5))
                {
                    Diagnostics.Warn("Population: CPopulation::AddToPopulation at 0x" +
                        AddToPopulationAddress.ToString("X") + " is not readable; this is not " +
                        "Vice City 1.0 EN or the build does not match.");
                    return false;
                }

                _spawnHook = Memory.HookEx((IntPtr)AddToPopulationAddress,
                    new AddToPopulationFn(AddToPopulationDetour),
                    delegate(Memory.HookHandle handle)
                    {
                        _originalAddToPopulation = handle.GetOriginal<AddToPopulationFn>();
                    });

                Diagnostics.Info("Population: AddToPopulation detour installed");
                return _originalAddToPopulation != null;
            }
            catch (Exception ex)
            {
                Diagnostics.Error("Population.EnsureSpawnHook", ex);
                return false;
            }
        }

        private static void AddToPopulationDetour(float minDist, float maxDist,
            float minDistOffScreen, float maxDistOffScreen)
        {
            if (!_spawning)
                return;

            AddToPopulationFn original = _originalAddToPopulation;
            if (original == null)
                return;

            // Everything AddPed creates while this frame runs is an ambient ped (a script's
            // CREATE_CHAR runs on its own, outside this call).
            _insideAmbientSpawn = true;
            try
            {
                original(minDist, maxDist, minDistOffScreen, maxDistOffScreen);
            }
            finally
            {
                _insideAmbientSpawn = false;
            }
        }

        /// <summary>
        /// Installs the <c>AddPed</c> detour once. It only rewrites the arguments when
        /// <see cref="ForcedType"/> or <see cref="ModelOverride"/> are set and the ped is being
        /// created by <c>AddToPopulation</c>.
        /// </summary>
        private static bool EnsureAddPedHook()
        {
            if (_addPedHook != null)
                return true;
            if (_addPedHookTried)
                return false;

            _addPedHookTried = true;
            try
            {
                if (!Memory.IsReadable(AddPedAddress, 5))
                {
                    Diagnostics.Warn("Population: CPopulation::AddPed at 0x" +
                        AddPedAddress.ToString("X") + " is not readable; this is not " +
                        "Vice City 1.0 EN or the build does not match.");
                    return false;
                }

                _addPedHook = Memory.HookEx((IntPtr)AddPedAddress, new AddPedFn(AddPedDetour),
                    delegate(Memory.HookHandle handle)
                    {
                        _originalAddPed = handle.GetOriginal<AddPedFn>();
                    });

                Diagnostics.Info("Population: AddPed detour installed");

                if (_originalAddPed == null)
                    return false;

                // The AddToPopulation detour is what marks "this ped is ambient". Without it the
                // AddPed detour would never rewrite anything.
                if (!EnsureSpawnHook())
                {
                    Diagnostics.Warn("Population: the AddToPopulation detour is not available; " +
                        "ForcedType and ModelOverride cannot be applied.");
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Diagnostics.Error("Population.EnsureAddPedHook", ex);
                return false;
            }
        }

        private static IntPtr AddPedDetour(int pedType, uint modelIndex, IntPtr posn, int arg3)
        {
            AddPedFn original = _originalAddPed;
            if (original == null)
                return IntPtr.Zero;

            if (_insideAmbientSpawn)
            {
                // AddPed builds CCopPed from a cop subtype and the Emergency/Fireman
                // constructors switch to model 5/6; with a zone model both paths crash (the
                // engine's own FORCE_RANDOM_PED_TYPE has the same problem). Keep them as a
                // civilian ped with the model the zone picked.
                PedType type = (PedType)pedType;
                if (type == PedType.Cop || type == PedType.Emergency || type == PedType.Fireman)
                    type = PedType.CivMale;

                if (_customForcedType && IsForceablePedType((PedType)_forcedType))
                    type = (PedType)_forcedType;

                if (_customModelOverride && _modelOverride.IsValid &&
                    Streaming.HasModelLoaded(_modelOverride))
                {
                    modelIndex = (uint)_modelOverride.Id;
                }
                else if (modelIndex == 0u)
                {
                    // The zone group table can hand out 0 (PLAYER1): spawning it would create a
                    // clone of the player. Swap it for a loaded civilian model.
                    int fallback = LoadedFallbackModel();
                    if (fallback >= 0)
                    {
                        modelIndex = (uint)fallback;
                        Diagnostics.Once("Gameplay.Population.ModelZero", LogLevel.Warn,
                            "Population: the spawner handed out model 0 (PLAYER1); using model " +
                            fallback + " instead to avoid a clone of the player.");
                    }
                }

                return original((int)type, modelIndex, posn, arg3);
            }

            return original(pedType, modelIndex, posn, arg3);
        }

        private static int LoadedFallbackModel()
        {
            if (_fallbackModel >= 0)
            {
                try
                {
                    if (Streaming.HasModelLoaded(Model.FromId(_fallbackModel)))
                        return _fallbackModel;
                }
                catch (GameplayException)
                {
                    _fallbackModel = -1;
                }
            }

            for (int i = 0; i < FallbackModels.Length; i++)
            {
                if (!Streaming.HasModelLoaded(Model.FromId(FallbackModels[i])))
                    continue;

                _fallbackModel = FallbackModels[i];
                return _fallbackModel;
            }

            return -1;
        }

        private static void Reapply()
        {
            if (!_persistent)
                return;

            Apply();
        }

        internal static float ClampDensity(float value)
        {
            if (float.IsNaN(value) || value < 0f)
                return 0f;
            if (value > MaxDensity)
                return MaxDensity;
            return value;
        }

        internal static int ClampMaxPeds(int value)
        {
            if (value < 0)
                return 0;
            if (value > PedPoolSize)
                return PedPoolSize;
            return value;
        }

        internal static bool IsForceablePedType(PedType type)
        {
            switch (type)
            {
                case PedType.CivMale:
                case PedType.CivFemale:
                case PedType.Gang1:
                case PedType.Gang2:
                case PedType.Gang3:
                case PedType.Gang4:
                case PedType.Gang5:
                case PedType.Gang6:
                case PedType.Gang7:
                case PedType.Gang8:
                case PedType.Gang9:
                case PedType.Criminal:
                case PedType.Prostitute:
                    return true;
                default:
                    // Cop, Emergency and Fireman are out on purpose: they are the only types
                    // whose CPopulation::AddPed branch (0x53B600) does not keep the model the
                    // population streamed. CCopPed takes a subtype 0..5 instead of the model
                    // (ped ends with model -1, AV in CWorld::Add, 0x4BB5C0), and the
                    // Emergency/Fireman constructor switches to model 5/6, whose clump is not
                    // loaded (AV in CPed::SetModelIndex, 0x640D0B). Special and the unused
                    // types fall into AddPed's default branch and drop the spawn.
                    return false;
            }
        }
    }
}
