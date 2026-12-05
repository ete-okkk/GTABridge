using System;
using System.Collections;
using System.IO;
using System.Windows.Forms;
using GTASDK;
using GTASDK.Gameplay;
using GTASDK.ViceCity;

namespace VCGameplayDemo
{
    /// <summary>
    /// Minimal, on-demand example of <see cref="GTASDK.Gameplay"/>.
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
    /// <b>F10</b>/<b>X</b> are a temporary verification harness for <c>PLAN.md</c> §2.6.2 (the
    /// last Phase 3 pending item): F10 loads and starts <c>tax_1</c> <b>without blocking the
    /// loop</b>, and X toggles <see cref="UiMode"/> while it runs. Expected log:
    /// <c>UiMode: activo</c> with <c>cutscene running=True</c>, then cursor/clip restored on
    /// close and <c>Cutscene.Clear()</c>. It stays as an explicit regression key: nothing is
    /// mapped at startup, so the example is still inert when a save is loaded.
    /// </para>
    /// </summary>
    [PluginInfo(Author = "GTASDK.NET", Version = "0.9.1", Id = "VCGameplayDemo", Game = "VC",
        Hotkeys = "F9,F10,X,U",
        Description = "Ejemplo mínimo de GTASDK.Gameplay: streaming explícito, ped con arma, " +
            "blip, coche, texto, esfera y limpieza. F9 monta/limpia; F10 prueba X en una " +
            "cutscene; X alterna UiMode; U sale.")]
    public sealed class GameplayDemoScript : Script
    {
        /// <summary>Short cutscene used by the F10 harness (<c>anim/cuts.img</c>).</summary>
        private const string CutsceneName = "tax_1";

        private bool _built;
        private Ped _ped;
        private Blip _pedBlip;
        private Car _car;
        private Blip _carBlip;

        // PLAN §2.6.2 harness: X while a cutscene is running.
        private UiMode _uiMode;
        private bool _cutsceneTest;
        private bool _cutsceneSeenRunning;
        private int _cutsceneStartMs;

        protected override IEnumerator Main()
        {
            yield return Wait.Until(() => Game.IsPlaying);
            Diagnostics.Info("GTASDK.Gameplay: ejemplo listo; F9 monta/limpia, F10 cutscene, " +
                "X = UiMode, U sale");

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
            TearDownExample();
            if (Game.IsPlaying)
                Text.Print("GTASDK.Gameplay: ejemplo terminado.", 3000);
        }

        /// <summary>Loads the models and creates the ped, the car, the blip and the sphere.</summary>
        private IEnumerator BuildExample()
        {
            Diagnostics.Info("GTASDK.Gameplay: montando el ejemplo...");
            Text.Print("GTASDK.Gameplay: cargando male01 e infernus...", 3000);

            yield return Streaming.LoadModel("male01");
            yield return Streaming.LoadModel(WeaponModel.M4);
            yield return Streaming.LoadModel("infernus");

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

            _ped = Ped.Create("male01", pedPosition, 180f);
            _ped.GiveWeapon(eWeaponType.WEAPONTYPE_M4, 500);
            _ped.Health = 100f;
            _ped.SetArmour(50f);
            _ped.SetAsPlayerFriend(true);
            _ped.TurnToFace(playerPosition);
            _ped.WaitOnFoot();

            _pedBlip = Blip.AddForCoord(_ped.Position, BlipColor.Red);

            _car = Car.Create("infernus", carPosition, 90f);
            _car.SetColors(1, 1);
            _car.SetHealth(1000f);
            _car.SetCanBeDamaged(true);
            _car.SetIdle();
            _carBlip = _car.AddBlip(BlipColor.Cyan);

            Sphere sphere = Sphere.Create(pedPosition, 1f);
            sphere.Remove();

            Diagnostics.Info("GTASDK.Gameplay: ped " + _ped + " con " + _ped.CurrentWeapon +
                " en " + pedPosition.X.ToString("0.0") + ", " + pedPosition.Y.ToString("0.0"));
            Diagnostics.Info("GTASDK.Gameplay: coche " + _car + " creado; blip " + _carBlip);
            Diagnostics.Info("GTASDK.Gameplay: ground Z=" +
                World.GroundZ(playerPosition.X, playerPosition.Y).ToString("0.00"));

            Text.Print("Ejemplo activo: ped con M4 y coche. F9 limpia, U sale.", 5000);
            _built = true;
        }

        /// <summary>Removes everything loaded/created by <see cref="BuildExample"/>.</summary>
        private void TearDownExample()
        {
            if (!_built)
                return;

            if (Game.IsPlaying)
            {
                Diagnostics.Info("GTASDK.Gameplay: limpieza (blips, ped, coche, modelos)");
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
                Diagnostics.Info("GTASDK.Gameplay: limpieza omitida (sin partida jugable)");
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
            _cutsceneTest = false;
            _cutsceneSeenRunning = false;
            _uiMode = null; // UiMode restores itself on RestartGame.

            _built = false;
            _ped = default(Ped);
            _pedBlip = default(Blip);
            _car = default(Car);
            _carBlip = default(Blip);
            Diagnostics.Info("GTASDK.Gameplay: nueva partida/carga; ejemplo reiniciado");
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
            Diagnostics.Info("GTASDK.Gameplay: X -> UiMode activo (cutscene=" +
                (_cutsceneTest ? "si" : "no") + ", running=" + Cutscene.Running +
                ", time=" + Cutscene.TimeMilliseconds + " ms)");
        }

        private void CloseUi()
        {
            if (_uiMode == null)
                return;

            _uiMode.Dispose();
            _uiMode = null;
            Diagnostics.Info("GTASDK.Gameplay: X -> UiMode cerrado; Visible=" + Game.Mouse.Visible +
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

            string cuts = FindCutsceneImage();
            if (cuts == null)
            {
                Diagnostics.Info("GTASDK.Gameplay: no encuentro anim/cuts.img; cutscene omitida");
                Text.Print("No encuentro anim/cuts.img; la prueba de cutscene se omite.", 4000);
                return;
            }

            Diagnostics.Info("GTASDK.Gameplay: F10 Cutscene.Load(" + CutsceneName + ") desde " + cuts);
            try
            {
                Cutscene.Load(CutsceneName);
                Cutscene.Start();
            }
            catch (Exception ex)
            {
                Diagnostics.Info("GTASDK.Gameplay: cutscene F10: " + ex.GetType().Name + ": " +
                    ex.Message);
                Cutscene.Clear();
                return;
            }

            _cutsceneTest = true;
            _cutsceneSeenRunning = false;
            _cutsceneStartMs = World.GameTimeMs;
            Diagnostics.Info("GTASDK.Gameplay: cutscene iniciada; X abre/cierra UiMode, F10 cancela");
            Text.Print("Cutscene: X abre la UI. F10 cancela.", 5000);
        }

        /// <summary>Logs the cutscene result and clears it; safe to call at any time.</summary>
        private void FinishCutsceneTest()
        {
            if (!_cutsceneTest)
                return;

            _cutsceneTest = false;
            _cutsceneSeenRunning = false;
            CloseUi();

            try
            {
                Diagnostics.Info("GTASDK.Gameplay: cutscene fin running=" + Cutscene.Running +
                    " finished=" + Cutscene.HasFinished() +
                    " skipped=" + Cutscene.WasSkipped() +
                    " time=" + Cutscene.TimeMilliseconds + " ms");
            }
            catch (Exception ex)
            {
                Diagnostics.Info("GTASDK.Gameplay: cutscene fin: " + ex.GetType().Name + ": " +
                    ex.Message);
            }
            finally
            {
                Cutscene.Clear();
                Diagnostics.Info("GTASDK.Gameplay: Cutscene.Clear(); UiMode=" + UiMode.IsActive +
                    " Visible=" + Game.Mouse.Visible + " Captured=" + Game.Mouse.Captured);
            }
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
