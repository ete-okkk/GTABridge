using System.Collections;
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
    ///   <item>Wait for <b>U</b> (or for the game to end) and clean everything up.</item>
    /// </list>
    /// </summary>
    [PluginInfo(Author = "GTASDK.NET", Version = "0.4.6", Id = "VCGameplayDemo", Game = "VC",
        Hotkeys = "U,T,C,R,G,B",
        Description = "Demo de GTASDK.Gameplay: ped, arma, blip, texto, coche, territorio, " +
            "misión con limpieza automática, tour del catálogo, lote de estado y wait.")]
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

        protected override IEnumerator Main()
        {
            // Main menu / loading: nothing to do yet.
            yield return Wait.Until(() => Game.IsPlaying);

            Diagnostics.Info("GTASDK.Gameplay: partida detectada; pidiendo male01...");
            Text.Print("GTASDK.Gameplay: cargando male01...", 3000);

            // Explicit streaming, like Sanny: request -> wait -> create.
            yield return Streaming.LoadModel("male01");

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
                Text.Print("Ped con M4. T = territorio, C = coche, R = misión, G = catálogo, B = estado, U = salir.", 8000);

                // One safe sphere and one read-only world query validate the new classes.
                Sphere sphere = Sphere.Create(position, 1f);
                Diagnostics.Info("GTASDK.Gameplay: sphere " + sphere + " creada");
                sphere.Remove();
                Diagnostics.Info("GTASDK.Gameplay: ground Z=" +
                    World.GroundZ(playerPosition.X, playerPosition.Y).ToString("0.00"));

                while (Game.IsPlaying && !_stopRequested &&
                    !Game.Input.IsKeyJustPressed(Keys.U))
                {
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

                    territories.Update(Game.Player.Placement.pos);
                    yield return null;
                }
            }
            finally
            {
                // This runs on a normal end or on an exception. A game restart/load is
                // different: the script is reset without disposing, so the old world is gone
                // and this cleanup is not needed (and must not call opcodes).
                Diagnostics.Info("GTASDK.Gameplay: limpieza (blips, ped, coche, territorios, modelo)");
                territories.Dispose();
                carBlip.Remove();
                car.Delete();
                blip.Remove();
                ped.Delete();
                if (carModelLoaded)
                    Streaming.ReleaseModel("infernus");
                Streaming.ReleaseModel("male01");
            }

            if (Game.IsPlaying)
                Text.Print("GTASDK.Gameplay: demo terminada.", 3000);
        }

        /// <summary>A new game or a load starts the demo from scratch.</summary>
        protected override void OnRestart()
        {
            _stopRequested = false;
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
                    // Diagnostic build (TODO.md §1): dump the native state around every
                    // transition so the next in-game pass can tell which hypothesis is right.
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
