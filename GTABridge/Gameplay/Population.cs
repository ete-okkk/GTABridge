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
    /// Arguments of an ambient spawn that <see cref="Population.PedSpawning"/> may rewrite before
    /// <c>CPopulation::AddPed</c> creates the ped. The instance is only valid during the event;
    /// copy what you need.
    ///
    /// <para>
    /// <see cref="Type"/> accepts the same types as <see cref="Population.ForcedType"/> (the
    /// engine cannot build a cop or a medic from the model the population picked) and
    /// <see cref="Model"/> must be a loaded ped model: an invalid or unstreamed value is ignored
    /// with a warning instead of crashing the game.
    /// </para>
    /// </summary>
    public sealed class PedSpawn
    {
        internal PedSpawn(PedType type, Model model, CVector position)
        {
            Type = type;
            Model = model;
            Position = position;
        }

        /// <summary>Type the engine is about to use. Set it to another forceable type.</summary>
        public PedType Type;

        /// <summary>Skin the engine is about to use. Must be a loaded ped model.</summary>
        public Model Model;

        /// <summary>Where the ped will appear (<c>AddPed</c> takes it by pointer).</summary>
        public readonly CVector Position;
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

        /// <summary><c>CPopulation::RemovePed</c> (Vice City 1.0 EN).</summary>
        private const int RemovePedAddress = 0x53B160;

        // Ped models used when the spawner hands out model 0 (PLAYER1, the player's skin):
        // a zero in the zone group table would otherwise spawn a clone of the player.
        private static readonly int[] FallbackModels = { 7, 9, 21, 33, 56, 13, 31, 12, 11, 67 };

        // Models declared for each type in data/default.ide ("modelId, ModelName, TxdName,
        // Default pedtype"): they are what makes a forced type visible. The names never include
        // Gang8/Gang9 because this build does not declare a model for them.
        private static readonly string[] Gang1Models = { "CBa", "CBb" };
        private static readonly string[] Gang2Models = { "HNa", "HNb" };
        private static readonly string[] Gang3Models = { "SGa", "SGb" };
        private static readonly string[] Gang4Models = { "CLa", "CLb" };
        private static readonly string[] Gang5Models = { "GDa", "GDb" };
        private static readonly string[] Gang6Models = { "BKa", "BKb" };
        private static readonly string[] Gang7Models = { "PGa", "PGb" };
        private static readonly string[] CriminalModels = { "BMYCR", "WMYCR", "WMYPI" };
        private static readonly string[] ProstituteModels = { "HFYPR", "BFYPR", "WFYPR" };
        private static readonly Model[] NoModels = new Model[0];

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
        private static Model[] _forcedTypeModels;
        private static Model[] _keptTypeModels;
        private static int _forcedTypeModelCursor;
        private static int _fallbackModel = -1;

        private static bool _spawning = true;
        private static int _suppressedCalls;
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

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void RemovePedFn(IntPtr ped);

        private static Memory.HookHandle _spawnHook;
        private static AddToPopulationFn _originalAddToPopulation;
        private static bool _spawnHookTried;
        private static bool _insideAmbientSpawn;

        private static Memory.HookHandle _addPedHook;
        private static AddPedFn _originalAddPed;
        private static bool _addPedHookTried;

        private static Memory.HookHandle _removePedHook;
        private static RemovePedFn _originalRemovePed;
        private static bool _removePedHookTried;

        private static Action<PedSpawn> _pedSpawning;
        private static Action<Ped> _pedSpawned;
        private static Action<Ped> _pedRemoved;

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
        /// does not touch <c>CPopulation.AllRandomPedsThisType</c> and cannot change the
        /// placement the engine chose.
        ///
        /// <para>
        /// The type also brings its skin: every new ped uses one of the models that
        /// <c>data/default.ide</c> declares for it (the Cuban, Haitian, street, Diaz, security,
        /// biker and golfer gangs, or the criminal and prostitute models), so the street really
        /// fills with that type instead of looking like ordinary pedestrians. The models are kept
        /// in memory by the setter; if one is still streaming the ped keeps the zone model for
        /// that spawn. <c>Gang8</c> and <c>Gang9</c> have no model in <c>default.ide</c>, and the
        /// civilians keep the zone variety: for those only the type changes. The skin can be
        /// replaced at any time with <see cref="ModelOverride"/>, which wins.
        /// </para>
        ///
        /// <para>
        /// <c>Cop</c>, <c>Emergency</c> and <c>Fireman</c> are rejected: their constructors take
        /// a cop subtype or switch to model 5/6, which the ambient population did not stream, and
        /// the game crashes (0x4BB5C0 and 0x640D0B). For cops or medics use the wanted level,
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

                ApplyForcedType(value);
            }
        }

        /// <summary>
        /// Models the forced type spawns with, taken from <c>data/default.ide</c>. Empty when the
        /// type keeps the zone model (the civilians, <c>Gang8</c> and <c>Gang9</c>). Read it for a
        /// debug label; it is the list the <c>AddPed</c> detour cycles through.
        /// </summary>
        public static IReadOnlyList<Model> ForcedTypeModels
        {
            get
            {
                GameplayRuntime.EnsureGameThread();
                return _forcedTypeModels ?? (IReadOnlyList<Model>)NoModels;
            }
        }

        /// <summary>
        /// Raised inside <c>CPopulation::AddPed</c> (0x53B600) just before the engine creates the
        /// ped, after <see cref="ForcedType"/> and <see cref="ModelOverride"/> have been applied
        /// (both only act during <c>AddToPopulation</c>). The handler runs on the game thread and
        /// may replace <see cref="PedSpawn.Type"/> and <see cref="PedSpawn.Model"/>; the values are
        /// validated before use, so a cop type or an unstreamed model keeps what the engine was
        /// going to use and logs why.
        ///
        /// <para>
        /// There is no cancellation here: the population code dereferences the
        /// <c>AddPed</c> result, so a null would crash. Use <see cref="Spawning"/> = <c>false</c>
        /// to stop the ambient spawns.
        /// </para>
        /// </summary>
        public static event Action<PedSpawn> PedSpawning
        {
            add
            {
                if (value == null)
                    return;
                GameplayRuntime.EnsureGameThread();
                if (!EnsureAddPedHook())
                    throw new GameplayException(
                        "Population.PedSpawning: the AddPed detour is not available (is this " +
                        "Vice City 1.0 EN?).");
                _pedSpawning += value;
            }
            remove { _pedSpawning -= value; }
        }

        /// <summary>
        /// Raised on the game thread for every ped that <c>CPopulation::AddPed</c> has just
        /// created, with the real handle, type and model. The origin may still be the engine's
        /// default because <c>AddToPopulation</c> marks it after <c>AddPed</c> returns, so check
        /// <see cref="Ped.IsAmbient"/> on a later tick. Script peds (<c>CREATE_CHAR</c>) do not go
        /// through this path. Handlers must be quick and must not throw: exceptions are logged and
        /// swallowed, but they run inside the <c>AddToPopulation</c> call stack, so prefer
        /// queueing the work for the next tick.
        /// </summary>
        public static event Action<Ped> PedSpawned
        {
            add
            {
                if (value == null)
                    return;
                GameplayRuntime.EnsureGameThread();
                if (!EnsureAddPedHook())
                    throw new GameplayException(
                        "Population.PedSpawned: the AddPed detour is not available (is this " +
                        "Vice City 1.0 EN?).");
                _pedSpawned += value;
            }
            remove { _pedSpawned -= value; }
        }

        /// <summary>
        /// Raised on the game thread inside <c>CPopulation::RemovePed</c> (0x53B160) before the
        /// engine removes a ped: the <see cref="Ped"/> is still alive and can be read. It fires
        /// for the peds removed by <see cref="ClearAmbient()"/> and for the ones the engine
        /// streams out. Do not keep the handle: it is about to become stale.
        /// </summary>
        public static event Action<Ped> PedRemoved
        {
            add
            {
                if (value == null)
                    return;
                GameplayRuntime.EnsureGameThread();
                if (!EnsureRemovePedHook())
                    throw new GameplayException(
                        "Population.PedRemoved: the RemovePed detour is not available (is this " +
                        "Vice City 1.0 EN?).");
                _pedRemoved += value;
            }
            remove { _pedRemoved -= value; }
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
        /// of the player. When a <see cref="ForcedType"/> with its own skin is set this value
        /// wins: the type is still applied, but every ped uses this model.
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
            // Before clearing the override: a model both settings use must not lose its
            // KeepLoaded flag.
            ReleaseForcedTypeModels();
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
            _suppressedCalls = 0;
            Diagnostics.Info("Population: spawns suspended (Spawning = false)");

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
            Diagnostics.Info("Population: spawns resumed");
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
            {
                // Evidence for the empty-city run: AddToPopulation is called every frame, so a
                // periodic line proves the detour keeps skipping it (and no ped is created).
                _suppressedCalls++;
                if (_suppressedCalls % 3000 == 0)
                    Diagnostics.Info("Population: AddToPopulation suppressed " +
                        _suppressedCalls + " times");
                return;
            }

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

        private static bool EnsureRemovePedHook()
        {
            if (_removePedHook != null)
                return true;
            if (_removePedHookTried)
                return false;

            _removePedHookTried = true;
            try
            {
                if (!Memory.IsReadable(RemovePedAddress, 5))
                {
                    Diagnostics.Warn("Population: CPopulation::RemovePed at 0x" +
                        RemovePedAddress.ToString("X") + " is not readable; this is not " +
                        "Vice City 1.0 EN or the build does not match.");
                    return false;
                }

                _removePedHook = Memory.HookEx((IntPtr)RemovePedAddress,
                    new RemovePedFn(RemovePedDetour),
                    delegate(Memory.HookHandle handle)
                    {
                        _originalRemovePed = handle.GetOriginal<RemovePedFn>();
                    });

                Diagnostics.Info("Population: RemovePed detour installed");
                return _originalRemovePed != null;
            }
            catch (Exception ex)
            {
                Diagnostics.Error("Population.EnsureRemovePedHook", ex);
                return false;
            }
        }

        private static void RemovePedDetour(IntPtr ped)
        {
            RemovePedFn original = _originalRemovePed;
            if (original == null)
                return;

            Action<Ped> removed = _pedRemoved;
            if (removed != null && ped != IntPtr.Zero)
            {
                try
                {
                    // Before the original: the CPed still exists, so the handler can read it.
                    removed(Ped.From(new CPed(ped)));
                }
                catch (Exception ex)
                {
                    Diagnostics.Error("Population.PedRemoved", ex);
                }
            }

            original(ped);
        }

        private static IntPtr AddPedDetour(int pedType, uint modelIndex, IntPtr posn, int arg3)
        {
            AddPedFn original = _originalAddPed;
            if (original == null)
                return IntPtr.Zero;

            PedType type = (PedType)pedType;

            if (_insideAmbientSpawn)
            {
                bool specialCtor = type == PedType.Cop || type == PedType.Emergency ||
                    type == PedType.Fireman;
                bool hasForced = _customForcedType && IsForceablePedType((PedType)_forcedType);
                bool hasModelOverride = _customModelOverride && _modelOverride.IsValid &&
                    Streaming.HasModelLoaded(_modelOverride);

                if (specialCtor && !hasForced && !hasModelOverride)
                {
                    // CPopulation::AddPed passes a cop subtype (0..5) instead of a ped model
                    // index for Cop, and the Emergency/Fireman constructors pick model 5/6
                    // themselves. Those are the engine's normal police/medic/fireman spawns,
                    // so keep them untouched. Only an engine-forced special type (a zone model
                    // in the second argument, e.g. FORCE_RANDOM_PED_TYPE) is invalid and would
                    // crash the constructor; turn that one into a civilian ped.
                    bool validSpecial;
                    if (type == PedType.Cop)
                    {
                        validSpecial = modelIndex <= 5u;
                    }
                    else
                    {
                        int requiredModel = type == PedType.Emergency ? 5 : 6;
                        validSpecial = Streaming.HasModelLoaded(Model.FromId(requiredModel));
                    }

                    if (!validSpecial)
                    {
                        type = PedType.CivMale;
                        if (modelIndex == 0u)
                            ReplaceZeroModel(ref modelIndex);
                    }
                }
                else
                {
                    if (hasForced)
                    {
                        type = (PedType)_forcedType;
                    }
                    else if (specialCtor)
                    {
                        // ModelOverride cannot be applied to CCopPed/CEmergencyPed (they choose
                        // their own skin): use the normal CPed constructor for that spawn.
                        type = PedType.CivMale;
                    }

                    if (hasModelOverride)
                    {
                        modelIndex = (uint)_modelOverride.Id;
                    }
                    else
                    {
                        int typeModel = NextLoadedTypeModel();
                        if (typeModel >= 0)
                        {
                            modelIndex = (uint)typeModel;
                            Diagnostics.Once("Gameplay.Population.TypeSkin." + type, LogLevel.Info,
                                "Population: ambient spawns with ForcedType " + type +
                                " use the model " + typeModel + " from data/default.ide.");
                        }
                        else if (specialCtor)
                        {
                            // The slot held a cop subtype (or a forced-type model slot), not a
                            // model index for the civilian ctor: swap it for a loaded model.
                            int fallback = LoadedFallbackModel();
                            if (fallback >= 0)
                            {
                                modelIndex = (uint)fallback;
                                Diagnostics.Once("Gameplay.Population.SpecialModel",
                                    LogLevel.Info, "Population: converted special ambient " +
                                    "spawn uses model " + fallback + ".");
                            }
                        }
                        else if (modelIndex == 0u)
                        {
                            ReplaceZeroModel(ref modelIndex);
                        }
                    }
                }
            }

            Action<PedSpawn> spawning = _pedSpawning;
            if (spawning != null)
            {
                PedType requestedType;
                uint requestedModel;
                ApplySpawnEvent(spawning, type, modelIndex, posn, out requestedType,
                    out requestedModel);
                type = requestedType;
                modelIndex = requestedModel;
            }

            IntPtr result = original((int)type, modelIndex, posn, arg3);

            Action<Ped> spawned = _pedSpawned;
            if (spawned != null && result != IntPtr.Zero)
            {
                try
                {
                    spawned(Ped.From(new CPed(result)));
                }
                catch (Exception ex)
                {
                    Diagnostics.Error("Population.PedSpawned", ex);
                }
            }

            return result;
        }

        /// <summary>
        /// Raises <see cref="PedSpawning"/> and validates what the handler left in the object.
        /// The type must be one the engine can create from a zone model and the model must be a
        /// loaded ped model; anything else keeps the value the engine was going to use.
        /// </summary>
        private static void ApplySpawnEvent(Action<PedSpawn> spawning, PedType type,
            uint modelIndex, IntPtr posn, out PedType requestedType, out uint requestedModel)
        {
            requestedType = type;
            requestedModel = modelIndex;

            Model model;
            try
            {
                model = Model.FromId((int)modelIndex);
            }
            catch (GameplayException)
            {
                model = default(Model);
            }

            PedSpawn spawn = new PedSpawn(type, model, ReadPosition(posn));
            try
            {
                spawning(spawn);
            }
            catch (Exception ex)
            {
                Diagnostics.Error("Population.PedSpawning", ex);
                return;
            }

            if (spawn.Type != type)
            {
                if (IsForceablePedType(spawn.Type))
                {
                    requestedType = spawn.Type;
                }
                else
                {
                    Diagnostics.Once("Gameplay.Population.SpawningType." + spawn.Type,
                        LogLevel.Warn, "Population.PedSpawning: '" + spawn.Type + "' cannot be " +
                        "created by AddPed with a zone model; keeping " + type + ".");
                }
            }

            if (spawn.Model.IsValid && spawn.Model != model)
            {
                if (spawn.Model.IsPed && Streaming.HasModelLoaded(spawn.Model))
                {
                    requestedModel = (uint)spawn.Model.Id;
                }
                else
                {
                    Diagnostics.Once("Gameplay.Population.SpawningModel." + spawn.Model.Id,
                        LogLevel.Warn, "Population.PedSpawning: the model " + spawn.Model.Id +
                        " is not a loaded ped model; keeping model " + modelIndex + ".");
                }
            }
        }

        private static CVector ReadPosition(IntPtr posn)
        {
            if (posn != IntPtr.Zero && Memory.IsReadable(posn, 12))
                return Memory.ReadVector(posn.ToInt32());
            return default(CVector);
        }

        /// <summary>
        /// Replaces model 0 (PLAYER1, the player's skin) with a loaded civilian fallback so the
        /// zone group table cannot spawn a clone of the player.
        /// </summary>
        private static void ReplaceZeroModel(ref uint modelIndex)
        {
            int fallback = LoadedFallbackModel();
            if (fallback < 0)
                return;
            modelIndex = (uint)fallback;
            Diagnostics.Once("Gameplay.Population.ModelZero", LogLevel.Warn,
                "Population: the spawner handed out model 0 (PLAYER1); using " +
                "model " + fallback + " instead to avoid a clone of the player.");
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

        private static void ApplyForcedType(PedType? value)
        {
            ReleaseForcedTypeModels();

            _forcedType = value.HasValue ? (int)value.Value : NoForcedType;
            _customForcedType = value.HasValue;
            if (!value.HasValue)
            {
                // Clear anything a previous version or a script left in the engine variable.
                CPopulation.AllRandomPedsThisType = NoForcedType;
                return;
            }

            Model[] models = ResolveTypeModels(value.Value);
            if (models == null)
                return;

            _forcedTypeModels = models;
            _forcedTypeModelCursor = 0;
            _keptTypeModels = models;
            for (int i = 0; i < models.Length; i++)
            {
                try
                {
                    Streaming.KeepLoaded(models[i]);
                }
                catch (GameplayException ex)
                {
                    Diagnostics.Warn("Population: the model " + models[i] + " of ForcedType " +
                        value.Value + " could not be kept loaded: " + ex.Message);
                }
            }

            Diagnostics.Info("Population: ForcedType " + value.Value + " spawns with model(s) " +
                ModelList(models) + " from data/default.ide, kept in memory.");
        }

        private static void ReleaseForcedTypeModels()
        {
            Model[] kept = _keptTypeModels;
            _keptTypeModels = null;
            _forcedTypeModels = null;
            _forcedTypeModelCursor = 0;
            if (kept == null)
                return;

            for (int i = 0; i < kept.Length; i++)
            {
                // A model that ModelOverride also keeps must stay in memory.
                if (_customModelOverride && _modelOverride.IsValid &&
                    kept[i].Id == _modelOverride.Id)
                {
                    continue;
                }

                try
                {
                    Streaming.ReleaseKeepLoaded(kept[i]);
                }
                catch (GameplayException)
                {
                }
            }
        }

        /// <summary>
        /// Resolves the <c>data/default.ide</c> names of a type to real ped models. Returns
        /// <c>null</c> when the type has no model (the civilians, <c>Gang8</c> and
        /// <c>Gang9</c>) or none of the names exists in this build (a total conversion).
        /// </summary>
        private static Model[] ResolveTypeModels(PedType type)
        {
            string[] names = TypeModelNames(type);
            if (names == null)
                return null;

            List<Model> models = new List<Model>(names.Length);
            for (int i = 0; i < names.Length; i++)
            {
                try
                {
                    Model model = Model.Find(names[i]);
                    if (model.IsPed)
                        models.Add(model);
                    else
                        Diagnostics.Warn("Population: data/default.ide declares " + names[i] +
                            " but it is not a ped model; ForcedType " + type + " skips it.");
                }
                catch (GameplayException)
                {
                    Diagnostics.Warn("Population: data/default.ide has no " + names[i] +
                        "; ForcedType " + type + " will not use it.");
                }
            }

            return models.Count == 0 ? null : models.ToArray();
        }

        /// <summary>
        /// Next model of the forced type that is streamed, cycling through the list so a gang
        /// with two models mixes both. <c>-1</c> when none is loaded yet: the caller keeps the
        /// zone model for that spawn.
        /// </summary>
        private static int NextLoadedTypeModel()
        {
            Model[] models = _forcedTypeModels;
            if (models == null || models.Length == 0)
                return -1;

            int count = models.Length;
            int start = _forcedTypeModelCursor;
            for (int i = 0; i < count; i++)
            {
                int index = (start + i) % count;
                Model model = models[index];
                if (!Streaming.HasModelLoaded(model))
                    continue;

                _forcedTypeModelCursor = (index + 1) % count;
                return model.Id;
            }

            return -1;
        }

        private static string ModelList(Model[] models)
        {
            string list = "";
            for (int i = 0; i < models.Length; i++)
            {
                if (i > 0)
                    list += ", ";
                list += models[i] + " (" + models[i].Id + ")";
            }

            return list;
        }

        /// <summary>
        /// Model names <c>data/default.ide</c> declares for a type. This build has no model for
        /// <c>Gang8</c> or <c>Gang9</c>, and the civilians use the zone variety, so those types
        /// only change the ped class. Pure (no game memory), so the tests cover it.
        /// </summary>
        internal static string[] TypeModelNames(PedType type)
        {
            switch (type)
            {
                case PedType.Gang1: return Gang1Models;
                case PedType.Gang2: return Gang2Models;
                case PedType.Gang3: return Gang3Models;
                case PedType.Gang4: return Gang4Models;
                case PedType.Gang5: return Gang5Models;
                case PedType.Gang6: return Gang6Models;
                case PedType.Gang7: return Gang7Models;
                case PedType.Criminal: return CriminalModels;
                case PedType.Prostitute: return ProstituteModels;
                default: return null;
            }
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
