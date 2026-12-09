using System;
using System.Drawing;
using System.Windows.Forms;

namespace UiMenu.Preview
{
    /// <summary>
    /// Abre <see cref="MenuForm"/> fuera del juego para probar el diseño y la interaccion sin
    /// cargar una partida.
    ///
    /// <para>
    /// Las pestañas cambian de verdad (el constructor llama a <c>SelectPage</c> y los botones de
    /// pestaña lo repiten). Los botones de accion encolan su trabajo con <c>UiWindow.RunInGame</c>
    /// y nadie lo ejecuta porque no hay tick: para que se vea que el clic llega, el titulo de la
    /// ventana muestra el ultimo boton pulsado.
    /// </para>
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            MenuForm form = new MenuForm();
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(200, 150);

            // En el juego estos valores los manda el plugin por el canal; aca son de ejemplo
            // para ver como queda la linea de estado con datos reales.
            form.SetStatus(new MenuStatus
            {
                Health = 100f,
                Armour = 0f,
                Money = 1500,
                Wanted = 2,
                Hours = 12,
                Minutes = 3,
                Zone = "Ocean Beach"
            });

            ObserveClicks(form.Controls, form);

            Application.Run(form);
        }

        private static void ObserveClicks(Control.ControlCollection controls, Form form)
        {
            foreach (Control control in controls)
            {
                System.Windows.Forms.Button button = control as System.Windows.Forms.Button;
                if (button != null && button.Name != "close")
                {
                    System.Windows.Forms.Button clicked = button;
                    clicked.Click += delegate
                    {
                        form.Text = "preview - click: " + clicked.Text;
                    };
                }

                if (control.HasChildren)
                    ObserveClicks(control.Controls, form);
            }
        }
    }
}
