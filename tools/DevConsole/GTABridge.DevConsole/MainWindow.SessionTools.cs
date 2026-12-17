using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using GTABridge.DevConsole.Core.Commands;
using GTABridge.DevConsole.Core.Formatting;
using GTABridge.DevConsole.Core.Session;

namespace GTABridge.DevConsole
{
    public sealed partial class MainWindow
    {
        private const string ViewerVersion = "0.6.0";

        private readonly CommandMacroStore _macros = CommandMacroStore.LoadDefault();
        private int _macroDepth;
        private string _selfTestExport;

        private void ExportFromShortcut()
        {
            string result;
            if (TryExportSession("html", null, out result))
            {
                AppendCommandOutput(result, UiTone.Success);
                SetStatus(result, UiTone.Success);
            }
            else
            {
                AppendCommandOutput("ERROR: " + result, UiTone.Error);
                SetStatus("Exportacion fallida: " + result, UiTone.Error);
            }
            RefreshCommandsOutput();
        }

        private string DefaultExportPath(string format)
        {
            string baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(baseDir))
                baseDir = Path.GetTempPath();
            string exports = Path.Combine(baseDir, "GTABridge", "DevConsole", "exports");
            string session = _model.Hello != null && !string.IsNullOrEmpty(_model.Hello.SessionId)
                ? _model.Hello.SessionId
                : (_model.IsReplay ? "replay" : "session");
            var safe = new StringBuilder();
            foreach (char c in session)
            {
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_')
                    safe.Append(c);
                else
                    safe.Append('_');
            }
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            return Path.Combine(exports, "devconsole-" + safe + "-" + stamp + (format == "text" ? ".txt" : ".html"));
        }

        private bool TryExportSession(string format, string path, out string result)
        {
            format = string.Equals(format, "text", StringComparison.OrdinalIgnoreCase) ? "text" : "html";
            string target;
            try
            {
                target = string.IsNullOrWhiteSpace(path) ? DefaultExportPath(format) : Path.GetFullPath(path.Trim().Trim('"'));
                HistoryQueryResult query = _model.History.Query(new HistoryFilter(), EventHistory.DefaultCapacity);
                var data = new SessionExportData
                {
                    Hello = _model.Hello,
                    State = _model.State,
                    Metrics = _model.GetMetrics(),
                    Entries = query.Entries,
                    Counts = query.Counts,
                    Warnings = _model.GetWarnings(),
                    Artifacts = CollectArtifacts(),
                    Source = _model.IsReplay ? "replay " + _model.ReplayPath
                        : (_model.IsRemote ? "tls " : "pipe ") + _model.PipeName,
                    Replay = _model.IsReplay,
                    ViewerVersion = ViewerVersion,
                    ExportedAt = DateTimeOffset.Now
                };
                string full = format == "text"
                    ? SessionExport.WriteText(target, data)
                    : SessionExport.WriteHtml(target, data);
                result = "Exportado " + format.ToUpperInvariant() + ": " + full +
                    "  (" + query.Entries.Length.ToString(CultureInfo.InvariantCulture) + " eventos)";
                return true;
            }
            catch (Exception ex)
            {
                result = ex.Message;
                return false;
            }
        }

        /// <summary>Executes viewer-local commands. Returns true when the line was consumed.</summary>
        private bool TryHandleLocalCommand(ParsedCommand command, string rawLine, string line)
        {
            if (command == null || command.IsEmpty)
                return false;

            if (TryHandleArtifactCommand(command, out string artifactError))
            {
                if (!string.IsNullOrEmpty(artifactError))
                {
                    AppendCommandOutput("ERROR: " + artifactError, UiTone.Error);
                    RefreshCommandsOutput();
                }
                return true;
            }

            if (string.Equals(command.Name, "export", StringComparison.OrdinalIgnoreCase))
            {
                string format = "html";
                string path = null;
                if (command.Args.Length == 1)
                {
                    if (IsFormatArg(command.Args[0]))
                        format = NormalizeFormat(command.Args[0]);
                    else
                    {
                        path = command.Args[0];
                        format = path.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ? "text" : "html";
                    }
                }
                else if (command.Args.Length == 2)
                {
                    if (!IsFormatArg(command.Args[0]))
                    {
                        AppendCommandOutput("ERROR: usage: export [html|text] [ruta]", UiTone.Error);
                        return true;
                    }
                    format = NormalizeFormat(command.Args[0]);
                    path = command.Args[1];
                }
                else if (command.Args.Length > 2)
                {
                    AppendCommandOutput("ERROR: usage: export [html|text] [ruta]", UiTone.Error);
                    return true;
                }

                string result;
                if (TryExportSession(format, path, out result))
                {
                    AppendCommandOutput(result, UiTone.Success);
                    SetStatus(result, UiTone.Success);
                }
                else
                {
                    AppendCommandOutput("ERROR: " + result, UiTone.Error);
                    SetStatus("Exportacion fallida: " + result, UiTone.Error);
                }
                RefreshCommandsOutput();
                return true;
            }

            if (string.Equals(command.Name, "macros", StringComparison.OrdinalIgnoreCase))
            {
                if (command.Args.Length != 0)
                {
                    AppendCommandOutput("ERROR: usage: macros", UiTone.Error);
                    RefreshCommandsOutput();
                    return true;
                }
                ListMacros();
                RefreshCommandsOutput();
                return true;
            }

            if (string.Equals(command.Name, "macro", StringComparison.OrdinalIgnoreCase))
            {
                string rest = RawArgumentText(line);
                if (rest.Length == 0)
                {
                    ListMacros();
                    RefreshCommandsOutput();
                    return true;
                }

                int split = rest.IndexOfAny(new[] { ' ', '\t' });
                string name = split < 0 ? rest : rest.Substring(0, split);
                string body = split < 0 ? string.Empty : rest.Substring(split + 1).Trim();
                if (body.StartsWith("=", StringComparison.Ordinal))
                    body = body.Substring(1).Trim();
                if (body.Length == 0)
                {
                    AppendCommandOutput("ERROR: usage: macro <nombre> = <comando...>  (o 'macro' para listar)", UiTone.Error);
                    RefreshCommandsOutput();
                    return true;
                }

                string error;
                if (!_macros.Set(name, body, out error))
                {
                    AppendCommandOutput("ERROR: " + error, UiTone.Error);
                    RefreshCommandsOutput();
                    return true;
                }
                string saveError;
                if (!_macros.Save(out saveError))
                    AppendCommandOutput("AVISO: macro guardada en memoria, no en disco: " + saveError, UiTone.Warn);
                AppendCommandOutput("Macro '" + name.Trim() + "' = " + body + "  (usa run " + name.Trim() + " o @" + name.Trim() + ")", UiTone.Success);
                RefreshCommandsOutput();
                return true;
            }

            if (string.Equals(command.Name, "unmacro", StringComparison.OrdinalIgnoreCase))
            {
                if (command.Args.Length != 1)
                {
                    AppendCommandOutput("ERROR: usage: unmacro <nombre>", UiTone.Error);
                    RefreshCommandsOutput();
                    return true;
                }
                string error;
                if (!_macros.Remove(command.Args[0], out error))
                {
                    AppendCommandOutput("ERROR: " + error, UiTone.Error);
                    RefreshCommandsOutput();
                    return true;
                }
                string saveError;
                if (!_macros.Save(out saveError))
                    AppendCommandOutput("AVISO: macro borrada en memoria, no en disco: " + saveError, UiTone.Warn);
                AppendCommandOutput("Macro borrada: " + command.Args[0], UiTone.Success);
                RefreshCommandsOutput();
                return true;
            }

            if (string.Equals(command.Name, "run", StringComparison.OrdinalIgnoreCase))
            {
                if (command.Args.Length != 1)
                {
                    AppendCommandOutput("ERROR: usage: run <nombre>", UiTone.Error);
                    RefreshCommandsOutput();
                    return true;
                }
                RunMacro(command.Args[0]);
                RefreshCommandsOutput();
                return true;
            }

            return false;
        }

        private static bool IsFormatArg(string value)
        {
            return string.Equals(value, "html", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "text", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "txt", StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeFormat(string value)
        {
            return string.Equals(value, "html", StringComparison.OrdinalIgnoreCase) ? "html" : "text";
        }

        private static string RawArgumentText(string line)
        {
            if (string.IsNullOrEmpty(line))
                return string.Empty;
            int i = 0;
            while (i < line.Length && char.IsWhiteSpace(line[i])) i++;
            while (i < line.Length && !char.IsWhiteSpace(line[i])) i++;
            return line.Substring(i).Trim();
        }

        private void ListMacros()
        {
            KeyValuePair<string, string>[] macros = _macros.All;
            if (macros.Length == 0)
            {
                AppendCommandOutput("(no hay macros guardadas; crea una con: macro <nombre> = <comando...>)", UiTone.Muted);
                return;
            }
            AppendCommandOutput("Macros guardadas (" + macros.Length + ") en " + _macros.FilePath + ":", UiTone.Accent);
            foreach (KeyValuePair<string, string> pair in macros)
                AppendCommandOutput("  " + pair.Key.PadRight(16) + " = " + pair.Value, UiTone.Default);
        }

        private void RunMacro(string name)
        {
            string line;
            if (!_macros.TryGet(name, out line))
            {
                AppendCommandOutput("ERROR: macro not found: " + name + "  (usa 'macros' para verlas)", UiTone.Error);
                return;
            }
            if (_macroDepth >= 4)
            {
                AppendCommandOutput("ERROR: demasiadas macros encadenadas (max 4)", UiTone.Error);
                return;
            }
            _macroDepth++;
            try
            {
                AppendCommandOutput("> " + line + "  [macro " + name.Trim() + "]", UiTone.Accent);
                ExecuteCommandLine(line);
            }
            finally
            {
                _macroDepth--;
            }
        }

        private void ExpandAtMacro(string line)
        {
            string name = line.Substring(1).Trim();
            if (name.Length == 0 || name.IndexOfAny(new[] { ' ', '\t' }) >= 0)
            {
                AppendCommandOutput("ERROR: usage: @<nombre>", UiTone.Error);
                RefreshCommandsOutput();
                return;
            }
            RunMacro(name);
            RefreshCommandsOutput();
        }
    }
}
