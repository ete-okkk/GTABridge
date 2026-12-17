using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace GTABridge
{
    internal sealed class DevConsoleHostOptions
    {
        public string PipeName;
        public bool CollectState = true;
        public bool StartPipeThread = true;
        public int StateHz = DevConsoleProtocol.DefaultStateHz;
        public int QueueCapacity = DevConsoleProtocol.DefaultQueueCapacity;
        public int ReplayCapacity = DevConsoleProtocol.DefaultReplayCapacity;
        public int MetricCapacity = DevConsoleProtocol.DefaultMetricCapacity;
        public int CommandQueueCapacity = DevConsoleProtocol.DefaultCommandQueueCapacity;
        public int ResultQueueCapacity = DevConsoleProtocol.DefaultResultQueueCapacity;
        public int CommandTimeoutMs = DevConsoleProtocol.DefaultCommandTimeoutMs;
        public bool EvalEnabled;
        public int PipeWriteTimeoutMs = 100;
        public string SessionId;
        public string GameVersion;
        public bool StartExternalViewer;
        public bool Autotest;
        public string PluginDirectory;
        public string LogDirectory;
        public DevConsoleRemoteConfig Remote;
    }

    /// <summary>
    /// Game-side host of the external GTABridge DevConsole. Owns the bounded queue, the
    /// named-pipe server thread, state collection and command draining.
    ///
    /// <para>
    /// Threading contract: the game thread only enqueues log/event records, publishes
    /// metrics and drains at most one command per frame through <see cref="Tick"/>. The
    /// background thread named <c>GTABridge.DevConsole.Pipe</c> is the only one that touches
    /// the pipe, serializes JSON and writes; a second short-lived reader thread per client
    /// only reads/parses client lines and enqueues commands. Nothing waits for the viewer.
    /// </para>
    /// </summary>
    internal sealed class DevConsoleHost
    {
        private readonly DevConsoleHostOptions _options;
        private readonly DevConsoleQueue _queue;
        private readonly Stopwatch _uptime = Stopwatch.StartNew();
        private readonly Stopwatch _stateWatch = new Stopwatch();
        private readonly Stopwatch _frameWatch = new Stopwatch();
        private readonly int _stateIntervalMs;

        private readonly object _pipeSync = new object();
        private Thread _writerThread;
        private NamedPipeServerStream _waitingPipe;
        private volatile bool _stopped;
        private long _wireSeq;

        // One viewer per session across both transports: the local pipe waits for the slot,
        // the remote listener rejects while it is held (local priority).
        private readonly SemaphoreSlim _viewerSlot = new SemaphoreSlim(1, 1);
        private DevConsoleRemoteConfig _remoteConfig;
        private TcpListener _remoteListener;
        private Thread _remoteThread;
        private X509Certificate2 _remoteCertificate;
        private string _remoteFingerprint;
        private int _remotePort;
        private volatile TcpClient _remoteClient;
        private readonly object _remoteAuthSync = new object();
        private int _remoteAuthFailures;
        private long _remoteFailureWindowTicks;
        private long _remotePauseUntilTicks;

        private double _fps;
        private double _frameMs;
        private volatile string _lastGameState = "Unknown";

        private sealed class PluginCounter
        {
            public int Events;
            public int Errors;
        }

        private readonly object _pluginSync = new object();
        private readonly Dictionary<string, PluginCounter> _pluginCounters =
            new Dictionary<string, PluginCounter>(StringComparer.OrdinalIgnoreCase);

        private readonly ConcurrentQueue<string> _pongs = new ConcurrentQueue<string>();

        private sealed class DevConsoleEvalReady
        {
            public string Id;
            public string Expression;
            public MethodInfo EntryPoint;
            public long CompileMs;
        }

        private readonly object _evalSync = new object();
        private bool _evalBusy;
        private readonly ConcurrentQueue<DevConsoleEvalReady> _evalReady =
            new ConcurrentQueue<DevConsoleEvalReady>();

        public DevConsoleHost(DevConsoleHostOptions options)
        {
            _options = options ?? new DevConsoleHostOptions();
            string pipeName = _options.PipeName;
            if (string.IsNullOrEmpty(pipeName))
                pipeName = DevConsoleProtocol.PipeNameFor(Process.GetCurrentProcess().Id);
            if (pipeName.StartsWith(@"\\.\pipe\", StringComparison.OrdinalIgnoreCase))
                pipeName = pipeName.Substring(@"\\.\pipe\".Length);
            _options.PipeName = pipeName;

            if (_options.StateHz < 1) _options.StateHz = 1;
            if (_options.StateHz > 30) _options.StateHz = 30;
            _stateIntervalMs = 1000 / _options.StateHz;

            _queue = new DevConsoleQueue(_options.QueueCapacity, _options.ReplayCapacity,
                _options.MetricCapacity, _options.CommandQueueCapacity, _options.ResultQueueCapacity);
        }

        public DevConsoleQueue Queue { get { return _queue; } }

        public string PipeName { get { return _options.PipeName; } }

        public bool IsRunning { get { return !_stopped; } }

        public int StateHz { get { return _options.StateHz; } }

        public bool RemoteEnabled { get { return _remoteListener != null; } }

        public int RemotePort { get { return _remotePort; } }

        public string RemoteFingerprint { get { return _remoteFingerprint; } }

        public DevConsoleRemotePolicy RemotePolicy
        {
            get { return _remoteConfig != null ? _remoteConfig.Policy : DevConsoleRemotePolicy.Observe; }
        }

        public long UptimeMs
        {
            get { return _uptime.ElapsedMilliseconds; }
        }

        public double Fps
        {
            get { return _fps; }
        }

        public double FrameMs
        {
            get { return _frameMs; }
        }

        /// <summary>Last game state collected on the game thread (Menu/Running/...).</summary>
        public string LastGameState
        {
            get { return _lastGameState ?? "Unknown"; }
        }

        internal long NextWireSeq()
        {
            return Interlocked.Increment(ref _wireSeq);
        }

        internal void Start()
        {
            if (!_options.StartPipeThread)
                return;

            _stopped = false;
            _frameWatch.Start();
            _stateWatch.Start();

            _writerThread = new Thread(WriterLoop)
            {
                IsBackground = true,
                Name = "GTABridge.DevConsole.Pipe"
            };
            _writerThread.Start();

            if (_options.Remote != null && _options.Remote.IsEnabled)
                StartRemoteListener();
        }

        private void StartRemoteListener()
        {
            try
            {
                _remoteConfig = _options.Remote;
                X509Certificate2 certificate;
                string fingerprint;
                string certError;
                if (!DevConsoleRemote.TryCreateCertificate(_options.SessionId, out certificate,
                    out fingerprint, out certError))
                {
                    Diagnostics.Warn("[DevConsole] remote listener disabled: certificate failed (" +
                        (certError ?? "unknown") + ")");
                    _remoteConfig = null;
                    return;
                }

                var listener = new TcpListener(_remoteConfig.Address, _remoteConfig.Port);
                listener.Start();
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;

                _remoteCertificate = certificate;
                _remoteFingerprint = fingerprint;
                _remotePort = port;
                _remoteListener = listener;
                _remoteThread = new Thread(RemoteLoop)
                {
                    IsBackground = true,
                    Name = "GTABridge.DevConsole.Remote"
                };
                _remoteThread.Start();

                Diagnostics.Info("[DevConsole] remote listener on " +
                    FormatEndpoint(_remoteConfig.Address, port) + " tls-sha256=" + fingerprint +
                    " policy=" + DevConsoleRemote.PolicyName(_remoteConfig.Policy));
            }
            catch (Exception ex)
            {
                try { if (_remoteListener != null) _remoteListener.Stop(); } catch { }
                try { if (_remoteCertificate != null) _remoteCertificate.Dispose(); } catch { }
                _remoteListener = null;
                _remoteThread = null;
                _remoteCertificate = null;
                _remoteFingerprint = null;
                _remoteConfig = null;
                _remotePort = 0;
                Diagnostics.Warn("[DevConsole] remote listener disabled: " + ex.Message);
            }
        }

        private static string FormatEndpoint(IPAddress address, int port)
        {
            string host = address != null && address.AddressFamily == AddressFamily.InterNetworkV6
                ? "[" + address + "]"
                : (address != null ? address.ToString() : "?");
            return host + ":" + port.ToString(CultureInfo.InvariantCulture);
        }

        public void Stop()
        {
            _stopped = true;

            try { if (_remoteListener != null) _remoteListener.Stop(); } catch { }
            TcpClient remoteClient = _remoteClient;
            if (remoteClient != null)
            {
                try { remoteClient.Close(); } catch { }
            }

            NamedPipeServerStream waiting;
            lock (_pipeSync)
            {
                waiting = _waitingPipe;
                _waitingPipe = null;
            }
            if (waiting != null)
            {
                try { waiting.Dispose(); } catch { }
            }

            Thread thread = _writerThread;
            _writerThread = null;
            if (thread != null && thread.IsAlive)
            {
                try { thread.Join(1000); } catch { }
            }

            Thread remoteThread = _remoteThread;
            _remoteThread = null;
            if (remoteThread != null && remoteThread.IsAlive)
            {
                try { remoteThread.Join(1000); } catch { }
            }
            _remoteListener = null;
            try { if (_remoteCertificate != null) _remoteCertificate.Dispose(); } catch { }
            _remoteCertificate = null;

            try { _queue.ClearCommands(); } catch { }
            lock (_evalSync)
                _evalBusy = false;
            DevConsoleEvalReady ignored;
            while (_evalReady.TryDequeue(out ignored)) { }
        }

        #region Game-thread hooks

        /// <summary>
        /// Runs once per game frame on the game thread: measures frame time, collects the
        /// O(1) state snapshot at <see cref="StateHz"/> and drains at most one queued command.
        /// </summary>
        public void Tick()
        {
            if (_stopped)
                return;

            try
            {
                long elapsedTicks = _frameWatch.ElapsedTicks;
                _frameWatch.Restart();
                if (elapsedTicks > 0)
                {
                    double deltaMs = elapsedTicks * 1000.0 / Stopwatch.Frequency;
                    if (_frameMs <= 0)
                        _frameMs = deltaMs;
                    else
                        _frameMs = _frameMs * 0.9 + deltaMs * 0.1;
                    if (_frameMs > 0.01)
                        _fps = 1000.0 / _frameMs;
                }
            }
            catch { }

            if (_options.CollectState && _stateWatch.ElapsedMilliseconds >= _stateIntervalMs)
            {
                _stateWatch.Restart();
                try
                {
                    DevConsoleStateSnapshot snapshot = DevConsoleStateCollector.Collect(this);
                    snapshot.Fps = _fps;
                    snapshot.FrameMs = _frameMs;
                    _lastGameState = snapshot.GameState ?? "Unknown";
                    _queue.UpdateState(snapshot);
                }
                catch { }
            }

            DrainEvalReady();
            DrainOneCommand();
        }

        internal void DrainOneCommand()
        {
            DevConsoleCommandRequest request;
            if (!_queue.TryDequeueCommand(out request))
                return;

            try
            {
                long ageMs = ElapsedMs(request.EnqueuedTicks);
                if (ageMs > _options.CommandTimeoutMs)
                {
                    Diagnostics.Warn("[DevConsole] command '" + request.Name + "' timed out before execution (age=" +
                        ageMs + " ms, id=" + request.Id + ")");
                    _queue.EnqueueResult(new DevConsoleCommandResponse
                    {
                        Id = request.Id,
                        Ok = false,
                        Lines = new string[0],
                        Error = "command timed out after " + _options.CommandTimeoutMs + " ms",
                        DurationMs = ageMs > 0 ? ageMs : 0
                    });
                    return;
                }

                if (request.IsRemote)
                {
                    string denial = DevConsoleRemote.CheckCommandPolicy(request.RemotePolicy, request.Name);
                    if (denial != null)
                    {
                        Diagnostics.Warn("[DevConsole] remote command rejected (" +
                            DevConsoleRemote.PolicyName(request.RemotePolicy) + "): " +
                            DevConsoleProtocol.Truncate(request.Name, 64) + " - " + denial);
                        EnqueueCommandError(request.Id, denial, 0);
                        return;
                    }
                }

                if (IsEvalRequest(request.Name))
                {
                    HandleEvalRequest(request);
                    return;
                }

                DevConsoleCommandResponse response = DevConsoleCommandRegistry.Execute(
                    request.Id, request.Name, request.Args, request.Confirmed, _options.CommandTimeoutMs);
                _queue.EnqueueResult(response);
            }
            catch (Exception ex)
            {
                try
                {
                    _queue.EnqueueResult(new DevConsoleCommandResponse
                    {
                        Id = request.Id,
                        Ok = false,
                        Lines = new string[0],
                        Error = "command failed: " + ex.Message,
                        DurationMs = 0
                    });
                }
                catch { }
            }
        }

        private static bool IsEvalRequest(string name)
        {
            return string.Equals(name, "eval", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Monotonic elapsed time since a command was enqueued. Wall-clock based age produced
        /// false timeouts when the system UTC clock was adjusted; Stopwatch ticks cannot go
        /// backwards or jump with time sync.
        /// </summary>
        private static long ElapsedMs(long startTicks)
        {
            if (startTicks <= 0)
                return 0;
            long nowTicks = Stopwatch.GetTimestamp();
            if (nowTicks <= startTicks)
                return 0;
            double ms = (nowTicks - startTicks) * 1000.0 / Stopwatch.Frequency;
            return ms > 0 ? (long)ms : 0;
        }

        private void EnqueueCommandError(string id, string error, long durationMs)
        {
            _queue.EnqueueResult(new DevConsoleCommandResponse
            {
                Id = id ?? string.Empty,
                Ok = false,
                Lines = new string[0],
                Error = error ?? "command failed",
                DurationMs = durationMs > 0 ? durationMs : 0
            });
        }

        /// <summary>
        /// Handles the opt-in <c>eval</c> command: validates confirmation and the expression
        /// screen on the game thread, then compiles out of process on a background thread.
        /// The compiled snippet runs on the next game-thread tick (see DrainEvalReady).
        /// </summary>
        private void HandleEvalRequest(DevConsoleCommandRequest request)
        {
            if (!_options.EvalEnabled)
            {
                EnqueueCommandError(request.Id,
                    "eval is disabled (opt-in): start the game with GTABRIDGE_DEVCONSOLE_EVAL=1 " +
                    "to allow C# expressions (arbitrary code with game privileges)", 0);
                return;
            }
            if (!request.Confirmed)
            {
                EnqueueCommandError(request.Id,
                    "command 'eval' runs arbitrary C# in the game process and requires confirmed=true", 0);
                return;
            }

            string expression = string.Empty;
            if (request.Args != null && request.Args.Length > 0)
                expression = string.Join(" ", request.Args).Trim();

            string validationError;
            if (!DevConsoleEvalScreener.TryValidate(expression, out validationError))
            {
                Diagnostics.Warn("[DevConsole] eval rejected: " + validationError);
                EnqueueCommandError(request.Id, "eval rejected: " + validationError, 0);
                return;
            }

            bool playing = false;
            try { playing = Game.IsPlaying; }
            catch { playing = false; }
            if (!playing)
            {
                EnqueueCommandError(request.Id, "command 'eval' needs a game in progress", 0);
                return;
            }

            lock (_evalSync)
            {
                if (_evalBusy)
                {
                    EnqueueCommandError(request.Id,
                        "eval is already compiling or running an expression; wait for it to finish", 0);
                    return;
                }
                _evalBusy = true;
            }

            Diagnostics.Info("[DevConsole] eval started (opt-in C#): " +
                DevConsoleProtocol.Truncate(expression, 240));
            var thread = new Thread(delegate() { CompileEval(request.Id, expression); })
            {
                IsBackground = true,
                Name = "GTABridge.DevConsole.EvalCompile"
            };
            thread.Start();
        }

        private void CompileEval(string id, string expression)
        {
            try
            {
                MethodInfo entryPoint;
                string error;
                long compileMs;
                bool ok = DevConsoleEvalCompiler.Compile(expression, out entryPoint, out error,
                    out compileMs);
                if (_stopped)
                {
                    lock (_evalSync)
                        _evalBusy = false;
                    return;
                }
                if (!ok)
                {
                    Diagnostics.Warn("[DevConsole] eval compile failed (" +
                        compileMs.ToString(CultureInfo.InvariantCulture) + " ms): " +
                        DevConsoleProtocol.Truncate(error ?? "unknown", 400));
                    lock (_evalSync)
                        _evalBusy = false;
                    EnqueueCommandError(id, error ?? "eval compile failed", compileMs);
                    return;
                }
                Diagnostics.Info("[DevConsole] eval compiled in " +
                    compileMs.ToString(CultureInfo.InvariantCulture) + " ms");
                _evalReady.Enqueue(new DevConsoleEvalReady
                {
                    Id = id,
                    Expression = expression,
                    EntryPoint = entryPoint,
                    CompileMs = compileMs
                });
            }
            catch (Exception ex)
            {
                lock (_evalSync)
                    _evalBusy = false;
                Diagnostics.Warn("[DevConsole] eval compile failed: " + ex.Message);
                EnqueueCommandError(id, "eval compile failed: " + ex.Message, 0);
            }
        }

        /// <summary>Runs a compiled eval snippet on the game thread and enqueues its result.</summary>
        private void DrainEvalReady()
        {
            DevConsoleEvalReady ready;
            while (_evalReady.TryDequeue(out ready))
            {
                string text;
                string error;
                long runMs;
                bool ok = DevConsoleEvalRunner.TryExecute(ready.EntryPoint, out text, out error,
                    out runMs);
                lock (_evalSync)
                    _evalBusy = false;

                long total = ready.CompileMs + runMs;
                var response = new DevConsoleCommandResponse
                {
                    Id = ready.Id ?? string.Empty,
                    Ok = ok,
                    Lines = ok ? SplitResponseLines(text) : new string[0],
                    Error = ok ? null : error,
                    DurationMs = total > 0 ? total : 0
                };
                if (ok)
                {
                    Diagnostics.Info("[DevConsole] eval ok (compile " +
                        ready.CompileMs.ToString(CultureInfo.InvariantCulture) + " ms, run " +
                        runMs.ToString(CultureInfo.InvariantCulture) + " ms): " +
                        DevConsoleProtocol.Truncate(ready.Expression, 120) + " => " +
                        DevConsoleProtocol.Truncate(text, 240));
                }
                else
                {
                    Diagnostics.Warn("[DevConsole] eval error (compile " +
                        ready.CompileMs.ToString(CultureInfo.InvariantCulture) + " ms, run " +
                        runMs.ToString(CultureInfo.InvariantCulture) + " ms): " +
                        DevConsoleProtocol.Truncate(ready.Expression, 120) + " => " +
                        (error ?? "error"));
                }
                _queue.EnqueueResult(response);
            }
        }

        private static string[] SplitResponseLines(string text)
        {
            if (string.IsNullOrEmpty(text))
                return new string[0];
            string[] parts = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            if (parts.Length > 1)
            {
                bool any = false;
                for (int i = 0; i < parts.Length; i++)
                {
                    if (parts[i].Length > 0)
                    {
                        any = true;
                        break;
                    }
                }
                if (!any)
                    return new string[0];
            }
            return parts;
        }

        public void OnLog(LogLevel level, string time, string source, string message)
        {
            if (_stopped)
                return;

            try
            {
                _queue.TryEnqueueLog(level, time, source, message);
                if (!string.IsNullOrEmpty(source))
                {
                    lock (_pluginSync)
                    {
                        PluginCounter counter;
                        if (!_pluginCounters.TryGetValue(source, out counter))
                        {
                            counter = new PluginCounter();
                            _pluginCounters[source] = counter;
                        }
                        counter.Events++;
                        if (level == LogLevel.Error)
                            counter.Errors++;
                    }
                }
            }
            catch { }
        }

        public void OnEvent(string kind, string source, string payloadJson)
        {
            if (_stopped)
                return;
            try { _queue.TryEnqueueEvent(kind, source, payloadJson); }
            catch { }
        }

        public void PublishMetric(string key, double value, string unit)
        {
            if (_stopped)
                return;
            try { _queue.PublishMetric(key, value, unit); }
            catch { }
        }

        public void PublishMetric(string key, string value, string unit)
        {
            if (_stopped)
                return;
            try { _queue.PublishMetric(key, value, unit); }
            catch { }
        }

        public void PublishMetric(string key, bool value, string unit)
        {
            if (_stopped)
                return;
            try { _queue.PublishMetric(key, value, unit); }
            catch { }
        }

        internal DevConsolePluginState[] GetPluginStates()
        {
            var list = new List<DevConsolePluginState>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            IReadOnlyList<Type> types = PluginsLoader.LoadedPluginTypes;
            if (types != null)
            {
                for (int i = 0; i < types.Count; i++)
                {
                    string id = null;
                    try { id = Diagnostics.LabelFor(types[i]); }
                    catch { }
                    if (string.IsNullOrEmpty(id))
                        id = types[i].Name;
                    if (!seen.Add(id))
                        continue;
                    DevConsolePluginState state = MakePluginState(id);
                    list.Add(state);
                }
            }

            lock (_pluginSync)
            {
                foreach (string id in _pluginCounters.Keys)
                {
                    if (seen.Add(id))
                        list.Add(MakePluginState(id));
                }
            }

            return list.ToArray();
        }

        /// <summary>Lines describing the current plugin metrics for the <c>metrics</c> command.</summary>
        internal string[] GetMetricsLines()
        {
            DevConsoleMetricSnapshot[] metrics = _queue.SnapshotMetrics();
            if (metrics.Length == 0)
                return new[] { "(no metrics published)" };

            var lines = new string[metrics.Length];
            for (int i = 0; i < metrics.Length; i++)
            {
                DevConsoleMetricSnapshot m = metrics[i];
                lines[i] = (string.IsNullOrEmpty(m.Scope) ? string.Empty : m.Scope + "/") + m.Key +
                    " = " + (m.ValueJson ?? "null") +
                    (string.IsNullOrEmpty(m.Unit) ? string.Empty : " " + m.Unit) +
                    " @" + (m.UpdatedUtc ?? string.Empty);
            }
            return lines;
        }

        /// <summary>Writes a plain-text snapshot (session, state, metrics, recent logs) to disk.</summary>
        internal string WriteSnapshot(string requestedPath)
        {
            string baseDir = null;
            try { baseDir = Diagnostics.Directory; } catch { }
            if (string.IsNullOrEmpty(baseDir))
                baseDir = Path.GetTempPath();

            string path;
            if (string.IsNullOrEmpty(requestedPath))
            {
                path = Path.Combine(baseDir,
                    "devconsole-snapshot-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss") + ".txt");
            }
            else if (Path.IsPathRooted(requestedPath))
            {
                path = requestedPath;
            }
            else
            {
                path = Path.Combine(baseDir, requestedPath);
            }

            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            var sb = new StringBuilder();
            sb.AppendLine("GTABridge DevConsole snapshot");
            sb.AppendLine("created: " + DevConsoleProtocol.FormatUtc(DateTime.UtcNow));
            sb.AppendLine("sdk: " + Diagnostics.Version);
            sb.AppendLine("pid: " + Process.GetCurrentProcess().Id);
            sb.AppendLine();

            sb.AppendLine("[environment]");
            sb.AppendLine("executable: " + (GameInfo.ExecutablePath ?? "?"));
            sb.AppendLine("game: " + (GameInfo.Game.HasValue ? GameInfo.Game.Value.ToString() : "unknown") +
                " " + GameInfo.Version + " exact=" + GameInfo.IsFingerprintExact);
            sb.AppendLine("logFile: " + (Diagnostics.LogFile ?? "(disabled)"));
            sb.AppendLine("hooks: " + GameEvents.HookCount);
            sb.AppendLine();

            sb.AppendLine("[state]");
            sb.AppendLine(DevConsoleProtocol.EncodeState(0, DevConsoleStateCollector.Collect(this)));
            sb.AppendLine();

            sb.AppendLine("[metrics]");
            foreach (string line in GetMetricsLines())
                sb.AppendLine(line);
            sb.AppendLine();

            sb.AppendLine("[recent logs]");
            long cursor;
            DevConsoleRingItem[] recent = _queue.SnapshotForConnect(out cursor);
            for (int i = 0; i < recent.Length; i++)
            {
                DevConsoleRingItem item = recent[i];
                if (item.Kind == DevConsoleRingKind.Event)
                    sb.AppendLine(DevConsoleProtocol.EncodeEvent(0, item.EventKind, item.Source, item.PayloadJson));
                else
                    sb.AppendLine(item.Time + " " + item.Level + " [" + item.Source + "] " + item.Message);
            }

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            return path;
        }

        internal DevConsoleCommandState[] GetCommandStates()
        {
            DevConsoleCommandDefinition[] definitions = DevConsoleCommandRegistry.List();
            var states = new DevConsoleCommandState[definitions.Length];
            for (int i = 0; i < definitions.Length; i++)
            {
                states[i] = new DevConsoleCommandState
                {
                    Name = definitions[i].FullName,
                    Summary = definitions[i].Summary,
                    Mutation = definitions[i].Mutation
                };
            }
            return states;
        }

        private DevConsolePluginState MakePluginState(string id)
        {
            var state = new DevConsolePluginState { Id = id };
            lock (_pluginSync)
            {
                PluginCounter counter;
                if (_pluginCounters.TryGetValue(id, out counter))
                {
                    state.Events = counter.Events;
                    state.Errors = counter.Errors;
                }
            }
            return state;
        }

        #endregion

        #region Pipe writer thread

        private sealed class Connection
        {
            public Stream Io;
            public NamedPipeServerStream Pipe;
            public SslStream Ssl;
            public TcpClient Tcp;
            public bool Remote;
            public DevConsoleRemotePolicy RemotePolicy;
            public volatile bool Closed;
            public Thread Reader;

            public bool IsAlive()
            {
                if (Closed || Io == null)
                    return false;
                if (Pipe != null)
                {
                    try { return Pipe.IsConnected; }
                    catch { return false; }
                }
                return true;
            }

            public void Close()
            {
                if (Closed)
                    return;
                Closed = true;
                try { if (Io != null) Io.Dispose(); } catch { }
                try { if (Pipe != null && !ReferenceEquals(Pipe, Io)) Pipe.Dispose(); } catch { }
                try { if (Ssl != null && !ReferenceEquals(Ssl, Io)) Ssl.Dispose(); } catch { }
                try { if (Tcp != null) Tcp.Close(); } catch { }
            }
        }

        private void WriterLoop()
        {
            while (!_stopped)
            {
                Connection connection = null;
                bool slotHeld = false;
                try
                {
                    var pipe = new NamedPipeServerStream(_options.PipeName, PipeDirection.InOut, 1,
                        PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                    lock (_pipeSync)
                    {
                        if (_stopped)
                        {
                            try { pipe.Dispose(); } catch { }
                            return;
                        }
                        _waitingPipe = pipe;
                    }

                    try
                    {
                        Task wait = pipe.WaitForConnectionAsync();
                        wait.GetAwaiter().GetResult();
                    }
                    catch
                    {
                        if (_stopped)
                            return;
                        Thread.Sleep(50);
                        continue;
                    }
                    finally
                    {
                        lock (_pipeSync)
                        {
                            if (ReferenceEquals(_waitingPipe, pipe))
                                _waitingPipe = null;
                        }
                    }

                    while (!_viewerSlot.Wait(50))
                    {
                        if (_stopped)
                        {
                            try { pipe.Dispose(); } catch { }
                            return;
                        }
                    }
                    slotHeld = true;
                    if (_stopped)
                    {
                        try { pipe.Dispose(); } catch { }
                        return;
                    }

                    connection = new Connection { Pipe = pipe, Io = pipe };
                    Diagnostics.Info("[DevConsole] viewer connected");
                    try
                    {
                        ServeConnection(connection);
                    }
                    finally
                    {
                        Diagnostics.Info("[DevConsole] viewer disconnected");
                    }
                }
                catch
                {
                    // A broken client or a closed pipe must never bring down the writer thread.
                }
                finally
                {
                    if (connection != null)
                    {
                        connection.Close();
                        Thread reader = connection.Reader;
                        if (reader != null && reader.IsAlive)
                        {
                            try { reader.Join(150); } catch { }
                        }
                    }
                    if (slotHeld)
                    {
                        try { _viewerSlot.Release(); } catch { }
                    }
                }

                if (!_stopped)
                    Thread.Sleep(50);
            }
        }

        private void RemoteLoop()
        {
            while (!_stopped)
            {
                WaitRemotePause();
                if (_stopped)
                    break;

                TcpClient client = null;
                Connection connection = null;
                bool slotHeld = false;
                try
                {
                    client = _remoteListener.AcceptTcpClientAsync().GetAwaiter().GetResult();
                    if (_stopped)
                    {
                        try { client.Close(); } catch { }
                        break;
                    }

                    if (!_viewerSlot.Wait(0))
                    {
                        Diagnostics.Warn("[DevConsole] remote viewer rejected: session busy");
                        try { client.Close(); } catch { }
                        client = null;
                        continue;
                    }
                    slotHeld = true;

                    string remoteIp = "?";
                    try
                    {
                        var endpoint = client.Client.RemoteEndPoint as IPEndPoint;
                        if (endpoint != null)
                            remoteIp = endpoint.Address.ToString();
                    }
                    catch { }

                    string failure;
                    connection = EstablishRemoteConnection(client, remoteIp, out failure);
                    if (connection == null)
                    {
                        client = null; // EstablishRemoteConnection already closed it
                        continue;
                    }
                    _remoteClient = client;
                    client = null; // connection.Close() owns the socket from here

                    Diagnostics.Info("[DevConsole] remote viewer connected from " + remoteIp +
                        " policy=" + DevConsoleRemote.PolicyName(connection.RemotePolicy));
                    try
                    {
                        ServeConnection(connection);
                    }
                    finally
                    {
                        Diagnostics.Info("[DevConsole] remote viewer disconnected");
                    }
                }
                catch (Exception ex)
                {
                    if (!_stopped)
                    {
                        Diagnostics.Once("devconsole-remote-accept-failed", LogLevel.Warn,
                            "[DevConsole] remote listener error: " + ex.Message);
                        Thread.Sleep(100);
                    }
                }
                finally
                {
                    if (connection != null)
                    {
                        connection.Close();
                        Thread reader = connection.Reader;
                        if (reader != null && reader.IsAlive)
                        {
                            try { reader.Join(150); } catch { }
                        }
                    }
                    TcpClient active = _remoteClient;
                    _remoteClient = null;
                    if (active != null)
                    {
                        try { active.Close(); } catch { }
                    }
                    if (client != null)
                    {
                        try { client.Close(); } catch { }
                    }
                    if (slotHeld)
                    {
                        try { _viewerSlot.Release(); } catch { }
                    }
                }
            }
        }

        private Connection EstablishRemoteConnection(TcpClient client, string remoteIp,
            out string failure)
        {
            failure = null;
            SslStream ssl = null;
            try
            {
                client.NoDelay = true;
                client.ReceiveTimeout = DevConsoleRemote.HandshakeTimeoutMs;
                client.SendTimeout = DevConsoleRemote.HandshakeTimeoutMs;
                ssl = new SslStream(client.GetStream(), false);
                ssl.AuthenticateAsServer(_remoteCertificate, false, SslProtocols.Tls12, false);

                string line;
                if (!TryReadAuthLine(ssl, DevConsoleRemote.HandshakeTimeoutMs, out line, out failure))
                {
                    RecordRemoteAuthFailure();
                    Diagnostics.Warn("[DevConsole] remote handshake failed from " + remoteIp +
                        ": " + (failure ?? "no auth line"));
                    try { ssl.Dispose(); } catch { }
                    try { client.Close(); } catch { }
                    return null;
                }

                int protocol;
                string token;
                string authError;
                bool parsed = DevConsoleProtocol.TryDecodeAuthLine(line, out protocol, out token,
                    out authError);
                if (!parsed || protocol != DevConsoleProtocol.Version ||
                    !DevConsoleRemote.TokenMatches(_remoteConfig.TokenHash, token))
                {
                    RecordRemoteAuthFailure();
                    Diagnostics.Warn("[DevConsole] remote auth failed from " + remoteIp);
                    try
                    {
                        byte[] fail = Encoding.UTF8.GetBytes(DevConsoleProtocol.EncodeAuthFail() + "\n");
                        ssl.Write(fail, 0, fail.Length);
                        ssl.Flush();
                    }
                    catch { }
                    try { ssl.Dispose(); } catch { }
                    try { client.Close(); } catch { }
                    return null;
                }

                ResetRemoteAuthFailures();
                byte[] ok = Encoding.UTF8.GetBytes(DevConsoleProtocol.EncodeAuthOk() + "\n");
                ssl.Write(ok, 0, ok.Length);
                ssl.Flush();

                return new Connection
                {
                    Io = ssl,
                    Ssl = ssl,
                    Tcp = client,
                    Remote = true,
                    RemotePolicy = _remoteConfig.Policy
                };
            }
            catch (Exception ex)
            {
                failure = "handshake error";
                RecordRemoteAuthFailure();
                Diagnostics.Warn("[DevConsole] remote handshake failed from " + remoteIp + ": " +
                    ex.Message);
                try { if (ssl != null) ssl.Dispose(); } catch { }
                try { client.Close(); } catch { }
                return null;
            }
        }

        private static bool TryReadAuthLine(Stream stream, int timeoutMs, out string line,
            out string failure)
        {
            line = null;
            failure = null;
            var watch = Stopwatch.StartNew();
            var bytes = new MemoryStream();
            var one = new byte[1];
            while (true)
            {
                if (watch.ElapsedMilliseconds > timeoutMs)
                {
                    failure = "auth line timed out";
                    return false;
                }
                int read;
                try
                {
                    read = stream.Read(one, 0, 1);
                }
                catch (IOException)
                {
                    failure = "auth read timed out or closed";
                    return false;
                }
                if (read <= 0)
                {
                    failure = "connection closed before auth";
                    return false;
                }
                if (one[0] == (byte)'\n')
                {
                    string text = Encoding.UTF8.GetString(bytes.GetBuffer(), 0, (int)bytes.Length);
                    if (text.Length > 0 && text[text.Length - 1] == '\r')
                        text = text.Substring(0, text.Length - 1);
                    line = text;
                    return true;
                }
                bytes.WriteByte(one[0]);
                if (bytes.Length > DevConsoleProtocol.MaxAuthLineLength)
                {
                    failure = "auth line too long";
                    return false;
                }
            }
        }

        private void RecordRemoteAuthFailure()
        {
            lock (_remoteAuthSync)
            {
                long now = Stopwatch.GetTimestamp();
                long elapsedMs = _remoteFailureWindowTicks > 0
                    ? (now - _remoteFailureWindowTicks) * 1000L / Stopwatch.Frequency
                    : long.MaxValue;
                if (_remoteFailureWindowTicks == 0 || elapsedMs > DevConsoleRemote.AuthFailureWindowMs)
                {
                    _remoteFailureWindowTicks = now;
                    _remoteAuthFailures = 0;
                }
                _remoteAuthFailures++;
                if (_remoteAuthFailures >= DevConsoleRemote.MaxAuthFailures)
                {
                    _remotePauseUntilTicks = now + Stopwatch.Frequency *
                        (DevConsoleRemote.AuthFailurePauseMs / 1000L);
                    _remoteAuthFailures = 0;
                    _remoteFailureWindowTicks = 0;
                    Diagnostics.Warn("[DevConsole] remote listener paused for " +
                        (DevConsoleRemote.AuthFailurePauseMs / 1000) +
                        " s after repeated auth failures");
                }
            }
        }

        private void ResetRemoteAuthFailures()
        {
            lock (_remoteAuthSync)
            {
                _remoteAuthFailures = 0;
                _remoteFailureWindowTicks = 0;
            }
        }

        private void WaitRemotePause()
        {
            while (!_stopped)
            {
                long pauseUntil;
                lock (_remoteAuthSync)
                    pauseUntil = _remotePauseUntilTicks;
                if (pauseUntil == 0)
                    return;
                long now = Stopwatch.GetTimestamp();
                if (now >= pauseUntil)
                {
                    lock (_remoteAuthSync)
                        _remotePauseUntilTicks = 0;
                    return;
                }
                long remainingMs = (pauseUntil - now) * 1000L / Stopwatch.Frequency;
                Thread.Sleep(remainingMs > 100 ? 100 : (remainingMs > 1 ? (int)remainingMs : 1));
            }
        }

        private void ServeConnection(Connection connection)
        {
            string startedUtc = DevConsoleProtocol.FormatUtc(Process.GetCurrentProcess().StartTime.ToUniversalTime());

            string logDirectory = _options.LogDirectory;
            if (string.IsNullOrEmpty(logDirectory))
            {
                try
                {
                    string logFile = Diagnostics.LogFile;
                    if (!string.IsNullOrEmpty(logFile))
                        logDirectory = Path.GetDirectoryName(logFile);
                }
                catch
                {
                    logDirectory = null;
                }
            }
            bool remote = connection != null && connection.Remote;
            string hello = DevConsoleProtocol.EncodeHello(
                _options.SessionId ?? "devconsole",
                Process.GetCurrentProcess().Id,
                Diagnostics.Version,
                _options.GameVersion ?? "VC 1.0 EN",
                startedUtc,
                _options.CollectState ? _options.StateHz : 0,
                _options.ReplayCapacity,
                logDirectory,
                _options.EvalEnabled,
                remote ? DevConsoleProtocol.TransportTls : DevConsoleProtocol.TransportPipe,
                remote ? DevConsoleRemote.PolicyName(connection.RemotePolicy) : null);

            if (!WriteLine(connection, hello))
                return;

            long cursorItemId;
            DevConsoleRingItem[] replay = _queue.SnapshotForConnect(out cursorItemId);
            for (int i = 0; i < replay.Length; i++)
            {
                if (!WriteRingItem(connection, replay[i]))
                    return;
            }

            // Replay already covers these; consuming the cursor prevents sending them twice.
            for (int i = 0; i < replay.Length; i++)
                _queue.Acknowledge(replay[i].ItemId);

            long stateVersion = 0;

            connection.Reader = new Thread(delegate() { ReaderLoop(connection); })
            {
                IsBackground = true,
                Name = "GTABridge.DevConsole.Client"
            };
            connection.Reader.Start();

            while (!_stopped && !connection.Closed)
            {
                bool wroteSomething = false;

                DevConsoleRingItem[] items = _queue.SnapshotAfter(cursorItemId);
                for (int i = 0; i < items.Length; i++)
                {
                    DevConsoleRingItem item = items[i];
                    if (!WriteRingItem(connection, item))
                        return;
                    cursorItemId = item.ItemId;
                    _queue.Acknowledge(item.ItemId);
                    wroteSomething = true;
                }

                long newStateVersion;
                DevConsoleStateSnapshot state;
                if (_queue.TryTakeState(stateVersion, out newStateVersion, out state))
                {
                    stateVersion = newStateVersion;
                    string line = DevConsoleProtocol.EncodeState(NextWireSeq(), state);
                    if (!WriteLine(connection, line))
                        return;
                    wroteSomething = true;
                }

                DevConsoleMetricSnapshot[] metrics = _queue.DrainDirtyMetrics();
                for (int i = 0; i < metrics.Length; i++)
                {
                    string line = DevConsoleProtocol.EncodeMetric(NextWireSeq(), metrics[i]);
                    if (line == null)
                        continue;
                    if (!WriteLine(connection, line))
                        return;
                    wroteSomething = true;
                }

                DevConsoleCommandResponse[] results = _queue.DrainResults();
                for (int i = 0; i < results.Length; i++)
                {
                    DevConsoleCommandResponse result = results[i];
                    string line = DevConsoleProtocol.EncodeCommandResult(result.Id, result.Ok,
                        result.Lines, result.Error, result.DurationMs);
                    if (!WriteLine(connection, line))
                        return;
                    wroteSomething = true;
                }

                string pongId;
                while (_pongs.TryDequeue(out pongId))
                {
                    if (!WriteLine(connection, DevConsoleProtocol.EncodePong(pongId)))
                        return;
                    wroteSomething = true;
                }

                if (!wroteSomething)
                    WaitSmall(connection);
            }
        }

        private static void WaitSmall(Connection connection)
        {
            // Short poll keeps latency low without busy-spinning; Stop/close is noticed within
            // a few dozen milliseconds and the game thread is never involved.
            try
            {
                if (connection.Pipe != null)
                {
                    if (connection.Pipe.IsConnected)
                        Thread.Sleep(20);
                    else
                        connection.Closed = true;
                }
                else
                {
                    Thread.Sleep(20);
                }
            }
            catch
            {
                connection.Closed = true;
            }
        }

        private bool WriteRingItem(Connection connection, DevConsoleRingItem item)
        {
            if (item == null)
                return true;

            string line;
            if (item.Kind == DevConsoleRingKind.Event)
                line = DevConsoleProtocol.EncodeEvent(NextWireSeq(), item.EventKind, item.Source, item.PayloadJson);
            else
                line = DevConsoleProtocol.EncodeLog(NextWireSeq(), item.Time, item.Level, item.Source,
                    item.Message, item.Repeat);
            return WriteLine(connection, line);
        }

        private bool WriteLine(Connection connection, string line)
        {
            if (connection == null || connection.Closed || connection.Io == null)
                return false;
            if (line == null)
                return true;

            try
            {
                if (!connection.IsAlive())
                {
                    connection.Closed = true;
                    return false;
                }

                byte[] bytes = Encoding.UTF8.GetBytes(line + "\n");
                Task write = connection.Io.WriteAsync(bytes, 0, bytes.Length);
                int timeout = _options.PipeWriteTimeoutMs > 0 ? _options.PipeWriteTimeoutMs : 100;
                if (!write.Wait(timeout))
                {
                    // A slow viewer that stops reading must not stall the writer forever.
                    connection.Close();
                    return false;
                }
                if (write.IsFaulted || write.IsCanceled)
                {
                    connection.Close();
                    return false;
                }
                return true;
            }
            catch
            {
                connection.Close();
                return false;
            }
        }

        private void ReaderLoop(Connection connection)
        {
            var buffer = new byte[4096];
            var lineBytes = new MemoryStream();

            try
            {
                while (!_stopped && !connection.Closed)
                {
                    Task<int> readTask = connection.Io.ReadAsync(buffer, 0, buffer.Length);
                    int read = readTask.GetAwaiter().GetResult();
                    if (read <= 0)
                        break;

                    for (int i = 0; i < read; i++)
                    {
                        byte b = buffer[i];
                        if (b == (byte)'\n')
                        {
                            string line = Encoding.UTF8.GetString(lineBytes.GetBuffer(), 0,
                                (int)lineBytes.Length);
                            lineBytes.SetLength(0);
                            if (line.Length > 0 && line[line.Length - 1] == '\r')
                                line = line.Substring(0, line.Length - 1);
                            if (line.Length == 0)
                                continue;
                            if (!HandleClientLine(connection, line))
                                return;
                        }
                        else
                        {
                            if (lineBytes.Length > (long)DevConsoleProtocol.MaxLineLength * 4)
                                throw new InvalidDataException("line exceeds maximum length");
                            lineBytes.WriteByte(b);
                        }
                    }
                }
            }
            catch
            {
                // Malformed/oversized line or disconnect: close only this client.
            }
            finally
            {
                connection.Close();
            }
        }

        private bool HandleClientLine(Connection connection, string line)
        {
            DevConsoleClientMessage message;
            string error;
            if (!DevConsoleProtocol.TryDecodeClientMessage(line, out message, out error))
            {
                if (message != null && !string.IsNullOrEmpty(message.Type))
                {
                    Diagnostics.Once("devconsole-unknown-message-" + message.Type, LogLevel.Warn,
                        "[DevConsole] ignoring unknown client message type '" +
                        DevConsoleProtocol.Truncate(message.Type, 64) + "'");
                    return true;
                }

                Diagnostics.Once("devconsole-bad-client-line-" + (error ?? "?"), LogLevel.Warn,
                    "[DevConsole] rejecting malformed client line: " + (error ?? "unknown error"));
                return false;
            }

            if (string.Equals(message.Type, "ping", StringComparison.Ordinal))
            {
                _pongs.Enqueue(message.Id ?? string.Empty);
                return true;
            }

            if (string.Equals(message.Type, "command", StringComparison.Ordinal))
            {
                var request = new DevConsoleCommandRequest
                {
                    Id = message.Id,
                    Name = message.Name,
                    Args = message.Args ?? new string[0],
                    Confirmed = message.Confirmed,
                    EnqueuedTicks = Stopwatch.GetTimestamp(),
                    IsRemote = connection != null && connection.Remote,
                    RemotePolicy = connection != null ? connection.RemotePolicy : DevConsoleRemotePolicy.Observe
                };

                if (!_queue.TryEnqueueCommand(request))
                {
                    _queue.EnqueueResult(new DevConsoleCommandResponse
                    {
                        Id = request.Id,
                        Ok = false,
                        Lines = new string[0],
                        Error = "command queue is full",
                        DurationMs = 0
                    });
                }
            }

            return true;
        }

        #endregion
    }

    /// <summary>
    /// Background line reader used by the autotest probe (and by tests): ReadLineAsync
    /// cannot be cancelled on .NET Framework, so a timed read would leave a pending task
    /// that steals the next line. A dedicated pump thread plus a queue keeps every line.
    /// </summary>
    internal sealed class DevConsolePipeLinePump : IDisposable
    {
        private readonly StreamReader _reader;
        private readonly ConcurrentQueue<string> _lines = new ConcurrentQueue<string>();
        private readonly AutoResetEvent _signal = new AutoResetEvent(false);
        private readonly Thread _thread;
        private volatile bool _stopped;

        public DevConsolePipeLinePump(StreamReader reader)
        {
            _reader = reader;
            _thread = new Thread(Loop)
            {
                IsBackground = true,
                Name = "GTABridge.DevConsole.PipePump"
            };
            _thread.Start();
        }

        private void Loop()
        {
            try
            {
                while (!_stopped)
                {
                    string line = _reader.ReadLine();
                    if (line == null)
                        break;
                    _lines.Enqueue(line);
                    _signal.Set();
                }
            }
            catch { }
            finally
            {
                try { _signal.Set(); } catch { }
            }
        }

        public bool TryRead(int timeoutMs, out string line)
        {
            Stopwatch watch = Stopwatch.StartNew();
            while (true)
            {
                if (_lines.TryDequeue(out line))
                    return true;
                if (_stopped || watch.ElapsedMilliseconds >= timeoutMs)
                {
                    line = null;
                    return false;
                }
                int remaining = timeoutMs - (int)watch.ElapsedMilliseconds;
                _signal.WaitOne(remaining > 50 ? 50 : Math.Max(1, remaining));
            }
        }

        public bool TryReadUntil(Func<string, bool> predicate, int timeoutMs, out string match)
        {
            Stopwatch watch = Stopwatch.StartNew();
            match = null;
            while (watch.ElapsedMilliseconds < timeoutMs)
            {
                string line;
                if (!TryRead(200, out line))
                    continue;
                if (line != null && predicate(line))
                {
                    match = line;
                    return true;
                }
            }
            return false;
        }

        public void Dispose()
        {
            _stopped = true;
            try { _signal.Set(); } catch { }
            try { _signal.Dispose(); } catch { }
        }
    }

    /// <summary>
    /// Process-wide lifecycle of the DevConsole host: parses the GTABRIDGE_* switches,
    /// starts the host in <see cref="Main"/>, connects game events, launches the optional
    /// external viewer and tears down cleanly on process exit.
    /// </summary>
    internal static class DevConsoleRuntime
    {
        private static readonly object Sync = new object();
        private static DevConsoleHost _active;
        private static DevConsoleHostOptions _activeOptions;
        private static string _mode = "auto";
        private static bool _handlersAttached;
        private static bool _processExitAttached;
        private static bool _viewerLaunchAttempted;

        public static DevConsoleHost Active
        {
            get { lock (Sync) return _active; }
        }

        public static string Mode
        {
            get { lock (Sync) return _mode; }
        }

        private static string GetEnvironment(string name)
        {
            try { return Environment.GetEnvironmentVariable(name); }
            catch { return null; }
        }

        private static string NormalizeMode(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "auto";
            switch (value.Trim().ToLowerInvariant())
            {
                case "internal": return "internal";
                case "external": return "external";
                case "auto": return "auto";
                case "off": return "off";
                default: return "auto";
            }
        }

        /// <summary>
        /// Called from <see cref="Main"/> after the console exists. Never throws and never
        /// blocks the game thread on the pipe or viewer.
        /// </summary>
        public static void Start(string pluginDirectory)
        {
            try
            {
                lock (Sync)
                {
                    if (_active != null)
                        return;

                    _mode = NormalizeMode(GetEnvironment("GTABRIDGE_CONSOLE_HOST"));
                    if (string.Equals(_mode, "off", StringComparison.Ordinal))
                    {
                        Diagnostics.Debug("[DevConsole] disabled (GTABRIDGE_CONSOLE_HOST=off)");
                        return;
                    }

                    bool stateEnabled = !IsFalse(GetEnvironment("GTABRIDGE_DEVCONSOLE_STATE"));
                    bool autotest = IsTrue(GetEnvironment("GTABRIDGE_DEVCONSOLE_AUTOTEST"));
                    bool evalEnabled = IsTrue(GetEnvironment("GTABRIDGE_DEVCONSOLE_EVAL"));
                    string remoteWarning;
                    DevConsoleRemoteConfig remote = DevConsoleRemote.FromEnvironment(GetEnvironment,
                        out remoteWarning);
                    if (!string.IsNullOrEmpty(remoteWarning))
                        Diagnostics.Warn("[DevConsole] " + remoteWarning);

                    var options = new DevConsoleHostOptions
                    {
                        CollectState = stateEnabled,
                        EvalEnabled = evalEnabled,
                        StateHz = DevConsoleProtocol.DefaultStateHz,
                        GameVersion = "VC 1.0 EN",
                        SessionId = Guid.NewGuid().ToString("N").Substring(0, 8),
                        PluginDirectory = pluginDirectory,
                        Autotest = autotest,
                        Remote = remote
                    };

                    var host = new DevConsoleHost(options);
                    _active = host;
                    _activeOptions = options;

                    EnsureProcessHandlers();
                    EnsureGameHandlers();
                    DevConsoleCommandRegistry.EnsureBuiltins();
                    host.Start();

                    if (evalEnabled)
                    {
                        Diagnostics.Warn("[DevConsole] eval enabled (opt-in): C# expressions compile " +
                            "out of process and run on the game thread with your user privileges; " +
                            "keep GTABRIDGE_DEVCONSOLE_EVAL unset for normal use");
                    }

                    string viewer = null;
                    string launchFailure = null;
                    bool launchRequested = string.Equals(_mode, "auto", StringComparison.Ordinal) ||
                        string.Equals(_mode, "external", StringComparison.Ordinal);
                    if (launchRequested)
                    {
                        viewer = ResolveViewerPath(pluginDirectory);
                        if (viewer != null)
                        {
                            if (!_viewerLaunchAttempted)
                            {
                                _viewerLaunchAttempted = true;
                                if (LaunchViewer(viewer, options.PipeName, out launchFailure))
                                {
                                    Diagnostics.Info("[DevConsole] host started pipe=" + options.PipeName +
                                        " mode=" + _mode + " viewer=launched (" + viewer + ")");
                                }
                                else
                                {
                                    Diagnostics.Warn("[DevConsole] could not launch viewer '" + viewer +
                                        "': " + launchFailure + " (internal console remains available)");
                                }
                            }
                        }
                        else
                        {
                            if (string.Equals(_mode, "external", StringComparison.Ordinal))
                                Diagnostics.Once("devconsole-viewer-missing", LogLevel.Warn,
                                    "[DevConsole] GTABRIDGE_CONSOLE_HOST=external but GTABridge.DevConsole.exe was not found; " +
                                    "using the internal console.");
                            Diagnostics.Info("[DevConsole] host started pipe=" + options.PipeName +
                                " mode=" + _mode + " viewer=not-installed");
                        }
                    }
                    else
                    {
                        Diagnostics.Info("[DevConsole] host started pipe=" + options.PipeName +
                            " mode=" + _mode + " viewer=manual");
                    }

                    if (autotest)
                    {
                        Thread auto = new Thread(AutoTestThread)
                        {
                            IsBackground = true,
                            Name = "GTABridge.DevConsole.AutoTest"
                        };
                        auto.Start();
                    }
                }
            }
            catch (Exception ex)
            {
                try
                {
                    Diagnostics.Once("devconsole-start-failed", LogLevel.Warn,
                        "[DevConsole] host could not start: " + ex.Message);
                }
                catch { }
            }
        }

        public static void Stop()
        {
            DevConsoleHost host;
            lock (Sync)
            {
                host = _active;
                _active = null;
                _activeOptions = null;
            }
            if (host != null)
            {
                try { host.Stop(); } catch { }
            }
        }

        private static void EnsureProcessHandlers()
        {
            if (_processExitAttached)
                return;
            _processExitAttached = true;
            try
            {
                AppDomain.CurrentDomain.ProcessExit += delegate { Stop(); };
                AppDomain.CurrentDomain.DomainUnload += delegate { Stop(); };
            }
            catch { }
        }

        private static void EnsureGameHandlers()
        {
            if (_handlersAttached)
                return;
            _handlersAttached = true;
            try
            {
                GameEvents.GameProcess += OnGameProcess;
                GameEvents.InitGame += OnInitGame;
                GameEvents.RestartGame += OnRestartGame;
                GameEvents.MissionStart += OnMissionStart;
                GameEvents.MissionEnd += OnMissionEnd;
                GameEvents.Wasted += OnWasted;
                GameEvents.Busted += OnBusted;
                GameEvents.ExitGame += OnExitGame;
            }
            catch { }
        }

        private static void OnGameProcess()
        {
            DevConsoleHost host = _active;
            if (host != null)
                host.Tick();
        }

        private static void OnEvent(string kind, string payloadJson)
        {
            DevConsoleHost host = _active;
            if (host != null)
                host.OnEvent(kind, "GTABridge", payloadJson);
        }

        private static void OnInitGame() { OnEvent("newGame", null); }
        private static void OnRestartGame() { OnEvent("load", null); }
        private static void OnMissionStart() { OnEvent("missionStart", null); }
        private static void OnMissionEnd() { OnEvent("missionEnd", null); }
        private static void OnWasted() { OnEvent("wasted", null); }
        private static void OnBusted() { OnEvent("busted", null); }
        private static void OnExitGame() { OnEvent("sessionEnd", null); }

        /// <summary>Entry point used by <see cref="Diagnostics"/> on every written log line.</summary>
        public static void OnLog(LogLevel level, string time, string prefix, string message)
        {
            DevConsoleHost host = _active;
            if (host == null)
                return;

            string source = string.Empty;
            if (!string.IsNullOrEmpty(prefix))
            {
                string trimmed = prefix.Trim();
                if (trimmed.Length >= 2 && trimmed[0] == '[' && trimmed[trimmed.Length - 1] == ']')
                    source = trimmed.Substring(1, trimmed.Length - 2);
                else
                    source = trimmed;
            }

            host.OnLog(level, time, source, message);
        }

        public static void PublishMetric(string key, double value, string unit)
        {
            DevConsoleHost host = _active;
            if (host != null)
                host.PublishMetric(key, value, unit);
        }

        public static void PublishMetric(string key, string value, string unit)
        {
            DevConsoleHost host = _active;
            if (host != null)
                host.PublishMetric(key, value, unit);
        }

        public static void PublishMetric(string key, bool value, string unit)
        {
            DevConsoleHost host = _active;
            if (host != null)
                host.PublishMetric(key, value, unit);
        }

        public static void Event(string kind, string source, string payloadJson)
        {
            DevConsoleHost host = _active;
            if (host != null)
                host.OnEvent(kind, source, payloadJson);
        }

        internal static string[] GetMetricsLines()
        {
            DevConsoleHost host = _active;
            return host != null ? host.GetMetricsLines() : new string[0];
        }

        internal static string WriteSnapshot(string path, out string error)
        {
            error = null;
            DevConsoleHost host = _active;
            if (host == null)
            {
                error = "DevConsole host is not running";
                return null;
            }
            try
            {
                return host.WriteSnapshot(path);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return null;
            }
        }

        private static bool IsTrue(string value)
        {
            if (string.IsNullOrEmpty(value))
                return false;
            string v = value.Trim();
            return v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                   v.Equals("yes", StringComparison.OrdinalIgnoreCase) ||
                   v.Equals("on", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsFalse(string value)
        {
            if (string.IsNullOrEmpty(value))
                return false;
            string v = value.Trim();
            return v == "0" || v.Equals("false", StringComparison.OrdinalIgnoreCase) ||
                   v.Equals("no", StringComparison.OrdinalIgnoreCase) ||
                   v.Equals("off", StringComparison.OrdinalIgnoreCase);
        }

        private static string ResolveViewerPath(string pluginDirectory)
        {
            string explicitPath = GetEnvironment("GTABRIDGE_DEVCONSOLE_PATH");
            if (!string.IsNullOrEmpty(explicitPath))
            {
                string trimmed = explicitPath.Trim().Trim('"');
                if (File.Exists(trimmed))
                    return trimmed;
                Diagnostics.Once("devconsole-viewer-path-missing", LogLevel.Warn,
                    "[DevConsole] GTABRIDGE_DEVCONSOLE_PATH does not exist: " + trimmed);
                return null;
            }

            if (string.IsNullOrEmpty(pluginDirectory))
                return null;

            try
            {
                string first = Path.Combine(pluginDirectory, "DevConsole", "GTABridge.DevConsole.exe");
                if (File.Exists(first))
                    return first;

                DirectoryInfo parent = Directory.GetParent(pluginDirectory);
                if (parent != null)
                {
                    string second = Path.Combine(parent.FullName, "DevConsole", "GTABridge.DevConsole.exe");
                    if (File.Exists(second))
                        return second;

                    string third = Path.Combine(parent.FullName, "GTABridge.DevConsole.exe");
                    if (File.Exists(third))
                        return third;
                }
            }
            catch { }

            return null;
        }

        private static bool LaunchViewer(string path, string pipeName, out string failure)
        {
            failure = null;
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = path,
                    Arguments = "--pipe \"" + pipeName + "\"",
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(path)
                };
                Process.Start(startInfo);
                return true;
            }
            catch (Exception ex)
            {
                failure = ex.Message;
                return false;
            }
        }

        #region Auto-test probe

        private static void AutoTestThread()
        {
            try
            {
                Thread.Sleep(1500);
                DevConsoleHost host = _active;
                if (host == null)
                    return;

                var wait = Stopwatch.StartNew();
                bool announced = false;
                string detail = "no probe yet";
                while (host.IsRunning && wait.ElapsedMilliseconds < 180000)
                {
                    if (!announced && wait.ElapsedMilliseconds > 5000)
                    {
                        announced = true;
                        Diagnostics.Info("[DevConsole] autotest waiting for a game in progress");
                    }

                    bool retryable;
                    if (RunAutoTest(host.PipeName, out detail, out retryable))
                    {
                        Diagnostics.Info("[DevConsole] autotest PASS " + detail);
                        return;
                    }
                    if (!retryable)
                    {
                        Diagnostics.Warn("[DevConsole] autotest FAIL " + detail);
                        return;
                    }
                    Thread.Sleep(1000);
                }

                if (host.IsRunning)
                    Diagnostics.Warn("[DevConsole] autotest FAIL no running game after 180 s (" + detail + ")");
            }
            catch (Exception ex)
            {
                try { Diagnostics.Warn("[DevConsole] autotest FAIL " + ex.Message); }
                catch { }
            }
        }

        private static bool RunAutoTest(string pipeName, out string detail, out bool retryable)
        {
            detail = string.Empty;
            retryable = true;

            // Connect, verify hello + replay + command + metric/state, disconnect, reconnect.
            string firstDetail;
            if (!RunAutoTestClient(pipeName, "first", out firstDetail))
            {
                detail = firstDetail;
                return false;
            }

            try { DevConsole.PublishMetric("devconsole/autotest", 1.0, null); } catch { }
            string secondDetail;
            if (!RunAutoTestClient(pipeName, "reconnect", out secondDetail))
            {
                detail = secondDetail;
                return false;
            }

            retryable = false;
            detail = "protocol=1 " + firstDetail + " " + secondDetail;
            return true;
        }

        private sealed class AutoCommandCase
        {
            public string Name;
            public string[] Args;
            public bool Confirmed;
            public bool ExpectOk = true;
            public string ExpectedErrorFragment;
        }

        private static bool RunAutoTestCommands(StreamWriter writer, DevConsolePipeLinePump pump,
            out int commandsRun, out string failure)
        {
            commandsRun = 0;
            failure = null;

            var sequence = new[]
            {
                new AutoCommandCase { Name = "help" },
                new AutoCommandCase { Name = "plugins" },
                new AutoCommandCase { Name = "player" },
                new AutoCommandCase { Name = "inspect", Args = new[] { "player" } },
                new AutoCommandCase { Name = "inspect", Args = new[] { "nearest", "ped" } },
                new AutoCommandCase { Name = "inspect", Args = new[] { "nearest", "car" } },
                new AutoCommandCase { Name = "inspect", Args = new[] { "nearest", "object" } },
                new AutoCommandCase { Name = "env" },
                new AutoCommandCase { Name = "hooks" },
                new AutoCommandCase { Name = "metrics" },
                new AutoCommandCase { Name = "log", Args = new[] { "tail", "5" } },
                new AutoCommandCase { Name = "snapshot", Args = new[] { "devconsole-selftest.txt" } },
                new AutoCommandCase { Name = "tp", Args = new[] { "1", "2", "3" }, Confirmed = false,
                    ExpectOk = false, ExpectedErrorFragment = "confirmed=true" },
                new AutoCommandCase { Name = "spawn", Args = new[] { "admiral" }, Confirmed = false,
                    ExpectOk = false, ExpectedErrorFragment = "confirmed=true" }
            };

            for (int i = 0; i < sequence.Length; i++)
            {
                AutoCommandCase test = sequence[i];
                string id = "auto-first-" + i.ToString(CultureInfo.InvariantCulture);
                writer.WriteLine(DevConsoleProtocol.EncodeClientCommand(id, test.Name,
                    test.Args ?? new string[0], test.Confirmed));

                string resultLine = null;
                var watch = Stopwatch.StartNew();
                while (watch.ElapsedMilliseconds < 4000)
                {
                    string line;
                    if (!pump.TryRead(100, out line))
                        continue;
                    if (line.IndexOf("\"type\":\"commandResult\"", StringComparison.Ordinal) >= 0 &&
                        line.IndexOf("\"id\":\"" + id + "\"", StringComparison.Ordinal) >= 0)
                    {
                        resultLine = line;
                        break;
                    }
                }
                if (resultLine == null)
                {
                    failure = "command " + test.Name + " result timeout";
                    return false;
                }
                bool ok = resultLine.IndexOf("\"ok\":true", StringComparison.Ordinal) >= 0;
                if (ok != test.ExpectOk)
                {
                    failure = "command " + test.Name + " unexpected result: " + resultLine;
                    return false;
                }
                if (!test.ExpectOk && !string.IsNullOrEmpty(test.ExpectedErrorFragment) &&
                    resultLine.IndexOf(test.ExpectedErrorFragment, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    failure = "command " + test.Name + " missing error fragment: " + resultLine;
                    return false;
                }
                commandsRun++;
            }
            return true;
        }

        private static bool RunAutoTestClient(string pipeName, string label, out string detail)
        {
            detail = "client=" + label + " failed: unknown";
            string pipeShort = pipeName;
            if (pipeShort.StartsWith(DevConsoleProtocol.PipePrefix, StringComparison.OrdinalIgnoreCase))
                pipeShort = pipeShort.Substring(DevConsoleProtocol.PipePrefix.Length);

            var client = new NamedPipeClientStream(".", pipeShort, PipeDirection.InOut, PipeOptions.Asynchronous);
            try
            {
                try
                {
                    client.Connect(3000);
                }
                catch (Exception ex)
                {
                    detail = "client=" + label + " connect failed: " + ex.Message;
                    return false;
                }

                var reader = new StreamReader(client, new UTF8Encoding(false), false, 4096, true);
                var writer = new StreamWriter(client, new UTF8Encoding(false), 4096, true)
                {
                    AutoFlush = true,
                    NewLine = "\n"
                };
                var pump = new DevConsolePipeLinePump(reader);

                string hello;
                pump.TryRead(2000, out hello);
                if (hello == null || hello.IndexOf("\"type\":\"hello\"", StringComparison.Ordinal) < 0 ||
                    hello.IndexOf("\"protocol\":1", StringComparison.Ordinal) < 0)
                {
                    detail = "client=" + label + " hello missing or invalid: " + (hello ?? "(timeout)");
                    pump.Dispose();
                    return false;
                }

                string commandId = "auto-" + label;
                writer.WriteLine("{\"type\":\"command\",\"id\":\"" + commandId +
                    "\",\"name\":\"ping\",\"args\":[]}");

                string commandResult = null;
                string metricSeen = "no";
                bool sawPong = false;
                var commandWatch = Stopwatch.StartNew();
                while (commandWatch.ElapsedMilliseconds < 4000)
                {
                    string line;
                    if (!pump.TryRead(100, out line))
                        continue;
                    if (line.IndexOf("\"type\":\"metric\"", StringComparison.Ordinal) >= 0 &&
                        line.IndexOf("devconsole", StringComparison.Ordinal) >= 0)
                        metricSeen = "yes";
                    if (line.IndexOf("\"type\":\"commandResult\"", StringComparison.Ordinal) >= 0 &&
                        line.IndexOf("\"id\":\"" + commandId + "\"", StringComparison.Ordinal) >= 0)
                    {
                        commandResult = line;
                        sawPong = true;
                        break;
                    }
                }
                if (!sawPong)
                {
                    detail = "client=" + label + " commandResult timeout";
                    pump.Dispose();
                    return false;
                }
                if (commandResult.IndexOf("\"ok\":true", StringComparison.Ordinal) < 0)
                {
                    detail = "client=" + label + " command failed: " + commandResult;
                    pump.Dispose();
                    return false;
                }

                string detailFromCommands = null;
                if (string.Equals(label, "first", StringComparison.Ordinal))
                {
                    string commandFailure;
                    int commandsRun;
                    if (!RunAutoTestCommands(writer, pump, out commandsRun, out commandFailure))
                    {
                        detail = "client=" + label + " " + commandFailure;
                        pump.Dispose();
                        return false;
                    }
                    detailFromCommands = "commands=" + commandsRun.ToString(CultureInfo.InvariantCulture);
                }

                // Give the writer a moment to flush a state snapshot and dirty metric.
                string stateSeen = "no";
                string runningSeen = "no";
                var wait = Stopwatch.StartNew();
                while (wait.ElapsedMilliseconds < 2000 && (stateSeen == "no" || metricSeen == "no"))
                {
                    string line;
                    if (!pump.TryRead(100, out line))
                        continue;
                    if (line.IndexOf("\"type\":\"state\"", StringComparison.Ordinal) >= 0)
                    {
                        stateSeen = "yes";
                        if (line.IndexOf("\"gameState\":\"Running\"", StringComparison.Ordinal) >= 0)
                            runningSeen = "yes";
                    }
                    if (line.IndexOf("\"type\":\"metric\"", StringComparison.Ordinal) >= 0 &&
                        line.IndexOf("devconsole", StringComparison.Ordinal) >= 0)
                        metricSeen = "yes";
                }
                pump.Dispose();

                try { client.Dispose(); } catch { }

                if (stateSeen != "yes")
                {
                    detail = "client=" + label + " state timeout";
                    return false;
                }
                if (runningSeen != "yes")
                {
                    detail = "client=" + label + " waiting for Running state";
                    return false;
                }

                detail = "client=" + label + " hello+command+state+metric(" + metricSeen + ")" +
                    (string.Equals(label, "first", StringComparison.Ordinal) &&
                     !string.IsNullOrEmpty(detailFromCommands) ? " " + detailFromCommands : string.Empty);
                return true;
            }
            catch (Exception ex)
            {
                detail = "client=" + label + " error: " + ex.Message;
                try { client.Dispose(); } catch { }
                return false;
            }
        }

        #endregion
    }

    /// <summary>
    /// Public developer API for plugins and hot-reloaded scripts. C# 7.3 / net48 safe and
    /// backed only by BCL types. All methods are safe to call from any thread; commands run
    /// on the game thread when sent by the external DevConsole.
    /// </summary>
    public static class DevConsole
    {
        /// <summary>Publishes a numeric metric (<c>"mod/key"</c>); latest value wins.</summary>
        public static void PublishMetric(string key, double value, string unit = null)
        {
            DevConsoleRuntime.PublishMetric(key, value, unit);
        }

        /// <summary>Publishes a text metric (<c>"mod/key"</c>); latest value wins.</summary>
        public static void PublishMetric(string key, string value, string unit = null)
        {
            DevConsoleRuntime.PublishMetric(key, value, unit);
        }

        /// <summary>Publishes a boolean metric (<c>"mod/key"</c>); latest value wins.</summary>
        public static void PublishMetric(string key, bool value)
        {
            DevConsoleRuntime.PublishMetric(key, value, null);
        }

        /// <summary>
        /// Registers a command callable from the DevConsole. The handler runs on the game
        /// thread and must return the lines to show (or throw for an error response).
        /// </summary>
        public static bool RegisterCommand(string scope, string name, string summary,
            Func<string[], string> handler)
        {
            string error;
            bool ok = DevConsoleCommandRegistry.Register(new DevConsoleCommandDefinition
            {
                Scope = scope,
                Name = name,
                Summary = summary,
                Handler = handler
            }, out error);
            if (!ok)
            {
                try { Diagnostics.Warn("[DevConsole] RegisterCommand(" + (scope ?? string.Empty) + "." +
                    (name ?? "?") + "): " + error); } catch { }
            }
            return ok;
        }

        /// <summary>Registers a command without a scope prefix.</summary>
        public static bool RegisterCommand(string name, string summary, Func<string[], string> handler)
        {
            return RegisterCommand(string.Empty, name, summary, handler);
        }

        /// <summary>Emits a structured domain event visible in the DevConsole Events feed.</summary>
        public static void Event(string kind, string payloadJson = null)
        {
            DevConsoleRuntime.Event(kind, Diagnostics.PluginContext ?? "GTABridge", payloadJson);
        }

        /// <summary>
        /// Registers a read-only panel shown in the viewer's Paneles section. The renderer
        /// runs on the game thread when the ~4 Hz state snapshot is collected: keep it cheap,
        /// return lines separated by '\n' (max 40 lines, 200 characters each) and do not block.
        /// Call it once in the plugin constructor (not as a static PluginInit: that hook belongs
        /// to the VCPlugin base type); duplicate or invalid names return false and log a warning.
        /// </summary>
        public static bool RegisterPanel(string scope, string name, string title, Func<string> content)
        {
            string error;
            bool ok = DevConsolePanelRegistry.Register(new DevConsolePanelDefinition
            {
                Scope = scope,
                Name = name,
                Title = title,
                Content = content
            }, out error);
            if (!ok)
            {
                Diagnostics.Warn("[DevConsole] RegisterPanel(" + (scope ?? string.Empty) + "." +
                    (name ?? string.Empty) + ") failed: " + (error ?? "unknown error"));
            }
            return ok;
        }

        /// <summary>Registers a read-only panel without a scope prefix.</summary>
        public static bool RegisterPanel(string name, string title, Func<string> content)
        {
            return RegisterPanel(string.Empty, name, title, content);
        }

        /// <summary>
        /// Publishes an artifact link (screenshot, crash artifact, file) shown in the viewer's
        /// Artefactos section and timeline exports. Publishing the same scope/name replaces the
        /// path (latest screenshot wins); at most 32 artifacts per session. <paramref name="path"/>
        /// must be an absolute path (max 512 chars), <paramref name="kind"/> letters/digits/_/-
        /// (e.g. screenshot, crash, file) and <paramref name="label"/> optional (defaults to name).
        /// The viewer only opens allow-listed files/folders and never executes published paths.
        /// </summary>
        public static bool PublishArtifact(string scope, string name, string kind, string label, string path)
        {
            string error;
            bool ok = DevConsoleArtifactRegistry.Publish(new DevConsoleArtifactDefinition
            {
                Scope = scope,
                Name = name,
                Kind = kind,
                Label = label,
                Path = path
            }, out error);
            if (!ok)
            {
                Diagnostics.Warn("[DevConsole] PublishArtifact(" + (scope ?? string.Empty) + "." +
                    (name ?? string.Empty) + ") failed: " + (error ?? "unknown error"));
            }
            return ok;
        }

        /// <summary>Publishes an artifact link without a scope prefix.</summary>
        public static bool PublishArtifact(string name, string kind, string label, string path)
        {
            return PublishArtifact(string.Empty, name, kind, label, path);
        }

        /// <summary>Full named-pipe path of the running host, or the default for this pid.</summary>
        public static string PipeName
        {
            get
            {
                DevConsoleHost host = DevConsoleRuntime.Active;
                if (host != null)
                    return @"\\.\pipe\" + host.PipeName;
                return DevConsoleProtocol.PipeNameFor(Process.GetCurrentProcess().Id);
            }
        }
    }
}
