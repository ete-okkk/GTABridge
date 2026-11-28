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
                GTAGame? game = DetectGame();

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

        /// <summary>
        /// Identifies the game we were injected into, so only the plugin base class of that
        /// game installs its hooks. Returns null when the executable is not recognised,
        /// in which case every plugin base is initialised (previous behaviour).
        /// </summary>
        private static GTAGame? DetectGame()
        {
            try
            {
                string executable =
                    Path.GetFileName(Process.GetCurrentProcess().MainModule.FileName) ?? string.Empty;

                switch (executable.ToLowerInvariant())
                {
                    case "gta3.exe":
                        return GTAGame.III;
                    case "gta-vc.exe":
                        return GTAGame.ViceCity;
                    case "gta_sa.exe":
                        return GTAGame.SanAndreas;
                    default:
                        return null;
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
