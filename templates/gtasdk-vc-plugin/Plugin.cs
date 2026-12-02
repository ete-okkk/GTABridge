using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

namespace MiMod
{
    /// <summary>
    /// Plugin generado por la plantilla. El loader lo construye al arrancar el juego y le
    /// entrega los callbacks de <see cref="IPlugin"/> (no hay que suscribirse a mano).
    /// </summary>
    [PluginInfo(
        Id = "MiMod",
        Name = "MiMod",
        Author = "AUTOR",
        Version = "1.0.0",
        Game = "VC",
        Description = "Plugin generado por la plantilla de GTASDK.NET.")]
    public class Plugin : VCPlugin, IPlugin
    {
        /// <summary>Ajustes del mod; se rellenan desde MiMod.json (los defaults valen sin fichero).</summary>
        private readonly Config _config;

        public Plugin()
        {
            _config = Settings.Get<Config>();
        }

        /// <summary>Un tick por frame, en el hilo del juego.</summary>
        public void OnTick()
        {
            if (!Game.IsPlaying)                             // menu, carga, muerte...
                return;

            if (Game.Input.IsKeyJustPressed(Keys.F5))        // una sola vez por pulsacion
                Diagnostics.Info("[MiMod] F5 pulsada (saludo: " + _config.Saludo + ")");
        }

        /// <summary>Dibujo por frame, encima del HUD del juego.</summary>
        public void OnDraw()
        {
        }

        /// <summary>El juego se esta cerrando.</summary>
        public void Shutdown()
        {
        }
    }

    /// <summary>Ajustes del plugin (MiMod.json junto a MiMod.net.dll).</summary>
    public sealed class Config
    {
        public string Saludo = "hola";
    }
}
