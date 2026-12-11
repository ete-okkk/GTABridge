using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;

namespace GTABridge.Designer.Core
{
    /// <summary>
    /// Copies a project's build output to a temporary folder and lets the designer load the
    /// assemblies from there, so the ones in <c>bin\</c> stay free.
    /// </summary>
    /// <remarks>
    /// Windows maps a .NET assembly for the whole life of the process that loaded it:
    /// <c>Assembly.LoadFrom("…\mimenu.net.dll")</c> locks the file and the next
    /// <c>dotnet build</c> fails with <c>MSB3026/MSB3027</c> ("being used by another process").
    /// The designer never needs to write to the output, so it takes a copy (the same idea as the
    /// shadow copies of the test runners) and loads from the copy; the dev loop
    /// (<c>dev.ps1</c>) can then rebuild while the designer is open.
    /// <para>
    /// The folder is <c>%TEMP%\gtabridge-designer-shadow\&lt;pid&gt;</c>. At startup the folders of
    /// processes that no longer exist are removed, so one copy is left behind per session at most.
    /// .NET Framework cannot unload assemblies, so the files of the running session cannot be
    /// deleted until the designer exits; <see cref="Dispose"/> tries anyway and ignores the error.
    /// </para>
    /// </remarks>
    public sealed class AssemblyShadow : IDisposable
    {
        /// <summary>Folder that holds one subfolder per designer process.</summary>
        public static string RootDirectory
        {
            get { return Path.Combine(Path.GetTempPath(), "gtabridge-designer-shadow"); }
        }

        private bool _disposed;

        private AssemblyShadow(string directory)
        {
            Directory = directory;
        }

        /// <summary>Folder the copy lives in.</summary>
        public string Directory { get; }

        /// <summary>
        /// Copies <paramref name="outputDirectory"/> into a private folder and returns it.
        /// </summary>
        /// <exception cref="DesignerException">
        /// The folder is missing or a file could not be copied (a build in progress, for example).
        /// </exception>
        public static AssemblyShadow Create(string outputDirectory)
        {
            if (string.IsNullOrWhiteSpace(outputDirectory))
                throw new DesignerException("The project output folder is not known.");

            string source = Path.GetFullPath(outputDirectory).TrimEnd('\\', '/');
            if (!System.IO.Directory.Exists(source))
                throw new DesignerException("The project output folder was not found: " + source);

            RemoveDeadSessions();

            int processId = Process.GetCurrentProcess().Id;
            string target = Path.Combine(RootDirectory,
                processId.ToString(CultureInfo.InvariantCulture) + "-" +
                Guid.NewGuid().ToString("N").Substring(0, 8));
            TryDeleteDirectory(target);

            try
            {
                System.IO.Directory.CreateDirectory(target);
                CopyAll(source, target);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                TryDeleteDirectory(target);
                throw new DesignerException(
                    "The output could not be copied for the design session: " + ex.Message +
                    Environment.NewLine + Environment.NewLine +
                    "If a build is running, wait for it to finish and open the form again.", ex);
            }

            return new AssemblyShadow(target);
        }

        /// <summary>Full path of <paramref name="fileName"/> inside the copy.</summary>
        public string PathFor(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                throw new ArgumentException("A file name is required.", nameof(fileName));

            return Path.Combine(Directory, fileName);
        }

        /// <summary>Deletes the copy. The files of a running session are in use, so this is best effort.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            TryDeleteDirectory(Directory);
        }

        private static void CopyAll(string source, string target)
        {
            foreach (string directory in System.IO.Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
            {
                string relative = directory.Substring(source.Length).TrimStart('\\', '/');
                if (relative.StartsWith("ref", StringComparison.OrdinalIgnoreCase) &&
                    (relative.Length == 3 || relative[3] == '\\' || relative[3] == '/'))
                {
                    continue;
                }

                System.IO.Directory.CreateDirectory(Path.Combine(target, relative));
            }

            foreach (string file in System.IO.Directory.GetFiles(source, "*.*", SearchOption.AllDirectories))
            {
                string relative = file.Substring(source.Length).TrimStart('\\', '/');
                if (relative.StartsWith("ref\\", StringComparison.OrdinalIgnoreCase) ||
                    relative.StartsWith("ref/", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                // Symbols and XML docs are not needed to design; skipping them keeps the copy small
                // and avoids the PDB the compiler may still be writing.
                string extension = Path.GetExtension(file);
                if (string.Equals(extension, ".pdb", StringComparison.OrdinalIgnoreCase))
                    continue;

                string destination = Path.Combine(target, relative);
                CopyWithRetry(file, destination);
            }
        }

        private static void CopyWithRetry(string source, string destination)
        {
            const int attempts = 3;
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    File.Copy(source, destination, true);
                    return;
                }
                catch (IOException) when (attempt < attempts)
                {
                    // The build may be finishing a file: give it a moment.
                    Thread.Sleep(150 * attempt);
                }
            }
        }

        private static void RemoveDeadSessions()
        {
            try
            {
                if (!System.IO.Directory.Exists(RootDirectory))
                    return;

                foreach (string directory in System.IO.Directory.GetDirectories(RootDirectory))
                {
                    string name = Path.GetFileName(directory);
                    string owner = name.Split('-')[0];
                    int processId;
                    if (!int.TryParse(owner, NumberStyles.Integer, CultureInfo.InvariantCulture, out processId))
                    {
                        continue;
                    }

                    if (Process.GetCurrentProcess().Id == processId || IsRunning(processId))
                        continue;

                    TryDeleteDirectory(directory);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // A folder that cannot be inspected is not a reason to fail the session.
            }
        }

        private static bool IsRunning(int processId)
        {
            try
            {
                using (Process process = Process.GetProcessById(processId))
                    return !process.HasExited;
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        private static void TryDeleteDirectory(string directory)
        {
            try
            {
                if (System.IO.Directory.Exists(directory))
                    System.IO.Directory.Delete(directory, true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Loaded assemblies keep their files mapped until the process exits.
            }
        }
    }
}
