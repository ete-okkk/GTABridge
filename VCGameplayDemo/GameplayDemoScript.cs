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
    /// In-game acceptance test for <c>GTASDK.Gameplay</c>.
    ///
    /// <list type="number">
    ///   <item>Wait until a game is being played.</item>
    ///   <item>Request and wait for the ped model (explicit streaming).</item>
    ///   <item>Create a ped next to the player, give it an M4 and exercise the Ped surface.</item>
    ///   <item>Add a radar blip and show a message.</item>
    ///   <item>Let the user test a car and a territory with <b>C</b> and <b>T</b>.</item>
    ///   <item>Run a self-contained mission with <b>R</b>: <see cref="MissionScope"/> plus
    ///     <see cref="Roads"/> and <see cref="Zone"/>, cleaned up without a <c>finally</c>.</item>
    ///   <item>Run a catalog tour with <b>G</b>: <see cref="MapObject"/>, <see cref="Pickup"/>,
    ///     <see cref="Stats"/>, <see cref="Hud"/>, <see cref="Fx"/>, <see cref="Camera"/> and
    ///     <see cref="Audio"/>, also inside a <see cref="MissionScope"/>.</item>
    ///   <item>Run the stateful batch with <b>B</b>: <see cref="Gang"/>, <see cref="Txd"/>,
    ///     <see cref="Phone"/>, <see cref="Garage"/> and <see cref="Restart"/>.</item>
    ///   <item>Run the special-vehicle batch with <b>V</b>: <see cref="Rc"/>, <see cref="Heli"/>,
    ///     <see cref="Boat"/>, <see cref="Plane"/> and <see cref="Tank"/> on throwaway vehicles.</item>
    ///   <item>Run the typed-catalog batch with <b>P</b>: enums, <c>Model.Male01</c>,
    ///     <c>WeaponType.M4</c>, <c>ZoneKey.Street3</c>, <c>NavZoneKey.Beach2</c>,
    ///     <c>GxtKey.M_PASS</c> and <see cref="Native"/>.</item>
    ///   <item>Run the generated-wrapper batch with <b>F</b>: <see cref="Ped"/> (Sanny
    ///     <c>Char</c>) and <see cref="Text"/>.</item>
    ///   <item>Run the typed-families batch with <b>Y</b>: the generated wrappers of
    ///     <see cref="Player"/>, <see cref="Car"/>, <see cref="World"/>, <see cref="Camera"/>,
    ///     <see cref="Blip"/>, <see cref="Pad"/>, <see cref="GameRules"/>, <see cref="Roads"/>,
    ///     <see cref="StuckCarCheck"/>, <see cref="TaxiShortcut"/>, <see cref="KillFrenzy"/>,
    ///     <see cref="CarGenerator"/> and <see cref="MapObject"/> (reads plus one object in a
    ///     scope). Key <b>Y</b> is free: <b>L</b> belongs to <c>VCVehicleSpawner</c> and the
    ///     loader warns about the collision.</item>
    ///   <item>Toggle the mouse/UI mode with <b>X</b> (<see cref="UiMode"/>): the system cursor
    ///     appears, moving the mouse does not turn the camera or fire, and the status line shows
    ///     <see cref="Game.Mouse"/> position, delta and buttons; every left/right/middle click
    ///     (and wheel gesture) is logged as <c>CLICK: ...</c> and drawn next to the crosshair.
    ///     <b>X</b> again restores the look without a jump. With the UI open, <b>N</b> toggles
    ///     <see cref="GameMouse.Captured"/> so the <c>ClipCursor</c> path (and its release when
    ///     the window loses focus) can be exercised in the field; <b>M</b> opens a second nested
    ///     <see cref="UiMode"/> (depth 2) and <b>Q</b> runs 50 <c>Visible</c>/<c>Captured</c>
    ///     toggles back to back.</item>
    ///   <item>Run the UI lifecycle test with <b>S</b>: opens a <see cref="UiMode"/> inside a
    ///     <see cref="MissionScope"/> and lets the scope close it, so the automatic cleanup is
    ///     exercised without <c>using</c> on the UI scope.</item>
    ///   <item>Wait for <b>U</b> (or for the game to end) and clean everything up. Death and
    ///     arrest do not end the demo any more: the loop waits for the respawn, closes any open
    ///     UI scope and the keys work again as soon as the player is back.</item>
    /// </list>
    /// </summary>
    [PluginInfo(Author = "GTASDK.NET", Version = "0.8.1", Id = "VCGameplayDemo", Game = "VC",
        Hotkeys = "U,T,C,R,G,B,V,P,F,Y,X,N,M,Q,S",
        Description = "Demo de GTASDK.Gameplay: ped, arma, blip, texto, coche, territorio, " +
            "misión con limpieza automática, tour del catálogo, lote de estado, vehículos " +
            "especiales, catálogo tipado (Fase 0), wrappers de Ped/Text, familias tipadas " +
            "(Fase 1), ratón/UI (Fase 3) y wait.")]
    public sealed class GameplayDemoScript : Script
    {
        private static readonly string[] ObjectCandidates =
        {
            "crate", "barrel1", "barrel2", "bin", "hydrant", "table"
        };

        // Public phone from the Sanny example (Ocean Beach), used when the player is not
        // already standing next to one.
        private static readonly CVector KnownPhone = new CVector(198f, -881f, 9f);

        // CPhoneInfo::Update flips the booth every 1880 ms of game time; the ring sound only
        // fires when the odd (shaking) half starts. See Phone.TurnOn.
        private const int PhoneRingHalfMs = 1880;

        // VC has no destroy-garage command, so create exactly one per session, far from the map.
        private static Garage _statefulGarage;

        // GRAB_PHONE reserves a booth for the whole session (even after TurnOff), so reuse the
        // handle while the player is next to it instead of consuming the neighbours on every
        // press. Moving to another phone area grabs one new booth.
        private static Phone _statefulPhone;

        private bool _stopRequested;

        // Phase 3: the UI mode owns the cursor and suspends the mouse look while it is open.
        private UiMode _uiMode;
        private UiMode _nestedUiMode;
        private int _lastUiStatusMs;

        // Last click (edge) seen while the UI is open. The periodic status line only samples
        // every 500 ms, which misses normal clicks, so edges are also logged and drawn.
        private string _lastClickLabel;
        private int _lastClickMs;
        private const int ClickLabelMs = 2000;

        // Keys the demo listens to. The Keyboard event is traced with the virtual-key code so
        // the log tells whether a press reached the SDK at all, even when the per-frame edge of
        // the main loop was not stepped (game paused, window unfocused...).
        private static readonly Keys[] WatchedKeys =
        {
            Keys.U, Keys.T, Keys.C, Keys.R, Keys.G, Keys.B, Keys.V, Keys.P, Keys.F, Keys.Y, Keys.X,
            Keys.N, Keys.M, Keys.Q, Keys.S, Keys.E, Keys.A, Keys.W
        };

        /// <summary>
        /// Logs every press of a demo hotkey. <see cref="GameEvents.Keyboard"/> is raised from
        /// the per-frame keyboard sample (see <see cref="GameEvents"/>), so this line appears
        /// even if the main loop was waiting at that moment.
        /// </summary>
        private void OnKeyboard(int keyCode, bool up)
        {
            if (up)
                return;

            for (int i = 0; i < WatchedKeys.Length; i++)
            {
                if ((int)WatchedKeys[i] != keyCode)
                    continue;
                Diagnostics.Info("GTASDK.Gameplay: tecla " + (Keys)keyCode +
                    " recibida (VK " + keyCode + ")");
                return;
            }
        }

        protected override void OnScriptStarted()
        {
            GameEvents.Keyboard -= OnKeyboard;
            GameEvents.Keyboard += OnKeyboard;
            // Death and arrest do not restart the script: the loop survives them (see Main),
            // but the UI scope must be dropped because ResetAll has already given the cursor back.
            GameEvents.Wasted -= OnWasted;
            GameEvents.Wasted += OnWasted;
            GameEvents.Busted -= OnBusted;
            GameEvents.Busted += OnBusted;
        }

        /// <summary>
        /// Wasted: close the UI scopes while the world still exists (a Dispose here restores the
        /// cursor through the normal path) and let the loop wait for the respawn. The ped, car
        /// and territories the demo created are not touched: the demo keeps running.
        /// </summary>
        private void OnWasted()
        {
            CloseUiScopes("Wasted");
        }

        /// <summary>Busted: same as <see cref="OnWasted"/>.</summary>
        private void OnBusted()
        {
            CloseUiScopes("Busted");
        }

        private void CloseUiScopes(string reason)
        {
            if (_nestedUiMode != null)
            {
                _nestedUiMode.Dispose();
                _nestedUiMode = null;
            }
            if (_uiMode != null)
            {
                _uiMode.Dispose();
                _uiMode = null;
            }
            Diagnostics.Info("GTASDK.Gameplay: " + reason + "; UI cerrada, esperando a reaparecer");
        }

        protected override void OnScriptStopped()
        {
            GameEvents.Keyboard -= OnKeyboard;
            GameEvents.Wasted -= OnWasted;
            GameEvents.Busted -= OnBusted;
            if (_nestedUiMode != null)
            {
                _nestedUiMode.Dispose();
                _nestedUiMode = null;
            }
            if (_uiMode != null)
            {
                _uiMode.Dispose();
                _uiMode = null;
            }
        }

        protected override IEnumerator Main()
        {
            // Main menu / loading: nothing to do yet.
            yield return Wait.Until(() => Game.IsPlaying);

            Diagnostics.Info("GTASDK.Gameplay: partida detectada; pidiendo male01...");
            Text.Print("GTASDK.Gameplay: cargando male01...", 3000);

            // Explicit streaming, like Sanny: request -> wait -> create.
            yield return Streaming.LoadModel("male01");
            // GIVE_WEAPON_TO_CHAR does not request the weapon model: without it the ped owns
            // the M4 but nothing appears in its hands (Ped.GiveWeapon now throws in that case).
            yield return Streaming.LoadModel(WeaponModel.M4);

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

            CVector position = playerPosition + new CVector(forward.X * 2f, forward.Y * 2f, 0.5f);

            Ped ped = default(Ped);
            Blip blip = default(Blip);
            Car car = default(Car);
            Blip carBlip = default(Blip);
            bool carModelLoaded = false;
            TerritoryManager territories = new TerritoryManager();

            territories.Captured += territory =>
            {
                Diagnostics.Info("GTASDK.Gameplay: territorio capturado '" + territory.Name + "'");
                if (Game.IsPlaying)
                    Text.Print("Territorio capturado: " + territory.Name, 4000);
            };

            try
            {
                ped = Ped.Create("male01", position, 180f);
                ped.GiveWeapon(eWeaponType.WEAPONTYPE_M4, 500);
                ped.Health = 100f;
                ped.SetArmour(50f);
                ped.SetAccuracy(80);
                ped.SetProofs(false, false, false, false, false);
                ped.SetCrouch(false);
                ped.LookAtPlayer();
                ped.StopLooking();
                ped.SetAsPlayerFriend(true);
                ped.TurnToFace(playerPosition);
                ped.WaitOnFoot();

                Diagnostics.Info("GTASDK.Gameplay: ped " + ped + " creado con " + ped.CurrentWeapon +
                    " en " + position.X.ToString("0.0") + ", " + position.Y.ToString("0.0"));
                Diagnostics.Info("GTASDK.Gameplay: player money=" + Player.Local.Money +
                    " health=" + Player.Local.Health.ToString("0") +
                    " wanted=" + Player.Local.WantedLevel +
                    " hora=" + Clock.Hours + ":" + Clock.Minutes);

                blip = Blip.AddForCoord(ped.Position, BlipColor.Red);
                Diagnostics.Info("GTASDK.Gameplay: blip " + blip + " añadido");
                Text.Print("Ped con M4. T = territorio, C = coche, R = misión, G = catálogo, " +
                    "B = estado, V = vehículos especiales, P = catálogo tipado, " +
                    "F = Ped/Text, Y = familias, X = ratón/UI, E = extras Fase 2, A = cutscene, " +
                    "W = clases Fase 2, U = salir.", 9000);

                // One safe sphere and one read-only world query validate the new classes.
                Sphere sphere = Sphere.Create(position, 1f);
                Diagnostics.Info("GTASDK.Gameplay: sphere " + sphere + " creada");
                sphere.Remove();
                Diagnostics.Info("GTASDK.Gameplay: ground Z=" +
                    World.GroundZ(playerPosition.X, playerPosition.Y).ToString("0.00"));
                Diagnostics.Info("GTASDK.Gameplay: listo; P = Fase 0 (catálogo tipado), " +
                    "F = Fase 1 (Ped/Text), U = salir");

                // The loop outlives Wasted/Busted: the script is not restarted on death, so
                // leaving the loop used to end the demo and lose X/N for good. While the game
                // is not playable (death fade, arrest, loading) the body is skipped: the
                // player ped is gone and even reading Player.Placement would be invalid.
                bool wasPlaying = true;
                while (!_stopRequested && !Game.Input.IsKeyJustPressed(Keys.U))
                {
                    if (!Game.IsPlaying)
                    {
                        if (wasPlaying)
                        {
                            wasPlaying = false;
                            Diagnostics.Info("GTASDK.Gameplay: partida no jugable (muerte/busted/" +
                                "carga); la demo espera, U sigue saliendo");
                        }
                        yield return null;
                        continue;
                    }

                    if (!wasPlaying)
                    {
                        wasPlaying = true;
                        Diagnostics.Info("GTASDK.Gameplay: partida reanudada; demo activa otra vez " +
                            "(X/N/M/Q/S disponibles)");
                        Text.Print("Demo reanudada tras reaparecer; X/N/M/Q/S disponibles.", 5000);
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.T))
                    {
                        Territory territory = territories.AddAround(Game.Player.Placement.pos,
                            30f, "DEMO", true, BlipColor.Red);
                        territory.CaptureSeconds = 6f;
                        territory.DrawBorder = true;
                        Diagnostics.Info("GTASDK.Gameplay: territorio '" + territory.Name +
                            "' creado alrededor del jugador (overlay=" +
                            territory.OverlayVisible + ")");
                        Text.Print("Territorio creado. Sal y vuelve a entrar para capturarlo.", 6000);
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.C))
                    {
                        if (car.Exists)
                        {
                            carBlip.Remove();
                            car.Delete();
                            car = default(Car);
                            Text.Print("Coche borrado.", 2500);
                        }
                        else
                        {
                            if (!carModelLoaded)
                            {
                                Diagnostics.Info("GTASDK.Gameplay: pidiendo infernus...");
                                yield return Streaming.LoadModel("infernus");
                                carModelLoaded = true;
                            }

                            CVector carPosition = Game.Player.Placement.pos +
                                new CVector(forward.X * 4f, forward.Y * 4f, 0.5f);
                            car = Car.Create("infernus", carPosition, 90f);
                            car.SetColors(1, 1);
                            car.LockDoors(true);
                            car.SetProofs(false, false, false, false, false);
                            car.SetHealth(1000f);
                            car.SetCanBeDamaged(true);
                            car.SetVisible(true);
                            car.SetTaxiLights(false);
                            car.SetSiren(false);
                            car.SetTraction(1f);
                            car.SetRandomRouteSeed(1);
                            car.SetIdle();
                            carBlip = car.AddBlip(BlipColor.Cyan);
                            Diagnostics.Info("GTASDK.Gameplay: coche " + car + " creado; blip " +
                                carBlip);
                            Text.Print("Coche creado. C otra vez para borrarlo.", 4000);
                        }
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.R))
                    {
                        // Fase 2: a mission in a box. Everything it creates is registered in
                        // its own scope; there is no manual bookkeeping below.
                        yield return MiniMission();
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.G))
                    {
                        // Fase 1 pendiente: object, pickup, stats, HUD, FX, camera and audio,
                        // all inside their own scope and deleted without a finally.
                        yield return CatalogTour();
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.B))
                    {
                        // Stateful batch: gang table, txd, phone, garage and restart. It reads
                        // before writing so the world ends the pass exactly as it started.
                        yield return StatefulTour();
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.V))
                    {
                        // Special vehicles: RC, heli, boat, plane and tank. Each command runs on
                        // a throwaway vehicle and the RC block restores the player and flags.
                        yield return SpecialVehicleTour();
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.P))
                    {
                        // Phase 0 catalog: typed enums, Model/WeaponModel/ObjectModel, ZoneKey and
                        // NavZoneKey, GxtKey and the Native escape hatch.
                        yield return CatalogPhase0Tour();
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.F))
                    {
                        // Phase 1 pilot: the generated wrappers of Ped (Sanny Char) and Text.
                        yield return CatalogPhase1Tour();
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.Y))
                    {
                        // Phase 1 families: Player/Car/World/Camera/Blip/Pad/MapObject wrappers,
                        // driven with the demo car and one object inside a MissionScope.
                        yield return TypedFamiliesTour(car);
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.X))
                    {
                        // Phase 3: UI mode owns the cursor and suspends the look/fire. X toggles
                        // it; the periodic print shows position, delta and buttons.
                        if (_uiMode != null && !UiMode.IsActive)
                        {
                            // The scope was closed out-of-band (UiMode.ResetAll on death, arrest
                            // or load). Forget it so the first X opens a fresh UI instead of
                            // spending the press disposing an inert scope.
                            _uiMode = null;
                            _nestedUiMode = null;
                            Diagnostics.Info("GTASDK.Gameplay: scope UI obsoleto olvidado");
                        }
                        if (_uiMode != null)
                        {
                            // Tear the nested scope down first so the cursor request is fully
                            // dropped before the outer one restores its saved state.
                            if (_nestedUiMode != null)
                            {
                                _nestedUiMode.Dispose();
                                _nestedUiMode = null;
                            }
                            _uiMode.Dispose();
                            _uiMode = null;
                            Text.Print("UI: cerrada; el ratón vuelve a mover la cámara.", 3000);
                            Diagnostics.Info("GTASDK.Gameplay: UiMode cerrado");
                        }
                        else
                        {
                            _uiMode = UiMode.Begin();
                            _lastUiStatusMs = CTimer.TimeInMilliseconds;
                            if (UiMode.IsActive)
                            {
                                Text.Print("UI activa: mueve el ratón (no gira la cámara) y haz clic " +
                                    "para ver CLICK: ...; X para salir.", 6000);
                                Diagnostics.Info("GTASDK.Gameplay: UiMode activo, profundidad " +
                                    UiMode.Depth);
                            }
                            else
                            {
                                Diagnostics.Info("GTASDK.Gameplay: UiMode inerte (sin partida)");
                            }
                        }
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.N))
                    {
                        // Phase 3 matrix helper: Captured is not part of the normal flow, but
                        // ClipCursor (and releasing it on focus loss) needs a key. It only makes
                        // sense while the UI owns the cursor; UiMode restores it on close.
                        if (_uiMode != null && UiMode.IsActive)
                        {
                            Game.Mouse.Captured = !Game.Mouse.Captured;
                            Text.Print("UI: Captured = " + (Game.Mouse.Captured ? "on (cursor atado a " +
                                "la ventana)" : "off (cursor libre)") + ".", 3000);
                            Diagnostics.Info("GTASDK.Gameplay: Captured = " + Game.Mouse.Captured);
                        }
                        else
                        {
                            Text.Print("UI: Captured solo con la UI abierta; pulsa X primero.", 3000);
                            Diagnostics.Info("GTASDK.Gameplay: Captured ignorado (UI cerrada)");
                        }
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.M))
                    {
                        // Matrix helper: a second, nested UiMode. Closing the outer X must not
                        // leave the depth stuck (the demo tears the nested one down first).
                        if (_uiMode == null || !UiMode.IsActive)
                        {
                            Text.Print("UI: abre X primero para probar el anidado.", 3000);
                            Diagnostics.Info("GTASDK.Gameplay: anidado ignorado (UI cerrada)");
                        }
                        else if (_nestedUiMode == null)
                        {
                            _nestedUiMode = UiMode.Begin();
                            Text.Print("UI anidada: profundidad " + UiMode.Depth + " (M para cerrar).",
                                3000);
                            Diagnostics.Info("GTASDK.Gameplay: UiMode anidado abierto, profundidad " +
                                UiMode.Depth);
                        }
                        else
                        {
                            _nestedUiMode.Dispose();
                            _nestedUiMode = null;
                            Text.Print("UI anidada cerrada; profundidad " + UiMode.Depth + ".",
                                3000);
                            Diagnostics.Info("GTASDK.Gameplay: UiMode anidado cerrado, profundidad " +
                                UiMode.Depth);
                        }
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.Q))
                    {
                        if (_uiMode == null || !UiMode.IsActive)
                        {
                            Text.Print("UI: el estrés necesita la UI abierta; pulsa X primero.", 3000);
                            Diagnostics.Info("GTASDK.Gameplay: estrés ignorado (UI cerrada)");
                        }
                        else
                        {
                            yield return StressUiToggles();
                        }
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.S))
                    {
                        // Matrix helper: the UI scope lives inside a MissionScope, which must
                        // close it on its own (no using/finally on the UI side).
                        if (_uiMode != null)
                        {
                            Text.Print("UI: cierra X para probar el cierre por MissionScope.", 3000);
                            Diagnostics.Info("GTASDK.Gameplay: ciclo de misión ignorado (UI abierta)");
                        }
                        else
                        {
                            yield return MissionUiLifecycle();
                        }
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.E))
                    {
                        // Fase 2: extras nativos que no son opcodes de Sanny (gears, engine,
                        // weather, widescreen, nombre del modelo, armas, random in sphere, cheat
                        // y la animación nativa del ped).
                        yield return Phase2ExtrasTour(car, ped);
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.A))
                    {
                        // Fase 2: cutscene real de cuts.img. También es la prueba que faltaba de
                        // la Fase 3 (X con una cutscene en marcha) y de CutsceneObject.
                        yield return CutsceneTour();
                    }

                    if (Game.Input.IsKeyJustPressed(Keys.W))
                    {
                        // Fase 2: las clases que no necesitan una misión (CardDecks y Debugger).
                        yield return Phase2ClassesTour();
                    }

                    if (_uiMode != null && UiMode.IsActive)
                    {
                        TrackMouseClicks();
                    }

                    if (_uiMode != null && UiMode.IsActive &&
                        CTimer.TimeInMilliseconds - _lastUiStatusMs >= 500)
                    {
                        _lastUiStatusMs = CTimer.TimeInMilliseconds;
                        CVector2D mousePosition = Game.Mouse.Position;
                        CVector2D mouseDelta = Game.Mouse.Delta;
                        Text.Print("UI " + mousePosition.X.ToString("0") + "," +
                            mousePosition.Y.ToString("0") +
                            " d=" + mouseDelta.X.ToString("0") + "," +
                            mouseDelta.Y.ToString("0") +
                            " " + DescribeMouseButtons() +
                            " cap=" + (Game.Mouse.Captured ? "on" : "off"), 1200);
                    }

                    territories.Update(Game.Player.Placement.pos);
                    yield return null;
                }
            }
            finally
            {
                // This runs on a normal end or on an exception. A game restart/load is
                // different: the script is reset without disposing, so the old world is gone
                // and this cleanup is not needed (and must not call opcodes). The same applies
                // when U is pressed while dead/arrested: the player ped is not playable, so the
                // opcode cleanup is skipped and only the pure managed state is dropped.
                if (_nestedUiMode != null)
                {
                    _nestedUiMode.Dispose();
                    _nestedUiMode = null;
                }
                if (_uiMode != null)
                {
                    _uiMode.Dispose();
                    _uiMode = null;
                }

                if (!Game.IsPlaying)
                {
                    Diagnostics.Info("GTASDK.Gameplay: limpieza de entidades omitida " +
                        "(sin partida jugable)");
                }
                else
                {
                    Diagnostics.Info("GTASDK.Gameplay: limpieza (blips, ped, coche, territorios, " +
                        "modelo)");
                    territories.Dispose();
                    carBlip.Remove();
                    car.Delete();
                    blip.Remove();
                    ped.Delete();
                    if (carModelLoaded)
                        Streaming.ReleaseModel("infernus");
                    Streaming.ReleaseModel(WeaponModel.M4);
                    Streaming.ReleaseModel("male01");
                }
            }

            if (Game.IsPlaying)
                Text.Print("GTASDK.Gameplay: demo terminada.", 3000);
        }

        /// <summary>A new game or a load starts the demo from scratch.</summary>
        protected override void OnRestart()
        {
            _stopRequested = false;
            // The world reset already released the cursor (UiMode.ResetAll); forget the old
            // scopes so the next X opens a fresh one.
            _uiMode = null;
            _nestedUiMode = null;
            Diagnostics.Info("GTASDK.Gameplay: nueva partida/carga; demo reiniciada");
        }

        /// <summary>
        /// Visible pointer for the UI: even when the game runs in exclusive fullscreen (where
        /// the Windows cursor cannot be composited), the demo draws a small crosshair at
        /// <see cref="Game.Mouse"/> position so the position/delta readout has a visual anchor.
        /// A click shorter than the 500 ms status sample would be invisible, so the held
        /// buttons and the last click edge are drawn right next to it.
        /// </summary>
        public override void OnDraw()
        {
            if (_uiMode == null || !UiMode.IsActive)
                return;

            CVector2D position = Game.Mouse.Position;
            Game.Hud.Print("+", position.X - 4f, position.Y - 8f, 1.2f, CRGBA.Red);
            Game.Hud.Print(DescribeMouseButtons() + (Game.Mouse.Captured ? " cap" : string.Empty),
                position.X + 12f, position.Y - 6f, 0.9f, CRGBA.White);

            if (_lastClickLabel != null &&
                CTimer.TimeInMilliseconds - _lastClickMs < ClickLabelMs)
            {
                Game.Hud.Print(_lastClickLabel, position.X + 12f, position.Y + 10f,
                    1f, CRGBA.Green);
            }
        }

        /// <summary>
        /// Turns the edge of each button into one log line and a short-lived label. The
        /// periodic status line only samples every 500 ms, which misses a normal click; this
        /// runs every frame and looks at <see cref="GameMouse.JustPressed"/> /
        /// <see cref="GameMouse.JustReleased"/>.
        /// </summary>
        private void TrackMouseClicks()
        {            TrackClick(MouseButton.Left, "izquierdo");
            TrackClick(MouseButton.Right, "derecho");
            TrackClick(MouseButton.Middle, "central");

            if (Game.Mouse.JustPressed(MouseButton.WheelUp))
                RegisterClick("rueda arriba");
            if (Game.Mouse.JustPressed(MouseButton.WheelDown))
                RegisterClick("rueda abajo");
        }

        private void TrackClick(MouseButton button, string name)
        {
            if (Game.Mouse.JustPressed(button))
                RegisterClick(name + " pulsado");
            else if (Game.Mouse.JustReleased(button))
                RegisterClick(name + " soltado");
        }

        private void RegisterClick(string label)
        {
            _lastClickLabel = "CLICK: " + label;
            _lastClickMs = CTimer.TimeInMilliseconds;
            Diagnostics.Info("GTASDK.Gameplay: " + _lastClickLabel);
        }

        /// <summary>Compact L/R/M/wheel/X1/X2 string for the UI status line.</summary>
        private static string DescribeMouseButtons()
        {
            string buttons = string.Empty;
            if (Game.Mouse.IsDown(MouseButton.Left))
                buttons += "L";
            if (Game.Mouse.IsDown(MouseButton.Right))
                buttons += "R";
            if (Game.Mouse.IsDown(MouseButton.Middle))
                buttons += "M";
            if (Game.Mouse.IsDown(MouseButton.WheelUp))
                buttons += "W+";
            if (Game.Mouse.IsDown(MouseButton.WheelDown))
                buttons += "W-";
            if (Game.Mouse.IsDown(MouseButton.X1))
                buttons += "X1";
            if (Game.Mouse.IsDown(MouseButton.X2))
                buttons += "X2";
            return buttons.Length == 0 ? "-" : buttons;
        }

        /// <summary>
        /// Matrix helper: 50 back-to-back <see cref="GameMouse.Visible"/>/<see cref="GameMouse.Captured"/>
        /// toggles. Every transition leaves a log line, so the session log shows whether the
        /// <c>ShowCursor</c> counter and the clip stayed balanced.
        /// </summary>
        /// <summary>
        /// Fase 2: extras que no son opcodes de Sanny. Todo es reversible: el motor, las luces y
        /// el cheat se restauran, y las consultas solo leen.
        /// </summary>
        private IEnumerator Phase2ExtrasTour(Car car, Ped ped)
        {
            Diagnostics.Info("GTASDK.Gameplay Fase 2 extras: inicio");
            Diagnostics.Info("GTASDK.Gameplay Fase 2: Weather.CurrentWeather=" +
                World.CurrentWeather + ", Camera.IsWidescreen=" + Camera.IsWidescreen);

            string infernusName = Streaming.GetNameOfVehicleModel(Model.Infernus);
            Diagnostics.Info("GTASDK.Gameplay Fase 2: Streaming.GetNameOfVehicleModel(infernus)='" +
                (infernusName ?? "<null>") + "'");

            Model m4 = Weapon.GetModel(WeaponType.M4);
            Diagnostics.Info("GTASDK.Gameplay Fase 2: Weapon.GetModel(M4)=#" + m4.Id +
                ", GetTypeForModel=#" + (int)Weapon.GetTypeForModel(m4) +
                ", slot=" + Weapon.GetSlot(WeaponType.M4));

            CVector center = Game.Player.PositionOrZero;
            Diagnostics.Info("GTASDK.Gameplay Fase 2: Random*InSphere(40) ped=" +
                World.RandomCharInSphere(center, 40f) +
                " car=" + World.RandomCarInSphere(center, 40f) +
                " object=" + World.RandomObjectInSphere(center, 40f));

            if (ped.Exists)
            {
                int groupId = ped.Raw == null ? -1 : ped.Raw.AnimGroupId;
                Diagnostics.Info("GTASDK.Gameplay Fase 2: Ped.PlayAnimation grupo=" + groupId +
                    " animación 0 válida=" + CAnimManager.HasAnimation(groupId, 0));
                CAnimBlendAssociation animation = ped.PlayAnimation(0, 4f);
                Diagnostics.Info("GTASDK.Gameplay Fase 2: Ped.PlayAnimation(0)=" +
                    (animation == null ? "sin asociación" : "ok"));
                yield return Wait.Ms(1200);
            }

            if (car.Exists)
            {
                bool engine = car.EngineOn;
                bool lights = car.LightsOn;
                Diagnostics.Info("GTASDK.Gameplay Fase 2: coche gears=" + car.NumberOfGears +
                    " gear=" + car.CurrentGear + " engine=" + engine + " lights=" + lights);
                car.EngineOn = !engine;
                car.LightsOn = !lights;
                Diagnostics.Info("GTASDK.Gameplay Fase 2: tras toggle engine=" + car.EngineOn +
                    " lights=" + car.LightsOn);
                car.EngineOn = engine;
                car.LightsOn = lights;
                Diagnostics.Info("GTASDK.Gameplay Fase 2: coche restaurado engine=" +
                    car.EngineOn + " lights=" + car.LightsOn);
            }
            else
            {
                Diagnostics.Info("GTASDK.Gameplay Fase 2: pulsa C antes para probar marchas/" +
                    "motor en el coche");
            }

            // The cheat is intentionally invalid: it exercises the buffer without changing
            // the world, then the buffer is cleared.
            Pad.TestCheat("ZZZZZZZZ");
            Pad.ResetCheats();
            Diagnostics.Info("GTASDK.Gameplay Fase 2: Pad.TestCheat(inválido) + ResetCheats");

            CVector p = Game.Player.PositionOrZero;
            Debugger.Line(p.X, p.Y, p.Z, p.X, p.Y, p.Z + 3f);
            Diagnostics.Info("GTASDK.Gameplay Fase 2: Debugger.Line dibujada");
            yield return Wait.Ms(500);

            Diagnostics.Info("GTASDK.Gameplay Fase 2 extras: fin");
        }

        /// <summary>
        /// Fase 2: cutscene real de <c>anim/cuts.img</c>. Sirve además para la prueba pendiente
        /// de la Fase 3 (X con la cutscene en marcha) y para <see cref="CutsceneObject"/>.
        /// </summary>
        private IEnumerator CutsceneTour()
        {
            string cuts = FindCutsceneImage();
            if (cuts == null)
            {
                Diagnostics.Info("GTASDK.Gameplay Fase 2: no encuentro anim/cuts.img; cutscene " +
                    "omitida");
                Text.Print("No encuentro anim/cuts.img; la prueba de cutscene se omite.", 4000);
                yield break;
            }

            Diagnostics.Info("GTASDK.Gameplay Fase 2: Cutscene.Load(tax_1) desde " + cuts);
            try
            {
                Cutscene.Load("tax_1");
                CutsceneObject taxi = CutsceneObject.Create(Model.Male01);
                Diagnostics.Info("GTASDK.Gameplay Fase 2: CutsceneObject " + taxi);
                Cutscene.Start();
            }
            catch (Exception ex)
            {
                Diagnostics.Info("GTASDK.Gameplay Fase 2 cutscene: " + ex.GetType().Name +
                    ": " + ex.Message);
                Cutscene.Clear();
                yield break;
            }

            int start = World.GameTimeMs;
            yield return Wait.Until(() => Cutscene.Running ||
                World.GameTimeMs - start > 5000);
            Diagnostics.Info("GTASDK.Gameplay Fase 2: cutscene running=" + Cutscene.Running +
                " time=" + Cutscene.GetTime() + " ms");

            Text.Print("Cutscene de prueba. Prueba X encima y luego espera.", 6000);
            yield return Wait.Until(() => Cutscene.HasFinished() || !Cutscene.Running ||
                World.GameTimeMs - start > 15000);

            try
            {
                Diagnostics.Info("GTASDK.Gameplay Fase 2: cutscene fin running=" + Cutscene.Running +
                    " finished=" + Cutscene.HasFinished() +
                    " skipped=" + Cutscene.WasSkipped() +
                    " time=" + Cutscene.GetTime() + " ms");
            }
            finally
            {
                Cutscene.Clear();
                Diagnostics.Info("GTASDK.Gameplay Fase 2: Cutscene.Clear()");
            }
        }

        /// <summary>Fase 2: las clases que no necesitan una misión en marcha.</summary>
        private IEnumerator Phase2ClassesTour()
        {
            Diagnostics.Info("GTASDK.Gameplay Fase 2 clases: inicio");

            ObjectPath path = ObjectPath.Initialise(0, 1f);
            Diagnostics.Info("GTASDK.Gameplay Fase 2: ObjectPath " + path);
            if (path.Exists)
            {
                path.Clear();
                Diagnostics.Info("GTASDK.Gameplay Fase 2: ObjectPath.Clear()");
            }

            CardDecks.Shuffle(0);
            int card = CardDecks.FetchNextCard();
            Diagnostics.Info("GTASDK.Gameplay Fase 2: CardDecks.Shuffle(0) + FetchNextCard=" +
                card);

            CVector p = Game.Player.PositionOrZero;
            Debugger.Line(p.X, p.Y, p.Z, p.X, p.Y, p.Z + 2f);
            Diagnostics.Info("GTASDK.Gameplay Fase 2: Debugger.Line ejecutada");
            yield return Wait.Ms(500);

            Diagnostics.Info("GTASDK.Gameplay Fase 2 clases: fin (CutsceneObject se prueba con A)");
        }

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

        private IEnumerator StressUiToggles()
        {
            Diagnostics.Info("GTASDK.Gameplay: estrés UI: 50 toggles de Visible y Captured");
            Text.Print("Estrés UI: 50 toggles...", 4000);

            for (int i = 0; i < 50 && Game.IsPlaying && !_stopRequested; i++)
            {
                Game.Mouse.Visible = false;
                Game.Mouse.Visible = true;
                Game.Mouse.Captured = !Game.Mouse.Captured;
                if ((i + 1) % 10 == 0)
                {
                    Diagnostics.Info("GTASDK.Gameplay: estrés UI " + (i + 1) + "/50, Captured=" +
                        Game.Mouse.Captured);
                }
                yield return Wait.Ms(40);
            }

            Game.Mouse.Visible = true;
            Game.Mouse.Captured = false;
            Game.Mouse.ResetDelta();
            string state = "Visible=" + Game.Mouse.Visible + " Captured=" + Game.Mouse.Captured;
            Diagnostics.Info("GTASDK.Gameplay: estrés UI completado; " + state);
            Text.Print("Estrés UI completado: " + state, 4000);
        }

        /// <summary>
        /// Matrix helper: opens a <see cref="UiMode"/> inside a <see cref="MissionScope"/> and
        /// lets the scope close it. The cleanup that <c>UiMode.Begin</c> registers with
        /// <c>MissionScope.TrackCleanup</c> is what the test is checking.
        /// </summary>
        private IEnumerator MissionUiLifecycle()
        {
            Diagnostics.Info("GTASDK.Gameplay: UiMode dentro de MissionScope; el scope debe cerrarlo");
            Text.Print("Misión UI: la UI se abre dentro de un MissionScope y debe cerrarse con él...",
                6000);

            using (MissionScope.Begin("UiLifecycle"))
            {
                _uiMode = UiMode.Begin();
                _lastUiStatusMs = CTimer.TimeInMilliseconds;
                float remaining = 5f;
                while (remaining > 0f && Game.IsPlaying && !_stopRequested)
                {
                    yield return Wait.Ms(250);
                    remaining -= 0.25f;
                }
            }

            _uiMode = null;
            bool stillActive = UiMode.IsActive;
            Diagnostics.Info("GTASDK.Gameplay: MissionScope terminado; UiMode " +
                (stillActive ? "SIGUE ACTIVO (mal)" : "cerrado") + " | Captured=" +
                Game.Mouse.Captured + " Visible=" + Game.Mouse.Visible);
            Text.Print("Misión UI: fin; la UI " +
                (stillActive ? "NO se cerró (mal)" : "se cerró sola") + ".", 4000);
        }

        /// <summary>
        /// Self-contained mission: model + car + blip live inside a <see cref="MissionScope"/>,
        /// which deletes them when the block ends. Compare with the manual cleanup in
        /// <see cref="Main"/>: this one needs no finally and cannot leak on an early return.
        /// </summary>
        private IEnumerator MiniMission()
        {
            using (MissionScope.Begin("Demo"))
            {
                yield return Streaming.LoadModel("taxi");

                RoadNode node = Roads.GetClosestCarNodeWithHeading(Game.Player.Placement.pos);
                if (!node.IsValid || (node.Position.X == 0f && node.Position.Y == 0f))
                {
                    Diagnostics.Warn("GTASDK.Gameplay: sin nodo de carretera cerca; usando al jugador.");
                    node = Roads.GetClosestCarNode(Game.Player.Placement.pos);
                }

                Car taxi = Car.Create("taxi", node.Position, node.Heading);
                taxi.AddBlip(BlipColor.Yellow);

                ZoneInfo zone = Zone.At(Game.Player.Placement.pos);
                string zoneName = zone.IsValid ? zone.Name : "(sin zona)";
                Diagnostics.Info("GTASDK.Gameplay: misión en " + node +
                    " (nivel " + zone.Level + ", zona " + zoneName + ", densidad coches " +
                    zone.CarDensity + "/peds " + zone.PedDensity + ")");
                Text.Print("Misión: zona " + zoneName + ", taxi en " + node.Position.X.ToString("0") +
                    ", " + node.Position.Y.ToString("0") + ". 6 s...", 6000);

                float remaining = 6f;
                while (remaining > 0f && Game.IsPlaying && !_stopRequested)
                {
                    if (Game.Input.IsKeyJustPressed(Keys.U))
                    {
                        // Abort by ending the demo: the using disposes the scope and the taxi,
                        // its blip and the model disappear even though nobody deletes them.
                        _stopRequested = true;
                        break;
                    }

                    yield return Wait.Ms(250);
                    remaining -= 0.25f;
                }

                if (!_stopRequested)
                    Text.Print("Fin de la misión: taxi, blip y modelo se liberan solos.", 4000);
            }
        }

        /// <summary>
        /// Catalog tour: exercises the classes the base demo does not touch, one log line each,
        /// inside a <see cref="MissionScope"/>. The scope deletes the object, the pickup, their
        /// blips and releases the object model when the block ends.
        /// </summary>
        private IEnumerator CatalogTour()
        {
            using (MissionScope.Begin("Tour"))
            {
                CVector origin = Game.Player.Placement.pos;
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

                CVector right = new CVector(forward.Y, -forward.X, 0f);

                Diagnostics.Info("GTASDK.Gameplay: tour con MissionScope; stats asesinatos=" +
                    Stats.PeopleKilledByPlayer + " coches=" + Stats.CarsExploded +
                    " progreso=" + Stats.Percentage.ToString("0.0") + "%");

                Model objectModel;
                if (TryFindObjectModel(out objectModel))
                {
                    Text.Print("Tour: cargando " + objectModel + "...", 3000);
                    yield return Streaming.LoadModel(objectModel);

                    MapObject mapObject = MapObject.Create(objectModel,
                        origin + new CVector(forward.X * 4f, forward.Y * 4f, 0f), 45f);
                    mapObject.AddBlip(BlipColor.Green);
                    Diagnostics.Info("GTASDK.Gameplay: tour objeto " + mapObject + " (" +
                        objectModel + ") en " + mapObject.Position.X.ToString("0.0") + ", " +
                        mapObject.Position.Y.ToString("0.0"));
                }
                else
                {
                    Diagnostics.Warn("GTASDK.Gameplay: tour sin objeto: ningún modelo candidato " +
                        "existe como objeto en este .ide.");
                }

                Pickup money = Pickup.CreateMoney(100,
                    origin + new CVector(right.X * 2f, right.Y * 2f, 0.6f));
                money.AddBlip(BlipColor.LightBlue);
                Diagnostics.Info("GTASDK.Gameplay: tour pickup " + money + " de 100");

                Hud.ShowHelp("GTASDK.Gameplay: tour activo. Objeto verde, dinero azul y corona.");
                CVector camPosition = Camera.Position;
                Diagnostics.Info("GTASDK.Gameplay: tour HUD y cámara onScreen=" +
                    Camera.IsPointOnScreen(origin, 2f) + " pos=" +
                    camPosition.X.ToString("0.0") + ", " + camPosition.Y.ToString("0.0") + ", " +
                    camPosition.Z.ToString("0.0"));

                Camera.Shake(100);

                // DRAW_CORONA lasts one frame: draw it every frame for ~2 s so it is visible,
                // exactly like a script would in its main loop.
                for (int frame = 0; frame < 120; frame++)
                {
                    if (!Game.IsPlaying || _stopRequested)
                        break;

                    if (Game.Input.IsKeyJustPressed(Keys.U))
                    {
                        _stopRequested = true;
                        break;
                    }

                    Fx.Corona(origin + new CVector(forward.X * 3f, forward.Y * 3f, 1.2f),
                        2f, 1, 0, 255, 220, 0);
                    yield return null;
                }

                if (!_stopRequested)
                {
                    Audio.PlayMissionPassedTune();
                    Diagnostics.Info("GTASDK.Gameplay: tour audio (melodía de misión superada)");
                    Diagnostics.Info("GTASDK.Gameplay: tour terminado; el scope limpia solo");
                    Text.Print("Tour terminado: objeto, pickup, blips y modelo se liberan solos.",
                        4000);
                }
            }
        }

        /// <summary>
        /// Stateful batch: <see cref="Gang"/>, <see cref="Txd"/>, <see cref="Phone"/>,
        /// <see cref="Garage"/> and <see cref="Restart"/>. The gang values are read and written
        /// back unchanged, the dictionary is loaded and removed, the phone rings for a moment,
        /// one script garage is created per session (VC has no garage destroy command) and the
        /// respawn override is applied and cancelled. Nothing is left in a changed state.
        /// </summary>
        private IEnumerator StatefulTour()
        {
            CVector origin = Game.Player.Placement.pos;
            bool garageOpen = false;
            bool garageClosed = false;

            // Gang: read all nine slots, then write back the Cuban slot with its own values.
            for (int i = 0; i < 9; i++)
            {
                GangId gang = (GangId)i;
                int ped0, ped1, weapon0, weapon1;
                int carId = Gang.GetCarModelId(gang);
                Gang.GetPedModelIds(gang, out ped0, out ped1);
                Gang.GetWeaponIds(gang, out weapon0, out weapon1);
                Diagnostics.Info("GTASDK.Gameplay: gang " + gang + " coche=" + carId +
                    " peds=" + ped0 + "/" + ped1 + " armas=" + weapon0 + "/" + weapon1);
            }

            try
            {
                GangId cuban = GangId.Cuban;
                int carId = Gang.GetCarModelId(cuban);
                int ped0, ped1, weapon0, weapon1;
                Gang.GetPedModelIds(cuban, out ped0, out ped1);
                Gang.GetWeaponIds(cuban, out weapon0, out weapon1);
                Gang.SetCarModel(cuban, Model.FromId(carId));
                Gang.SetPedModels(cuban, Model.FromId(ped0), Model.FromId(ped1));
                Gang.SetWeapons(cuban, (eWeaponType)weapon0, (eWeaponType)weapon1);
                Gang.SetAttackPlayerWithCops(GangId.Gang9, false);
                Diagnostics.Info("GTASDK.Gameplay: gang " + cuban +
                    " reescrito con sus mismos valores (sin cambio neto)");
            }
            catch (GameplayException e)
            {
                Diagnostics.Warn("GTASDK.Gameplay: gang sin escritura: " + e.Message);
            }

            // Txd: load a frontend dictionary (not used during gameplay) and a sprite, then
            // remove it. SCM strings are 7 chars + null, so the name must be short.
            bool txdLoaded = false;
            try
            {
                Txd.LoadDictionary("intro");
                txdLoaded = true;
            }
            catch (GameplayException e)
            {
                Diagnostics.Warn("GTASDK.Gameplay: txd sin cargar: " + e.Message);
            }

            if (txdLoaded)
            {
                yield return Wait.Ms(500);
                Txd.LoadSprite(1, "intro");
                Diagnostics.Info("GTASDK.Gameplay: txd intro con sprite 1 enviado");
                yield return Wait.Ms(300);
                Txd.Remove();
                Diagnostics.Info("GTASDK.Gameplay: txd intro retirado");
            }

            // Phone: ring a nearby public phone. GRAB_PHONE reserves the booth for the rest of
            // the session (the script range never shrinks, not even after TURN_PHONE_OFF), so
            // reuse the reserved booth while the player is close enough to hear it (the game
            // rings it when the camera is within 60 m). Staying put reuses the same handle
            // instead of consuming the neighbouring booths; moving to another phone area
            // grabs one new booth.
            if (_statefulPhone.Exists && !IsPhoneClose(_statefulPhone, origin))
                _statefulPhone = default(Phone);
            if (!_statefulPhone.Exists)
                _statefulPhone = FindPhoneNear(origin);

            Phone publicPhone = _statefulPhone;
            if (publicPhone.Exists)
            {
                // The ring is phase-driven, not an on/off state: turning the booth on during
                // the shaking half makes it shake silently until the next cycle. Wait for the
                // silent half so the first ring edge starts the shake and the sound together.
                if (PhoneRingingHalf)
                {
                    Diagnostics.Info("GTASDK.Gameplay: teléfono " + publicPhone +
                        " esperando la mitad silenciosa para alinear el timbre");
                    yield return Wait.Until(() => !PhoneRingingHalf);
                }

                bool ringing = false;
                try
                {
                    // Diagnóstico de partida: volcar el estado nativo en cada transición
                    // para que la siguiente pasada en el juego confirme la hipótesis.
                    LogPhoneState("antes de encender", publicPhone);
                    publicPhone.TurnOn();
                    LogPhoneState("recién encendido", publicPhone);
                    ringing = true;
                }
                catch (GameplayException e)
                {
                    // The cached handle can outlive a save load.
                    _statefulPhone = default(Phone);
                    Diagnostics.Warn("GTASDK.Gameplay: teléfono caducado: " + e.Message);
                }

                if (ringing)
                {
                    Diagnostics.Info("GTASDK.Gameplay: teléfono " + publicPhone +
                        " activado (suena si la cámara está cerca de la cabina)");

                    // Four seconds cover the whole 3.76 s ring cycle, so at least one
                    // even→odd edge always falls inside the window.
                    for (int second = 1; second <= 4; second++)
                    {
                        yield return Wait.Ms(1000);
                        LogPhoneState("encendido " + second + " s", publicPhone);
                    }

                    try
                    {
                        LogPhoneState("antes de apagar", publicPhone);
                        publicPhone.TurnOff();
                        LogPhoneState("recién apagado", publicPhone);
                        Diagnostics.Info("GTASDK.Gameplay: teléfono " + publicPhone + " apagado");
                    }
                    catch (GameplayException e)
                    {
                        _statefulPhone = default(Phone);
                        Diagnostics.Warn("GTASDK.Gameplay: teléfono caducado: " + e.Message);
                    }
                }
            }
            else
            {
                Diagnostics.Warn("GTASDK.Gameplay: sin cabina libre a menos de 100 m; " +
                    "GRAB_PHONE reserva una cabina por llamada, así que si ya gastaste las de " +
                    "esta zona hay que reiniciar la partida.");
            }

            // Garage: create one per session outside the map, then open and close it. The door
            // is a state machine that moves ~0.035 units per frame, so a full swing takes about
            // four seconds; the type must be ForScriptToOpenAndClose or Close is ignored.
            if (!_statefulGarage.Exists)
            {
                CVector far = new CVector(-1600f, 1600f, 20f);
                _statefulGarage = Garage.Create(
                    far + new CVector(-4f, -4f, 0f),
                    far + new CVector(0f, -6f, 0f),
                    far + new CVector(4f, 4f, 4f),
                    GarageType.ForScriptToOpenAndClose);
                Diagnostics.Info("GTASDK.Gameplay: garaje " + _statefulGarage +
                    " creado fuera del mapa (una vez por sesión)");
            }

            if (_statefulGarage.Exists)
            {
                _statefulGarage.Open();
                yield return Wait.Ms(4000);
                garageOpen = _statefulGarage.IsOpen;
                _statefulGarage.Close();
                yield return Wait.Ms(4000);
                garageClosed = _statefulGarage.IsClosed;
                Diagnostics.Info("GTASDK.Gameplay: garaje " + _statefulGarage +
                    " open=" + garageOpen + " closed=" + garageClosed);
            }
            else
            {
                Diagnostics.Warn("GTASDK.Gameplay: el juego no creó el garaje (handle inválido).");
            }

            // Restart: transient override, cancelled right away.
            Restart.OverrideNext(origin + new CVector(5f, 0f, 0f), 90f);
            Restart.CancelOverride();
            Diagnostics.Info("GTASDK.Gameplay: restart override aplicado y cancelado");

            string garageState = _statefulGarage.Exists
                ? "garaje open=" + garageOpen + " closed=" + garageClosed
                : "garaje sin handle";
            Text.Print("Lote de estado: gang, txd, teléfono, " + garageState +
                " y restart probados.", 6000);
            Diagnostics.Info("GTASDK.Gameplay: lote de estado terminado");
        }

        /// <summary>
        /// Special vehicles: <see cref="Rc"/>, <see cref="Heli"/>, <see cref="Boat"/>,
        /// <see cref="Plane"/> and <see cref="Tank"/>. Every one of them changes global engine
        /// state (RC mode, autopilot, contact detonation), so each command runs on a throwaway
        /// vehicle inside a <see cref="MissionScope"/>; the RC block also restores the player,
        /// the detonation flags and the wanted level in a <c>finally</c>.
        /// </summary>
        /// <summary>
        /// Fase 0: comprueba que los catálogos generados existen y que <see cref="Native"/>
        /// ejecuta opcodes por nombre. Crea un ped y un coche con los tipos nuevos y los borra.
        /// </summary>
        private IEnumerator CatalogPhase0Tour()
        {
            CVector origin = Game.Player.Placement.pos;
            Ped ped = default(Ped);
            Car car = default(Car);
            bool carLoaded = false;
            bool weaponLoaded = false;

            Diagnostics.Info("GTASDK.Gameplay Fase 0: Model.Male01=" + Model.Male01 +
                " (ped=" + Model.Male01.IsPed + "), Model.Infernus=" + Model.Infernus +
                " (vehiculo=" + Model.Infernus.IsVehicle + ")");
            Diagnostics.Info("GTASDK.Gameplay Fase 0: WeaponModel.M4=" + WeaponModel.M4 +
                ", ObjectModel.Money=" + ObjectModel.Money);
            Diagnostics.Info("GTASDK.Gameplay Fase 0: ZoneKey.Street3=" + ZoneKey.Street3 +
                ", GxtKey.M_PASS=" + GxtKey.M_PASS);

            Text.SetFont(TextFont.Standard);
            Text.Print("Catalogo tipado: enums, modelos, zonas y GXT.", 3000);
            Text.PrintBig(GxtKey.M_PASS, TextStyle.Middle, 2500);

            try
            {
                yield return Streaming.LoadModel(Model.Male01);
                ped = Ped.Create(PedType.CivMale, Model.Male01,
                    origin + new CVector(2f, 0f, 0.5f), 180f);

                // The weapon is a separate model: without streaming it the ped owns the M4
                // but the game has nothing to draw in his hand.
                yield return Streaming.LoadModel(WeaponModel.M4);
                weaponLoaded = true;
                ped.GiveWeapon(WeaponType.M4, 100);
                ped.SetCurrentWeapon(WeaponType.M4);
                ped.SetAnimGroup(AnimGroup.Gang1);
                ped.SetPersonality(PedStat.Psycho);
                WeaponInfo weapon = ped.GetWeapon((int)WeaponSlot.Slot6);
                Diagnostics.Info("GTASDK.Gameplay Fase 0: ped " + ped + " con WeaponType.M4=" +
                    (int)WeaponType.M4 + ", current=" + ped.CurrentWeapon +
                    ", slot6=" + weapon + " model=#" + weapon.ModelId +
                    ", m4Loaded=" + Streaming.HasModelLoaded(WeaponModel.M4));

                yield return Streaming.LoadModel(Model.Infernus);
                carLoaded = true;
                car = Car.Create(Model.Infernus, origin + new CVector(5f, 0f, 0.5f), 90f);
                car.SetMission(CarMission.None);
                car.SetDrivingStyle(DrivingMode.AvoidCars);
                car.LockDoors(CarLock.Locked);
                bool seatFree = car.IsSeatFree(SeatId.FrontRight);
                Diagnostics.Info("GTASDK.Gameplay Fase 0: coche " + car + " mission=None, " +
                    "driving=AvoidCars, seatFree=" + seatFree);

                bool inZone = Zone.IsPlayerIn(NavZoneKey.Beach2);
                Diagnostics.Info("GTASDK.Gameplay Fase 0: Zone.IsPlayerIn(NavZoneKey.Beach2)=" +
                    inZone);

                bool nativeInZone = Native.Check("IS_PLAYER_IN_ZONE", 0, NavZoneKey.Beach2);
                Diagnostics.Info("GTASDK.Gameplay Fase 0: Native.Check(IS_PLAYER_IN_ZONE, " +
                    "BEACH2)=" + nativeInZone);

                NativeResult coords = Native.Run("GET_PLAYER_COORDINATES", 0);
                Diagnostics.Info("GTASDK.Gameplay Fase 0: Native.Run(GET_PLAYER_COORDINATES)=" +
                    coords.GetFloat(0).ToString("0.00") + ", " +
                    coords.GetFloat(1).ToString("0.00") + ", " +
                    coords.GetFloat(2).ToString("0.00"));

                Native.Call("SET_PLAYER_HEALTH", 0, 100);
                Diagnostics.Info("GTASDK.Gameplay Fase 0: Native.Call(SET_PLAYER_HEALTH) ok; " +
                    "Pad.IsKeyPressed(KeyCode.F7)=" + Pad.IsKeyPressed(KeyCode.F7));

                yield return Wait.Ms(2500);
            }
            finally
            {
                car.Delete();
                ped.Delete();
                if (weaponLoaded)
                    Streaming.ReleaseModel(WeaponModel.M4);
                if (carLoaded)
                    Streaming.ReleaseModel(Model.Infernus);
                Diagnostics.Info("GTASDK.Gameplay Fase 0: ped, coche y modelos m4/infernus " +
                    "liberados");
            }
        }

        /// <summary>
        /// Fase 1 (piloto): ejecuta wrappers generados de <see cref="Ped"/> (clase Sanny
        /// <c>Char</c>) y <see cref="Text"/>. Cubre constructor, acción, condiciones,
        /// propiedades y salidas, sin tocar nada que ya cubra el catálogo curado.
        /// </summary>
        private IEnumerator CatalogPhase1Tour()
        {
            CVector origin = Game.Player.Placement.pos;
            Ped ped = default(Ped);

            Diagnostics.Info("GTASDK.Gameplay Fase 1: wrappers generados de Ped y Text");
            Text.Print("Fase 1: wrappers de Ped y Text. El ped se borra en 2,5 s.", 3000);

            try
            {
                yield return Streaming.LoadModel(Model.Male01);

                // CREATE_CHAR generado: constructor static con x/y/z y salida Char.
                ped = Ped.Create(PedType.CivMale, Model.Male01,
                    origin.X + 1f, origin.Y + 1f, origin.Z + 0.5f);
                ped.SetIdle();

                CVector coords = ped.GetCoordinates();
                CVector offset = ped.GetOffsetInWorldCoords(1f, 0f, 0f);
                int health = ped.GetHealth();
                bool exists = Ped.DoesExist(ped.Handle);
                bool inAnyCar = ped.IsInCar;
                bool inZone = ped.IsInZone(NavZoneKey.Beach2);

                Diagnostics.Info("GTASDK.Gameplay Fase 1: Ped.Create=" + ped +
                    ", GetCoordinates=" + coords.X.ToString("0.0") + ", " +
                    coords.Y.ToString("0.0") + ", " + coords.Z.ToString("0.0") +
                    ", offset=" + offset.X.ToString("0.0") + ", " +
                    offset.Y.ToString("0.0") + ", " + offset.Z.ToString("0.0") +
                    ", GetHealth=" + health + ", DoesExist=" + exists +
                    ", IsInCar=" + inAnyCar + ", IsInZone(BEACH2)=" + inZone);

                // DISPLAY_TEXT y DISPLAY_TEXT_WITH_NUMBER generados (static, GxtKey).
                Text.UseCommands(true);
                Text.Display(0.02f, 0.02f, GxtKey.M_PASS);
                Text.DisplayWithNumber(0.02f, 0.05f, GxtKey.M_PASS, 100);
                Text.ClearPrints();
                Text.UseCommands(false);
                Diagnostics.Info("GTASDK.Gameplay Fase 1: Text.UseCommands, Display, " +
                    "DisplayWithNumber y ClearPrints ejecutados");

                yield return Wait.Ms(2500);
            }
            finally
            {
                ped.Delete();
                Diagnostics.Info("GTASDK.Gameplay Fase 1: ped liberado");
            }
        }

        /// <summary>
        /// Fase 1 (familias): ejecuta wrappers generados de <see cref="Player"/>, <see cref="Car"/>,
        /// <see cref="World"/>, <see cref="Camera"/>, <see cref="Blip"/>, <see cref="Pad"/> y
        /// <see cref="MapObject"/>. Son lecturas y un unico objeto dentro de un
        /// <see cref="MissionScope"/>: la pasada termina en el mismo estado en que empieza.
        /// </summary>
        private IEnumerator TypedFamiliesTour(Car demoCar)
        {
            CVector origin = Game.Player.Placement.pos;
            CVector forward = HorizontalForward(origin);

            Diagnostics.Info("GTASDK.Gameplay Fase 1: familias tipadas " +
                "(Player/Car/World/Camera/Blip/Pad/MapObject)");
            Text.Print("Fase 1: familias tipadas. Mira el log.", 3000);

            // --- Player: lecturas, incluida la unica firma con 6 salidas ----------
            CVector playerCoords = Player.Local.GetCoordinates();
            float playerHeading = Player.Local.GetHeading();
            WeaponType weapon = Player.Local.GetCurrentWeapon();
            int twoWheelsTime, wheelieTime, stoppieTime;
            float twoWheelsDistance, wheelieDistance, stoppieDistance;
            Player.Local.GetWheelieStats(out twoWheelsTime, out twoWheelsDistance,
                out wheelieTime, out wheelieDistance, out stoppieTime, out stoppieDistance);
            bool playerInZone = Player.Local.IsInZone(NavZoneKey.Beach2);
            bool playerInAnyCar = Player.Local.IsInAnyCar;
            Diagnostics.Info("GTASDK.Gameplay Fase 1: Player.GetCoordinates=" +
                playerCoords.X.ToString("0.0") + ", " + playerCoords.Y.ToString("0.0") +
                ", heading=" + playerHeading.ToString("0.0") +
                ", weapon=" + weapon + ", IsInZone(BEACH2)=" + playerInZone +
                ", IsInAnyCar=" + playerInAnyCar +
                ", wheelie(s)=" + (twoWheelsTime / 1000f).ToString("0.0") +
                "/" + (wheelieTime / 1000f).ToString("0.0") +
                "/" + (stoppieTime / 1000f).ToString("0.0"));

            // --- Car: el coche de la demo, si el usuario pulso C antes --------------
            if (demoCar.Exists)
            {
                CVector carCoords = demoCar.GetCoordinates();
                CVector carOffset = demoCar.GetOffsetInWorldCoords(0f, 1f, 0f);
                int color1, color2;
                demoCar.GetColors(out color1, out color2);
                Model carModel = demoCar.GetModel();
                Ped driver = demoCar.GetDriver();
                Diagnostics.Info("GTASDK.Gameplay Fase 1: Car.GetCoordinates=" +
                    carCoords.X.ToString("0.0") + ", " + carCoords.Y.ToString("0.0") +
                    ", offset=" + carOffset.Y.ToString("0.0") +
                    ", GetColors=" + color1 + "/" + color2 +
                    ", GetModel=" + carModel + ", GetSpeed=" +
                    demoCar.GetSpeed().ToString("0.0") +
                    ", pasajeros=" + demoCar.GetNumberOfPassengers() +
                    ", driver=" + driver);
            }
            else
            {
                Diagnostics.Info("GTASDK.Gameplay Fase 1: sin coche; pulsa C y repite L " +
                    "para probar los wrappers de Car");
            }

            // --- World / Camera: queries sin estado --------------------------------
            float groundZ = World.GetGroundZFor3DCoord(origin.X, origin.Y, origin.Z + 2f);
            bool pickupAtCoords = World.IsAnyPickupAtCoords(origin.X, origin.Y, origin.Z);
            bool pointOnScreen = Camera.IsPointOnScreen(origin.X, origin.Y, origin.Z, 2f);
            CVector debugCamera = Camera.GetDebugCoordinates();
            Diagnostics.Info("GTASDK.Gameplay Fase 1: World.GetGroundZFor3DCoord=" +
                groundZ.ToString("0.00") + ", IsAnyPickupAtCoords=" + pickupAtCoords +
                ", Camera.IsPointOnScreen=" + pointOnScreen +
                ", GetDebugCoordinates=" + debugCamera.X.ToString("0.0") + ", " +
                debugCamera.Y.ToString("0.0"));

            // --- Blip generado (ADD_BLIP_FOR_COORD) --------------------------------
            Blip typedBlip = Blip.AddForCoord(origin.X, origin.Y, origin.Z);
            Diagnostics.Info("GTASDK.Gameplay Fase 1: Blip.AddForCoord -> " + typedBlip);
            typedBlip.Remove();

            // --- Pad: sticks y modo de control -------------------------------------
            int leftX, leftY, rightX, rightY;
            Pad.GetPositionOfAnalogueSticks(PadId.Pad1, out leftX, out leftY, out rightX, out rightY);
            int controllerMode = Pad.GetControllerMode();
            bool fireInCar = Pad.IsInCarFireButtonPressed();
            Diagnostics.Info("GTASDK.Gameplay Fase 1: Pad sticks=" + leftX + "/" + leftY +
                " " + rightX + "/" + rightY + ", GetControllerMode=" + controllerMode +
                ", IsInCarFireButtonPressed=" + fireInCar);

            // --- GameRules: solo lecturas de configuracion --------------------------
            int collectables = GameRules.GetCollectablesCollected();
            bool pcVersion = GameRules.IsPcVersion();
            bool french = GameRules.IsFrench();
            bool german = GameRules.IsGerman();
            bool australian = GameRules.IsAustralian();
            bool metrics = GameRules.AreMeasurementsInMeters();
            bool carCheats = GameRules.AreAnyCarCheatsActivated();
            bool saveFinished = GameRules.HasSaveGameFinished();
            Diagnostics.Info("GTASDK.Gameplay Fase 1: GameRules PC=" + pcVersion +
                ", FR=" + french + ", DE=" + german + ", AU=" + australian +
                ", metros=" + metrics + ", cheatsDeCoche=" + carCheats +
                ", partidaTerminada=" + saveFinished + ", coleccionables=" + collectables);

            // --- Roads (clase Sanny Path): ruta de la taxi, reversible -------------
            CVector routePoint = GroundPoint(origin, forward, 8f);
            Roads.AddRoutePoint(1, routePoint.X, routePoint.Y, routePoint.Z);
            Roads.RemoveRoute(1);
            Diagnostics.Info("GTASDK.Gameplay Fase 1: Roads.AddRoutePoint/RemoveRoute(1) en " +
                routePoint.X.ToString("0.0") + ", " + routePoint.Y.ToString("0.0"));

            // --- StuckCarCheck y Shortcut: reversibles -----------------------------
            if (demoCar.Exists)
            {
                StuckCarCheck.Add(demoCar, 5f, 2000);
                bool stuck = StuckCarCheck.IsCarStuck(demoCar);
                StuckCarCheck.Remove(demoCar);
                Diagnostics.Info("GTASDK.Gameplay Fase 1: StuckCarCheck.Add/IsCarStuck=" +
                    stuck + "/Remove ejecutados");

                // 014B devuelve el indice del generador; se apaga en el acto para no
                // dejar trafico nuevo en la partida (VC no tiene "borrar generador").
                CVector generatorPoint = GroundPoint(origin, forward, 12f);
                int generatorsBefore = CCarGenerator.NumCarGenerators;
                CarGenerator generator = CarGenerator.Create(generatorPoint.X,
                    generatorPoint.Y, generatorPoint.Z, 0f, demoCar.GetModel(),
                    0, 0, false, 0, 0, 30000, 60000);
                if (generator.Exists)
                {
                    CCarGenerator native = CCarGenerator.GetCarGenerator(generator.Handle);
                    generator.Switch(0);
                    bool enabledAfterSwitch = native.Enabled != 0;
                    native.SwitchOff();
                    Diagnostics.Info("GTASDK.Gameplay Fase 1: CarGenerator.Create=" +
                        generator + ", NumCarGenerators " + generatorsBefore + "->" +
                        CCarGenerator.NumCarGenerators + ", Switch(0) deja Enabled=" +
                        enabledAfterSwitch + ", SwitchOff deja Enabled=" +
                        (native.Enabled != 0));
                }
            }

            CVector pickup = GroundPoint(origin, forward, 16f);
            CVector dropoff = GroundPoint(origin, forward, 60f);
            TaxiShortcut.SetPickupPoint(pickup.X, pickup.Y, pickup.Z, 0f);
            TaxiShortcut.SetDropoffPointForMission(dropoff.X, dropoff.Y, dropoff.Z, 0f);
            TaxiShortcut.SetUpTaxi(pickup.X, pickup.Y, pickup.Z, 0f,
                dropoff.X, dropoff.Y, dropoff.Z, 0f);
            TaxiShortcut.ClearTaxi();
            Diagnostics.Info("GTASDK.Gameplay Fase 1: TaxiShortcut.SetPickupPoint/" +
                "SetDropoffPointForMission/SetUpTaxi/ClearTaxi ejecutados");

            // --- KillFrenzy: solo la condicion de estado ---------------------------
            int frenzyStatus = KillFrenzy.ReadStatus();
            Diagnostics.Info("GTASDK.Gameplay Fase 1: KillFrenzy.ReadStatus=" + frenzyStatus);

            // --- MapObject tipado, borrado por el scope ----------------------------
            using (MissionScope.Begin("Familias"))
            {
                Model objectModel;
                if (TryFindObjectModel(out objectModel))
                {
                    yield return Streaming.LoadModel(objectModel);

                    CVector point = GroundPoint(origin, forward, 4f);
                    MapObject mapObject = MapObject.Create(objectModel,
                        point.X, point.Y, point.Z);
                    CVector objectCoords = mapObject.GetCoordinates();
                    float objectHeading = mapObject.GetHeading();
                    bool collided = mapObject.HasCollidedWithAnything;
                    Diagnostics.Info("GTASDK.Gameplay Fase 1: MapObject.Create=" + mapObject +
                        " (" + objectModel + "), GetCoordinates=" +
                        objectCoords.X.ToString("0.0") + ", " + objectCoords.Y.ToString("0.0") +
                        ", GetHeading=" + objectHeading.ToString("0.0") +
                        ", HasCollidedWithAnything=" + collided +
                        "; el scope lo borra al cerrar");
                }
                else
                {
                    Diagnostics.Info("GTASDK.Gameplay Fase 1: sin modelo de objeto comun; " +
                        "MapObject no probado");
                }
            }

            Text.Print("Fase 1: familias tipadas OK (mira el log).", 2500);
            yield return Wait.Ms(1500);
        }

        private IEnumerator SpecialVehicleTour()
        {
            CVector origin = Game.Player.Placement.pos;
            CVector forward = HorizontalForward(origin);

            Diagnostics.Info("GTASDK.Gameplay: vehículos especiales desde " +
                origin.X.ToString("0.0") + ", " + origin.Y.ToString("0.0"));
            Text.Print("Vehículos especiales: RC, helicóptero, barco, avión y tanque.", 5000);

            int wanted = Player.Local.WantedLevel;
            bool playerInPlatform = false;
            bool rcActive = false;
            bool cameraHeld = false;
            Car platform = default(Car);

            using (MissionScope.Begin("Especiales"))
            {
                try
                {
                    // --- RC -------------------------------------------------------
                    // 010C is meant for a player who is inside a vehicle, and both 010C and
                    // 046E crash if the RC model is not loaded. Warp the player into a
                    // throwaway car instead of touching the car the user may be driving.
                    if (Player.Local.Ped.IsOnFoot)
                    {
                        Text.Print("RC: cargando landstal, rcbandit y rcgoblin...", 4000);
                        yield return Streaming.LoadModel("landstal");
                        yield return Streaming.LoadModel("rcbandit");
                        yield return Streaming.LoadModel("rcgoblin");

                        CVector platformPosition = GroundPoint(origin, forward, 3f);
                        platform = Car.Create("landstal", platformPosition, 0f);
                        Player.Local.WarpIntoCar(platform);
                        playerInPlatform = true;
                        yield return WaitWithAbort(0.5f);

                        Rc.SetDetonate(false);
                        Rc.SetDetonateOnContact(false);

                        // CRemote::GivePlayerRemoteControlledCar always creates a CAutomobile
                        // and snaps it to the ground, so keep the Bandit far enough away that
                        // blowing it up cannot reach the player (0409 is a real explosion).
                        CVector rcPosition = GroundPoint(origin, forward, 30f);
                        Rc.GiveCar(rcPosition, 0f);
                        rcActive = true;
                        yield return WaitWithAbort(1f);
                        Car rcCar = Rc.GetCar();
                        LogSpecialVehicle("rc 010C (bandit)", rcCar);
                        int rcCarHandle = rcCar.Handle;

                        Rc.SetDetonate(true);
                        Rc.SetDetonateOnContact(false);
                        Diagnostics.Info("GTASDK.Gameplay: rc 048A/04D6 detonate=true contacto=false");
                        Rc.BlowUpBuggy();
                        yield return WaitWithAbort(3f);
                        rcActive = false;
                        Car afterBlow = Rc.GetCar();
                        Diagnostics.Info("GTASDK.Gameplay: rc 0409 detonado; coche=" + afterBlow +
                            " mismo=" + (afterBlow.Exists && afterBlow.Handle == rcCarHandle));
                        // The RC explosion counts as the player's action; drop the stars so the
                        // rest of the batch is not interrupted by cops. The finally restores
                        // whatever level the player had before pressing V.
                        Player.Local.ClearWantedLevel();

                        // 046E with a different RC model, and the quiet exit (04DB). Keep it
                        // close so the log proves the model substitution; no explosion here.
                        Rc.SetDetonate(false);
                        Rc.SetDetonateOnContact(false);
                        CVector goblinPosition = GroundPoint(origin, forward, 12f);
                        Rc.GiveModel("rcgoblin", goblinPosition, 0f);
                        rcActive = true;
                        yield return WaitWithAbort(1f);
                        Car rcGoblin = Rc.GetCar();
                        LogSpecialVehicle("rc 046E (goblin)", rcGoblin);
                        int rcGoblinHandle = rcGoblin.Handle;

                        Rc.RemoveBuggy();
                        yield return WaitWithAbort(3f);
                        rcActive = false;
                        Car afterRemove = Rc.GetCar();
                        Diagnostics.Info("GTASDK.Gameplay: rc 04DB salido; coche=" + afterRemove +
                            " mismo=" + (afterRemove.Exists && afterRemove.Handle == rcGoblinHandle));

                        // Back on foot for the rest of the batch: a player left in the
                        // platform car could drive it into the tank or the heli.
                        if (!_stopRequested)
                        {
                            Player.Local.WarpFromCarTo(origin);
                            playerInPlatform = false;
                            yield return WaitWithAbort(0.3f);
                            platform.Delete();
                        }
                    }
                    else
                    {
                        Diagnostics.Warn("GTASDK.Gameplay: RC omitido; pulsa V a pie (010C " +
                            "espera al jugador en un vehículo y la demo lo mete ella misma).");
                        Text.Print("RC omitido: baja del coche y pulsa V otra vez.", 5000);
                    }

                    // --- Heli -----------------------------------------------------
                    if (!_stopRequested)
                    {
                        Text.Print("Helicóptero: cargando hunter (espera el rotor)...", 4000);
                        yield return Streaming.LoadModel("hunter");

                        // CAutomobile::ProcessControl only spins the rotor up to 0.22 at
                        // 0.001 per frame, and CCarCtrl::SteerAIHeliTowardsTargetCoors does
                        // nothing until m_aWheelSpeed[1] > 0.15. Spawned 50 m up, the Hunter
                        // hit the ground before the rotor was ready. Start just above the
                        // road, let it spin up on screen and only then fly with 04A2.
                        CVector heliStart = GroundPoint(origin, forward, 35f);
                        heliStart.Z += 1.5f;
                        CVector heliTarget = AirPoint(origin, forward, 110f, 35f);
                        Car heli = Car.Create("hunter", heliStart, 0f);
                        Blip.AddForCar(heli, BlipColor.Cyan);
                        Camera.PointAt(heli, Camera.ModeCamOnAString, Camera.SwitchJumpCut);
                        cameraHeld = true;
                        LogSpecialVehicle("heli creado (hunter)", heli);

                        Heli.SetStabiliser(heli, true);
                        Heli.SetOrientation(heli, 90f);
                        yield return WaitWithAbort(0.5f);
                        Heli.ClearOrientation(heli);
                        Diagnostics.Info("GTASDK.Gameplay: heli 04DF/04D0/04D1 estabilizador y " +
                            "orientación aplicados");
                        LogCamera("heli", heli);

                        CVector heliBefore = heli.Exists ? heli.Position : heliStart;
                        Heli.GotoCoords(heli, heliTarget, 30);
                        yield return WaitWithAbort(3f);
                        LogSpecialVehicle("heli 3 s de 04A2 (rotor)", heli, heliBefore);
                        yield return WaitWithAbort(4f);
                        LogSpecialVehicle("heli 7 s de 04A2 (vuelo)", heli, heliBefore);

                        Heli.FireHunterGun(heli);
                        yield return WaitWithAbort(0.5f);
                        Heli.MakeComeCrashingDown(heli);
                        yield return WaitWithAbort(2.5f);
                        LogSpecialVehicle("heli tras 0564", heli);
                        Camera.RestoreJumpCut();
                        cameraHeld = false;
                        heli.Delete();
                        Diagnostics.Info("GTASDK.Gameplay: heli ejercitado (04A2/04D0/04D1/" +
                            "04DF/0541/0564)");
                    }

                    // --- Boat -----------------------------------------------------
                    CVector water = default(CVector);
                    bool hasWater = !_stopRequested && TryFindWaterNear(origin, out water);
                    if (!_stopRequested)
                    {
                        if (hasWater)
                        {
                            Text.Print("Barco: cargando speeder...", 4000);
                            yield return Streaming.LoadModel("speeder");

                            // The search already returned the surface level (no waves) plus
                            // WATER_Z_OFFSET, so the hull starts floating. Use the boat camera
                            // (MODE_BEHINDBOAT); MODE_CAM_ON_A_STRING is for land/air vehicles.
                            CVector boatStart = water;
                            Car boat = Car.Create("speeder", boatStart, 0f);
                            Blip.AddForCar(boat, BlipColor.LightBlue);
                            Camera.PointAt(boat, Camera.ModeBehindBoat, Camera.SwitchJumpCut);
                            cameraHeld = true;
                            LogSpecialVehicle("barco creado (speeder)", boat);
                            Diagnostics.Info("GTASDK.Gameplay: barco en agua detectada en " +
                                water.X.ToString("0.0") + ", " + water.Y.ToString("0.0") +
                                " (nivel " + (water.Z - CWaterLevel.WaterZOffset).ToString("0.0") +
                                ", a " + HorizontalDistance(origin, water).ToString("0") + " m)");
                            yield return WaitWithAbort(0.3f);
                            LogCamera("barco", boat);

                            CVector outward = HorizontalDirection(origin, water);
                            CVector boatTarget = new CVector(water.X + outward.X * 80f,
                                water.Y + outward.Y * 80f, water.Z);
                            Boat.SetCruiseSpeed(boat, 20f);
                            CVector boatBefore = boat.Exists ? boat.Position : boatStart;
                            Boat.Goto(boat, boatTarget);
                            yield return WaitWithAbort(3f);
                            LogSpecialVehicle("barco tras 3 s de 02D3", boat, boatBefore);

                            Boat.Anchor(boat, true);
                            yield return WaitWithAbort(0.5f);
                            Boat.Anchor(boat, false);
                            Boat.Stop(boat);
                            Diagnostics.Info("GTASDK.Gameplay: barco 0323/02D4 anclado, " +
                                "desanclado y motor apagado");
                            Camera.RestoreJumpCut();
                            cameraHeld = false;
                            boat.Delete();
                        }
                        else
                        {
                            Diagnostics.Warn("GTASDK.Gameplay: sin agua a menos de 640 m; " +
                                "el barco se omite. Pulsa V cerca de la costa para probarlo.");
                            Text.Print("Barco omitido: no hay agua cerca. Prueba V en la costa.",
                                5000);
                        }
                    }

                    // --- Plane ----------------------------------------------------
                    if (!_stopRequested)
                    {
                        Text.Print("Avión: cargando deaddodo...", 4000);
                        yield return Streaming.LoadModel("deaddodo");

                        // In VC the only `plane` model is `deaddodo` (a CPlane tied to
                        // data/paths/flight2.dat); `skimmer` is a CBoat and `dodo` is not in
                        // the stock .ide. 04D2 can be called on the CPlane without an AV, but
                        // CPlane::ProcessControl always wins and keeps it on the banner route.
                        // Let the first frame snap it to that route before focusing the camera.
                        CVector planeStart;
                        if (hasWater)
                            planeStart = new CVector(water.X, water.Y, 100f);
                        else
                            planeStart = new CVector(origin.X, origin.Y, origin.Z + 120f);
                        CVector planeTarget = new CVector(planeStart.X + forward.X * 250f,
                            planeStart.Y + forward.Y * 250f, planeStart.Z);
                        Car plane = Car.Create("deaddodo", planeStart, 0f);
                        Blip.AddForCar(plane, BlipColor.Magenta);
                        yield return WaitWithAbort(0.5f);
                        Camera.PointAt(plane, Camera.ModeCamOnAString, Camera.SwitchJumpCut);
                        cameraHeld = true;
                        yield return WaitWithAbort(0.3f);
                        LogCamera("avión", plane);
                        LogSpecialVehicle("avión en ruta de pancarta (deaddodo)", plane);

                        CVector planeBefore = plane.Exists ? plane.Position : planeStart;
                        Plane.GotoCoords(plane, planeTarget, 40);
                        yield return WaitWithAbort(1f);
                        LogSpecialVehicle("avión 1 s de 04D2", plane, planeBefore);
                        yield return WaitWithAbort(2f);
                        LogSpecialVehicle("avión 3 s de 04D2 (ruta CPlane)", plane, planeBefore);
                        Camera.RestoreJumpCut();
                        cameraHeld = false;
                        plane.Delete();
                        Diagnostics.Info("GTASDK.Gameplay: avión ejercitado (04D2) sobre CPlane; " +
                            "la ruta flight2.dat manda sobre el destino");
                    }

                    // --- Tank -----------------------------------------------------
                    if (!_stopRequested)
                    {
                        Text.Print("Tanque: cargando rhino...", 4000);
                        yield return Streaming.LoadModel("rhino");

                        // In front of the player, not off to the right, and long enough to
                        // actually see it (the old 0.3 s hold was impossible to notice).
                        CVector tankPosition = GroundPoint(origin, forward, 14f);
                        tankPosition.Z += 0.5f;
                        Car tank = Car.Create("rhino", tankPosition, 0f);
                        Blip.AddForCar(tank, BlipColor.Red);
                        Camera.PointAt(tank, Camera.ModeCamOnAString, Camera.SwitchJumpCut);
                        cameraHeld = true;
                        yield return WaitWithAbort(0.3f);
                        LogCamera("tanque", tank);
                        LogSpecialVehicle("tanque creado (rhino)", tank);

                        Tank.SetDetonateCars(tank, true);
                        yield return WaitWithAbort(2f);
                        Diagnostics.Info("GTASDK.Gameplay: tanque 0493 contacto=true");
                        Tank.SetDetonateCars(tank, false);
                        yield return WaitWithAbort(2f);
                        Diagnostics.Info("GTASDK.Gameplay: tanque 0493 contacto=false");
                        Camera.RestoreJumpCut();
                        cameraHeld = false;
                        tank.Delete();
                    }

                    if (!_stopRequested)
                    {
                        Diagnostics.Info("GTASDK.Gameplay: vehículos especiales terminados; el " +
                            "scope limpia coches y modelos");
                        Text.Print("Vehículos especiales probados: RC, helicóptero, barco, " +
                            "avión y tanque.", 6000);
                    }
                }
                finally
                {
                    if (Game.IsPlaying)
                    {
                        try
                        {
                            // The script camera is an override; leaving it attached to a
                            // car that the scope is about to delete would leave a dangling
                            // target.
                            if (cameraHeld)
                            {
                                Camera.RestoreJumpCut();
                                cameraHeld = false;
                            }

                            // Leaving RC mode is mandatory: otherwise the camera stays on the
                            // RC vehicle even after the demo has ended.
                            if (rcActive)
                            {
                                Diagnostics.Info("GTASDK.Gameplay: saliendo del modo RC en la " +
                                    "limpieza");
                                Rc.RemoveBuggy();
                            }

                            Rc.SetDetonate(false);
                            Rc.SetDetonateOnContact(false);

                            if (playerInPlatform && Player.Local.Exists)
                                Player.Local.WarpFromCarTo(origin);

                            Player.Local.SetWantedLevel(wanted);
                        }
                        catch (Exception e)
                        {
                            Diagnostics.Warn("GTASDK.Gameplay: limpieza de vehículos " +
                                "especiales: " + e.Message);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Waits for game time while keeping <b>U</b> alive. The plain <see cref="Wait.Ms"/>
        /// does not look at the keyboard, and the RC sequence needs an abort that still runs
        /// the <c>finally</c> that leaves RC mode.
        /// </summary>
        private IEnumerator WaitWithAbort(float seconds)
        {
            int steps = (int)(seconds * 10f);
            for (int i = 0; i < steps; i++)
            {
                if (!Game.IsPlaying || _stopRequested)
                    yield break;

                if (Game.Input.IsKeyJustPressed(Keys.U))
                {
                    _stopRequested = true;
                    yield break;
                }

                yield return Wait.Ms(100);
            }
        }

        /// <summary>A ground-level point <paramref name="meters"/> ahead of the player.</summary>
        private static CVector GroundPoint(CVector origin, CVector forward, float meters)
        {
            CVector point = new CVector(origin.X + forward.X * meters,
                origin.Y + forward.Y * meters, 0f);
            point.Z = World.GroundZ(point.X, point.Y) + 0.5f;
            return point;
        }

        /// <summary>An airborne point <paramref name="meters"/> ahead and above the ground.</summary>
        private static CVector AirPoint(CVector origin, CVector forward, float meters,
            float height)
        {
            CVector point = new CVector(origin.X + forward.X * meters,
                origin.Y + forward.Y * meters, 0f);
            point.Z = World.GroundZ(point.X, point.Y) + height;
            return point;
        }

        /// <summary>Normalised 2D direction from <paramref name="from"/> to <paramref name="to"/>.</summary>
        private static CVector HorizontalDirection(CVector from, CVector to)
        {
            float dx = to.X - from.X;
            float dy = to.Y - from.Y;
            float length = (float)System.Math.Sqrt((double)dx * dx + (double)dy * dy);
            if (length < 0.0001f)
                return new CVector(0f, 1f, 0f);
            return new CVector(dx / length, dy / length, 0f);
        }

        /// <summary>Horizontal (X/Y) distance between two points.</summary>
        private static float HorizontalDistance(CVector from, CVector to)
        {
            float dx = to.X - from.X;
            float dy = to.Y - from.Y;
            return (float)System.Math.Sqrt((double)dx * dx + (double)dy * dy);
        }

        /// <summary>Normalised 2D forward vector of the player, safe at 0,0.</summary>
        private static CVector HorizontalForward(CVector origin)
        {
            CVector forward = Game.Player.Placement.at;
            forward.Z = 0f;
            float length = (float)System.Math.Sqrt((double)forward.X * forward.X +
                (double)forward.Y * forward.Y);
            if (length < 0.0001f)
                return new CVector(0f, 1f, 0f);
            return new CVector(forward.X / length, forward.Y / length, 0f);
        }

        /// <summary>
        /// Finds open water near the player using the real water table. The old check
        /// (<c>CWorld::FindGroundZFor3DCoord</c> returning <c>false</c>) also accepted points
        /// outside the map, which is how the boat ended up under it.
        /// </summary>
        /// <remarks>
        /// A point qualifies when <see cref="CWaterLevel.GetWaterLevelNoWaves"/> finds a water
        /// block (surface level, no waves) <b>and</b> there is no collision above that surface
        /// (a 32 m water sector can also contain pavement, a pier or the beach). Rings start at
        /// 80 m and stop at 640 m so the boat lands in the sea but stays near the player. The
        /// returned point already includes <see cref="CWaterLevel.WaterZOffset"/> so the hull
        /// starts floating, not buried.
        /// </remarks>
        private static bool TryFindWaterNear(CVector origin, out CVector water)
        {
            IntPtr ground = System.Runtime.InteropServices.Marshal.AllocHGlobal(4);
            try
            {
                for (int distance = 80; distance <= 640; distance += 80)
                {
                    for (int angle = 0; angle < 360; angle += 10)
                    {
                        double radians = angle * System.Math.PI / 180.0;
                        float x = origin.X + (float)System.Math.Cos(radians) * distance;
                        float y = origin.Y + (float)System.Math.Sin(radians) * distance;

                        // Stay inside the playable map; off-map sectors are all ocean.
                        if (x < CWorld.WorldMinX || x >= CWorld.WorldMaxX ||
                            y < CWorld.WorldMinY || y >= CWorld.WorldMaxY)
                        {
                            continue;
                        }

                        float level;
                        if (!CWaterLevel.GetWaterLevelNoWaves(x, y, out level))
                            continue;

                        // The water table is per 32 m sector: reject a point whose collision
                        // reaches above the surface (shore, seawall, pier, bridge).
                        Memory.WriteByte(ground.ToInt32(), 0);
                        CWorld.FindGroundZFor3DCoord(x, y, level + 2f, ground);
                        if (Memory.ReadByte(ground.ToInt32()) != 0)
                            continue;

                        water = new CVector(x, y, level + CWaterLevel.WaterZOffset);
                        return true;
                    }
                }
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.FreeHGlobal(ground);
            }

            water = default(CVector);
            return false;
        }

        /// <summary>Logs handle, position, health and native appearance of a vehicle.</summary>
        private static void LogSpecialVehicle(string phase, Car car)
        {
            LogSpecialVehicle(phase, car, null);
        }

        /// <summary>
        /// Same as <see cref="LogSpecialVehicle(string,Car)"/>, plus how far it moved from
        /// <paramref name="before"/> (used to prove the autopilot opcodes actually did something).
        /// </summary>
        private static void LogSpecialVehicle(string phase, Car car, CVector? before)
        {
            if (!car.Exists)
            {
                Diagnostics.Info("GTASDK.Gameplay: " + phase + ": vehículo inválido (" +
                    car.Handle + ")");
                return;
            }

            CVector position = car.Position;
            string moved = "";
            if (before.HasValue)
            {
                float dx = position.X - before.Value.X;
                float dy = position.Y - before.Value.Y;
                float dz = position.Z - before.Value.Z;
                float distance = (float)System.Math.Sqrt((double)dx * dx + (double)dy * dy +
                    (double)dz * dz);
                moved = " avance=" + distance.ToString("0.0") + "m";
            }

            Diagnostics.Info("GTASDK.Gameplay: " + phase + ": " + car +
                " modelo=" + car.Model +
                " pos=" + position.X.ToString("0.0") + ", " + position.Y.ToString("0.0") +
                ", " + position.Z.ToString("0.0") +
                " salud=" + car.Health.ToString("0") +
                " estado=" + (car.Raw != null ? car.Raw.State.ToString() : "?") +
                " velocidad=" + car.Speed.ToString("0.00") +
                " tipo=" + (car.Raw != null ? car.Raw.GetVehicleAppearance().ToString() : "?") +
                moved);
        }

        /// <summary>
        /// Logs the real camera position relative to <paramref name="car"/> after a script-camera
        /// change. If the camera is still next to the player, this line makes it obvious.
        /// </summary>
        private static void LogCamera(string phase, Car car)
        {
            if (!car.Exists)
                return;

            CVector cam = Camera.Position;
            CVector position = car.Position;
            float dx = cam.X - position.X;
            float dy = cam.Y - position.Y;
            float dz = cam.Z - position.Z;
            float distance = (float)System.Math.Sqrt((double)dx * dx + (double)dy * dy +
                (double)dz * dz);
            Diagnostics.Info("GTASDK.Gameplay: cámara " + phase + ": cam=" +
                cam.X.ToString("0.0") + ", " + cam.Y.ToString("0.0") + ", " +
                cam.Z.ToString("0.0") + " vehículo=" + position.X.ToString("0.0") + ", " +
                position.Y.ToString("0.0") + ", " + position.Z.ToString("0.0") +
                " distancia=" + distance.ToString("0.0") + "m");
        }

        /// <summary>
        /// Finds a public phone: first at the player, then at the known Ocean Beach phone.
        /// Returns an invalid <see cref="Phone"/> if none is within the game's 100 m grab radius.
        /// </summary>
        private static Phone FindPhoneNear(CVector origin)
        {
            Phone phone = Phone.Grab(origin);
            if (phone.Exists)
                return phone;

            return Phone.Grab(KnownPhone);
        }

        /// <summary>True when the reserved booth is close enough for the camera to hear it.</summary>
        private static bool IsPhoneClose(Phone phone, CVector position)
        {
            try
            {
                CVector booth = phone.Position;
                float dx = booth.X - position.X;
                float dy = booth.Y - position.Y;
                return dx * dx + dy * dy <= 60f * 60f;
            }
            catch (GameplayException)
            {
                return false;
            }
        }

        /// <summary>
        /// Dumps the native booth state around each transition: state, the visible-to-camera
        /// byte at 0x30, the ring half, the global pick-up/callback pointers and the
        /// camera/player distance. Diagnostic helper for the phone cadence (§5.22); useful
        /// whenever the stateful batch changes.
        /// </summary>
        private static void LogPhoneState(string phase, Phone phone)
        {
            if (!phone.Exists)
            {
                Diagnostics.Info("GTASDK.Gameplay: teléfono " + phone + " " + phase +
                    ": handle inválido");
                return;
            }

            CPhoneInfo info = CPhoneInfo.Instance;
            CPhone raw = info.GetPhone(phone.Handle);
            CVector booth = raw.Pos;
            CVector camera = CCamera.TheCamera.GetGameCamPosition();
            CVector player = Game.Player.Placement.pos;

            float cameraDx = booth.X - camera.X;
            float cameraDy = booth.Y - camera.Y;
            float cameraDz = booth.Z - camera.Z;
            float cameraDistance = (float)System.Math.Sqrt(
                cameraDx * cameraDx + cameraDy * cameraDy + cameraDz * cameraDz);

            float playerDx = booth.X - player.X;
            float playerDy = booth.Y - player.Y;
            float playerDistance = (float)System.Math.Sqrt(
                playerDx * playerDx + playerDy * playerDy);

            int flags = Memory.ReadByte(raw.BaseAddress + 0x30);
            int callBackPed = Memory.ReadInt32(CPhoneInfo.CallBackPedAddress);
            int displaying = Memory.ReadInt32(CPhoneInfo.PhoneDisplayingMessagesAddress);
            int gameTime = CTimer.TimeInMilliseconds;

            Diagnostics.Info("GTASDK.Gameplay: teléfono " + phone + " " + phase +
                ": state=" + raw.State +
                " visible=" + ((flags & 0x01) != 0) +
                " half=" + (((gameTime / PhoneRingHalfMs) % 2 == 1) ? "ring" : "silent") +
                " gameTime=" + gameTime +
                " pickingUp=" + CPhoneInfo.PickingUpPhone +
                " callBackPed=0x" + callBackPed.ToString("X") +
                " displaying=" + CPhoneInfo.DisplayingPhoneMessage +
                " displayPtr=0x" + displaying.ToString("X") +
                " camera=" + cameraDistance.ToString("0.0") + "m" +
                " player=" + playerDistance.ToString("0.0") + "m");
        }

        /// <summary>True during the shaking half of the 1880 ms ring cycle.</summary>
        private static bool PhoneRingingHalf
        {
            get { return (CTimer.TimeInMilliseconds / PhoneRingHalfMs) % 2 == 1; }
        }

        /// <summary>
        /// Tries the known object model names and returns the first one that exists in this
        /// build as a simple/clump object. Avoids hardcoding one name that may not be in a modded
        /// <c>.ide</c>.
        /// </summary>
        private static bool TryFindObjectModel(out Model model)
        {
            for (int i = 0; i < ObjectCandidates.Length; i++)
            {
                try
                {
                    Model candidate = Model.Find(ObjectCandidates[i]);
                    if (!candidate.IsValid || candidate.IsPed || candidate.IsVehicle)
                        continue;
                    if (candidate.Type != eModelInfoType.MODEL_INFO_SIMPLE &&
                        candidate.Type != eModelInfoType.MODEL_INFO_CLUMP)
                        continue;

                    model = candidate;
                    return true;
                }
                catch (GameplayException)
                {
                    // Name absent from this .ide: try the next candidate.
                }
            }

            model = default(Model);
            return false;
        }
    }
}
