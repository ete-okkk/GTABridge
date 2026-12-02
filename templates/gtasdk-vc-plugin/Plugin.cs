using System;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

namespace MiMod
{
    /// <summary>
    /// Plugin de ejemplo. El loader lo construye al arrancar el juego.
    /// </summary>
    [PluginInfo(
        Id = "MiMod",
        Name = "MiMod",
        Author = "AUTOR",
        Version = "1.0.0",
        Game = "VC",
        Description = "Plugin generado por la plantilla de GTASDK.NET.")]
    public class Plugin : VCPlugin
    {
        public Plugin()
        {
            // Un tick por frame, en el hilo del juego.
            GameTicking += OnTick;
        }

        private void OnTick()
        {
            if (IsKeyJustPressed(Keys.F5))
            {
                Console.WriteLine("[MiMod] F5 pulsada");
            }
        }
    }
}
