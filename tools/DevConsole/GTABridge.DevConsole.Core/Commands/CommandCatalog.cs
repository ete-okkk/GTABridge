using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GTABridge.DevConsole.Core.Commands
{
    public sealed class CommandSpec
    {
        public string Name { get; set; }
        public string Usage { get; set; }
        public string Summary { get; set; }
        public bool Mutation { get; set; }
        public bool LocalOnly { get; set; }
        public int MinArgs { get; set; }
        public int MaxArgs { get; set; } = int.MaxValue;
    }

    public sealed class ParsedCommand
    {
        public string Name { get; set; } = string.Empty;
        public string[] Args { get; set; } = Array.Empty<string>();
        public string Raw { get; set; } = string.Empty;
        public bool IsEmpty => string.IsNullOrEmpty(Name);
    }

    public static class CommandLineParser
    {
        public const int MaxArgs = 64;
        public const int MaxArgLength = 4096;
        public const int MaxLineLength = 8192;

        public static bool TryParse(string line, out ParsedCommand command, out string error)
        {
            command = new ParsedCommand { Raw = line ?? string.Empty };
            error = null;

            if (string.IsNullOrWhiteSpace(line))
                return true;
            if (line.Length > MaxLineLength)
            {
                error = "line too long (max " + MaxLineLength + " characters)";
                return false;
            }

            var tokens = new List<string>();
            var current = new StringBuilder();
            bool inToken = false;
            char quote = '\0';

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (quote != '\0')
                {
                    if (c == quote)
                    {
                        quote = '\0';
                        continue;
                    }
                    if (c == '\\' && quote == '"' && i + 1 < line.Length)
                    {
                        char next = line[i + 1];
                        if (next == '"' || next == '\\')
                        {
                            current.Append(next);
                            i++;
                            continue;
                        }
                    }
                    current.Append(c);
                    inToken = true;
                    continue;
                }

                if (char.IsWhiteSpace(c))
                {
                    if (inToken)
                    {
                        tokens.Add(current.ToString());
                        current.Clear();
                        inToken = false;
                    }
                    continue;
                }

                if (c == '"' || c == '\'')
                {
                    quote = c;
                    inToken = true;
                    continue;
                }

                current.Append(c);
                inToken = true;
            }

            if (quote != '\0')
            {
                error = "unterminated quote";
                return false;
            }
            if (inToken)
                tokens.Add(current.ToString());

            if (tokens.Count == 0)
                return true;

            if (tokens.Count - 1 > MaxArgs)
            {
                error = "too many arguments (max " + MaxArgs + ")";
                return false;
            }
            for (int i = 0; i < tokens.Count; i++)
            {
                if (tokens[i].Length > MaxArgLength)
                {
                    error = "argument is too long (max " + MaxArgLength + " characters)";
                    return false;
                }
            }

            command.Name = tokens[0].ToLowerInvariant();
            if (tokens.Count > 1)
            {
                command.Args = new string[tokens.Count - 1];
                for (int i = 1; i < tokens.Count; i++)
                    command.Args[i - 1] = tokens[i];
            }
            return true;
        }
    }

    /// <summary>
    /// Built-in command catalog for help, validation and autocomplete. The authoritative
    /// execution always happens in the game thread via the SDK command registry; plugin
    /// commands are accepted without a local spec.
    /// </summary>
    public static class CommandCatalog
    {
        public const int EvalMaxExpressionLength = 1024;

        private static readonly CommandSpec[] Builtins =
        {
            new CommandSpec { Name = "help", Usage = "help [comando]", MinArgs = 0, MaxArgs = 1,
                Summary = "Muestra la ayuda general o de un comando" },
            new CommandSpec { Name = "ping", Usage = "ping", MinArgs = 0, MaxArgs = 0,
                Summary = "Comprueba que el hilo del juego responde" },
            new CommandSpec { Name = "plugins", Usage = "plugins [info <id>]", MinArgs = 0, MaxArgs = 2,
                Summary = "Lista los plugins cargados o muestra el detalle de uno" },
            new CommandSpec { Name = "player", Usage = "player", MinArgs = 0, MaxArgs = 0,
                Summary = "Muestra el estado del jugador" },
            new CommandSpec { Name = "inspect", Usage = "inspect player | nearest <ped|car|object> | <ped|car|object> <handle>",
                MinArgs = 1, MaxArgs = 2, Summary = "Inspecciona el jugador o una entidad" },
            new CommandSpec { Name = "tp", Usage = "tp <x> <y> <z>", MinArgs = 3, MaxArgs = 3,
                Mutation = true, Summary = "Teleporta al jugador (requiere confirmacion)" },
            new CommandSpec { Name = "spawn", Usage = "spawn <modelo> [x y z]", MinArgs = 1, MaxArgs = 4,
                Mutation = true, Summary = "Crea un vehiculo (requiere confirmacion)" },
            new CommandSpec { Name = "hooks", Usage = "hooks", MinArgs = 0, MaxArgs = 0,
                Summary = "Lista los hooks instalados y su estado" },
            new CommandSpec { Name = "env", Usage = "env", MinArgs = 0, MaxArgs = 0,
                Summary = "Muestra version, rutas, switches y sesion" },
            new CommandSpec { Name = "log", Usage = "log tail [n]", MinArgs = 1, MaxArgs = 2,
                Summary = "Lee las ultimas n lineas del log de archivo" },
            new CommandSpec { Name = "metrics", Usage = "metrics", MinArgs = 0, MaxArgs = 0,
                Summary = "Lista las metricas publicadas por el SDK y los plugins" },
            new CommandSpec { Name = "snapshot", Usage = "snapshot [ruta]", MinArgs = 0, MaxArgs = 1,
                Summary = "Exporta el estado y el historial de la sesion" },
            new CommandSpec { Name = "eval", Usage = "eval <expresion C#>", MinArgs = 1, MaxArgs = 64,
                Mutation = true, Summary = "Evalua una expresion C# (opt-in; codigo arbitrario, requiere confirmacion)" },
            new CommandSpec { Name = "clear", Usage = "clear", MinArgs = 0, MaxArgs = 0,
                LocalOnly = true, Summary = "Limpia la vista de eventos (no borra el log del juego)" },
            new CommandSpec { Name = "export", Usage = "export [html|text] [ruta]", MinArgs = 0, MaxArgs = 2,
                LocalOnly = true, Summary = "Exporta la sesion a HTML o texto (visor)" },
            new CommandSpec { Name = "macros", Usage = "macros", MinArgs = 0, MaxArgs = 0,
                LocalOnly = true, Summary = "Lista las macros de comandos guardadas (visor)" },
            new CommandSpec { Name = "macro", Usage = "macro <nombre> = <comando...>", MinArgs = 0, MaxArgs = 64,
                LocalOnly = true, Summary = "Guarda una macro de comando (visor; usar run <nombre> o @nombre)" },
            new CommandSpec { Name = "unmacro", Usage = "unmacro <nombre>", MinArgs = 1, MaxArgs = 1,
                LocalOnly = true, Summary = "Borra una macro de comandos (visor)" },
            new CommandSpec { Name = "run", Usage = "run <nombre>", MinArgs = 1, MaxArgs = 1,
                LocalOnly = true, Summary = "Ejecuta una macro de comandos (visor)" },
            new CommandSpec { Name = "artifacts", Usage = "artifacts", MinArgs = 0, MaxArgs = 0,
                LocalOnly = true, Summary = "Lista crashes, capturas y artefactos publicados (visor)" },
            new CommandSpec { Name = "open", Usage = "open [indice|ruta]", MinArgs = 0, MaxArgs = 1,
                LocalOnly = true, Summary = "Abre un artefacto permitido (carpeta/imagen/log/dump) en el sistema (visor)" }
        };

        private static readonly Dictionary<string, CommandSpec> ByName = BuildMap();

        private static Dictionary<string, CommandSpec> BuildMap()
        {
            var map = new Dictionary<string, CommandSpec>(StringComparer.OrdinalIgnoreCase);
            foreach (CommandSpec spec in Builtins)
                map[spec.Name] = spec;
            return map;
        }

        /// <summary>
        /// Detects the raw <c>eval ...</c> command line and returns the C# expression verbatim
        /// (quotes and spacing preserved: the shell parser would strip C# string delimiters).
        /// </summary>
        public static bool TryGetEvalExpression(string line, out string expression)
        {
            expression = null;
            string trimmed = (line ?? string.Empty).Trim();
            if (trimmed.Length == 0)
                return false;
            int i = 0;
            while (i < trimmed.Length && !char.IsWhiteSpace(trimmed[i]))
                i++;
            if (!string.Equals(trimmed.Substring(0, i), "eval", StringComparison.OrdinalIgnoreCase))
                return false;
            expression = trimmed.Substring(i).Trim();
            return true;
        }

        public static IReadOnlyList<CommandSpec> All => Builtins;

        public static CommandSpec Find(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;
            CommandSpec spec;
            return ByName.TryGetValue(name, out spec) ? spec : null;
        }

        public static bool IsMutation(string name)
        {
            CommandSpec spec = Find(name);
            return spec != null && spec.Mutation;
        }

        public static bool TryValidate(ParsedCommand command, out string error)
        {
            error = null;
            if (command == null || command.IsEmpty)
            {
                error = "empty command";
                return false;
            }

            CommandSpec spec = Find(command.Name);
            if (spec == null)
                return true; // plugin command: the server resolves it

            int count = command.Args == null ? 0 : command.Args.Length;
            if (count < spec.MinArgs || count > spec.MaxArgs)
            {
                error = "usage: " + spec.Usage;
                return false;
            }

            // Numeric arguments of built-ins that clearly require numbers are validated
            // locally so a typo never reaches the game thread.
            if (string.Equals(command.Name, "tp", StringComparison.OrdinalIgnoreCase))
            {
                for (int i = 0; i < 3; i++)
                {
                    if (!double.TryParse(command.Args[i], NumberStyles.Float,
                        CultureInfo.InvariantCulture, out _))
                    {
                        error = "tp expects three numbers: tp <x> <y> <z>";
                        return false;
                    }
                }
            }
            if (string.Equals(command.Name, "eval", StringComparison.OrdinalIgnoreCase))
            {
                string expression = string.Join(" ", command.Args ?? Array.Empty<string>()).Trim();
                if (expression.Length == 0)
                {
                    error = "usage: " + spec.Usage;
                    return false;
                }
                if (expression.Length > EvalMaxExpressionLength)
                {
                    error = "eval expression is too long (max " + EvalMaxExpressionLength + " characters)";
                    return false;
                }
                if (expression.IndexOf('\n') >= 0 || expression.IndexOf('\r') >= 0)
                {
                    error = "eval accepts a single-line expression";
                    return false;
                }
            }
            return true;
        }

        public static string FormatHelp(string commandName = null)
        {
            if (!string.IsNullOrEmpty(commandName))
            {
                CommandSpec spec = Find(commandName);
                if (spec == null)
                    return "No hay ayuda local para '" + commandName + "' (puede ser un comando de plugin).";
                var detail = new StringBuilder();
                detail.Append(spec.Usage).AppendLine().Append("  ").Append(spec.Summary);
                if (spec.Mutation)
                    detail.AppendLine().Append("  Cambia el estado del juego: pide confirmacion.");
                if (string.Equals(spec.Name, "eval", StringComparison.OrdinalIgnoreCase))
                {
                    detail.AppendLine().AppendLine(
                        "  AVISO: ejecuta C# arbitrario en el proceso del juego con tus privilegios.");
                    detail.AppendLine("  Requiere opt-in en el host: GTABRIDGE_DEVCONSOLE_EVAL=1 al arrancar el juego.");
                    detail.AppendLine("  Una sola expresion; sin bloques, bucles, lambdas, new, IO, reflection ni threads.");
                    detail.AppendLine("  El filtro evita errores comunes, no es un sandbox de seguridad.");
                }
                return detail.ToString().TrimEnd();
            }

            var sb = new StringBuilder();
            sb.AppendLine("Comandos integrados:");
            foreach (CommandSpec spec in Builtins)
            {
                sb.Append("  ").Append(spec.Usage.PadRight(52));
                sb.Append(spec.Summary);
                if (spec.Mutation)
                    sb.Append(" [mutacion]");
                else if (spec.LocalOnly)
                    sb.Append(" [visor]");
                sb.AppendLine();
            }
            sb.AppendLine();
            sb.AppendLine("Exportar: export [html|text] [ruta] (por defecto HTML en %LOCALAPPDATA%\\GTABridge\\DevConsole\\exports).");
            sb.AppendLine("Macros: macro <nombre> = <comando...>  |  macros  |  run <nombre>  |  @<nombre>  |  unmacro <nombre>.");
            sb.AppendLine("Artefactos: artifacts lista crashes/capturas  |  open [indice|ruta] (solo carpetas/imagenes/log/dump).");
            sb.AppendLine("Eval C# (opt-in): eval <expresion>  |  requiere GTABRIDGE_DEVCONSOLE_EVAL=1 en el juego y F8.");
            sb.AppendLine("  Ejecuta codigo arbitrario con tus privilegios; solo una expresion, sin IO/reflection/threads.");
            sb.AppendLine("Comandos de plugins: registrados con DevConsole.RegisterCommand(scope, name, ...) y");
            sb.AppendLine("visibles al escribir su nombre (por ejemplo mymod.status). Tab completa.");
            sb.AppendLine("Teclas: F1 ayuda  F2 seguir  F3 errores  Ctrl+K comandos  / buscar  Q salir");
            return sb.ToString().TrimEnd();
        }

        public static string[] GetCommandNames(IEnumerable<string> extraCommands = null)
        {
            var names = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CommandSpec spec in Builtins)
            {
                if (seen.Add(spec.Name))
                    names.Add(spec.Name);
            }
            if (extraCommands != null)
            {
                foreach (string extra in extraCommands)
                {
                    if (!string.IsNullOrWhiteSpace(extra) && seen.Add(extra.Trim()))
                        names.Add(extra.Trim());
                }
            }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names.ToArray();
        }

        /// <summary>One autocomplete suggestion: the token, a short description and the resulting line.</summary>
        public sealed class CommandCompletion
        {
            public string Value { get; set; } = string.Empty;
            public string Detail { get; set; } = string.Empty;
            public string Kind { get; set; } = string.Empty;
            public string CompletedLine { get; set; } = string.Empty;
        }

        private sealed class Candidate
        {
            public string Value;
            public string Detail;
            public string Kind;
        }

        private static CommandCompletion[] BuildItems(string input, List<Candidate> candidates,
            IEnumerable<string> extraCommands, IEnumerable<string> macroNames)
        {
            if (candidates == null || candidates.Count == 0)
                return Array.Empty<CommandCompletion>();
            var values = new List<string>(candidates.Count);
            foreach (Candidate candidate in candidates)
                values.Add(candidate.Value);
            var result = new CommandCompletion[candidates.Count];
            for (int i = 0; i < candidates.Count; i++)
            {
                Candidate candidate = candidates[i];
                result[i] = new CommandCompletion
                {
                    Value = candidate.Value,
                    Detail = candidate.Detail ?? string.Empty,
                    Kind = candidate.Kind ?? string.Empty,
                    CompletedLine = ApplyCompletionFromMatches(input, values, i, extraCommands, macroNames)
                };
            }
            return result;
        }

        private static void AddMatching(List<Candidate> candidates, string[] choices, string prefix, string kind,
            Func<string, string> detail = null)
        {
            foreach (string choice in choices)
            {
                if (choice.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    candidates.Add(new Candidate
                    {
                        Value = choice,
                        Kind = kind,
                        Detail = detail != null ? detail(choice) : string.Empty
                    });
            }
        }

        private static string InspectDetail(string choice)
        {
            switch (choice)
            {
                case "player": return "estado del jugador";
                case "nearest": return "entidad mas cercana (ped/car/object)";
                case "ped": return "ped <handle>";
                case "car": return "car <handle>";
                case "object": return "object <handle>";
                default: return string.Empty;
            }
        }

        private static void AddMacroCandidates(List<Candidate> candidates, IEnumerable<string> macroNames, string prefix)
        {
            if (macroNames == null)
                return;
            var names = new List<string>();
            foreach (string macro in macroNames)
            {
                if (!string.IsNullOrWhiteSpace(macro) &&
                    macro.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    names.Add(macro);
            }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string macro in names)
                candidates.Add(new Candidate { Value = macro, Detail = "macro guardada", Kind = "macro" });
        }

        /// <summary>
        /// Returns completion suggestions for the current input with details for the
        /// interactive suggestion list: command names for the first token, contextual
        /// argument choices, macro names, and plugin ids for <c>plugins info</c>.
        /// </summary>
        public static CommandCompletion[] CompleteItems(string input, IEnumerable<string> extraCommands = null,
            IEnumerable<string> macroNames = null)
        {
            input = input ?? string.Empty;
            bool endsWithSpace = input.Length > 0 && char.IsWhiteSpace(input[input.Length - 1]);
            var candidates = new List<Candidate>();

            string trimmedStart = input.TrimStart();
            if (trimmedStart.StartsWith("@", StringComparison.Ordinal) &&
                trimmedStart.IndexOfAny(new[] { ' ', '\t' }) < 0)
            {
                string atPrefix = trimmedStart.Substring(1);
                if (macroNames != null)
                {
                    var names = new List<string>();
                    foreach (string macro in macroNames)
                    {
                        if (!string.IsNullOrWhiteSpace(macro) &&
                            macro.StartsWith(atPrefix, StringComparison.OrdinalIgnoreCase))
                            names.Add(macro);
                    }
                    names.Sort(StringComparer.OrdinalIgnoreCase);
                    foreach (string macro in names)
                        candidates.Add(new Candidate
                        {
                            Value = "@" + macro,
                            Detail = "macro guardada (equivale a run " + macro + ")",
                            Kind = "macro"
                        });
                }
                return BuildItems(input, candidates, extraCommands, macroNames);
            }

            string[] tokens = input.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);

            if (tokens.Length == 0 || (tokens.Length == 1 && !endsWithSpace))
            {
                string prefix = tokens.Length == 0 ? string.Empty : tokens[0];
                foreach (string name in GetCommandNames(extraCommands))
                {
                    if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        continue;
                    CommandSpec spec = Find(name);
                    candidates.Add(new Candidate
                    {
                        Value = name,
                        Detail = spec != null ? spec.Summary : "comando de plugin",
                        Kind = spec == null ? "plugin" : (spec.Mutation ? "mutacion" : (spec.LocalOnly ? "visor" : "comando"))
                    });
                }
                return BuildItems(input, candidates, extraCommands, macroNames);
            }

            string command = tokens[0].ToLowerInvariant();
            CommandSpec commandSpec = Find(command);
            if (commandSpec == null)
                return Array.Empty<CommandCompletion>();

            if (command == "run" || command == "unmacro")
            {
                if ((tokens.Length == 1 && endsWithSpace) || (tokens.Length == 2 && !endsWithSpace))
                {
                    string prefix = endsWithSpace ? string.Empty : tokens[tokens.Length - 1];
                    AddMacroCandidates(candidates, macroNames, prefix);
                }
                return BuildItems(input, candidates, extraCommands, macroNames);
            }

            if (command == "plugins")
            {
                if (tokens.Length == 1 && endsWithSpace)
                {
                    candidates.Add(new Candidate
                    {
                        Value = "info",
                        Detail = "detalle de un plugin cargado",
                        Kind = "arg"
                    });
                }
                else if (tokens.Length == 2 && !endsWithSpace)
                {
                    string prefix = tokens[1];
                    if ("info".StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        candidates.Add(new Candidate
                        {
                            Value = "info",
                            Detail = "detalle de un plugin cargado",
                            Kind = "arg"
                        });
                }
                else if ((tokens.Length == 2 && endsWithSpace && string.Equals(tokens[1], "info", StringComparison.OrdinalIgnoreCase)) ||
                         (tokens.Length == 3 && !endsWithSpace && string.Equals(tokens[1], "info", StringComparison.OrdinalIgnoreCase)))
                {
                    string prefix = endsWithSpace ? string.Empty : tokens[2];
                    var pluginIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    if (extraCommands != null)
                    {
                        foreach (string extra in extraCommands)
                        {
                            if (string.IsNullOrWhiteSpace(extra))
                                continue;
                            string trimmed = extra.Trim();
                            int dot = trimmed.IndexOf('.');
                            if (dot > 0)
                                pluginIds.Add(trimmed.Substring(0, dot));
                        }
                    }
                    var ids = new List<string>(pluginIds);
                    ids.Sort(StringComparer.OrdinalIgnoreCase);
                    foreach (string id in ids)
                    {
                        if (id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                            candidates.Add(new Candidate { Value = id, Detail = "plugin id", Kind = "arg" });
                    }
                }
                return BuildItems(input, candidates, extraCommands, macroNames);
            }

            if (command == "inspect")
            {
                if (tokens.Length == 1 && endsWithSpace)
                {
                    var first = new List<Candidate>
                    {
                        new Candidate { Value = "player", Detail = "estado del jugador", Kind = "arg" },
                        new Candidate { Value = "nearest", Detail = "nearest ped|car|object", Kind = "arg" },
                        new Candidate { Value = "ped", Detail = "ped <handle>", Kind = "arg" },
                        new Candidate { Value = "car", Detail = "car <handle>", Kind = "arg" },
                        new Candidate { Value = "object", Detail = "object <handle>", Kind = "arg" }
                    };
                    candidates.AddRange(first);
                }
                else if (tokens.Length == 2 && !endsWithSpace)
                {
                    string prefix = tokens[1];
                    AddMatching(candidates, new[] { "player", "nearest", "ped", "car", "object" }, prefix, "arg", InspectDetail);
                }
                else if ((tokens.Length == 2 && endsWithSpace && string.Equals(tokens[1], "nearest", StringComparison.OrdinalIgnoreCase)) ||
                         (tokens.Length == 3 && !endsWithSpace && string.Equals(tokens[1], "nearest", StringComparison.OrdinalIgnoreCase)))
                {
                    string prefix = endsWithSpace ? string.Empty : tokens[2];
                    AddMatching(candidates, new[] { "ped", "car", "object" }, prefix, "arg", InspectDetail);
                }
                return BuildItems(input, candidates, extraCommands, macroNames);
            }

            if (command == "log")
            {
                if ((tokens.Length == 1 && endsWithSpace) || (tokens.Length == 2 && !endsWithSpace))
                {
                    string prefix = endsWithSpace ? string.Empty : tokens[1];
                    if ("tail".StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        candidates.Add(new Candidate { Value = "tail", Detail = "ultimas n lineas del log de archivo", Kind = "arg" });
                }
                return BuildItems(input, candidates, extraCommands, macroNames);
            }

            if (command == "help")
            {
                if ((tokens.Length == 1 && endsWithSpace) || (tokens.Length == 2 && !endsWithSpace))
                {
                    string prefix = endsWithSpace ? string.Empty : tokens[1];
                    foreach (string name in GetCommandNames(extraCommands))
                    {
                        if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                            continue;
                        CommandSpec spec = Find(name);
                        candidates.Add(new Candidate
                        {
                            Value = name,
                            Detail = spec != null ? spec.Summary : "comando de plugin",
                            Kind = spec != null ? "arg" : "plugin"
                        });
                    }
                }
                return BuildItems(input, candidates, extraCommands, macroNames);
            }

            if (command == "export")
            {
                if ((tokens.Length == 1 && endsWithSpace) || (tokens.Length == 2 && !endsWithSpace))
                {
                    string prefix = endsWithSpace ? string.Empty : tokens[1];
                    if ("html".StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        candidates.Add(new Candidate { Value = "html", Detail = "exportar timeline a HTML", Kind = "arg" });
                    if ("text".StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        candidates.Add(new Candidate { Value = "text", Detail = "exportar timeline a texto plano", Kind = "arg" });
                }
                return BuildItems(input, candidates, extraCommands, macroNames);
            }

            return Array.Empty<CommandCompletion>();
        }

        /// <summary>
        /// Returns completion candidates for the current input: command names for the first
        /// token, argument hints (from the built-in usage) for later tokens.
        /// </summary>
        public static string[] Complete(string input, IEnumerable<string> extraCommands = null,
            IEnumerable<string> macroNames = null)
        {
            CommandCompletion[] items = CompleteItems(input, extraCommands, macroNames);
            var result = new string[items.Length];
            for (int i = 0; i < items.Length; i++)
                result[i] = items[i].Value;
            return result;
        }

        /// <summary>Applies the first/next completion candidate to an input line.</summary>
        public static string ApplyCompletion(string input, IEnumerable<string> extraCommands,
            int cycleIndex = 0, IEnumerable<string> macroNames = null)
        {
            input = input ?? string.Empty;
            string[] matches = Complete(input, extraCommands, macroNames);
            return ApplyCompletionFromMatches(input, matches, cycleIndex, extraCommands, macroNames);
        }

        private static string ApplyCompletionFromMatches(string input, IList<string> matches, int cycleIndex,
            IEnumerable<string> extraCommands, IEnumerable<string> macroNames)
        {
            input = input ?? string.Empty;
            if (matches == null || matches.Count == 0)
                return input;

            if (cycleIndex < 0 || cycleIndex >= matches.Count)
                cycleIndex = 0;

            bool endsWithSpace = input.Length > 0 && char.IsWhiteSpace(input[input.Length - 1]);
            int lastTokenStart = input.Length;
            if (!endsWithSpace)
            {
                while (lastTokenStart > 0 && !char.IsWhiteSpace(input[lastTokenStart - 1]))
                    lastTokenStart--;
            }
            string prefix = input.Substring(0, lastTokenStart);
            string replacement = matches[cycleIndex];
            return prefix + replacement + (matches.Count == 1 ? " " : string.Empty);
        }
    }

    /// <summary>Tracks sent commands for timeout and result matching in the UI.</summary>
    public sealed class CommandTracker
    {
        public sealed class Pending
        {
            public string Id { get; set; }
            public string Name { get; set; }
            public DateTimeOffset SentAt { get; set; }
            public TimeSpan Timeout { get; set; }
            public string Tag { get; set; }
        }

        private readonly object _sync = new object();
        private readonly Dictionary<string, Pending> _pending = new Dictionary<string, Pending>(StringComparer.Ordinal);

        public int Count { get { lock (_sync) return _pending.Count; } }

        public void Begin(string id, string name, TimeSpan timeout, string tag = null)
        {
            lock (_sync)
            {
                _pending[id] = new Pending
                {
                    Id = id,
                    Name = name,
                    SentAt = DateTimeOffset.UtcNow,
                    Timeout = timeout,
                    Tag = tag
                };
            }
        }

        public bool Complete(string id, out Pending pending)
        {
            lock (_sync)
            {
                if (!_pending.TryGetValue(id, out pending))
                    return false;
                _pending.Remove(id);
                return true;
            }
        }

        public Pending[] TakeTimedOut(DateTimeOffset now)
        {
            lock (_sync)
            {
                List<Pending> expired = null;
                foreach (Pending item in _pending.Values)
                {
                    if (now - item.SentAt <= item.Timeout)
                        continue;
                    if (expired == null)
                        expired = new List<Pending>();
                    expired.Add(item);
                }
                if (expired == null)
                    return Array.Empty<Pending>();
                foreach (Pending item in expired)
                    _pending.Remove(item.Id);
                return expired.ToArray();
            }
        }

        public Pending[] Clear()
        {
            lock (_sync)
            {
                var all = new Pending[_pending.Count];
                _pending.Values.CopyTo(all, 0);
                _pending.Clear();
                return all;
            }
        }
    }
}
