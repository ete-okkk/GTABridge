using System;
using System.Drawing;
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
        // Paleta: fondo casi negro, texto hueso y un acento ambar (el mismo del sitio).
        private static readonly Color SelectedTab = Color.FromArgb(22, 22, 22);
        private static readonly Color IdleTab = Color.FromArgb(18, 18, 18);
        private static readonly Color Accent = Color.FromArgb(232, 180, 80);
        private static readonly Color DimText = Color.FromArgb(150, 150, 150);
        private static readonly Color IdleBorder = Color.FromArgb(40, 40, 40);

        public MenuForm()
        {
            InitializeComponent();

            // El panel de estado se repinta varias veces por segundo: menos parpadeo.
            DoubleBuffered = true;

            // El estado llega por un canal tipado y ya corre en el hilo de la ventana.
            UiWindow<MenuForm>.Channel<MenuStatus>().Received += SetStatus;

            SelectPage(0);
        }

        /// <summary>
        /// Pinta el estado que el plugin leyo en el hilo del juego. Se llama desde
        /// <see cref="UiWindow{TForm}.Channel{T}(string)"/>, asi que ya corre en el hilo de la
        /// ventana.
        /// </summary>
        public void SetStatus(MenuStatus snapshot)
        {
            status.Text = string.Format(
                "vida {0,3:0}   chaleco {1,3:0}   ${2}\r\n" +
                "{3:00}:{4:00}   buscado {5}   {6}",
                snapshot.Health, snapshot.Armour, snapshot.Money, snapshot.Hours,
                snapshot.Minutes, snapshot.Wanted, snapshot.Zone);
        }

        #region Pestañas

        private void tabPlayer_Click(object sender, EventArgs e)
        {
            SelectPage(0);
        }

        private void tabWorld_Click(object sender, EventArgs e)
        {
            SelectPage(1);
        }

        private const int TabWidth = 152;

        /// <summary>
        /// Muestra un panel y apaga el otro. El boton de la pestaña activa lleva el acento;
        /// el inactivo queda en gris, y la barra fina marca cual esta elegida.
        /// </summary>
        private void SelectPage(int index)
        {
            bool player = index == 0;

            pagePlayer.Visible = player;
            pageWorld.Visible = !player;

            StyleTab(tabPlayer, player);
            StyleTab(tabWorld, !player);

            accentBar.Left = player ? tabPlayer.Left : tabWorld.Left;
            accentBar.Width = TabWidth;
        }

        private static void StyleTab(System.Windows.Forms.Button tab, bool selected)
        {
            tab.BackColor = selected ? SelectedTab : IdleTab;
            tab.ForeColor = selected ? Accent : DimText;
            tab.FlatAppearance.BorderColor = IdleBorder;
        }

        #endregion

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

        private void Status_Click(object sender, System.EventArgs e)
        {

        }

        private void MenuForm_Load(object sender, System.EventArgs e)
        {

        }

        #endregion
    }
}
