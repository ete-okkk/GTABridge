using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace GTABridge.Studio.Core
{
    /// <summary>
    /// Orquesta el flujo de creacion de docs/studio.md §5: instalar plantilla, dotnet new,
    /// fijar version, local.props, build con Deploy y verificacion de la version resuelta.
    /// </summary>
    public sealed class CreationOrchestrator
    {
        private readonly DotnetProjectService _dotnet;
        private readonly PackageVersionCatalog _catalog;

        public CreationOrchestrator(IProcessRunner runner, PackageVersionCatalog catalog = null)
        {
            _dotnet = new DotnetProjectService(
                runner ?? throw new ArgumentNullException(nameof(runner)));
            _catalog = catalog;
        }

        public async Task<CreatePluginResult> CreateAsync(
            CreatePluginRequest request,
            IProgress<string> progress,
            CancellationToken cancellationToken)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            Stopwatch total = Stopwatch.StartNew();
            var warnings = new List<string>();

            request.Validate();

            GameLocation game = GameInstall.Resolve(request.GameFolder);
            if (!game.HasExpectedSize)
            {
                warnings.Add(GameInstall.DescribeSize(game));
                Report(progress, warnings[warnings.Count - 1]);
            }

            WriteProbeResult probe = GameInstall.ProbeWrite(game.PluginsFolder);
            if (!probe.CanWrite)
            {
                throw new StudioException(probe.Error) { NeedsElevation = true };
            }

            string target = request.TargetDirectory;
            string parent = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(parent))
                Directory.CreateDirectory(parent);

            bool hasCsproj = Directory.Exists(target)
                && Directory.GetFiles(target, "*.csproj", SearchOption.TopDirectoryOnly).Length > 0;

            if (!hasCsproj && Directory.Exists(target)
                && Directory.EnumerateFileSystemEntries(target).Any())
            {
                throw new StudioException(
                    "La carpeta '" + target + "' ya existe y no esta vacia. Elige otra carpeta o " +
                    "vacíala antes de crear el plugin.");
            }

            Report(progress, "[1/6] Comprobando el SDK de .NET...");
            Version sdk = await _dotnet.GetSdkVersionAsync(progress, cancellationToken).ConfigureAwait(false);
            Report(progress, "SDK " + sdk + " detectado.");
            cancellationToken.ThrowIfCancellationRequested();

            Report(progress, "[2/6] Instalando la plantilla...");
            await InstallTemplateAsync(request, warnings, progress, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            string csprojPath;
            if (hasCsproj)
            {
                csprojPath = Directory.GetFiles(target, "*.csproj", SearchOption.TopDirectoryOnly)
                    .OrderBy(p => p.Length).First();
                Report(progress, "Proyecto existente reutilizado (reanudacion): " + csprojPath);
            }
            else
            {
                Report(progress, "[3/6] Generando el proyecto '" + request.Name + "'...");
                ProcessRunResult created = await _dotnet.RunAsync(
                    DotnetCommands.NewPlugin(request.Name, request.Author, target),
                    progress, cancellationToken).ConfigureAwait(false);

                if (!created.Succeeded)
                {
                    throw new StudioException(
                        "No se pudo crear el proyecto con 'dotnet new gtabridge-plugin'.\n" +
                        DotnetProjectService.Tail(created.CombinedOutput));
                }

                if (!Directory.Exists(target))
                    throw new StudioException("dotnet new no creo la carpeta '" + target + "'.");

                csprojPath = Directory.GetFiles(target, "*.csproj", SearchOption.TopDirectoryOnly)
                    .OrderBy(p => p.Length).FirstOrDefault();
                if (csprojPath == null)
                {
                    throw new StudioException(
                        "La plantilla no genero ningun .csproj en '" + target + "'. Revisa la salida de dotnet.");
                }
            }
            cancellationToken.ThrowIfCancellationRequested();

            Report(progress, "[4/6] Fijando la version " + request.EffectiveVersionSpec +
                " y escribiendo local.props...");

            string previous = CsprojPatcher.PatchPackageVersion(csprojPath, request.EffectiveVersionSpec);
            Report(progress, "  " + Path.GetFileName(csprojPath) + ": " + previous + " -> " +
                request.EffectiveVersionSpec);

            LocalProps.Write(target, game.PluginsFolder);
            Report(progress, "  local.props -> " + game.PluginsFolder);

            string sampleId = request.SampleId == null ? string.Empty : request.SampleId.Trim();
            if (sampleId.Length > 0 || request.BaseKind == PluginBaseKind.Script)
            {
                // Sin ejemplo, un Script no puede salir de la plantilla (que trae un IPlugin):
                // se escribe el esqueleto de Samples.Empty con la base elegida.
                string sample = sampleId.Length > 0 ? sampleId : Samples.Empty;
                string samplePath = Samples.Write(
                    target, sample, request.Name, request.Author, request.BaseKind);
                if (samplePath != null)
                {
                    string what = sampleId.Length > 0
                        ? "ejemplo '" + sample + "'"
                        : "base '" + request.BaseKind + "'";
                    Report(progress, "  " + what + " -> " + Path.GetFileName(samplePath));
                }
            }
            cancellationToken.ThrowIfCancellationRequested();

            Report(progress, "[5/6] Compilando y desplegando...");
            ProcessRunResult build = await _dotnet.BuildAsync(
                csprojPath, true, progress, cancellationToken).ConfigureAwait(false);

            if (!build.Succeeded)
            {
                throw new StudioException(
                    "El build con Deploy fallo. Revisa la salida de dotnet.\n" +
                    DotnetProjectService.Tail(build.CombinedOutput));
            }

            Report(progress, "[6/6] Verificando la version resuelta...");
            string resolved = await _dotnet.GetResolvedVersionAsync(
                csprojPath, progress, cancellationToken).ConfigureAwait(false);

            if (resolved == null)
            {
                warnings.Add("No se pudo leer la version resuelta de " + PackageVersions.PackageId +
                    "; revisa el log del build.");
            }
            else if (!Matches(request, resolved))
            {
                warnings.Add("La version resuelta (" + resolved + ") no coincide con la fijada (" +
                    request.EffectiveVersionSpec + "). Se limpia la cache HTTP y se reintenta.");

                await _dotnet.ClearHttpCacheAsync(progress, cancellationToken).ConfigureAwait(false);
                await _dotnet.RestoreAsync(csprojPath, progress, cancellationToken).ConfigureAwait(false);

                ProcessRunResult retry = await _dotnet.BuildAsync(
                    csprojPath, true, progress, cancellationToken).ConfigureAwait(false);
                if (!retry.Succeeded)
                {
                    throw new StudioException(
                        "El build de reintento fallo tras limpiar la cache.\n" +
                        DotnetProjectService.Tail(retry.CombinedOutput));
                }

                resolved = await _dotnet.GetResolvedVersionAsync(
                    csprojPath, progress, cancellationToken).ConfigureAwait(false);

                if (resolved != null && !Matches(request, resolved))
                {
                    warnings.Add("Sigue resolviendose " + resolved + " en lugar de " +
                        request.EffectiveVersionSpec + ". Revisa las fuentes de NuGet antes de publicar.");
                }
            }

            total.Stop();

            foreach (string warning in warnings)
                Report(progress, "aviso: " + warning);

            return new CreatePluginResult
            {
                ProjectName = request.Name,
                CsprojPath = csprojPath,
                ProjectDirectory = target,
                PinnedVersion = request.EffectiveVersionSpec,
                ResolvedVersion = resolved,
                PluginsFolder = game.PluginsFolder,
                Duration = total.Elapsed,
                Warnings = { }
            }.WithWarnings(warnings);
        }

        private static bool Matches(CreatePluginRequest request, string resolved)
        {
            return PackageVersions.MatchesSpec(request.EffectiveVersionSpec, resolved);
        }

        private async Task InstallTemplateAsync(
            CreatePluginRequest request,
            List<string> warnings,
            IProgress<string> progress,
            CancellationToken cancellationToken)
        {
            string exact = request.UsesLatestVersion ? null : request.VersionSpec.Trim();

            if (exact != null)
            {
                ProcessRunResult result = await _dotnet.RunAsync(
                    DotnetCommands.InstallTemplate(exact), progress, cancellationToken).ConfigureAwait(false);
                if (result.Succeeded || IsAlreadyInstalled(result))
                {
                    if (!result.Succeeded)
                        Report(progress, "La plantilla " + exact + " ya estaba instalada.");
                    return;
                }

                string message = "No se pudo instalar la plantilla " + exact +
                    "; se prueba la ultima disponible.";
                warnings.Add(message);
                Report(progress, "aviso: " + message);
            }

            ProcessRunResult latest = await _dotnet.RunAsync(
                DotnetCommands.InstallTemplate(null), progress, cancellationToken).ConfigureAwait(false);
            if (latest.Succeeded || IsAlreadyInstalled(latest))
                return;

            ProcessRunResult installed = await _dotnet.RunAsync(
                DotnetCommands.ListTemplates(), progress, cancellationToken).ConfigureAwait(false);

            if (installed.Succeeded
                && installed.CombinedOutput.IndexOf("gtabridge-plugin", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                warnings.Add("Sin conexion: se usa la plantilla gtabridge-plugin ya instalada.");
                Report(progress, "aviso: " + warnings[warnings.Count - 1]);
                return;
            }

            throw new StudioException(
                "No se pudo instalar la plantilla gtabridge-plugin. Comprueba la conexion o instala " +
                "GTABridge.VC.Templates a mano.\n" +
                DotnetProjectService.Tail(latest.CombinedOutput));
        }

        private static void Report(IProgress<string> progress, string line)
        {
            if (progress != null)
                progress.Report(line);
        }

        /// <summary>
        /// `dotnet new install` devuelve 106 cuando la plantilla ya esta instalada. Para
        /// Studio eso es exito: la version pedida es la que se va a usar.
        /// </summary>
        private static bool IsAlreadyInstalled(ProcessRunResult result)
        {
            if (result.ExitCode == 106)
                return true;

            string text = result.CombinedOutput;
            return text.IndexOf("ya se ha instalado", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("already installed", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }

    internal static class CreatePluginResultExtensions
    {
        public static CreatePluginResult WithWarnings(this CreatePluginResult result, IEnumerable<string> warnings)
        {
            foreach (string warning in warnings)
                result.Warnings.Add(warning);
            return result;
        }
    }
}
