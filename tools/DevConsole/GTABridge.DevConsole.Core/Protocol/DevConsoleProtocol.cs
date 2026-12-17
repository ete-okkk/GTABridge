using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace GTABridge.DevConsole.Core.Protocol
{
    /// <summary>Protocol version 1 wire contract shared with GTABridge.dll (DevConsoleProtocol.cs).</summary>
    public static class DevConsoleProtocol
    {
        public const int Version = 1;
        public const string PipePrefix = @"\\.\pipe\GTABridge.DevConsole.";
        public const string PipeNamePrefix = "GTABridge.DevConsole.";
        public const int MaxLineLength = 1024 * 1024;
        public const int MaxAuthLineLength = 8 * 1024;
        public const int MaxAuthTokenLength = 512;
        public const string TransportPipe = "pipe";
        public const string TransportTls = "tls";

        public static void AppendJsonString(StringBuilder builder, string value)
        {
            if (value == null)
            {
                builder.Append("null");
                return;
            }
            builder.Append('"');
            foreach (char c in value)
            {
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

        public static string EncodeCommand(string id, string name, IReadOnlyList<string> args,
            bool confirmed = false)
        {
            var sb = new StringBuilder(128);
            sb.Append("{\"type\":\"command\",\"id\":");
            AppendJsonString(sb, id ?? string.Empty);
            sb.Append(",\"name\":");
            AppendJsonString(sb, name ?? string.Empty);
            sb.Append(",\"args\":[");
            if (args != null)
            {
                for (int i = 0; i < args.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    AppendJsonString(sb, args[i] ?? string.Empty);
                }
            }
            sb.Append(']');
            if (confirmed)
                sb.Append(",\"confirmed\":true");
            sb.Append('}');
            return sb.ToString();
        }

        public static string EncodePing(string id)
        {
            var sb = new StringBuilder(64);
            sb.Append("{\"type\":\"ping\",\"id\":");
            AppendJsonString(sb, id ?? string.Empty);
            sb.Append('}');
            return sb.ToString();
        }

        /// <summary>Remote TLS transport authentication line (before the protocol hello).</summary>
        public static string EncodeAuth(string token)
        {
            var sb = new StringBuilder(96);
            sb.Append("{\"type\":\"auth\",\"protocol\":");
            sb.Append(Version.ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"token\":");
            AppendJsonString(sb, token ?? string.Empty);
            sb.Append('}');
            return sb.ToString();
        }
    }

    public enum ProtocolMessageKind
    {
        Hello,
        Log,
        Event,
        State,
        Metric,
        CommandResult,
        Pong,
        Unknown
    }

    public abstract class ProtocolMessage
    {
        public ProtocolMessageKind Kind { get; protected set; }
        public long Seq { get; protected set; }
        public abstract bool HasSequence { get; }
    }

    public sealed class HelloMessage : ProtocolMessage
    {
        public int Protocol { get; set; }
        public string SessionId { get; set; } = string.Empty;
        public int Pid { get; set; }
        public string SdkVersion { get; set; } = string.Empty;
        public string GameVersion { get; set; } = string.Empty;
        public string StartedUtc { get; set; } = string.Empty;
        public string[] Capabilities { get; set; } = Array.Empty<string>();
        public int StateHz { get; set; }
        public int RingCapacity { get; set; }
        public string LogDirectory { get; set; } = string.Empty;
        /// <summary>"pipe" (local, default when absent) or "tls" (remote).</summary>
        public string Transport { get; set; } = DevConsoleProtocol.TransportPipe;
        /// <summary>"observe", "control" or "full" on remote connections; empty on local pipes.</summary>
        public string RemotePolicy { get; set; } = string.Empty;
        public bool IsRemote => string.Equals(Transport, DevConsoleProtocol.TransportTls,
            StringComparison.OrdinalIgnoreCase);
        public override bool HasSequence => false;

        public HelloMessage()
        {
            Kind = ProtocolMessageKind.Hello;
        }
    }

    public sealed class LogMessage : ProtocolMessage
    {
        public string Time { get; set; } = string.Empty;
        public string Level { get; set; } = "Info";
        public string Source { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public int Repeat { get; set; } = 1;
        public override bool HasSequence => true;

        public LogMessage()
        {
            Kind = ProtocolMessageKind.Log;
        }

        public LogMessage(long seq)
        {
            Kind = ProtocolMessageKind.Log;
            Seq = seq;
        }
    }

    public sealed class EventMessage : ProtocolMessage
    {
        public string KindName { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;
        public string PayloadJson { get; set; }
        public override bool HasSequence => true;

        public EventMessage()
        {
            Kind = ProtocolMessageKind.Event;
        }

        public EventMessage(long seq)
        {
            Kind = ProtocolMessageKind.Event;
            Seq = seq;
        }
    }

    public sealed class PlayerState
    {
        public double Health { get; set; }
        public double Armour { get; set; }
        public int Money { get; set; }
        public int Wanted { get; set; }
        public string Weapon { get; set; } = string.Empty;
        public bool InCar { get; set; }
        public int? VehicleHandle { get; set; }
    }

    public sealed class WorldState
    {
        public string Zone { get; set; } = string.Empty;
        public string Weather { get; set; } = string.Empty;
        public int GameTimeMs { get; set; }
    }

    public sealed class MissionState
    {
        public bool Active { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public sealed class PluginState
    {
        public string Id { get; set; } = string.Empty;
        public int Events { get; set; }
        public int Errors { get; set; }
    }

    public sealed class PluginsSummary
    {
        public int Count { get; set; }
        public int Events { get; set; }
        public int Errors { get; set; }
    }

    public sealed class PluginCommandInfo
    {
        public string Name { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public bool Mutation { get; set; }
    }

    public sealed class PanelInfo
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string[] Lines { get; set; } = Array.Empty<string>();
    }

    public sealed class ArtifactInfo
    {
        public string Id { get; set; } = string.Empty;
        public string Kind { get; set; } = "file";
        public string Label { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
    }

    public sealed class StateMessage : ProtocolMessage
    {
        public long UptimeMs { get; set; }
        public string GameState { get; set; } = "Unknown";
        public double? Fps { get; set; }
        public double? FrameMs { get; set; }
        public PlayerState Player { get; set; }
        public WorldState World { get; set; }
        public MissionState Mission { get; set; }
        public List<PluginState> Plugins { get; set; } = new List<PluginState>();
        public PluginsSummary PluginsSummary { get; set; } = new PluginsSummary();
        public List<PluginCommandInfo> Commands { get; set; } = new List<PluginCommandInfo>();
        public List<PanelInfo> Panels { get; set; } = new List<PanelInfo>();
        public List<ArtifactInfo> Artifacts { get; set; } = new List<ArtifactInfo>();
        public override bool HasSequence => true;

        public StateMessage()
        {
            Kind = ProtocolMessageKind.State;
        }

        public StateMessage(long seq)
        {
            Kind = ProtocolMessageKind.State;
            Seq = seq;
        }
    }

    public sealed class MetricMessage : ProtocolMessage
    {
        public string Scope { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public string ValueJson { get; set; } = "null";
        public string ValueText { get; set; } = "null";
        public string Unit { get; set; }
        public string TagsJson { get; set; }
        public string UpdatedUtc { get; set; } = string.Empty;
        public override bool HasSequence => true;

        public MetricMessage()
        {
            Kind = ProtocolMessageKind.Metric;
        }

        public MetricMessage(long seq)
        {
            Kind = ProtocolMessageKind.Metric;
            Seq = seq;
        }
    }

    public sealed class CommandResultMessage : ProtocolMessage
    {
        public string Id { get; set; } = string.Empty;
        public bool Ok { get; set; }
        public string[] Lines { get; set; } = Array.Empty<string>();
        public string Error { get; set; }
        public long DurationMs { get; set; }
        public override bool HasSequence => false;

        public CommandResultMessage()
        {
            Kind = ProtocolMessageKind.CommandResult;
        }
    }

    public sealed class PongMessage : ProtocolMessage
    {
        public string Id { get; set; } = string.Empty;
        public override bool HasSequence => false;

        public PongMessage()
        {
            Kind = ProtocolMessageKind.Pong;
        }
    }

    public sealed class UnknownMessage : ProtocolMessage
    {
        public string TypeName { get; set; } = string.Empty;
        public override bool HasSequence => false;

        public UnknownMessage()
        {
            Kind = ProtocolMessageKind.Unknown;
        }
    }

    /// <summary>
    /// Parses one NDJSON line from the game. Malformed lines return false with a short
    /// reason; unknown message types return an <see cref="UnknownMessage"/> so the caller can
    /// ignore them with a one-time warning, matching the game-side rule.
    /// </summary>
    public static class DevConsoleParser
    {
        public static bool TryParse(string line, out ProtocolMessage message, out string error)
        {
            message = null;
            error = null;

            if (line == null)
            {
                error = "empty line";
                return false;
            }
            if (line.Length > DevConsoleProtocol.MaxLineLength)
            {
                error = "line exceeds " + DevConsoleProtocol.MaxLineLength + " characters";
                return false;
            }

            string trimmed = line.Trim();
            if (trimmed.Length == 0)
            {
                error = "empty line";
                return false;
            }

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(trimmed);
            }
            catch (JsonException ex)
            {
                error = "invalid JSON: " + ex.Message;
                return false;
            }

            using (document)
            {
                JsonElement root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                {
                    error = "message is not a JSON object";
                    return false;
                }

                string type = GetString(root, "type");
                if (string.IsNullOrEmpty(type))
                {
                    error = "missing string 'type'";
                    return false;
                }

                try
                {
                    switch (type)
                    {
                        case "hello":
                            message = ParseHello(root);
                            return true;
                        case "log":
                            message = ParseLog(root);
                            return true;
                        case "event":
                            message = ParseEvent(root);
                            return true;
                        case "state":
                            message = ParseState(root);
                            return true;
                        case "metric":
                            message = ParseMetric(root);
                            return true;
                        case "commandResult":
                            message = ParseCommandResult(root);
                            return true;
                        case "pong":
                            message = new PongMessage { Id = GetString(root, "id") ?? string.Empty };
                            return true;
                        default:
                            message = new UnknownMessage { TypeName = type };
                            return true;
                    }
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                    return false;
                }
            }
        }

        private static HelloMessage ParseHello(JsonElement root)
        {
            var hello = new HelloMessage
            {
                Protocol = GetInt(root, "protocol") ?? 0,
                SessionId = GetString(root, "sessionId") ?? string.Empty,
                Pid = GetInt(root, "pid") ?? 0,
                SdkVersion = GetString(root, "sdkVersion") ?? string.Empty,
                GameVersion = GetString(root, "gameVersion") ?? string.Empty,
                StartedUtc = GetString(root, "startedUtc") ?? string.Empty,
                StateHz = GetInt(root, "stateHz") ?? 0,
                RingCapacity = GetInt(root, "ringCapacity") ?? 0,
                LogDirectory = GetString(root, "logDir") ?? string.Empty,
                Transport = GetString(root, "transport") ?? DevConsoleProtocol.TransportPipe,
                RemotePolicy = GetString(root, "remotePolicy") ?? string.Empty
            };

            JsonElement capabilities;
            if (root.TryGetProperty("capabilities", out capabilities) &&
                capabilities.ValueKind == JsonValueKind.Array)
            {
                var list = new List<string>();
                foreach (JsonElement item in capabilities.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                        list.Add(item.GetString() ?? string.Empty);
                }
                hello.Capabilities = list.ToArray();
            }
            return hello;
        }

        private static LogMessage ParseLog(JsonElement root)
        {
            var log = new LogMessage(GetLong(root, "seq") ?? 0)
            {
                Time = GetString(root, "time") ?? string.Empty,
                Level = NormalizeLevel(GetString(root, "level")),
                Source = GetString(root, "source") ?? string.Empty,
                Message = GetString(root, "message") ?? string.Empty,
                Repeat = GetInt(root, "repeat") ?? 1
            };
            if (log.Repeat < 1)
                log.Repeat = 1;
            return log;
        }

        private static string NormalizeLevel(string level)
        {
            if (string.IsNullOrEmpty(level))
                return "Info";
            switch (level.Trim().ToLowerInvariant())
            {
                case "trace": return "Trace";
                case "debug": return "Debug";
                case "info": return "Info";
                case "warn":
                case "warning": return "Warn";
                case "error": return "Error";
                case "off": return "Off";
                default: return level;
            }
        }

        private static EventMessage ParseEvent(JsonElement root)
        {
            var evt = new EventMessage(GetLong(root, "seq") ?? 0)
            {
                KindName = GetString(root, "kind") ?? string.Empty,
                Source = GetString(root, "source") ?? string.Empty
            };
            JsonElement payload;
            if (root.TryGetProperty("payload", out payload) && payload.ValueKind != JsonValueKind.Null)
                evt.PayloadJson = payload.GetRawText();
            return evt;
        }

        private static StateMessage ParseState(JsonElement root)
        {
            var state = new StateMessage(GetLong(root, "seq") ?? 0)
            {
                UptimeMs = GetLong(root, "uptimeMs") ?? 0,
                GameState = GetString(root, "gameState") ?? "Unknown",
                Fps = GetDouble(root, "fps"),
                FrameMs = GetDouble(root, "frameMs")
            };

            JsonElement player;
            if (root.TryGetProperty("player", out player) && player.ValueKind == JsonValueKind.Object)
            {
                state.Player = new PlayerState
                {
                    Health = GetDouble(player, "health") ?? 0,
                    Armour = GetDouble(player, "armour") ?? 0,
                    Money = GetInt(player, "money") ?? 0,
                    Wanted = GetInt(player, "wanted") ?? 0,
                    Weapon = GetString(player, "weapon") ?? string.Empty,
                    InCar = GetBool(player, "inCar"),
                    VehicleHandle = GetInt(player, "vehicle")
                };
            }

            JsonElement world;
            if (root.TryGetProperty("world", out world) && world.ValueKind == JsonValueKind.Object)
            {
                state.World = new WorldState
                {
                    Zone = GetString(world, "zone") ?? string.Empty,
                    Weather = GetString(world, "weather") ?? string.Empty,
                    GameTimeMs = GetInt(world, "gameTimeMs") ?? 0
                };
            }

            JsonElement mission;
            if (root.TryGetProperty("mission", out mission) && mission.ValueKind == JsonValueKind.Object)
            {
                state.Mission = new MissionState
                {
                    Active = GetBool(mission, "active"),
                    Name = GetString(mission, "name") ?? string.Empty
                };
            }

            JsonElement plugins;
            if (root.TryGetProperty("plugins", out plugins) && plugins.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in plugins.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                        continue;
                    state.Plugins.Add(new PluginState
                    {
                        Id = GetString(item, "id") ?? string.Empty,
                        Events = GetInt(item, "events") ?? 0,
                        Errors = GetInt(item, "errors") ?? 0
                    });
                }
            }

            JsonElement summary;
            if (root.TryGetProperty("pluginsSummary", out summary) && summary.ValueKind == JsonValueKind.Object)
            {
                state.PluginsSummary = new PluginsSummary
                {
                    Count = GetInt(summary, "count") ?? 0,
                    Events = GetInt(summary, "events") ?? 0,
                    Errors = GetInt(summary, "errors") ?? 0
                };
            }

            JsonElement commands;
            if (root.TryGetProperty("commands", out commands) && commands.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in commands.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                        continue;
                    state.Commands.Add(new PluginCommandInfo
                    {
                        Name = GetString(item, "name") ?? string.Empty,
                        Summary = GetString(item, "summary") ?? string.Empty,
                        Mutation = GetBool(item, "mutation")
                    });
                }
            }

            JsonElement panels;
            if (root.TryGetProperty("panels", out panels) && panels.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in panels.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                        continue;
                    var lines = new List<string>();
                    JsonElement lineArray;
                    if (item.TryGetProperty("lines", out lineArray) && lineArray.ValueKind == JsonValueKind.Array)
                    {
                        foreach (JsonElement line in lineArray.EnumerateArray())
                        {
                            if (line.ValueKind == JsonValueKind.String)
                                lines.Add(line.GetString() ?? string.Empty);
                        }
                    }
                    state.Panels.Add(new PanelInfo
                    {
                        Id = GetString(item, "id") ?? string.Empty,
                        Title = GetString(item, "title") ?? string.Empty,
                        Lines = lines.ToArray()
                    });
                }
            }

            JsonElement artifacts;
            if (root.TryGetProperty("artifacts", out artifacts) && artifacts.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in artifacts.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                        continue;
                    state.Artifacts.Add(new ArtifactInfo
                    {
                        Id = GetString(item, "id") ?? string.Empty,
                        Kind = GetString(item, "kind") ?? "file",
                        Label = GetString(item, "label") ?? string.Empty,
                        Path = GetString(item, "path") ?? string.Empty
                    });
                }
            }

            return state;
        }

        private static MetricMessage ParseMetric(JsonElement root)
        {
            var metric = new MetricMessage(GetLong(root, "seq") ?? 0)
            {
                Scope = GetString(root, "scope") ?? string.Empty,
                Key = GetString(root, "key") ?? string.Empty,
                Unit = GetString(root, "unit"),
                UpdatedUtc = GetString(root, "updatedUtc") ?? string.Empty
            };

            JsonElement value;
            if (root.TryGetProperty("value", out value))
            {
                metric.ValueJson = value.GetRawText();
                switch (value.ValueKind)
                {
                    case JsonValueKind.String: metric.ValueText = value.GetString() ?? string.Empty; break;
                    case JsonValueKind.Number: metric.ValueText = value.GetRawText(); break;
                    case JsonValueKind.True: metric.ValueText = "true"; break;
                    case JsonValueKind.False: metric.ValueText = "false"; break;
                    default: metric.ValueText = "null"; break;
                }
            }

            JsonElement tags;
            if (root.TryGetProperty("tags", out tags) && tags.ValueKind != JsonValueKind.Null)
                metric.TagsJson = tags.GetRawText();

            return metric;
        }

        private static CommandResultMessage ParseCommandResult(JsonElement root)
        {
            var result = new CommandResultMessage
            {
                Id = GetString(root, "id") ?? string.Empty,
                Ok = GetBool(root, "ok"),
                Error = GetString(root, "error"),
                DurationMs = GetLong(root, "durationMs") ?? 0
            };

            JsonElement lines;
            if (root.TryGetProperty("lines", out lines) && lines.ValueKind == JsonValueKind.Array)
            {
                var list = new List<string>();
                foreach (JsonElement item in lines.EnumerateArray())
                    list.Add(item.ValueKind == JsonValueKind.String ? item.GetString() ?? string.Empty : string.Empty);
                result.Lines = list.ToArray();
            }
            return result;
        }

        private static string GetString(JsonElement element, string name)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value))
                return null;
            if (value.ValueKind == JsonValueKind.String)
                return value.GetString();
            if (value.ValueKind == JsonValueKind.Null)
                return null;
            return null;
        }

        private static int? GetInt(JsonElement element, string name)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value) || value.ValueKind != JsonValueKind.Number)
                return null;
            if (value.TryGetInt32(out int number))
                return number;
            if (value.TryGetDouble(out double d) && d >= int.MinValue && d <= int.MaxValue)
                return (int)d;
            return null;
        }

        private static long? GetLong(JsonElement element, string name)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value) || value.ValueKind != JsonValueKind.Number)
                return null;
            if (value.TryGetInt64(out long number))
                return number;
            if (value.TryGetDouble(out double d))
                return (long)d;
            return null;
        }

        private static double? GetDouble(JsonElement element, string name)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value) || value.ValueKind != JsonValueKind.Number)
                return null;
            if (value.TryGetDouble(out double number))
                return number;
            return null;
        }

        private static bool GetBool(JsonElement element, string name)
        {
            JsonElement value;
            if (!element.TryGetProperty(name, out value))
                return false;
            if (value.ValueKind == JsonValueKind.True)
                return true;
            if (value.ValueKind == JsonValueKind.False)
                return false;
            return false;
        }
    }
}
