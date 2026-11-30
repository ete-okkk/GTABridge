using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace GTASDK
{
    public class Main
    {
        [DllImport("kernel32.dll")]
        private static extern bool AllocConsole();

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetConsoleWindow();

        public static void Init()
        {
            // Startup trace to a file: unlike the console it cannot be lost, so it always
            // tells whether Init ran and how far it got (cleared on every start).
            string logPath = Path.Combine(Path.GetTempPath(), "GTASDK.NET.startup.log");
            try
            {
                try { File.WriteAllText(logPath, string.Empty); } catch { }
                Log(logPath, "Init started");

                // The console must exist before the first Console write anywhere in the
                // process: .NET caches Console.Out on its first use together with the
                // output handle current at that moment, so a single message written
                // before the console exists (the "events not installed" report of
                // GameEvents.Install, which runs before the plugins are constructed and
                // open one) binds every later message — the startup banner included —
                // to a dead handle and all of them are silently discarded, even after a
                // plugin calls AllocConsole() afterwards.
                EnsureConsole();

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

                // Report the outcome once the plugins are constructed (their constructors
                // run in InitAllScripts above). Without this a successful start would
                // print nothing and be indistinguishable from a failed one.
                string banner = string.Format(
                    "[GTASDK.NET] {0} {1} | {2} | hooks: {3} | plugins: {4}",
                    game, GameInfo.Version, GameInfo.ExecutablePath,
                    GameEvents.HookCount,
                    loader.Classes == null ? 0 : loader.Classes.Count);
                Console.WriteLine(banner);
                Log(logPath, banner);
                if (loader.Classes != null)
                {
                    foreach (Type plugin in loader.Classes)
                    {
                        string loaded = "[GTASDK.NET]   loaded " + plugin.FullName;
                        Console.WriteLine(loaded);
                        Log(logPath, loaded);
                    }
                }
            }
            catch (Exception ex)
            {
                // An unhandled exception here would escape into the C++/CLI loader and
                // terminate the game instead of failing gracefully.
                Log(logPath, "Init failed: " + ex);
                PluginEventsManager.Report("GTASDK.NET initialization", ex);
            }
        }

        /// <summary>
        /// Makes sure the process has a console and that <c>Console.Out</c> points at it.
        /// Must run before the first <c>Console</c> write: .NET binds the cached writer to
        /// the output handle existing at that moment, and a message written while the
        /// process had no console would silently swallow every later one (the startup
        /// banner included) even after a plugin calls <c>AllocConsole()</c>.
        /// </summary>
        private static void EnsureConsole()
        {
            if (GetConsoleWindow() == IntPtr.Zero)
                AllocConsole();

            // (Re)bind unconditionally: repairs a Console.Out cached before the console
            // existed and points it at the handle AllocConsole just created. The console
            // output code page (not UTF-8) is what the window renders, and Synchronized
            // preserves the original Console.Out behaviour: the loader thread and the
            // game thread both write to it.
            try
            {
                Console.SetOut(TextWriter.Synchronized(
                    new StreamWriter(Console.OpenStandardOutput(), Console.OutputEncoding) { AutoFlush = true }));
                Console.SetError(TextWriter.Synchronized(
                    new StreamWriter(Console.OpenStandardError(), Console.OutputEncoding) { AutoFlush = true }));
            }
            catch (IOException)
            {
                // No usable standard handle: keep whatever Console already has.
            }
        }

        /// <summary>Appends one line to the startup trace; never throws.</summary>
        private static void Log(string logPath, string message)
        {
            try
            {
                File.AppendAllText(logPath,
                    DateTime.Now.ToString("HH:mm:ss.fff") + " " + message + Environment.NewLine);
            }
            catch
            {
                // The trace is a diagnostic aid only; it must never break startup.
            }
        }
    }
}
