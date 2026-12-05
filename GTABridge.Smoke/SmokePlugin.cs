using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;

namespace GTABridge.Smoke
{
    /// <summary>
    /// In-game verification of everything that cannot be tested outside gta-vc.exe:
    /// real entities, per-frame events and the Direct3D 8 overlay.
    ///
    /// <para>
    /// Every check writes a line to the SDK log and to the console, and the run ends with
    /// <c>SMOKE OK</c> or <c>SMOKE FAIL: N</c>. It is the counter-part of
    /// <c>GTABridge.Tests</c>: layouts and encodings are checked there, this only covers
    /// the routes that need the game running.
    /// </para>
    /// <para>
    /// <b>Activation</b>: <c>GTABRIDGE_SMOKE=1</c> runs it automatically a few seconds after
    /// the player starts; <c>GTABRIDGE_SMOKE=guided</c> does not run the checks: it prints a
    /// short checklist and records the events a human exercises (load/save, cutscene,
    /// Wasted/Busted) as evidence for a bug report. <c>F7</c> runs the checks on demand
    /// (in guided mode it prints the state gathered so far instead).
    /// </para>
    /// </summary>
    [PluginInfo(
        Author = "GTABridge",
        Version = "1.0.0",
        Id = "GTABridge.Smoke",
        Game = "VC",
        Hotkeys = "F7",
        Description = "Verificacion en partida del SDK (eventos, entidades, overlay D3D8).")]
    public class SmokePlugin : VCPlugin, IPlugin
    {
        // =====================================================================
        //  Modelos: uno de CADA subclase de CVehicle (regla dura 12).
        //  CVehicle.Create despacha por el tipo del .ide (tabla 0x6DB7C4), NO por
        //  el handler CREATE_CAR: crear CAutomobile con un modelo plane hace AV.
        //  maverick es `car` -> CAutomobile, pero vuela por el handling
        //  (GetVehicleAppearance == HELI).
        // =====================================================================
        private static readonly string[] VehicleModels =
        {
            "landstal",  // car   -> CAutomobile
            "pcj600",    // bike  -> CBike
            "speeder",   // boat  -> CBoat
            "maverick",  // car   -> CAutomobile (vuela por handling)
            "chopper",   // heli  -> CHeli
            "deaddodo",  // plane -> CPlane
        };

        private static readonly string[] VehicleExpected =
        {
            "CAutomobile",
            "CBike",
            "CBoat",
            "CAutomobile",
            "CHeli",
            "CPlane",
        };

        /// <summary>Frames to sample events before checking them (~2 seconds at 30 fps).</summary>
        private const int SamplingFrames = 60;

        private readonly bool _autoRun;
        private readonly bool _guided;

        private int _frame;
        private bool _samplingDone;
        private bool _reported;
        private int _failures;

        // Guided mode: evidence of the manual steps, not a pass/fail suite.
        private int _guidedRestarts;
        private int _guidedMissionStarts;
        private int _guidedMissionEnds;
        private int _guidedCutsceneStarts;
        private int _guidedCutsceneEnds;
        private bool _guidedCutsceneRunning;
        private byte _guidedLastState;
        private bool _guidedStateSeeded;
        private bool _guidedWasted;
        private bool _guidedBusted;
        private int _guidedSaves;
        private string _guidedSaveName;
        private DateTime _guidedSaveStamp;
        private int _guidedSaveProbe;
        private bool _guidedTickLogged;

        /// <summary>Frames between checks of the save folder (~1 second at 30 fps).</summary>
        private const int SaveProbeFrames = 30;

        // Event counters.
        private int _gameTick;
        private int _drawLifecycle;
        private bool _shutdownCalled;
        private int _gameProcess;
        private int _draw;
        private int _drawHud;
        private int _processScripts;
        private int _wasted;
        private int _busted;
        private int _endScene;
        private int _present;

        // Per-frame allocation probe: measures the managed garbage of a steady-state frame
        // (SDK events + the HUD of the mods), started only after the checks are done so their
        // own strings do not pollute the sample.
        private const int AllocationWarmupFrames = 60;
        private const int AllocationSampleFrames = 120;

        /// <summary>
        /// Gate for the steady-state frame. 64 KB catches a gross regression (an array or a
        /// rebuilt string per event); the measured baseline is <b>3,176 B/frame</b> with six
        /// plugins. Override with <c>GTABRIDGE_SMOKE_MAX_ALLOC_KB</c> to tighten it on a fast
        /// machine or relax it on a debug build.
        /// </summary>
        private static readonly long AllocationBudgetBytes = ReadAllocationBudget();

        private static long ReadAllocationBudget()
        {
            string raw = Environment.GetEnvironmentVariable("GTABRIDGE_SMOKE_MAX_ALLOC_KB");
            int kb;
            if (!string.IsNullOrEmpty(raw) &&
                int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out kb) && kb > 0)
                return kb * 1024L;
            return 64L * 1024L;
        }

        private long _allocationStartBytes;
        private int _allocationWarmup;
        private int _allocationSample;
        private bool _allocationReported;

        public SmokePlugin(string[] cmdLine)
        {
            string mode = Environment.GetEnvironmentVariable("GTABRIDGE_SMOKE");
            _guided = string.Equals((mode ?? string.Empty).Trim(), "guided", StringComparison.OrdinalIgnoreCase);
            _autoRun = !_guided && IsTrue(mode);

            // The per-frame tick arrives through IPlugin.OnTick, which is the lifecycle the
            // loader wires (GameTicking is no longer subscribed by hand here). Counting from it
            // proves that route, not just the plugin base class.
            GameEvents.GameProcess += () => _gameProcess++;
            GameEvents.Draw += () => _draw++;
            GameEvents.DrawHud += () => _drawHud++;
            GameEvents.ProcessScripts += () => _processScripts++;
            GameEvents.Wasted += () => _wasted++;
            GameEvents.Busted += () => _busted++;

            D3D8Overlay.EndScene += OnEndScene;
            D3D8Overlay.Present += OnPresent;

            string overlay = !D3D8Overlay.RuntimeEnabled
                ? "desactivado (por defecto)"
                : D3D8Overlay.Installed ? "instalado" : "pendiente (hilo de instalacion)";

            Report(string.Format(
                "listo. auto={0} (GTABRIDGE_SMOKE=1) | guiado={1} (GTABRIDGE_SMOKE=guided) | F7 = {2} | D3D8: {3}",
                _autoRun, _guided, _guided ? "estado guiado" : "ejecutar ahora", overlay));

            if (_guided)
                StartGuided();
        }

        private void StartGuided()
        {
            GameEvents.RestartGame += OnGuidedRestart;
            GameEvents.MissionStart += OnGuidedMissionStart;
            GameEvents.MissionEnd += OnGuidedMissionEnd;
            GameEvents.Wasted += OnGuidedWasted;
            GameEvents.Busted += OnGuidedBusted;

            // Seed the stamp so the saves already on disk are not reported as new.
            string existing;
            _guidedSaveStamp = NewestSaveStamp(out existing);

            Report("=== modo guiado: haz estos pasos y mira el log ===");
            Report("  1. carga una partida (debe salir 'RestartGame')");
            Report("  2. guarda (se detecta el fichero GTAVCsf#.b) y vuelve a cargar (otro 'RestartGame')");
            Report("  3. si tu partida tiene cutscenes o misiones, entra y sal; si no, saltalo");
            Report("  4. deja que te maten o arresten (Wasted/Busted); con VCTrainer, estrellas y espera");
            Report("  F7 = estado acumulado; al salir se escribe el resumen");
        }

        private void OnGuidedRestart()
        {
            _guidedRestarts++;
            Report("guiado: RestartGame #" + _guidedRestarts + " (partida cargada o reiniciada)");
        }

        private void OnGuidedMissionStart()
        {
            _guidedMissionStarts++;
            Report("guiado: MissionStart #" + _guidedMissionStarts);
        }

        private void OnGuidedMissionEnd()
        {
            _guidedMissionEnds++;
            Report("guiado: MissionEnd #" + _guidedMissionEnds);
        }

        private void OnGuidedWasted()
        {
            _guidedWasted = true;
            Report("guiado: Wasted (estado " + GameEvents.PlayerState + ")");
        }

        private void OnGuidedBusted()
        {
            _guidedBusted = true;
            Report("guiado: Busted (estado " + GameEvents.PlayerState + ")");
        }

        private static bool IsTrue(string value)
        {
            if (string.IsNullOrEmpty(value))
                return false;

            value = value.Trim();
            return value == "1" ||
                   string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase);
        }

        private void OnEndScene(IntPtr device) { _endScene++; }
        private void OnPresent(IntPtr device) { _present++; }

        /// <summary>IPlugin: once per frame, from the <c>GameTicking</c> edge.</summary>
        public void OnTick()
        {
            _gameTick++;
            _frame++;

            if (_guided)
                SampleGuided();

            SampleAllocations();

            if (IsKeyJustPressed(Keys.F7))
            {
                if (_guided)
                    ReportGuidedStatus();
                else
                    Run();
            }

            if (!_autoRun || _reported || _samplingDone)
                return;

            // Only inside a loaded game: in the menu the player state and the world
            // pointers are not meaningful.
            if (!CPlayerInfo.Player1.IsPlaying)
                return;

            if (_frame < SamplingFrames)
                return;

            _samplingDone = true;
            Run();
        }

        /// <summary>IPlugin: once per frame, from <c>CHud::Draw</c> (above the HUD of the game).</summary>
        public void OnDraw()
        {
            _drawLifecycle++;
        }

        /// <summary>IPlugin: the game is shutting down.</summary>
        public void Shutdown()
        {
            _shutdownCalled = true;
            if (_guided)
                ReportGuidedStatus();
        }

        /// <summary>
        /// Guided mode: records the events a human exercises (cutscene transitions and the
        /// player state), so a bug report can say what was seen without turning this into a
        /// pass/fail suite.
        /// </summary>
        private void SampleGuided()
        {
            if (!_guidedTickLogged)
            {
                _guidedTickLogged = true;
                Report("guiado: ticks activos (el plugin recibe OnTick)");
            }

            bool cutscene = CCutsceneMgr.Running;
            if (cutscene != _guidedCutsceneRunning)
            {
                _guidedCutsceneRunning = cutscene;
                if (cutscene)
                {
                    _guidedCutsceneStarts++;
                    Report("guiado: cutscene empieza (#" + _guidedCutsceneStarts + ")");
                }
                else
                {
                    _guidedCutsceneEnds++;
                    Report("guiado: cutscene termina (#" + _guidedCutsceneEnds + ")");
                }
            }

            byte state = GameEvents.PlayerState;
            if (!_guidedStateSeeded)
            {
                _guidedStateSeeded = true;
                _guidedLastState = state;
            }
            else if (state != _guidedLastState)
            {
                _guidedLastState = state;
                Report("guiado: estado del jugador " + state + " (" + DescribePlayerState(state) + ")");
            }

            ProbeSaves();
        }

        /// <summary>
        /// Notices the save the player writes (CLEO, menu or a mod) by watching the mtime of
        /// <c>GTAVCsf#.b</c>. It never saves: the guided run only records evidence, so a
        /// stripped <c>main.scm</c> without cutscenes can still cover save/load.
        /// </summary>
        private void ProbeSaves()
        {
            if (++_guidedSaveProbe < SaveProbeFrames)
                return;
            _guidedSaveProbe = 0;

            string name;
            DateTime stamp = NewestSaveStamp(out name);
            if (stamp <= _guidedSaveStamp)
                return;

            _guidedSaveStamp = stamp;
            _guidedSaves++;
            _guidedSaveName = name;
            Report(string.Format(CultureInfo.InvariantCulture,
                "guiado: guardado escrito #{0} ({1}, {2:HH:mm:ss})",
                _guidedSaves, name ?? "?", stamp));
        }

        /// <summary>Newest <c>GTAVCsf#.b</c> in the VC save folder, or <see cref="DateTime.MinValue"/>.</summary>
        private static DateTime NewestSaveStamp(out string name)
        {
            name = null;
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    "GTA Vice City User Files");
                if (!Directory.Exists(dir))
                    return DateTime.MinValue;

                DateTime newest = DateTime.MinValue;
                foreach (string file in Directory.GetFiles(dir, "GTAVCsf*.b"))
                {
                    DateTime stamp = File.GetLastWriteTime(file);
                    if (stamp > newest)
                    {
                        newest = stamp;
                        name = Path.GetFileName(file);
                    }
                }
                return newest;
            }
            catch (Exception)
            {
                return DateTime.MinValue;
            }
        }

        private void ReportGuidedStatus()
        {
            Report(string.Format(CultureInfo.InvariantCulture,
                "guiado estado: RestartGame={0}, guardados={1} ({2}), misiones={3}/{4}, " +
                "cutscenes={5}/{6}, wasted={7}, busted={8}, frames={9}, playerState={10} ({11})",
                _guidedRestarts, _guidedSaves, _guidedSaveName ?? "-",
                _guidedMissionStarts, _guidedMissionEnds,
                _guidedCutsceneStarts, _guidedCutsceneEnds, _guidedWasted, _guidedBusted,
                _frame, GameEvents.PlayerState, DescribePlayerState(GameEvents.PlayerState)));
        }

        private static string DescribePlayerState(byte state)
        {
            switch (state)
            {
                case 0: return "jugando";
                case 1: return "wasted";
                case 2: return "busted";
                default: return "desconocido";
            }
        }

        // =====================================================================
        //  Checks
        // =====================================================================

        private void Run()
        {
            if (_reported)
                return;

            _reported = true;
            _failures = 0;

            Report("=== GTABridge.Smoke: verificacion en partida ===");
            CheckLifecycle();
            CheckEvents();
            CheckOverlay();
            CheckFacade();
            CheckMouse();
            CheckGameplayCatalog();
            CheckPhase2();
            CheckFamilies();
            CheckVehicles();
            CheckLinkedLists();
            CheckMessages();
            ReportManual();

            // The verdict waits for the allocation probe: it needs real frames after the checks,
            // and printing "SMOKE OK" first made people close the game before the number showed
            // up (the log ended right there, with the probe still pending). Saying it out loud
            // also explains the few seconds between the last check and the verdict.
            Report(string.Format(CultureInfo.InvariantCulture,
                "midiendo asignaciones: {0} frames de warmup + {1} de medida (no cierres el juego)...",
                AllocationWarmupFrames, AllocationSampleFrames));
        }

        private void ReportVerdict()
        {
            Report(_failures == 0
                ? "=== SMOKE OK ==="
                : "=== SMOKE FAIL: " + _failures + " comprobacion(es) ===");
        }

        /// <summary>
        /// The loader wires <see cref="IPlugin"/> (OnTick/OnDraw/Shutdown) for plugins that
        /// implement it. OnTick is the only per-frame source now, so these counters prove the
        /// lifecycle route and not the old hand-written subscription.
        /// </summary>
        private void CheckLifecycle()
        {
            Check("IPlugin.OnTick (via loader)", _gameTick > 0, _gameTick);
            Check("IPlugin.OnDraw (via loader)", _drawLifecycle > 0, _drawLifecycle);
            Report("IPlugin.Shutdown: se comprueba al salir del juego (" +
                   (_shutdownCalled ? "ya llamado" : "aun no") + ")");
        }

        /// <summary>
        /// The <see cref="Game"/> facade: the route a new mod takes. Everything must answer
        /// without throwing, and agree with the wrappers it delegates to.
        /// </summary>
        private void CheckFacade()
        {
            try
            {
                Check("Game.IsPlaying", Game.IsPlaying, 0);

                CPlayerPed player = Game.Player;
                Check("Game.Player no es null", player != null, 0);
                if (player == null)
                    return;

                Check("Game.Player.IsValid", player.IsValid, 0);
                Check("Game.Player.PositionOrZero", player.PositionOrZero != default(CVector), 0);
                Check("Game.Player.Money == CWorld.Players[0].Money",
                    player.Money == CPlayerInfo.Player1.Money, 0);
                Check("Game.Script == Scripting.Shared",
                    ReferenceEquals(Game.Script, Scripting.Shared), 0);
                Check("Game.World.PlayerPosition == ped.pos",
                    Game.World.PlayerPosition == player.Placement.pos, 0);

                // Keyboard through the facade (the state is live, so only "does not throw").
                Game.Input.IsKeyDown(Keys.F7);
                Report("Game.Input: consulta de teclado sin excepcion");

                // Ground height under the player: the same route the trainer uses.
                CVector pos = player.Placement.pos;
                float ground = Game.World.FindGroundZ(pos.X, pos.Y);
                Report(string.Format(CultureInfo.InvariantCulture,
                    "Game.World.FindGroundZ({0:F1}, {1:F1}) = {2:F1}", pos.X, pos.Y, ground));

                // Vehicle accessors only when the player is actually inside one.
                CVehicle vehicle = player.Vehicle;
                if (vehicle == null)
                {
                    Report("Game.Player.Vehicle: null (el jugador va a pie, es lo esperado)");
                }
                else
                {
                    Check("Game.Player.Vehicle válido", vehicle.IsValid, 0);
                    Check("CVehicle.Driver es el jugador",
                        ReferenceEquals(vehicle.Driver, null) == false &&
                        vehicle.Driver.BaseAddress == player.BaseAddress, 0);
                    Report(string.Format(CultureInfo.InvariantCulture,
                        "vehiculo: salud={0:F0} color={1}/{2} pasajeros={3}",
                        vehicle.Health, vehicle.PrimaryColor, vehicle.SecondaryColor, vehicle.NumPassengers));
                }

                // Radar: create and clear a blip at the player position.
                int blip = Game.Radar.AddCoordBlip(pos);
                Check("Game.Radar.AddCoordBlip", blip >= 0, 0);
                if (blip >= 0)
                    Game.Radar.RemoveBlip(blip);
            }
            catch (Exception ex)
            {
                Check("Game facade lanzo " + ex.GetType().Name, false, 0);
            }
        }

        /// <summary>
        /// Fase 3: the mouse facade is read-only (position/delta/buttons) and the cursor and
        /// <see cref="UiMode"/> requests go back to where they were. Everything here runs in
        /// gameplay, so <see cref="UiMode.Begin"/> must be active (not inert).
        /// </summary>
        private void CheckMouse()
        {
            try
            {
                CVector2D position = Game.Mouse.Position;
                Check("Game.Mouse.Position no NaN",
                    !float.IsNaN(position.X) && !float.IsNaN(position.Y), 0);

                bool before = Game.Mouse.Visible;
                Game.Mouse.Visible = true;
                Check("Game.Mouse.Visible = true", Game.Mouse.Visible, 0);
                Game.Mouse.Visible = before;
                Check("Game.Mouse.Visible restaurado", Game.Mouse.Visible == before, 0);

                Report(string.Format(CultureInfo.InvariantCulture,
                    "Game.Mouse: pos=({0:F0},{1:F0}) delta=({2:F0},{3:F0}) L/R/M={4}/{5}/{6}",
                    position.X, position.Y, Game.Mouse.Delta.X, Game.Mouse.Delta.Y,
                    Game.Mouse.IsDown(MouseButton.Left),
                    Game.Mouse.IsDown(MouseButton.Right),
                    Game.Mouse.IsDown(MouseButton.Middle)));

                using (UiMode.Begin())
                {
                    Check("UiMode.IsActive en partida", UiMode.IsActive, 0);
                    Check("UiMode.Depth >= 1", UiMode.Depth >= 1, 0);
                }

                Check("UiMode.IsActive tras Dispose", !UiMode.IsActive, 0);
            }
            catch (Exception ex)
            {
                Check("Game.Mouse lanzo " + ex.GetType().Name + ": " + ex.Message, false, 0);
            }
        }

        /// <summary>
        /// Fase 0 del catálogo: comprueba en partida que los nombres generados resuelven y que
        /// <see cref="Native"/> ejecuta opcodes por nombre. No crea entidades, así que no deja
        /// nada que limpiar.
        /// </summary>
        private void CheckGameplayCatalog()
        {
            try
            {
                Check("Model.Male01 resuelve a ped", Model.Male01.IsPed, 0);
                Check("Model.Infernus resuelve a vehículo", Model.Infernus.IsVehicle, 0);
                Check("WeaponModel.M4 resuelve", WeaponModel.M4.IsValid, 0);
                Check("ObjectModel.Money resuelve", ObjectModel.Money.IsValid, 0);
                Check("ZoneKey.Street3", ZoneKey.Street3.Key == "street3", 0);
                Check("GxtKey.M_PASS", GxtKey.M_PASS.Key == "M_PASS", 0);
                Check("Native conoce SET_PLAYER_HEALTH", Native.Exists("SET_PLAYER_HEALTH"), 0);

                CVector pos = Game.Player.PositionOrZero;
                NativeResult coords = Native.Run("GET_PLAYER_COORDINATES", 0);
                Check("Native.Run GET_PLAYER_COORDINATES",
                    Math.Abs(coords.GetFloat(0) - pos.X) < 1f &&
                    Math.Abs(coords.GetFloat(1) - pos.Y) < 1f &&
                    Math.Abs(coords.GetFloat(2) - pos.Z) < 1f, 0);

                // Fase 1: wrappers generados de solo lectura. No crean nada, así que el smoke
                // sigue sin dejar estado que limpiar (lo que crea y borra es la demo).
                CVector typedCoords = Player.Local.GetCoordinates();
                Check("Player.GetCoordinates generado",
                    Math.Abs(typedCoords.X - pos.X) < 1f && Math.Abs(typedCoords.Y - pos.Y) < 1f, 0);
                Check("Player.GetHeading generado", Player.Local.GetHeading() >= 0f, 0);
                Check("GameRules.IsPcVersion", GameRules.IsPcVersion(), 0);
                Report("GameRules idioma: FR=" + GameRules.IsFrench() + ", DE=" + GameRules.IsGerman() +
                    ", AU=" + GameRules.IsAustralian());
                Report("GameRules coleccionables=" + GameRules.GetCollectablesCollected() +
                    ", medición en metros=" + GameRules.AreMeasurementsInMeters());
                Report("Pad.GetControllerMode=" + Pad.GetControllerMode());
                Report("Camera.IsPointOnScreen=" +
                    Camera.IsPointOnScreen(pos.X, pos.Y, pos.Z, 2f));

                // La condición puede ser true o false según dónde esté el jugador; lo que se
                // valida es que el opcode se ejecute y devuelva un bool sin AV. Tiene que ser
                // NavZoneKey (navig.zon): un ZoneKey de info.zon cae en AV.
                Native.Check("IS_PLAYER_IN_ZONE", 0, NavZoneKey.Beach1);
                Report("Native.Check IS_PLAYER_IN_ZONE ejecutado");
            }
            catch (Exception ex)
            {
                Check("catálogo Gameplay lanzó " + ex.GetType().Name + ": " + ex.Message, false, 0);
            }
        }

        /// <summary>
        /// Fase 2: clases y extras nuevos. Solo lecturas y consultas de pool, para que el smoke
        /// siga sin dejar estado que limpiar; lo que crea y borra lo prueba la demo interactiva.
        /// </summary>
        private void CheckPhase2()
        {
            try
            {
                CVector pos = Game.Player.PositionOrZero;

                Report("Cutscene: running=" + Cutscene.Running +
                    " time=" + Cutscene.TimeMilliseconds +
                    " finished=" + Cutscene.HasFinished() +
                    " skipped=" + Cutscene.WasSkipped());

                Report("Camera.IsWidescreen=" + Camera.IsWidescreen);

                string infernusName = Streaming.GetNameOfVehicleModel(Model.Infernus);
                Check("Streaming.GetNameOfVehicleModel(infernus)",
                    !string.IsNullOrEmpty(infernusName), 0);
                Report("nombre de infernus='" + infernusName + "'");

                Model m4Model = Weapon.GetModel(WeaponType.M4);
                Check("Weapon.GetModel(M4) resuelve", m4Model.IsValid, 0);
                Check("Weapon.GetTypeForModel(M4) vuelve a M4",
                    Weapon.GetTypeForModel(m4Model) == WeaponType.M4, 0);
                Report("M4 model=#" + m4Model.Id + " slot=" + Weapon.GetSlot(WeaponType.M4));

                Report("Weather actual=" + World.CurrentWeather);

                Ped nearPed = World.RandomCharInSphere(pos, 40f);
                Car nearCar = World.RandomCarInSphere(pos, 40f);
                MapObject nearObject = World.RandomObjectInSphere(pos, 40f);
                Report("World.Random*InSphere(40): ped=" + nearPed + " car=" + nearCar +
                    " object=" + nearObject);
            }
            catch (Exception ex)
            {
                Check("Fase 2 lanzó " + ex.GetType().Name + ": " + ex.Message, false, 0);
            }
        }

        /// <summary>
        /// Smoke por familia (Fase 4, §6.2): crear, leer, modificar y borrar con cada familia
        /// que tiene entidad. Todo vive dentro de un <see cref="MissionScope"/>, asi que la
        /// limpieza es la misma que usa un mod: si una familia deja basura, el scope lo delata.
        /// Los comandos que se ejercitan se anuncian con <c>verified-candidate</c>; pasan a
        /// <c>Verified</c> en <c>coverage.json</c> cuando hay un log (spec/verified.json).
        /// </summary>
        private void CheckFamilies()
        {
            Report("familias: crear / leer / modificar / borrar (MissionScope)");

            if (Game.Player == null)
            {
                Report("familias: sin jugador, se omite la pasada");
                return;
            }

            var requested = new List<Model>();
            CVector origin = Game.Player.PositionOrZero;
            CVector forward = HorizontalForward();
            int step = 0;

            bool ready = Stream(Model.Male01, requested);
            ready &= Stream(WeaponModel.M4, requested);
            ready &= Stream(Model.Infernus, requested);
            ready &= Stream(ObjectModel.Barrel1, requested);
            if (!ready)
            {
                Report("familias: falta un modelo, se omite la pasada");
                ReleaseModels(requested);
                return;
            }

            Ped ped = default(Ped);
            Car car = default(Car);
            MapObject mapObject = default(MapObject);
            Blip blip = default(Blip);
            Sphere sphere = default(Sphere);
            Pickup pickup = default(Pickup);
            ScriptFire fire = default(ScriptFire);
            int tracked = 0;

            try
            {
                using (MissionScope scope = MissionScope.Begin("smoke families"))
                {
                    Family("Ped", () =>
                    {
                        ped = Ped.Create(Model.Male01, Spot(origin, forward, ++step), 0f);
                        Check("Ped.Create", ped.Exists, 0);
                        if (!ped.Exists)
                            return;

                        CVector coordinates = ped.GetCoordinates();
                        Check("Ped.GetCoordinates", Distance2D(coordinates, origin) < 50f, 0);
                        ped.SetHealth(150);
                        int health = ped.GetHealth();
                        Check("Ped.GetHealth (modificar)", health == 150, health);
                        Check("Ped.GetOffsetInWorldCoords",
                            Distance2D(ped.GetOffsetInWorldCoords(0f, 0f, 0f), coordinates) < 5f, 0);
                        ped.GiveWeapon(WeaponType.M4, 100);
                        Check("Ped.GiveWeapon(M4)",
                            (int)ped.CurrentWeapon == (int)eWeaponType.WEAPONTYPE_M4,
                            (int)ped.CurrentWeapon);
                        Check("Ped.DoesExist", Ped.DoesExist(ped.Handle), 0);
                        VerifiedCandidate("CREATE_CHAR", "Ped.Create");
                        VerifiedCandidate("GET_CHAR_COORDINATES", "Ped.GetCoordinates");
                        VerifiedCandidate("GET_CHAR_HEALTH", "Ped.GetHealth");
                        VerifiedCandidate("SET_CHAR_HEALTH", "Ped.SetHealth");
                        VerifiedCandidate("GET_OFFSET_FROM_CHAR_IN_WORLD_COORDS",
                            "Ped.GetOffsetInWorldCoords");
                        VerifiedCandidate("GIVE_WEAPON_TO_CHAR", "Ped.GiveWeapon");
                        VerifiedCandidate("DOES_CHAR_EXIST", "Ped.DoesExist");
                    });

                    Family("Car", () =>
                    {
                        car = Car.Create(Model.Infernus, Spot(origin, forward, ++step), 0f);
                        Check("Car.Create", car.Exists, 0);
                        if (!car.Exists)
                            return;

                        Check("Car.GetCoordinates",
                            Distance2D(car.GetCoordinates(), origin) < 50f, 0);
                        car.SetHealth(500f);
                        int carHealth = car.GetHealth();
                        Check("Car.GetHealth (modificar)", carHealth == 500, carHealth);
                        car.SetColors(1, 1);
                        int color1, color2;
                        car.GetColors(out color1, out color2);
                        Check("Car.GetColors", color1 == 1 && color2 == 1, 0);
                        VerifiedCandidate("CREATE_CAR", "Car.Create");
                        VerifiedCandidate("GET_CAR_COORDINATES", "Car.GetCoordinates");
                        VerifiedCandidate("GET_CAR_HEALTH", "Car.GetHealth");
                        VerifiedCandidate("SET_CAR_HEALTH", "Car.SetHealth");
                        VerifiedCandidate("CHANGE_CAR_COLOUR", "Car.SetColors");
                        VerifiedCandidate("GET_CAR_COLOURS", "Car.GetColors");
                    });

                    Family("MapObject", () =>
                    {
                        mapObject = MapObject.Create(ObjectModel.Barrel1,
                            Spot(origin, forward, ++step), 0f);
                        Check("MapObject.Create", mapObject.Exists, 0);
                        if (!mapObject.Exists)
                            return;

                        Check("MapObject.GetCoordinates",
                            Distance2D(mapObject.GetCoordinates(), origin) < 50f, 0);
                        float heading = mapObject.GetHeading();
                        mapObject.SetHeading(heading + 90f);
                        Check("MapObject.GetHeading/SetHeading (modificar)",
                            Math.Abs(mapObject.GetHeading() - (heading + 90f)) < 1f, 0);
                        Check("MapObject.DoesExist",
                            MapObject.DoesExist(mapObject.Handle), 0);
                        VerifiedCandidate("CREATE_OBJECT", "MapObject.Create");
                        VerifiedCandidate("GET_OBJECT_COORDINATES", "MapObject.GetCoordinates");
                        VerifiedCandidate("GET_OBJECT_HEADING", "MapObject.GetHeading");
                        VerifiedCandidate("SET_OBJECT_HEADING", "MapObject.SetHeading");
                        VerifiedCandidate("DOES_OBJECT_EXIST", "MapObject.DoesExist");
                    });

                    Family("Blip", () =>
                    {
                        CVector position = ped.Exists ? ped.Position : origin;
                        blip = Blip.AddForCoord(position.X, position.Y, position.Z);
                        Check("Blip.AddForCoord", blip.Exists, 0);
                        if (!blip.Exists)
                            return;

                        blip.ChangeColor(BlipColor.Cyan);
                        Check("Blip.ChangeColor (modificar)", blip.Color == BlipColor.Cyan, 0);
                        VerifiedCandidate("ADD_BLIP_FOR_COORD", "Blip.AddForCoord");
                        VerifiedCandidate("CHANGE_BLIP_COLOUR", "Blip.ChangeColor");
                        VerifiedCandidate("REMOVE_BLIP", "MissionScope (blip)");
                    });

                    Family("Sphere", () =>
                    {
                        sphere = Sphere.Create(Spot(origin, forward, ++step), 1f);
                        Check("Sphere.Create", sphere.Exists, 0);
                        VerifiedCandidate("ADD_SPHERE", "Sphere.Create");
                        VerifiedCandidate("REMOVE_SPHERE", "MissionScope (sphere)");
                    });

                    Family("Pickup", () =>
                    {
                        pickup = Pickup.CreateMoney(100, Spot(origin, forward, ++step));
                        Check("Pickup.CreateMoney", pickup.Exists, 0);
                        if (!pickup.Exists)
                            return;

                        Check("Pickup.HasBeenCollected == false", !pickup.HasBeenCollected, 0);
                        VerifiedCandidate("CREATE_MONEY_PICKUP", "Pickup.CreateMoney");
                        VerifiedCandidate("REMOVE_PICKUP", "MissionScope (pickup)");
                    });

                    Family("ScriptFire", () =>
                    {
                        fire = World.CreateFire(Spot(origin, forward, ++step));
                        Check("World.CreateFire", fire.Exists, 0);
                        if (!fire.Exists)
                            return;

                        Check("ScriptFire.IsExtinguished == false", !fire.IsExtinguished, 0);
                        VerifiedCandidate("START_SCRIPT_FIRE", "World.CreateFire");
                        VerifiedCandidate("REMOVE_SCRIPT_FIRE", "MissionScope (fire)");
                    });

                    Family("Text", () =>
                    {
                        Text.UseCommands(true);
                        Text.Print(GxtKey.M_PASS, 1000, 0);
                        Text.Display(0.1f, 0.1f, GxtKey.M_PASS);
                        Text.DisplayWithNumber(0.1f, 0.3f, GxtKey.M_PASS, 1);
                        Text.PrintWithNumber(GxtKey.M_PASS, 1, 1000, 0);
                        Text.ClearPrints();
                        Text.UseCommands(false);
                        Check("Text (UseCommands/Print/Display/ClearPrints)", true, 0);
                        VerifiedCandidate("USE_TEXT_COMMANDS", "Text.UseCommands");
                        VerifiedCandidate("PRINT", "Text.Print(GxtKey)");
                        VerifiedCandidate("DISPLAY_TEXT", "Text.Display");
                        VerifiedCandidate("DISPLAY_TEXT_WITH_NUMBER", "Text.DisplayWithNumber");
                        VerifiedCandidate("CLEAR_PRINTS", "Text.ClearPrints");
                    });

                    Family("Hud", () =>
                    {
                        Hud.ShowTimer(1, false);
                        Hud.HideTimer(1);
                        Check("Hud.ShowTimer/HideTimer", true, 0);
                        VerifiedCandidate("DISPLAY_ONSCREEN_TIMER", "Hud.ShowTimer");
                        VerifiedCandidate("CLEAR_ONSCREEN_TIMER", "Hud.HideTimer");
                    });

                    Family("Clock", () =>
                    {
                        int hours, minutes;
                        Clock.GetTimeOfDay(out hours, out minutes);
                        Clock.SetTimeOfDay(hours, minutes);
                        Check("Clock.GetTimeOfDay/SetTimeOfDay",
                            hours >= 0 && hours < 24 && minutes >= 0 && minutes < 60, 0);
                        VerifiedCandidate("GET_TIME_OF_DAY", "Clock.GetTimeOfDay");
                        VerifiedCandidate("SET_TIME_OF_DAY", "Clock.SetTimeOfDay");
                    });

                    tracked = scope.EntityCount;
                    Check("MissionScope registra las familias", tracked >= 7, tracked);
                }

                // El scope borra peds, coches, objetos y blips en el acto; esferas, pickups
                // y fuegos no tienen opcode de "existe" y se validan por el recuento del scope.
                Check("familia Ped borrada por el scope", !ped.Exists, 0);
                Check("familia Car borrada por el scope", !car.Exists, 0);
                Check("familia MapObject borrada por el scope", !mapObject.Exists, 0);
                // Blip.Exists se protege con _createdFrame + 1 (el radar aun no ha procesado
                // el alta en el mismo frame), asi que aqui solo se comprueba que el scope lo
                // registro; el Remove lo hace MissionScope.
                Report("familia Blip: el scope pidio Remove (Exists se estabiliza al frame siguiente)");
            }
            catch (Exception ex)
            {
                Check("familias lanzaron " + ex.GetType().Name + ": " + ex.Message, false, 0);
            }
            finally
            {
                ReleaseModels(requested);
            }
        }

        /// <summary>Runs one family check; a managed failure does not hide the rest.</summary>
        private void Family(string name, Action check)
        {
            try
            {
                check();
            }
            catch (Exception ex)
            {
                Check("familia " + name + " lanzo " + ex.GetType().Name + ": " + ex.Message,
                    false, 0);
            }
        }

        /// <summary>
        /// Leaves a line the maintainer can turn into <c>Verified</c> after seeing the log. It is
        /// not a claim by itself: the evidence is the run + the log, not this line.
        /// </summary>
        private void VerifiedCandidate(string sanny, string csharp)
        {
            Report("verified-candidate: " + sanny + " (" + csharp + ")");
        }

        private bool Stream(Model model, List<Model> requested)
        {
            if (!model.IsValid)
            {
                Report("familia: modelo invalido " + model);
                return false;
            }

            if (Streaming.HasModelLoaded(model))
                return true;

            Streaming.RequestModel(model);
            Streaming.Pump();
            if (!Streaming.HasModelLoaded(model))
            {
                Report("familia: no se cargo el modelo " + model);
                return false;
            }

            requested.Add(model);
            return true;
        }

        private static void ReleaseModels(List<Model> requested)
        {
            if (!Game.IsPlaying)
                return;

            for (int i = 0; i < requested.Count; i++)
                Streaming.ReleaseModel(requested[i]);
        }

        /// <summary>Unit vector of the player's facing on the XY plane.</summary>
        private static CVector HorizontalForward()
        {
            CVector at = Game.Player.Placement.at;
            float length = (float)Math.Sqrt((double)at.X * at.X + (double)at.Y * at.Y);
            if (length < 0.0001f)
                return new CVector(0f, 1f, 0f);

            return new CVector(at.X / length, at.Y / length, 0f);
        }

        private static CVector Spot(CVector origin, CVector forward, int step)
        {
            float distance = 2f * step;
            return origin + new CVector(forward.X * distance, forward.Y * distance, 0.5f);
        }

        private static float Distance2D(CVector a, CVector b)
        {
            float x = a.X - b.X;
            float y = a.Y - b.Y;
            return (float)Math.Sqrt((double)x * x + (double)y * y);
        }

        private void CheckEvents()
        {            Check("GameEvents.GameProcess", _gameProcess > 0, _gameProcess);
            Check("GameEvents.Draw", _draw > 0, _draw);
            Check("GameEvents.DrawHud", _drawHud > 0, _drawHud);
            Check("GameEvents.ProcessScripts", _processScripts > 0, _processScripts);
            Report(string.Format("Wasted={0} Busted={1} (0 es lo esperado en una partida sana)",
                _wasted, _busted));
        }

        private void CheckOverlay()
        {
            bool enabled = D3D8Overlay.RuntimeEnabled;
            bool installed = D3D8Overlay.Installed;

            if (!enabled)
            {
                Report("D3D8Overlay: desactivado por defecto " +
                    "(GTABRIDGE_D3D8_OVERLAY=1 o d3d8_overlay.on para activarlo)");
                return;
            }

            Check("D3D8Overlay instalado", installed, 0);
            Check("EndScene por frame", _endScene > 0, _endScene);
            Check("Present por frame", _present > 0, _present);
            Report("D3D8Overlay: " + D3D8Overlay.Describe());
        }

        private void CheckVehicles()
        {
            for (int i = 0; i < VehicleModels.Length; i++)
                CheckVehicleClass(VehicleModels[i], CVehicle.Create, VehicleExpected[i], 1);

            CheckFacadeVehicleSpawn();

            Report("CTrain: Vice City no tiene modelos de tren en los .ide (omitido)");
        }

        /// <summary>
        /// Runs the facade path end to end: <see cref="Game.SpawnVehicle(string, bool, float)"/>
        /// (model request + correct subclass + colour + add) and <see cref="Game.Hud"/>.
        /// </summary>
        private void CheckFacadeVehicleSpawn()
        {
            CVehicle car = Game.SpawnVehicle(Model.Infernus);
            Check("Game.SpawnVehicle(Model.Infernus) -> CAutomobile",
                car != null && car.GetType() == typeof(CAutomobile), 0);
            ReleaseVehicle(car);

            CVehicle bike = Game.SpawnVehicle(Model.Pcj600);
            Check("Game.SpawnVehicle(Model.Pcj600) -> CBike",
                bike != null && bike.GetType() == typeof(CBike), 0);
            ReleaseVehicle(bike);

            Check("Game.SpawnVehicle('no-existe') devuelve null",
                Game.SpawnVehicle("no-existe") == null, 0);

            Check("Game.Hud.Measure('SMOKE') > 0", Game.Hud.Measure("SMOKE") > 0f, 0);
        }

        /// <summary>
        /// Deletes a vehicle the smoke created and returns its pool slot. <see cref="CWorld.Remove"/>
        /// alone leaves the slot occupied and gta-vc.exe AVs on exit (§5.31); <see cref="CVehicle.Delete"/>
        /// goes through <c>DELETE_CAR</c>, which is the game's own path.
        /// </summary>
        private void ReleaseVehicle(CVehicle vehicle)
        {
            if (vehicle == null)
                return;

            try
            {
                // Rule 13: leave the address before the native delete, so an AV names it.
                Diagnostics.Breadcrumb("smoke: CVehicle.Delete @0x" +
                    vehicle.BaseAddress.ToString("X"));
                vehicle.Delete();
            }
            catch (Exception ex)
            {
                Check("borrar vehiculo", false, 0);
                Report("borrar vehiculo lanzo " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        /// <summary>
        /// Streams <paramref name="model"/>, creates it with <paramref name="create"/>, checks the
        /// resulting subclass and deletes it through <c>DELETE_CAR</c> (the pool slot is freed).
        /// </summary>
        private void CheckVehicleClass(string model, Func<int, byte, CVehicle> create,
            string expected, byte createdBy)
        {
            CVehicle vehicle = null;
            try
            {
                int id;
                CBaseModelInfo info = CModelInfo.GetModelInfo(model, out id);

                if (info == null || !CModelInfo.IsVehicleModel(id))
                {
                    Check("modelo '" + model + "' resuelve", false, 0);
                    return;
                }

                CStreaming.RequestModel(id, StreamingFlags.PriorityRequest);
                CStreaming.LoadAllRequestedModels(false);

                if (CStreaming.GetInfoForModel(id).LoadState != StreamingLoadState.Loaded)
                {
                    Report("vehiculo '" + model + "' (#" + id + "): aun cargando, se omite");
                    return;
                }

                // Marca ANTES de entrar en el ctor nativo: si vuelve a haber una AV, el
                // ultimo breadcrumb dice exactamente que modelo la provoca (regla 13).
                Diagnostics.Breadcrumb("smoke: creando " + model + " (#" + id + ") como " + expected);
                Report("creando '" + model + "' (#" + id + ") como " + expected + "...");

                vehicle = create(id, createdBy);
                if (vehicle == null || vehicle.BaseAddress == 0)
                {
                    Check("crear '" + model + "'", false, 0);
                    return;
                }

                vehicle.State = 4; // abandonado por el jugador

                string actual = vehicle.GetType().Name;
                Check("crear '" + model + "' (#" + id + ") -> " + actual, actual == expected, 0);

                // El tipo del .ide no dice si vuela: lo dice el handling.
                if (model == "maverick")
                {
                    Check("maverick: GetVehicleAppearance() == HELI",
                        vehicle.GetVehicleAppearance() == eVehicleAppearance.VEHICLE_APPEARANCE_HELI, 0);
                }
            }
            catch (Exception ex)
            {
                Check("crear '" + model + "' lanzo " + ex.GetType().Name, false, 0);
            }
            finally
            {
                // DELETE_CAR lo saca del mundo y devuelve el slot a la pool. Antes solo se
                // hacia CWorld.Remove: el slot quedaba ocupado y gta-vc.exe daba AV al salir
                // (§5.31 de docs/gameplay-implementacion.md).
                ReleaseVehicle(vehicle);
            }
        }

        /// <summary>
        /// Linked lists of the game: traverses a real sector through <see cref="CPtrList.Nodes"/>
        /// (pointer validation + cycle detection per node) and the active script list through
        /// <see cref="CTheScripts.ActiveScripts"/>. A corrupt node would otherwise be a native
        /// access violation, which .NET Framework 4 cannot catch (rule 13).
        /// </summary>
        private void CheckLinkedLists()
        {
            try
            {
                CPlayerPed player = Game.Player;
                if (player == null)
                {
                    Report("listas enlazadas: sin jugador, omitido");
                    return;
                }

                CVector pos = player.Placement.pos;
                CSector sector = CWorld.GetSectorForCoors(pos.X, pos.Y);

                string[] names =
                {
                    "building", "buildingOverlap", "object", "objectOverlap",
                    "vehicle", "vehicleOverlap", "ped", "pedOverlap", "dummy", "dummyOverlap",
                };
                CPtrList[] lists =
                {
                    sector.BuildingList, sector.BuildingOverlapList,
                    sector.ObjectList, sector.ObjectOverlapList,
                    sector.VehicleList, sector.VehicleOverlapList,
                    sector.PedList, sector.PedOverlapList,
                    sector.DummyList, sector.DummyOverlapList,
                };

                int total = 0;
                int badTargets = 0;
                for (int i = 0; i < lists.Length; i++)
                {
                    int count = 0;
                    foreach (CPtrNode node in lists[i].Nodes())
                    {
                        count++;
                        IntPtr target = node.m_pVoid;
                        // Every sector list holds CEntity subclasses (vtable at +0).
                        if (target != IntPtr.Zero && !Memory.IsValidObject(target.ToInt32()))
                            badTargets++;
                    }

                    total += count;
                    if (count > 0)
                        Report("sector '" + names[i] + "': " + count + " nodo(s)");
                }

                Check("CWorld: el sector del jugador tiene nodos", total > 0, total);
                Check("CPtrList: m_pVoid de todos los nodos es valido", badTargets == 0, 0);

                int scripts = 0;
                int badScripts = 0;
                foreach (CRunningScript script in CTheScripts.ActiveScripts())
                {
                    if (!script.IsValid)
                        badScripts++;
                    scripts++;
                }

                Check("CRunningScript: todos los activos son legibles", badScripts == 0, 0);
                Check("CTheScripts.ActiveScriptCount coincide con el recorrido",
                    CTheScripts.ActiveScriptCount == scripts, scripts);
                Report("scripts activos: " + scripts);
            }
            catch (Exception ex)
            {
                Check("listas enlazadas lanzaron " + ex.GetType().Name, false, 0);
            }
        }

        /// <summary>
        /// <see cref="CMessages"/>: the native functions keep the pointer they receive
        /// (rule 10). These checks exercise the string utilities and prove that
        /// <c>AddBigMessage</c>/<c>AddMessage</c> really store the persistent buffer we pin
        /// instead of a temporary .NET string pointer.
        /// </summary>
        private void CheckMessages()
        {
            try
            {
                short length = CMessages.GetWideStringLength("GTABridge");
                Check("CMessages.GetWideStringLength('GTABridge') == 6", length == 6, length);

                Check("CMessages.WideStringCompare(cadenas iguales)",
                    CMessages.WideStringCompare("GTABridge", "GTABridge", 6), 0);
                Check("CMessages.WideStringCompare(cadenas distintas)",
                    !CMessages.WideStringCompare("GTABridge", "GTAXDK", 6), 0);

                // lengthToCopy is the destination buffer size: the native version keeps at most
                // lengthToCopy - 1 chars and NUL-terminates (same convention as the game's own
                // call sites, which pass the buffer capacity).
                Check("CMessages.WideStringCopy('Vice City', 5) == 'Vice'",
                    CMessages.WideStringCopy("Vice City", 5) == "Vice", 0);
                Check("CMessages.WideStringCopy('Vice City', 4) == 'Vic' (deja hueco al NUL)",
                    CMessages.WideStringCopy("Vice City", 4) == "Vic", 0);

                // AddBigMessage stores the pointer at 0x861010 + style*0xB0 and reads it at
                // render time. If it kept a .NET temporary the game would crash there.
                const string big = "GTABridge BIG MESSAGE";
                CMessages.AddBigMessage(big, 4000, 0);
                int bigPtr = Memory.ReadInt32(0x861010);
                bool bigOk = Memory.IsReadable(bigPtr, sizeof(char))
                    && Memory.ReadUnicodeString((IntPtr)bigPtr) == big;
                Check("CMessages.AddBigMessage conserva nuestro buffer", bigOk, 0);

                // AddMessage stores the pointer in one of the 8 slots at 0x9458D0. Clear
                // them first so the first free slot always exists.
                const string small = "GTABridge SMALL MESSAGE";
                CMessages.ClearSmallMessagesOnly();
                CMessages.AddMessage(small, 4000, 0);
                bool smallOk = false;
                for (int i = 0; i < 8; i++)
                {
                    int ptr = Memory.ReadInt32(0x9458D0 + i * 0x2C);
                    if (Memory.IsReadable(ptr, sizeof(char))
                        && Memory.ReadUnicodeString((IntPtr)ptr) == small)
                    {
                        smallOk = true;
                        break;
                    }
                }
                Check("CMessages.AddMessage conserva nuestro buffer", smallOk, 0);

                CMessages.ClearAllMessagesDisplayedByGame();
            }
            catch (Exception ex)
            {
                Check("CMessages lanzo " + ex.GetType().Name, false, 0);
            }
        }

        /// <summary>
        /// Measures the managed allocations of a steady-state frame. It starts after the checks
        /// (so their strings are not counted) and skips a warmup, so the number is what a
        /// gameplay frame really costs: the SDK event dispatch has to be 0 bytes and anything
        /// left comes from the HUD of the loaded mods.
        /// </summary>
        private void SampleAllocations()
        {
            if (!_reported || _allocationReported)
                return;

            if (_allocationSample == 0)
            {
                if (++_allocationWarmup < AllocationWarmupFrames)
                    return;
                _allocationStartBytes = GC.GetAllocatedBytesForCurrentThread();
            }

            if (++_allocationSample < AllocationSampleFrames)
                return;

            _allocationReported = true;
            long total = GC.GetAllocatedBytesForCurrentThread() - _allocationStartBytes;
            double perFrame = total / (double)AllocationSampleFrames;

            Report(string.Format(CultureInfo.InvariantCulture,
                "asignaciones en juego: {0} B en {1} frames ({2:F1} B/frame, ~{3:F1} KB/s a 30 fps)",
                total, AllocationSampleFrames, perFrame, perFrame * 30.0 / 1024.0));

            long budgetKb = AllocationBudgetBytes / 1024;
            Report(string.Format(CultureInfo.InvariantCulture,
                "presupuesto: {0} KB/frame (baseline historico: 3176 B/frame con 6 plugins)",
                budgetKb));

            // A gross regression (a per-frame array or a rebuilt string per event) shows up
            // here as tens of KB per frame; the HUD of the mods is far below this gate.
            Check("asignaciones por frame < " + budgetKb + " KB",
                perFrame < AllocationBudgetBytes, (int)perFrame);

            // The run is only over once the probe reported, so the verdict is the last line.
            ReportVerdict();
        }

        /// <summary>
        /// Things that would destroy state if automated (they overwrite a save slot or need a
        /// mission) are listed so a human runs them once in the acceptance pass.
        /// </summary>
        private void ReportManual()
        {
            Report("manual (no automatizable sin tocar la partida del jugador):");
            Report("  - guardar y cargar partida (C_PcSave.SaveSlot, GenericGameStorage)");
            Report("  - entrar y salir de una cutscene (CCutsceneMgr)");
            Report("  - Wasted/Busted (CWorld.Players[0].m_nPlayerState)");
        }

        // =====================================================================
        //  Helpers
        // =====================================================================

        private void Check(string what, bool ok, int value)
        {
            if (ok)
            {
                Report(string.Format("  ok   {0}{1}", what,
                    value > 0 ? " (" + value + ")" : string.Empty));
                return;
            }

            _failures++;
            Report("  FAIL " + what);
        }

        private static void Report(string message)
        {
            Diagnostics.Info("[SMOKE] " + message);
            Console.WriteLine("[SMOKE] " + message);
        }
    }
}
