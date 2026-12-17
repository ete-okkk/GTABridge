using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace GTABridge
{
    /// <summary>
    /// Static screen for the opt-in DevConsole <c>eval</c> command.
    ///
    /// <para>
    /// This is <b>not</b> a security sandbox: the only real boundary is the explicit opt-in
    /// (<c>GTABRIDGE_DEVCONSOLE_EVAL=1</c>) plus the per-command confirmation. The screen
    /// keeps snippets to a single, loop-free C# expression and rejects the obvious process,
    /// file, network, reflection, threading and unsafe APIs so an accidental eval cannot block
    /// the game thread or touch the host machine by mistake. See <c>docs/devconsole.md</c>.
    /// </para>
    /// </summary>
    internal static class DevConsoleEvalScreener
    {
        public const int MaxExpressionLength = 1024;

        private static readonly HashSet<string> ForbiddenWords = new HashSet<string>(StringComparer.Ordinal)
        {
            // Statements, declarations and loops (single expression only).
            "new", "typeof", "sizeof", "nameof", "await", "async", "throw", "try", "catch",
            "finally", "lock", "unsafe", "fixed", "stackalloc", "delegate", "event", "while",
            "for", "foreach", "do", "goto", "switch", "if", "else", "return", "using",
            "namespace", "class", "struct", "interface", "enum", "record", "operator",
            "implicit", "explicit", "extern", "volatile", "const", "abstract", "sealed",
            "virtual", "override", "partial", "static", "readonly", "public", "private",
            "protected", "internal", "base", "params", "out", "ref", "var",

            // Process, file, network, reflection, threading and environment surfaces.
            "System", "Microsoft", "VisualBasic", "Reflection", "Emit", "Diagnostics",
            "Threading", "Tasks", "IO", "Net", "Security", "Runtime", "InteropServices",
            "Serialization", "Registry", "ServiceProcess", "Management",
            "Process", "ProcessStartInfo", "ProcessModule", "ProcessThread",
            "Thread", "ThreadPool", "ThreadStart", "Task", "ValueTask", "Timer", "Parallel",
            "Monitor", "Mutex", "Semaphore", "SemaphoreSlim", "ManualResetEvent",
            "AutoResetEvent", "Interlocked", "SynchronizationContext", "CancellationToken",
            "CancellationTokenSource", "SpinWait", "Environment", "Console", "AppDomain",
            "Assembly", "AssemblyName", "Activator", "Marshal", "GCHandle", "GC",
            "SafeHandle", "CriticalHandle", "File", "FileInfo", "FileStream", "FileMode",
            "FileAccess", "FileShare", "Directory", "DirectoryInfo", "Stream", "StreamReader",
            "StreamWriter", "BinaryReader", "BinaryWriter", "Path", "WebClient", "WebRequest",
            "HttpClient", "HttpWebRequest", "Socket", "TcpClient", "UdpClient", "Dns",
            "AssemblyLoadContext", "GetType", "InvokeMember", "DynamicInvoke", "MethodBase",
            "MethodInfo", "FieldInfo", "PropertyInfo", "ConstructorInfo", "BindingFlags",
            "Module", "CreateInstance", "GetMethod", "GetMethods", "GetProperty",
            "GetProperties", "GetField", "GetFields", "GetMembers", "GetTypes", "LoadFrom",
            "LoadFile", "UnsafeLoadFrom", "ReflectionOnlyLoad", "SetValue", "GetValue",
            "ExitGame", "FailFast"
        };

        public static bool TryValidate(string expression, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(expression))
            {
                error = "usage: eval <expresion C#>";
                return false;
            }
            if (expression.Length > MaxExpressionLength)
            {
                error = "expression is too long (max " + MaxExpressionLength + " characters)";
                return false;
            }

            int i = 0;
            while (i < expression.Length)
            {
                char c = expression[i];
                if (c < 0x20 || c > 0x7E)
                {
                    error = "only printable ASCII is allowed (single-line expressions, no control characters)";
                    return false;
                }

                if (c == '"' || c == '\'')
                {
                    char quote = c;
                    i++;
                    bool closed = false;
                    while (i < expression.Length)
                    {
                        char d = expression[i];
                        if (d == '\\')
                        {
                            i += 2;
                            continue;
                        }
                        if (d == quote)
                        {
                            i++;
                            closed = true;
                            break;
                        }
                        if (d < 0x20 || d > 0x7E)
                        {
                            error = "only printable ASCII is allowed inside literals";
                            return false;
                        }
                        i++;
                    }
                    if (!closed)
                    {
                        error = "unterminated string or character literal";
                        return false;
                    }
                    continue;
                }

                if (c == '$')
                {
                    error = "interpolated or verbatim strings are not allowed ('$'/'@')";
                    return false;
                }
                if (c == '@')
                {
                    error = "verbatim strings and '@' identifiers are not allowed";
                    return false;
                }
                if (c == '\\')
                {
                    error = "backslash escapes outside literals are not allowed";
                    return false;
                }
                if (c == ';' || c == '{' || c == '}')
                {
                    error = "only a single expression is allowed (no ';', '{' or '}')";
                    return false;
                }
                if (c == '#')
                {
                    error = "preprocessor directives are not allowed";
                    return false;
                }
                if (c == '/' && i + 1 < expression.Length &&
                    (expression[i + 1] == '/' || expression[i + 1] == '*'))
                {
                    error = "comments are not allowed";
                    return false;
                }
                if (c == '=' && i + 1 < expression.Length && expression[i + 1] == '>')
                {
                    error = "lambda expressions ('=>') are not allowed";
                    return false;
                }
                if (c == '-' && i + 1 < expression.Length && expression[i + 1] == '>')
                {
                    error = "pointer member access ('->') is not allowed";
                    return false;
                }
                if (c == ':' && i + 1 < expression.Length && expression[i + 1] == ':')
                {
                    error = "alias qualifiers ('::') are not allowed";
                    return false;
                }

                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_')
                {
                    int start = i;
                    i++;
                    while (i < expression.Length)
                    {
                        char d = expression[i];
                        if ((d >= 'a' && d <= 'z') || (d >= 'A' && d <= 'Z') ||
                            (d >= '0' && d <= '9') || d == '_')
                            i++;
                        else
                            break;
                    }
                    string word = expression.Substring(start, i - start);
                    if (ForbiddenWords.Contains(word))
                    {
                        error = "token '" + word + "' is not allowed in eval expressions";
                        return false;
                    }
                    continue;
                }

                i++;
            }
            return true;
        }
    }

    /// <summary>
    /// Compiles a single-expression eval snippet with the out-of-process Roslyn toolchain
    /// discovered by <see cref="SourceCompiler"/>. It never falls back to the in-process
    /// CodeDom provider: an opt-in eval needs a real compiler process that can be killed on
    /// timeout (15 s) without touching the game process.
    /// </summary>
    internal static class DevConsoleEvalCompiler
    {
        public const int CompileTimeoutMs = 15000;
        public const string SnippetTypeName = "__DevConsoleEvalSnippet";
        private const string Origin = "eval";

        private static readonly object WarnSync = new object();
        private static bool _noToolchainLogged;

        public static bool Compile(string expression, out MethodInfo entryPoint, out string error,
            out long elapsedMs)
        {
            entryPoint = null;
            error = null;
            elapsedMs = 0;
            var watch = Stopwatch.StartNew();
            string directory = null;
            try
            {
                if (!DevConsoleEvalScreener.TryValidate(expression, out error))
                {
                    error = "eval rejected: " + error;
                    return false;
                }

                SourceCompiler.Toolchain toolchain = SourceCompiler.LocateToolchain();
                if (toolchain == null)
                {
                    error = "eval needs the Roslyn C# compiler (Visual Studio MSBuild or .NET SDK); " +
                        "install one or set GTABRIDGE_CSC to csc.exe/csc.dll.";
                    lock (WarnSync)
                    {
                        if (!_noToolchainLogged)
                        {
                            _noToolchainLogged = true;
                            try
                            {
                                Diagnostics.Warn("[DevConsole] eval unavailable: " +
                                    "no Roslyn compiler toolchain found");
                            }
                            catch { }
                        }
                    }
                    return false;
                }

                directory = Path.Combine(Path.GetTempPath(), "GTABridge",
                    "eval-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(directory);

                string sourcePath = Path.Combine(directory, "Eval.cs");
                string outputPath = Path.Combine(directory, "Eval.dll");
                int expressionLine;
                File.WriteAllText(sourcePath, BuildSource(expression, out expressionLine),
                    new UTF8Encoding(false));

                var arguments = new StringBuilder();
                arguments.Append("/nologo /noconfig /target:library /platform:x86 /langversion:latest /optimize+");
                arguments.Append(" /out:\"").Append(outputPath).Append('"');
                foreach (string reference in SourceCompiler.CompilationReferences())
                    arguments.Append(" /reference:\"").Append(reference).Append('"');
                arguments.Append(" \"").Append(sourcePath).Append('"');

                string output;
                int exitCode = SourceCompiler.RunCompiler(toolchain, arguments.ToString(),
                    directory, out output, CompileTimeoutMs);
                if (exitCode != 0 || !File.Exists(outputPath))
                {
                    string details = FormatCompilerErrors(output, sourcePath, expressionLine);
                    error = details.Length > 0
                        ? "eval compile failed:\n" + details
                        : "eval compile failed (compiler exit code " + exitCode + ")";
                    return false;
                }

                Assembly assembly = Assembly.Load(File.ReadAllBytes(outputPath));
                Type type = assembly.GetType(SnippetTypeName, false);
                MethodInfo method = type != null
                    ? type.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)
                    : null;
                if (method == null)
                {
                    error = "eval compile failed: compiled snippet has no entry point";
                    return false;
                }
                entryPoint = method;
                return true;
            }
            catch (TimeoutException ex)
            {
                error = "eval compile timeout: " + ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                error = "eval compile failed: " + ex.GetType().Name + ": " + ex.Message;
                return false;
            }
            finally
            {
                watch.Stop();
                elapsedMs = watch.ElapsedMilliseconds;
                if (directory != null)
                {
                    try { Directory.Delete(directory, true); } catch { }
                }
            }
        }

        internal static string BuildSource(string expression, out int expressionLine)
        {
            var sb = new StringBuilder(256);
            sb.Append("using System;\n");
            sb.Append("using System.Linq;\n");
            sb.Append("using GTABridge;\n");
            sb.Append("using GTABridge.Gameplay;\n");
            sb.Append("using GTABridge.ViceCity;\n");
            sb.Append("public static class ").Append(SnippetTypeName).Append('\n');
            sb.Append("{\n");
            sb.Append("    public static object Run()\n");
            sb.Append("    {\n");
            sb.Append("        return (\n");
            expressionLine = 11;
            sb.Append(expression).Append('\n');
            sb.Append("        );\n");
            sb.Append("    }\n");
            sb.Append("}\n");
            return sb.ToString();
        }

        private static string FormatCompilerErrors(string output, string sourcePath, int expressionLine)
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(output))
            {
                foreach (string rawLine in output.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0)
                        continue;
                    if (line.IndexOf("error", StringComparison.OrdinalIgnoreCase) < 0)
                        continue;

                    if (sourcePath != null && line.IndexOf(sourcePath, StringComparison.OrdinalIgnoreCase) >= 0)
                        line = line.Replace(sourcePath, Origin);
                    string fileName = string.IsNullOrEmpty(sourcePath) ? null : Path.GetFileName(sourcePath);
                    if (!string.IsNullOrEmpty(fileName) &&
                        line.IndexOf(fileName, StringComparison.OrdinalIgnoreCase) >= 0)
                        line = line.Replace(fileName, Origin);
                    line = RemapLineNumber(line, Origin, expressionLine);
                    if (sb.Length > 0)
                        sb.Append('\n');
                    sb.Append(line);
                    if (sb.Length > 4000)
                    {
                        sb.Append("\n... (compiler output truncated)");
                        break;
                    }
                }
            }
            if (sb.Length == 0 && !string.IsNullOrEmpty(output))
            {
                string fallback = output.Trim();
                if (fallback.Length > 1000)
                    fallback = fallback.Substring(0, 1000) + "...";
                sb.Append(fallback);
            }
            return sb.ToString();
        }

        /// <summary>Maps the wrapper template line number back to the expression's own lines.</summary>
        private static string RemapLineNumber(string line, string origin, int expressionLine)
        {
            int open = line.IndexOf('(');
            if (open < 0)
                return line;
            int comma = line.IndexOf(',', open + 1);
            int close = line.IndexOf(')', open + 1);
            if (comma < 0 || close < 0)
                return line;
            int lineNumber;
            if (!int.TryParse(line.Substring(open + 1, comma - open - 1).Trim(),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out lineNumber))
                return line;
            int mapped = lineNumber >= expressionLine ? lineNumber - expressionLine + 1 : 1;
            return line.Substring(0, open + 1) + mapped.ToString(CultureInfo.InvariantCulture) +
                line.Substring(comma);
        }
    }

    /// <summary>
    /// Executes a compiled eval snippet on the game thread and formats the result. Runtime
    /// exceptions become command errors; a native access violation is still fatal, which is
    /// why eval is opt-in and confirmed.
    /// </summary>
    internal static class DevConsoleEvalRunner
    {
        public const int MaxResultLength = 8192;

        public static bool TryExecute(MethodInfo entryPoint, out string text, out string error,
            out long elapsedMs)
        {
            text = null;
            error = null;
            elapsedMs = 0;
            var watch = Stopwatch.StartNew();
            try
            {
                if (entryPoint == null)
                {
                    error = "eval has no compiled entry point";
                    return false;
                }
                object result = entryPoint.Invoke(null, null);
                text = "= " + FormatResult(result);
                return true;
            }
            catch (TargetInvocationException ex)
            {
                Exception inner = ex.InnerException ?? ex;
                error = "eval runtime error: " + inner.GetType().Name + ": " + inner.Message;
                return false;
            }
            catch (Exception ex)
            {
                error = "eval runtime error: " + ex.GetType().Name + ": " + ex.Message;
                return false;
            }
            finally
            {
                watch.Stop();
                elapsedMs = watch.ElapsedMilliseconds;
            }
        }

        internal static string FormatResult(object value)
        {
            if (value == null)
                return "null";
            string formatted;
            IFormattable formattable = value as IFormattable;
            if (formattable != null)
                formatted = formattable.ToString(null, CultureInfo.InvariantCulture);
            else
                formatted = value.ToString();
            if (formatted == null)
                return "null";
            if (formatted.Length > MaxResultLength)
                formatted = formatted.Substring(0, MaxResultLength) + "... (truncated)";
            return formatted;
        }
    }
}
