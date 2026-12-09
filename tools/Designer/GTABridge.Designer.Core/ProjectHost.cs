using System;
using System.ComponentModel;
using System.IO;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Builds a plugin project and reports where its assembly ended up.
    /// </summary>
    /// <remarks>
    /// The designer never guesses a <c>bin</c> folder: it runs <c>dotnet build</c> and then asks
    /// MSBuild for <c>TargetPath</c>, which is the same value the compiler used, whatever the
    /// project does with <c>OutputPath</c>, <c>AppendTargetFrameworkToOutputPath</c> or a custom
    /// assembly name. That is what makes <c>--project</c> enough and removes the Configuration
    /// dialog of the previous designer.
    /// </remarks>
    public sealed class ProjectHost
    {
        private static readonly TimeSpan DefaultTimeout = TimeSpan.FromMinutes(5);

        private readonly IProcessRunner _runner;
        private readonly string _dotnet;
        private readonly TimeSpan _timeout;

        /// <summary>Creates the host. Everything is injectable so the tests do not run MSBuild.</summary>
        public ProjectHost(IProcessRunner runner = null, string dotnetExecutable = null, TimeSpan? timeout = null)
        {
            _runner = runner ?? new SystemProcessRunner();
            _dotnet = string.IsNullOrEmpty(dotnetExecutable) ? "dotnet" : dotnetExecutable;
            _timeout = timeout.HasValue && timeout.Value > TimeSpan.Zero ? timeout.Value : DefaultTimeout;
        }

        /// <summary>
        /// Builds <paramref name="projectPath"/> in <paramref name="configuration"/> and returns
        /// the produced assembly.
        /// </summary>
        /// <exception cref="DesignerException">
        /// The path is not a project, the build fails, it times out or the assembly is missing.
        /// </exception>
        public ProjectOutput Build(string projectPath, string configuration)
        {
            string project = ValidateProject(projectPath);
            string config = string.IsNullOrEmpty(configuration) ? "Debug" : configuration;
            string directory = Path.GetDirectoryName(project);

            ProcessResult build = Run(
                "build \"" + project + "\" -c " + config + " --nologo -v:minimal",
                directory,
                "build");

            if (build.ExitCode != 0)
            {
                throw new DesignerException(
                    "The project did not build (exit code " + build.ExitCode + ")." +
                    Environment.NewLine + Environment.NewLine + Tail(build.CombinedOutput));
            }

            ProcessResult query = Run(
                "msbuild \"" + project + "\" -nologo -p:Configuration=" + config +
                " -getProperty:TargetPath -getProperty:TargetDir -getProperty:AssemblyName",
                directory,
                "MSBuild query");

            if (query.ExitCode != 0)
            {
                throw new DesignerException(
                    "MSBuild could not describe the project (exit code " + query.ExitCode + ")." +
                    Environment.NewLine + Environment.NewLine + Tail(query.CombinedOutput));
            }

            string targetPath = MSBuildJson.GetString(query.StandardOutput, "TargetPath");
            string assemblyName = MSBuildJson.GetString(query.StandardOutput, "AssemblyName");

            if (string.IsNullOrEmpty(targetPath))
                throw new DesignerException("MSBuild did not return TargetPath for '" + project + "'.");

            targetPath = Path.IsPathRooted(targetPath)
                ? Path.GetFullPath(targetPath)
                : Path.GetFullPath(Path.Combine(directory, targetPath));
            if (!File.Exists(targetPath))
                throw new DesignerException("The build finished but the assembly was not found: " + targetPath);

            return new ProjectOutput(project, config, assemblyName, targetPath);
        }

        private ProcessResult Run(string arguments, string workingDirectory, string what)
        {
            try
            {
                return _runner.Run(_dotnet, arguments, workingDirectory, _timeout);
            }
            catch (TimeoutException ex)
            {
                throw new DesignerException(
                    "The " + what + " did not finish within " + _timeout.TotalMinutes.ToString("0.#") + " minutes.", ex);
            }
            catch (Win32Exception ex)
            {
                throw new DesignerException(
                    "Could not run 'dotnet'. Install the .NET SDK 8 or newer and make sure it is on PATH.", ex);
            }
        }

        private static string ValidateProject(string projectPath)
        {
            if (string.IsNullOrWhiteSpace(projectPath))
                throw new DesignerException("No project was given.");

            string full;
            try
            {
                full = Path.GetFullPath(projectPath);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                throw new DesignerException("Invalid project path: " + projectPath, ex);
            }

            if (!File.Exists(full))
                throw new DesignerException("Project not found: " + full);

            if (!string.Equals(Path.GetExtension(full), ".csproj", StringComparison.OrdinalIgnoreCase))
                throw new DesignerException("Not a .csproj file: " + full);

            return full;
        }

        private static string Tail(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "(no output)";

            string[] lines = text.Replace("\r\n", "\n").Split('\n');

            int end = lines.Length;
            while (end > 0 && lines[end - 1].Trim().Length == 0)
                end--;

            const int max = 20;
            int start = Math.Max(0, end - max);
            if (start == end)
                return "(no output)";

            string tail = string.Join(Environment.NewLine, lines, start, end - start);
            if (start > 0)
                tail = "..." + Environment.NewLine + tail;

            return tail;
        }
    }
}
