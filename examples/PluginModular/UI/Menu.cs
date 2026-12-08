using System;
using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;

namespace PluginModular
{
    /// <summary>
    /// Custom in-game menu. It is not a WinForms window: it is drawn with the HUD and
    /// handled with <see cref="Game.Mouse"/> inside a <see cref="UiMode"/>.
    ///
    /// <see cref="UiMode"/> does two things while it lives: it shows the system cursor and
    /// zeroes the pad state, so moving the mouse does not turn the camera or fire.
    /// Closing it restores the cursor and camera without the usual jump of entering or leaving
    /// a menu.
    /// </summary>
    internal sealed class Menu
    {
        private const float Ancho = 300f;
        private const float AltoFila = 30f;

        private readonly Contador _contador;
        private readonly string[] _opciones =
        {
            "1. Give 1000 $",
            "2. Heal the player",
            "3. Create an Infernus",
            "4. Close the menu",
        };

        private UiMode _ui;

        public Menu(Contador contador)
        {
            _contador = contador;
        }

        private bool Abierto
        {
            get { return _ui != null; }
        }

        /// <summary>One tick per frame, on the game thread (called by the coroutine).</summary>
        public void Tick()
        {
            if (Game.Input.IsKeyJustPressed(Keys.B))
            {
                if (Abierto)
                    Close();
                else
                    Open();
                return;
            }

            if (!Abierto)
                return;

            // If the game closed the UI (death, loading, MissionScope), the scope is no longer valid.
            if (!UiMode.IsActive)
            {
                _ui = null;
                return;
            }

            if (!Game.Mouse.JustPressed(MouseButton.Left))
                return;

            CVector2D punto = Game.Mouse.Position;
            float x = X();
            float y = Y();
            for (int i = 0; i < _opciones.Length; i++)
            {
                float fila = y + i * AltoFila;
                if (punto.X >= x && punto.X <= x + Ancho &&
                    punto.Y >= fila && punto.Y <= fila + AltoFila)
                {
                    Ejecutar(i);
                    return;
                }
            }
        }

        /// <summary>Per-frame drawing, from <c>OnDraw</c> (after the game HUD).</summary>
        public void Draw()
        {
            if (!Abierto || !Game.IsPlaying)
                return;

            float x = X();
            float y = Y();

            Hud.DrawRect(x - 12f, y - 12f, Ancho + 24f,
                _opciones.Length * AltoFila + 52f, 0, 0, 0, 170);
            Game.Hud.Print("PluginModular", x, y - 4f, 1.1f);

            for (int i = 0; i < _opciones.Length; i++)
                Game.Hud.Print(_opciones[i], x + 6f, y + i * AltoFila + 5f);

            Game.Hud.Print(
                "Actions: " + _contador.Total + "  \u00b7  B: close",
                x, y + _opciones.Length * AltoFila + 8f, 0.85f);
        }

        public void Close()
        {
            if (_ui == null)
                return;

            _ui.Dispose();
            _ui = null;
            Diagnostics.Info("PluginModular: menu closed");
        }

        private void Open()
        {
            _ui = UiMode.Begin();
            if (!UiMode.IsActive)
                _ui = null;
            else
                Diagnostics.Info("PluginModular: menu opened");
        }

        private void Ejecutar(int opcion)
        {
            switch (opcion)
            {
                case 0:
                    Player.Local.AddMoney(1000);
                    _contador.Sumar("money +1000");
                    break;

                case 1:
                    Player jugador = Player.Local;
                    jugador.Health = 200f;
                    _contador.Sumar("healed");
                    break;

                case 2:
                    // The Game facade requests the model, waits for streaming and creates the
                    // right native class; in a synchronous menu we cannot yield.
                    CVehicle coche = Game.SpawnVehicle(Model.Infernus);
                    if (coche != null)
                        _contador.Sumar("Infernus created");
                    else
                        Diagnostics.Warn("PluginModular: the Infernus is not loaded yet");
                    break;

                default:
                    Close();
                    break;
            }
        }

        private float X()
        {
            return (Game.Hud.Width - Ancho) * 0.5f;
        }

        private float Y()
        {
            return Game.Hud.Height * 0.25f;
        }
    }
}
