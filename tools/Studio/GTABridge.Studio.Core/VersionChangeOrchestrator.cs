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
    /// Changes the <c>GTABridge.VC</c> version of an existing project: patches the .csproj,
    /// restores, verifies the resolved version and rolls back if anything fails (docs/studio.md §13).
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
                throw new StudioException(Localization.M(
                    "La version '{0}' no es valida. Usa '1.*' o una version como 1.0.1.",
                    "The version '{0}' is not valid. Use '1.*' or a version like 1.0.1.", versionSpec));
            }

            string full = ProjectInspector.ResolveCsproj(csprojPath);
            string previous = CsprojPatcher.ReadPinnedVersion(full);
            if (previous == null)
            {
                throw new StudioException(Localization.M(
                    "El proyecto no referencia {0}. No se ha tocado el .csproj.",
                    "The project does not reference {0}. The .csproj was not modified.",
                    PackageVersions.PackageId));
            }

            var result = new VersionChangeResult { PreviousSpec = previous, NewSpec = spec };
            if (string.Equals(previous, spec, StringComparison.OrdinalIgnoreCase))
            {
                Report(progress, Localization.M(
                    "La version ya es {0}; no hay cambios.",
                    "The version is already {0}; nothing to change.", spec));
                result.Changed = false;
                result.ResolvedVersion = await _dotnet.GetResolvedVersionAsync(
                    full, progress, cancellationToken).ConfigureAwait(false);
                return result;
            }

            byte[] backup = File.ReadAllBytes(full);

            try
            {
                Report(progress, Localization.M(
                    "[1/3] Fijando {0} en {1}...", "[1/3] Pinning {0} in {1}...",
                    spec, Path.GetFileName(full)));
                CsprojPatcher.PatchPackageVersion(full, spec);
                Report(progress, "  " + previous + " -> " + spec);
                cancellationToken.ThrowIfCancellationRequested();

                Report(progress, Localization.M(
                    "[2/3] Restaurando paquetes...", "[2/3] Restoring packages..."));
                ProcessRunResult restore = await _dotnet.RestoreAsync(
                    full, progress, cancellationToken).ConfigureAwait(false);
                if (!restore.Succeeded)
                {
                    throw new StudioException(Localization.M(
                        "El restore fallo (codigo {0}). Se restaura la version {1}.\n{2}",
                        "The restore failed (code {0}). Restoring version {1}.\n{2}",
                        restore.ExitCode, previous, DotnetProjectService.Tail(restore.CombinedOutput)));
                }

                cancellationToken.ThrowIfCancellationRequested();

                Report(progress, Localization.M(
                    "[3/3] Verificando la version resuelta...",
                    "[3/3] Verifying the resolved version..."));
                string resolved = await _dotnet.GetResolvedVersionAsync(
                    full, progress, cancellationToken).ConfigureAwait(false);

                if (resolved == null)
                {
                    string warning = Localization.M(
                        "No se pudo leer la version resuelta de {0}; revisa el log del restore.",
                        "Could not read the resolved version of {0}; check the restore log.",
                        PackageVersions.PackageId);
                    result.Warnings.Add(warning);
                    Report(progress, Localization.M("aviso: {0}", "warning: {0}", warning));
                }
                else if (!PackageVersions.MatchesSpec(spec, resolved))
                {
                    Report(progress, Localization.M(
                        "La version resuelta ({0}) no coincide con {1}. " +
                        "Se limpia la cache HTTP y se reintenta.",
                        "The resolved version ({0}) does not match {1}. " +
                        "Clearing the HTTP cache and retrying.",
                        resolved, spec));
                    await _dotnet.ClearHttpCacheAsync(progress, cancellationToken)
                        .ConfigureAwait(false);

                    ProcessRunResult retry = await _dotnet.RestoreAsync(
                        full, progress, cancellationToken).ConfigureAwait(false);
                    if (!retry.Succeeded)
                    {
                        throw new StudioException(Localization.M(
                            "El restore de reintento fallo (codigo {0}). Se restaura la version {1}.\n{2}",
                            "The retry restore failed (code {0}). Restoring version {1}.\n{2}",
                            retry.ExitCode, previous, DotnetProjectService.Tail(retry.CombinedOutput)));
                    }

                    string retryResolved = await _dotnet.GetResolvedVersionAsync(
                        full, progress, cancellationToken).ConfigureAwait(false);

                    if (retryResolved != null && !PackageVersions.MatchesSpec(spec, retryResolved))
                    {
                        throw new StudioException(Localization.M(
                            "Sigue resolviendose {0} en lugar de {1}. Se restaura la version {2}. " +
                            "Revisa las fuentes de NuGet.",
                            "Still resolving {0} instead of {1}. Restoring version {2}. " +
                            "Check the NuGet sources.",
                            retryResolved, spec, previous));
                    }

                    resolved = retryResolved;
                }

                result.Changed = true;
                result.ResolvedVersion = resolved;
                Report(progress, resolved == null
                    ? Localization.M(
                        "Version fijada: {0} (sin verificar)", "Version pinned: {0} (unverified)", spec)
                    : Localization.M(
                        "Version fijada: {0} (resuelta: {1})", "Version pinned: {0} (resolved: {1})",
                        spec, resolved));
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
                    throw new StudioException(Localization.M(
                        "El cambio de version fallo y tampoco se pudo restaurar {0}: {1}",
                        "The version change failed and {0} could not be restored either: {1}",
                        Path.GetFileName(full), rollbackError), ex);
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
