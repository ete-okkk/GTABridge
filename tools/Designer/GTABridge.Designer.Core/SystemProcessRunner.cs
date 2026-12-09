using System;
using System.Diagnostics;
using System.Text;
using System.Threading;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// <see cref="IProcessRunner"/> on top of <see cref="Process"/>. It hides the console window,
    /// reads stdout and stderr at the same time (a build writes both) and kills the process when
    /// the timeout expires.
    /// </summary>
    public sealed class SystemProcessRunner : IProcessRunner
    {
        /// <inheritdoc />
        public ProcessResult Run(string fileName, string arguments, string workingDirectory, TimeSpan timeout)
        {
            if (string.IsNullOrEmpty(fileName))
                throw new ArgumentException("A process name is required.", nameof(fileName));

            ProcessStartInfo startInfo = new ProcessStartInfo(fileName, arguments ?? string.Empty)
            {
                WorkingDirectory = workingDirectory ?? string.Empty,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                // The .NET SDK writes UTF-8 when its output is redirected.
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using (Process process = new Process())
            {
                process.StartInfo = startInfo;

                StringBuilder output = new StringBuilder();
                StringBuilder error = new StringBuilder();
                using (ManualResetEventSlim outputDone = new ManualResetEventSlim(false))
                using (ManualResetEventSlim errorDone = new ManualResetEventSlim(false))
                {
                    process.OutputDataReceived += delegate (object sender, DataReceivedEventArgs e)
                    {
                        if (e.Data == null)
                            outputDone.Set();
                        else
                            output.AppendLine(e.Data);
                    };
                    process.ErrorDataReceived += delegate (object sender, DataReceivedEventArgs e)
                    {
                        if (e.Data == null)
                            errorDone.Set();
                        else
                            error.AppendLine(e.Data);
                    };

                    if (!process.Start())
                        throw new DesignerException("Could not start '" + fileName + "'.");

                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();

                    int milliseconds = timeout <= TimeSpan.Zero ? Timeout.Infinite : (int)Math.Min(int.MaxValue, timeout.TotalMilliseconds);
                    if (!process.WaitForExit(milliseconds))
                    {
                        try
                        {
                            process.Kill();
                        }
                        catch (InvalidOperationException)
                        {
                            // Already gone between the timeout and the kill.
                        }

                        throw new TimeoutException(
                            "'" + fileName + "' did not finish within " + timeout.TotalMinutes.ToString("0.#") + " minutes.");
                    }

                    // The exit event fires before the asynchronous readers drain the buffers.
                    outputDone.Wait(TimeSpan.FromSeconds(5));
                    errorDone.Wait(TimeSpan.FromSeconds(5));

                    return new ProcessResult(process.ExitCode, output.ToString(), error.ToString());
                }
            }
        }
    }
}
