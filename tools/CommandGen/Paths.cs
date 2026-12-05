using System;
using System.IO;

namespace GTABridge.CommandGen
{
    internal static class Paths
    {
        public static string RepoRoot
        {
            get
            {
                var dir = new DirectoryInfo(AppContext.BaseDirectory);
                while (dir != null)
                {
                    if (File.Exists(Path.Combine(dir.FullName, "GTABridge.sln")))
                        return dir.FullName;
                    dir = dir.Parent;
                }

                return Directory.GetCurrentDirectory();
            }
        }

        public static string DataDir
        {
            get { return Path.Combine(RepoRoot, "tools", "CommandGen", "data"); }
        }

        public static string GeneratedDir
        {
            get { return Path.Combine(RepoRoot, "GTABridge", "Gameplay", "Generated"); }
        }

        /// <summary>Datos revisados a mano (por ejemplo, la evidencia de los comandos `Verified`).</summary>
        public static string SpecDir
        {
            get { return Path.Combine(RepoRoot, "tools", "CommandGen", "spec"); }
        }

        public static string Doc(string name)
        {
            return Path.Combine(RepoRoot, "docs", name);
        }
    }
}
