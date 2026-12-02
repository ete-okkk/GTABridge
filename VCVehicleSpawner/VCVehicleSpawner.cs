using System;
using System.Windows.Forms;
using GTASDK;
using GTASDK.ViceCity;

namespace VCVehicleSpawner
{
    /// <summary>
    /// Mod de ejemplo: spawner de vehículos por NOMBRE.
    ///
    /// Flujo:
    ///   F5 -> vehículo anterior        F6 -> vehículo siguiente
    ///   F7 -> spawnear el seleccionado (DELANTE del jugador, con color aleatorio)
    ///
    /// NOTA de teclas: F1/F2/F3 son las teclas de REPLAY de Vice City; usarlas
    /// congela el juego. F5/F6/F7 están libres y son las que usa este plugin
    /// (VCTest liberó F5-F7 y solo reserva F8-F11 para tests).
    ///
    /// El id de modelo NO está hardcodeado: se resuelve por nombre con
    /// <see cref="CModelInfo.GetModelInfo(string, out int)"/> (Fase E, Bloque 3),
    /// se comprueba con <see cref="CModelInfo.IsVehicleModel"/> y el color se elige
    /// con <see cref="CVehicleModelInfo.ChooseVehicleColour"/>.
    /// </summary>
    [PluginInfo(Author = "EightyVice", Version = "1.0", Hotkeys = "F5,F6,F7")]
    public class VCVehicleSpawner : VCPlugin
    {
        /// <summary>Nombres de modelo (vehicles.ide, en minúsculas tal como los ve CModelInfo).</summary>
        private static readonly string[] VehicleNames =
        {
            "infernus", "cheetah", "banshee", "stinger", "comet", "voodoo", "cuban",
            "esperant", "sentinel", "landstal", "stretch", "taxi", "police", "ambulan",
            "firetruk", "enforcer", "rhino", "hunter", "predator", "angel", "faggio",
            "freeway", "pcj600", "sanchez", "bobcat", "patriot", "mule", "pony", "bus",
            "admiral", "washingt", "moonbeam", "blista", "manana", "perennial", "idaho",
            "linerun", "riata", "trashm", "securica", "mrwhoop", "bfinject", "barracks",
            "packer", "romero", "coach", "cabbie", "rumpo", "topfun", "glendale",
            "oceanic", "sabre", "virgo"
        };

        /// <summary>Offsets de color en CVehicle (plugin-sdk CVehicle.h).</summary>
        private const int VehiclePrimaryColorOffset = 0x1A0;
        private const int VehicleSecondaryColorOffset = 0x1A1;

        /// <summary>
        /// Offset del vector "hacia delante" dentro de CMatrix. plugin-sdk declara
        /// <c>GetForward() { return up; }</c> y el campo <c>up</c> está en 0x10
        /// (verificado en el desensamblado: <c>CPlaceable::SetHeading</c> 0x4BBA80 →
        /// <c>CMatrix::SetRotateZ</c> 0x4DF3B0 escribe (cos h, sin h, 0) en [this+0x10]).
        /// </summary>
        private const int ForwardOffset = 0x10;

        /// <summary>Distancia (unidades del mundo) por delante del jugador donde aparece el coche.</summary>
        private const float SpawnDistance = 5.0f;

        private int _index;

        public VCVehicleSpawner(string[] cmdLine)
        {
            GameTicking += Tick;
            Console.WriteLine("[VCVehicleSpawner] F5 = anterior | F6 = siguiente | F7 = spawnear");
        }

        private void Tick()
        {
            if (IsKeyJustPressed(Keys.F5))
            {
                _index = (_index - 1 + VehicleNames.Length) % VehicleNames.Length;
                Announce();
            }

            if (IsKeyJustPressed(Keys.F6))
            {
                _index = (_index + 1) % VehicleNames.Length;
                Announce();
            }

            if (IsKeyJustPressed(Keys.F7))
            {
                SpawnSelected();
            }
        }

        private string CurrentName => VehicleNames[_index];

        private void Announce()
        {
            string name = CurrentName;
            Console.WriteLine($"[VCVehicleSpawner] {_index + 1}/{VehicleNames.Length}: {name.ToUpperInvariant()}");
            ShowOnScreen(name.ToUpperInvariant());
        }

        private void SpawnSelected()
        {
            try
            {
                string name = CurrentName;
                int id;
                CBaseModelInfo mi = CModelInfo.GetModelInfo(name, out id);

                if (mi == null || !CModelInfo.IsVehicleModel(id))
                {
                    Console.WriteLine($"[VCVehicleSpawner] '{name}' no resuelve a un vehículo");
                    return;
                }

                CStreaming.RequestModel(id, StreamingFlags.PriorityRequest);
                CStreaming.LoadAllRequestedModels(false);

                if (CStreaming.GetInfoForModel(id).LoadState != StreamingLoadState.Loaded)
                {
                    Console.WriteLine($"[VCVehicleSpawner] '{name}' (#{id}) no terminó de cargar; reintenta");
                    return;
                }

                // Crea el TIPO correcto (coche/moto/barco/heli/avión) según el modelo.
                // Crear una moto como CAutomobile revienta el juego (CMatrix::Attach).
                CVehicle car = CVehicle.Create(id, 1);
                car.State = 4;

                // Spawn DELANTE del jugador (no encima, para no aplastarlo).
                // El forward horizontal sale del campo en 0x10 de la matriz del jugador.
                CPed player = CPed.FindPlayerPed();
                CPlaceable place = player.Placement;
                CVector forward = Memory.ReadVector(place.BaseAddress + ForwardOffset);

                float fx = forward.X, fy = forward.Y;
                float len = (float)Math.Sqrt(fx * fx + fy * fy);
                if (len < 0.0001f)
                {
                    // Matriz degenerada: asume norte (+Y) para no dividir por cero.
                    fx = 0f;
                    fy = 1f;
                }
                else
                {
                    fx /= len;
                    fy /= len;
                }

                CVector pos = place.pos;
                pos.X += fx * SpawnDistance;
                pos.Y += fy * SpawnDistance;
                pos.Z += 1.0f;
                car.Placement.pos = pos;

                // Color aleatorio válido para ESTE modelo (Fase E, Bloque 3).
                byte prim = 0, sec = 0;
                var vmi = mi as CVehicleModelInfo;
                if (vmi != null && vmi.NumColorVariations > 0)
                    vmi.ChooseVehicleColour(ref prim, ref sec);

                Memory.WriteByte(car.BaseAddress + VehiclePrimaryColorOffset, prim);
                Memory.WriteByte(car.BaseAddress + VehicleSecondaryColorOffset, sec);

                CWorld.Add(car);

                Console.WriteLine($"[VCVehicleSpawner] '{name}' (#{id}) @0x{car.BaseAddress:X} color {prim}/{sec}");
                ShowOnScreen(name.ToUpperInvariant());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[VCVehicleSpawner] error al spawnear: {ex.Message}");
            }
        }

        /// <summary>
        /// Aviso en pantalla por el camino PROBADO: opcode de script PRINT_NOW con
        /// <see cref="ScriptString"/> (el opcode copia la cadena, a diferencia de
        /// CMessages::AddBigMessage). El texto se limita a 7 caracteres (tamaño de ScriptString).
        /// </summary>
        private static void ShowOnScreen(string text)
        {
            try
            {
                string t = text.Length > 7 ? text.Substring(0, 7) : text;
                Scripting.Invoke((short)ScriptCommands.PRINT_NOW, new ScriptString(t), 1500);
            }
            catch
            {
                // El aviso en pantalla es opcional: el log de consola siempre queda.
            }
        }
    }
}
