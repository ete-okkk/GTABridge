using System;
using System.IO;

namespace GTASDK.CommandGen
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
                    if (File.Exists(Path.Combine(dir.FullName, "GTASDK.NET.sln")))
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
            get { return Path.Combine(RepoRoot, "GTASDKNET", "Gameplay", "Generated"); }
        }

        public static string Doc(string name)
        {
            return Path.Combine(RepoRoot, "docs", name);
        }
    }
}
