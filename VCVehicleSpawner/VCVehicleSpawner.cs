using System;
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

namespace VCVehicleSpawner
{
    /// <summary>
    /// Sample mod: vehicle spawner by NAME with the <see cref="Game"/> facade.
    ///
    /// Flow:
    ///   J  -> previous vehicle        K -> next vehicle
    ///   L  -> spawn the selected one (in front of the player, with a random colour)
    ///   O  -> show/hide the log overlay (<see cref="LogOverlay"/>)
    ///
    /// It no longer touches <c>CStreaming</c>, <c>CVehicle.Create</c> or the player matrix
    /// offsets: <see cref="Game.SpawnVehicle(string, bool, float)"/> does the whole recipe
    /// (request the model, wait, create the right subclass, paint it and add it to the world).
    ///
    /// Key NOTE: F1-F3 are Vice City REPLAY keys and F5 may be taken by a CLEO
    /// script (save game); that is why this sample uses free letters (J/K/L/O).
    /// </summary>
    [PluginInfo(Author = "EightyVice", Version = "1.0", Hotkeys = "J,K,L,O")]
    public class VCVehicleSpawner : VCPlugin
    {
        /// <summary>Model names (data/default.ide, lowercase as CModelInfo sees them).</summary>
        private static readonly string[] VehicleNames =
        {
            "infernus", "cheetah", "banshee", "stinger", "comet", "voodoo", "cuban",
            "esperant", "sentinel", "landstal", "stretch", "taxi", "police", "ambulan",
            "firetruk", "enforcer", "rhino", "hunter", "predator", "angel", "faggio",
            "freeway", "pcj600", "sanchez", "bobcat", "patriot", "mule", "pony", "bus",
            "admiral", "washing", "moonbeam", "blistac", "manana", "peren", "idaho",
            "linerun", "rancher", "trash", "securica", "mrwhoop", "bfinject", "barracks",
            "packer", "romero", "coach", "cabbie", "rumpo", "topfun", "glendale",
            "oceanic", "sabre", "virgo"
        };

        private int _index;
        private string _message;
        private int _messageFrames;

        public VCVehicleSpawner(string[] cmdLine)
        {
            GameTicking += Tick;
            GameEvents.Draw += Draw;
            Console.WriteLine("[VCVehicleSpawner] J = previous | K = next | L = spawn | O = log overlay");
        }

        private void Tick()
        {
            if (Game.Input.IsKeyJustPressed(Keys.J))
            {
                _index = (_index - 1 + VehicleNames.Length) % VehicleNames.Length;
                Announce();
            }

            if (Game.Input.IsKeyJustPressed(Keys.K))
            {
                _index = (_index + 1) % VehicleNames.Length;
                Announce();
            }

            if (Game.Input.IsKeyJustPressed(Keys.L))
                SpawnSelected();

            if (Game.Input.IsKeyJustPressed(Keys.O))
            {
                LogOverlay.Enabled = !LogOverlay.Enabled;
                Diagnostics.Info("[VCVehicleSpawner] log overlay = " + LogOverlay.Enabled);
            }
        }

        private string CurrentName => VehicleNames[_index];

        private void Announce()
        {
            string name = CurrentName;
            Diagnostics.Info("[VCVehicleSpawner] " + (_index + 1) + "/" + VehicleNames.Length + ": " + name.ToUpperInvariant());
            ShowMessage(name.ToUpperInvariant());
        }

        private void SpawnSelected()
        {
            string name = CurrentName;

            CVehicle car = Game.SpawnVehicle(name);
            if (car == null)
            {
                // The exact reason is left in the log (Diagnostics.Once, once per model).
                Diagnostics.Warn("[VCVehicleSpawner] could not create '" + name + "' (check the log)");
                ShowMessage("FAILED");
                return;
            }

            Diagnostics.Info("[VCVehicleSpawner] '" + name + "' @0x" + car.BaseAddress.ToString("X") +
                " color " + car.PrimaryColor + "/" + car.SecondaryColor);
            ShowMessage(name.ToUpperInvariant());
        }

        /// <summary>Brief on-screen notice with the game font (Game.Hud).</summary>
        private void ShowMessage(string text)
        {
            _message = text;
            _messageFrames = 120;
        }

        private void Draw()
        {
            if (!Game.IsPlaying)
                return;

            // Selected name at the top left; the confirmation, a bit lower.
            Game.Hud.Print("J/K: " + CurrentName + "   L: create", 20f, 20f);

            if (_message != null && _messageFrames > 0)
            {
                _messageFrames--;
                Game.Hud.PrintCentered(_message, 60f, 1.2f);
            }
        }
    }
}
