using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using GTABridge.DevConsole.Core.Protocol;

namespace GTABridge.DevConsole.Core.Client
{
    public enum ConnectionState
    {
        Disconnected,
        Connecting,
        Connected,
        ProtocolMismatch,
        AuthFailed,
        Stopped
    }

    /// <summary>
    /// Named-pipe client of the running game host. The background reader reconnects with
    /// backoff when the game closes the pipe or is not started yet; the UI only sends
    /// commands and receives parsed messages through events.
    /// </summary>
    public sealed class DevConsoleClient : IDisposable
    {
        private readonly IDevConsoleTransport _transport;
        private readonly int _connectTimeoutMs;
        private readonly int _maxReconnectDelayMs;

        private readonly object _writeSync = new object();
        private readonly ManualResetEventSlim _stopEvent = new ManualResetEventSlim(false);
        private StreamWriter _writer;
        private Stream _stream;
        private Thread _thread;
        private volatile bool _stop;
        private int _state;
        private int _nextCommandId;
        private int _nextPingId;
        private bool _everConnected;
        private int _reconnectCount;
        private long _lastSeq;
        private int _gapCount;
        private volatile string _lastError;
        private HelloMessage _hello;
        private readonly HashSet<string> _warnedUnknown = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public event Action<ProtocolMessage> MessageReceived;
        public event Action<CommandResultMessage> CommandResultReceived;
        public event Action<ConnectionState, string> StateChanged;
        public event Action<string> ProtocolWarning;
        public event Action<long, long> SequenceGap;

        /// <summary>Every non-empty NDJSON line received from the game (for session recording).</summary>
        public event Action<string> WireLine;

        public DevConsoleClient(string pipeName, int connectTimeoutMs = 1500,
            int maxReconnectDelayMs = 5000)
            : this(new PipeDevConsoleTransport(pipeName), connectTimeoutMs, maxReconnectDelayMs)
        {
        }

        public DevConsoleClient(IDevConsoleTransport transport, int connectTimeoutMs = 1500,
            int maxReconnectDelayMs = 5000)
        {
            _transport = transport ?? throw new ArgumentNullException(nameof(transport));
            _connectTimeoutMs = connectTimeoutMs < 100 ? 100 : connectTimeoutMs;
            _maxReconnectDelayMs = maxReconnectDelayMs < 100 ? 100 : maxReconnectDelayMs;
        }

        public static string NormalizePipeName(string pipeName)
        {
            if (string.IsNullOrWhiteSpace(pipeName))
                throw new ArgumentException("pipe name is required", nameof(pipeName));
            string name = pipeName.Trim();
            if (name.StartsWith(@"\\.\pipe\", StringComparison.OrdinalIgnoreCase))
                return name.Substring(@"\\.\pipe\".Length);
            return name;
        }

        public string PipeName => _transport.Description;
        public string Description => _transport.Description;
        public HelloMessage Hello { get { lock (_writeSync) return _hello; } }
        public ConnectionState State { get { return (ConnectionState)_state; } }
        public bool IsConnected => State == ConnectionState.Connected;
        public string LastError => _lastError;
        public long LastSeq => Interlocked.Read(ref _lastSeq);
        public int GapCount => _gapCount;
        public int ReconnectCount => _reconnectCount;
        public int ParseErrorCount { get; private set; }

        public void Start()
        {
            if (_thread != null)
                return;
            _stop = false;
            _stopEvent.Reset();
            _thread = new Thread(ReaderLoop)
            {
                IsBackground = true,
                Name = "GTABridge.DevConsole.Client"
            };
            _thread.Start();
        }

        public void Stop()
        {
            _stop = true;
            _stopEvent.Set();
            CloseStream();
            Thread thread = _thread;
            _thread = null;
            if (thread != null && thread.IsAlive)
            {
                try { thread.Join(750); } catch { }
            }
            SetState(ConnectionState.Stopped, null);
        }

        public void Dispose()
        {
            Stop();
            try { _transport.Dispose(); } catch { }
            _stopEvent.Dispose();
        }

        public string SendCommand(string name, IReadOnlyList<string> args, bool confirmed = false)
        {
            string error;
            string id;
            if (!TrySendCommand(name, args, confirmed, out id, out error))
                throw new InvalidOperationException(error ?? "not connected");
            return id;
        }

        public bool TrySendCommand(string name, IReadOnlyList<string> args, bool confirmed,
            out string id, out string error)
        {
            error = null;
            id = "c" + Interlocked.Increment(ref _nextCommandId).ToString();
            if (!IsConnected)
            {
                error = "not connected to the game";
                return false;
            }

            string line = DevConsoleProtocol.EncodeCommand(id, name, args, confirmed);
            if (!TrySendLine(line, out error))
                return false;
            return true;
        }

        public string SendPing()
        {
            string id = "p" + Interlocked.Increment(ref _nextPingId).ToString();
            string error;
            TrySendLine(DevConsoleProtocol.EncodePing(id), out error);
            return id;
        }

        private bool TrySendLine(string line, out string error)
        {
            error = null;
            lock (_writeSync)
            {
                if (_writer == null || _stream == null)
                {
                    error = "not connected to the game";
                    return false;
                }
                try
                {
                    _writer.WriteLine(line);
                    return true;
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                    _lastError = ex.Message;
                    try { _stream.Dispose(); } catch { }
                    return false;
                }
            }
        }

        private void CloseStream()
        {
            lock (_writeSync)
            {
                StreamWriter writer = _writer;
                _writer = null;
                Stream stream = _stream;
                _stream = null;
                try { writer?.Dispose(); } catch { }
                try { stream?.Dispose(); } catch { }
            }
        }

        private void ReaderLoop()
        {
            int failures = 0;
            while (!_stop)
            {
                SetState(ConnectionState.Connecting, null);
                Stream stream = null;
                StreamReader reader = null;
                try
                {
                    bool fatal;
                    string connectError;
                    stream = _transport.Connect(_connectTimeoutMs, out fatal, out connectError);
                    if (stream == null)
                    {
                        if (fatal)
                        {
                            _lastError = connectError ?? "connection rejected";
                            SetState(ConnectionState.AuthFailed, _lastError);
                            return;
                        }
                        throw new IOException(connectError ?? "could not connect to the game");
                    }

                    lock (_writeSync)
                    {
                        _stream = stream;
                        _writer = new StreamWriter(stream, new UTF8Encoding(false), 4096, true)
                        {
                            AutoFlush = true,
                            NewLine = "\n"
                        };
                    }
                    reader = new StreamReader(stream, new UTF8Encoding(false), false, 4096, true);

                    string first = reader.ReadLine();
                    if (first == null)
                        throw new IOException("connection closed before hello");
                    Raise(() => WireLine?.Invoke(first));

                    ProtocolMessage helloMessage;
                    string parseError;
                    if (!DevConsoleParser.TryParse(first, out helloMessage, out parseError))
                        throw new InvalidDataException("invalid hello: " + parseError);
                    var hello = helloMessage as HelloMessage;
                    if (hello == null)
                        throw new InvalidDataException("expected hello, got " + helloMessage.Kind);

                    if (hello.Protocol != DevConsoleProtocol.Version)
                    {
                        _lastError = "protocol mismatch: game speaks v" + hello.Protocol +
                            ", viewer expects v" + DevConsoleProtocol.Version;
                        SetState(ConnectionState.ProtocolMismatch, _lastError);
                        CloseStream();
                        return;
                    }

                    bool sameSession = false;
                    lock (_writeSync)
                    {
                        sameSession = _hello != null &&
                            string.Equals(_hello.SessionId, hello.SessionId, StringComparison.Ordinal);
                        _hello = hello;
                    }
                    if (!sameSession)
                        Interlocked.Exchange(ref _lastSeq, 0);

                    failures = 0;
                    if (_everConnected)
                        Interlocked.Increment(ref _reconnectCount);
                    _everConnected = true;
                    SetState(ConnectionState.Connected, null);
                    HandleMessage(hello);

                    string line;
                    while (!_stop && (line = reader.ReadLine()) != null)
                    {
                        if (line.Length > 0)
                            Raise(() => WireLine?.Invoke(line));
                        ProtocolMessage message;
                        string error;
                        if (!DevConsoleParser.TryParse(line, out message, out error))
                        {
                            ParseErrorCount++;
                            RaiseProtocolWarning("line ignored: " + (error ?? "parse error"));
                            continue;
                        }
                        HandleMessage(message);
                    }

                    if (!_stop)
                    {
                        _lastError = "connection closed";
                        SetState(ConnectionState.Disconnected, _lastError);
                    }
                }
                catch (Exception ex)
                {
                    if (!_stop)
                    {
                        _lastError = ex.Message;
                        SetState(ConnectionState.Disconnected, ex.Message);
                    }
                }
                finally
                {
                    try { reader?.Dispose(); } catch { }
                    CloseStream();
                }

                if (_stop)
                    break;

                failures++;
                int delay = 300;
                for (int i = 1; i < failures && delay < _maxReconnectDelayMs; i++)
                    delay *= 2;
                if (delay > _maxReconnectDelayMs)
                    delay = _maxReconnectDelayMs;
                if (_stopEvent.Wait(delay))
                    break;
            }

            if (_stop)
                SetState(ConnectionState.Stopped, null);
        }

        private void HandleMessage(ProtocolMessage message)
        {
            if (message == null)
                return;

            if (message.HasSequence)
            {
                long previous = Interlocked.Read(ref _lastSeq);
                if (previous > 0 && message.Seq > previous + 1)
                {
                    Interlocked.Increment(ref _gapCount);
                    Raise(() => SequenceGap?.Invoke(previous, message.Seq));
                }
                if (message.Seq > previous)
                    Interlocked.Exchange(ref _lastSeq, message.Seq);
            }

            if (message is UnknownMessage unknown)
            {
                bool first;
                lock (_warnedUnknown)
                    first = _warnedUnknown.Add(unknown.TypeName ?? string.Empty);
                if (first)
                    RaiseProtocolWarning("unknown message type ignored: " + unknown.TypeName);
                return;
            }

            if (message is CommandResultMessage result)
                Raise(() => CommandResultReceived?.Invoke(result));

            Raise(() => MessageReceived?.Invoke(message));
        }

        private void SetState(ConnectionState newState, string error)
        {
            int value = (int)newState;
            int previous = Interlocked.Exchange(ref _state, value);
            if (previous != value || error != null)
                Raise(() => StateChanged?.Invoke(newState, error));
        }

        private void RaiseProtocolWarning(string text)
        {
            Raise(() => ProtocolWarning?.Invoke(text));
        }

        private static void Raise(Action action)
        {
            try { action(); }
            catch { }
        }
    }
}
