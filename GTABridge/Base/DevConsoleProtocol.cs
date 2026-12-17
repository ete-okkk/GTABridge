using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GTABridge
{
    /// <summary>
    /// Parsed message sent by the external DevConsole viewer to the game. Only the two
    /// client-to-game types exist: <c>command</c> and <c>ping</c>.
    /// </summary>
    internal sealed class DevConsoleClientMessage
    {
        public string Type;
        public string Id;
        public string Name;
        public string[] Args;
        public bool Confirmed;
    }

    /// <summary>
    /// Wire contract (protocol version 1) between the game-side host and the external
    /// <c>GTABridge.DevConsole</c> process: one UTF-8 JSON object per line, '\n' terminated.
    ///
    /// <para>
    /// The SDK keeps its own tiny writer/reader on purpose: <c>GTABridge.dll</c> must not gain
    /// NuGet dependencies (net48/x86, no binding redirects inside gta-vc.exe), and the parser
    /// in <see cref="JsonValue"/> already exists for settings. The external Core project
    /// mirrors these exact field names and order; golden tests in both test projects pin the
    /// format so the two sides cannot drift apart silently.
    /// </para>
    /// </summary>
    internal static class DevConsoleProtocol
    {
        public const int Version = 1;
        public const string PipePrefix = @"\\.\pipe\GTABridge.DevConsole.";
        public const int MaxLineLength = 1024 * 1024;
        public const int MaxLogMessageLength = 256 * 1024;
        public const int MaxSourceLength = 128;
        public const int MaxCommandIdLength = 64;
        public const int MaxCommandNameLength = 128;
        public const int MaxCommandArgs = 64;
        public const int MaxCommandArgLength = 4096;
        public const int DefaultStateHz = 4;
        public const int DefaultQueueCapacity = 2048;
        public const int DefaultReplayCapacity = 512;
        public const int DefaultMetricCapacity = 512;
        public const int DefaultCommandQueueCapacity = 64;
        public const int DefaultResultQueueCapacity = 256;
        public const int DefaultCommandTimeoutMs = 5000;
        public const int MaxAuthLineLength = 8 * 1024;
        public const int MaxAuthTokenLength = 512;
        public const string TransportPipe = "pipe";
        public const string TransportTls = "tls";

        public const string CapabilitiesJson = "[\"log\",\"state\",\"event\",\"metric\",\"command\"]";
        public const string CapabilitiesWithEvalJson =
            "[\"log\",\"state\",\"event\",\"metric\",\"command\",\"eval\"]";

        public static string PipeNameFor(int pid)
        {
            return PipePrefix + pid.ToString(CultureInfo.InvariantCulture);
        }

        public static string FormatUtc(DateTime utc)
        {
            return utc.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'",
                CultureInfo.InvariantCulture);
        }

        public static string WireLevel(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Trace: return "Trace";
                case LogLevel.Debug: return "Debug";
                case LogLevel.Warn: return "Warn";
                case LogLevel.Error: return "Error";
                case LogLevel.Off: return "Off";
                case LogLevel.Info:
                default: return "Info";
            }
        }

        public static string Truncate(string text, int maxLength)
        {
            if (text == null)
                return null;
            if (maxLength <= 0)
                return string.Empty;
            if (text.Length <= maxLength)
                return text;
            return text.Substring(0, maxLength);
        }

        /// <summary>Appends a quoted JSON string (or <c>null</c>) with RFC 8259 escapes.</summary>
        public static void AppendString(StringBuilder builder, string value)
        {
            if (value == null)
            {
                builder.Append("null");
                return;
            }

            builder.Append('"');
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\b': builder.Append("\\b"); break;
                    case '\f': builder.Append("\\f"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (c < ' ')
                            builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            builder.Append(c);
                        break;
                }
            }
            builder.Append('"');
        }

        public static void AppendNumber(StringBuilder builder, double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                builder.Append("null");
            else
                builder.Append(value.ToString("R", CultureInfo.InvariantCulture));
        }

        public static void AppendProperty(StringBuilder builder, string name, string value)
        {
            builder.Append(',');
            AppendString(builder, name);
            builder.Append(':');
            AppendString(builder, value);
        }

        public static void AppendProperty(StringBuilder builder, string name, long value)
        {
            builder.Append(',');
            AppendString(builder, name);
            builder.Append(':').Append(value.ToString(CultureInfo.InvariantCulture));
        }

        public static void AppendProperty(StringBuilder builder, string name, int value)
        {
            builder.Append(',');
            AppendString(builder, name);
            builder.Append(':').Append(value.ToString(CultureInfo.InvariantCulture));
        }

        public static void AppendProperty(StringBuilder builder, string name, bool value)
        {
            builder.Append(',');
            AppendString(builder, name);
            builder.Append(':').Append(value ? "true" : "false");
        }

        public static void AppendFirst(StringBuilder builder, string name, bool value)
        {
            builder.Append('{');
            AppendString(builder, name);
            builder.Append(':').Append(value ? "true" : "false");
        }

        public static void AppendFirst(StringBuilder builder, string name, long value)
        {
            builder.Append('{');
            AppendString(builder, name);
            builder.Append(':').Append(value.ToString(CultureInfo.InvariantCulture));
        }

        public static void AppendFirst(StringBuilder builder, string name, string value)
        {
            builder.Append('{');
            AppendString(builder, name);
            builder.Append(':');
            AppendString(builder, value);
        }

        public static void AppendProperty(StringBuilder builder, string name, double value)
        {
            builder.Append(',');
            AppendString(builder, name);
            builder.Append(':');
            AppendNumber(builder, value);
        }

        /// <summary>Appends a property whose value is already valid JSON text.</summary>
        public static void AppendRawProperty(StringBuilder builder, string name, string rawJson)
        {
            builder.Append(',');
            AppendString(builder, name);
            builder.Append(':').Append(rawJson ?? "null");
        }

        public static string EncodeHello(string sessionId, int pid, string sdkVersion,
            string gameVersion, string startedUtc, int stateHz, int ringCapacity,
            string logDirectory = null, bool evalEnabled = false,
            string transport = TransportPipe, string remotePolicy = null)
        {
            string effectiveTransport = string.IsNullOrEmpty(transport) ? TransportPipe : transport;
            bool evalAllowed = evalEnabled &&
                (!string.Equals(effectiveTransport, TransportTls, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(remotePolicy, "full", StringComparison.OrdinalIgnoreCase));

            var sb = new StringBuilder(256);
            sb.Append("{\"type\":\"hello\"");
            AppendProperty(sb, "protocol", Version);
            AppendProperty(sb, "sessionId", sessionId);
            AppendProperty(sb, "pid", pid);
            AppendProperty(sb, "sdkVersion", sdkVersion ?? string.Empty);
            AppendProperty(sb, "gameVersion", gameVersion ?? string.Empty);
            AppendProperty(sb, "startedUtc", startedUtc);
            sb.Append(',');
            AppendString(sb, "capabilities");
            sb.Append(':').Append(evalAllowed ? CapabilitiesWithEvalJson : CapabilitiesJson);
            AppendProperty(sb, "stateHz", stateHz);
            AppendProperty(sb, "ringCapacity", ringCapacity);
            AppendProperty(sb, "transport", effectiveTransport);
            if (!string.IsNullOrEmpty(remotePolicy))
                AppendProperty(sb, "remotePolicy", remotePolicy);
            if (!string.IsNullOrEmpty(logDirectory))
                AppendProperty(sb, "logDir", logDirectory);
            sb.Append('}');
            return sb.ToString();
        }

        /// <summary>Viewer -> host authentication line, only used on the remote TLS transport.</summary>
        public static string EncodeAuth(string token)
        {
            var sb = new StringBuilder(96);
            sb.Append("{\"type\":\"auth\",\"protocol\":");
            sb.Append(Version.ToString(CultureInfo.InvariantCulture));
            AppendProperty(sb, "token", token ?? string.Empty);
            sb.Append('}');
            return sb.ToString();
        }

        public static string EncodeAuthOk()
        {
            return "{\"type\":\"authOk\",\"protocol\":" + Version.ToString(CultureInfo.InvariantCulture) + "}";
        }

        public static string EncodeAuthFail()
        {
            return "{\"type\":\"authFail\",\"error\":\"authentication failed\"}";
        }

        /// <summary>
        /// Parses the first line of a remote connection. The caller compares the token in
        /// constant time; this parser only enforces shape and limits.
        /// </summary>
        public static bool TryDecodeAuthLine(string line, out int protocol, out string token,
            out string error)
        {
            protocol = 0;
            token = null;
            error = null;
            if (line == null)
            {
                error = "empty auth line";
                return false;
            }
            if (line.Length > MaxAuthLineLength)
            {
                error = "auth line exceeds maximum length";
                return false;
            }
            string trimmed = line.Trim();
            if (trimmed.Length == 0)
            {
                error = "empty auth line";
                return false;
            }
            JsonValue root;
            if (!JsonValue.TryParse(trimmed, out root, out error))
                return false;
            if (root == null || root.Kind != JsonKind.Object)
            {
                error = "auth message must be a JSON object";
                return false;
            }
            JsonValue type = root["type"];
            if (type == null || type.Kind != JsonKind.String ||
                !string.Equals(type.Text, "auth", StringComparison.Ordinal))
            {
                error = "expected auth message";
                return false;
            }
            JsonValue protocolValue = root["protocol"];
            if (protocolValue == null || protocolValue.Kind != JsonKind.Number)
            {
                error = "auth message without numeric 'protocol'";
                return false;
            }
            protocol = (int)protocolValue.Number;
            JsonValue tokenValue = root["token"];
            if (tokenValue == null || tokenValue.Kind != JsonKind.String ||
                string.IsNullOrEmpty(tokenValue.Text))
            {
                error = "auth message without string 'token'";
                return false;
            }
            if (tokenValue.Text.Length > MaxAuthTokenLength)
            {
                error = "auth token is too long";
                return false;
            }
            token = tokenValue.Text;
            return true;
        }

        public static string EncodeLog(long seq, string time, LogLevel level, string source,
            string message, int repeat)
        {
            var sb = new StringBuilder(128 + (message == null ? 0 : message.Length));
            sb.Append("{\"type\":\"log\"");
            AppendProperty(sb, "seq", seq);
            AppendProperty(sb, "time", time ?? string.Empty);
            AppendProperty(sb, "level", WireLevel(level));
            AppendProperty(sb, "source", source ?? string.Empty);
            AppendProperty(sb, "message", Truncate(message, MaxLogMessageLength) ?? string.Empty);
            if (repeat > 1)
                AppendProperty(sb, "repeat", repeat);
            sb.Append('}');
            return sb.ToString();
        }

        public static string EncodeEvent(long seq, string kind, string source, string payloadJson)
        {
            var sb = new StringBuilder(160);
            sb.Append("{\"type\":\"event\"");
            AppendProperty(sb, "seq", seq);
            AppendProperty(sb, "kind", kind ?? string.Empty);
            AppendProperty(sb, "source", source ?? string.Empty);
            if (payloadJson == null)
            {
                AppendRawProperty(sb, "payload", "null");
            }
            else
            {
                AppendRawProperty(sb, "payload", payloadJson);
            }
            sb.Append('}');
            return sb.ToString();
        }

        public static string EncodeState(long seq, DevConsoleStateSnapshot state)
        {
            if (state == null)
                state = new DevConsoleStateSnapshot();

            var sb = new StringBuilder(512);
            sb.Append("{\"type\":\"state\"");
            AppendProperty(sb, "seq", seq);
            AppendProperty(sb, "uptimeMs", state.UptimeMs);
            AppendProperty(sb, "gameState", state.GameState ?? "Unknown");
            sb.Append(',');
            AppendString(sb, "fps");
            sb.Append(':');
            AppendNumber(sb, state.Fps);
            sb.Append(',');
            AppendString(sb, "frameMs");
            sb.Append(':');
            AppendNumber(sb, state.FrameMs);

            sb.Append(',');
            AppendString(sb, "player");
            sb.Append(':');
            AppendPlayer(sb, state.Player);

            sb.Append(',');
            AppendString(sb, "world");
            sb.Append(':');
            AppendWorld(sb, state.World);

            sb.Append(',');
            AppendString(sb, "mission");
            sb.Append(':');
            AppendMission(sb, state.Mission);

            sb.Append(',');
            AppendString(sb, "plugins");
            sb.Append(':');
            AppendPlugins(sb, state.Plugins);

            sb.Append(',');
            AppendString(sb, "pluginsSummary");
            sb.Append(':');
            AppendPluginsSummary(sb, state.PluginsSummary);

            sb.Append(',');
            AppendString(sb, "commands");
            sb.Append(':');
            AppendCommands(sb, state.Commands);

            sb.Append(',');
            AppendString(sb, "panels");
            sb.Append(':');
            AppendPanels(sb, state.Panels);

            sb.Append(',');
            AppendString(sb, "artifacts");
            sb.Append(':');
            AppendArtifacts(sb, state.Artifacts);

            sb.Append('}');
            return sb.ToString();
        }

        private static void AppendPlayer(StringBuilder sb, DevConsolePlayerState player)
        {
            if (player == null)
            {
                sb.Append("null");
                return;
            }

            sb.Append('{');
            sb.Append("\"health\":");
            AppendNumber(sb, player.Health);
            sb.Append(",\"armour\":");
            AppendNumber(sb, player.Armour);
            AppendProperty(sb, "money", player.Money);
            AppendProperty(sb, "wanted", player.Wanted);
            AppendProperty(sb, "weapon", player.Weapon ?? string.Empty);
            AppendProperty(sb, "inCar", player.InCar);
            sb.Append(',');
            AppendString(sb, "vehicle");
            sb.Append(':');
            if (player.VehicleHandle.HasValue)
                sb.Append(player.VehicleHandle.Value.ToString(CultureInfo.InvariantCulture));
            else
                sb.Append("null");
            sb.Append('}');
        }

        private static void AppendWorld(StringBuilder sb, DevConsoleWorldState world)
        {
            if (world == null)
            {
                sb.Append("null");
                return;
            }

            AppendFirst(sb, "zone", world.Zone ?? string.Empty);
            AppendProperty(sb, "weather", world.Weather ?? string.Empty);
            AppendProperty(sb, "gameTimeMs", world.GameTimeMs);
            sb.Append('}');
        }

        private static void AppendMission(StringBuilder sb, DevConsoleMissionState mission)
        {
            if (mission == null)
            {
                sb.Append("null");
                return;
            }

            AppendFirst(sb, "active", mission.Active);
            AppendProperty(sb, "name", mission.Name ?? string.Empty);
            sb.Append('}');
        }

        private static void AppendPlugins(StringBuilder sb, DevConsolePluginState[] plugins)
        {
            if (plugins == null || plugins.Length == 0)
            {
                sb.Append("[]");
                return;
            }

            sb.Append('[');
            for (int i = 0; i < plugins.Length; i++)
            {
                DevConsolePluginState plugin = plugins[i];
                if (i > 0)
                    sb.Append(',');
                if (plugin == null)
                {
                    sb.Append("null");
                    continue;
                }
                AppendFirst(sb, "id", plugin.Id ?? string.Empty);
                AppendProperty(sb, "events", plugin.Events);
                AppendProperty(sb, "errors", plugin.Errors);
                sb.Append('}');
            }
            sb.Append(']');
        }

        private static void AppendPluginsSummary(StringBuilder sb, DevConsolePluginsSummary summary)
        {
            if (summary == null)
            {
                sb.Append("null");
                return;
            }

            AppendFirst(sb, "count", summary.Count);
            AppendProperty(sb, "events", summary.Events);
            AppendProperty(sb, "errors", summary.Errors);
            sb.Append('}');
        }

        private static void AppendCommands(StringBuilder sb, DevConsoleCommandState[] commands)
        {
            if (commands == null || commands.Length == 0)
            {
                sb.Append("[]");
                return;
            }

            sb.Append('[');
            for (int i = 0; i < commands.Length; i++)
            {
                DevConsoleCommandState command = commands[i];
                if (i > 0)
                    sb.Append(',');
                if (command == null)
                {
                    sb.Append("null");
                    continue;
                }
                AppendFirst(sb, "name", command.Name ?? string.Empty);
                AppendProperty(sb, "summary", command.Summary ?? string.Empty);
                AppendProperty(sb, "mutation", command.Mutation);
                sb.Append('}');
            }
            sb.Append(']');
        }

        private static void AppendPanels(StringBuilder sb, DevConsolePanelState[] panels)
        {
            if (panels == null || panels.Length == 0)
            {
                sb.Append("[]");
                return;
            }

            sb.Append('[');
            for (int i = 0; i < panels.Length; i++)
            {
                if (i > 0)
                    sb.Append(',');
                DevConsolePanelState panel = panels[i];
                if (panel == null)
                {
                    sb.Append("null");
                    continue;
                }
                AppendFirst(sb, "id", panel.Id ?? string.Empty);
                AppendProperty(sb, "title", panel.Title ?? string.Empty);
                sb.Append(",\"lines\":[");
                string[] lines = panel.Lines ?? new string[0];
                for (int line = 0; line < lines.Length; line++)
                {
                    if (line > 0)
                        sb.Append(',');
                    AppendString(sb, lines[line] ?? string.Empty);
                }
                sb.Append("]}");
            }
            sb.Append(']');
        }

        private static void AppendArtifacts(StringBuilder sb, DevConsoleArtifactState[] artifacts)
        {
            if (artifacts == null || artifacts.Length == 0)
            {
                sb.Append("[]");
                return;
            }

            sb.Append('[');
            for (int i = 0; i < artifacts.Length; i++)
            {
                if (i > 0)
                    sb.Append(',');
                DevConsoleArtifactState artifact = artifacts[i];
                if (artifact == null)
                {
                    sb.Append("null");
                    continue;
                }
                AppendFirst(sb, "id", artifact.Id ?? string.Empty);
                AppendProperty(sb, "kind", artifact.Kind ?? string.Empty);
                AppendProperty(sb, "label", artifact.Label ?? string.Empty);
                AppendProperty(sb, "path", artifact.Path ?? string.Empty);
                sb.Append('}');
            }
            sb.Append(']');
        }

        public static string EncodeMetric(long seq, DevConsoleMetricSnapshot metric)
        {
            if (metric == null)
                return null;

            var sb = new StringBuilder(192);
            sb.Append("{\"type\":\"metric\"");
            AppendProperty(sb, "seq", seq);
            AppendProperty(sb, "scope", metric.Scope ?? string.Empty);
            AppendProperty(sb, "key", metric.Key ?? string.Empty);
            sb.Append(',');
            AppendString(sb, "value");
            sb.Append(':');
            sb.Append(metric.ValueJson ?? "null");
            sb.Append(',');
            AppendString(sb, "unit");
            sb.Append(':');
            if (metric.Unit == null)
                sb.Append("null");
            else
                AppendString(sb, metric.Unit);
            sb.Append(',');
            AppendString(sb, "tags");
            sb.Append(':').Append(metric.TagsJson ?? "null");
            AppendProperty(sb, "updatedUtc", metric.UpdatedUtc ?? string.Empty);
            sb.Append('}');
            return sb.ToString();
        }

        public static string EncodeCommandResult(string id, bool ok, string[] lines, string error,
            long durationMs)
        {
            var sb = new StringBuilder(160);
            sb.Append("{\"type\":\"commandResult\"");
            AppendProperty(sb, "id", id ?? string.Empty);
            AppendProperty(sb, "ok", ok);
            sb.Append(',');
            AppendString(sb, "lines");
            sb.Append(":[");
            if (lines != null)
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    if (i > 0)
                        sb.Append(',');
                    AppendString(sb, lines[i] ?? string.Empty);
                }
            }
            sb.Append(']');
            sb.Append(',');
            AppendString(sb, "error");
            sb.Append(':');
            if (error == null)
                sb.Append("null");
            else
                AppendString(sb, error);
            AppendProperty(sb, "durationMs", durationMs);
            sb.Append('}');
            return sb.ToString();
        }

        internal static string EncodeClientCommand(string id, string name, string[] args, bool confirmed)
        {
            var sb = new StringBuilder(96);
            sb.Append("{\"type\":\"command\"");
            AppendProperty(sb, "id", id ?? string.Empty);
            AppendProperty(sb, "name", name ?? string.Empty);
            sb.Append(',');
            AppendString(sb, "args");
            sb.Append(":[");
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    AppendString(sb, args[i] ?? string.Empty);
                }
            }
            sb.Append(']');
            if (confirmed)
                AppendProperty(sb, "confirmed", true);
            sb.Append('}');
            return sb.ToString();
        }

        public static string EncodePong(string id)
        {
            var sb = new StringBuilder(64);
            sb.Append("{\"type\":\"pong\"");
            AppendProperty(sb, "id", id ?? string.Empty);
            sb.Append('}');
            return sb.ToString();
        }

        /// <summary>
        /// Parses one client line. Returns false on malformed/oversized/unknown messages and
        /// sets <paramref name="error"/> to a short reason; when the line was valid JSON with
        /// an unknown or bad <c>type</c>, <paramref name="message"/> still carries that type
        /// so the caller can warn once instead of logging every bad line.
        /// </summary>
        public static bool TryDecodeClientMessage(string line, out DevConsoleClientMessage message,
            out string error)
        {
            message = null;
            error = null;

            if (line == null)
            {
                error = "empty line";
                return false;
            }
            if (line.Length > MaxLineLength)
            {
                error = "line exceeds " + MaxLineLength + " characters";
                return false;
            }

            string trimmed = line.Trim();
            if (trimmed.Length == 0)
            {
                error = "empty line";
                return false;
            }

            JsonValue root;
            if (!JsonValue.TryParse(trimmed, out root, out error))
                return false;
            if (root == null || root.Kind != JsonKind.Object)
            {
                error = "message is not a JSON object";
                return false;
            }

            JsonValue typeValue = root["type"];
            string type = typeValue != null && typeValue.Kind == JsonKind.String ? typeValue.Text : null;
            if (string.IsNullOrEmpty(type))
            {
                error = "missing string 'type'";
                return false;
            }

            var parsed = new DevConsoleClientMessage { Type = type };
            message = parsed;

            if (string.Equals(type, "ping", StringComparison.Ordinal))
            {
                JsonValue idValue = root["id"];
                if (idValue != null && idValue.Kind == JsonKind.String)
                    parsed.Id = Truncate(idValue.Text, MaxCommandIdLength);
                return true;
            }

            if (!string.Equals(type, "command", StringComparison.Ordinal))
            {
                error = "unknown message type '" + Truncate(type, 64) + "'";
                return false;
            }

            JsonValue commandId = root["id"];
            if (commandId == null || commandId.Kind != JsonKind.String ||
                string.IsNullOrEmpty(commandId.Text))
            {
                error = "command without string 'id'";
                return false;
            }
            if (commandId.Text.Length > MaxCommandIdLength)
            {
                error = "command 'id' is too long";
                return false;
            }
            parsed.Id = commandId.Text;

            JsonValue nameValue = root["name"];
            if (nameValue == null || nameValue.Kind != JsonKind.String ||
                string.IsNullOrEmpty(nameValue.Text))
            {
                error = "command without string 'name'";
                return false;
            }
            if (nameValue.Text.Length > MaxCommandNameLength)
            {
                error = "command 'name' is too long";
                return false;
            }
            parsed.Name = nameValue.Text;

            JsonValue confirmedValue = root["confirmed"];
            if (confirmedValue != null && confirmedValue.Kind == JsonKind.Bool)
                parsed.Confirmed = confirmedValue.Bool;

            var args = new List<string>();
            JsonValue argsValue = root["args"];
            if (argsValue != null && argsValue.Kind != JsonKind.Null)
            {
                if (argsValue.Kind != JsonKind.Array)
                {
                    error = "command 'args' must be an array";
                    return false;
                }
                if (argsValue.Items == null || argsValue.Items.Count > MaxCommandArgs)
                {
                    error = "too many command arguments (max " + MaxCommandArgs + ")";
                    return false;
                }
                foreach (JsonValue item in argsValue.Items)
                {
                    if (item == null || item.Kind != JsonKind.String)
                    {
                        error = "command arguments must be strings";
                        return false;
                    }
                    if (item.Text.Length > MaxCommandArgLength)
                    {
                        error = "command argument is too long";
                        return false;
                    }
                    args.Add(item.Text);
                }
            }
            parsed.Args = args.ToArray();
            return true;
        }
    }
}
