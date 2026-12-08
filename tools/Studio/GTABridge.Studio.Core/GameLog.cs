using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace GTABridge.Studio.Core
{
    public enum LogLineKind
    {
        Normal,
        Header,
        Loaded,
        Warning,
        Error
    }

    /// <summary>Log line classification to highlight them in the Game tab.</summary>
    public static class GameLogLines
    {
        private static readonly Regex AccessViolation = new Regex(
            @"0xC0000005|access violation|EXCEPTION_ACCESS_VIOLATION|\bAV\b",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        public static LogLineKind Classify(string line)
        {
            if (string.IsNullOrEmpty(line))
                return LogLineKind.Normal;

            if (line.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) >= 0
                || line.IndexOf("Unhandled Exception", StringComparison.OrdinalIgnoreCase) >= 0
                || AccessViolation.IsMatch(line))
            {
                return LogLineKind.Error;
            }

            if (line.IndexOf(" WARN ", StringComparison.OrdinalIgnoreCase) >= 0
                || line.IndexOf("aviso:", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return LogLineKind.Warning;
            }

            if (line.IndexOf("loaded ", StringComparison.OrdinalIgnoreCase) >= 0)
                return LogLineKind.Loaded;

            if (line.IndexOf("[GTABridge]", StringComparison.OrdinalIgnoreCase) >= 0
                || line.IndexOf("[plugins]", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return LogLineKind.Header;
            }

            return LogLineKind.Normal;
        }
    }

    public sealed class GameLogSummary
    {
        public string Version { get; set; }
        public string Fingerprint { get; set; }
        public int? Hooks { get; set; }
        public int? Plugins { get; set; }
        public List<string> LoadedPlugins { get; } = new List<string>();
        public int Errors { get; set; }
        public int Warnings { get; set; }

        /// <summary>True if the file was large and only the head and tail were scanned.</summary>
        public bool PartialScan { get; set; }

        public bool HasHeader
        {
            get { return Version != null || Hooks.HasValue; }
        }
    }

    public sealed class LogReadResult
    {
        public LogReadResult(string text, long offset, bool reset)
        {
            Text = text ?? string.Empty;
            Offset = offset;
            Reset = reset;
        }

        public string Text { get; }
        public long Offset { get; }
        public bool Reset { get; }
    }

    /// <summary>
    /// Reader for <c>&lt;game&gt;\GTABridge\logs\gtabridge-*.log</c>. Always opens in
    /// shared mode: the game keeps the file open while it writes.
    /// </summary>
    public static class GameLogs
    {
        public const string LogFolderName = "logs";
        public const string LogFilePattern = "gtabridge-*.log";
        public const int DefaultTailBytes = 64 * 1024;
        public const int SummaryLimitBytes = 1024 * 1024;

        private static readonly Regex VersionLine = new Regex(
            @"version\s+([^\s|]+)\s*\|\s*fingerprint:\s*(\S+)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex HooksLine = new Regex(
            @"hooks:\s*(\d+)\s*\|\s*plugins:\s*(\d+)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        public static string LogsFolder(string pluginsFolder)
        {
            return string.IsNullOrWhiteSpace(pluginsFolder)
                ? null
                : Path.Combine(pluginsFolder, LogFolderName);
        }

        /// <summary>Most recent log in the folder, or null if there is none yet.</summary>
        public static string FindLatest(string pluginsFolder)
        {
            string folder = LogsFolder(pluginsFolder);
            if (folder == null || !Directory.Exists(folder))
                return null;

            try
            {
                return Directory.GetFiles(folder, LogFilePattern, SearchOption.TopDirectoryOnly)
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .FirstOrDefault();
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static string ReadHead(string path, int maxBytes = 16 * 1024)
        {
            return ReadRange(path, 0, maxBytes);
        }

        public static string ReadTail(string path, int maxBytes = DefaultTailBytes)
        {
            if (!File.Exists(path))
                return string.Empty;

            long length;
            try
            {
                length = new FileInfo(path).Length;
            }
            catch (Exception)
            {
                return string.Empty;
            }

            long start = Math.Max(0, length - Math.Max(0, maxBytes));
            return ReadRange(path, start, maxBytes);
        }

        /// <summary>
        /// Reads from <paramref name="offset"/> to the end. If the file has been truncated or
        /// replaced it returns <see cref="LogReadResult.Reset"/> so the UI reloads the tail.
        /// </summary>
        public static LogReadResult ReadNew(string path, long offset, int maxBytes = 512 * 1024)
        {
            if (!File.Exists(path))
                return new LogReadResult(string.Empty, 0, true);

            try
            {
                using (var stream = OpenRead(path))
                {
                    long length = stream.Length;
                    if (offset < 0 || offset > length)
                        return new LogReadResult(string.Empty, 0, true);

                    if (offset == length)
                        return new LogReadResult(string.Empty, length, false);

                    stream.Seek(offset, SeekOrigin.Begin);
                    int count = (int)Math.Min(Math.Max(1, maxBytes), length - offset);
                    int consumed;
                    string text = ReadText(stream, count, out consumed);
                    return new LogReadResult(text, offset + consumed, false);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new StudioException(Localization.M(
                    "No se puede leer el log '{0}': {1}",
                    "Could not read the log '{0}': {1}", path, ex.Message), ex);
            }
        }

        public static GameLogSummary ReadSummary(string path, int maxBytes = SummaryLimitBytes)
        {
            if (!File.Exists(path))
                return new GameLogSummary();

            try
            {
                long length = new FileInfo(path).Length;
                if (length <= maxBytes)
                    return ParseSummary(ReadRange(path, 0, (int)Math.Max(1, length)));

                string head = ReadHead(path);
                string tail = ReadTail(path, Math.Max(16 * 1024, maxBytes - head.Length));
                return ParseSummary(head + Environment.NewLine + tail, partial: true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new StudioException(Localization.M(
                    "No se puede leer el log '{0}': {1}",
                    "Could not read the log '{0}': {1}", path, ex.Message), ex);
            }
        }

        public static GameLogSummary ParseSummary(string text, bool partial = false)
        {
            var summary = new GameLogSummary { PartialScan = partial };
            if (string.IsNullOrEmpty(text))
                return summary;

            foreach (string raw in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.TrimEnd();

                Match version = VersionLine.Match(line);
                if (version.Success)
                {
                    summary.Version = version.Groups[1].Value;
                    summary.Fingerprint = version.Groups[2].Value;
                }

                Match hooks = HooksLine.Match(line);
                if (hooks.Success)
                {
                    int parsed;
                    if (int.TryParse(hooks.Groups[1].Value, out parsed))
                        summary.Hooks = parsed;
                    if (int.TryParse(hooks.Groups[2].Value, out parsed))
                        summary.Plugins = parsed;
                }

                if (line.IndexOf("[GTABridge]", StringComparison.OrdinalIgnoreCase) >= 0
                    && line.IndexOf("loaded ", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    int index = line.IndexOf("loaded ", StringComparison.OrdinalIgnoreCase);
                    string loaded = line.Substring(index + "loaded ".Length).Trim();
                    if (loaded.Length > 0
                        && !summary.LoadedPlugins.Contains(loaded, StringComparer.OrdinalIgnoreCase))
                    {
                        summary.LoadedPlugins.Add(loaded);
                    }
                }

                LogLineKind kind = GameLogLines.Classify(line);
                if (kind == LogLineKind.Error)
                    summary.Errors++;
                else if (kind == LogLineKind.Warning)
                    summary.Warnings++;
            }

            return summary;
        }

        private static string ReadRange(string path, long start, int maxBytes)
        {
            if (!File.Exists(path))
                return string.Empty;

            try
            {
                using (var stream = OpenRead(path))
                {
                    long length = stream.Length;
                    if (start < 0)
                        start = 0;
                    if (start >= length)
                        return string.Empty;

                    int count = (int)Math.Min(Math.Max(1, maxBytes), length - start);
                    stream.Seek(start, SeekOrigin.Begin);
                    return ReadText(stream, count);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new StudioException(Localization.M(
                    "No se puede leer el log '{0}': {1}",
                    "Could not read the log '{0}': {1}", path, ex.Message), ex);
            }
        }

        private static FileStream OpenRead(string path)
        {
            return new FileStream(
                path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        }

        private static string ReadText(Stream stream, int count)
        {
            int ignored;
            return ReadText(stream, count, out ignored);
        }

        /// <summary>
        /// Reads <paramref name="count"/> bytes and returns <paramref name="consumed"/> without cutting a
        /// UTF-8 character in half: the rest is read on the next tick.
        /// </summary>
        private static string ReadText(Stream stream, int count, out int consumed)
        {
            byte[] buffer = new byte[count];
            int read = 0;
            while (read < count)
            {
                int chunk = stream.Read(buffer, read, count - read);
                if (chunk <= 0)
                    break;
                read += chunk;
            }

            consumed = CompleteUtf8Length(buffer, read);
            return Encoding.UTF8.GetString(buffer, 0, consumed);
        }

        private static int CompleteUtf8Length(byte[] buffer, int count)
        {
            if (count == 0)
                return 0;

            int index = count - 1;
            int continuation = 0;
            while (index >= 0 && (buffer[index] & 0xC0) == 0x80 && continuation < 3)
            {
                continuation++;
                index--;
            }

            if (index < 0)
                return count; // Continuations only: there is no header to interpret.

            byte lead = buffer[index];
            int expected;
            if ((lead & 0x80) == 0)
                expected = 1;
            else if ((lead & 0xE0) == 0xC0)
                expected = 2;
            else if ((lead & 0xF0) == 0xE0)
                expected = 3;
            else if ((lead & 0xF8) == 0xF0)
                expected = 4;
            else
                return count; // Invalid byte: let the decoder replace it.

            return 1 + continuation < expected ? index : count;
        }
    }
}
