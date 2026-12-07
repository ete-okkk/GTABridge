using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

namespace GTABridge.Studio.Core
{
    public enum StudioMode
    {
        Gui,
        Help,
        CreateHeadless
    }

    public sealed class StudioOptions
    {
        public StudioMode Mode { get; set; } = StudioMode.Gui;
        public string ResumePath { get; set; }
        public CreatePluginRequest CreateRequest { get; set; }
        public string LogPath { get; set; }
        public bool LaunchGame { get; set; }
        public bool ShowConsole { get; set; }
    }

    /// <summary>
    /// Argumentos de linea de comandos. La GUI no los necesita, pero <c>--resume</c> (elevacion)
    /// y <c>--create-headless</c> (verificacion/CI) usan el mismo orquestador que los botones.
    /// </summary>
    public static class StudioCommandLine
    {
        public static StudioOptions Parse(string[] args)
        {
            var options = new StudioOptions();
            if (args == null || args.Length == 0)
                return options;

            string name = null, author = null, parent = null, game = null, version = null;
            string baseKind = null;

            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                switch (arg)
                {
                    case "--help":
                    case "-h":
                    case "/?":
                        options.Mode = StudioMode.Help;
                        return options;

                    case "--resume":
                        options.ResumePath = ReadValue(args, ref i, arg);
                        break;

                    case "--create-headless":
                        options.Mode = StudioMode.CreateHeadless;
                        break;

                    case "--name":
                        name = ReadValue(args, ref i, arg);
                        break;

                    case "--author":
                        author = ReadValue(args, ref i, arg);
                        break;

                    case "--parent":
                        parent = ReadValue(args, ref i, arg);
                        break;

                    case "--game":
                        game = ReadValue(args, ref i, arg);
                        break;

                    case "--version":
                        version = ReadValue(args, ref i, arg);
                        break;

                    case "--base":
                        baseKind = ReadValue(args, ref i, arg);
                        break;

                    case "--log":
                        options.LogPath = ReadValue(args, ref i, arg);
                        break;

                    case "--launch":
                        options.LaunchGame = true;
                        break;

                    case "--show-console":
                        options.ShowConsole = true;
                        break;

                    default:
                        throw new StudioException("Argumento desconocido: " + arg);
                }
            }

            if (options.Mode == StudioMode.CreateHeadless)
            {
                options.CreateRequest = new CreatePluginRequest
                {
                    Name = name ?? string.Empty,
                    Author = string.IsNullOrWhiteSpace(author) ? "GTABridge Studio" : author,
                    ParentDirectory = parent ?? string.Empty,
                    GameFolder = game ?? string.Empty,
                    VersionSpec = version ?? string.Empty,
                    BaseKind = ParseBaseKind(baseKind)
                };
                options.CreateRequest.Validate();
            }
            else if (name != null || parent != null || game != null)
            {
                throw new StudioException(
                    "--name/--parent/--game solo tienen sentido con --create-headless.");
            }

            return options;
        }

        public static string HelpText
        {
            get
            {
                return
                    "GTABridge Studio" + Environment.NewLine + Environment.NewLine +
                    "Uso normal: abre la ventana." + Environment.NewLine +
                    "  GTABridge.Studio.exe" + Environment.NewLine + Environment.NewLine +
                    "Reanudar tras elevar (interno):" + Environment.NewLine +
                    "  GTABridge.Studio.exe --resume <pending-create.json>" + Environment.NewLine + Environment.NewLine +
                    "Crear sin ventana (verificacion/CI):" + Environment.NewLine +
                    "  GTABridge.Studio.exe --create-headless --name MiPlugin --author Tu " +
                    "--parent <carpeta> --game <carpeta del juego> [--version 1.0.1] " +
                    "[--base plugin|script] [--log <archivo>] [--launch]";
            }
        }

        private static PluginBaseKind ParseBaseKind(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return PluginBaseKind.Plugin;

            string text = value.Trim().TrimStart(':');
            if (string.Equals(text, "plugin", StringComparison.OrdinalIgnoreCase)
                || string.Equals(text, "iplugin", StringComparison.OrdinalIgnoreCase))
            {
                return PluginBaseKind.Plugin;
            }

            if (string.Equals(text, "script", StringComparison.OrdinalIgnoreCase))
                return PluginBaseKind.Script;

            throw new StudioException("--base espera 'plugin' o 'script' (no '" + value + "').");
        }

        private static string ReadValue(string[] args, ref int index, string option)
        {
            if (index + 1 >= args.Length)
                throw new StudioException("Falta el valor de " + option + ".");

            index++;
            if (string.IsNullOrWhiteSpace(args[index]))
                throw new StudioException("El valor de " + option + " esta vacio.");

            return args[index];
        }
    }

    public static class ElevationHelper
    {
        /// <summary>
        /// Relanza Studio con <c>runas</c> conservando el estado pendiente. Si el proceso actual es
        /// <c>dotnet.exe</c> (desarrollo), pasa primero el assembly de entrada.
        /// </summary>
        public static System.Diagnostics.ProcessStartInfo BuildElevatedStartInfo(string pendingPath)
        {
            if (string.IsNullOrWhiteSpace(pendingPath))
                throw new ArgumentException("Falta la ruta del estado pendiente.", nameof(pendingPath));

            string processPath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(processPath))
                throw new StudioException("No se pudo determinar el ejecutable de Studio.");

            bool isDotnetHost = string.Equals(
                Path.GetFileNameWithoutExtension(processPath), "dotnet", StringComparison.OrdinalIgnoreCase);

            var arguments = new StringBuilder();
            if (isDotnetHost)
            {
                string assembly = Assembly.GetEntryAssembly() == null
                    ? null
                    : Assembly.GetEntryAssembly().Location;

                if (string.IsNullOrEmpty(assembly))
                    throw new StudioException("No se pudo determinar el assembly de Studio para elevar.");

                arguments.Append(Quote(assembly)).Append(' ');
            }

            arguments.Append("--resume ").Append(Quote(Path.GetFullPath(pendingPath)));

            return new System.Diagnostics.ProcessStartInfo
            {
                FileName = processPath,
                Arguments = arguments.ToString(),
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = Environment.CurrentDirectory
            };
        }

        private static string Quote(string value)
        {
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }
    }
}
