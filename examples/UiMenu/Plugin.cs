using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;

namespace UiMenu
{
    /// <summary>
    /// Ejemplo de UI externa: el menu se disena en Visual Studio (MenuForm.cs +
    /// MenuForm.Designer.cs), y <see cref="UiWindow{TForm}"/> se encarga del hilo STA, el
    /// foco, la posicion, <see cref="UiMode"/> y el control del jugador.
    ///
    /// <para>
    /// NUM7 lo abre y lo cierra. Los botones no tocan el juego: encolan la accion con
    /// <c>RunInGame</c> y el tick la ejecuta en el hilo correcto.
    /// </para>
    /// </summary>
    [PluginInfo(
        Id = "UiMenu",
        Name = "UI menu example",
        Author = "GTABridge",
        Version = "1.0.0",
        Game = "VC",
        Description = "A WinForms menu over the game, hosted by UiWindow.")]
    public sealed class Plugin : VCPlugin, IPlugin
    {
        // A menu does not need 60 updates per second.
        private const int RefreshEvery = 6;

        private int _tick;

        public void OnTick()
        {
            // One call: the key opens it and closes it, and the helper keeps the UI mode.
            UiWindow<MenuForm>.Tick(Keys.NumPad7);

            if (!UiWindow<MenuForm>.IsOpen || _tick++ % RefreshEvery != 0)
                return;

            // Read on the game thread. The window thread only receives these copies: it
            // must never touch Game, Player, Clock or Zone by itself.
            float health = Player.Local.Health;
            float armour = Player.Local.Armour;
            int money = Game.PlayerInfo.Money;
            int wanted = Player.Local.WantedLevel;
            int hours = Clock.Hours;
            int minutes = Clock.Minutes;
            string zone = Zone.NameAt(Player.Local.Position);

            UiWindow<MenuForm>.Post(delegate (MenuForm form)
            {
                form.SetStatus(health, armour, money, wanted, hours, minutes, zone);
            });
        }

        public void OnDraw()
        {
        }

        public void Shutdown()
        {
            // Back to the frontend: never leave the cursor or the player control taken.
            UiWindow<MenuForm>.Shutdown();
        }
    }
}
