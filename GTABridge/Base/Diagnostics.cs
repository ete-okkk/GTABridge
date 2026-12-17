using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace GTABridge
{
    /// <summary>Severity of a message written by <see cref="Diagnostics"/>.</summary>
    public enum LogLevel
    {
        Trace = 0,
        Debug = 1,
        Info = 2,
        Warn = 3,
        Error = 4,
        Off = 5
    }

    /// <summary>
    /// File logging, breadcrumbs and crash dumps for the SDK and for plugins.
    ///
    /// <para>
    /// Why this exists: the SDK runs inside a 2003 game process addressed by hardcoded
    /// absolute addresses. When something goes wrong the process usually dies with a
    /// native access violation (0xC0000005), and in .NET 4 a corrupted-state exception
    /// can <b>not</b> be caught by <c>try/catch</c>: there is no stack trace, no message
    /// and no witness. Without a log written to disk (with the last actions recorded as
    /// breadcrumbs) every bug report is "it crashed" and nothing can be investigated.
    /// </para>
    /// <para>
    /// Everything here is optional and fail-safe: it never throws into the game, never
    /// blocks and does nothing at all when disabled.
    /// </para>
    /// </summary>
    /// <remarks>
    /// Environment switches (read once, at <see cref="Init()"/>):
    /// <list type="table">
    ///   <item><term>GTABRIDGE_LOG=0</term><description>No log file (console only).</description></item>
    ///   <item><term>GTABRIDGE_LOGLEVEL=Trace|Debug|Info|Warn|Error</term><description>Minimum level written. Default <c>Info</c>.</description></item>
    ///   <item><term>GTABRIDGE_LOGDIR=&lt;path&gt;</term><description>Where the log lives. Default <c>&lt;plugins&gt;\logs</c>.</description></item>
    ///   <item><term>GTABRIDGE_CONSOLE=0</term><description>Do not allocate a console window.</description></item>
    ///   <item><term>GTABRIDGE_CONSOLE_STYLE=plain|color</term><description>Console presentation: <c>plain</c> disables the ANSI colours, <c>color</c> forces them; default is automatic. <c>NO_COLOR</c> also disables them.</description></item>
    ///   <item><term>GTABRIDGE_SAFEMODE=1</term><description>Load the SDK but install no hooks and no plugins (bisection).</description></item>
    ///   <item><term>GTABRIDGE_DISABLE=Id1,Id2</term><description>Skip those plugins without deleting files (bisection).</description></item>
    ///   <item><term>GTABRIDGE_MINIDUMP=0</term><description>Do not write a crash dump on a native exception.</description></item>
    /// </list>
    /// </remarks>
    public static class Diagnostics
    {
        /// <summary>How many breadcrumbs are kept in memory (and dumped on error).</summary>
        private const int BreadcrumbCapacity = 200;

        /// <summary>How many log files are kept on disk before the oldest is deleted.</summary>
        private const int MaxLogFiles = 10;

        /// <summary>How many recent formatted lines are kept in memory (for the on-screen log overlay).</summary>
        private const int RecentCapacity = 100;

        private const int MiniDumpNormal = 0x00000000;
        private const int MiniDumpWithHandleData = 0x00000004;

        private static readonly object Sync = new object();
        private static readonly Queue<string> Breadcrumbs = new Queue<string>(BreadcrumbCapacity);
        private static readonly Queue<string> Recent = new Queue<string>(RecentCapacity);

        /// <summary>
        /// Plugin whose code the current thread is running, or null. Thread-static because
        /// every callback of the SDK runs on the game thread but a plugin is free to use its
        /// own threads: the prefix must follow the caller, not the process.
        /// </summary>
        [ThreadStatic]
        private static string _pluginContext;

        /// <summary>Identifier of each plugin type, resolved once when it is loaded.</summary>
        private static readonly ConcurrentDictionary<Type, string> PluginLabels =
            new ConcurrentDictionary<Type, string>();

        /// <summary>First message of every <see cref="Once(string, LogLevel, string)"/> key.</summary>
        private sealed class OnceEntry
        {
            public int Count;
            public string Message;
        }

        private static readonly Dictionary<string, OnceEntry> OnceEntries =
            new Dictionary<string, OnceEntry>(StringComparer.Ordinal);

        private static bool _initialised;
        private static bool _enabled = true;
        private static bool _consoleEnabled = true;
        private static bool _safeMode;
        private static bool _crashDumpsEnabled = true;
        private static bool _allowPatchedExe;
        private static LogLevel _level = LogLevel.Info;
        private static string[] _disabledPlugins = new string[0];
        private static string _logDirOverride;
        private static string _directory;
        private static string _logFile;
        private static string _version;
        private static StreamWriter _writer;
        private static VectoredHandler _vectoredHandler;
        private static IntPtr _vectoredHandle = IntPtr.Zero;
        private static int _dumping;

        #region Native

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int VectoredHandler(IntPtr exceptionPointers);

        /// <summary>
        /// <c>MINIDUMP_EXCEPTION_INFORMATION</c> from <c>minidumpapiset.h</c>.
        ///
        /// <para>
        /// <b>This is not an <c>EXCEPTION_POINTERS</c>.</b> <c>MiniDumpWriteDump</c> takes a
        /// pointer to this struct as its <c>ExceptionParam</c>, and handing it the raw
        /// <c>EXCEPTION_POINTERS</c> instead makes dbghelp read a bogus thread id and a bogus
        /// pointer, so the call fails with <c>ERROR_PARTIAL_COPY</c> (299) and writes a
        /// 0-byte dump. That is the trap that made this look like "dbghelp is broken".
        /// </para>
        /// <para>
        /// <c>ClientPointers</c> must be <c>FALSE</c> (0) when dumping the current process:
        /// it tells dbghelp that the pointers are in the dump target's address space, not
        /// in a debugger's one.
        /// </para>
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct MiniDumpExceptionInformation
        {
            /// <summary>Id of the thread that raised the exception (not the dumping thread).</summary>
            public int ThreadId;

            /// <summary>The <c>EXCEPTION_POINTERS*</c> the OS handed to the handler.</summary>
            public IntPtr ExceptionPointers;

            /// <summary>FALSE: the structures live in the target process (this one).</summary>
            public int ClientPointers;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr AddVectoredExceptionHandler(uint first, VectoredHandler handler);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        private static extern int GetCurrentProcessId();

        [DllImport("kernel32.dll")]
        private static extern int GetCurrentThreadId();

        [DllImport("dbghelp.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool MiniDumpWriteDump(IntPtr process, int processId, IntPtr file,
            int dumpType, ref MiniDumpExceptionInformation exceptionParam,
            IntPtr userStreamParam, IntPtr callbackParam);

        #endregion

        #region Public state

        /// <summary>Bundled SDK version (assembly file version), as shown in the log header.</summary>
        public static string Version
        {
            get
            {
                if (_version == null)
                    _version = ReadVersion();
                return _version;
            }
        }

        /// <summary>Directory holding the log files, or null when logging is disabled.</summary>
        public static string Directory
        {
            get
            {
                EnsureInitialised();
                return _directory;
            }
        }

        /// <summary>Full path of the log file of this session, or null when nothing is written.</summary>
        public static string LogFile
        {
            get
            {
                EnsureInitialised();
                return _logFile;
            }
        }

        /// <summary>Minimum severity written. Messages below it are dropped.</summary>
        public static LogLevel Level
        {
            get
            {
                EnsureInitialised();
                return _level;
            }
            set { _level = value; }
        }

        /// <summary>False when <c>GTABRIDGE_CONSOLE=0</c>: no console window is allocated.</summary>
        public static bool ConsoleEnabled
        {
            get
            {
                EnsureInitialised();
                return _consoleEnabled;
            }
        }

        /// <summary>
        /// True when <c>GTABRIDGE_SAFEMODE=1</c>: the SDK loads and detects the build, but
        /// installs no hooks and no plugins. It separates "the SDK breaks the game" from
        /// "a plugin breaks the game" in a single run.
        /// </summary>
        public static bool SafeMode
        {
            get
            {
                EnsureInitialised();
                return _safeMode;
            }
        }

        /// <summary>True when a minidump is written for a native crash.</summary>
        public static bool CrashDumpsEnabled
        {
            get
            {
                EnsureInitialised();
                return _crashDumpsEnabled;
            }
        }

        /// <summary>
        /// True when <c>GTABRIDGE_ALLOWPATCHEDEXE=1</c>: hooks are installed even though the
        /// executable does not match the reference VC 1.0 EN build.
        ///
        /// <para>
        /// The SDK refuses to hook an unrecognised executable by default because every
        /// address it uses is an absolute address from the reference build. A <i>patched</i>
        /// 1.0 EN (no-CD, widescreen) keeps those addresses and only changes the file size
        /// and checksum, so it is perfectly usable — but that cannot be proven
        /// automatically, which is why it takes an explicit, documented opt-in.
        /// </para>
        /// </summary>
        public static bool AllowPatchedExe
        {
            get
            {
                EnsureInitialised();
                return _allowPatchedExe;
            }
        }

        /// <summary>Plugin identifiers listed in <c>GTABRIDGE_DISABLE</c>.</summary>
        public static string[] DisabledPlugins
        {
            get
            {
                EnsureInitialised();
                return (string[])_disabledPlugins.Clone();
            }
        }

        #endregion

        #region Initialisation

        /// <summary>
        /// Prepares the log directory and opens the session log file. Safe to call more
        /// than once; only the first call does anything. Never throws.
        /// </summary>
        public static void Init()
        {
            Init(null);
        }

        /// <summary>
        /// <inheritdoc cref="Init()"/>
        /// </summary>
        /// <param name="baseDirectory">
        /// Directory of the SDK assembly (the folder that holds GTABridge.dll). Used only
        /// when the running assembly location is not available.
        /// </param>
        public static void Init(string baseDirectory)
        {
            lock (Sync)
            {
                if (_initialised)
                    return;
                _initialised = true;

                try { ReadEnvironment(); }
                catch { }
                try { ResolveDirectory(baseDirectory); }
                catch { }
                try { OpenLogFile(); }
                catch { _writer = null; }
            }
        }

        private static void EnsureInitialised()
        {
            if (!_initialised)
                Init(null);
        }

        private static void ReadEnvironment()
        {
            _consoleEnabled = !IsFalse(GetEnvironment("GTABRIDGE_CONSOLE"));
            _safeMode = IsTrue(GetEnvironment("GTABRIDGE_SAFEMODE"));
            _crashDumpsEnabled = !IsFalse(GetEnvironment("GTABRIDGE_MINIDUMP"));
            _allowPatchedExe = IsTrue(GetEnvironment("GTABRIDGE_ALLOWPATCHEDEXE"));
            _enabled = !IsFalse(GetEnvironment("GTABRIDGE_LOG"));
            _logDirOverride = GetEnvironment("GTABRIDGE_LOGDIR");

            LogLevel parsed;
            _level = TryParseLevel(GetEnvironment("GTABRIDGE_LOGLEVEL"), out parsed) ? parsed : LogLevel.Info;

            _disabledPlugins = SplitList(GetEnvironment("GTABRIDGE_DISABLE"));
        }

        private static void ResolveDirectory(string baseDirectory)
        {
            if (!_enabled)
                return;

            string candidate = _logDirOverride;
            if (string.IsNullOrEmpty(candidate))
            {
                string assemblyDirectory = null;
                try { assemblyDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location); }
                catch { }

                if (string.IsNullOrEmpty(assemblyDirectory))
                    assemblyDirectory = baseDirectory;
                if (string.IsNullOrEmpty(assemblyDirectory))
                    assemblyDirectory = Path.GetTempPath();

                candidate = Path.Combine(assemblyDirectory, "logs");
            }

            try
            {
                System.IO.Directory.CreateDirectory(candidate);
            }
            catch
            {
                // Read-only install folder: fall back to the temp directory rather than
                // losing the log entirely.
                candidate = Path.Combine(Path.GetTempPath(), "GTABridge", "logs");
                System.IO.Directory.CreateDirectory(candidate);
            }

            _directory = candidate;
        }

        private static void OpenLogFile()
        {
            if (!_enabled || string.IsNullOrEmpty(_directory))
                return;

            string stamp = DateTime.Now.ToString("yyyy-MM-dd_HHmmss");
            string path = Path.Combine(_directory, "gtabridge-" + stamp + ".log");

            // Append is harmless (same-second start) and never truncates a log we are
            // currently writing from another instance.
            var stream = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            _writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
            _logFile = path;

            PruneOldLogs();
        }

        private static void PruneOldLogs()
        {
            try
            {
                string[] files = System.IO.Directory.GetFiles(_directory, "gtabridge-*.log");
                if (files.Length <= MaxLogFiles)
                    return;

                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                int remove = files.Length - MaxLogFiles;
                for (int i = 0; i < remove; i++)
                {
                    try { File.Delete(files[i]); }
                    catch { }
                }
            }
            catch
            {
                // Retention is a nicety, never a reason to fail startup.
            }
        }

        #endregion

        #region Logging

        /// <summary>Writes a message at <see cref="LogLevel.Trace"/>.</summary>
        public static void Trace(string message)
        {
            Write(LogLevel.Trace, message);
        }

        /// <summary>Writes a message at <see cref="LogLevel.Debug"/>.</summary>
        public static void Debug(string message)
        {
            Write(LogLevel.Debug, message);
        }

        /// <summary>Writes a message at <see cref="LogLevel.Info"/>. Mirrored to the console.</summary>
        public static void Info(string message)
        {
            Write(LogLevel.Info, message);
        }

        /// <summary>Writes a message at <see cref="LogLevel.Warn"/>. Mirrored to the console.</summary>
        public static void Warn(string message)
        {
            Write(LogLevel.Warn, message);
        }

        /// <summary>
        /// Writes a message at <see cref="LogLevel.Error"/> and dumps the breadcrumbs, so
        /// the log shows what led to the failure.
        /// </summary>
        public static void Error(string message)
        {
            Write(LogLevel.Error, message);
            DumpBreadcrumbs();
        }

        /// <summary>Writes an exception at <see cref="LogLevel.Error"/> and dumps the breadcrumbs.</summary>
        public static void Error(object source, Exception error)
        {
            if (error == null)
                return;
            Error(string.Format("{0}: {1}", source, error));
        }

        /// <summary>Writes an already formatted line (level included) only to the log file.</summary>
        private static void Write(LogLevel level, string message)
        {
            if (message == null)
                return;

            EnsureInitialised();

            if (level < _level || level == LogLevel.Off)
                return;

            string time = DateTime.Now.ToString("HH:mm:ss.fff");
            string label = Label(level);
            string prefix = ContextPrefix();
            string line = time + " " + label + " " + prefix + message;

            lock (Sync)
            {
                Recent.Enqueue(line);
                while (Recent.Count > RecentCapacity)
                    Recent.Dequeue();

                if (_writer != null)
                {
                    try { _writer.WriteLine(line); }
                    catch { }
                }
            }

            System.Diagnostics.Debug.WriteLine(line);

            // The external DevConsole mirrors the plain log line into its bounded ring; the
            // file writer and console output above stay exactly as they were.
            DevConsoleRuntime.OnLog(level, time, prefix, message);

            if (level >= LogLevel.Info)
                WriteConsole(level, time, label, prefix, message, line);
        }

        private static string Label(LogLevel level)
        {
            switch (level)
            {
                case LogLevel.Trace: return "TRACE";
                case LogLevel.Debug: return "DEBUG";
                case LogLevel.Warn: return "WARN ";
                case LogLevel.Error: return "ERROR";
                case LogLevel.Info:
                default: return "INFO ";
            }
        }

        private static void WriteConsole(LogLevel level, string time, string label,
            string prefix, string message, string line)
        {
            if (!_consoleEnabled)
                return;

            try
            {
                if (ConsolePresentation.ColorEnabled)
                    Console.WriteLine(ConsolePresentation.FormatLine(level, time, label, prefix, message, true));
                else
                    Console.WriteLine(line);
            }
            catch
            {
                // No console handle (game started without one): the log file is the record.
            }
        }

        /// <summary>Flushes the log file. Called before an operation that can crash the process.</summary>
        public static void Flush()
        {
            lock (Sync)
            {
                if (_writer == null)
                    return;
                try { _writer.Flush(); }
                catch { }
            }
        }

        #endregion

        #region Plugin context

        /// <summary>
        /// Identifier of the plugin whose code the current thread is running, or null when
        /// it is SDK code. <see cref="Info"/>, <see cref="Warn"/>, <see cref="Error(string)"/> and
        /// <see cref="Breadcrumb"/> prefix every line written under a context with
        /// <c>[Id]</c>, so a log with several mods says who wrote each line.
        /// </summary>
        public static string PluginContext
        {
            get { return _pluginContext; }
        }

        /// <summary>
        /// Remembers the label used in the log for a plugin type: its
        /// <see cref="PluginInfoAttribute.Id"/> when declared, otherwise the class name.
        /// Called by the loader before the plugin is constructed.
        /// </summary>
        internal static void RegisterPlugin(Type pluginType)
        {
            if (pluginType == null)
                return;

            string label = null;
            try
            {
                PluginInfoAttribute info = pluginType.GetCustomAttribute<PluginInfoAttribute>();
                if (info != null)
                    label = info.Id;
            }
            catch
            {
                // Reflection must never be the reason a plugin is not labelled.
            }

            if (string.IsNullOrEmpty(label))
                label = pluginType.Name;

            PluginLabels[pluginType] = label;
        }

        /// <summary>
        /// Label of the plugin that owns <paramref name="type"/>. Lambdas and anonymous
        /// methods live in compiler-generated nested types, so the walk climbs to the
        /// outermost declared type. Returns null for SDK types (no prefix).
        /// </summary>
        internal static string LabelFor(Type type)
        {
            if (type == null)
                return null;

            string label;
            if (PluginLabels.TryGetValue(type, out label))
                return label;

            Type current = type.DeclaringType;
            while (current != null)
            {
                if (PluginLabels.TryGetValue(current, out label))
                {
                    PluginLabels.TryAdd(type, label);
                    return label;
                }
                current = current.DeclaringType;
            }

            return null;
        }

        /// <summary>
        /// Sets the plugin context of the current thread and returns the previous one, which
        /// the caller must restore with <see cref="ExitPlugin"/> in a <c>finally</c>. A null
        /// label keeps the current context: SDK code called from a plugin keeps the prefix.
        /// </summary>
        internal static string EnterPlugin(string label)
        {
            if (label == null)
                return _pluginContext;

            string previous = _pluginContext;
            _pluginContext = label;
            return previous;
        }

        /// <summary>Restores the context returned by <see cref="EnterPlugin"/>.</summary>
        internal static void ExitPlugin(string previous)
        {
            _pluginContext = previous;
        }

        private static string ContextPrefix()
        {
            string label = _pluginContext;
            return label == null ? string.Empty : "[" + label + "] ";
        }

        #endregion

        #region Once

        /// <summary>
        /// Writes <paramref name="message"/> at <paramref name="level"/> only the first time
        /// it is called with the same <paramref name="key"/>; later calls only increment the
        /// counter. It is the tool for an error that can repeat every frame without turning
        /// the log into gigabytes: the first occurrence keeps the full context, the rest
        /// stay counted and can be queried with <see cref="OnceCount"/>.
        /// </summary>
        /// <returns>True when the message was written (first occurrence of the key).</returns>
        public static bool Once(string key, LogLevel level, string message)
        {
            if (message == null)
                return false;

            // A null or empty key has nothing to deduplicate: behave like the plain call.
            if (string.IsNullOrEmpty(key))
            {
                Write(level, message);
                if (level == LogLevel.Error)
                    DumpBreadcrumbs();
                return true;
            }

            bool first;
            lock (Sync)
            {
                OnceEntry entry;
                if (OnceEntries.TryGetValue(key, out entry))
                {
                    entry.Count++;
                    first = false;
                }
                else
                {
                    OnceEntries[key] = new OnceEntry { Count = 1, Message = message };
                    first = true;
                }
            }

            if (!first)
                return false;

            Write(level, message);
            if (level == LogLevel.Error)
                DumpBreadcrumbs();
            return true;
        }

        /// <summary>Overload of <see cref="Once(string, LogLevel, string)"/> at warning level.</summary>
        public static bool Once(string key, string message)
        {
            return Once(key, LogLevel.Warn, message);
        }

        /// <summary>
        /// How many times <see cref="Once(string, LogLevel, string)"/> was called with the
        /// key (1 means it was written exactly once), or 0 when the key was never used.
        /// </summary>
        public static int OnceCount(string key)
        {
            if (key == null)
                return 0;

            lock (Sync)
            {
                OnceEntry entry;
                return OnceEntries.TryGetValue(key, out entry) ? entry.Count : 0;
            }
        }

        /// <summary>
        /// Forgets the counter of <paramref name="key"/> so the next <see cref="Once(string, LogLevel, string)"/>
        /// with that key writes again. A null key clears every counter.
        /// </summary>
        public static void ResetOnce(string key)
        {
            lock (Sync)
            {
                if (key == null)
                    OnceEntries.Clear();
                else
                    OnceEntries.Remove(key);
            }
        }

        #endregion

        #region Recent lines

        /// <summary>
        /// The last <paramref name="count"/> lines written to the log (already formatted, with
        /// time and level), oldest first. They stay in memory even with <c>GTABRIDGE_LOG=0</c>, so an
        /// on-screen overlay (<see cref="LogOverlay"/>) works without touching the disk.
        /// </summary>
        public static string[] RecentLines(int count)
        {
            if (count <= 0)
                return new string[0];

            lock (Sync)
            {
                if (count > Recent.Count)
                    count = Recent.Count;

                var result = new string[count];
                int skip = Recent.Count - count;
                int index = 0;
                foreach (string line in Recent)
                {
                    if (skip > 0)
                    {
                        skip--;
                        continue;
                    }

                    result[index++] = line;
                }

                return result;
            }
        }

        #endregion

        #region Breadcrumbs

        /// <summary>
        /// Records what the code is about to do. Breadcrumbs live in a small ring buffer
        /// in memory and are written to the log when an error is reported, so a crash
        /// leaves a trail of the last ~200 actions.
        ///
        /// <para>
        /// Call it <b>before</b> a native call that can fault, never after: an access
        /// violation kills the process immediately and .NET 4 does not let <c>try/catch</c>
        /// see it, so the breadcrumb is the only evidence of what was being attempted.
        /// </para>
        /// </summary>
        /// <example>
        /// <code>
        /// Diagnostics.Breadcrumb("VCTerritory: PlaceMarker");
        /// C3dMarkers.PlaceMarker(ref position, type, size, colour);
        /// </code>
        /// </example>
        public static void Breadcrumb(string message)
        {
            if (message == null)
                return;

            EnsureInitialised();

            string entry = DateTime.Now.ToString("HH:mm:ss.fff") + " " + ContextPrefix() + message;
            lock (Sync)
            {
                if (Breadcrumbs.Count >= BreadcrumbCapacity)
                    Breadcrumbs.Dequeue();
                Breadcrumbs.Enqueue(entry);
            }
        }

        /// <summary>Writes the current breadcrumb buffer to the log file.</summary>
        public static void DumpBreadcrumbs()
        {
            lock (Sync)
            {
                if (_writer == null)
                    return;

                try
                {
                    _writer.WriteLine("--- breadcrumbs (oldest first) ---");
                    foreach (string entry in Breadcrumbs)
                        _writer.WriteLine("    " + entry);
                    _writer.WriteLine("--- end breadcrumbs ---");
                }
                catch
                {
                    // Diagnostics must never be the reason something fails.
                }
            }
        }

        #endregion

        #region Bisection

        /// <summary>
        /// True when the plugin was disabled with <c>GTABRIDGE_DISABLE</c>. Any of its
        /// identifiers may be used: the <see cref="PluginInfoAttribute.Id"/>, the class
        /// name or the full type name.
        /// </summary>
        public static bool IsPluginDisabled(string identifier)
        {
            if (string.IsNullOrEmpty(identifier))
                return false;

            EnsureInitialised();

            // Trimmed so a hand-edited GTABRIDGE_DISABLE (or a caller passing " Id ")
            // still matches; the parsed list is already trimmed.
            identifier = identifier.Trim();
            if (identifier.Length == 0)
                return false;

            for (int i = 0; i < _disabledPlugins.Length; i++)
            {
                if (string.Equals(_disabledPlugins[i], identifier, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>True when any plugin was disabled at all.</summary>
        public static bool AnyPluginDisabled
        {
            get
            {
                EnsureInitialised();
                return _disabledPlugins.Length > 0;
            }
        }

        #endregion

        #region Crash dumps

        /// <summary>
        /// Installs a vectored exception handler that writes a minidump when the process
        /// faults natively (access violation, illegal instruction, division by zero...).
        /// The dump is stored in <c>logs\crash-&lt;timestamp&gt;\</c> together with the
        /// breadcrumbs and the plugin list, which is what makes a crash report
        /// actionable.
        ///
        /// <para>
        /// Opt out with <c>GTABRIDGE_MINIDUMP=0</c>. Safe to call more than once.
        /// </para>
        /// </summary>
        public static void EnableCrashDumps()
        {
            if (!CrashDumpsEnabled)
            {
                Info("[GTABridge] crash dumps disabled (GTABRIDGE_MINIDUMP=0)");
                return;
            }

            lock (Sync)
            {
                if (_vectoredHandle != IntPtr.Zero)
                    return;

                try
                {
                    // Keep the delegate alive: the unmanaged side holds a raw function
                    // pointer and would call into freed memory otherwise.
                    _vectoredHandler = OnVectoredException;
                    _vectoredHandle = AddVectoredExceptionHandler(1, _vectoredHandler);

                    if (_vectoredHandle == IntPtr.Zero)
                        Warn("[GTABridge] crash dumps unavailable: AddVectoredExceptionHandler failed");
                }
                catch (Exception ex)
                {
                    Warn("[GTABridge] crash dumps unavailable: " + ex.Message);
                }
            }
        }

        private static int OnVectoredException(IntPtr exceptionPointers)
        {
            // EXCEPTION_POINTERS { EXCEPTION_RECORD* ExceptionRecord; CONTEXT* ContextRecord; }
            // and EXCEPTION_RECORD::ExceptionCode is its first field.
            try
            {
                if (exceptionPointers == IntPtr.Zero)
                    return 0; // EXCEPTION_CONTINUE_SEARCH

                IntPtr record = Marshal.ReadIntPtr(exceptionPointers);
                if (record == IntPtr.Zero)
                    return 0;

                int code = Marshal.ReadInt32(record);
                if (!IsNativeCrash(code))
                    return 0;

                // One dump per process: a second fault while dumping would recurse.
                if (Interlocked.Exchange(ref _dumping, 1) != 0)
                    return 0;

                // The id must be the FAULTING thread, not the helper one: dbghelp uses it to
                // attach the exception context to the right stack.
                WriteCrashReportOffThread(exceptionPointers, code, GetCurrentThreadId());
            }
            catch
            {
                // Never interfere with the crash handling of the game.
            }

            return 0; // EXCEPTION_CONTINUE_SEARCH: the OS keeps its normal handling.
        }

        /// <summary>
        /// Writes the crash report from a helper thread and waits (bounded) for it.
        ///
        /// <para>
        /// <c>MiniDumpWriteDump</c> is documented as unsafe to call from inside a handler:
        /// it walks and suspends every thread of the process, and the faulting thread is
        /// in the middle of the exception dispatch. A helper thread dumps a process that is
        /// merely blocked waiting, which is the scenario dbghelp expects. (The 0-byte dump
        /// seen in testing had a second cause: the wrong struct for <c>ExceptionParam</c> —
        /// see <see cref="MiniDumpExceptionInformation"/>.)
        /// </para>
        /// <para>
        /// The bounded wait matters: the faulting thread must not return from the handler
        /// before the dump is on disk, or the process dies mid-write and the dump is
        /// corrupt. If the helper never finishes (deadlock while dumping) the process
        /// carries on dying — a missing dump is better than a hung game.
        /// </para>
        /// </summary>
        private static void WriteCrashReportOffThread(IntPtr exceptionPointers, int code, int threadId)
        {
            try
            {
                var done = new ManualResetEvent(false);
                var thread = new Thread(delegate()
                {
                    try { WriteCrashReport(exceptionPointers, code, threadId); }
                    catch { }
                    finally { done.Set(); }
                });
                thread.IsBackground = true;
                thread.Name = "GTABridge crash dump";
                thread.Start();

                if (!done.WaitOne(CrashDumpTimeoutMs))
                    LogLine("crash dump timed out after " + CrashDumpTimeoutMs + " ms");
            }
            catch (Exception ex)
            {
                // No helper thread available (runtime too far gone): try in place.
                try { WriteCrashReport(exceptionPointers, code, threadId); }
                catch { }
                LogLine("crash dump fallback failed: " + ex.Message);
            }
        }

        /// <summary>How long the faulting thread waits for the dump before letting go.</summary>
        private const int CrashDumpTimeoutMs = 20000;

        /// <summary>Appends one line to the log with no level filtering; used while crashing.</summary>
        private static void LogLine(string message)
        {
            lock (Sync)
            {
                if (_writer == null)
                    return;
                try { _writer.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " WARN  " + message); }
                catch { }
            }
        }

        /// <summary>
        /// The Windows exception codes worth dumping. Managed exceptions
        /// (0xE0434352) are ignored on purpose: they are routine and caught above.
        /// </summary>
        private static bool IsNativeCrash(int code)
        {
            return code == unchecked((int)0xC0000005)   // access violation
                || code == unchecked((int)0xC000001D)   // illegal instruction
                || code == unchecked((int)0xC0000094)   // integer division by zero
                || code == unchecked((int)0xC0000096)   // privileged instruction
                || code == unchecked((int)0xC0000409);  // stack buffer overrun / fail fast
        }

        private static void WriteCrashReport(IntPtr exceptionPointers, int code, int threadId)
        {
            string root = _directory;
            if (string.IsNullOrEmpty(root))
                root = Path.Combine(Path.GetTempPath(), "GTABridge");

            string folder = Path.Combine(root, "crash-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            try { System.IO.Directory.CreateDirectory(folder); }
            catch { folder = root; }

            // 1) The minidump itself (stacks + modules + exception record). If it fails we
            // must record WHY: "no dump" with no reason sends the reporter down a dead
            // end, and the usual causes (missing dbghelp, no write permission, the dump
            // being blocked by another debugger) need different fixes.
            string dumpStatus;
            try
            {
                string dumpPath = Path.Combine(folder, "dump.dmp");
                using (var stream = new FileStream(dumpPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    var info = new MiniDumpExceptionInformation();
                    info.ThreadId = threadId;
                    info.ExceptionPointers = exceptionPointers;
                    info.ClientPointers = 0; // same process: the pointers are ours

                    bool written = MiniDumpWriteDump(GetCurrentProcess(), GetCurrentProcessId(),
                        stream.SafeFileHandle.DangerousGetHandle(),
                        MiniDumpNormal | MiniDumpWithHandleData,
                        ref info, IntPtr.Zero, IntPtr.Zero);

                    dumpStatus = written
                        ? "ok (" + new FileInfo(dumpPath).Length + " bytes)"
                        : "FAILED, win32 error " + Marshal.GetLastWin32Error();
                }
            }
            catch (Exception ex)
            {
                dumpStatus = "FAILED, " + ex.GetType().Name + ": " + ex.Message;
            }

            // 2) Copy of the session log, so the report is self-contained.
            try
            {
                if (!string.IsNullOrEmpty(_logFile) && File.Exists(_logFile))
                    File.Copy(_logFile, Path.Combine(folder, "session.log"), true);
            }
            catch { }

            // 3) Human-readable context: what was running and what it was doing.
            try
            {
                var text = new StringBuilder();
                text.AppendLine("GTABridge crash report");
                text.AppendLine("========================");
                text.AppendLine("Time:        " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                text.AppendLine("SDK:         " + Version);
                text.AppendLine("Exception:   0x" + code.ToString("X8") + " (" + DescribeException(code) + ")");
                text.AppendLine("Game:        " + GameInfo.Game + " / " + GameInfo.Version);
                text.AppendLine("Executable:  " + GameInfo.ExecutablePath);
                text.AppendLine("Fingerprint: " + (GameInfo.IsFingerprintExact ? "exact" : "probe only"));
                text.AppendLine("Log file:    " + _logFile);
                text.AppendLine("Minidump:    " + dumpStatus);
                text.AppendLine("Safe mode:   " + _safeMode);
                text.AppendLine();
                text.AppendLine("Breadcrumbs (oldest first, the last one is what was running):");
                lock (Sync)
                {
                    foreach (string entry in Breadcrumbs)
                        text.AppendLine("    " + entry);
                }
                text.AppendLine();

                // Repeats suppressed by Diagnostics.Once: they filled the session log with a
                // single line, but here the exact number is what tells whether the condition
                // was a one-off or the plugin was failing every frame.
                lock (Sync)
                {
                    bool any = false;
                    foreach (KeyValuePair<string, OnceEntry> pair in OnceEntries)
                    {
                        if (pair.Value.Count <= 1)
                            continue;
                        if (!any)
                        {
                            text.AppendLine("Suppressed repeats (Diagnostics.Once):");
                            any = true;
                        }
                        text.AppendLine("    " + pair.Value.Count + " x " + pair.Value.Message);
                    }
                    if (any)
                        text.AppendLine();
                }

                text.AppendLine("Plugins:");
                text.AppendLine(PluginsLoader.DescribeLoadedPlugins());

                File.WriteAllText(Path.Combine(folder, "context.txt"), text.ToString());
            }
            catch { }
        }

        private static string DescribeException(int code)
        {
            switch (code)
            {
                case unchecked((int)0xC0000005): return "access violation";
                case unchecked((int)0xC000001D): return "illegal instruction";
                case unchecked((int)0xC0000094): return "division by zero";
                case unchecked((int)0xC0000096): return "privileged instruction";
                case unchecked((int)0xC0000409): return "stack buffer overrun";
                default: return "native exception";
            }
        }

        #endregion

        #region Helpers

        private static string GetEnvironment(string name)
        {
            try { return Environment.GetEnvironmentVariable(name); }
            catch { return null; }
        }

        private static bool IsFalse(string value)
        {
            if (string.IsNullOrEmpty(value))
                return false;
            return value == "0"
                || value.Equals("off", StringComparison.OrdinalIgnoreCase)
                || value.Equals("false", StringComparison.OrdinalIgnoreCase)
                || value.Equals("no", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTrue(string value)
        {
            if (string.IsNullOrEmpty(value))
                return false;
            return value == "1"
                || value.Equals("on", StringComparison.OrdinalIgnoreCase)
                || value.Equals("true", StringComparison.OrdinalIgnoreCase)
                || value.Equals("yes", StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryParseLevel(string value, out LogLevel level)
        {
            level = LogLevel.Info;
            if (string.IsNullOrEmpty(value))
                return false;
            return Enum.TryParse(value, true, out level);
        }

        private static string[] SplitList(string value)
        {
            if (string.IsNullOrEmpty(value))
                return new string[0];

            var items = new List<string>();
            foreach (string part in value.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string item = part.Trim();
                if (item.Length > 0)
                    items.Add(item);
            }
            return items.ToArray();
        }

        private static string ReadVersion()
        {
            try
            {
                Assembly assembly = Assembly.GetExecutingAssembly();
                object[] info = assembly.GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false);
                if (info.Length > 0)
                {
                    string version = ((AssemblyInformationalVersionAttribute)info[0]).InformationalVersion;
                    if (!string.IsNullOrEmpty(version))
                        return version;
                }
                return assembly.GetName().Version.ToString();
            }
            catch
            {
                return "unknown";
            }
        }

        #endregion
    }
}
