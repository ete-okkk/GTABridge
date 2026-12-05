using System;
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

namespace VCVehicleSpawner
{
    /// <summary>
    /// Mod de ejemplo: spawner de vehículos por NOMBRE con la fachada <see cref="Game"/>.
    ///
    /// Flujo:
    ///   J  -> vehículo anterior        K -> vehículo siguiente
    ///   L  -> spawnear el seleccionado (delante del jugador, con color aleatorio)
    ///   O  -> mostrar/ocultar el overlay del log (<see cref="LogOverlay"/>)
    ///
    /// Ya no toca <c>CStreaming</c>, <c>CVehicle.Create</c> ni los offsets de la matriz del
    /// jugador: <see cref="Game.SpawnVehicle(string, bool, float)"/> hace la receta completa
    /// (pedir el modelo, esperar, crear la subclase correcta, pintar y añadir al mundo).
    ///
    /// NOTA de teclas: F1-F3 son las de REPLAY de Vice City y F5 puede estar cogida por un
    /// script de CLEO (guardar partida); por eso este ejemplo usa letras libres (J/K/L/O).
    /// </summary>
    [PluginInfo(Author = "EightyVice", Version = "1.0", Hotkeys = "J,K,L,O")]
    public class VCVehicleSpawner : VCPlugin
    {
        /// <summary>Nombres de modelo (data/default.ide, en minúsculas tal como los ve CModelInfo).</summary>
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
            Console.WriteLine("[VCVehicleSpawner] J = anterior | K = siguiente | L = spawnear | O = overlay del log");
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
                Diagnostics.Info("[VCVehicleSpawner] overlay del log = " + LogOverlay.Enabled);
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
                // El motivo exacto queda en el log (Diagnostics.Once, una vez por modelo).
                Diagnostics.Warn("[VCVehicleSpawner] no se pudo crear '" + name + "' (mira el log)");
                ShowMessage("FALLO");
                return;
            }

            Diagnostics.Info("[VCVehicleSpawner] '" + name + "' @0x" + car.BaseAddress.ToString("X") +
                " color " + car.PrimaryColor + "/" + car.SecondaryColor);
            ShowMessage(name.ToUpperInvariant());
        }

        /// <summary>Aviso breve en pantalla con la fuente del juego (Game.Hud).</summary>
        private void ShowMessage(string text)
        {
            _message = text;
            _messageFrames = 120;
        }

        private void Draw()
        {
            if (!Game.IsPlaying)
                return;

            // Nombre seleccionado arriba a la izquierda; la confirmacion, un poco mas abajo.
            Game.Hud.Print("J/K: " + CurrentName + "   L: crear", 20f, 20f);

            if (_message != null && _messageFrames > 0)
            {
                _messageFrames--;
                Game.Hud.PrintCentered(_message, 60f, 1.2f);
            }
        }
    }
}
