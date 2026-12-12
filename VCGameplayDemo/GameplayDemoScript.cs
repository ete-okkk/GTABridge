using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;

namespace VCGameplayDemo
{
    /// <summary>
    /// Minimal, on-demand example of <see cref="GTABridge.Gameplay"/>.
    ///
    /// <para>
    /// The phase tours that used to live here were removed after the Phase 2 pass: they mapped
    /// the old verification keys on every start and three of them (<b>A</b>, <b>W</b> and
    /// <b>S</b>) were the same keys the player uses to move, so walking could start a cutscene
    /// or a UI test. Now the demo is inert until <b>F9</b> builds the example; <b>U</b> cleans
    /// up and stops the script. The historical logs and findings stay in
    /// <c>docs/gameplay-implementacion.md</c> and in git history.
    /// </para>
    ///
    /// <para>
    /// F9 exercises explicit streaming, <see cref="Ped.Create"/> with a weapon,
    /// <see cref="Blip"/>, <see cref="Car.Create"/>, <see cref="Sphere"/>,
    /// <see cref="World.GroundZ"/> and the cleanup: the smallest useful vertical slice of the
    /// gameplay layer.
    /// </para>
    ///
    /// <para>
    /// <b>F10</b>/<b>X</b> are a verification harness for the cutscene commands (the last
    /// pending item of <c>PLAN.md</c> §2.6): F10 loads and starts <c>tax_1</c> <b>without
    /// blocking the loop</b>, creates cutscene objects and exercises the commands the mission
    /// scripts normally drive (<c>DisableShadows</c>, <c>SetOffset</c>,
    /// <c>LoadUncompressedAnim</c>, <c>SetAnimToLoop</c>, <c>SetAnim</c>, <c>AttachTo*</c>,
    /// <c>CreateDustEffectForHeli</c> and <c>Debugger.Enable/Line/Disable</c>), and X toggles
    /// <see cref="UiMode"/> while it runs. Before <c>Load</c> it streams the four special
    /// characters the IFP animations belong to and queues them as uncompressed, because the
    /// native association group dereferences the model of every animation it scans. It stays
    /// as an explicit regression key: nothing is mapped at startup, so the example is still
    /// inert when a save is loaded.
    /// </para>
    ///
    /// <para>
    /// <b>Y</b> verifies the explicit lifecycle (<c>PLAN.md</c> §2.7.2): three scopes create a
    /// car, a ped and an object each and close as <c>Delete</c>,
    /// <c>MarkAsNoLongerNeeded</c> and <c>Delete</c> with <c>Keep</c> per entity; immediately
    /// after, the deleted set is gone and the other two are still there.
    /// </para>
    /// </summary>
    [PluginInfo(Author = "GTABridge", Version = "0.9.6", Id = "VCGameplayDemo", Game = "VC",
        Hotkeys = "F9,F10,Y,X,P,U",
        Description = "Minimal GTABridge.Gameplay example: explicit streaming, armed ped, " +
            "blip, car, text, sphere and cleanup. F9 builds/cleans; F10 tests cutscenes " +
            "and their commands; Y tests CleanupMode/Keep; P tests custom pickups; " +
            "X toggles UiMode; U exits.")]
    public sealed class GameplayDemoScript : Script
    {
        /// <summary>Short cutscene used by the F10 harness (<c>anim/cuts.img</c>).</summary>
        private const string CutsceneName = "tax_1";

        /// <summary>
        /// Animation used for the harness objects. <c>CSplay</c> is one of the clips packaged
        /// in <c>anim/cuts.img</c> (checked against the archive) and belongs to a ped model,
        /// which is what the harness creates.
        /// </summary>
        private const string CutsceneAnimation = "CSplay";

        /// <summary>
        /// Models of the cutscene, in IFP order. <c>CAnimBlendAssocGroup::Create</c> (inside
        /// 0x02E4) only fills the association of an animation when the clump with the same name
        /// is already loaded; a missing one leaves a null hierarchy and the lookup that
        /// <c>SetAnim</c>/<c>SetAnimToLoop</c> use walks the group from entry 0, so every model
        /// has to be in memory before <see cref="Cutscene.Load(string)"/>.
        /// </summary>
        private static readonly string[] CutsceneSceneModels =
        {
            "cdrivra", "cdrivrb", "csdoris", "csplay",
        };

        /// <summary>
        /// First special-character slot. 0x023C is 1-based and maps slot N to model 108 + N,
        /// so slot 1 is <c>SPECIAL01</c> (model id 109), slot 4 is the model of <c>CSplay</c>.
        /// </summary>
        private const int CutsceneSpecialSlot = 1;

        /// <summary>Model id of the first special-character slot (<c>SPECIAL01</c>).</summary>
        private const int CutsceneSpecialModel = 109;

        /// <summary><c>CAnimBlendAssocGroup</c> written by 0x02E4 (block, base, count).</summary>
        private const int CutsceneAssocGroup = 0x97867C;

        /// <summary>Size of a <c>CAnimBlendAssociation</c> in the group.</summary>
        private const int AssociationSize = 0x3C;

        private bool _built;
        private bool _lifecyclePending;
        private Ped _ped;
        private Blip _pedBlip;
        private Car _car;
        private Blip _carBlip;

        // P: managed pickups (GTABridge.Gameplay.CustomPickup) and the scope that owns them.
        private readonly List<CustomPickup> _pickups = new List<CustomPickup>();
        private MissionScope _pickupScope;
        private bool _pickupsBuilt;

        // F10 harness: cutscene state, the objects it creates and the car used for AttachToVehicle.
        private UiMode _uiMode;
        private bool _cutsceneStartPending;
        private bool _cutsceneTest;
        private bool _cutsceneSeenRunning;
        private int _cutsceneStartMs;
        private CutsceneObject _cutsceneChar;
        private CutsceneObject _cutsceneProp;
        private CutsceneObject _cutsceneHeli;
        private Car _cutsceneCar;
        private bool _cutsceneCarCreated;

        protected override IEnumerator Main()
        {
            yield return Wait.Until(() => Game.IsPlaying);
            Diagnostics.Info("GTABridge.Gameplay: example ready; F9 builds/cleans, F10 cutscene, " +
                "Y = lifecycle, P = custom pickups, X = UiMode, U exits");

            while (!Game.Input.IsKeyJustPressed(Keys.U))
            {
                if (!Game.IsPlaying)
                {
                    CloseUi();
                    yield return null;
                    continue;
                }

                if (Game.Input.IsKeyJustPressed(Keys.F9))
                {
                    if (_built)
                        TearDownExample();
                    else
                        yield return BuildExample();
                }

                if (Game.Input.IsKeyJustPressed(Keys.F10))
                    StartOrStopCutsceneTest();

                if (Game.Input.IsKeyJustPressed(Keys.Y))
                    _lifecyclePending = true;

                if (_lifecyclePending)
                {
                    _lifecyclePending = false;
                    yield return RunLifecycleTest();
                }

                if (Game.Input.IsKeyJustPressed(Keys.P))
                {
                    if (_pickupsBuilt)
                        TearDownPickups();
                    else
                        yield return BuildPickups();
                }

                if (_cutsceneStartPending)
                {
                    // F10 only flags the request: loading the two models and creating the
                    // objects must yield, and the loop must keep running so X keeps working.
                    _cutsceneStartPending = false;
                    yield return BeginCutsceneTest();
                }

                if (Game.Input.IsKeyJustPressed(Keys.X))
                    ToggleUi();

                // The cutscene runs on the game's own timeline: poll it here so the loop (and X)
                // never blocks, which is exactly what the old tour got wrong.
                if (_cutsceneTest)
                {
                    if (Cutscene.Running)
                        _cutsceneSeenRunning = true;
                    else if (_cutsceneSeenRunning || World.GameTimeMs - _cutsceneStartMs > 5000)
                        FinishCutsceneTest();
                }

                yield return null;
            }

            FinishCutsceneTest();
            CloseUi();
            TearDownPickups();
            TearDownExample();
            if (Game.IsPlaying)
                Text.Print("GTABridge.Gameplay: example finished.", 3000);
        }

        /// <summary>Loads the models and creates the ped, the car, the blip and the sphere.</summary>
        private IEnumerator BuildExample()
        {
            Diagnostics.Info("GTABridge.Gameplay: building the example...");
            Text.Print("GTABridge.Gameplay: loading Male01 and Infernus...", 3000);

            yield return Streaming.LoadModel(Model.Male01);
            yield return Streaming.LoadModel(WeaponModel.M4);
            yield return Streaming.LoadModel(Model.Infernus);

            CVector playerPosition = Game.Player.Placement.pos;
            CVector forward = Game.Player.Placement.at;
            float length = (float)System.Math.Sqrt((double)forward.X * forward.X +
                (double)forward.Y * forward.Y);
            if (length < 0.0001f)
            {
                forward.X = 0f;
                forward.Y = 1f;
            }
            else
            {
                forward.X /= length;
                forward.Y /= length;
            }

            CVector pedPosition = playerPosition + new CVector(forward.X * 2f, forward.Y * 2f, 0.5f);
            CVector carPosition = playerPosition + new CVector(forward.X * 4f, forward.Y * 4f, 0.5f);

            _ped = Ped.Create(Model.Male01, pedPosition, 180f);
            _ped.GiveWeapon(eWeaponType.WEAPONTYPE_M4, 500);
            _ped.Health = 100f;
            _ped.SetArmour(50f);
            _ped.SetAsPlayerFriend(true);
            _ped.TurnToFace(playerPosition);
            _ped.WaitOnFoot();

            _pedBlip = Blip.AddForCoord(_ped.Position, BlipColor.Red);

            _car = Car.Create(Model.Infernus, carPosition, 90f);
            _car.SetColors(1, 1);
            _car.SetHealth(1000f);
            _car.SetCanBeDamaged(true);
            _car.SetIdle();
            _carBlip = _car.AddBlip(BlipColor.Cyan);

            Sphere sphere = Sphere.Create(pedPosition, 1f);
            sphere.Remove();

            Diagnostics.Info("GTABridge.Gameplay: ped " + _ped + " with " + _ped.CurrentWeapon +
                " at " + pedPosition.X.ToString("0.0") + ", " + pedPosition.Y.ToString("0.0"));
            Diagnostics.Info("GTABridge.Gameplay: car " + _car + " created; blip " + _carBlip);
            Diagnostics.Info("GTABridge.Gameplay: ground Z=" +
                World.GroundZ(playerPosition.X, playerPosition.Y).ToString("0.00"));

            Text.Print("Example active: ped with M4 and car. F9 cleans, U exits.", 5000);
            _built = true;
        }

        /// <summary>
        /// P: one custom pickup per kind, each with its own aura and radius. The health pickup
        /// respawns after 20 s; the rest never do. The collectable runs a coroutine callback
        /// and every pickup logs its collection, so the tour also proves the callback, the
        /// radius check and <see cref="CustomPickup"/> cleanup.
        /// </summary>
        private IEnumerator BuildPickups()
        {
            Diagnostics.Info("GTABridge.Gameplay: P custom pickups, loading models...");
            Text.Print("Pickups: loading health, bodyarmour, money, package and M4...", 4000);

            Model healthModel = Model.Find("health");
            Model armourModel = Model.Find("bodyarmour");
            Model moneyModel = Model.Find("Money");
            Model packageModel = Model.Find("package1");
            Model weaponModel = WeaponModel.M4;

            Model[] models = { healthModel, armourModel, moneyModel, packageModel, weaponModel };
            for (int i = 0; i < models.Length; i++)
                Streaming.RequestModel(models[i]);

            int loadStart = World.GameTimeMs;
            yield return Wait.Until(() =>
                PickupModelsLoaded(models) || World.GameTimeMs - loadStart > 8000);

            if (!PickupModelsLoaded(models))
            {
                Diagnostics.Info("GTABridge.Gameplay: P model load timed out (one of health, " +
                    "bodyarmour, Money, package1 or m4 is not loaded)");
                Text.Print("Pickups: model load failed; see the log.", 4000);
                yield break;
            }

            if (!Game.IsPlaying)
                yield break;

            CVector playerPosition = Game.Player.Placement.pos;
            CVector forward = Game.Player.Placement.at;
            float length = (float)System.Math.Sqrt((double)forward.X * forward.X +
                (double)forward.Y * forward.Y);
            if (length < 0.0001f)
            {
                forward.X = 0f;
                forward.Y = 1f;
            }
            else
            {
                forward.X /= length;
                forward.Y /= length;
            }

            // Right vector, so the line of pickups is visible and not under the camera.
            CVector right = new CVector(forward.Y, -forward.X, 0f);

            _pickupScope = MissionScope.Begin("custom pickups");
            _pickupsBuilt = true;

            AddPickup(CustomPickup.SpawnAt(
                PickupSpot(playerPosition, forward, right, 2f, 0f),
                new PickupOptions
                {
                    Model = healthModel,
                    Kind = PickupKind.Health,
                    Radius = 1.5f,
                    AuraColor = new CRGBA(230, 40, 40),
                    Respawn = TimeSpan.FromSeconds(20),
                    OnCollected = LogPickupCollected,
                }));

            AddPickup(CustomPickup.SpawnAt(
                PickupSpot(playerPosition, forward, right, 3.5f, -1.5f),
                new PickupOptions
                {
                    Model = armourModel,
                    Kind = PickupKind.Armour,
                    Radius = 1.75f,
                    AuraColor = new CRGBA(80, 140, 255),
                    OnCollected = LogPickupCollected,
                }));

            AddPickup(CustomPickup.SpawnAt(
                PickupSpot(playerPosition, forward, right, 4f, 1.5f),
                new PickupOptions
                {
                    Model = weaponModel,
                    Type = PickupType.OnStreetSlow,
                    Kind = PickupKind.Weapon(eWeaponType.WEAPONTYPE_M4, 200),
                    Radius = 2f,
                    AuraColor = new CRGBA(255, 210, 80),
                    OnCollected = LogPickupCollected,
                }));

            AddPickup(CustomPickup.SpawnAt(
                PickupSpot(playerPosition, forward, right, 5.5f, -1.5f),
                new PickupOptions
                {
                    Model = moneyModel,
                    Kind = PickupKind.Money(250),
                    Radius = 2.5f,
                    AuraColor = new CRGBA(60, 220, 90),
                    OnCollected = LogPickupCollected,
                }));

            AddPickup(CustomPickup.SpawnAt(
                PickupSpot(playerPosition, forward, right, 7f, 1.5f),
                new PickupOptions
                {
                    Model = packageModel,
                    Kind = PickupKind.Collectable(100),
                    Radius = 3f,
                    AuraColor = new CRGBA(255, 255, 255),
                    OnCollected = LogPickupCollected,
                    OnCollectedRoutine = PickupCollectedRoutine,
                }));

            Text.Print("Pickups ready: walk over them. P cleans, U exits.", 5000);
        }

        /// <summary>Adds a pickup to the demo list, reporting a creation failure.</summary>
        private void AddPickup(CustomPickup pickup)
        {
            _pickups.Add(pickup);
            Diagnostics.Info("GTABridge.Gameplay: P pickup " + pickup + " radius=" +
                pickup.Radius + " at " + pickup.Position.X.ToString("0.0") + ", " +
                pickup.Position.Y.ToString("0.0"));
        }

        private static bool PickupModelsLoaded(Model[] models)
        {
            for (int i = 0; i < models.Length; i++)
            {
                if (!CStreaming.HasModelLoaded(models[i].Id))
                    return false;
            }

            return true;
        }

        private static CVector PickupSpot(CVector origin, CVector forward, CVector right,
            float ahead, float side)
        {
            return origin + new CVector(
                forward.X * ahead + right.X * side,
                forward.Y * ahead + right.Y * side,
                0.6f);
        }

        private static void LogPickupCollected(CustomPickup pickup)
        {
            Diagnostics.Info("GTABridge.Gameplay: P collected " + pickup +
                "; lives=" + pickup.HasBeenCollected + "; respawn=" + pickup.Respawn);
        }

        private IEnumerator PickupCollectedRoutine(CustomPickup pickup)
        {
            Diagnostics.Info("GTABridge.Gameplay: P coroutine started for " + pickup.Kind);
            yield return Wait.Ms(1000);
            if (Game.IsPlaying)
            {
                Diagnostics.Info("GTABridge.Gameplay: P coroutine finished for " + pickup.Kind);
                Text.Print("Pickup collected: " + pickup.Kind, 2000);
            }
        }

        /// <summary>Removes the P tour: the pickups, the blips and the scope.</summary>
        private void TearDownPickups()
        {
            if (!_pickupsBuilt)
                return;

            _pickupsBuilt = false;

            if (Game.IsPlaying)
            {
                for (int i = 0; i < _pickups.Count; i++)
                {
                    try
                    {
                        _pickups[i].Remove();
                    }
                    catch (Exception ex)
                    {
                        Diagnostics.Info("GTABridge.Gameplay: P remove: " +
                            ex.GetType().Name + ": " + ex.Message);
                    }
                }

                Streaming.ReleaseModel(Model.Find("health"));
                Streaming.ReleaseModel(Model.Find("bodyarmour"));
                Streaming.ReleaseModel(Model.Find("Money"));
                Streaming.ReleaseModel(Model.Find("package1"));
                Streaming.ReleaseModel(WeaponModel.M4);
            }

            _pickups.Clear();
            if (_pickupScope != null)
            {
                _pickupScope.Dispose();
                _pickupScope = null;
            }

            Diagnostics.Info("GTABridge.Gameplay: P pickups cleaned");
        }

        /// <summary>
        /// PLAN §2.7.2: proves <see cref="MissionScope"/>'s two lifecycles. Three scopes create
        /// a car, a ped and an object each: one deletes them, one marks them as no longer
        /// needed and one keeps them per entity in a Delete scope. Right after disposing, the
        /// delete set must be gone and the other two must still exist (the game recycles them
        /// when the player walks away). The test then removes the survivors itself.
        /// </summary>
        private IEnumerator RunLifecycleTest()
        {
            Text.Print("Lifecycle: loading Male01, Taxi and Barrel1...", 3000);
            yield return Streaming.LoadModel(Model.Male01);
            yield return Streaming.LoadModel(Model.Taxi);
            yield return Streaming.LoadModel(ObjectModel.Barrel1);
            if (!Game.IsPlaying)
                yield break;

            CVector playerPosition = Game.Player.Placement.pos;
            CVector forward = Game.Player.Placement.at;
            float length = (float)System.Math.Sqrt((double)forward.X * forward.X +
                (double)forward.Y * forward.Y);
            if (length < 0.0001f)
            {
                forward.X = 0f;
                forward.Y = 1f;
            }
            else
            {
                forward.X /= length;
                forward.Y /= length;
            }

            var rows = new string[3];
            int step = 0;

            Car deleteCar, markCar, keepCar;
            Ped deletePed, markPed, keepPed;
            MapObject deleteObj, markObj, keepObj;

            using (MissionScope scope = MissionScope.Begin("lifecycle delete", CleanupMode.Delete))
            {
                deleteCar = Car.Create(Model.Taxi, Spot(playerPosition, forward, ++step), 0f);
                deletePed = Ped.Create(Model.Male01, Spot(playerPosition, forward, ++step), 0f);
                deleteObj = MapObject.Create(ObjectModel.Barrel1, Spot(playerPosition, forward, ++step), 0f);
            }
            rows[0] = Report("delete", deleteCar.Exists, deletePed.Exists, deleteObj.Exists);

            using (MissionScope scope = MissionScope.Begin("lifecycle mark",
                CleanupMode.MarkAsNoLongerNeeded))
            {
                markCar = Car.Create(Model.Taxi, Spot(playerPosition, forward, ++step), 0f);
                markPed = Ped.Create(Model.Male01, Spot(playerPosition, forward, ++step), 0f);
                markObj = MapObject.Create(ObjectModel.Barrel1, Spot(playerPosition, forward, ++step), 0f);
            }
            rows[1] = Report("mark", markCar.Exists, markPed.Exists, markObj.Exists);

            using (MissionScope scope = MissionScope.Begin("lifecycle keep", CleanupMode.Delete))
            {
                keepCar = Car.Create(Model.Taxi, Spot(playerPosition, forward, ++step), 0f);
                keepPed = Ped.Create(Model.Male01, Spot(playerPosition, forward, ++step), 0f);
                keepObj = MapObject.Create(ObjectModel.Barrel1, Spot(playerPosition, forward, ++step), 0f);
                scope.Keep(keepCar).Keep(keepPed).Keep(keepObj);
            }
            rows[2] = Report("keep", keepCar.Exists, keepPed.Exists, keepObj.Exists);

            Diagnostics.Info("GTABridge.Gameplay: lifecycle " + rows[0] + "; " + rows[1] + "; " +
                rows[2] + " (expected: delete=False/False/False, mark and keep=True/True/True)");

            // The test leaves nothing behind: the kept/marked entities are removed explicitly.
            try
            {
                if (markCar.Exists) markCar.Delete();
                if (markPed.Exists) markPed.Delete();
                if (markObj.Exists) markObj.Delete();
                if (keepCar.Exists) keepCar.Delete();
                if (keepPed.Exists) keepPed.Delete();
                if (keepObj.Exists) keepObj.Delete();
            }
            catch (Exception ex)
            {
                Diagnostics.Info("GTABridge.Gameplay: lifecycle cleanup: " +
                    ex.GetType().Name + ": " + ex.Message);
            }

            Streaming.ReleaseModel("barrel1");
            Streaming.ReleaseModel("taxi");
            Streaming.ReleaseModel("male01");
            Text.Print("Lifecycle: check the log.", 3000);
        }

        private static CVector Spot(CVector origin, CVector forward, int step)
        {
            float distance = 2f * step;
            return origin + new CVector(forward.X * distance, forward.Y * distance, 0.5f);
        }

        private static string Report(string label, bool car, bool ped, bool mapObject)
        {
            return label + "=" + car + "/" + ped + "/" + mapObject;
        }

        /// <summary>Removes everything loaded/created by <see cref="BuildExample"/>.</summary>
        private void TearDownExample()
        {
            if (!_built)
                return;

            if (Game.IsPlaying)
            {
                Diagnostics.Info("GTABridge.Gameplay: cleanup (blips, ped, car, models)");
                _carBlip.Remove();
                _car.Delete();
                _pedBlip.Remove();
                _ped.Delete();
                Streaming.ReleaseModel("infernus");
                Streaming.ReleaseModel(WeaponModel.M4);
                Streaming.ReleaseModel("male01");
            }
            else
            {
                Diagnostics.Info("GTABridge.Gameplay: cleanup skipped (no playable game)");
            }

            _built = false;
            _ped = default(Ped);
            _pedBlip = default(Blip);
            _car = default(Car);
            _carBlip = default(Blip);
        }

        /// <summary>A new game or a load starts from scratch; the old world is gone.</summary>
        protected override void OnRestart()
        {
            _lifecyclePending = false;
            _cutsceneStartPending = false;
            _cutsceneTest = false;
            _cutsceneSeenRunning = false;
            _cutsceneChar = default(CutsceneObject);
            _cutsceneProp = default(CutsceneObject);
            _cutsceneHeli = default(CutsceneObject);
            _cutsceneCar = default(Car);
            _cutsceneCarCreated = false;
            _uiMode = null; // UiMode restores itself on RestartGame.

            _built = false;
            _ped = default(Ped);
            _pedBlip = default(Blip);
            _car = default(Car);
            _carBlip = default(Blip);

            // Do not call Remove() here: the world is gone, so the manager already dropped its
            // native bookkeeping and only the managed list is stale.
            _pickups.Clear();
            _pickupsBuilt = false;
            _pickupScope = null;
            Diagnostics.Info("GTABridge.Gameplay: new game/load; example restarted");
        }

        /// <summary>On-screen state so the tester does not need the log to see the mode.</summary>
        public override void OnDraw()
        {
            if (!Game.IsPlaying || (!_cutsceneTest && !UiMode.IsActive))
                return;

            Game.Hud.Print("F10 cutscene=" + (_cutsceneTest ? "ON" : "off") +
                "  X UiMode=" + (UiMode.IsActive ? "ON" : "off") +
                "  mouse " + Game.Mouse.Position.X.ToString("0") + "," +
                Game.Mouse.Position.Y.ToString("0"), 20f, 20f);
        }

        // -----------------------------------------------------------------
        // PLAN §2.6.2: X during a cutscene (temporary harness)
        // -----------------------------------------------------------------

        private void ToggleUi()
        {
            if (UiMode.IsActive)
            {
                CloseUi();
                return;
            }

            _uiMode = UiMode.Begin();
            Diagnostics.Info("GTABridge.Gameplay: X -> UiMode active (cutscene=" +
                (_cutsceneTest ? "yes" : "no") + ", running=" + Cutscene.Running +
                ", time=" + Cutscene.TimeMilliseconds + " ms)");
        }

        private void CloseUi()
        {
            if (_uiMode == null)
                return;

            _uiMode.Dispose();
            _uiMode = null;
            Diagnostics.Info("GTABridge.Gameplay: X -> UiMode closed; Visible=" + Game.Mouse.Visible +
                " Captured=" + Game.Mouse.Captured);
        }

        /// <summary>F10: starts the cutscene test, or cancels it if it is already running.</summary>
        private void StartOrStopCutsceneTest()
        {
            if (_cutsceneTest)
            {
                FinishCutsceneTest();
                return;
            }

            if (_cutsceneStartPending)
                return;

            // Beginning the test yields (two models to stream), so the actual work runs from
            // the main loop instead of inside this input handler.
            _cutsceneStartPending = true;
        }

        /// <summary>
        /// Loads the cutscene, creates its objects and runs every command the mission scripts
        /// normally use. Each native call is preceded by a breadcrumb so an AV (which .NET 4
        /// cannot catch) leaves the command name behind.
        /// </summary>
        private IEnumerator BeginCutsceneTest()
        {
            string cuts = FindCutsceneImage();
            if (cuts == null)
            {
                Diagnostics.Info("GTABridge.Gameplay: cannot find anim/cuts.img; cutscene skipped");
                Text.Print("Cannot find anim/cuts.img; the cutscene test is skipped.", 4000);
                yield break;
            }

            // CREATE_CUTSCENE_OBJECT and CREATE_CAR refuse a model that is not in memory, and
            // the association group needs each cutscene model loaded to avoid an AV, so both
            // the heli/car and the four special characters are streamed first.
            Text.Print("Cutscene: loading scene models...", 3000);
            yield return Streaming.LoadModel(Model.Maverick);
            yield return Streaming.LoadModel(Model.Infernus);
            yield return LoadCutsceneSceneModels();

            if (!Game.IsPlaying)
                yield break;

            // LOAD_UNCOMPRESSED_ANIM only fills a list that the next LOAD_CUTSCENE consumes
            // inside the native handler, so it must run before Load.
            for (int i = 0; i < CutsceneSceneModels.Length; i++)
            {
                string animation = CutsceneSceneModels[i];
                RunCutsceneStep("LoadUncompressedAnim(" + animation + ") (0569)", () =>
                    Cutscene.LoadUncompressedAnim(animation));
            }

            Diagnostics.Info("GTABridge.Gameplay: F10 Cutscene.Load(" + CutsceneName + ") from " + cuts);
            bool started = false;
            try
            {
                Diagnostics.Breadcrumb("F10 cutscene: Load(" + CutsceneName + ")");
                Cutscene.Load(CutsceneName);
                LogCutsceneGroup();

                RunCutsceneStep("DisableShadows (0522)", () => Cutscene.DisableShadows());

                // The scene is positioned at the player so the harness objects are visible.
                CVector position = Game.Player.Placement.pos;
                RunCutsceneStep("SetOffset (0244)", () =>
                    Cutscene.SetOffset(position.X, position.Y, position.Z + 0.5f));

                // An entry without a hierarchy is a null model and the native lookup would
                // dereference it, so SetAnimToLoop/SetAnim only run when the clip exists.
                bool hasSceneAnim = CutsceneHasAnim(CutsceneAnimation);
                if (!hasSceneAnim)
                {
                    Diagnostics.Info("GTABridge.Gameplay: F10 the group has no '" +
                        CutsceneAnimation + "'; SetAnim and SetAnimToLoop are skipped");
                }

                RunCutsceneStep("SetAnimToLoop (04BC)", () =>
                {
                    if (hasSceneAnim)
                        Cutscene.SetAnimToLoop(CutsceneAnimation);
                });

                // The special slot models are the ones the IFP animations belong to; the
                // char uses the CSplay model (last in the file) and the prop the first one.
                _cutsceneChar = CreateCutsceneObject("char",
                    Model.FromId(CutsceneSpecialModel + 3));
                _cutsceneProp = CreateCutsceneObject("prop",
                    Model.FromId(CutsceneSpecialModel));
                _cutsceneHeli = CreateCutsceneObject("heli", Model.Maverick);
                Diagnostics.Info("GTABridge.Gameplay: F10 objects char=" + _cutsceneChar +
                    " prop=" + _cutsceneProp + " heli=" + _cutsceneHeli);

                if (_cutsceneChar.Exists && hasSceneAnim)
                    RunCutsceneStep("char.SetAnim (02E6)", () =>
                        _cutsceneChar.SetAnim(CutsceneAnimation));
                if (_cutsceneProp.Exists && hasSceneAnim)
                    RunCutsceneStep("prop.SetAnim (02E6)", () =>
                        _cutsceneProp.SetAnim(CutsceneAnimation));

                if (_cutsceneChar.Exists && _cutsceneProp.Exists)
                {
                    RunCutsceneStep("AttachToBone (0524)", () =>
                        _cutsceneProp.AttachToBone(_cutsceneChar, Bone.RHand));
                    // First a name the model does not have: the wrapper must throw a managed
                    // error (0x0525 would dereference the miss and AV). Then a real one:
                    // "R Hand" is a node name of CSplay.dff and a bone name of the id table.
                    RunCutsceneStep("AttachToComponent (0525) invalid name", () =>
                        _cutsceneProp.AttachToComponent(_cutsceneChar, "torso"));
                    RunCutsceneStep("AttachToComponent (0525)", () =>
                        _cutsceneProp.AttachToComponent(_cutsceneChar, "R Hand"));
                }

                Diagnostics.Breadcrumb("F10 cutscene: Car.Create(Model.Infernus)");
                _cutsceneCar = Car.Create(Model.Infernus,
                    position + new CVector(3f, 0f, 0.5f), 0f);
                _cutsceneCarCreated = _cutsceneCar.Raw != null;
                if (_cutsceneCarCreated && _cutsceneProp.Exists)
                {
                    RunCutsceneStep("AttachToVehicle (054B)", () =>
                        _cutsceneProp.AttachToVehicle(_cutsceneCar));
                }

                RunCutsceneStep("Start (02E7)", () => Cutscene.Start());
                started = true;
            }
            catch (Exception ex)
            {
                Diagnostics.Info("GTABridge.Gameplay: cutscene F10: " + ex.GetType().Name + ": " +
                    ex.Message);
            }

            if (!started)
            {
                AbortCutsceneTest();
                yield break;
            }

            _cutsceneTest = true;
            _cutsceneSeenRunning = false;
            _cutsceneStartMs = World.GameTimeMs;
            Diagnostics.Info("GTABridge.Gameplay: cutscene started; X opens/closes UiMode, F10 cancels");
            Text.Print("Cutscene: X opens the UI. F10 cancels.", 5000);

            // The dust effect and the debug drawing need the manager actually running.
            int start = World.GameTimeMs;
            yield return Wait.Until(() => Cutscene.Running || World.GameTimeMs - start > 5000);

            if (Cutscene.Running)
            {
                if (_cutsceneHeli.Exists)
                {
                    RunCutsceneStep("CreateDustEffectForHeli (0598)", () =>
                        Cutscene.CreateDustEffectForHeli(_cutsceneHeli, 2.5f, 2));
                }

                RunCutsceneStep("Debugger.Enable (00C3)", () => Debugger.Enable());
                CVector p = Game.Player.Placement.pos;
                RunCutsceneStep("Debugger.Line (0052)", () =>
                    Debugger.Line(p.X, p.Y, p.Z, p.X, p.Y, p.Z + 3f));
            }
        }

        /// <summary>
        /// Runs one native command, logging it first. A managed exception is reported and does
        /// not stop the rest of the tour; a native AV is not catchable, and the breadcrumb
        /// names the command that caused it.
        /// </summary>
        private static void RunCutsceneStep(string name, Action action)
        {
            Diagnostics.Breadcrumb("F10 cutscene: " + name);
            Diagnostics.Info("GTABridge.Gameplay: F10 " + name + "...");
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Diagnostics.Info("GTABridge.Gameplay: F10 " + name + " -> " +
                    ex.GetType().Name + ": " + ex.Message);
            }
        }

        /// <summary>Creates a cutscene object, reporting the failure instead of aborting the tour.</summary>
        private static CutsceneObject CreateCutsceneObject(string label, Model model)
        {
            Diagnostics.Breadcrumb("F10 cutscene: Create(" + label + ", " + model + ")");
            Diagnostics.Info("GTABridge.Gameplay: F10 create " + label + " " + model + "...");
            try
            {
                CutsceneObject cutsceneObject = CutsceneObject.Create(model);
                Diagnostics.Info("GTABridge.Gameplay: F10 " + label + " -> " + cutsceneObject);
                return cutsceneObject;
            }
            catch (Exception ex)
            {
                Diagnostics.Info("GTABridge.Gameplay: F10 create " + label + " -> " +
                    ex.GetType().Name + ": " + ex.Message);
                return default(CutsceneObject);
            }
        }

        /// <summary>Cancels a test that failed before the cutscene started.</summary>
        private void AbortCutsceneTest()
        {
            _cutsceneStartPending = false;
            _cutsceneTest = false;
            _cutsceneSeenRunning = false;
            CleanupCutsceneCar();
            try
            {
                Cutscene.Clear();
            }
            catch (Exception ex)
            {
                Diagnostics.Info("GTABridge.Gameplay: Cutscene.Clear() failed: " +
                    ex.GetType().Name + ": " + ex.Message);
            }

            ReleaseCutsceneModels();

            _cutsceneChar = default(CutsceneObject);
            _cutsceneProp = default(CutsceneObject);
            _cutsceneHeli = default(CutsceneObject);
        }

        /// <summary>Logs the cutscene result and clears it; safe to call at any time.</summary>
        private void FinishCutsceneTest()
        {
            if (!_cutsceneTest)
                return;

            _cutsceneTest = false;
            _cutsceneSeenRunning = false;
            CloseUi();

            RunCutsceneStep("Debugger.Disable (00C4)", () => Debugger.Disable());

            try
            {
                Diagnostics.Info("GTABridge.Gameplay: cutscene end running=" + Cutscene.Running +
                    " finished=" + Cutscene.HasFinished() +
                    " skipped=" + Cutscene.WasSkipped() +
                    " time=" + Cutscene.TimeMilliseconds + " ms");
            }
            catch (Exception ex)
            {
                Diagnostics.Info("GTABridge.Gameplay: cutscene end: " + ex.GetType().Name + ": " +
                    ex.Message);
            }
            finally
            {
                CleanupCutsceneCar();
                try
                {
                    Cutscene.Clear();
                }
                catch (Exception ex)
                {
                    Diagnostics.Info("GTABridge.Gameplay: Cutscene.Clear() failed: " +
                        ex.GetType().Name + ": " + ex.Message);
                }

                ReleaseCutsceneModels();
                _cutsceneChar = default(CutsceneObject);
                _cutsceneProp = default(CutsceneObject);
                _cutsceneHeli = default(CutsceneObject);
                Diagnostics.Info("GTABridge.Gameplay: Cutscene.Clear(); UiMode=" + UiMode.IsActive +
                    " Visible=" + Game.Mouse.Visible + " Captured=" + Game.Mouse.Captured);
            }
        }

        /// <summary>Deletes the car created for <c>AttachToVehicle</c> (DELETE_CAR frees the slot).</summary>
        private void CleanupCutsceneCar()
        {
            if (!_cutsceneCarCreated)
                return;

            _cutsceneCarCreated = false;
            try
            {
                Diagnostics.Breadcrumb("F10 cutscene: delete car");
                _cutsceneCar.Delete();
            }
            catch (Exception ex)
            {
                Diagnostics.Info("GTABridge.Gameplay: F10 delete car -> " +
                    ex.GetType().Name + ": " + ex.Message);
            }

            _cutsceneCar = default(Car);
        }

        /// <summary>Releases the models the harness requested (one request per run).</summary>
        private static void ReleaseCutsceneModels()
        {
            if (!Game.IsPlaying)
                return;

            Streaming.ReleaseModel(Model.Infernus);
            Streaming.ReleaseModel(Model.Maverick);
            for (int i = 0; i < CutsceneSceneModels.Length; i++)
                Streaming.UnloadSpecialCharacter(CutsceneSpecialSlot + i);
        }

        /// <summary>
        /// Loads the four models of the IFP as special characters (0x023C, model id 109 + slot)
        /// and pumps the queue until they are in memory. The association group needs all of
        /// them because the lookup scans from entry 0 and dereferences each hierarchy.
        /// </summary>
        private static IEnumerator LoadCutsceneSceneModels()
        {
            for (int i = 0; i < CutsceneSceneModels.Length; i++)
            {
                int slot = CutsceneSpecialSlot + i;
                Diagnostics.Info("GTABridge.Gameplay: F10 LoadSpecialCharacter(" + slot + ", " +
                    CutsceneSceneModels[i] + ")");
                Streaming.LoadSpecialCharacter(slot, new ScriptString(CutsceneSceneModels[i]));
            }

            int start = World.GameTimeMs;
            while (true)
            {
                int loaded = 0;
                for (int i = 0; i < CutsceneSceneModels.Length; i++)
                {
                    if (Streaming.HasSpecialCharacterLoaded(CutsceneSpecialSlot + i))
                        loaded++;
                }

                if (loaded == CutsceneSceneModels.Length)
                {
                    Diagnostics.Info("GTABridge.Gameplay: F10 scene models loaded");
                    yield break;
                }

                if (World.GameTimeMs - start > 8000)
                {
                    Diagnostics.Info("GTABridge.Gameplay: F10 scene models: timeout (" +
                        loaded + "/" + CutsceneSceneModels.Length + ")");
                    yield break;
                }

                Streaming.Pump();
                yield return null;
            }
        }

        /// <summary>
        /// True when the loaded cutscene has <paramref name="animation"/>. The native lookup
        /// dereferences the hierarchy of every entry it visits, so the harness must not call
        /// <c>SetAnim</c>/<c>SetAnimToLoop</c> for a missing clip.
        /// </summary>
        private static bool CutsceneHasAnim(string animation)
        {
            int count;
            int associations = ReadCutsceneGroup(out count);
            for (int i = 0; i < count; i++)
            {
                string name = CutsceneAnimationName(associations, i);
                if (name != null &&
                    string.Equals(name, animation, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        /// <summary>Logs the association group so a failed model load is visible in the log.</summary>
        private static void LogCutsceneGroup()
        {
            int count;
            int associations = ReadCutsceneGroup(out count);
            Diagnostics.Info("GTABridge.Gameplay: F10 cutscene group base=0x" +
                associations.ToString("X8") + " associations=" + count);

            for (int i = 0; i < count; i++)
            {
                int entry = associations + i * AssociationSize;
                int hierarchy = Memory.ReadInt32(entry + 0x14);
                string name = CutsceneAnimationName(associations, i);
                Diagnostics.Info("GTABridge.Gameplay: F10 asociacion " + i + " hierarchy=0x" +
                    hierarchy.ToString("X8") + " name=" + (name ?? "<no model>"));
            }
        }

        /// <summary>
        /// Validates and returns <c>m_pAssociations</c> of the cutscene group, or 0 when the
        /// group is not there yet (or is not readable).
        /// </summary>
        private static int ReadCutsceneGroup(out int count)
        {
            count = 0;
            if (!Memory.IsReadable(CutsceneAssocGroup, 12))
                return 0;

            int associations = Memory.ReadInt32(CutsceneAssocGroup + 4);
            int total = Memory.ReadInt32(CutsceneAssocGroup + 8);
            if (associations == 0 || total <= 0 || total > 64 ||
                !Memory.IsReadable(associations, total * AssociationSize))
                return 0;

            count = total;
            return associations;
        }

        /// <summary>Name of the hierarchy attached to one association, or null when unset.</summary>
        private static string CutsceneAnimationName(int associations, int index)
        {
            if (associations == 0)
                return null;

            int entry = associations + index * AssociationSize;
            int hierarchy = Memory.ReadInt32(entry + 0x14); // CAnimBlendAssociation::m_pHierarchy
            if (hierarchy == 0 || !Memory.IsReadable(hierarchy, 24))
                return null;

            return Memory.ReadString(hierarchy, 24); // CAnimBlendHierarchy::m_szName
        }

        /// <summary>Finds <c>anim/cuts.img</c> next to the game or next to the plugin folder.</summary>
        private static string FindCutsceneImage()
        {
            string[] roots =
            {
                Directory.GetCurrentDirectory(),
                Path.GetDirectoryName(Path.GetDirectoryName(
                    typeof(GameplayDemoScript).Assembly.Location)),
            };

            for (int i = 0; i < roots.Length; i++)
            {
                if (string.IsNullOrEmpty(roots[i]))
                    continue;
                string path = Path.Combine(roots[i], "anim", "cuts.img");
                if (File.Exists(path))
                    return path;
            }

            return null;
        }
    }
}
