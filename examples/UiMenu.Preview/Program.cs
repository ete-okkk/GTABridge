using System;
using System.Windows.Forms;

namespace UiMenu.Preview
{
    /// <summary>
    /// Abre <see cref="MenuForm"/> fuera del juego, para ver el diseño real y probar las
    /// pestañas sin cargar una partida. Los botones que hablan con el juego sólo encolan la
    /// accion (<c>UiWindow.RunInGame</c>) y nadie la ejecuta: no hay tick.
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MenuForm());
        }
    }
}
