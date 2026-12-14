using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using GTABridge;
using Xunit;

// The SDK is static state (Diagnostics, GameInfo, Addr, GameEvents): the tests cannot run in
// parallel or they overwrite each other's env vars and the active address table.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace GTABridge.Tests
{
    /// <summary>Helpers shared by the test classes.</summary>
    internal static class TestSupport
    {
        /// <summary>Creates an empty, unique directory under the system temp folder.</summary>
        public static string NewTempDirectory(string tag)
        {
            string path = Path.Combine(Path.GetTempPath(), "GTABridge.Tests",
                tag + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(path);
            return path;
        }

        /// <summary>
        /// Reads a file the SDK still has open for writing. File.ReadAllText opens with
        /// FileShare.Read, which conflicts with the writer's access, so the share mode has
        /// to include Write here too.
        /// </summary>
        public static string ReadShared(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
                return reader.ReadToEnd();
        }

        public static int CountOccurrences(string text, string needle)
        {
            int count = 0, index = 0;
            while ((index = text.IndexOf(needle, index, StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += needle.Length;
            }
            return count;
        }

        /// <summary>
        /// Puts Diagnostics back into "not initialised" so the next call re-reads the
        /// environment. Diagnostics.Init is deliberately once-per-process (it is the real
        /// startup path); the tests need to run that same startup several times with
        /// different switches, which is what this helper allows.
        /// </summary>
        public static void ResetDiagnostics()
        {
            const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Static;
            Type type = typeof(Diagnostics);

            var writer = (StreamWriter)type.GetField("_writer", Flags).GetValue(null);
            if (writer != null)
            {
                try { writer.Flush(); } catch { }
                try { writer.Dispose(); } catch { }
            }

            type.GetField("_writer", Flags).SetValue(null, null);
            type.GetField("_initialised", Flags).SetValue(null, false);
            type.GetField("_logFile", Flags).SetValue(null, null);
            type.GetField("_directory", Flags).SetValue(null, null);
            type.GetField("_logDirOverride", Flags).SetValue(null, null);

            var crumbs = (Queue<string>)type.GetField("Breadcrumbs", Flags).GetValue(null);
            crumbs.Clear();

            var once = (System.Collections.IDictionary)type.GetField("OnceEntries", Flags).GetValue(null);
            once.Clear();

            var recent = (Queue<string>)type.GetField("Recent", Flags).GetValue(null);
            recent.Clear();

            type.GetField("_pluginContext", Flags).SetValue(null, null);
        }

        /// <summary>
        /// Puts the Gameplay runtime back in "not attached". Raising a real catalog event from a
        /// test (RestartGame) runs its CaptureGameThread handler, which marks the runtime as
        /// attached; the next Wait would then read CTimer at an address that only exists inside
        /// gta-vc.exe and fault the test host.
        /// </summary>
        public static void ResetGameplayRuntime()
        {
            typeof(GTABridge.Gameplay.GameplayRuntime)
                .GetField("_attached", BindingFlags.NonPublic | BindingFlags.Static)
                .SetValue(null, false);
        }

        /// <summary>
        /// Marks the runtime as attached without a game, so the world-generation checks can be
        /// exercised by pure tests (they never read game memory: only handle arithmetic).
        /// </summary>
        public static void SetGameplayAttached(bool attached)
        {
            typeof(GTABridge.Gameplay.GameplayRuntime)
                .GetField("_attached", BindingFlags.NonPublic | BindingFlags.Static)
                .SetValue(null, attached);
        }

        /// <summary>Reads <c>GameEvents.GameGeneration</c> for a test that fakes a load.</summary>
        public static int WorldGeneration()
        {
            return (int)typeof(GameEvents)
                .GetField("_gameGeneration", BindingFlags.NonPublic | BindingFlags.Static)
                .GetValue(null);
        }

        /// <summary>Writes <c>GameEvents.GameGeneration</c>; used only by the staleness test.</summary>
        public static void SetWorldGeneration(int generation)
        {
            typeof(GameEvents)
                .GetField("_gameGeneration", BindingFlags.NonPublic | BindingFlags.Static)
                .SetValue(null, generation);
        }

        /// <summary>
        /// Sets the thread the runtime considers the game thread. <c>-1</c> means "nobody", so a
        /// call from the test thread takes the queued path instead of running inline.
        /// </summary>
        public static void SetGameThread(int threadId)
        {
            typeof(GTABridge.Gameplay.GameplayRuntime)
                .GetField("_gameThreadId", BindingFlags.NonPublic | BindingFlags.Static)
                .SetValue(null, threadId);
        }

        /// <summary>Sets environment variables for the duration of a <c>using</c> block.</summary>
        public sealed class EnvScope : IDisposable
        {
            private readonly List<KeyValuePair<string, string>> _saved = new List<KeyValuePair<string, string>>();

            public EnvScope(params string[] nameValuePairs)
            {
                if (nameValuePairs.Length % 2 != 0)
                    throw new ArgumentException("pairs of name/value expected", "nameValuePairs");

                for (int i = 0; i < nameValuePairs.Length; i += 2)
                {
                    string name = nameValuePairs[i];
                    _saved.Add(new KeyValuePair<string, string>(name, Environment.GetEnvironmentVariable(name)));
                    Environment.SetEnvironmentVariable(name, nameValuePairs[i + 1]);
                }
            }

            public void Dispose()
            {
                for (int i = _saved.Count - 1; i >= 0; i--)
                    Environment.SetEnvironmentVariable(_saved[i].Key, _saved[i].Value);
            }
        }

        /// <summary>
        /// Path of a real gta-vc.exe, or null. GTABRIDGE_VC_EXE wins; otherwise the standard
        /// install path is tried. Tests that need the binary return early when this is null
        /// (the CI image has no game installed).
        /// </summary>
        public static string FindGameExecutable()
        {
            string fromEnvironment = Environment.GetEnvironmentVariable("GTABRIDGE_VC_EXE");
            if (!string.IsNullOrEmpty(fromEnvironment) && File.Exists(fromEnvironment))
                return fromEnvironment;

            string standard = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                "Grand Theft Auto Vice City", "gta-vc.exe");

            return File.Exists(standard) ? standard : null;
        }
    }
}
