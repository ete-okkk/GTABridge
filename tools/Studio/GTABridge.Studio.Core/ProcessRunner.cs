using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace GTABridge.Studio.Core
{
    /// <summary>External command described with ArgumentList (never a concatenated line).</summary>
    public sealed class ProcessRunRequest
    {
        public ProcessRunRequest(string fileName = "dotnet")
        {
            FileName = fileName;
        }

        public string FileName { get; set; }
        public List<string> Arguments { get; } = new List<string>();
        public string WorkingDirectory { get; set; }
        public Dictionary<string, string> Environment { get; } = new Dictionary<string, string>();

        /// <summary>Representation for the log; informational only, it is not executed.</summary>
        public string ToDisplayString()
        {
            var builder = new StringBuilder(FileName);
            foreach (string argument in Arguments)
            {
                builder.Append(' ');
                builder.Append(Quote(argument));
            }
            return builder.ToString();
        }

        private static string Quote(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "\"\"";
            return value.IndexOf(' ') >= 0 || value.IndexOf('"') >= 0
                ? "\"" + value.Replace("\"", "\\\"") + "\""
                : value;
        }
    }

    public sealed class ProcessRunResult
    {
        public ProcessRunResult(int exitCode, string standardOutput, string standardError, TimeSpan duration)
        {
            ExitCode = exitCode;
            StandardOutput = standardOutput ?? string.Empty;
            StandardError = standardError ?? string.Empty;
            Duration = duration;
        }

        public int ExitCode { get; }
        public string StandardOutput { get; }
        public string StandardError { get; }
        public TimeSpan Duration { get; }
        public bool Succeeded { get { return ExitCode == 0; } }

        public string CombinedOutput
        {
            get
            {
                if (string.IsNullOrWhiteSpace(StandardError))
                    return StandardOutput;
                if (string.IsNullOrWhiteSpace(StandardOutput))
                    return StandardError;
                return StandardOutput.TrimEnd() + Environment.NewLine + StandardError;
            }
        }
    }

    public interface IProcessRunner
    {
        Task<ProcessRunResult> RunAsync(
            ProcessRunRequest request,
            IProgress<string> output,
            CancellationToken cancellationToken);
    }

    /// <summary>
    /// Runs processes with streamed output, exit code and a cancellation that kills the
    /// whole tree (dotnet leaves children such as MSBuild/VBCSCompiler).
    /// </summary>
    public sealed class ProcessRunner : IProcessRunner
    {
        public async Task<ProcessRunResult> RunAsync(
            ProcessRunRequest request,
            IProgress<string> output,
            CancellationToken cancellationToken)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            var startInfo = new ProcessStartInfo
            {
                FileName = request.FileName,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = new UTF8Encoding(false),
                StandardErrorEncoding = new UTF8Encoding(false)
            };

            if (!string.IsNullOrEmpty(request.WorkingDirectory))
                startInfo.WorkingDirectory = request.WorkingDirectory;

            foreach (string argument in request.Arguments)
                startInfo.ArgumentList.Add(argument);

            foreach (KeyValuePair<string, string> pair in request.Environment)
                startInfo.Environment[pair.Key] = pair.Value;

            var standardOutput = new StringBuilder();
            var standardError = new StringBuilder();
            var stopwatch = Stopwatch.StartNew();

            using (var process = new Process { StartInfo = startInfo })
            {
                try
                {
                    process.Start();
                }
                catch (Exception ex)
                {
                    throw new StudioException(Localization.M(
                        "No se pudo ejecutar '{0}': {1}",
                        "Could not run '{0}': {1}", request.FileName, ex.Message), ex);
                }

                Task stdout = PumpAsync(process.StandardOutput, standardOutput, output);
                Task stderr = PumpAsync(process.StandardError, standardError, output);

                try
                {
                    await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    TryKillTree(process);
                    try
                    {
                        await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
                    }
                    catch (Exception)
                    {
                    }
                    throw;
                }

                await Task.WhenAll(stdout, stderr).ConfigureAwait(false);
                stopwatch.Stop();

                return new ProcessRunResult(
                    process.ExitCode, standardOutput.ToString(), standardError.ToString(), stopwatch.Elapsed);
            }
        }

        private static async Task PumpAsync(
            StreamReader reader, StringBuilder sink, IProgress<string> output)
        {
            string line;
            while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
            {
                sink.AppendLine(line);
                if (output != null)
                    output.Report(line);
            }
        }

        private static void TryKillTree(Process process)
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(true);
            }
            catch (Exception)
            {
                // If it already died or cannot be killed, the WaitForExit above finishes.
            }
        }
    }
}
