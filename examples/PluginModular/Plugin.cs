using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

namespace PluginModular
{
    /// <summary>
    /// Entrada del plugin. El cuerpo del mod es una corrutina (<see cref="Script"/>): se
    /// avanza una vez por frame en el hilo del juego y puede esperar con <see cref="Wait"/>.
    ///
    /// El reparto en archivos es libre: el SDK-style compila todos los .cs de la carpeta y
    /// subcarpetas en un unico <c>PluginModular.net.dll</c>. Este archivo solo orquesta:
    /// la persistencia vive en <c>Logica/Contador.cs</c> y el menu en <c>UI/Menu.cs</c>.
    /// </summary>
    [PluginInfo(
        Id = "PluginModular",
        Name = "PluginModular",
        Author = "Ejemplo GTABridge",
        Version = "1.0.0",
        Game = "VC",
        Hotkeys = "B",
        Description = "Modular example: several .cs files, Newtonsoft.Json and a UiMode menu.")]
    public sealed class PluginModular : Script
    {
        private readonly Contador _contador = new Contador("PluginModular.json");
        private Menu _menu;

        protected override IEnumerator Main()
        {
            // En el menu principal no hay mundo; espera a que haya partida.
            yield return Wait.Until(() => Game.IsPlaying);

            _contador.Load();
            _menu = new Menu(_contador);
            Diagnostics.Info("PluginModular ready; B opens the menu (" + _contador.Total + " actions)");

            while (true)
            {
                _menu.Tick();
                yield return null; // siguiente frame
            }
        }

        public override void OnDraw()
        {
            if (_menu != null)
                _menu.Draw();
        }

        public override void Shutdown()
        {
            if (_menu != null)
                _menu.Close();
            _contador.Save();
        }
    }
}
