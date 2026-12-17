using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using GTABridge.DevConsole.Core.Client;
using Spectre.Console;
using Terminal.Gui.App;

namespace GTABridge.DevConsole
{
    internal sealed class ViewerOptions
    {
        public string PipeName;
        public string ConnectEndpoint;
        public string Token;
        public string Fingerprint;
        public bool ShowGenerateToken;
        public string Theme = "dark";
        public bool ThemeSpecified;
        public bool Unicode = true;
        public bool UnicodeSpecified;
        public bool ShowHelp;
        public bool ShowVersion;
        public bool SelfTest;
        public bool ListSessions;
        public string RecordPath;
        public string ReplayPath;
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
        private const string ViewerVersion = "0.7.0";
        public const string TokenEnvironmentVariable = "GTABRIDGE_DEVCONSOLE_TOKEN";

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
            if (options.ShowGenerateToken)
            {
                Console.WriteLine(GenerateToken());
                return 0;
            }
            if (options.ListSessions && !string.IsNullOrWhiteSpace(options.ConnectEndpoint))
            {
                Console.Error.WriteLine("--list only enumerates local sessions; it cannot be combined with --connect.");
                return 2;
            }
            if (options.ListSessions)
            {
                PrintSessions();
                return 0;
            }
            if (!string.IsNullOrWhiteSpace(options.ReplayPath) && !string.IsNullOrWhiteSpace(options.RecordPath))
            {
                Console.Error.WriteLine("--replay and --record cannot be used together.");
                return 2;
            }
            if (!string.IsNullOrWhiteSpace(options.ReplayPath) && !File.Exists(options.ReplayPath))
            {
                Console.Error.WriteLine("Session archive not found: " + options.ReplayPath);
                return 2;
            }

            bool useRemote = !string.IsNullOrWhiteSpace(options.ConnectEndpoint);
            if (useRemote && !string.IsNullOrWhiteSpace(options.ReplayPath))
            {
                Console.Error.WriteLine("--connect and --replay cannot be used together.");
                return 2;
            }
            if (useRemote && !string.IsNullOrEmpty(options.PipeName))
            {
                Console.Error.WriteLine("--connect cannot be combined with --pipe or --pid.");
                return 2;
            }
            if (!useRemote && options.Fingerprint != null)
            {
                Console.Error.WriteLine("--fingerprint is only valid with --connect.");
                return 2;
            }

            TlsConnectionOptions remoteOptions = null;
            if (useRemote)
            {
                string host;
                int port;
                string error;
                if (!TlsConnectionOptions.TryParseEndpoint(options.ConnectEndpoint, out host, out port, out error))
                {
                    Console.Error.WriteLine("Invalid --connect endpoint: " + error);
                    return 2;
                }
                string token = !string.IsNullOrEmpty(options.Token)
                    ? options.Token
                    : Environment.GetEnvironmentVariable(TokenEnvironmentVariable);
                if (string.IsNullOrEmpty(token))
                {
                    Console.Error.WriteLine("--connect requires a token: pass --token <secret> or set " +
                        TokenEnvironmentVariable + ".");
                    return 2;
                }
                string fingerprint;
                if (!TlsConnectionOptions.TryNormalizeFingerprint(options.Fingerprint, out fingerprint, out error))
                {
                    Console.Error.WriteLine("Invalid --fingerprint: " + error);
                    return 2;
                }
                remoteOptions = new TlsConnectionOptions(host, port, token, fingerprint);
            }

            if (!useRemote && string.IsNullOrWhiteSpace(options.ReplayPath) &&
                string.IsNullOrEmpty(options.PipeName))
            {
                options.PipeName = PipeDiscovery.FindDefaultPipe();
                if (string.IsNullOrEmpty(options.PipeName))
                {
                    string message = "No GTABridge DevConsole session was found. " +
                        "Start the game with GTABRIDGE_CONSOLE_HOST=internal|external|auto, pass --pid <pid> / --pipe <name>, " +
                        "or attach remotely with --connect <host:port> --fingerprint <sha256> and a token.";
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
                ViewerLog.Write("starting viewer " + ViewerVersion +
                    (options.ReplayPath != null
                        ? " replay=" + options.ReplayPath
                        : (useRemote
                            ? " remote=" + remoteOptions.Endpoint + (options.RecordPath != null ? " record=" + options.RecordPath : string.Empty)
                            : " pipe=" + options.PipeName + (options.RecordPath != null ? " record=" + options.RecordPath : string.Empty))) +
                    " theme=" + options.Theme + " unicode=" + options.Unicode +
                    (options.SelfTest ? " selftest=1" : string.Empty));
                SessionModel model = options.ReplayPath != null
                    ? SessionModel.OpenReplay(options.ReplayPath)
                    : (useRemote
                        ? SessionModel.OpenRemote(remoteOptions, options.RecordPath)
                        : new SessionModel(options.PipeName, 1500, options.RecordPath));
                using (model)
                {
                    model.Start();
                    using IApplication app = Application.Create();
                    app.Init();
                    try { Console.Title = "GTABridge DevConsole " + ViewerVersion; } catch { }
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

        private static string GenerateToken()
        {
            byte[] bytes = RandomNumberGenerator.GetBytes(32);
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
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
                if (arg == "--list")
                {
                    options.ListSessions = true;
                    continue;
                }
                if (arg == "--generate-token")
                {
                    options.ShowGenerateToken = true;
                    continue;
                }
                if (arg == "--connect" && i + 1 < args.Length)
                {
                    options.ConnectEndpoint = args[++i];
                    continue;
                }
                if (arg.StartsWith("--connect=", StringComparison.Ordinal))
                {
                    options.ConnectEndpoint = arg.Substring("--connect=".Length);
                    continue;
                }
                if (arg == "--token" && i + 1 < args.Length)
                {
                    options.Token = args[++i];
                    continue;
                }
                if (arg.StartsWith("--token=", StringComparison.Ordinal))
                {
                    options.Token = arg.Substring("--token=".Length);
                    continue;
                }
                if (arg == "--fingerprint" && i + 1 < args.Length)
                {
                    options.Fingerprint = args[++i];
                    continue;
                }
                if (arg.StartsWith("--fingerprint=", StringComparison.Ordinal))
                {
                    options.Fingerprint = arg.Substring("--fingerprint=".Length);
                    continue;
                }
                if (arg == "--record" && i + 1 < args.Length)
                {
                    options.RecordPath = args[++i];
                    continue;
                }
                if (arg.StartsWith("--record=", StringComparison.Ordinal))
                {
                    options.RecordPath = arg.Substring("--record=".Length);
                    continue;
                }
                if (arg == "--replay" && i + 1 < args.Length)
                {
                    options.ReplayPath = args[++i];
                    continue;
                }
                if (arg.StartsWith("--replay=", StringComparison.Ordinal))
                {
                    options.ReplayPath = arg.Substring("--replay=".Length);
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

        private static void PrintSessions()
        {
            IReadOnlyList<int> pids = PipeDiscovery.ListLivePids();
            if (pids == null || pids.Count == 0)
            {
                AnsiConsole.Write(new Panel(new Markup(
                    "[bold]GTABridge DevConsole " + ViewerVersion + "[/] - sesiones locales\n" +
                    "[yellow]No live GTABridge DevConsole sessions found.[/]\n" +
                    "[grey]Arranca el juego con GTABRIDGE_CONSOLE_HOST=auto|external|internal, o usa --connect para un host remoto.[/]"))
                    .Border(BoxBorder.Rounded));
                return;
            }

            AnsiConsole.Write(new Rule("[bold cyan]GTABridge DevConsole " + ViewerVersion +
                "[/] - live sessions (" + pids.Count + ")"));
            var table = new Table().Border(TableBorder.Rounded).Expand();
            table.AddColumn("[bold cyan]PID[/]");
            table.AddColumn("[bold cyan]Pipe[/]");
            table.AddColumn("[bold cyan]Proceso[/]");
            foreach (int pid in pids)
            {
                string name = "?";
                try
                {
                    using (System.Diagnostics.Process process = System.Diagnostics.Process.GetProcessById(pid))
                        name = process.ProcessName;
                }
                catch
                {
                }
                table.AddRow(
                    pid.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Markup.Escape(GTABridge.DevConsole.Core.Protocol.DevConsoleProtocol.PipeNamePrefix + pid),
                    Markup.Escape(name));
            }
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine("[grey]Attach with [white]--pid <pid>[/] or [white]--pipe <name>[/]; sin flags se usa la sesion viva mas reciente.[/]");
        }

        private static void PrintUsage()
        {
            AnsiConsole.Write(new Rule("[bold cyan]GTABridge DevConsole " + ViewerVersion + "[/]"));
            AnsiConsole.MarkupLine("[grey]Herramienta interactiva de desarrollo para una sesion GTABridge.[/]");
            var options = new Table().Border(TableBorder.Rounded).Expand();
            options.AddColumn("[bold cyan]Opcion[/]");
            options.AddColumn("[bold cyan]Uso[/]");
            options.AddRow("[cyan]--pipe <nombre>[/]", "Named pipe GTABridge.DevConsole.<pid> de la sesion");
            options.AddRow("[cyan]--pid <pid>[/]", "Conecta al proceso gta-vc.exe indicado");
            options.AddRow("[cyan]--list[/]", "Lista las sesiones locales vivas (multiples instancias)");
            options.AddRow("[cyan]--connect <h:p>[/]", "Adjunta por TLS a un host remoto (GTABRIDGE_DEVCONSOLE_LISTEN)");
            options.AddRow("[cyan]--fingerprint <sha256>[/]", "SHA-256 del certificado del host (64 hex; sale en el log del host)");
            options.AddRow("[cyan]--token <secreto>[/]", "Token compartido; mejor variable GTABRIDGE_DEVCONSOLE_TOKEN");
            options.AddRow("[cyan]--generate-token[/]", "Imprime un token aleatorio de 32 bytes y sale");
            options.AddRow("[cyan]--record <archivo>[/]", "Graba la sesion en vivo como archivo NDJSON");
            options.AddRow("[cyan]--replay <archivo>[/]", "Abre una grabacion en modo solo lectura, sin conexion");
            options.AddRow("[cyan]--theme <nombre>[/]", "dark (por defecto) o light");
            options.AddRow("[cyan]--ascii[/]", "Usa sparklines ASCII en vez de Unicode");
            options.AddRow("[cyan]--selftest[/]", "Recorre todas las secciones y sale (diagnostico)");
            options.AddRow("[cyan]--help[/]", "Muestra esta ayuda");
            AnsiConsole.Write(options);
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[grey]Sin --pipe/--pid/--connect/--replay busca una sesion viva con GTABridge.DevConsole.<pid>.[/]");
            AnsiConsole.MarkupLine("[bold]Comandos locales:[/] [cyan]export[/] " +
                Markup.Escape("[html|text] [ruta], ") +
                "[cyan]macro[/], [cyan]macros[/], [cyan]run[/], [cyan]unmacro[/], [cyan]artifacts[/], [cyan]open[/].");
            AnsiConsole.MarkupLine("[grey]Log del visor: " + Markup.Escape(ViewerLog.LogPath) + "[/]");
        }
    }
}
