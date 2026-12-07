using GTABridge;
using GTABridge.ViceCity;

namespace MiMod
{
    /// <summary>
    /// Punto de entrada del plugin. El loader lo construye al arrancar el juego y le entrega los
    /// callbacks de <see cref="IPlugin"/>; no hay que suscribirse a nada.
    /// La plantilla no trae logica propia: escribe la tuya en OnTick/OnDraw.
    /// </summary>
    [PluginInfo(
        Id = "MiMod",
        Name = "MiMod",
        Author = "AUTOR",
        Version = "1.0.0",
        Game = "VC",
        Description = "Plugin generado por la plantilla de GTABridge.")]
    public class Plugin : VCPlugin, IPlugin
    {
        public void OnTick() { }        // cada frame, en el hilo del juego
        public void OnDraw() { }        // cada frame, para dibujar por encima
        public void Shutdown() { }      // al volver al menú o cerrar
    }
}
