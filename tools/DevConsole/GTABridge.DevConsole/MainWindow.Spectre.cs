using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GTABridge.DevConsole.Core.Client;
using GTABridge.DevConsole.Core.Commands;
using GTABridge.DevConsole.Core.Formatting;
using GTABridge.DevConsole.Core.Protocol;
using GTABridge.DevConsole.Core.Session;
using Spectre.Console;

namespace GTABridge.DevConsole
{
    public sealed partial class MainWindow
    {
        private int ContentWidth()
        {
            return Math.Max(24, ScreenCols - 22);
        }

        private RichDocument FallbackDocument(string message)
        {
            var document = new RichDocument();
            var line = new RichLine();
            Terminal.Gui.Drawing.Color color = _theme.Error;
            line.Spans.Add(new RichSpan
            {
                Text = message ?? string.Empty,
                Style = new RichStyle
                {
                    Foreground = new RichColor(color.R, color.G, color.B),
                    Bold = true
                }
            });
            document.Lines.Add(line);
            return document;
        }

        private static string Esc(string text)
        {
            return SpectreOutput.Escape(text ?? string.Empty);
        }

        private void WriteStyledCommandLine(IAnsiConsole console, string text, UiTone tone)
        {
            text = text ?? string.Empty;
            if (text.Length == 0)
            {
                console.WriteLine();
                return;
            }
            UiTone effective = tone;
            if (text.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
                effective = UiTone.Error;
            else if (text.StartsWith("> ", StringComparison.Ordinal))
                effective = UiTone.Accent;
            else if (text.StartsWith("AVISO", StringComparison.OrdinalIgnoreCase) ||
                     text.StartsWith("MUTACION pendiente", StringComparison.OrdinalIgnoreCase) ||
                     text.StartsWith("EVAL C# pendiente", StringComparison.OrdinalIgnoreCase))
                effective = UiTone.Warn;
            bool bold = effective == UiTone.Error || effective == UiTone.Accent || effective == UiTone.Warn;
            string tag = SpectreOutput.MarkupTag(_theme, effective, bold);
            console.MarkupLine(tag + Esc(text) + "[/]");
        }

        private void RenderCommandHelp(IAnsiConsole console, string commandName)
        {
            string accent = SpectreOutput.MarkupTag(_theme, UiTone.Accent, true);
            string textTag = SpectreOutput.MarkupTag(_theme, UiTone.Default);
            string muted = SpectreOutput.MarkupTag(_theme, UiTone.Muted);
            string warn = SpectreOutput.MarkupTag(_theme, UiTone.Warn, true);
            string error = SpectreOutput.MarkupTag(_theme, UiTone.Error, true);

            if (!string.IsNullOrEmpty(commandName))
            {
                CommandSpec spec = CommandCatalog.Find(commandName);
                if (spec == null)
                {
                    console.MarkupLine(error + "No hay ayuda local para '" + Esc(commandName) +
                        "' (puede ser un comando de plugin).[/]");
                    return;
                }
                console.Write(new Rule(accent + Esc(spec.Usage) + "[/]"));
                console.MarkupLine(textTag + "  " + Esc(spec.Summary) + "[/]");
                console.MarkupLine(muted + "  Uso: " + Esc(spec.Usage) + "[/]");
                if (spec.Mutation)
                    console.MarkupLine(warn + "  Cambia el estado del juego: pide confirmacion (F8).[/]");
                if (spec.LocalOnly)
                    console.MarkupLine(muted + "  Comando local del visor (nunca se envia al juego).[/]");
                if (string.Equals(spec.Name, "eval", StringComparison.OrdinalIgnoreCase))
                {
                    console.MarkupLine(warn + "  AVISO: ejecuta C# arbitrario en el proceso del juego con tus privilegios.[/]");
                    console.MarkupLine(warn + "  Requiere opt-in en el host: GTABRIDGE_DEVCONSOLE_EVAL=1 al arrancar el juego.[/]");
                    console.MarkupLine(textTag + "  Una sola expresion; sin bloques, bucles, lambdas, new, IO, reflection ni threads.[/]");
                    console.MarkupLine(textTag + "  El filtro evita errores comunes, no es un sandbox de seguridad.[/]");
                }
                return;
            }

            console.Write(new Rule(accent + "COMANDOS INTEGRADOS[/]"));
            var table = new Table().Border(TableBorder.Rounded).Expand();
            table.AddColumn(new TableColumn("[bold " + SpectreOutput.ColorHex(_theme, UiTone.Accent) + "]Uso[/]"));
            table.AddColumn(new TableColumn("[bold " + SpectreOutput.ColorHex(_theme, UiTone.Accent) + "]Descripcion[/]"));
            foreach (CommandSpec spec in CommandCatalog.All)
            {
                string kind = spec.Mutation ? " [mutacion]" : (spec.LocalOnly ? " [visor]" : string.Empty);
                string role = spec.Mutation ? "[bold " + SpectreOutput.ColorHex(_theme, UiTone.Warn) + "]" + Esc(spec.Usage) + "[/]"
                    : "[" + SpectreOutput.ColorHex(_theme, UiTone.Accent) + "]" + Esc(spec.Usage) + "[/]";
                string summary = "[" + SpectreOutput.ColorHex(_theme, UiTone.Default) + "]" + Esc(spec.Summary) +
                    "[/][" + SpectreOutput.ColorHex(_theme, spec.Mutation ? UiTone.Warn : UiTone.Muted) + "]" + Esc(kind) + "[/]";
                table.AddRow(role, summary);
            }
            console.Write(table);
            console.MarkupLine("");
            console.MarkupLine(muted + "Exportar:[/] [" + SpectreOutput.ColorHex(_theme, UiTone.Default) +
                "]" + Esc("export [html|text] [ruta]") + " (por defecto HTML en %LOCALAPPDATA%\\GTABridge\\DevConsole\\exports).[/]");
            console.MarkupLine(muted + "Macros:[/] [" + SpectreOutput.ColorHex(_theme, UiTone.Default) +
                "]macro <nombre> = <comando...> | macros | run <nombre> | @<nombre> | unmacro <nombre>.[/]");
            console.MarkupLine(muted + "Artefactos:[/] [" + SpectreOutput.ColorHex(_theme, UiTone.Default) +
                "]" + Esc("artifacts lista crashes/capturas | open [indice|ruta] (solo carpetas/imagenes/log/dump).") + "[/]");
            console.MarkupLine(warn + "Eval C# (opt-in):[/] [" + SpectreOutput.ColorHex(_theme, UiTone.Warn) +
                "]eval <expresion> | requiere GTABRIDGE_DEVCONSOLE_EVAL=1 en el juego y F8.[/]");
            console.MarkupLine(muted + "  Ejecuta codigo arbitrario con tus privilegios; solo una expresion, sin IO/reflection/threads.[/]");
            console.MarkupLine(textTag + "Comandos de plugins: registrados con DevConsole.RegisterCommand(scope, name, ...) y" +
                " visibles al escribir su nombre (por ejemplo mymod.status). Tab completa.[/]");
            console.MarkupLine(muted + "Teclas: F1 ayuda  F2 seguir  F3 errores  Ctrl+K comandos  / buscar  Q salir[/]");
        }

        private void RenderHelp(IAnsiConsole console)
        {
            string accent = SpectreOutput.MarkupTag(_theme, UiTone.Accent, true);
            string textTag = SpectreOutput.MarkupTag(_theme, UiTone.Default);
            string muted = SpectreOutput.MarkupTag(_theme, UiTone.Muted);
            string warn = SpectreOutput.MarkupTag(_theme, UiTone.Warn, true);
            string accentHex = SpectreOutput.ColorHex(_theme, UiTone.Accent);

            console.Write(new Rule(accent + "GTABridge DevConsole " + ViewerVersion + "[/]"));
            console.MarkupLine(muted + "Herramienta de desarrollo externa para GTA Vice City 1.0 EN[/]");

            console.Write(new Rule(accent + "NAVEGACION (lista izquierda, flechas / raton)[/]"));
            console.Write(HelpTable(
                new[] { "Seccion", "Uso" },
                new string[][]
                {
                    new[] { "Dashboard", "estado de la sesion, jugador, plugins y metricas" },
                    new[] { "Eventos", "feed en vivo con filtros, pausa y detalle" },
                    new[] { "Plugins", "plugins cargados, eventos/errores y metricas" },
                    new[] { "Paneles", "paneles de solo lectura aportados por plugins (DevConsole.RegisterPanel)" },
                    new[] { "Artefactos", "crashes en logs, capturas y ficheros publicados (Enter/Ctrl+O abre)" },
                    new[] { "Entidades", "inspector read-only: jugador, nearest ped/car/object, handles" },
                    new[] { "Comandos", "REPL con historial, sugerencias en vivo y Tab de autocompletado" },
                    new[] { "Inspector", "sesion, estado, env, hooks y snapshot" },
                    new[] { "Errores", "acceso directo a Eventos filtrado por Error" }
                }));

            console.Write(new Rule(accent + "TECLAS[/]"));
            console.Write(HelpTable(
                new[] { "Tecla", "Accion" },
                new string[][]
                {
                    new[] { "F1", "ayuda (lista con flechas/rueda del raton)" },
                    new[] { "F2", "seguir/pausar auto-scroll de Eventos" },
                    new[] { "F3", "filtro errores" },
                    new[] { "F4", "ciclo de filtro por plugin" },
                    new[] { "F8", "confirmar mutacion pendiente" },
                    new[] { "Esc", "cancela confirmacion / cierra sugerencias / vuelve al foco" },
                    new[] { "Ctrl+K", "ir a Comandos y enfocar la linea" },
                    new[] { "Ctrl+E", "exportar HTML de la sesion" },
                    new[] { "Ctrl+O", "abrir artefacto/enlace del evento seleccionado (solo tipos permitidos)" },
                    new[] { "Tab", "autocompletar en Comandos / foco entre paneles" },
                    new[] { "Enter", "ejecuta comando / abre detalle en listas" },
                    new[] { "Q", "salir (Ctrl+Q siempre sale)" }
                }));

            console.Write(new Rule(accent + "SESION (CLI / comandos locales)[/]"));
            console.Write(HelpTable(
                new[] { "Opcion / comando", "Uso" },
                new string[][]
                {
                    new[] { "--record <archivo>", "graba el protocolo NDJSON de la sesion en vivo" },
                    new[] { "--replay <archivo>", "abre una grabacion en modo solo lectura" },
                    new[] { "--connect <h:p> --fingerprint <sha256> --token <secreto>", "adjunta remoto por TLS" },
                    new[] { "remoto: observe / control / full", "politica impuesta por el host (GTABRIDGE_DEVCONSOLE_REMOTE); eval solo con opt-in" },
                    new[] { "--generate-token", "imprime un token aleatorio de 32 bytes (usar en host y visor)" },
                    new[] { "export [html|text] [ruta]", "exporta la timeline (Ctrl+E = HTML por defecto)" },
                    new[] { "macro / macros / run / unmacro / @nombre", "macros de comandos guardadas en macros.json" },
                    new[] { "artifacts / open [indice|ruta]", "lista y abre artefactos permitidos" },
                    new[] { "eval <expresion C#>", "opt-in del host (GTABRIDGE_DEVCONSOLE_EVAL=1); C# arbitrario, requiere F8" }
                }));

            console.Write(new Rule(accent + "COMANDOS[/]"));
            var table = new Table().Border(TableBorder.Rounded).Expand();
            table.AddColumn(new TableColumn("[bold " + accentHex + "]Uso[/]"));
            table.AddColumn(new TableColumn("[bold " + accentHex + "]Descripcion[/]"));
            foreach (CommandSpec spec in CommandCatalog.All)
            {
                string kind = spec.Mutation ? " [mutacion]" : (spec.LocalOnly ? " [visor]" : string.Empty);
                table.AddRow(
                    "[" + accentHex + "]" + Esc(spec.Usage) + "[/]",
                    "[" + SpectreOutput.ColorHex(_theme, UiTone.Default) + "]" + Esc(spec.Summary) +
                    "[/][" + SpectreOutput.ColorHex(_theme, spec.Mutation ? UiTone.Warn : UiTone.Muted) + "]" + Esc(kind) + "[/]");
            }
            console.Write(table);
            console.MarkupLine("");
            console.MarkupLine(warn + "AVISO eval:[/] [" + SpectreOutput.ColorHex(_theme, UiTone.Warn) +
                "]ejecuta C# arbitrario en el proceso del juego con tus privilegios; una sola expresion," +
                " sin IO/reflection/threads. El filtro no es un sandbox.[/]");
            console.MarkupLine(muted + "Los comandos se ejecutan en el hilo del juego via named pipe local;" +
                " si el visor se cierra o la partida no esta, el juego sigue igual (fallback interno).[/]");
        }

        private Table HelpTable(string[] headers, string[][] rows)
        {
            string accentHex = SpectreOutput.ColorHex(_theme, UiTone.Accent);
            string defaultHex = SpectreOutput.ColorHex(_theme, UiTone.Default);
            var table = new Table().Border(TableBorder.Rounded).Expand();
            foreach (string header in headers)
                table.AddColumn(new TableColumn("[bold " + accentHex + "]" + Esc(header) + "[/]"));
            foreach (string[] row in rows)
            {
                var cells = new string[row.Length];
                for (int i = 0; i < row.Length; i++)
                {
                    string hex = i == 0 ? accentHex : defaultHex;
                    cells[i] = "[" + hex + "]" + Esc(row[i]) + "[/]";
                }
                table.AddRow(cells);
            }
            return table;
        }

        private void RenderDashboard(IAnsiConsole console)
        {
            string accent = SpectreOutput.MarkupTag(_theme, UiTone.Accent, true);
            string textTag = SpectreOutput.MarkupTag(_theme, UiTone.Default);
            string muted = SpectreOutput.MarkupTag(_theme, UiTone.Muted);
            string info = SpectreOutput.MarkupTag(_theme, UiTone.Info);
            string success = SpectreOutput.MarkupTag(_theme, UiTone.Success);
            string warn = SpectreOutput.MarkupTag(_theme, UiTone.Warn);
            string error = SpectreOutput.MarkupTag(_theme, UiTone.Error);
            string accentHex = SpectreOutput.ColorHex(_theme, UiTone.Accent);

            HelloMessage hello = _model.Hello;
            StateMessage state = _model.State;
            ConnectionState conn = _model.ConnectionState;

            console.Write(new Rule(accent + "SESION[/]"));
            console.MarkupLine(textTag + "  SDK " + Esc(hello != null ? hello.SdkVersion : "?") +
                "  ·  " + Esc(hello != null ? hello.GameVersion : "VC 1.0 EN") +
                "  ·  pid " + Esc(hello != null ? hello.Pid.ToString(CultureInfo.InvariantCulture) : "?") +
                "  ·  sesion " + Esc(hello != null ? hello.SessionId : "?") + "[/]");
            console.MarkupLine(textTag + "  " + Esc(_model.IsReplay ? "replay " : (_model.IsRemote ? "tls " : "pipe ")) +
                Esc(_model.PipeName) + "  ·  estado " +
                Esc(_model.IsReplay ? "Replay (solo lectura)" : conn.ToString()) +
                "  ·  gaps " + _model.GapCount + "  ·  reconexiones " + _model.ReconnectCount + "[/]");
            if (conn != ConnectionState.Connected && conn != ConnectionState.Connecting &&
                !string.IsNullOrEmpty(_model.ConnectionError))
            {
                string tone = (conn == ConnectionState.ProtocolMismatch || conn == ConnectionState.AuthFailed)
                    ? error : warn;
                console.MarkupLine(tone + "  conexion: " + Esc(_model.ConnectionError) + "[/]");
            }
            if (hello != null)
            {
                console.MarkupLine(muted + "  capacidades: " + Esc(string.Join(", ", hello.Capabilities ?? Array.Empty<string>())) +
                    "  ·  stateHz " + hello.StateHz + "  ·  replay " + hello.RingCapacity +
                    "  ·  transporte " + Esc(hello.IsRemote ? "tls (" + _model.RemotePolicy + ")" : "pipe") + "[/]");
                if (_model.EvalEnabled)
                    console.MarkupLine(warn + "  AVISO: capability eval activa (opt-in) - C# arbitrario en el juego; confirma cada eval con F8[/]");
                if (hello.IsRemote)
                {
                    string policy = _model.RemotePolicy;
                    if (policy == "observe")
                        console.MarkupLine(warn + "  AVISO: sesion remota en modo observe (solo lectura): mutaciones, snapshot y eval los rechaza el host[/]");
                    else if (policy == "control")
                        console.MarkupLine(warn + "  REMOTO control: mutaciones con F8 permitidas; eval no permitido en esta politica[/]");
                    else if (policy == "full")
                        console.MarkupLine(warn + "  REMOTO full: mismas capacidades que el pipe local (eval solo con opt-in y F8)[/]");
                }
            }

            console.MarkupLine("");
            console.Write(new Rule(accent + "JUEGO[/]"));
            if (state == null)
            {
                console.MarkupLine(muted + "  sin estado todavia (arrancando, menu o esperando ticks del juego)[/]");
            }
            else
            {
                string fps = state.Fps.HasValue ? state.Fps.Value.ToString("0.0", CultureInfo.InvariantCulture) + " fps" : "fps --";
                string frame = state.FrameMs.HasValue ? state.FrameMs.Value.ToString("0.0", CultureInfo.InvariantCulture) + " ms" : "frame --";
                string stateTone = string.Equals(state.GameState, "Running", StringComparison.OrdinalIgnoreCase) ? success : info;
                console.MarkupLine(stateTone + "  estado " + Esc(state.GameState ?? "Unknown") +
                    "  ·  uptime " + Esc(TextFormatting.FormatUptime(state.UptimeMs)) +
                    "  ·  " + Esc(fps) + "  ·  " + Esc(frame) + "[/]");
                if (state.Player != null)
                {
                    PlayerState p = state.Player;
                    console.MarkupLine(textTag + "  jugador: vida " +
                        Esc(p.Health.ToString("0.#", CultureInfo.InvariantCulture)) +
                        "  ·  chaleco " + Esc(p.Armour.ToString("0.#", CultureInfo.InvariantCulture)) +
                        "  ·  dinero $" + Esc(p.Money.ToString(CultureInfo.InvariantCulture)) +
                        "  ·  wanted " + Esc(p.Wanted.ToString(CultureInfo.InvariantCulture)) +
                        "  ·  arma " + Esc(string.IsNullOrEmpty(p.Weapon) ? "?" : p.Weapon) + "[/]");
                    if (p.InCar && p.VehicleHandle.HasValue)
                        console.MarkupLine(textTag + "  vehiculo: Car#" + p.VehicleHandle.Value + " (en vehiculo)[/]");
                    else
                        console.MarkupLine(textTag + "  vehiculo: a pie[/]");
                }
                else
                {
                    console.MarkupLine(muted + "  jugador: sin partida en curso[/]");
                }
                if (state.World != null)
                {
                    console.MarkupLine(textTag + "  mundo: zona " +
                        Esc(string.IsNullOrEmpty(state.World.Zone) ? "?" : state.World.Zone) +
                        "  ·  clima " + Esc(string.IsNullOrEmpty(state.World.Weather) ? "?" : state.World.Weather) +
                        "  ·  mision " + Esc(state.Mission != null && state.Mission.Active
                            ? "activa " + state.Mission.Name
                            : "inactiva") + "[/]");
                }
            }

            console.MarkupLine("");
            console.Write(new Rule(accent + "ACTIVIDAD[/]"));
            HistoryCounts counts = _model.History.Counts;
            int[] activity = _model.History.SampleActivity(24);
            console.MarkupLine((counts.Error > 0 ? error : textTag) + "  eventos " + counts.TotalAdded +
                "  ·  info " + counts.Info + "  ·  warn " + counts.Warn +
                "  ·  error " + counts.Error + "  ·  dominio " + counts.Events +
                "  ·  descartados " + counts.Dropped + "[/]");
            console.MarkupLine(info + "  ultimos 24 s: " + Esc(TextFormatting.FormatSparkline(activity, _unicode)) +
                "  ·  en historial " + _model.History.Count + "/" + _model.History.Capacity + "[/]");
            HistoryQueryResult errors = _model.History.Query(new HistoryFilter { Level = LevelFilter.ErrorsOnly }, 1);
            if (errors.Entries.Length > 0)
                console.MarkupLine(error + "  ultimo error: " +
                    Esc(TextFormatting.FormatLine(errors.Entries[errors.Entries.Length - 1])) + "[/]");
            else
                console.MarkupLine(success + "  ultimo error: ninguno[/]");

            console.MarkupLine("");
            PluginState[] plugins = state != null && state.Plugins != null
                ? state.Plugins.ToArray()
                : Array.Empty<PluginState>();
            console.Write(new Rule(accent + "PLUGINS (" + plugins.Length + ")[/]"));
            if (plugins.Length == 0)
            {
                console.MarkupLine(muted + "  (ninguno cargado)[/]");
            }
            else
            {
                var table = new Table().Border(TableBorder.Rounded).Expand();
                foreach (string header in new[] { "Plugin", "Eventos", "Errores" })
                    table.AddColumn(new TableColumn("[bold " + accentHex + "]" + header + "[/]"));
                foreach (PluginState plugin in plugins)
                {
                    string tone = plugin.Errors > 0 ? error : success;
                    table.AddRow(
                        tone + Esc(plugin.Id) + "[/]",
                        textTag + Esc(plugin.Events.ToString(CultureInfo.InvariantCulture)) + "[/]",
                        (plugin.Errors > 0 ? error : muted) + Esc(plugin.Errors.ToString(CultureInfo.InvariantCulture)) + "[/]");
                }
                console.Write(table);
            }

            console.MarkupLine("");
            MetricMessage[] metrics = _model.GetMetrics();
            console.Write(new Rule(accent + "METRICAS (" + metrics.Length + ")[/]"));
            if (metrics.Length == 0)
            {
                console.MarkupLine(muted + "  (ninguna publicada; los plugins pueden usar DevConsole.PublishMetric)[/]");
            }
            else
            {
                var table = new Table().Border(TableBorder.Rounded).Expand();
                foreach (string header in new[] { "Metrica", "Valor", "Tendencia" })
                    table.AddColumn(new TableColumn("[bold " + accentHex + "]" + header + "[/]"));
                int shown = Math.Min(metrics.Length, 10);
                for (int i = 0; i < shown; i++)
                {
                    MetricMessage m = metrics[i];
                    string spark = _model.GetMetricSparkline(m.Scope, m.Key, _unicode);
                    string metricName = string.IsNullOrEmpty(m.Scope) ? m.Key : m.Scope + "/" + m.Key;
                    string value = (m.ValueText ?? "null") + (string.IsNullOrEmpty(m.Unit) ? string.Empty : " " + m.Unit);
                    table.AddRow(
                        info + Esc(metricName) + "[/]",
                        textTag + Esc(value) + "[/]",
                        info + Esc(spark) + "[/]");
                }
                console.Write(table);
                if (metrics.Length > shown)
                    console.MarkupLine(muted + "  ... " + (metrics.Length - shown) + " metricas mas en Plugins[/]");
            }

            string[] warnings = _model.GetWarnings();
            if (warnings.Length > 0)
            {
                console.MarkupLine("");
                console.Write(new Rule(warn + "AVISOS DEL VISOR[/]"));
                for (int i = Math.Max(0, warnings.Length - 3); i < warnings.Length; i++)
                    console.MarkupLine(warn + "  " + Esc(warnings[i]) + "[/]");
            }
        }
    }
}
