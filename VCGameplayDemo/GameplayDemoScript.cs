using System.Collections;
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
    /// </summary>
    [PluginInfo(Author = "GTASDK.NET", Version = "0.9.0", Id = "VCGameplayDemo", Game = "VC",
        Hotkeys = "F9,U",
        Description = "Ejemplo mínimo de GTASDK.Gameplay: streaming explícito, ped con arma, " +
            "blip, coche, texto, esfera y limpieza. F9 monta/limpia el ejemplo; U sale.")]
    public sealed class GameplayDemoScript : Script
    {
        private bool _built;
        private Ped _ped;
        private Blip _pedBlip;
        private Car _car;
        private Blip _carBlip;

        protected override IEnumerator Main()
        {
            yield return Wait.Until(() => Game.IsPlaying);
            Diagnostics.Info("GTASDK.Gameplay: ejemplo listo; F9 monta/limpia el ejemplo, U sale");

            while (!Game.Input.IsKeyJustPressed(Keys.U))
            {
                if (!Game.IsPlaying)
                {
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

                yield return null;
            }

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
            _built = false;
            _ped = default(Ped);
            _pedBlip = default(Blip);
            _car = default(Car);
            _carBlip = default(Blip);
            Diagnostics.Info("GTASDK.Gameplay: nueva partida/carga; ejemplo reiniciado");
        }
    }
}
