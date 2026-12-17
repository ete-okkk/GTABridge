using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GTABridge.Studio.Core;

namespace GTABridge.Studio
{
    internal static class Headless
    {
        /// <summary>
        /// Windowless creation: same orchestrator as the wizard. Intended for automated
        /// verification and CI, not for normal use.
        /// </summary>
        public static int Run(StudioOptions options)
        {
            string logPath = options.LogPath ?? new StudioPaths().HeadlessLogFile;
            string directory = Path.GetDirectoryName(logPath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            using (var writer = new StreamWriter(logPath, false, new UTF8Encoding(false)))
            {
                writer.AutoFlush = true;
                Action<string> write = line =>
                {
                    string stamped = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + line;
                    lock (writer)
                    {
                        writer.WriteLine(stamped);
                    }
                    try
                    {
                        Console.WriteLine(stamped);
                    }
                    catch (Exception)
                    {
                    }
                };

                try
                {
                    // The active language also rules the orchestrator messages.
                    var paths = new StudioPaths();
                    var store = new ProjectStore(paths.StateFile);
                    string loadWarning;
                    StudioState state = store.Load(out loadWarning);
                    Localization.Current = state.Settings.Language;

                    write(Strings.AppTitle + " (headless)");
                    if (loadWarning != null)
                        write(Localization.M("aviso: {0}", "warning: {0}", loadWarning));

                    var catalog = PackageVersionCatalog.CreateDefault();
                    var orchestrator = new CreationOrchestrator(new ProcessRunner(), catalog);
                    // Progress<T> dispatches to the thread pool and scrambles the log; here it is
                    // written on the same thread that runs dotnet.
                    var progress = new InlineProgress(write);

                    CreatePluginResult result = orchestrator.CreateAsync(
                        options.CreateRequest, progress, CancellationToken.None)
                        .GetAwaiter().GetResult();

                    write("");
                    write("RESULT project=" + result.ProjectDirectory);
                    write("RESULT csproj=" + result.CsprojPath);
                    write("RESULT pinned=" + result.PinnedVersion);
                    write("RESULT resolved=" + (result.ResolvedVersion ??
                        Localization.M("(desconocida)", "(unknown)")));
                    write("RESULT plugins=" + result.PluginsFolder);
                    write("RESULT duration=" + result.Duration.TotalSeconds.ToString("0.0") + "s");
                    foreach (string warning in result.Warnings)
                        write("RESULT warning=" + warning);

                    // Same as the GUI: the project stays in the list when Studio is reopened.
                    ProjectDetails details = ProjectInspector.Inspect(result.CsprojPath, state.Settings);
                    ProjectEntry entry = ProjectInspector.ToEntry(details);
                    entry.LastBuildUtc = DateTimeOffset.UtcNow;
                    store.Upsert(state, entry);
                    store.Save(state);
                    write("RESULT saved=" + paths.StateFile);

                    if (options.LaunchGame)
                    {
                        GameLocation game = GameInstall.Resolve(options.CreateRequest.GameFolder);
                        GameInstall.Launch(game, options.ShowConsole);
                        write(Strings.GameLaunched);
                    }

                    write("OK");
                    return 0;
                }
                catch (StudioException ex)
                {
                    write("ERROR: " + ex.Message);
                    return 1;
                }
                catch (Exception ex)
                {
                    write(Strings.UnexpectedError + ex);
                    return 1;
                }
            }
        }
    }

    internal sealed class InlineProgress : IProgress<string>
    {
        private readonly Action<string> _write;

        public InlineProgress(Action<string> write)
        {
            _write = write;
        }

        public void Report(string value)
        {
            _write(value);
        }
    }
}
