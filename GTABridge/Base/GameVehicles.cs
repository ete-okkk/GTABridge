using System;
using GTABridge.Gameplay;
using GTABridge.ViceCity;

namespace GTABridge
{
    public static partial class Game
    {
        /// <summary>Default distance (world units) between the player and the vehicle.</summary>
        public const float DefaultVehicleSpawnDistance = 5.0f;

        /// <summary>How many times the streaming queue is pumped before giving up.</summary>
        private const int LoadAttempts = 3;

        /// <summary>
        /// Creates a vehicle of model <paramref name="model"/> (name from the <c>.ide</c>, e.g.
        /// <c>"infernus"</c>) in front of the player and adds it to the world.
        ///
        /// <para>
        /// Encapsulates the whole recipe, which is easy to get wrong: resolve the id by name,
        /// request the model from <see cref="CStreaming"/>, wait until it loads, create the
        /// <b>correct subclass</b> with <see cref="CVehicle.Create"/> (car, bike, boat,
        /// helicopter or plane according to the type in the <c>.ide</c>), paint it with a colour
        /// valid for that model and add it with <see cref="CWorld.Add"/>. The vehicle appears
        /// facing where the player is looking.
        /// </para>
        ///
        /// <para>
        /// <b>Called from the game thread</b> (<c>OnTick</c>/<c>OnDraw</c>), like the rest of the
        /// facade. Returns <c>null</c> —without throwing— if there is no save game right now, if the
        /// name is not a vehicle or if the model is still loading; in the last case the request
        /// stays queued and it is enough to call again on the next tick.
        /// </para>
        ///
        /// <code>
        /// if (Game.Input.IsKeyJustPressed(Keys.F5))
        ///     Game.SpawnVehicle(Model.Pcj600);    // a bike, 5 units ahead
        /// </code>
        /// </summary>
        /// <param name="model">Model name in the <c>.ide</c> (lowercase, as <see cref="CModelInfo"/> sees it). The overload that accepts <c>Model</c> is the recommended way.</param>
        /// <param name="inFrontOfPlayer">
        /// <c>true</c> (default) places it ahead; <c>false</c> at the player's position.
        /// </param>
        /// <param name="distance">Distance ahead of the player (only if <paramref name="inFrontOfPlayer"/>).</param>
        /// <returns>The vehicle, or <c>null</c> if it could not be created.</returns>
        public static CVehicle SpawnVehicle(string model, bool inFrontOfPlayer = true,
            float distance = DefaultVehicleSpawnDistance)
        {
            if (string.IsNullOrEmpty(model))
                return null;

            // The player is the "there is a save game" gate: without him there is no position or world to
            // add anything to, and it also avoids touching the model stores before they are initialised.
            CPlayerPed player;
            if (!TryGetPlayer(out player))
                return null;

            int modelIndex;
            CBaseModelInfo info = CModelInfo.GetModelInfo(model, out modelIndex);
            if (info == null || !CModelInfo.IsVehicleModel(modelIndex))
            {
                Diagnostics.Once("Game.SpawnVehicle:model:" + model, LogLevel.Warn,
                    "SpawnVehicle('" + model + "'): not a vehicle model");
                return null;
            }

            return SpawnVehicleCore(modelIndex, info, player, inFrontOfPlayer, distance);
        }

        /// <summary>
        /// Same as <see cref="SpawnVehicle(string, bool, float)"/> but by model id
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
                    "SpawnVehicle(" + modelIndex + "): not a vehicle model");
                return null;
            }

            return SpawnVehicleCore(modelIndex, info, player, inFrontOfPlayer, distance);
        }

        /// <summary>
        /// Same as <see cref="SpawnVehicle(string, bool, float)"/> but with a typed model
        /// (<c>Model.Infernus</c>, <c>Model.Pcj600</c>…). It is the way the template and the
        /// samples use: the compiler does not check a loose name.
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

            // Request + queue pumping. LoadAllRequestedModels is synchronous, but if
            // streaming is busy (mission load, island change) it may return without having
            // loaded the model: the request stays queued and the next attempt picks it up.
            CStreaming.RequestModel(modelIndex, StreamingFlags.PriorityRequest);
            for (int attempt = 0; attempt < LoadAttempts && !CStreaming.HasModelLoaded(modelIndex); attempt++)
                CStreaming.LoadAllRequestedModels(false);

            if (!CStreaming.HasModelLoaded(modelIndex))
            {
                Diagnostics.Once("Game.SpawnVehicle:load:" + modelIndex, LogLevel.Warn,
                    "SpawnVehicle: model #" + modelIndex + " is still loading; retry on the next tick");
                return null;
            }

            // The player matrix stores the "forward" row at 0x10. In the wrapper that
            // row is called `at` (plugin-sdk calls it `up` and its GetForward() returns it).
            CVector forward = player.Placement.at;

            float fx = forward.X, fy = forward.Y;
            float length = (float)Math.Sqrt((double)fx * fx + (double)fy * fy);
            if (length < 0.0001f)
            {
                // Degenerate matrix (should not happen on a live player): north.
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

            // Breadcrumb before the native ctor: if the model had the wrong layout, the minidump
            // would say exactly which id was being created (rule 13).
            Diagnostics.Breadcrumb("Game.SpawnVehicle: creating model #" + modelIndex);

            // 4 = eVehicleCreatedBy::PERMANENT_VEHICLE: traffic does not take the car.
            CVehicle vehicle = CVehicle.Create(modelIndex, 4);
            if (vehicle == null || vehicle.BaseAddress == 0)
                return null;

            vehicle.State = 4;   // abandoned: the player may use it, but nobody drives it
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
