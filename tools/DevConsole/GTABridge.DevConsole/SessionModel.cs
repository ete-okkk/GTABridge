using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using GTABridge.DevConsole.Core.Client;
using GTABridge.DevConsole.Core.Commands;
using GTABridge.DevConsole.Core.Protocol;
using GTABridge.DevConsole.Core.Session;

namespace GTABridge.DevConsole
{
    public sealed class CompletedCommand
    {
        public CommandResultMessage Result { get; set; }
        public string Tag { get; set; }
        public string Name { get; set; }
    }

    /// <summary>
    /// Thread-safe view model shared by the pipe client thread and the Terminal.Gui loop:
    /// history, last state, latest metrics, pending commands and the completion queue.
    /// It also drives session recording (raw NDJSON archive) and offline replay.
    /// </summary>
    public sealed class SessionModel : IDisposable
    {
        private readonly object _sync = new object();
        private readonly DevConsoleClient _client;
        private readonly EventHistory _history = new EventHistory(EventHistory.DefaultCapacity);
        private readonly Dictionary<string, MetricMessage> _metrics =
            new Dictionary<string, MetricMessage>(StringComparer.Ordinal);
        private readonly MetricSampler _metricSampler = new MetricSampler();
        private readonly CommandTracker _tracker = new CommandTracker();
        private readonly Queue<CompletedCommand> _completed = new Queue<CompletedCommand>();
        private readonly List<string> _warnings = new List<string>();
        private readonly SessionRecorder _recorder;
        private readonly string _replayPath;
        private Thread _replayThread;
        private volatile bool _replayStop;
        private volatile bool _disposed;
        private SessionReplayResult _replayResult;
        private HelloMessage _hello;
        private StateMessage _state;
        private HistoryEntry _selectedEntry;
        private long _version;
        private ConnectionState _connectionState = ConnectionState.Disconnected;
        private string _connectionError;
        private string _recordError;
        private long _lastStateSeq;

        public SessionModel(string pipeName, int connectTimeoutMs = 1500, string recordPath = null)
            : this(new DevConsoleClient(pipeName, connectTimeoutMs), recordPath)
        {
        }

        private SessionModel(DevConsoleClient client, string recordPath)
        {
            _client = client;
            _client.MessageReceived += OnMessage;
            _client.StateChanged += OnStateChanged;
            _client.ProtocolWarning += OnWarning;
            _client.CommandResultReceived += OnCommandResult;

            if (!string.IsNullOrWhiteSpace(recordPath))
            {
                _recorder = new SessionRecorder(recordPath);
                _client.WireLine += OnWireLine;
            }
        }

        /// <summary>Opens a live model connected over the remote TLS transport.</summary>
        public static SessionModel OpenRemote(TlsConnectionOptions options, string recordPath = null)
        {
            if (options == null)
                throw new ArgumentNullException(nameof(options));
            var client = new DevConsoleClient(new TlsTcpTransport(options), 5000, 5000);
            return new SessionModel(client, recordPath);
        }

        private SessionModel(string replayPath, bool replay)
        {
            if (!replay)
                throw new ArgumentException("internal replay constructor", nameof(replay));
            _replayPath = Path.GetFullPath(replayPath);
            _replayStop = false;
            _connectionState = ConnectionState.Connected;
        }

        /// <summary>Opens an offline viewer model backed by a recorded NDJSON session archive.</summary>
        public static SessionModel OpenReplay(string replayPath)
        {
            if (string.IsNullOrWhiteSpace(replayPath))
                throw new ArgumentException("replay path is required", nameof(replayPath));
            return new SessionModel(replayPath, true);
        }

        public string PipeName => _client != null ? _client.PipeName : _replayPath;
        public string LogDirectory
        {
            get
            {
                lock (_sync)
                    return _hello != null ? _hello.LogDirectory : null;
            }
        }
        /// <summary>True when the connected host advertises the opt-in 'eval' capability.</summary>
        public bool EvalEnabled
        {
            get
            {
                lock (_sync)
                {
                    if (_hello == null || _hello.Capabilities == null)
                        return false;
                    for (int i = 0; i < _hello.Capabilities.Length; i++)
                    {
                        if (string.Equals(_hello.Capabilities[i], "eval", StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                    return false;
                }
            }
        }

        /// <summary>True when the session uses the remote TLS transport (hello.transport == "tls").</summary>
        public bool IsRemote
        {
            get
            {
                lock (_sync)
                    return _hello != null && _hello.IsRemote;
            }
        }

        /// <summary>Normalized remote policy ("observe", "control" or "full"); empty for local pipes.</summary>
        public string RemotePolicy
        {
            get
            {
                lock (_sync)
                {
                    if (_hello == null || !_hello.IsRemote)
                        return string.Empty;
                    return DevConsoleRemotePolicies.Normalize(_hello.RemotePolicy);
                }
            }
        }

        public bool IsMutationCommand(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;
            if (CommandCatalog.IsMutation(name))
                return true;
            lock (_sync)
            {
                if (_state == null || _state.Commands == null)
                    return false;
                foreach (PluginCommandInfo command in _state.Commands)
                {
                    if (command != null && command.Mutation &&
                        string.Equals(command.Name, name, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Local refusal message for commands the remote policy (or eval opt-in) does not allow;
        /// null when the viewer may send the command (the host still enforces its policy).
        /// </summary>
        public string GetCommandPolicyRefusal(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;
            bool remote;
            string policy;
            lock (_sync)
            {
                remote = _hello != null && _hello.IsRemote;
                policy = remote ? _hello.RemotePolicy : string.Empty;
            }
            if (!remote)
                return null;
            return DevConsoleRemotePolicies.GetRefusal(true, policy, name, IsMutationCommand(name));
        }
        public EventHistory History => _history;
        public int GapCount => _client != null ? _client.GapCount : 0;
        public int ReconnectCount => _client != null ? _client.ReconnectCount : 0;
        public int ParseErrorCount => _client != null ? _client.ParseErrorCount : 0;
        public long Version => Interlocked.Read(ref _version);

        public bool IsReplay => _replayPath != null;
        public string ReplayPath => _replayPath;
        public string RecordPath => _recorder != null ? _recorder.FullPath : null;
        public long RecordedCount => _recorder != null ? _recorder.Count : 0;
        public SessionReplayResult ReplayResult { get { lock (_sync) return _replayResult; } }
        public string RecordError { get { lock (_sync) return _recordError; } }

        public void Start()
        {
            if (_client != null)
            {
                _client.Start();
                return;
            }

            if (_replayThread != null)
                return;
            _replayThread = new Thread(ReplayLoop)
            {
                IsBackground = true,
                Name = "GTABridge.DevConsole.Replay"
            };
            _replayThread.Start();
        }

        private void ReplayLoop()
        {
            try
            {
                SessionReplayResult result = SessionArchive.ReplayFile(
                    _replayPath,
                    OnMessage,
                    warning => OnWarning("replay: " + warning),
                    () => _replayStop || _disposed);
                lock (_sync)
                    _replayResult = result;
                BumpVersion();
            }
            catch (Exception ex)
            {
                lock (_sync)
                {
                    _connectionState = ConnectionState.Disconnected;
                    _connectionError = ex.Message;
                }
                OnWarning("replay failed: " + ex.Message);
            }
        }

        public ConnectionState ConnectionState
        {
            get { lock (_sync) return _connectionState; }
        }

        public string ConnectionError
        {
            get { lock (_sync) return _connectionError; }
        }

        public bool IsConnected => _client != null ? _client.IsConnected : !_disposed;

        public HelloMessage Hello
        {
            get { lock (_sync) return _hello; }
        }

        public StateMessage State
        {
            get { lock (_sync) return _state; }
        }

        public HistoryEntry SelectedEntry
        {
            get { lock (_sync) return _selectedEntry; }
        }

        public void SetSelectedEntry(HistoryEntry entry)
        {
            lock (_sync)
                _selectedEntry = entry;
        }

        public string[] GetWarnings()
        {
            lock (_sync)
                return _warnings.ToArray();
        }

        public string[] GetCommandNames()
        {
            lock (_sync)
            {
                if (_state == null || _state.Commands == null)
                    return Array.Empty<string>();
                return _state.Commands
                    .Where(c => c != null && !string.IsNullOrEmpty(c.Name))
                    .Select(c => c.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
        }

        public PluginCommandInfo[] GetCommands()
        {
            lock (_sync)
            {
                if (_state == null || _state.Commands == null)
                    return Array.Empty<PluginCommandInfo>();
                return _state.Commands.ToArray();
            }
        }

        public string[] GetPluginIds()
        {
            lock (_sync)
            {
                if (_state == null)
                    return Array.Empty<string>();
                return _state.Plugins.Select(p => p.Id).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            }
        }

        public MetricMessage[] GetMetrics()
        {
            lock (_sync)
            {
                var list = _metrics.Values.ToList();
                list.Sort((a, b) =>
                {
                    int cmp = string.Compare(a.Scope, b.Scope, StringComparison.OrdinalIgnoreCase);
                    return cmp != 0 ? cmp : string.Compare(a.Key, b.Key, StringComparison.OrdinalIgnoreCase);
                });
                return list.ToArray();
            }
        }

        public string GetMetricSparkline(string scope, string key, bool unicode = true)
        {
            return _metricSampler.FormatSparkline(scope, key, unicode);
        }

        public string[] GetMetricSamples(string scope, string key)
        {
            double[] values = _metricSampler.GetSamples(scope, key);
            var formatted = new string[values.Length];
            for (int i = 0; i < values.Length; i++)
                formatted[i] = values[i].ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            return formatted;
        }

        public void Poll()
        {
            CommandTracker.Pending[] expired = _tracker.TakeTimedOut(DateTimeOffset.UtcNow);
            foreach (CommandTracker.Pending pending in expired)
            {
                lock (_sync)
                {
                    _completed.Enqueue(new CompletedCommand
                    {
                        Tag = pending.Tag,
                        Name = pending.Name,
                        Result = new CommandResultMessage
                        {
                            Id = pending.Id,
                            Ok = false,
                            Lines = Array.Empty<string>(),
                            Error = "command timed out after " + (int)pending.Timeout.TotalMilliseconds + " ms",
                            DurationMs = (long)(DateTimeOffset.UtcNow - pending.SentAt).TotalMilliseconds
                        }
                    });
                }
                BumpVersion();
            }
        }

        public CompletedCommand[] DrainCompleted()
        {
            lock (_sync)
            {
                if (_completed.Count == 0)
                    return Array.Empty<CompletedCommand>();
                CompletedCommand[] copy = _completed.ToArray();
                _completed.Clear();
                return copy;
            }
        }

        public bool TrySendCommand(string name, IReadOnlyList<string> args, bool confirmed,
            string tag, TimeSpan timeout, out string id, out string error)
        {
            id = null;
            if (IsReplay)
            {
                error = "replay is read-only: commands are disabled";
                return false;
            }
            if (_client == null)
            {
                error = "not connected to the game";
                return false;
            }
            if (!_client.TrySendCommand(name, args, confirmed, out id, out error))
                return false;
            _tracker.Begin(id, name, timeout, tag);
            return true;
        }

        private void OnWireLine(string line)
        {
            SessionRecorder recorder = _recorder;
            if (recorder == null)
                return;
            string error;
            if (recorder.TryWrite(line, out error))
                return;

            bool first = false;
            lock (_sync)
            {
                if (!string.Equals(_recordError, error, StringComparison.Ordinal))
                {
                    _recordError = error;
                    _warnings.Add("recording failed: " + error);
                    while (_warnings.Count > 50)
                        _warnings.RemoveAt(0);
                    first = true;
                }
            }
            if (first)
                BumpVersion();
        }

        private void OnMessage(ProtocolMessage message)
        {
            bool changed = true;
            lock (_sync)
            {
                if (message is HelloMessage hello)
                {
                    _hello = hello;
                }
                else if (message is LogMessage log)
                {
                    _history.AddLog(log);
                }
                else if (message is EventMessage evt)
                {
                    _history.AddEvent(evt);
                }
                else if (message is StateMessage state)
                {
                    if (state.Seq >= _lastStateSeq)
                    {
                        _state = state;
                        _lastStateSeq = state.Seq;
                    }
                }
                else if (message is MetricMessage metric)
                {
                    string key = (metric.Scope ?? string.Empty) + "/" + (metric.Key ?? string.Empty);
                    _metrics[key] = metric;
                    _metricSampler.Add(metric);
                }
                else
                {
                    changed = false;
                }
            }
            if (changed)
                BumpVersion();
        }

        private void OnStateChanged(ConnectionState state, string error)
        {
            lock (_sync)
            {
                _connectionState = state;
                _connectionError = error;
            }
            BumpVersion();
        }

        private void OnWarning(string warning)
        {
            if (string.IsNullOrEmpty(warning))
                return;
            lock (_sync)
            {
                _warnings.Add(warning);
                while (_warnings.Count > 50)
                    _warnings.RemoveAt(0);
            }
            BumpVersion();
        }

        private void OnCommandResult(CommandResultMessage result)
        {
            CommandTracker.Pending pending;
            if (!_tracker.Complete(result.Id, out pending))
                return;
            lock (_sync)
            {
                _completed.Enqueue(new CompletedCommand
                {
                    Result = result,
                    Tag = pending.Tag,
                    Name = pending.Name
                });
            }
            BumpVersion();
        }

        private void BumpVersion()
        {
            Interlocked.Increment(ref _version);
        }

        public void Dispose()
        {
            _disposed = true;
            _replayStop = true;
            Thread replay = _replayThread;
            _replayThread = null;
            if (replay != null && replay.IsAlive)
            {
                try { replay.Join(750); } catch { }
            }

            if (_recorder != null)
                _recorder.Dispose();

            if (_client != null)
            {
                _client.MessageReceived -= OnMessage;
                _client.StateChanged -= OnStateChanged;
                _client.ProtocolWarning -= OnWarning;
                _client.CommandResultReceived -= OnCommandResult;
                _client.WireLine -= OnWireLine;
                _client.Dispose();
            }
        }
    }
}
