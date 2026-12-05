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
        /// Creacion sin ventana: mismo orquestador que el asistente. Pensada para la
        /// verificacion automatizada y la CI, no para el uso normal.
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
                    write(Strings.AppTitle + " (headless)");
                    var catalog = new PackageVersionCatalog();
                    var orchestrator = new CreationOrchestrator(new ProcessRunner(), catalog);
                    // Progress<T> despacha al thread pool y desordena el log; aqui se
                    // escribe en el mismo hilo que ejecuta dotnet.
                    var progress = new InlineProgress(write);

                    CreatePluginResult result = orchestrator.CreateAsync(
                        options.CreateRequest, progress, CancellationToken.None)
                        .GetAwaiter().GetResult();

                    write("");
                    write("RESULT project=" + result.ProjectDirectory);
                    write("RESULT csproj=" + result.CsprojPath);
                    write("RESULT pinned=" + result.PinnedVersion);
                    write("RESULT resolved=" + (result.ResolvedVersion ?? "(desconocida)"));
                    write("RESULT plugins=" + result.PluginsFolder);
                    write("RESULT duration=" + result.Duration.TotalSeconds.ToString("0.0") + "s");
                    foreach (string warning in result.Warnings)
                        write("RESULT warning=" + warning);

                    // Igual que la GUI: el proyecto queda en la lista al reabrir Studio.
                    var paths = new StudioPaths();
                    var store = new ProjectStore(paths.StateFile);
                    string loadWarning;
                    StudioState state = store.Load(out loadWarning);
                    if (loadWarning != null)
                        write("aviso: " + loadWarning);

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
                        write("Juego lanzado.");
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
                    write("ERROR inesperado: " + ex);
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
