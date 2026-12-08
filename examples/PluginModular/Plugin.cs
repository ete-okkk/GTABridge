using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

namespace PluginModular
{
    /// <summary>
    /// Plugin entry point. The mod body is a coroutine (<see cref="Script"/>): it advances
    /// once per frame on the game thread and can wait with <see cref="Wait"/>.
    ///
    /// Splitting into files is free: SDK-style compiles every .cs in the folder and
    /// subfolders into a single <c>PluginModular.net.dll</c>. This file only orchestrates:
    /// persistence lives in <c>Logica/Contador.cs</c> and the menu in <c>UI/Menu.cs</c>.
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
            // In the main menu there is no world; wait until there is a save game.
            yield return Wait.Until(() => Game.IsPlaying);

            _contador.Load();
            _menu = new Menu(_contador);
            Diagnostics.Info("PluginModular ready; B opens the menu (" + _contador.Total + " actions)");

            while (true)
            {
                _menu.Tick();
                yield return null; // next frame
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
