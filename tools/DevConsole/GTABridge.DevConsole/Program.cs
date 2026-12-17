using System;
using System.IO;
using System.Text;
using GTABridge.DevConsole.Core.Client;
using Terminal.Gui.App;

namespace GTABridge.DevConsole
{
    internal sealed class ViewerOptions
    {
        public string PipeName;
        public string Theme = "dark";
        public bool ThemeSpecified;
        public bool Unicode = true;
        public bool UnicodeSpecified;
        public bool ShowHelp;
        public bool ShowVersion;
        public bool SelfTest;
    }

    internal static class ViewerLog
    {
        private static readonly object Sync = new object();

        public static string LogPath
        {
            get
            {
                string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(baseDir))
                    baseDir = Path.GetTempPath();
                return Path.Combine(baseDir, "GTABridge", "DevConsole", "viewer.log");
            }
        }

        public static void Write(string message)
        {
            try
            {
                lock (Sync)
                {
                    string path = LogPath;
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir))
                        Directory.CreateDirectory(dir);
                    File.AppendAllText(path,
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + message + Environment.NewLine,
                        new UTF8Encoding(false));
                }
            }
            catch
            {
                // A diagnostic log must never crash the viewer.
            }
        }
    }

    internal static class Program
    {
        private const string ViewerVersion = "0.1.0";

        private static int Main(string[] args)
        {
            ViewerOptions options = ParseArgs(args);
            if (options.ShowVersion)
            {
                Console.WriteLine("GTABridge.DevConsole " + ViewerVersion);
                return 0;
            }
            if (options.ShowHelp)
            {
                PrintUsage();
                return 0;
            }

            if (string.IsNullOrEmpty(options.PipeName))
            {
                options.PipeName = PipeDiscovery.FindDefaultPipe();
                if (string.IsNullOrEmpty(options.PipeName))
                {
                    string message = "No GTABridge DevConsole session was found. " +
                        "Start the game with GTABRIDGE_CONSOLE_HOST=internal|external|auto or pass --pid <pid> / --pipe <name>.";
                    Console.Error.WriteLine(message);
                    ViewerLog.Write(message);
                    return 2;
                }
            }

            ViewerSettings saved = ViewerSettings.Load();
            if (!options.ThemeSpecified)
                options.Theme = saved.Theme;
            if (!options.UnicodeSpecified)
                options.Unicode = saved.Unicode;

            try
            {
                ViewerLog.Write("starting viewer " + ViewerVersion + " pipe=" + options.PipeName +
                    " theme=" + options.Theme + " unicode=" + options.Unicode +
                    (options.SelfTest ? " selftest=1" : string.Empty));
                using (var model = new SessionModel(options.PipeName))
                {
                    model.Start();
                    using IApplication app = Application.Create();
                    app.Init();
                    try { Console.Title = "GTABridge DevConsole 0.1.0"; } catch { }
                    ConsoleTheme theme = ConsoleTheme.Create(options.Theme);
                    var window = new MainWindow(app, model, theme, options.Unicode, options.SelfTest);
                    app.Iteration += delegate { window.Tick(); };
                    app.Run(window);
                }
                new ViewerSettings { Theme = options.Theme, Unicode = options.Unicode }.Save();
                return 0;
            }
            catch (Exception ex)
            {
                ViewerLog.Write("fatal: " + ex);
                try
                {
                    Console.Error.WriteLine("GTABridge DevConsole failed: " + ex.Message);
                    Console.Error.WriteLine("See " + ViewerLog.LogPath);
                }
                catch { }
                return 1;
            }
        }

        private static ViewerOptions ParseArgs(string[] args)
        {
            var options = new ViewerOptions();
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i] ?? string.Empty;
                if (arg == "--help" || arg == "-h" || arg == "/?")
                {
                    options.ShowHelp = true;
                    continue;
                }
                if (arg == "--version")
                {
                    options.ShowVersion = true;
                    continue;
                }
                if (arg == "--ascii" || arg == "--no-unicode")
                {
                    options.Unicode = false;
                    options.UnicodeSpecified = true;
                    continue;
                }
                if (arg == "--unicode")
                {
                    options.Unicode = true;
                    options.UnicodeSpecified = true;
                    continue;
                }
                if (arg == "--selftest")
                {
                    options.SelfTest = true;
                    continue;
                }
                if (arg == "--pipe" && i + 1 < args.Length)
                {
                    options.PipeName = args[++i];
                    continue;
                }
                if (arg.StartsWith("--pipe=", StringComparison.Ordinal))
                {
                    options.PipeName = arg.Substring("--pipe=".Length);
                    continue;
                }
                if (arg == "--pid" && i + 1 < args.Length)
                {
                    int pid;
                    if (int.TryParse(args[++i], out pid) && pid > 0)
                        options.PipeName = Core.Protocol.DevConsoleProtocol.PipeNamePrefix + pid;
                    continue;
                }
                if (arg.StartsWith("--pid=", StringComparison.Ordinal))
                {
                    int pid;
                    if (int.TryParse(arg.Substring("--pid=".Length), out pid) && pid > 0)
                        options.PipeName = Core.Protocol.DevConsoleProtocol.PipeNamePrefix + pid;
                    continue;
                }
                if (arg == "--theme" && i + 1 < args.Length)
                {
                    options.Theme = NormalizeTheme(args[++i]);
                    options.ThemeSpecified = true;
                    continue;
                }
                if (arg.StartsWith("--theme=", StringComparison.Ordinal))
                {
                    options.Theme = NormalizeTheme(arg.Substring("--theme=".Length));
                    options.ThemeSpecified = true;
                    continue;
                }
            }
            return options;
        }

        private static string NormalizeTheme(string value)
        {
            if (string.Equals(value, "light", StringComparison.OrdinalIgnoreCase))
                return "light";
            return "dark";
        }

        private static void PrintUsage()
        {
            Console.WriteLine("GTABridge DevConsole " + ViewerVersion);
            Console.WriteLine("Herramienta interactiva de desarrollo para una sesion GTABridge.");
            Console.WriteLine();
            Console.WriteLine("Uso: GTABridge.DevConsole [--pipe <nombre>] [--pid <pid>] [--theme dark|light] [--ascii]");
            Console.WriteLine();
            Console.WriteLine("  --pipe <nombre>   Named pipe GTABridge.DevConsole.<pid> de la sesion");
            Console.WriteLine("  --pid <pid>       Conecta al proceso gta-vc.exe indicado");
            Console.WriteLine("  --theme <nombre>  dark (por defecto) o light");
            Console.WriteLine("  --ascii           Usa sparklines ASCII en vez de Unicode");
            Console.WriteLine("  --selftest        Recorre todas las secciones y sale (diagnostico)");
            Console.WriteLine("  --help            Muestra esta ayuda");
            Console.WriteLine();
            Console.WriteLine("Sin --pipe/--pid busca una sesion viva con GTABridge.DevConsole.<pid>.");
            Console.WriteLine("Log del visor: " + ViewerLog.LogPath);
        }
    }
}
