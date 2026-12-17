using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using GTABridge.DevConsole.Core.Formatting;
using GTABridge.DevConsole.Core.Protocol;

namespace GTABridge.DevConsole.Core.Session
{
    /// <summary>Everything the viewer knows about a session when exporting a timeline.</summary>
    public sealed class SessionExportData
    {
        public HelloMessage Hello { get; set; }
        public StateMessage State { get; set; }
        public IReadOnlyList<MetricMessage> Metrics { get; set; } = Array.Empty<MetricMessage>();
        public IReadOnlyList<HistoryEntry> Entries { get; set; } = Array.Empty<HistoryEntry>();
        public HistoryCounts Counts { get; set; } = new HistoryCounts();
        public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
        public IReadOnlyList<ArtifactLink> Artifacts { get; set; } = Array.Empty<ArtifactLink>();
        public string Source { get; set; } = string.Empty;
        public bool Replay { get; set; }
        public string ViewerVersion { get; set; } = "0.4.0";
        public DateTimeOffset ExportedAt { get; set; } = DateTimeOffset.Now;
    }

    /// <summary>
    /// Renders a bounded session timeline to a standalone HTML page or plain text. Every
    /// field that comes from the game/plugins is HTML-escaped; nothing is fetched remotely.
    /// </summary>
    public static class SessionExport
    {
        public static string WriteHtml(string path, SessionExportData data)
        {
            string full = Path.GetFullPath(path);
            EnsureDirectory(full);
            File.WriteAllText(full, RenderHtml(data), new UTF8Encoding(false));
            return full;
        }

        public static string WriteText(string path, SessionExportData data)
        {
            string full = Path.GetFullPath(path);
            EnsureDirectory(full);
            File.WriteAllText(full, RenderText(data), new UTF8Encoding(false));
            return full;
        }

        public static string RenderText(SessionExportData data)
        {
            data = data ?? new SessionExportData();
            HelloMessage hello = data.Hello;
            StateMessage state = data.State;
            HistoryCounts counts = data.Counts ?? new HistoryCounts();
            var sb = new StringBuilder(8192);

            sb.AppendLine("GTABridge DevConsole - session timeline");
            sb.AppendLine("Exportado: " + data.ExportedAt.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture) +
                "  |  visor " + (data.ViewerVersion ?? "?"));
            if (hello != null)
            {
                sb.AppendLine("Sesion: " + hello.SessionId + "  |  SDK " + hello.SdkVersion +
                    "  |  " + hello.GameVersion + "  |  pid " + hello.Pid +
                    "  |  inicio " + hello.StartedUtc);
                sb.AppendLine("Capacidades: " + string.Join(", ", hello.Capabilities ?? Array.Empty<string>()) +
                    "  |  stateHz " + hello.StateHz + "  |  ring " + hello.RingCapacity);
            }
            else
            {
                sb.AppendLine("Sesion: (sin hello)");
            }
            sb.AppendLine("Fuente: " + (string.IsNullOrEmpty(data.Source) ? "?" : data.Source) +
                (data.Replay ? "  |  REPLAY (solo lectura)" : string.Empty));
            if (state != null)
            {
                string player = state.Player == null
                    ? "sin jugador"
                    : "vida " + state.Player.Health.ToString("0.#", CultureInfo.InvariantCulture) +
                      " chaleco " + state.Player.Armour.ToString("0.#", CultureInfo.InvariantCulture) +
                      " dinero $" + state.Player.Money + " wanted " + state.Player.Wanted +
                      " arma " + (string.IsNullOrEmpty(state.Player.Weapon) ? "?" : state.Player.Weapon) +
                      (state.Player.InCar ? " enCar" : " a pie");
                string world = state.World == null
                    ? "sin mundo"
                    : "zona " + (string.IsNullOrEmpty(state.World.Zone) ? "?" : state.World.Zone) +
                      " clima " + (string.IsNullOrEmpty(state.World.Weather) ? "?" : state.World.Weather);
                sb.AppendLine("Estado: " + (state.GameState ?? "?") + "  |  uptime " +
                    TextFormatting.FormatUptime(state.UptimeMs) + "  |  " + player + "  |  " + world +
                    (state.Mission != null && state.Mission.Active ? "  |  mision " + state.Mission.Name : string.Empty));
            }
            sb.AppendLine("Eventos: total " + counts.TotalAdded + "  |  info " + counts.Info + "  warn " + counts.Warn +
                "  error " + counts.Error + "  dominio " + counts.Events + "  descartados " + counts.Dropped);

            if (data.Metrics != null && data.Metrics.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Metricas (" + data.Metrics.Count + "):");
                foreach (MetricMessage metric in data.Metrics)
                {
                    if (metric == null)
                        continue;
                    sb.AppendLine("  " + TextFormatting.FormatMetric(metric.Scope, metric.Key, metric.ValueText,
                        metric.Unit, metric.UpdatedUtc));
                }
            }

            if (data.Warnings != null && data.Warnings.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Avisos (" + data.Warnings.Count + "):");
                foreach (string warning in data.Warnings)
                    sb.AppendLine("  " + (warning ?? string.Empty));
            }

            if (data.Artifacts != null && data.Artifacts.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Artefactos (" + data.Artifacts.Count + "):");
                foreach (ArtifactLink artifact in data.Artifacts)
                {
                    if (artifact == null)
                        continue;
                    sb.AppendLine("  [" + artifact.Kind + "] " + artifact.DisplayLabel + " -> " + artifact.Path +
                        (artifact.Exists ? string.Empty : " (no existe)"));
                    if (artifact.Files != null && artifact.Files.Length > 0)
                        sb.AppendLine("    ficheros: " + string.Join(", ", artifact.Files));
                }
            }

            if (data.State != null && data.State.Panels != null && data.State.Panels.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Paneles (" + data.State.Panels.Count + "):");
                foreach (PanelInfo panel in data.State.Panels)
                {
                    if (panel == null)
                        continue;
                    sb.AppendLine("  [" + panel.Id + "] " + panel.Title);
                    if (panel.Lines != null)
                    {
                        foreach (string line in panel.Lines)
                            sb.AppendLine("    " + (line ?? string.Empty));
                    }
                }
            }

            sb.AppendLine();
            sb.AppendLine("--- Timeline (" + (data.Entries != null ? data.Entries.Count : 0) + ") ---");
            if (data.Entries != null)
            {
                foreach (HistoryEntry entry in data.Entries)
                {
                    if (entry == null)
                        continue;
                    sb.AppendLine(TextFormatting.FormatLine(entry));
                    if (entry.Kind == HistoryEntryKind.Event && !string.IsNullOrEmpty(entry.Detail))
                        sb.AppendLine("    payload: " + entry.Detail);
                }
            }
            return sb.ToString();
        }

        public static string RenderHtml(SessionExportData data)
        {
            data = data ?? new SessionExportData();
            HelloMessage hello = data.Hello;
            StateMessage state = data.State;
            HistoryCounts counts = data.Counts ?? new HistoryCounts();
            string exported = data.ExportedAt.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture);

            var sb = new StringBuilder(16384);
            sb.Append("<!DOCTYPE html>\n<html lang=\"es\">\n<head>\n<meta charset=\"utf-8\">\n");
            sb.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
            sb.Append("<title>GTABridge DevConsole - ");
            AppendHtml(sb, hello != null ? hello.SessionId : "session");
            sb.Append("</title>\n<style>\n");
            sb.Append(":root{color-scheme:dark;--bg:#101419;--panel:#171d25;--border:#2b3440;--text:#d9e0e8;--muted:#8796a8;--accent:#57c7ff;--info:#8ecbff;--ok:#7ed957;--warn:#ffc857;--err:#ff6b6b}\n");
            sb.Append("*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--text);font-family:'Segoe UI',system-ui,sans-serif;font-size:14px;line-height:1.45}\n");
            sb.Append("main{max-width:1500px;margin:0 auto;padding:24px}h1{font-size:21px;margin:0 0 4px;color:var(--accent)}h2{font-size:15px;margin:24px 0 8px;color:var(--accent)}\n");
            sb.Append(".meta{color:var(--muted);font-size:12px;margin-bottom:16px}.cards{display:grid;grid-template-columns:repeat(auto-fit,minmax(230px,1fr));gap:10px;margin:14px 0}\n");
            sb.Append(".card{background:var(--panel);border:1px solid var(--border);border-radius:8px;padding:10px 12px}.card b{display:block;color:var(--muted);font-size:11px;text-transform:uppercase;letter-spacing:.06em;margin-bottom:4px}\n");
            sb.Append(".code{font-family:Consolas,'Cascadia Mono',monospace;font-size:12px;word-break:break-word}table{width:100%;border-collapse:collapse;background:var(--panel);border:1px solid var(--border)}\n");
            sb.Append("th,td{padding:6px 8px;border-bottom:1px solid var(--border);text-align:left;vertical-align:top}th{position:sticky;top:0;background:#1d2530;color:var(--muted);font-size:12px;text-transform:uppercase;letter-spacing:.04em}\n");
            sb.Append("td.seq{width:70px;text-align:right;color:var(--muted);font-variant-numeric:tabular-nums}td.time{width:100px;color:var(--muted);white-space:nowrap}\n");
            sb.Append("td.level{width:64px;font-weight:600}td.source{width:130px;color:var(--info)}td.msg{white-space:pre-wrap;word-break:break-word}td.detail{white-space:pre-wrap;word-break:break-word;color:var(--muted);font-family:Consolas,monospace;font-size:12px;max-width:420px}\n");
            sb.Append(".lvl-trace,.lvl-debug{color:var(--muted)}.lvl-info{color:var(--info)}.lvl-warn{color:var(--warn)}.lvl-error{color:var(--err)}.lvl-event{color:var(--ok)}\n");
            sb.Append("ul{margin:6px 0 0 20px;padding:0}footer{margin-top:20px;color:var(--muted);font-size:12px}\n");
            sb.Append("</style>\n</head>\n<body>\n<main>\n");
            sb.Append("<h1>GTABridge DevConsole &mdash; session timeline</h1>\n<div class=\"meta\">Visor ");
            AppendHtml(sb, data.ViewerVersion ?? "?");
            sb.Append(" &middot; exportado ");
            AppendHtml(sb, exported);
            if (data.Replay)
                sb.Append(" &middot; <b>REPLAY (solo lectura)</b>");
            sb.Append("</div>\n");

            sb.Append("<div class=\"cards\">\n");
            if (hello != null)
            {
                AppendCard(sb, "Sesion", hello.SessionId + " | pid " + hello.Pid);
                AppendCard(sb, "SDK / juego", (hello.SdkVersion ?? "?") + " | " + (hello.GameVersion ?? "?"));
                AppendCard(sb, "Inicio", hello.StartedUtc);
                AppendCard(sb, "Capacidades", string.Join(", ", hello.Capabilities ?? Array.Empty<string>()) +
                    " | stateHz " + hello.StateHz + " | ring " + hello.RingCapacity);
            }
            else
            {
                AppendCard(sb, "Sesion", "(sin hello)");
            }
            AppendCard(sb, "Fuente", string.IsNullOrEmpty(data.Source) ? "?" : data.Source);
            if (state != null)
            {
                AppendCard(sb, "Juego", (state.GameState ?? "?") + " | uptime " +
                    TextFormatting.FormatUptime(state.UptimeMs) + " | fps " +
                    (state.Fps.HasValue ? state.Fps.Value.ToString("0.0", CultureInfo.InvariantCulture) : "--") +
                    " | frame " + (state.FrameMs.HasValue ? state.FrameMs.Value.ToString("0.0", CultureInfo.InvariantCulture) : "--") + " ms");
                AppendCard(sb, "Jugador", state.Player == null
                    ? "sin jugador"
                    : "vida " + state.Player.Health.ToString("0.#", CultureInfo.InvariantCulture) +
                      " | chaleco " + state.Player.Armour.ToString("0.#", CultureInfo.InvariantCulture) +
                      " | $" + state.Player.Money + " | wanted " + state.Player.Wanted +
                      " | " + (string.IsNullOrEmpty(state.Player.Weapon) ? "?" : state.Player.Weapon) +
                      (state.Player.InCar ? " | en vehiculo" : " | a pie"));
                AppendCard(sb, "Mundo", state.World == null
                    ? "sin mundo"
                    : "zona " + (string.IsNullOrEmpty(state.World.Zone) ? "?" : state.World.Zone) +
                      " | clima " + (string.IsNullOrEmpty(state.World.Weather) ? "?" : state.World.Weather) +
                      (state.Mission != null && state.Mission.Active ? " | mision " + state.Mission.Name : " | sin mision"));
            }
            AppendCard(sb, "Historial", "total " + counts.TotalAdded + " | info " + counts.Info +
                " | warn " + counts.Warn + " | error " + counts.Error + " | dominio " + counts.Events +
                " | descartados " + counts.Dropped);
            sb.Append("</div>\n");

            if (data.Metrics != null && data.Metrics.Count > 0)
            {
                sb.Append("<h2>Metricas (").Append(data.Metrics.Count.ToString(CultureInfo.InvariantCulture)).Append(")</h2>\n");
                sb.Append("<div class=\"card code\">");
                foreach (MetricMessage metric in data.Metrics)
                {
                    if (metric == null)
                        continue;
                    sb.Append("<div>");
                    AppendHtml(sb, TextFormatting.FormatMetric(metric.Scope, metric.Key, metric.ValueText,
                        metric.Unit, metric.UpdatedUtc));
                    sb.Append("</div>");
                }
                sb.Append("</div>\n");
            }

            if (state != null && state.Panels != null && state.Panels.Count > 0)
            {
                sb.Append("<h2>Paneles (").Append(state.Panels.Count.ToString(CultureInfo.InvariantCulture)).Append(")</h2>\n");
                foreach (PanelInfo panel in state.Panels)
                {
                    if (panel == null)
                        continue;
                    sb.Append("<div class=\"card\"><b>");
                    AppendHtml(sb, panel.Id + " - " + panel.Title);
                    sb.Append("</b><div class=\"code\">");
                    if (panel.Lines != null)
                    {
                        foreach (string line in panel.Lines)
                        {
                            AppendHtml(sb, line ?? string.Empty);
                            sb.Append("<br>");
                        }
                    }
                    sb.Append("</div></div>\n");
                }
            }

            if (data.Artifacts != null && data.Artifacts.Count > 0)
            {
                sb.Append("<h2>Artefactos (").Append(data.Artifacts.Count.ToString(CultureInfo.InvariantCulture)).Append(")</h2>\n<ul>\n");
                foreach (ArtifactLink artifact in data.Artifacts)
                {
                    if (artifact == null)
                        continue;
                    sb.Append("<li><b>");
                    AppendHtml(sb, artifact.Kind ?? "file");
                    sb.Append("</b> ");
                    if (artifact.Exists)
                    {
                        sb.Append("<a href=\"");
                        AppendHtml(sb, FileUri(artifact.Path));
                        sb.Append("\">");
                        AppendHtml(sb, artifact.DisplayLabel);
                        sb.Append("</a>");
                    }
                    else
                    {
                        AppendHtml(sb, artifact.DisplayLabel);
                    }
                    sb.Append(" <span class=\"code\">");
                    AppendHtml(sb, artifact.Path);
                    sb.Append("</span>");
                    if (!artifact.Exists)
                        sb.Append(" (no existe)");
                    sb.Append("</li>\n");
                }
                sb.Append("</ul>\n");
            }

            if (data.Warnings != null && data.Warnings.Count > 0)
            {
                sb.Append("<h2>Avisos (").Append(data.Warnings.Count.ToString(CultureInfo.InvariantCulture)).Append(")</h2>\n<ul>");
                foreach (string warning in data.Warnings)
                {
                    sb.Append("<li>");
                    AppendHtml(sb, warning ?? string.Empty);
                    sb.Append("</li>");
                }
                sb.Append("</ul>\n");
            }

            sb.Append("<h2>Timeline (").Append((data.Entries != null ? data.Entries.Count : 0).ToString(CultureInfo.InvariantCulture)).Append(")</h2>\n");
            sb.Append("<table>\n<thead><tr><th>Seq</th><th>Hora</th><th>Nivel</th><th>Origen</th><th>Mensaje</th><th>Detalle</th></tr></thead>\n<tbody>\n");
            if (data.Entries != null)
            {
                foreach (HistoryEntry entry in data.Entries)
                {
                    if (entry == null)
                        continue;
                    string levelKey = entry.Kind == HistoryEntryKind.Event
                        ? "event"
                        : (entry.Level ?? "info").ToLowerInvariant();
                    sb.Append("<tr class=\"lvl-").Append(EscapeHtml(levelKey)).Append("\">");
                    sb.Append("<td class=\"seq\">").Append(entry.Seq.ToString(CultureInfo.InvariantCulture)).Append("</td>");
                    sb.Append("<td class=\"time\">");
                    AppendHtml(sb, entry.Kind == HistoryEntryKind.Event ? "--:--:--" : TextFormatting.ShortTime(entry.Time));
                    sb.Append("</td><td class=\"level\">");
                    AppendHtml(sb, TextFormatting.LevelBadge(entry).Trim());
                    sb.Append("</td><td class=\"source\">");
                    AppendHtml(sb, entry.Source ?? string.Empty);
                    sb.Append("</td><td class=\"msg\">");
                    AppendHtml(sb, entry.Message ?? string.Empty);
                    if (entry.Repeat > 1)
                        sb.Append(" (x").Append(entry.Repeat.ToString(CultureInfo.InvariantCulture)).Append(")");
                    sb.Append("</td><td class=\"detail\">");
                    AppendHtml(sb, entry.Detail ?? string.Empty);
                    sb.Append("</td></tr>\n");
                }
            }
            sb.Append("</tbody>\n</table>\n");
            sb.Append("<footer>Generado por GTABridge DevConsole ").Append(EscapeHtml(data.ViewerVersion ?? "?"))
                .Append("; archivo autonomo, sin recursos externos.</footer>\n</main>\n</body>\n</html>\n");
            return sb.ToString();
        }

        private static void AppendCard(StringBuilder sb, string title, string value)
        {
            sb.Append("<div class=\"card\"><b>");
            AppendHtml(sb, title);
            sb.Append("</b>");
            AppendHtml(sb, value ?? string.Empty);
            sb.Append("</div>\n");
        }

        public static string EscapeHtml(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            var sb = new StringBuilder(value.Length + 16);
            AppendHtml(sb, value);
            return sb.ToString();
        }

        private static void AppendHtml(StringBuilder sb, string value)
        {
            if (string.IsNullOrEmpty(value))
                return;
            foreach (char c in value)
            {
                switch (c)
                {
                    case '&': sb.Append("&amp;"); break;
                    case '<': sb.Append("&lt;"); break;
                    case '>': sb.Append("&gt;"); break;
                    case '"': sb.Append("&quot;"); break;
                    case '\'': sb.Append("&#39;"); break;
                    default: sb.Append(c); break;
                }
            }
        }

        private static string FileUri(string path)
        {
            if (string.IsNullOrEmpty(path))
                return string.Empty;
            try
            {
                return new Uri(Path.GetFullPath(path)).AbsoluteUri;
            }
            catch (Exception)
            {
                return path;
            }
        }

        private static void EnsureDirectory(string fullPath)
        {
            string directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);
        }
    }
}
