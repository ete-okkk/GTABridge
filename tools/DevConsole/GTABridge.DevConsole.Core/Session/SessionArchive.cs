using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GTABridge.DevConsole.Core.Protocol;

namespace GTABridge.DevConsole.Core.Session
{
    /// <summary>
    /// Appends the raw NDJSON lines received from the game host to a session archive.
    /// Thread-safe: the pipe reader writes while the UI can read the counters and close it.
    /// </summary>
    public sealed class SessionRecorder : IDisposable
    {
        private readonly object _sync = new object();
        private StreamWriter _writer;
        private long _count;

        public SessionRecorder(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("archive path is required", nameof(path));

            FullPath = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(FullPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var stream = new FileStream(FullPath, FileMode.Create, FileAccess.Write, FileShare.Read);
            _writer = new StreamWriter(stream, new UTF8Encoding(false), 8192)
            {
                AutoFlush = true,
                NewLine = "\n"
            };
        }

        public string FullPath { get; private set; }
        public string LastError { get; private set; }

        public long Count
        {
            get { lock (_sync) return _count; }
        }

        public bool TryWrite(string rawLine, out string error)
        {
            error = null;
            if (rawLine == null)
                return true;

            string line = rawLine.Replace("\r", string.Empty).Replace("\n", string.Empty);
            if (line.Length == 0)
                return true;

            lock (_sync)
            {
                if (_writer == null)
                {
                    error = "the session archive is closed";
                    return false;
                }

                try
                {
                    _writer.WriteLine(line);
                    _count++;
                    return true;
                }
                catch (Exception ex)
                {
                    LastError = ex.Message;
                    error = ex.Message;
                    try { _writer.Dispose(); } catch { }
                    _writer = null;
                    return false;
                }
            }
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_writer == null)
                    return;
                try { _writer.Dispose(); } catch { }
                _writer = null;
            }
        }
    }

    public sealed class SessionReplayResult
    {
        public int Lines { get; set; }
        public int Messages { get; set; }
        public int Warnings { get; set; }
        public int Logs { get; set; }
        public int Events { get; set; }
        public int States { get; set; }
        public int Metrics { get; set; }
        public int Other { get; set; }
    }

    /// <summary>
    /// Reads a recorded NDJSON session archive (as written by <see cref="SessionRecorder"/>)
    /// with the same parser the live pipe uses. Malformed or unknown lines are reported as
    /// warnings and skipped; a replay never sends anything to the game.
    /// </summary>
    public static class SessionArchive
    {
        public static SessionReplayResult ReplayFile(
            string path,
            Action<ProtocolMessage> onMessage,
            Action<string> onWarning,
            Func<bool> stop = null)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("archive path is required", nameof(path));

            string full = Path.GetFullPath(path);
            if (!File.Exists(full))
                throw new FileNotFoundException("session archive not found: " + full, full);

            var result = new SessionReplayResult();
            using (var stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream, new UTF8Encoding(false), false, 8192))
            {
                string line;
                int number = 0;
                while ((stop == null || !stop()) && (line = reader.ReadLine()) != null)
                {
                    number++;
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    result.Lines++;
                    ProtocolMessage message;
                    string error;
                    if (!DevConsoleParser.TryParse(line, out message, out error))
                    {
                        result.Warnings++;
                        if (onWarning != null)
                            onWarning("line " + number + " ignored: " + (error ?? "parse error"));
                        continue;
                    }

                    var unknown = message as UnknownMessage;
                    if (unknown != null)
                    {
                        result.Warnings++;
                        if (onWarning != null)
                            onWarning("line " + number + " unknown message type ignored: " + unknown.TypeName);
                        continue;
                    }

                    result.Messages++;
                    if (message is LogMessage) result.Logs++;
                    else if (message is EventMessage) result.Events++;
                    else if (message is StateMessage) result.States++;
                    else if (message is MetricMessage) result.Metrics++;
                    else result.Other++;

                    if (onMessage != null)
                        onMessage(message);
                }
            }
            return result;
        }

        public static IReadOnlyList<ProtocolMessage> LoadMessages(string path, out string[] warnings)
        {
            var messages = new List<ProtocolMessage>();
            var problems = new List<string>();
            ReplayFile(path, messages.Add, problems.Add);
            warnings = problems.ToArray();
            return messages;
        }
    }
}
