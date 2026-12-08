using System;
using System.Windows.Forms;
using GTABridge;
using GTABridge.Gameplay;
using GTABridge.ViceCity;

namespace UiMenu
{
    /// <summary>
    /// El menu. Es un <see cref="Form"/> normal: todo lo que hay aqui se puede hacer con el
    /// diseñador de Visual Studio. No conoce el hilo del juego ni la posicion.
    ///
    /// <para>
    /// Regla: los clics corren en el hilo de la ventana y nunca tocan el juego. Cada accion
    /// se encola con <c>UiWindow&lt;TForm&gt;.RunInGame</c> y la ejecuta el tick.
    /// </para>
    /// </summary>
    public partial class MenuForm : Form
    {
        public MenuForm()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Pinta el estado que el plugin leyo en el hilo del juego. Se llama desde
        /// <c>UiWindow&lt;MenuForm&gt;.Post</c>, asi que ya corre en el hilo de la ventana.
        /// </summary>
        public void SetStatus(float health, float armour, int money, int wanted, int hours,
            int minutes, string zone)
        {
            status.Text = string.Format(
                "vida {0,3:0}   chaleco {1,3:0}   ${2}\r\n" +
                "buscado {3}   {4:00}:{5:00}   {6}",
                health, armour, money, wanted, hours, minutes, zone);
        }

        #region Acciones

        // Player es una struct: se copia antes de escribir (CS1612).
        private void heal_Click(object sender, EventArgs e)
        {
            UiWindow<MenuForm>.RunInGame(delegate
            {
                Player player = Player.Local;
                player.Health = 100f;
                player.Armour = 100f;
            });
        }

        private void money_Click(object sender, EventArgs e)
        {
            UiWindow<MenuForm>.RunInGame(delegate { Game.PlayerInfo.Money += 1000; });
        }

        private void wanted_Click(object sender, EventArgs e)
        {
            UiWindow<MenuForm>.RunInGame(delegate
            {
                Player player = Player.Local;
                player.WantedLevel = 0;
            });
        }

        private void noon_Click(object sender, EventArgs e)
        {
            UiWindow<MenuForm>.RunInGame(delegate { Clock.Set(12, 0); });
        }

        private void night_Click(object sender, EventArgs e)
        {
            UiWindow<MenuForm>.RunInGame(delegate { Clock.Set(22, 0); });
        }

        private void sunny_Click(object sender, EventArgs e)
        {
            UiWindow<MenuForm>.RunInGame(delegate { World.SetWeather(Weather.Sunny); });
        }

        private void rainy_Click(object sender, EventArgs e)
        {
            UiWindow<MenuForm>.RunInGame(delegate { World.SetWeather(Weather.Rainy); });
        }

        private void close_Click(object sender, EventArgs e)
        {
            // The window asks; the game thread closes it on the next tick.
            UiWindow<MenuForm>.RequestClose();
        }

        #endregion
    }
}
