using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;

namespace UiMenu
{
    /// <summary>
    /// Everything the menu paints, in a single object: the plugin reads it on the game thread
    /// and sends it through a <see cref="UiChannel{T}"/>, so the form never needs a method with
    /// one parameter per value.
    /// </summary>
    public struct MenuStatus
    {
        public float Health;
        public float Armour;
        public int Money;
        public int Wanted;
        public int Hours;
        public int Minutes;
        public string Zone;
    }

    /// <summary>
    /// Ejemplo de UI externa: el menu se disena en Visual Studio (MenuForm.cs +
    /// MenuForm.Designer.cs), y <see cref="UiWindow{TForm}"/> se encarga del hilo STA, el
    /// foco, la posicion, <see cref="UiMode"/> y el control del jugador.
    ///
    /// <para>
    /// NUM7 lo abre y lo cierra. El estado viaja por un <see cref="UiChannel{T}"/> tipado y los
    /// botones no tocan el juego: encolan la accion con <c>RunInGame</c> y el tick la ejecuta en
    /// el hilo correcto.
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

            // Read on the game thread. The window thread only receives this copy: it must
            // never touch Game, Player, Clock or Zone by itself.
            MenuStatus status = new MenuStatus
            {
                Health = Player.Local.Health,
                Armour = Player.Local.Armour,
                Money = Game.PlayerInfo.Money,
                Wanted = Player.Local.WantedLevel,
                Hours = Clock.Hours,
                Minutes = Clock.Minutes,
                Zone = Zone.NameAt(Player.Local.Position)
            };

            UiWindow<MenuForm>.Channel<MenuStatus>().Send(status);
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
