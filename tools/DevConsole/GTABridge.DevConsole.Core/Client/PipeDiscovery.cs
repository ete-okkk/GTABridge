using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace GTABridge.DevConsole.Core.Client
{
    /// <summary>Discovers local GTABridge.DevConsole named pipes to attach manually.</summary>
    public static class PipeDiscovery
    {
        public static IReadOnlyList<string> ListPipes()
        {
            var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (string path in Directory.GetFiles(@"\\.\pipe\"))
                {
                    string name = Path.GetFileName(path);
                    if (name.StartsWith(Protocol.DevConsoleProtocol.PipeNamePrefix, StringComparison.OrdinalIgnoreCase))
                        names.Add(name);
                }
            }
            catch
            {
                // Pipe enumeration is best effort.
            }
            return names.ToArray();
        }

        public static IReadOnlyList<int> ListLivePids()
        {
            var pids = new List<int>();
            foreach (string name in ListPipes())
            {
                int pid;
                if (TryGetPid(name, out pid) && IsProcessAlive(pid))
                    pids.Add(pid);
            }
            pids.Sort();
            pids.Reverse();
            return pids;
        }

        public static bool TryGetPid(string pipeName, out int pid)
        {
            pid = 0;
            if (string.IsNullOrEmpty(pipeName))
                return false;
            string name = pipeName;
            if (name.StartsWith(Protocol.DevConsoleProtocol.PipePrefix, StringComparison.OrdinalIgnoreCase))
                name = name.Substring(Protocol.DevConsoleProtocol.PipePrefix.Length);
            if (!name.StartsWith(Protocol.DevConsoleProtocol.PipeNamePrefix, StringComparison.OrdinalIgnoreCase))
                return false;
            string suffix = name.Substring(Protocol.DevConsoleProtocol.PipeNamePrefix.Length);
            return int.TryParse(suffix, out pid) && pid > 0;
        }

        /// <summary>Chooses the newest live game session pipe, or null when none exists.</summary>
        public static string FindDefaultPipe()
        {
            foreach (int pid in ListLivePids())
                return Protocol.DevConsoleProtocol.PipeNamePrefix + pid;
            IReadOnlyList<string> all = ListPipes();
            return all.Count > 0 ? all[0] : null;
        }

        private static bool IsProcessAlive(int pid)
        {
            try
            {
                using (Process process = Process.GetProcessById(pid))
                    return !process.HasExited;
            }
            catch
            {
                return false;
            }
        }
    }
}
