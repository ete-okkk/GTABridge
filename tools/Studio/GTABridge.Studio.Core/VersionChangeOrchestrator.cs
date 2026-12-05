using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace GTABridge.Studio.Core
{
    public sealed class VersionChangeResult
    {
        public string PreviousSpec { get; set; }
        public string NewSpec { get; set; }
        public string ResolvedVersion { get; set; }
        public bool Changed { get; set; }
        public List<string> Warnings { get; } = new List<string>();
    }

    /// <summary>
    /// Cambia la version de <c>GTABridge.VC</c> de un proyecto existente: parchea el .csproj,
    /// restaura, verifica la version resuelta y revierte si algo falla (docs/studio.md §13).
    /// </summary>
    public sealed class VersionChangeOrchestrator
    {
        private readonly DotnetProjectService _dotnet;

        public VersionChangeOrchestrator(IProcessRunner runner)
        {
            _dotnet = new DotnetProjectService(
                runner ?? throw new ArgumentNullException(nameof(runner)));
        }

        public async Task<VersionChangeResult> ChangeAsync(
            string csprojPath,
            string versionSpec,
            IProgress<string> progress,
            CancellationToken cancellationToken)
        {
            string spec = (versionSpec ?? string.Empty).Trim();
            if (!PackageVersions.IsValidSpec(spec))
            {
                throw new StudioException(
                    "La version '" + versionSpec + "' no es valida. Usa '1.*' o una version como 1.0.1.");
            }

            string full = ProjectInspector.ResolveCsproj(csprojPath);
            string previous = CsprojPatcher.ReadPinnedVersion(full);
            if (previous == null)
            {
                throw new StudioException(
                    "El proyecto no referencia " + PackageVersions.PackageId +
                    ". No se ha tocado el .csproj.");
            }

            var result = new VersionChangeResult { PreviousSpec = previous, NewSpec = spec };
            if (string.Equals(previous, spec, StringComparison.OrdinalIgnoreCase))
            {
                Report(progress, "La version ya es " + spec + "; no hay cambios.");
                result.Changed = false;
                result.ResolvedVersion = await _dotnet.GetResolvedVersionAsync(
                    full, progress, cancellationToken).ConfigureAwait(false);
                return result;
            }

            byte[] backup = File.ReadAllBytes(full);

            try
            {
                Report(progress, "[1/3] Fijando " + spec + " en " + Path.GetFileName(full) + "...");
                CsprojPatcher.PatchPackageVersion(full, spec);
                Report(progress, "  " + previous + " -> " + spec);
                cancellationToken.ThrowIfCancellationRequested();

                Report(progress, "[2/3] Restaurando paquetes...");
                ProcessRunResult restore = await _dotnet.RestoreAsync(
                    full, progress, cancellationToken).ConfigureAwait(false);
                if (!restore.Succeeded)
                {
                    throw new StudioException(
                        "El restore fallo (codigo " + restore.ExitCode + "). Se restaura la version " +
                        previous + ".\n" + DotnetProjectService.Tail(restore.CombinedOutput));
                }

                cancellationToken.ThrowIfCancellationRequested();

                Report(progress, "[3/3] Verificando la version resuelta...");
                string resolved = await _dotnet.GetResolvedVersionAsync(
                    full, progress, cancellationToken).ConfigureAwait(false);

                if (resolved == null)
                {
                    string warning = "No se pudo leer la version resuelta de " +
                        PackageVersions.PackageId + "; revisa el log del restore.";
                    result.Warnings.Add(warning);
                    Report(progress, "aviso: " + warning);
                }
                else if (!PackageVersions.MatchesSpec(spec, resolved))
                {
                    Report(progress, "La version resuelta (" + resolved + ") no coincide con " +
                        spec + ". Se limpia la cache HTTP y se reintenta.");
                    await _dotnet.ClearHttpCacheAsync(progress, cancellationToken)
                        .ConfigureAwait(false);

                    ProcessRunResult retry = await _dotnet.RestoreAsync(
                        full, progress, cancellationToken).ConfigureAwait(false);
                    if (!retry.Succeeded)
                    {
                        throw new StudioException(
                            "El restore de reintento fallo (codigo " + retry.ExitCode +
                            "). Se restaura la version " + previous + ".\n" +
                            DotnetProjectService.Tail(retry.CombinedOutput));
                    }

                    string retryResolved = await _dotnet.GetResolvedVersionAsync(
                        full, progress, cancellationToken).ConfigureAwait(false);

                    if (retryResolved != null && !PackageVersions.MatchesSpec(spec, retryResolved))
                    {
                        throw new StudioException(
                            "Sigue resolviendose " + retryResolved + " en lugar de " + spec +
                            ". Se restaura la version " + previous + ". Revisa las fuentes de NuGet.");
                    }

                    resolved = retryResolved;
                }

                result.Changed = true;
                result.ResolvedVersion = resolved;
                Report(progress, "Version fijada: " + spec +
                    (resolved == null ? " (sin verificar)" : " (resuelta: " + resolved + ")"));
                return result;
            }
            catch (Exception ex)
            {
                string rollbackError = null;
                try
                {
                    File.WriteAllBytes(full, backup);
                }
                catch (Exception rollback)
                {
                    rollbackError = rollback.Message;
                }

                if (rollbackError != null)
                {
                    throw new StudioException(
                        "El cambio de version fallo y tampoco se pudo restaurar " +
                        Path.GetFileName(full) + ": " + rollbackError, ex);
                }

                throw;
            }
        }

        private static void Report(IProgress<string> progress, string line)
        {
            if (progress != null)
                progress.Report(line);
        }
    }
}
