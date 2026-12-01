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
    ///   F1 -> vehículo anterior        F2 -> vehículo siguiente
    ///   F3 -> spawnear el seleccionado (delante/junto al jugador, con color aleatorio)
    ///   F4 -> reparar/eliminar el último spawneado (prueba de CWorld)
    ///
    /// El id de modelo NO está hardcodeado: se resuelve por nombre con
    /// <see cref="CModelInfo.GetModelInfo(string, out int)"/> (Fase E, Bloque 3),
    /// se comprueba con <see cref="CModelInfo.IsVehicleModel"/> y el color se elige
    /// con <see cref="CVehicleModelInfo.ChooseVehicleColour"/>.
    /// </summary>
    [PluginInfo(Author = "EightyVice", Version = "1.0")]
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

        private int _index;
        private int _lastSpawnedAddr;

        /// <summary>Offsets de color en CVehicle (plugin-sdk CVehicle.h).</summary>
        private const int VehiclePrimaryColorOffset = 0x1A0;
        private const int VehicleSecondaryColorOffset = 0x1A1;

        public VCVehicleSpawner(string[] cmdLine)
        {
            GameTicking += Tick;
            Console.WriteLine("[VCVehicleSpawner] F1 = anterior | F2 = siguiente | F3 = spawnear | F4 = borrar último");
            Announce();
        }

        private void Tick()
        {
            if (IsKeyJustPressed(Keys.F1))
            {
                _index = (_index - 1 + VehicleNames.Length) % VehicleNames.Length;
                Announce();
            }

            if (IsKeyJustPressed(Keys.F2))
            {
                _index = (_index + 1) % VehicleNames.Length;
                Announce();
            }

            if (IsKeyJustPressed(Keys.F3))
            {
                SpawnSelected();
            }

            if (IsKeyJustPressed(Keys.F4))
            {
                DeleteLast();
            }
        }

        private string CurrentName => VehicleNames[_index];

        private void Announce()
        {
            int id;
            CBaseModelInfo mi = CModelInfo.GetModelInfo(CurrentName, out id);
            string label = mi != null
                ? $"{CurrentName.ToUpperInvariant()} (#{id})"
                : $"{CurrentName.ToUpperInvariant()} (?)";

            Console.WriteLine($"[VCVehicleSpawner] {_index + 1}/{VehicleNames.Length}: {label}");
            ShowBig($"{CurrentName.ToUpperInvariant()}");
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

                var car = new CAutomobile(id, 1) { State = 4 };

                CVector pos = CPed.FindPlayerPed().Placement.pos;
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
                _lastSpawnedAddr = car.BaseAddress;

                Console.WriteLine($"[VCVehicleSpawner] '{name}' (#{id}) @0x{car.BaseAddress:X} color {prim}/{sec}");
                ShowBig($"{name.ToUpperInvariant()} SPAWNED");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[VCVehicleSpawner] error al spawnear: {ex.Message}");
            }
        }

        private void DeleteLast()
        {
            try
            {
                if (_lastSpawnedAddr == 0)
                {
                    Console.WriteLine("[VCVehicleSpawner] no hay nada que borrar");
                    return;
                }

                // CWorld::Remove(CEntity*) (VC 1.0 EN): quita la entidad del mundo.
                var remove = Memory.CallFunction<CWorldRemoveFn>(CWorldRemoveAddr);
                remove((IntPtr)_lastSpawnedAddr);
                Console.WriteLine($"[VCVehicleSpawner] borrado @0x{_lastSpawnedAddr:X}");
                _lastSpawnedAddr = 0;
                ShowBig("DELETED");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[VCVehicleSpawner] error al borrar: {ex.Message}");
            }
        }

        [System.Runtime.InteropServices.UnmanagedFunctionPointer(
            System.Runtime.InteropServices.CallingConvention.Cdecl)]
        private delegate void CWorldRemoveFn(IntPtr entity);

        /// <summary>Dirección de CWorld::Remove(CEntity*) (VC 1.0 EN, cdecl).</summary>
        private const int CWorldRemoveAddr = 0x4DB310;

        /// <summary>Muestra un texto grande en pantalla (CMessages, si está disponible).</summary>
        private static void ShowBig(string text)
        {
            try
            {
                CMessages.AddBigMessage(text, 1500, 1);
            }
            catch
            {
                // El aviso en pantalla es opcional: el log de consola siempre queda.
            }
        }
    }
}
