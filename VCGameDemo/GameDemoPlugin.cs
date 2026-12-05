using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

namespace VCGameDemo
{
    /// <summary>
    /// Settings of the demo: the SDK fills the fields it finds in <c>VCGameDemo.json</c> and
    /// keeps the default of everything else (a missing or broken file is not an error).
    /// </summary>
    public sealed class DemoSettings
    {
        /// <summary>Money added on every press.</summary>
        public int MoneyPerPress = 1000;
    }

    /// <summary>
    /// Minimal plugin written with nothing but <see cref="Game"/>: it is the acceptance test of
    /// the facade (a mod that does not need to know <c>CWorld.Players[0]</c>, <c>CPools</c> or
    /// <c>common.FindPlayerPed</c>).
    ///
    /// <list type="bullet">
    ///   <item><b>F6</b>: gives <c>MoneyPerPress</c> and drops a blip where the player stands.</item>
    ///   <item><b>Shift+F6</b>: heals the player to full health.</item>
    /// </list>
    /// </summary>
    [PluginInfo(Author = "GTABridge", Version = "1.0.0", Id = "VCGameDemo", Game = "VC",
        Hotkeys = "F6,Shift+F6",
        Description = "Ejemplo minimo usando solo la fachada Game.")]
    public class GameDemoPlugin : VCPlugin, IPlugin
    {
        private readonly DemoSettings _settings;

        public GameDemoPlugin()
        {
            // VCGameDemo.json next to VCGameDemo.net.dll; defaults when there is no file.
            _settings = Settings.Get<DemoSettings>();
        }

        public void OnTick()
        {
            if (!Game.IsPlaying)                        // main menu, death fade, loading...
                return;

            if (!Game.Input.IsKeyJustPressed(Keys.F6))  // one-shot, no auto-repeat
                return;

            if (Game.Input.IsKeyDown(Keys.ShiftKey))
            {
                Game.Player.Health = 100.0f;
                return;
            }

            Game.Player.Money += _settings.MoneyPerPress;
            Game.Radar.AddCoordBlip(Game.Player.PositionOrZero);
        }

        public void OnDraw() { }

        public void Shutdown() { }
    }
}
