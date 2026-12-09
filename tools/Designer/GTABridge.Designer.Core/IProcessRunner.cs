using System;

namespace GTABridge.Designer.Core
{
    /// <summary>The result of running an external process to completion.</summary>
    public sealed class ProcessResult
    {
        /// <summary>Creates a result from the values the runner captured.</summary>
        public ProcessResult(int exitCode, string standardOutput, string standardError)
        {
            ExitCode = exitCode;
            StandardOutput = standardOutput ?? string.Empty;
            StandardError = standardError ?? string.Empty;
        }

        /// <summary>Exit code of the process.</summary>
        public int ExitCode { get; }

        /// <summary>Everything the process wrote to stdout.</summary>
        public string StandardOutput { get; }

        /// <summary>Everything the process wrote to stderr.</summary>
        public string StandardError { get; }

        /// <summary>stdout followed by stderr, which is what a build log looks like.</summary>
        public string CombinedOutput
        {
            get
            {
                if (StandardOutput.Length == 0)
                    return StandardError;
                if (StandardError.Length == 0)
                    return StandardOutput;
                return StandardOutput + Environment.NewLine + StandardError;
            }
        }
    }

    /// <summary>
    /// Runs an external process and captures its output. It exists so the project host can be
    /// tested without invoking MSBuild.
    /// </summary>
    public interface IProcessRunner
    {
        /// <summary>Runs <paramref name="fileName"/> and waits for it.</summary>
        /// <exception cref="TimeoutException">The process did not finish in time.</exception>
        ProcessResult Run(string fileName, string arguments, string workingDirectory, TimeSpan timeout);
    }
}
