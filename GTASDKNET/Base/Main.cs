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

                string pluginDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                var loader = new PluginsLoader(pluginDirectory, Environment.GetCommandLineArgs(), game);
                loader.LoadPluginAssemblies();
                loader.InitAllScripts();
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
