using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;

namespace GTABridge
{
    internal enum DevConsoleRingKind
    {
        Log,
        Event
    }

    internal sealed class DevConsoleRingItem
    {
        public long ItemId;
        public DevConsoleRingKind Kind;
        public LogLevel Level;
        public string Time;
        public string Source;
        public string Message;
        public int Repeat = 1;
        public string EventKind;
        public string PayloadJson;
    }

    internal sealed class DevConsoleMetricSnapshot
    {
        public string Scope;
        public string Key;
        public string ValueJson;
        public string Unit;
        public string TagsJson;
        public string UpdatedUtc;
    }

    internal sealed class DevConsoleCommandRequest
    {
        public string Id;
        public string Name;
        public string[] Args;
        public bool Confirmed;
        public long EnqueuedTicks;
        public bool IsRemote;
        public DevConsoleRemotePolicy RemotePolicy;
    }

    internal sealed class DevConsoleCommandResponse
    {
        public string Id;
        public bool Ok;
        public string[] Lines;
        public string Error;
        public long DurationMs;
    }

    /// <summary>
    /// Bounded, lock-guarded queues between the game thread and the pipe writer thread.
    /// Every enqueue path only takes a short lock and returns: it never waits for a reader,
    /// a pipe or the UI. The durable record is always the plain log file.
    /// </summary>
    internal sealed class DevConsoleQueue
    {
        private readonly object _sync = new object();
        private readonly List<DevConsoleRingItem> _ring = new List<DevConsoleRingItem>();
        private readonly int _capacity;
        private readonly int _replayCapacity;
        private readonly int _metricCapacity;

        private long _nextItemId;
        private long _ackItemId;

        private long _droppedTraceDebug;
        private long _droppedInfo;
        private long _droppedWarn;
        private long _droppedError;

        private DevConsoleStateSnapshot _state;
        private long _stateVersion;

        private readonly Dictionary<string, DevConsoleMetricSnapshot> _metrics;
        private readonly HashSet<string> _dirtyMetricKeys = new HashSet<string>(StringComparer.Ordinal);

        private readonly Queue<DevConsoleCommandRequest> _commands = new Queue<DevConsoleCommandRequest>();
        private readonly Queue<DevConsoleCommandResponse> _results = new Queue<DevConsoleCommandResponse>();
        private readonly int _commandCapacity;
        private readonly int _resultCapacity;

        public DevConsoleQueue(int capacity, int replayCapacity, int metricCapacity,
            int commandCapacity, int resultCapacity)
        {
            _capacity = Math.Max(16, capacity);
            _replayCapacity = Math.Max(1, Math.Min(replayCapacity, _capacity));
            _metricCapacity = Math.Max(1, metricCapacity);
            _commandCapacity = Math.Max(1, commandCapacity);
            _resultCapacity = Math.Max(1, resultCapacity);
            _metrics = new Dictionary<string, DevConsoleMetricSnapshot>(StringComparer.Ordinal);
        }

        public int Capacity { get { return _capacity; } }

        public int ReplayCapacity { get { return _replayCapacity; } }

        public int Count
        {
            get { lock (_sync) return _ring.Count; }
        }

        public long DroppedTotal
        {
            get
            {
                lock (_sync)
                    return _droppedTraceDebug + _droppedInfo + _droppedWarn + _droppedError;
            }
        }

        #region Incoming ring (log/event)

        /// <summary>
        /// Enqueues a log line. Never blocks. Repeated identical consecutive lines are
        /// coalesced while still pending; when full, Trace/Debug entries are dropped first.
        /// </summary>
        public bool TryEnqueueLog(LogLevel level, string time, string source, string message)
        {
            if (level == LogLevel.Off)
                return false;

            source = DevConsoleProtocol.Truncate(source ?? string.Empty,
                DevConsoleProtocol.MaxSourceLength);
            message = DevConsoleProtocol.Truncate(message ?? string.Empty,
                DevConsoleProtocol.MaxLogMessageLength);

            lock (_sync)
            {
                DevConsoleRingItem last = _ring.Count > 0 ? _ring[_ring.Count - 1] : null;
                if (last != null && last.Kind == DevConsoleRingKind.Log &&
                    last.Level == level && last.Source == source && last.Message == message &&
                    last.ItemId > _ackItemId)
                {
                    last.Repeat++;
                    return true;
                }

                if (_ring.Count >= _capacity && !MakeRoomLocked())
                {
                    CountDropLocked(level);
                    return false;
                }

                long before = DroppedCountLocked();
                if (before > 0)
                    AddDropSummaryLocked();

                // The summary may itself fill the ring; make room once more without losing
                // the incoming line if possible.
                if (_ring.Count >= _capacity && !MakeRoomLocked())
                {
                    CountDropLocked(level);
                    return false;
                }

                var item = new DevConsoleRingItem
                {
                    ItemId = ++_nextItemId,
                    Kind = DevConsoleRingKind.Log,
                    Level = level,
                    Time = time ?? string.Empty,
                    Source = source,
                    Message = message,
                    Repeat = 1
                };
                _ring.Add(item);
                return true;
            }
        }

        /// <summary>Enqueues a structured domain event. Never blocks.</summary>
        public bool TryEnqueueEvent(string kind, string source, string payloadJson)
        {
            kind = DevConsoleProtocol.Truncate(kind ?? string.Empty, 64);
            source = DevConsoleProtocol.Truncate(source ?? string.Empty, DevConsoleProtocol.MaxSourceLength);

            lock (_sync)
            {
                if (_ring.Count >= _capacity && !MakeRoomLocked())
                {
                    _droppedInfo++;
                    return false;
                }

                if (DroppedCountLocked() > 0)
                    AddDropSummaryLocked();

                if (_ring.Count >= _capacity && !MakeRoomLocked())
                {
                    _droppedInfo++;
                    return false;
                }

                _ring.Add(new DevConsoleRingItem
                {
                    ItemId = ++_nextItemId,
                    Kind = DevConsoleRingKind.Event,
                    Time = DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture),
                    Source = source,
                    EventKind = kind,
                    PayloadJson = payloadJson
                });
                return true;
            }
        }

        private bool MakeRoomLocked()
        {
            // Drop the oldest Trace/Debug log first; Info/Warn/Error and events are kept.
            for (int i = 0; i < _ring.Count; i++)
            {
                DevConsoleRingItem item = _ring[i];
                if (item.Kind == DevConsoleRingKind.Log &&
                    (item.Level == LogLevel.Trace || item.Level == LogLevel.Debug))
                {
                    _ring.RemoveAt(i);
                    _droppedTraceDebug += Math.Max(1, item.Repeat);
                    return true;
                }
            }
            return false;
        }

        private void CountDropLocked(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Trace:
                case LogLevel.Debug:
                    _droppedTraceDebug++;
                    break;
                case LogLevel.Warn:
                    _droppedWarn++;
                    break;
                case LogLevel.Error:
                    _droppedError++;
                    break;
                default:
                    _droppedInfo++;
                    break;
            }
        }

        private long DroppedCountLocked()
        {
            return _droppedTraceDebug + _droppedInfo + _droppedWarn + _droppedError;
        }

        private void AddDropSummaryLocked()
        {
            long traceDebug = _droppedTraceDebug;
            long info = _droppedInfo;
            long warn = _droppedWarn;
            long error = _droppedError;
            _droppedTraceDebug = _droppedInfo = _droppedWarn = _droppedError = 0;

            string payload = string.Concat(
                "{\"traceDebug\":", traceDebug.ToString(CultureInfo.InvariantCulture),
                ",\"info\":", info.ToString(CultureInfo.InvariantCulture),
                ",\"warn\":", warn.ToString(CultureInfo.InvariantCulture),
                ",\"error\":", error.ToString(CultureInfo.InvariantCulture), "}");

            if (_ring.Count >= _capacity)
                MakeRoomLocked();

            _ring.Add(new DevConsoleRingItem
            {
                ItemId = ++_nextItemId,
                Kind = DevConsoleRingKind.Event,
                Time = DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture),
                Source = "DevConsole",
                EventKind = "logsDropped",
                PayloadJson = payload
            });
        }

        /// <summary>Returns the replay slice for a new connection and the cursor to continue from.</summary>
        public DevConsoleRingItem[] SnapshotForConnect(out long cursorItemId)
        {
            lock (_sync)
            {
                int start = Math.Max(0, _ring.Count - _replayCapacity);
                int count = _ring.Count - start;
                var copy = new DevConsoleRingItem[count];
                _ring.CopyTo(start, copy, 0, count);
                cursorItemId = _ring.Count > 0 ? _ring[_ring.Count - 1].ItemId : _nextItemId;
                return copy;
            }
        }

        /// <summary>Returns ring items newer than <paramref name="itemId"/> (all that remain).</summary>
        public DevConsoleRingItem[] SnapshotAfter(long itemId)
        {
            lock (_sync)
            {
                int start = _ring.Count;
                for (int i = 0; i < _ring.Count; i++)
                {
                    if (_ring[i].ItemId > itemId)
                    {
                        start = i;
                        break;
                    }
                }

                if (start >= _ring.Count)
                    return EmptyItems;

                int count = _ring.Count - start;
                var copy = new DevConsoleRingItem[count];
                _ring.CopyTo(start, copy, 0, count);
                return copy;
            }
        }

        private static readonly DevConsoleRingItem[] EmptyItems = new DevConsoleRingItem[0];

        /// <summary>Marks an item as written, allowing new duplicates to coalesce separately.</summary>
        public void Acknowledge(long itemId)
        {
            lock (_sync)
            {
                if (itemId > _ackItemId)
                    _ackItemId = itemId;
            }
        }

        #endregion

        #region State and metrics

        /// <summary>Stores the latest state snapshot; coalesces unsent snapshots.</summary>
        public void UpdateState(DevConsoleStateSnapshot snapshot)
        {
            if (snapshot == null)
                return;
            lock (_sync)
            {
                _state = snapshot;
                _stateVersion++;
            }
        }

        /// <summary>Returns the newest state when it is newer than <paramref name="seenVersion"/>.</summary>
        public bool TryTakeState(long seenVersion, out long version, out DevConsoleStateSnapshot snapshot)
        {
            lock (_sync)
            {
                if (_state == null || _stateVersion <= seenVersion)
                {
                    version = seenVersion;
                    snapshot = null;
                    return false;
                }
                version = _stateVersion;
                snapshot = _state;
                return true;
            }
        }

        public long StateVersion
        {
            get { lock (_sync) return _stateVersion; }
        }

        /// <summary>Publishes a metric; latest value per key wins, bounded number of keys.</summary>
        public bool PublishMetric(string key, double value, string unit)
        {
            string valueJson;
            if (double.IsNaN(value) || double.IsInfinity(value))
                valueJson = "null";
            else
                valueJson = value.ToString("R", CultureInfo.InvariantCulture);
            return PublishMetricJson(key, valueJson, unit);
        }

        public bool PublishMetric(string key, string value, string unit)
        {
            var sb = new StringBuilder();
            if (value == null)
                sb.Append("null");
            else
                DevConsoleProtocol.AppendString(sb, value);
            return PublishMetricJson(key, sb.ToString(), unit);
        }

        public bool PublishMetric(string key, bool value, string unit)
        {
            return PublishMetricJson(key, value ? "true" : "false", unit);
        }

        private bool PublishMetricJson(string key, string valueJson, string unit)
        {
            if (string.IsNullOrEmpty(key))
                return false;

            string scope = string.Empty;
            string shortKey = key;
            int slash = key.IndexOf('/');
            if (slash > 0 && slash < key.Length - 1)
            {
                scope = key.Substring(0, slash);
                shortKey = key.Substring(slash + 1);
            }

            lock (_sync)
            {
                if (!_metrics.ContainsKey(key) && _metrics.Count >= _metricCapacity)
                    return false;

                _metrics[key] = new DevConsoleMetricSnapshot
                {
                    Scope = scope,
                    Key = shortKey,
                    ValueJson = valueJson,
                    Unit = unit,
                    TagsJson = null,
                    UpdatedUtc = DevConsoleProtocol.FormatUtc(DateTime.UtcNow)
                };
                _dirtyMetricKeys.Add(key);
                return true;
            }
        }

        /// <summary>Returns a copy of every current metric (latest value per key).</summary>
        public DevConsoleMetricSnapshot[] SnapshotMetrics()
        {
            lock (_sync)
            {
                if (_metrics.Count == 0)
                    return EmptyMetrics;
                var copy = new DevConsoleMetricSnapshot[_metrics.Count];
                _metrics.Values.CopyTo(copy, 0);
                Array.Sort(copy, delegate(DevConsoleMetricSnapshot a, DevConsoleMetricSnapshot b)
                {
                    return string.CompareOrdinal((a.Scope ?? string.Empty) + "/" + a.Key,
                        (b.Scope ?? string.Empty) + "/" + b.Key);
                });
                return copy;
            }
        }

        /// <summary>Returns and clears the metrics changed since the last call.</summary>
        public DevConsoleMetricSnapshot[] DrainDirtyMetrics()
        {
            lock (_sync)
            {
                if (_dirtyMetricKeys.Count == 0)
                    return EmptyMetrics;

                var list = new List<DevConsoleMetricSnapshot>(_dirtyMetricKeys.Count);
                foreach (string key in _dirtyMetricKeys)
                {
                    DevConsoleMetricSnapshot metric;
                    if (_metrics.TryGetValue(key, out metric) && metric != null)
                        list.Add(metric);
                }
                _dirtyMetricKeys.Clear();
                return list.ToArray();
            }
        }

        private static readonly DevConsoleMetricSnapshot[] EmptyMetrics = new DevConsoleMetricSnapshot[0];

        #endregion

        #region Commands and results

        public bool TryEnqueueCommand(DevConsoleCommandRequest request)
        {
            if (request == null)
                return false;

            lock (_sync)
            {
                if (_commands.Count >= _commandCapacity)
                    return false;
                _commands.Enqueue(request);
                return true;
            }
        }

        public bool TryDequeueCommand(out DevConsoleCommandRequest request)
        {
            lock (_sync)
            {
                if (_commands.Count == 0)
                {
                    request = null;
                    return false;
                }
                request = _commands.Dequeue();
                return true;
            }
        }

        public int PendingCommandCount
        {
            get { lock (_sync) return _commands.Count; }
        }

        public void ClearCommands()
        {
            lock (_sync)
                _commands.Clear();
        }

        public void EnqueueResult(DevConsoleCommandResponse response)
        {
            if (response == null)
                return;
            lock (_sync)
            {
                while (_results.Count >= _resultCapacity)
                    _results.Dequeue();
                _results.Enqueue(response);
            }
        }

        public DevConsoleCommandResponse[] DrainResults()
        {
            lock (_sync)
            {
                if (_results.Count == 0)
                    return EmptyResponses;
                var copy = _results.ToArray();
                _results.Clear();
                return copy;
            }
        }

        private static readonly DevConsoleCommandResponse[] EmptyResponses = new DevConsoleCommandResponse[0];

        #endregion
    }

    /// <summary>Command registered by a plugin or the SDK.</summary>
    internal sealed class DevConsoleCommandDefinition
    {
        public string Scope;
        public string Name;
        public string FullName;
        public string Summary;
        public Func<string[], string> Handler;
        public bool Mutation;
    }

    /// <summary>
    /// Thread-safe command registry shared by plugins (registration usually happens on the
    /// initialisation thread) and the game thread (execution). Handlers always run on the
    /// game thread when invoked through the host.
    /// </summary>
    internal static class DevConsoleCommandRegistry
    {
        private static readonly object Sync = new object();
        private static readonly Dictionary<string, DevConsoleCommandDefinition> Commands =
            new Dictionary<string, DevConsoleCommandDefinition>(StringComparer.OrdinalIgnoreCase);

        public static bool Register(DevConsoleCommandDefinition definition, out string error)
        {
            error = null;
            if (definition == null)
            {
                error = "command definition is null";
                return false;
            }

            string name = definition.Name == null ? null : definition.Name.Trim();
            if (string.IsNullOrEmpty(name))
            {
                error = "command name is required";
                return false;
            }
            if (name.Length > 64 || name.IndexOf(' ') >= 0)
            {
                error = "command name must be one word of at most 64 characters";
                return false;
            }
            if (definition.Handler == null)
            {
                error = "command handler is required";
                return false;
            }

            string scope = definition.Scope == null ? string.Empty : definition.Scope.Trim();
            definition.Scope = scope;
            definition.Name = name;
            definition.FullName = scope.Length == 0 ? name : scope + "." + name;
            definition.Summary = definition.Summary ?? string.Empty;

            lock (Sync)
            {
                if (Commands.ContainsKey(definition.FullName))
                {
                    error = "command '" + definition.FullName + "' is already registered";
                    return false;
                }
                Commands.Add(definition.FullName, definition);
            }
            return true;
        }

        public static bool TryResolve(string name, out DevConsoleCommandDefinition definition)
        {
            definition = null;
            if (string.IsNullOrEmpty(name))
                return false;

            lock (Sync)
            {
                if (Commands.TryGetValue(name, out definition))
                    return true;

                // Allow calling a plugin command by its short name when it is unambiguous.
                DevConsoleCommandDefinition match = null;
                foreach (DevConsoleCommandDefinition candidate in Commands.Values)
                {
                    if (!string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (match != null)
                    {
                        definition = null;
                        return false;
                    }
                    match = candidate;
                }
                definition = match;
                return match != null;
            }
        }

        public static DevConsoleCommandDefinition[] List()
        {
            lock (Sync)
            {
                var array = new DevConsoleCommandDefinition[Commands.Count];
                Commands.Values.CopyTo(array, 0);
                Array.Sort(array, delegate(DevConsoleCommandDefinition a, DevConsoleCommandDefinition b)
                {
                    return string.Compare(a.FullName, b.FullName, StringComparison.OrdinalIgnoreCase);
                });
                return array;
            }
        }

        /// <summary>Registers the SDK-provided commands; existing names are left untouched.</summary>
        public static void EnsureBuiltins()
        {
            lock (Sync)
            {
                RegisterBuiltin("ping", "Check that the game thread is responding", false,
                    delegate(string[] args) { return "pong"; });
                DevConsoleBuiltins.RegisterAll();
            }
        }

        private static void RegisterBuiltin(string name, string summary, bool mutation,
            Func<string[], string> handler)
        {
            string error;
            Register(new DevConsoleCommandDefinition
            {
                Scope = string.Empty,
                Name = name,
                Summary = summary,
                Handler = handler,
                Mutation = mutation
            }, out error);
        }

        public static void Clear()
        {
            lock (Sync)
                Commands.Clear();
        }

        /// <summary>
        /// Executes one command and converts every failure mode into a response. Must be
        /// called on the game thread.
        /// </summary>
        public static DevConsoleCommandResponse Execute(string id, string name, string[] args,
            bool confirmed, int timeoutMs)
        {
            var stopwatch = Stopwatch.StartNew();
            var response = new DevConsoleCommandResponse
            {
                Id = id ?? string.Empty,
                Ok = false,
                Lines = new string[0],
                Error = null,
                DurationMs = 0
            };

            try
            {
                DevConsoleCommandDefinition definition;
                if (!TryResolve(name, out definition))
                {
                    response.Error = "unknown command: " + (name ?? string.Empty);
                    return response;
                }

                if (definition.Mutation && !confirmed)
                {
                    response.Error = "command '" + definition.FullName +
                        "' changes game state and requires confirmed=true";
                    return response;
                }

                if (definition.Mutation)
                {
                    bool playing = false;
                    try { playing = Game.IsPlaying; }
                    catch { playing = false; }
                    if (!playing)
                    {
                        response.Error = "command '" + definition.FullName +
                            "' needs a game in progress";
                        return response;
                    }
                }

                string text;
                try
                {
                    text = definition.Handler(args ?? new string[0]);
                }
                catch (Exception ex)
                {
                    response.Error = FriendlyError(ex);
                    return response;
                }

                response.Ok = true;
                response.Lines = SplitLines(text);
                return response;
            }
            catch (Exception ex)
            {
                response.Error = FriendlyError(ex);
                return response;
            }
            finally
            {
                stopwatch.Stop();
                response.DurationMs = stopwatch.ElapsedMilliseconds;
            }
        }

        private static string FriendlyError(Exception ex)
        {
            if (ex == null)
                return "unknown error";
            if (ex is GTABridge.Gameplay.GameplayException)
                return ex.Message;
            if (ex is ArgumentException || ex is InvalidOperationException ||
                ex is NotSupportedException)
                return ex.Message;
            return ex.GetType().Name + ": " + ex.Message;
        }

        private static string[] SplitLines(string text)
        {
            if (string.IsNullOrEmpty(text))
                return new string[0];
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            return lines;
        }
    }
}
