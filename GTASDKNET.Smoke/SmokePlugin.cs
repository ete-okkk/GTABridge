using System;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

namespace GTASDKNET.Smoke
{
    /// <summary>
    /// In-game verification of everything that cannot be tested outside gta-vc.exe:
    /// real entities, per-frame events and the Direct3D 8 overlay.
    ///
    /// <para>
    /// Every check writes a line to the SDK log and to the console, and the run ends with
    /// <c>SMOKE OK</c> or <c>SMOKE FAIL: N</c>. It is the counter-part of
    /// <c>GTASDKNET.Tests</c>: layouts and encodings are checked there, this only covers
    /// the routes that need the game running.
    /// </para>
    /// <para>
    /// <b>Activation</b>: <c>GTASDK_SMOKE=1</c> runs it automatically a few seconds after
    /// the player starts; <c>F7</c> runs it on demand. Without either it stays idle.
    /// </para>
    /// </summary>
    [PluginInfo(
        Author = "GTASDK.NET",
        Version = "1.0.0",
        Id = "GTASDKNET.Smoke",
        Game = "VC",
        Description = "Verificacion en partida del SDK (eventos, entidades, overlay D3D8).")]
    public class SmokePlugin : VCPlugin
    {
        // =====================================================================
        //  Modelos: uno de CADA subtipo de CVehicle (regla dura 12).
        //  Crear una moto como CAutomobile termina en CMatrix::Attach con puntero
        //  nulo, asi que el smoke tiene que tocar todos los constructores.
        // =====================================================================
        private static readonly string[] VehicleModels =
        {
            "landstal",  // AUTOMOBILE
            "pcj600",    // BIKE
            "speeder",   // BOAT
            "maverick",  // HELI
            "dodo",      // PLANE
            "freight",   // TRAIN
        };

        /// <summary>Frames to sample events before checking them (~2 seconds at 30 fps).</summary>
        private const int SamplingFrames = 60;

        private readonly bool _autoRun;

        private int _frame;
        private bool _samplingDone;
        private bool _reported;
        private int _failures;

        // Event counters.
        private int _gameTick;
        private int _gameProcess;
        private int _draw;
        private int _drawHud;
        private int _processScripts;
        private int _wasted;
        private int _busted;
        private int _endScene;
        private int _present;

        public SmokePlugin(string[] cmdLine)
        {
            _autoRun = IsTrue(Environment.GetEnvironmentVariable("GTASDK_SMOKE"));

            // GameTicking is the per-frame tick of the plugin base class; the static
            // catalog carries the rest. Counting from both proves the two paths are alive.
            GameTicking += OnTick;

            GameEvents.GameProcess += () => _gameProcess++;
            GameEvents.Draw += () => _draw++;
            GameEvents.DrawHud += () => _drawHud++;
            GameEvents.ProcessScripts += () => _processScripts++;
            GameEvents.Wasted += () => _wasted++;
            GameEvents.Busted += () => _busted++;

            D3D8Overlay.EndScene += OnEndScene;
            D3D8Overlay.Present += OnPresent;

            Report(string.Format(
                "listo. auto={0} (GTASDK_SMOKE=1) | F7 = ejecutar ahora | overlay={1}",
                _autoRun, D3D8Overlay.Installed));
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

        private void OnTick()
        {
            _gameTick++;
            _frame++;

            if (IsKeyJustPressed(Keys.F7))
                Run();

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

        // =====================================================================
        //  Checks
        // =====================================================================

        private void Run()
        {
            if (_reported)
                return;

            _reported = true;
            _failures = 0;

            Report("=== GTASDKNET.Smoke: verificacion en partida ===");
            CheckEvents();
            CheckOverlay();
            CheckVehicles();
            ReportManual();

            Report(_failures == 0
                ? "=== SMOKE OK ==="
                : "=== SMOKE FAIL: " + _failures + " comprobacion(es) ===");
        }

        private void CheckEvents()
        {
            Check("GameTicking (tick del plugin)", _gameTick > 0, _gameTick);
            Check("GameEvents.GameProcess", _gameProcess > 0, _gameProcess);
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
                Report("D3D8Overlay: desactivado por GTASDK_D3D8_OVERLAY=0 / d3d8_overlay.off (omitido)");
                return;
            }

            Check("D3D8Overlay instalado", installed, 0);
            Check("EndScene por frame", _endScene > 0, _endScene);
            Check("Present por frame", _present > 0, _present);
            Report("D3D8Overlay: " + D3D8Overlay.Describe());
        }

        private void CheckVehicles()
        {
            foreach (string model in VehicleModels)
            {
                try
                {
                    int id;
                    CBaseModelInfo info = CModelInfo.GetModelInfo(model, out id);

                    if (info == null || !CModelInfo.IsVehicleModel(id))
                    {
                        Check("modelo '" + model + "' resuelve", false, 0);
                        continue;
                    }

                    CStreaming.RequestModel(id, StreamingFlags.PriorityRequest);
                    CStreaming.LoadAllRequestedModels(false);

                    if (CStreaming.GetInfoForModel(id).LoadState != StreamingLoadState.Loaded)
                    {
                        Report("vehiculo '" + model + "' (#" + id + "): aun cargando, se omite");
                        continue;
                    }

                    // Correct subclass, same dispatch the game uses in CREATE_CAR.
                    CVehicle vehicle = CVehicle.Create(id, 1);
                    if (vehicle == null || vehicle.BaseAddress == 0)
                    {
                        Check("crear '" + model + "'", false, 0);
                        continue;
                    }

                    vehicle.State = 4; // abandonado por el jugador

                    // Detached from the world immediately: the run must not leave cars
                    // around the player. The pool slot stays until the game exits.
                    CWorld.Remove(vehicle);

                    Check("crear '" + model + "' (#" + id + ") -> " + vehicle.GetType().Name,
                        true, 0);
                }
                catch (Exception ex)
                {
                    Check("crear '" + model + "' lanzo " + ex.GetType().Name, false, 0);
                }
            }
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
