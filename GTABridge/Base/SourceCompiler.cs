using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace GTABridge
{
    /// <summary>
    /// Compiles in-memory plugin source code (the hot <c>.cs</c>/<c>.vb</c> path of
    /// <see cref="PluginsLoader"/>).
    ///
    /// <para>
    /// C# is compiled with <b>Roslyn</b> when the machine has a toolchain (Visual Studio's
    /// MSBuild or the .NET SDK), so a hot <c>.cs</c> plugin can use modern C# instead of the
    /// C# 5 that the .NET Framework <c>csc.exe</c> understands. Roslyn is executed
    /// <b>out of process</b>: no Roslyn assembly is loaded into <c>gta-vc.exe</c>, where a
    /// binding mismatch with the <c>System.Memory</c>/<c>System.Collections.Immutable</c>
    /// copies the SDK ships would be a <c>FileLoadException</c> at startup (the game has no
    /// <c>gta-vc.exe.config</c> to redirect versions).
    /// </para>
    /// <para>
    /// Without a toolchain the in-process framework provider is used as a fallback (C# 5) and
    /// the reason is reported, so a modder knows why interpolation or <c>nameof</c> do not
    /// compile. <c>GTABRIDGE_CSC</c> overrides the compiler path (a <c>csc.exe</c> or a
    /// <c>csc.dll</c>).
    /// </para>
    /// </summary>
    class SourceCompiler
    {
        public enum Lang
        {
            CSharp,
            VB
        }

        /// <summary>
        /// A hot source is compiled against the SDK file but loaded from the in-memory bytes,
        /// so the CLR cannot probe <c>GTABridge.dll</c> next to the temporary assembly (the SDK
        /// lives in the plugins folder and was loaded by the mixed-mode loader, not by name).
        /// Without this handler <see cref="Assembly.GetTypes"/> fails with a
        /// <see cref="ReflectionTypeLoadException"/> and the plugin never loads.
        /// </summary>
        static SourceCompiler()
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveSdkAssembly;
        }

        private static Assembly ResolveSdkAssembly(object sender, ResolveEventArgs args)
        {
            Assembly sdk = typeof(SourceCompiler).Assembly;
            AssemblyName requested;
            try
            {
                requested = new AssemblyName(args.Name);
            }
            catch (Exception)
            {
                return null; // malformed request: let the CLR report its own error
            }

            return string.Equals(requested.Name, sdk.GetName().Name,
                StringComparison.OrdinalIgnoreCase) ? sdk : null;
        }

        /// <summary>Maximum time a compiler process is given before it is killed.</summary>
        private const int CompilerTimeoutMilliseconds = 120000;

        /// <summary>
        /// Framework assemblies a plugin is compiled against, resolved to their real
        /// location so the compiler does not depend on csc.rsp defaults.
        /// </summary>
        private static readonly string[] DefaultReferences =
        {
            "mscorlib",
            "System",
            "System.Core",
            "System.Data",
            "System.Drawing",
            "System.Net.Http",
            "System.Numerics",
            "System.Windows.Forms",
            "System.Xml",
            "System.Xml.Linq",
            "Microsoft.CSharp"
        };

        #region Roslyn toolchain discovery
        /// <summary>How to start an out-of-process C# compiler.</summary>
        internal sealed class Toolchain
        {
            /// <summary>Executable to start (<c>csc.exe</c> or <c>dotnet.exe</c>).</summary>
            public readonly string FileName;

            /// <summary>Arguments placed before the real ones (e.g. <c>exec "…\csc.dll"</c>).</summary>
            public readonly string ArgumentPrefix;

            /// <summary>Human readable description, also logged at startup.</summary>
            public readonly string Description;

            public Toolchain(string fileName, string argumentPrefix, string description)
            {
                FileName = fileName;
                ArgumentPrefix = argumentPrefix;
                Description = description;
            }
        }

        private static readonly object LocateLock = new object();
        private static bool _located;
        private static Toolchain _toolchain;

        /// <summary>
        /// Description of the compiler used for hot C# sources, e.g. <c>Roslyn (.NET SDK)</c>
        /// or <c>CodeDom (C# 5)</c>. Logged at startup and asserted by the tests.
        /// </summary>
        public static string CSharpCompilerName
        {
            get
            {
                Toolchain toolchain = Locate();
                return toolchain != null ? toolchain.Description : "CodeDom (C# 5)";
            }
        }

        /// <summary>
        /// Compiler toolchain discovery shared with other out-of-process compilation paths
        /// (the DevConsole <c>eval</c> command). Returns null when no Roslyn is installed.
        /// </summary>
        internal static Toolchain LocateToolchain()
        {
            return Locate();
        }

        /// <summary>Framework + SDK references a compiled snippet/plugin needs.</summary>
        internal static IEnumerable<string> CompilationReferences()
        {
            return References();
        }

        private static Toolchain Locate()
        {
            lock (LocateLock)
            {
                if (!_located)
                {
                    _located = true;
                    _toolchain = FindToolchain();
                }
                return _toolchain;
            }
        }

        private static Toolchain FindToolchain()
        {
            // 1. Explicit override: GTABRIDGE_CSC can point to a csc.exe or a csc.dll.
            string explicitPath = Environment.GetEnvironmentVariable("GTABRIDGE_CSC");
            if (!string.IsNullOrEmpty(explicitPath))
            {
                explicitPath = Environment.ExpandEnvironmentVariables(explicitPath.Trim().Trim('"'));
                Toolchain explicitToolchain = Describe(explicitPath, "GTABRIDGE_CSC");
                if (explicitToolchain != null)
                    return explicitToolchain;
                PluginEventsManager.Report("SourceCompiler",
                    "GTABRIDGE_CSC does not point to a compiler that exists: " + explicitPath);
            }

            // 2. Visual Studio / MSBuild Roslyn. It runs on .NET Framework, so it is the most
            //    likely toolchain on a modder's machine and needs no dotnet in the PATH.
            foreach (string programFiles in ProgramFilesDirectories())
            {
                string visualStudio = Path.Combine(programFiles, "Microsoft Visual Studio");
                if (!Directory.Exists(visualStudio))
                    continue;

                foreach (string version in Directories(visualStudio))
                {
                    foreach (string edition in Directories(version))
                    {
                        string csc = Path.Combine(edition, "MSBuild", "Current", "Bin", "Roslyn", "csc.exe");
                        if (File.Exists(csc))
                            return new Toolchain(csc, string.Empty, "Roslyn (Visual Studio)");
                    }
                }
            }

            // 3. .NET SDK: newest one, started through dotnet.
            string dotnetRoot = Path.Combine(ProgramFilesDirectory(), "dotnet");
            string dotnet = Path.Combine(dotnetRoot, "dotnet.exe");
            if (!File.Exists(dotnet))
                dotnet = "dotnet";

            foreach (string sdk in NewestFirst(Directories(Path.Combine(dotnetRoot, "sdk"))))
            {
                string csc = Path.Combine(sdk, "Roslyn", "bincore", "csc.dll");
                if (File.Exists(csc))
                    return new Toolchain(dotnet, "exec \"" + csc + "\"", "Roslyn (.NET SDK)");
            }

            return null;
        }

        private static Toolchain Describe(string path, string source)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;

            if (path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                return new Toolchain(DotnetExecutable(), "exec \"" + path + "\"", "Roslyn (" + source + ")");

            return new Toolchain(path, string.Empty, "Roslyn (" + source + ")");
        }

        private static string DotnetExecutable()
        {
            string candidate = Path.Combine(ProgramFilesDirectory(), "dotnet", "dotnet.exe");
            return File.Exists(candidate) ? candidate : "dotnet";
        }

        private static IEnumerable<string> ProgramFilesDirectories()
        {
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

            if (!string.IsNullOrEmpty(programFiles))
                yield return programFiles;
            if (!string.IsNullOrEmpty(programFilesX86) &&
                !string.Equals(programFiles, programFilesX86, StringComparison.OrdinalIgnoreCase))
                yield return programFilesX86;
        }

        private static string ProgramFilesDirectory()
        {
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (!string.IsNullOrEmpty(programFiles))
                return programFiles;
            return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        }

        /// <summary>
        /// Immediate subdirectories; a missing or unreadable one is simply "no candidates"
        /// (the search runs inside the game process, an exception here would abort startup).
        /// </summary>
        private static string[] Directories(string path)
        {
            try
            {
                return Directory.Exists(path) ? Directory.GetDirectories(path) : new string[0];
            }
            catch
            {
                return new string[0];
            }
        }

        /// <summary>Newest first by <see cref="Version"/> of the directory name (11.0.100 &gt; 9.0.100).</summary>
        private static string[] NewestFirst(string[] directories)
        {
            var sorted = (string[])directories.Clone();
            Array.Sort(sorted, delegate (string left, string right)
            {
                Version leftVersion, rightVersion;
                bool leftParsed = Version.TryParse(Path.GetFileName(left), out leftVersion);
                bool rightParsed = Version.TryParse(Path.GetFileName(right), out rightVersion);

                if (leftParsed && rightParsed)
                    return rightVersion.CompareTo(leftVersion);
                if (leftParsed)
                    return -1;
                if (rightParsed)
                    return 1;
                return string.CompareOrdinal(right, left);
            });
            return sorted;
        }
        #endregion

        /// <summary>
        /// Compiles in-memory plugin source code.
        /// </summary>
        /// <param name="sourceCode">The plugin source itself (not a file name).</param>
        /// <param name="language">Language the source is written in.</param>
        /// <param name="displayName">Name used in error messages.</param>
        /// <returns>The compiled assembly, or null when compilation failed.</returns>
        public static Assembly Compile(string sourceCode, Lang language, string displayName = null)
        {
            if (string.IsNullOrWhiteSpace(sourceCode))
                return null;

            string origin = string.IsNullOrEmpty(displayName) ? language.ToString() : displayName;

            if (language == Lang.CSharp)
            {
                Toolchain toolchain = Locate();
                if (toolchain != null)
                {
                    try
                    {
                        return CompileWithRoslyn(toolchain, sourceCode, origin);
                    }
                    catch (Exception ex)
                    {
                        // The toolchain exists but could not run (permissions, antivirus, a
                        // timeout...): fall back instead of losing the plugin, and say so.
                        PluginEventsManager.Report(origin,
                            "Roslyn could not run (" + ex.Message + "); using the .NET Framework " +
                            "compiler instead (C# 5).");
                    }
                }
            }

            return CompileWithCodeDom(sourceCode, language, origin);
        }

        #region Roslyn (out of process)
        private static Assembly CompileWithRoslyn(Toolchain toolchain, string sourceCode, string origin)
        {
            string directory = Path.Combine(Path.GetTempPath(), "GTABridge",
                "hotcompile-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);

            try
            {
                string sourcePath = Path.Combine(directory, "Plugin.cs");
                string outputPath = Path.Combine(directory, "Plugin.dll");
                File.WriteAllText(sourcePath, sourceCode, new UTF8Encoding(false));

                var arguments = new StringBuilder();
                arguments.Append("/nologo /noconfig /target:library /platform:x86 /langversion:latest");
                arguments.Append(" /optimize+ /debug:pdbonly");
                arguments.Append(" /out:\"").Append(outputPath).Append('"');

                foreach (string reference in References())
                    arguments.Append(" /reference:\"").Append(reference).Append('"');

                arguments.Append(" \"").Append(sourcePath).Append('"');

                string output;
                int exitCode = RunCompiler(toolchain, arguments.ToString(), directory, out output);
                if (exitCode != 0 || !File.Exists(outputPath))
                {
                    ReportCompilerErrors(origin, sourcePath, output);
                    return null;
                }

                // Loaded from bytes: the temporary directory is removed in the finally block.
                // Nothing in the loader needs Assembly.Location (Settings uses the assembly
                // name), so the plugin behaves exactly like one compiled in memory.
                return Assembly.Load(File.ReadAllBytes(outputPath));
            }
            finally
            {
                TryDeleteDirectory(directory);
            }
        }

        private static IEnumerable<string> References()
        {
            foreach (string reference in DefaultReferences)
            {
                string path = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), reference + ".dll");
                // Only existing files: Roslyn is started with /noconfig, so a bare simple name
                // would not be resolved through csc.rsp like the CodeDom provider does.
                if (File.Exists(path))
                    yield return path;
            }

            // Plugins derive from VCPlugin/IIIPlugin/SAPlugin, so the SDK itself must be referenced.
            string sdkLocation = Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(sdkLocation))
                yield return sdkLocation;
        }

        internal static int RunCompiler(Toolchain toolchain, string arguments, string workingDirectory,
            out string output, int timeoutMilliseconds = CompilerTimeoutMilliseconds)
        {
            if (timeoutMilliseconds <= 0)
                timeoutMilliseconds = CompilerTimeoutMilliseconds;

            var startInfo = new ProcessStartInfo(toolchain.FileName)
            {
                Arguments = toolchain.ArgumentPrefix.Length == 0
                    ? arguments
                    : toolchain.ArgumentPrefix + " " + arguments,
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using (Process process = Process.Start(startInfo))
            {
                if (process == null)
                    throw new InvalidOperationException("could not start " + toolchain.FileName);

                // Both pipes are drained concurrently: reading one to the end before the other
                // deadlocks as soon as the compiler fills the buffer of the second.
                Task<string> standardOutput = process.StandardOutput.ReadToEndAsync();
                Task<string> standardError = process.StandardError.ReadToEndAsync();

                if (!process.WaitForExit(timeoutMilliseconds))
                {
                    try
                    {
                        process.Kill();
                    }
                    catch
                    {
                        // Already gone.
                    }
                    throw new TimeoutException("the compiler did not finish in " +
                        (timeoutMilliseconds / 1000) + " s.");
                }

                output = standardOutput.Result + standardError.Result;
                return process.ExitCode;
            }
        }

        private static void ReportCompilerErrors(string origin, string sourcePath, string output)
        {
            var message = new StringBuilder();
            message.AppendLine(string.Format("Failed to compile '{0}':", origin));

            bool reported = false;
            foreach (string line in output.Split('\n'))
            {
                string text = line.Trim();
                if (text.Length == 0)
                    continue;
                if (text.IndexOf("error", StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                // The compiler knows the temporary file; the modder knows the plugin file.
                message.Append("  ").AppendLine(text.Replace(sourcePath, origin));
                reported = true;
            }

            if (!reported)
                message.AppendLine(output);

            PluginEventsManager.Report(origin, message.ToString());
        }

        private static void TryDeleteDirectory(string directory)
        {
            try
            {
                Directory.Delete(directory, true);
            }
            catch
            {
                // The plugin was loaded from bytes; a leftover temp folder is harmless.
            }
        }
        #endregion

        #region CodeDom (in-process fallback, VB and C# 5)
        private static Assembly CompileWithCodeDom(string sourceCode, Lang language, string origin)
        {
            var compilerParams = new CompilerParameters
            {
                GenerateInMemory = true,
                IncludeDebugInformation = true,
                CompilerOptions = "/optimize"
            };

            foreach (string reference in DefaultReferences)
            {
                string path = Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), reference + ".dll");
                // Fall back to the simple name: csc resolves it through its response file.
                compilerParams.ReferencedAssemblies.Add(File.Exists(path) ? path : reference);
            }

            // Plugins derive from VCPlugin/IIIPlugin/SAPlugin, so the SDK itself must be referenced.
            string sdkLocation = Assembly.GetExecutingAssembly().Location;
            if (!string.IsNullOrEmpty(sdkLocation))
                compilerParams.ReferencedAssemblies.Add(sdkLocation);

            CodeDomProvider compiler;
            switch (language)
            {
                case Lang.VB:
                    compiler = new Microsoft.VisualBasic.VBCodeProvider();
                    break;
                default:
                    compiler = new Microsoft.CSharp.CSharpCodeProvider();
                    break;
            }

            using (compiler)
            {
                CompilerResults results = compiler.CompileAssemblyFromSource(compilerParams, sourceCode);

                if (!results.Errors.HasErrors)
                    return results.CompiledAssembly;

                var message = new StringBuilder();
                message.AppendLine(string.Format("Failed to compile '{0}':", origin));

                foreach (CompilerError error in results.Errors)
                {
                    if (error.IsWarning)
                        continue;
                    message.AppendLine(string.Format("  {0}({1},{2}): {3}: {4}",
                        origin, error.Line, error.Column, error.ErrorNumber, error.ErrorText));
                }

                // Reported to the log and the console. Never a modal dialog: a MessageBox
                // from inside the game process blocks the render thread and, when the game
                // is started windowed or minimised, looks like a freeze.
                PluginEventsManager.Report(origin, message.ToString());
            }

            return null;
        }
        #endregion
    }
}
