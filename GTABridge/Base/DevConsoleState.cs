using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GTABridge
{
    /// <summary>Live state snapshot sent to the DevConsole at <c>stateHz</c>.</summary>
    internal sealed class DevConsoleStateSnapshot
    {
        public long UptimeMs;
        public string GameState;
        public double Fps;
        public double FrameMs;
        public DevConsolePlayerState Player;
        public DevConsoleWorldState World;
        public DevConsoleMissionState Mission;
        public DevConsolePluginState[] Plugins;
        public DevConsolePluginsSummary PluginsSummary;
        public DevConsoleCommandState[] Commands;
        public DevConsolePanelState[] Panels;
        public DevConsoleArtifactState[] Artifacts;
    }

    internal sealed class DevConsolePlayerState
    {
        public double Health;
        public double Armour;
        public int Money;
        public int Wanted;
        public string Weapon;
        public bool InCar;
        public int? VehicleHandle;
    }

    internal sealed class DevConsoleWorldState
    {
        public string Zone;
        public string Weather;
        public int GameTimeMs;
    }

    internal sealed class DevConsoleMissionState
    {
        public bool Active;
        public string Name;
    }

    internal sealed class DevConsolePluginState
    {
        public string Id;
        public int Events;
        public int Errors;
    }

    internal sealed class DevConsolePluginsSummary
    {
        public int Count;
        public int Events;
        public int Errors;
    }

    internal sealed class DevConsoleCommandState
    {
        public string Name;
        public string Summary;
        public bool Mutation;
    }

    /// <summary>
    /// Collects the O(1) state snapshot on the game thread. Every native read is guarded and
    /// wrapped: outside the game process (unit tests) or outside Vice City 1.0 EN the
    /// placeholder state is returned without touching any game address.
    /// </summary>
    internal static class DevConsoleStateCollector
    {
        public static DevConsoleStateSnapshot Collect(DevConsoleHost host)
        {
            var snapshot = new DevConsoleStateSnapshot
            {
                GameState = "Unknown",
                Plugins = new DevConsolePluginState[0],
                PluginsSummary = new DevConsolePluginsSummary()
            };

            try
            {
                if (host != null)
                {
                    snapshot.UptimeMs = host.UptimeMs;
                    snapshot.Fps = host.Fps;
                    snapshot.FrameMs = host.FrameMs;
                }

                bool gameProcess = false;
                try
                {
                    gameProcess = GameInfo.Game.HasValue && GameInfo.Game.Value == GTAGame.ViceCity;
                }
                catch
                {
                    gameProcess = false;
                }

                if (!gameProcess)
                {
                    snapshot.GameState = "NoGame";
                    FillPlugins(host, snapshot);
                    return snapshot;
                }

                bool playing = false;
                try { playing = Game.IsPlaying; }
                catch { playing = false; }

                if (!playing)
                {
                    try { snapshot.GameState = Game.IsShuttingDown ? "Menu" : "Menu"; }
                    catch { snapshot.GameState = "Menu"; }
                    FillPlugins(host, snapshot);
                    return snapshot;
                }

                snapshot.GameState = "Running";

                try
                {
                    GTABridge.Gameplay.Player player = GTABridge.Gameplay.Player.Local;
                    var p = new DevConsolePlayerState();

                    try { p.Health = player.Health; } catch { }
                    try { p.Armour = player.Armour; } catch { }
                    try { p.Money = player.Money; } catch { }
                    try { p.Wanted = player.WantedLevel; } catch { }
                    try { p.Weapon = player.CurrentWeapon.ToString(); } catch { p.Weapon = string.Empty; }

                    bool inCar = false;
                    try { inCar = player.InCar; } catch { }
                    p.InCar = inCar;

                    if (inCar)
                    {
                        try
                        {
                            GTABridge.Gameplay.Car car = player.CurrentCar;
                            if (car.Exists)
                                p.VehicleHandle = car.Handle;
                        }
                        catch { }
                    }

                    snapshot.Player = p;

                    try
                    {
                        var pos = player.Position;
                        var world = new DevConsoleWorldState();
                        try { world.Zone = GTABridge.Gameplay.Zone.NameAt(pos) ?? string.Empty; }
                        catch { world.Zone = string.Empty; }
                        try { world.Weather = GTABridge.Gameplay.World.CurrentWeather.ToString(); }
                        catch { world.Weather = string.Empty; }
                        try { world.GameTimeMs = GTABridge.Gameplay.World.GameTimeMs; }
                        catch { }
                        snapshot.World = world;
                    }
                    catch { }

                    try
                    {
                        snapshot.Mission = new DevConsoleMissionState
                        {
                            Active = GTABridge.Gameplay.Mission.IsActive,
                            Name = GTABridge.Gameplay.Mission.Name ?? string.Empty
                        };
                    }
                    catch { }
                }
                catch
                {
                    snapshot.GameState = "Running";
                }

                FillPlugins(host, snapshot);
            }
            catch
            {
                // State collection must never disturb the game thread.
            }

            return snapshot;
        }

        private static void FillPlugins(DevConsoleHost host, DevConsoleStateSnapshot snapshot)
        {
            try
            {
                snapshot.Plugins = host != null ? host.GetPluginStates() : new DevConsolePluginState[0];
                snapshot.Commands = host != null ? host.GetCommandStates() : new DevConsoleCommandState[0];
                var summary = new DevConsolePluginsSummary { Count = snapshot.Plugins.Length };
                for (int i = 0; i < snapshot.Plugins.Length; i++)
                {
                    DevConsolePluginState plugin = snapshot.Plugins[i];
                    if (plugin == null)
                        continue;
                    summary.Events += plugin.Events;
                    summary.Errors += plugin.Errors;
                }
                snapshot.PluginsSummary = summary;
                snapshot.Panels = DevConsolePanelRegistry.Snapshot();
                snapshot.Artifacts = DevConsoleArtifactRegistry.Snapshot();
            }
            catch
            {
                snapshot.Plugins = new DevConsolePluginState[0];
                snapshot.PluginsSummary = new DevConsolePluginsSummary();
                snapshot.Panels = new DevConsolePanelState[0];
                snapshot.Artifacts = new DevConsoleArtifactState[0];
            }
        }
    }
}
