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
    ///   <item>Wait for <b>U</b> (or for the game to end) and clean everything up.</item>
    /// </list>
    /// </summary>
    [PluginInfo(Author = "GTASDK.NET", Version = "0.2.0", Id = "VCGameplayDemo", Game = "VC",
        Hotkeys = "U,T,C,R",
        Description = "Demo de GTASDK.Gameplay: ped, arma, blip, texto, coche, territorio, " +
            "misión con limpieza automática y wait.")]
    public sealed class GameplayDemoScript : Script
    {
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
                Text.Print("Ped con M4. T = territorio, C = coche, R = misión, U = salir.", 8000);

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
    }
}
