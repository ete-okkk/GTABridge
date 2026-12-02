using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

namespace MiMod
{
    /// <summary>
    /// Plugin generado por la plantilla. El loader lo construye al arrancar el juego y le
    /// entrega los callbacks de <see cref="IPlugin"/> (no hay que suscribirse a mano).
    ///
    /// G = crea delante del jugador el vehiculo de MiMod.json.
    /// R = relee MiMod.json en caliente (sin reiniciar el juego).
    ///
    /// Se usan letras y no F5: esa tecla suele estar cogida por un script de CLEO que abre
    /// el menu de guardado, y dos mods reaccionando a la misma tecla es una mala experiencia.
    /// </summary>
    [PluginInfo(
        Id = "MiMod",
        Name = "MiMod",
        Author = "AUTOR",
        Version = "1.0.0",
        Game = "VC",
        Hotkeys = "G,R",
        Description = "Plugin generado por la plantilla de GTASDK.NET.")]
    public class Plugin : VCPlugin, IPlugin
    {
        private readonly Config _config = Settings.Get<Config>();

        public void OnTick()
        {
            if (!Game.IsPlaying)                             // menu, carga, muerte...
                return;

            if (Game.Input.IsKeyJustPressed(Keys.G))
                Game.SpawnVehicle(_config.Vehiculo);         // pide el modelo, crea y coloca

            if (Game.Input.IsKeyJustPressed(Keys.R))
                Settings.Reload(_config);                    // aplica los cambios de MiMod.json
        }

        public void OnDraw()
        {
            Game.Hud.Print("G: crear " + _config.Vehiculo + "   R: recargar config", 20f, 20f);
        }

        public void Shutdown() { }
    }

    /// <summary>Ajustes del plugin (MiMod.json junto a MiMod.net.dll).</summary>
    public sealed class Config
    {
        public string Vehiculo = "infernus";
    }
}
