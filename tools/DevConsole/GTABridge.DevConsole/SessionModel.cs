using System;
using System.Collections.Generic;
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
    /// </summary>
    public sealed class SessionModel : IDisposable
    {
        private readonly object _sync = new object();
        private readonly DevConsoleClient _client;
        private readonly EventHistory _history = new EventHistory(EventHistory.DefaultCapacity);
        private readonly Dictionary<string, MetricMessage> _metrics =
            new Dictionary<string, MetricMessage>(StringComparer.Ordinal);
        private readonly CommandTracker _tracker = new CommandTracker();
        private readonly Queue<CompletedCommand> _completed = new Queue<CompletedCommand>();
        private readonly List<string> _warnings = new List<string>();
        private HelloMessage _hello;
        private StateMessage _state;
        private HistoryEntry _selectedEntry;
        private long _version;
        private ConnectionState _connectionState = ConnectionState.Disconnected;
        private string _connectionError;
        private long _lastStateSeq;

        public SessionModel(string pipeName, int connectTimeoutMs = 1500)
        {
            _client = new DevConsoleClient(pipeName, connectTimeoutMs);
            _client.MessageReceived += OnMessage;
            _client.StateChanged += OnStateChanged;
            _client.ProtocolWarning += OnWarning;
            _client.CommandResultReceived += OnCommandResult;
        }

        public string PipeName => _client.PipeName;
        public EventHistory History => _history;
        public int GapCount => _client.GapCount;
        public int ReconnectCount => _client.ReconnectCount;
        public int ParseErrorCount => _client.ParseErrorCount;
        public long Version => Interlocked.Read(ref _version);

        public void Start() => _client.Start();

        public ConnectionState ConnectionState
        {
            get { lock (_sync) return _connectionState; }
        }

        public string ConnectionError
        {
            get { lock (_sync) return _connectionError; }
        }

        public bool IsConnected => _client.IsConnected;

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
            if (!_client.TrySendCommand(name, args, confirmed, out id, out error))
                return false;
            _tracker.Begin(id, name, timeout, tag);
            return true;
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
            _client.MessageReceived -= OnMessage;
            _client.StateChanged -= OnStateChanged;
            _client.ProtocolWarning -= OnWarning;
            _client.CommandResultReceived -= OnCommandResult;
            _client.Dispose();
        }
    }
}
