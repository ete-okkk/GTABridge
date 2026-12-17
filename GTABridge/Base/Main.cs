using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace GTABridge
{
    public class Main
    {
        [DllImport("kernel32.dll")]
        private static extern bool AllocConsole();

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetConsoleWindow();

        public static void Init()
        {
            // The mixed-mode loader loads this assembly by path; the CLR does not probe the
            // plugin folder for its dependencies. Without this, a clean install fails with
            // FileNotFoundException for EasyHook (and then System.*) even though the files sit
            // next to GTABridge.dll. Registered first so it is in place before Diagnostics,
            // GameEvents or any plugin touches those assemblies.
            AppDomain.CurrentDomain.AssemblyResolve += ResolveRuntimeDependency;

            // Startup trace to a file: unlike the console it cannot be lost, so it always
            // tells whether Init ran and how far it got (cleared on every start). It is the
            // only witness when the log directory itself cannot be created.
            string logPath = Path.Combine(Path.GetTempPath(), "GTABridge.startup.log");
            try
            {
                try { File.WriteAllText(logPath, string.Empty); } catch { }
                Log(logPath, "Init started");

                string pluginDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

                // Logging first: everything below (including the crash handler and the
                // plugin load) reports through it, and it is the only artefact that
                // survives a native access violation.
                Diagnostics.Init(pluginDirectory);
                Log(logPath, "diagnostics ready: " + (Diagnostics.LogFile ?? "console only"));

                // With GTABRIDGE_CONSOLE=0 the window is not created; the log file stays.
                if (Diagnostics.ConsoleEnabled)
                {
                    // The console must exist before the first Console write anywhere in the
                    // process: .NET caches Console.Out on its first use together with the
                    // output handle current at that moment, so a single message written
                    // before the console exists (the "events not installed" report of
                    // GameEvents.Install, which runs before the plugins are constructed and
                    // open one) binds every later message — the startup banner included —
                    // to a dead handle and all of them are silently discarded, even after
                    // a plugin calls AllocConsole() afterwards.
                    EnsureConsole();
                }

                // Installed before any plugin runs: a crash inside a plugin must leave a
                // dump pointing at the breadcrumb that was executing.
                Diagnostics.EnableCrashDumps();

                // External DevConsole host: starts its own background pipe thread and only
                // enqueues log/state/command work; a missing viewer changes nothing in game.
                DevConsoleRuntime.Start(pluginDirectory);

                // Game detection (game + build) lives in GameInfo; null means the
                // executable was not recognised and every plugin base is initialised.
                GTAGame? game = GameInfo.Game;

                Diagnostics.Info(string.Format(
                    "[GTABridge] version {0} | fingerprint: {1}",
                    Diagnostics.Version,
                    GameInfo.IsFingerprintExact ? "exact" : "probe only"));

                Diagnostics.Info(string.Format(
                    "[GTABridge] {0} {1} | {2} ({3} bytes, PE checksum 0x{4:X8})",
                    GameName(game), GameInfo.Version, GameInfo.ExecutablePath, GameInfo.FileSize, GameInfo.PeChecksum));

                // A patched executable (no-CD, widescreen, a mod that rewrites the .exe)
                // keeps the build probe byte but changes size/checksum. Every address the
                // SDK uses is an absolute address of the reference build, so hooking an
                // executable that cannot be proven to be that build is the one mistake
                // that ends in a native access violation with no diagnosis. Hence: no
                // proof, no hooks. The opt-in exists for the (common) patched-but-identical
                // case; it is explicit and it always leaves a warning in the log.
                if (GameInfo.Version == GTAVersion.ViceCity10en && !GameInfo.IsFingerprintExact)
                {
                    if (!Diagnostics.AllowPatchedExe)
                    {
                        Diagnostics.Warn(
                            "[GTABridge] the executable does not match the reference VC 1.0 EN build " +
                            "(size/checksum differ). The build probe matched, so it is probably a patched " +
                            "copy (no-CD, widescreen) - but that cannot be proven, and hooking it is how a " +
                            "silent 0xC0000005 happens. NO HOOKS and NO PLUGINS will be loaded.");
                        Diagnostics.Warn(
                            "[GTABridge] if you know this executable is VC 1.0 EN patched (not another " +
                            "build), restart with GTABRIDGE_ALLOWPATCHEDEXE=1. If you do not, check the game " +
                            "version: this SDK only supports 1.0 EN (3.088.896 bytes).");

                        ReportBanner(logPath, game, 0, 0, "(not loaded: unrecognised executable)");
                        return;
                    }

                    Diagnostics.Warn(
                        "[GTABridge] the executable does not match the reference VC 1.0 EN build, but " +
                        "GTABRIDGE_ALLOWPATCHEDEXE=1 was set: installing hooks anyway. If the game crashes, " +
                        "this is the first thing to remove.");
                }

                if (Diagnostics.SafeMode)
                {
                    Diagnostics.Warn(
                        "[GTABridge] SAFEMODE: no hooks installed, no plugins loaded " +
                        "(GTABRIDGE_SAFEMODE=1). Use it to tell an SDK failure from a plugin failure.");
                    ReportBanner(logPath, game, 0, 0, "(none, safe mode)");
                    return;
                }

                // Event catalog (plugin::Events equivalent). It hooks nothing when the running
                // build is not Vice City 1.0 EN, and it must be in place before the plugins
                // subscribe to it in their constructors.
                GameEvents.Install();

                // The Gameplay layer subscribes to the events before the save game starts:
                // InitGame/RestartGame arrive before the first tick and leave the runtime attached.
                Gameplay.GameplayRuntime.Attach();

                var loader = new PluginsLoader(pluginDirectory, Environment.GetCommandLineArgs(), game);
                // Which compiler handles hot `.cs` sources: with a toolchain installed it is
                // Roslyn (modern C#), otherwise the framework provider (C# 5). It is logged so
                // a modder does not have to guess why interpolation/nameof did not compile.
                Diagnostics.Info("[GTABridge] in-memory C# compiler: " + SourceCompiler.CSharpCompilerName);
                loader.LoadPluginAssemblies();
                loader.InitAllScripts();

                // Report the outcome once the plugins are constructed (their constructors
                // run in InitAllScripts above). Without this a successful start would print
                // nothing and be indistinguishable from a failed one.
                ReportBanner(logPath, game, GameEvents.HookCount,
                    loader.Classes == null ? 0 : loader.Classes.Count,
                    DescribePluginList(loader.Classes));

                if (loader.Classes != null)
                {
                    foreach (Type plugin in loader.Classes)
                    {
                        string loaded = "[GTABridge]   loaded " + PluginsLoader.DescribePlugin(plugin);
                        Diagnostics.Info(loaded);
                        Log(logPath, loaded);
                        DevConsoleRuntime.Event("pluginLoaded",
                            Diagnostics.LabelFor(plugin) ?? plugin.Name, null);
                    }
                }
            }
            catch (Exception ex)
            {
                // An unhandled exception here would escape into the C++/CLI loader and
                // terminate the game instead of failing gracefully.
                Log(logPath, "Init failed: " + ex);
                PluginEventsManager.Report("GTABridge initialization", ex);
            }
        }

        /// <summary>
        /// Resolves runtime dependencies (EasyHook, System.*) from the folder that contains
        /// <c>GTABridge.dll</c>. The mixed-mode loader uses <c>Assembly.LoadFrom</c> with a
        /// relative path and the CLR does not add that folder to the probing path, so a clean
        /// install — where those DLLs only exist in <c>&lt;game&gt;\GTABridge\</c> — would fail
        /// before the first hook.
        /// </summary>
        private static Assembly ResolveRuntimeDependency(object sender, ResolveEventArgs args)
        {
            try
            {
                AssemblyName requested = new AssemblyName(args.Name);
                Assembly self = typeof(Main).Assembly;

                if (string.Equals(requested.Name, self.GetName().Name, StringComparison.OrdinalIgnoreCase))
                    return self;

                string directory = Path.GetDirectoryName(self.Location);
                if (string.IsNullOrEmpty(directory))
                    return null;

                string path = Path.Combine(directory, requested.Name + ".dll");
                return File.Exists(path) ? Assembly.LoadFrom(path) : null;
            }
            catch
            {
                return null; // malformed request or unreadable file: let the CLR report it
            }
        }

        /// <summary>Game name for the header; "unknown" instead of a blank when detection failed.</summary>
        private static string GameName(GTAGame? game)
        {
            return game.HasValue ? game.Value.ToString() : "unknown";
        }

        /// <summary>
        /// Compact plugin list for the header, e.g. <c>MiMod 1.0.0 | OtroMod 1.0.0</c>.
        /// One line so the log header stays scannable at a glance, which is what a bug
        /// report is read for.
        /// </summary>
        private static string DescribePluginList(IReadOnlyList<Type> classes)
        {
            if (classes == null || classes.Count == 0)
                return "(none)";

            var text = new System.Text.StringBuilder();
            for (int i = 0; i < classes.Count; i++)
            {
                if (i > 0)
                    text.Append(" | ");
                text.Append(PluginsLoader.DescribePlugin(classes[i]));
            }
            return text.ToString();
        }

        private static void ReportBanner(string logPath, GTAGame? game, int hooks, int plugins,
            string pluginList)
        {
            string banner = string.Format(
                "[GTABridge] {0} {1} | {2} | hooks: {3} | plugins: {4}",
                GameName(game), GameInfo.Version, GameInfo.ExecutablePath, hooks, plugins);

            Diagnostics.Info(banner);
            Log(logPath, banner);

            // The plan asks for the SDK version and the plugin list in the header: both are
            // the first things needed to reproduce a report, and neither is obvious from
            // the file names on disk.
            string header = "[plugins] " + pluginList;
            Diagnostics.Info(header);
            Log(logPath, header);

            if (Diagnostics.LogFile != null)
                Log(logPath, "log file: " + Diagnostics.LogFile);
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

            // Title, ASCII banner and ANSI colours (console only; the log file stays plain).
            ConsolePresentation.Configure();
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
