using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;

namespace GTASDK
{
    public class Main
    {
        public static void Init()
        {
            try
            {
                // Game detection (game + build) lives in GameInfo; null means the
                // executable was not recognised and every plugin base is initialised.
                GTAGame? game = GameInfo.Game;

                Debug.WriteLine(string.Format(
                    "[GTASDK.NET] Game: {0} | Build: {1} | {2} ({3} bytes, PE checksum 0x{4:X8}, fingerprint {5})",
                    game, GameInfo.Version, GameInfo.ExecutablePath, GameInfo.FileSize,
                    GameInfo.PeChecksum, GameInfo.IsFingerprintExact ? "exact" : "probe only"));

                // Event catalog (plugin::Events equivalent). It hooks nothing when the running
                // build is not Vice City 1.0 EN, and it must be in place before the plugins
                // subscribe to it in their constructors.
                GameEvents.Install();

                string pluginDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                var loader = new PluginsLoader(pluginDirectory, Environment.GetCommandLineArgs(), game);
                loader.LoadPluginAssemblies();
                loader.InitAllScripts();

                // A plugin opens the console in its constructor (VCTest calls AllocConsole),
                // so the outcome can only be reported once the plugins are constructed. Without
                // this line a successful start would print nothing and be indistinguishable
                // from a failed one.
                Console.WriteLine(string.Format(
                    "[GTASDK.NET] {0} {1} | {2} | hooks: {3} | plugins: {4}",
                    game, GameInfo.Version, GameInfo.ExecutablePath,
                    GameEvents.HookCount,
                    loader.Classes == null ? 0 : loader.Classes.Count));
                if (loader.Classes != null)
                {
                    foreach (Type plugin in loader.Classes)
                        Console.WriteLine("[GTASDK.NET]   loaded " + plugin.FullName);
                }
            }
            catch (Exception ex)
            {
                // An unhandled exception here would escape into the C++/CLI loader and
                // terminate the game instead of failing gracefully.
                PluginEventsManager.Report("GTASDK.NET initialization", ex);
            }
        }
    }
}
