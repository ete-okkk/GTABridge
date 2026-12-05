using System;
using GTABridge.Gameplay;
using GTABridge.ViceCity;

namespace GTABridge
{
    public static partial class Game
    {
        /// <summary>Distancia por defecto (unidades del mundo) entre el jugador y el vehículo.</summary>
        public const float DefaultVehicleSpawnDistance = 5.0f;

        /// <summary>Cuántas veces se bombea la cola de streaming antes de rendirse.</summary>
        private const int LoadAttempts = 3;

        /// <summary>
        /// Crea un vehículo del modelo <paramref name="model"/> (nombre del <c>.ide</c>, p. ej.
        /// <c>"infernus"</c>) delante del jugador y lo añade al mundo.
        ///
        /// <para>
        /// Encapsula la receta completa, que es fácil de hacer mal: resolver el id por nombre,
        /// pedir el modelo a <see cref="CStreaming"/>, esperar a que cargue, crear la
        /// <b>subclase correcta</b> con <see cref="CVehicle.Create"/> (coche, moto, barco,
        /// helicóptero o avión según el tipo del <c>.ide</c>), pintarlo con un color válido para
        /// ese modelo y añadirlo con <see cref="CWorld.Add"/>. El vehículo aparece orientado
        /// hacia donde mira el jugador.
        /// </para>
        ///
        /// <para>
        /// <b>Se llama desde el hilo del juego</b> (<c>OnTick</c>/<c>OnDraw</c>), como el resto de
        /// la fachada. Devuelve <c>null</c> —sin lanzar— si ahora mismo no hay partida, si el
        /// nombre no es un vehículo o si el modelo aún está cargando; en el último caso la
        /// petición queda hecha y basta con volver a llamar en el siguiente tick.
        /// </para>
        ///
        /// <code>
        /// if (Game.Input.IsKeyJustPressed(Keys.F5))
        ///     Game.SpawnVehicle(Model.Pcj600);    // una moto, 5 unidades delante
        /// </code>
        /// </summary>
        /// <param name="model">Nombre del modelo en el <c>.ide</c> (minúsculas, como lo ve <see cref="CModelInfo"/>). La sobrecarga que acepta <c>Model</c> es la forma recomendada.</param>
        /// <param name="inFrontOfPlayer">
        /// <c>true</c> (por defecto) lo coloca delante; <c>false</c> en la posición del jugador.
        /// </param>
        /// <param name="distance">Distancia por delante del jugador (solo si <paramref name="inFrontOfPlayer"/>).</param>
        /// <returns>El vehículo, o <c>null</c> si no se pudo crear.</returns>
        public static CVehicle SpawnVehicle(string model, bool inFrontOfPlayer = true,
            float distance = DefaultVehicleSpawnDistance)
        {
            if (string.IsNullOrEmpty(model))
                return null;

            // El jugador es la puerta de "hay partida": sin él no hay posición ni mundo al que
            // añadir nada, y además evita tocar los stores de modelos antes de inicializarse.
            CPlayerPed player;
            if (!TryGetPlayer(out player))
                return null;

            int modelIndex;
            CBaseModelInfo info = CModelInfo.GetModelInfo(model, out modelIndex);
            if (info == null || !CModelInfo.IsVehicleModel(modelIndex))
            {
                Diagnostics.Once("Game.SpawnVehicle:model:" + model, LogLevel.Warn,
                    "SpawnVehicle('" + model + "'): no es un modelo de vehículo");
                return null;
            }

            return SpawnVehicleCore(modelIndex, info, player, inFrontOfPlayer, distance);
        }

        /// <summary>
        /// Igual que <see cref="SpawnVehicle(string, bool, float)"/> pero por id de modelo
        /// (<see cref="CModelInfo"/>).
        /// </summary>
        public static CVehicle SpawnVehicle(int modelIndex, bool inFrontOfPlayer = true,
            float distance = DefaultVehicleSpawnDistance)
        {
            CPlayerPed player;
            if (!TryGetPlayer(out player))
                return null;

            CBaseModelInfo info = CModelInfo.GetModelInfo(modelIndex);
            if (info == null || !CModelInfo.IsVehicleModel(modelIndex))
            {
                Diagnostics.Once("Game.SpawnVehicle:id:" + modelIndex, LogLevel.Warn,
                    "SpawnVehicle(" + modelIndex + "): no es un modelo de vehículo");
                return null;
            }

            return SpawnVehicleCore(modelIndex, info, player, inFrontOfPlayer, distance);
        }

        /// <summary>
        /// Igual que <see cref="SpawnVehicle(string, bool, float)"/> pero con un modelo tipado
        /// (<c>Model.Infernus</c>, <c>Model.Pcj600</c>…). Es la forma que usan la plantilla y los
        /// ejemplos: un nombre suelto no lo revisa el compilador.
        /// </summary>
        public static CVehicle SpawnVehicle(Model model, bool inFrontOfPlayer = true,
            float distance = DefaultVehicleSpawnDistance)
        {
            return SpawnVehicle(model.Id, inFrontOfPlayer, distance);
        }

        private static CVehicle SpawnVehicleCore(int modelIndex, CBaseModelInfo info, CPlayerPed player,
            bool inFrontOfPlayer, float distance)
        {
            if (IsShuttingDown)
                return null;

            if (float.IsNaN(distance) || distance < 0f)
                distance = DefaultVehicleSpawnDistance;

            // Petición + bombeo de la cola. LoadAllRequestedModels es síncrona, pero si el
            // streaming está ocupado (carga de misión, cambio de isla) puede volver sin haber
            // cargado el modelo: la petición sigue en cola y el siguiente intento la recoge.
            CStreaming.RequestModel(modelIndex, StreamingFlags.PriorityRequest);
            for (int attempt = 0; attempt < LoadAttempts && !CStreaming.HasModelLoaded(modelIndex); attempt++)
                CStreaming.LoadAllRequestedModels(false);

            if (!CStreaming.HasModelLoaded(modelIndex))
            {
                Diagnostics.Once("Game.SpawnVehicle:load:" + modelIndex, LogLevel.Warn,
                    "SpawnVehicle: el modelo #" + modelIndex + " sigue cargando; reintenta en el siguiente tick");
                return null;
            }

            // La matriz del jugador guarda la fila "hacia delante" en 0x10. En el wrapper esa
            // fila se llama `at` (plugin-sdk la llama `up` y su GetForward() la devuelve).
            CVector forward = player.Placement.at;

            float fx = forward.X, fy = forward.Y;
            float length = (float)Math.Sqrt((double)fx * fx + (double)fy * fy);
            if (length < 0.0001f)
            {
                // Matriz degenerada (no debería pasar en un jugador vivo): norte.
                fx = 0f;
                fy = 1f;
            }
            else
            {
                fx /= length;
                fy /= length;
            }

            CVector position = player.Placement.pos;
            if (inFrontOfPlayer)
            {
                position.X += fx * distance;
                position.Y += fy * distance;
            }
            position.Z += 1.0f;

            // Breadcrumb antes del ctor nativo: si el modelo tuviera el layout mal, el minidump
            // diría exactamente qué id se estaba creando (regla 13).
            Diagnostics.Breadcrumb("Game.SpawnVehicle: creando modelo #" + modelIndex);

            // 4 = eVehicleCreatedBy::PERMANENT_VEHICLE: el coche no se lo lleva el tráfico.
            CVehicle vehicle = CVehicle.Create(modelIndex, 4);
            if (vehicle == null || vehicle.BaseAddress == 0)
                return null;

            vehicle.State = 4;   // abandonado: lo puede usar el jugador, pero no lo conduce nadie
            vehicle.Placement.pos = position;
            vehicle.Placement.SetHeading((float)Math.Atan2((double)fy, (double)fx));

            CVehicleModelInfo vehicleInfo = info as CVehicleModelInfo;
            if (vehicleInfo != null && vehicleInfo.NumColorVariations > 0)
            {
                byte primary = 0, secondary = 0;
                vehicleInfo.ChooseVehicleColour(ref primary, ref secondary);
                vehicle.PrimaryColor = primary;
                vehicle.SecondaryColor = secondary;
            }

            CWorld.Add(vehicle);
            return vehicle;
        }
    }
}
