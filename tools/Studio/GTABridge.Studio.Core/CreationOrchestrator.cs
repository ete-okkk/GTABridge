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
    /// Orchestrates the creation flow of docs/studio.md §5: install template, dotnet new,
    /// pin version, local.props, build with Deploy and verification of the resolved version.
    /// </summary>
    public sealed class CreationOrchestrator
    {
        private readonly DotnetProjectService _dotnet;
        private readonly PackageVersionCatalog _catalog;
        private readonly bool _useMachineFolders;

        public CreationOrchestrator(
            IProcessRunner runner,
            PackageVersionCatalog catalog = null,
            bool useMachineFolders = true)
        {
            _dotnet = new DotnetProjectService(
                runner ?? throw new ArgumentNullException(nameof(runner)));
            _catalog = catalog;
            _useMachineFolders = useMachineFolders;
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

            LocalPackageFeed localFeed = LocalPackageFeed.ForProjectParent(
                request.ParentDirectory, _useMachineFolders);
            string artifactsOverride = ArtifactsOverride(parent, localFeed);

            bool hasCsproj = Directory.Exists(target)
                && Directory.GetFiles(target, "*.csproj", SearchOption.TopDirectoryOnly).Length > 0;

            if (!hasCsproj && Directory.Exists(target)
                && Directory.EnumerateFileSystemEntries(target).Any())
            {
                throw new StudioException(Localization.M(
                    "La carpeta '{0}' ya existe y no esta vacia. Elige otra carpeta o " +
                    "vacíala antes de crear el plugin.",
                    "The folder '{0}' already exists and is not empty. Choose another folder or " +
                    "empty it before creating the plugin.", target));
            }

            Report(progress, Localization.M(
                "[1/6] Comprobando el SDK de .NET...", "[1/6] Checking the .NET SDK..."));
            Version sdk = await _dotnet.GetSdkVersionAsync(progress, cancellationToken).ConfigureAwait(false);
            Report(progress, Localization.M("SDK {0} detectado.", "SDK {0} detected.", sdk));
            cancellationToken.ThrowIfCancellationRequested();

            Report(progress, Localization.M(
                "[2/6] Instalando la plantilla...", "[2/6] Installing the template..."));
            await InstallTemplateAsync(request, localFeed, warnings, progress, cancellationToken)
                .ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            string csprojPath;
            if (hasCsproj)
            {
                csprojPath = Directory.GetFiles(target, "*.csproj", SearchOption.TopDirectoryOnly)
                    .OrderBy(p => p.Length).First();
                Report(progress, Localization.M(
                    "Proyecto existente reutilizado (reanudación): {0}",
                    "Existing project reused (resume): {0}", csprojPath));
            }
            else
            {
                Report(progress, Localization.M(
                    "[3/6] Generando el proyecto '{0}'...",
                    "[3/6] Generating the project '{0}'...", request.Name));
                ProcessRunResult created = await _dotnet.RunAsync(
                    DotnetCommands.NewPlugin(request.Name, request.Author, target, artifactsOverride),
                    progress, cancellationToken).ConfigureAwait(false);

                if (!created.Succeeded)
                {
                    throw new StudioException(Localization.M(
                        "No se pudo crear el proyecto con 'dotnet new gtabridge-plugin'.\n{0}",
                        "Could not create the project with 'dotnet new gtabridge-plugin'.\n{0}",
                        DotnetProjectService.Tail(created.CombinedOutput)));
                }

                if (!Directory.Exists(target))
                {
                    throw new StudioException(Localization.M(
                        "dotnet new no creo la carpeta '{0}'.",
                        "dotnet new did not create the folder '{0}'.", target));
                }

                csprojPath = Directory.GetFiles(target, "*.csproj", SearchOption.TopDirectoryOnly)
                    .OrderBy(p => p.Length).FirstOrDefault();
                if (csprojPath == null)
                {
                    throw new StudioException(Localization.M(
                        "La plantilla no genero ningun .csproj en '{0}'. Revisa la salida de dotnet.",
                        "The template generated no .csproj in '{0}'. Check the dotnet output.", target));
                }
            }
            cancellationToken.ThrowIfCancellationRequested();

            Report(progress, Localization.M(
                "[4/6] Fijando la version {0} y escribiendo local.props...",
                "[4/6] Pinning version {0} and writing local.props...",
                request.EffectiveVersionSpec));

            string previous = CsprojPatcher.PatchPackageVersion(csprojPath, request.EffectiveVersionSpec);
            Report(progress, "  " + Path.GetFileName(csprojPath) + ": " + previous + " -> " +
                request.EffectiveVersionSpec);

            LocalProps.Write(target, game.PluginsFolder);
            Report(progress, "  local.props -> " + game.PluginsFolder);

            // The newest UiKit project next to the mods is referenced when it exists: its build
            // output carries UiKit.dll (toolbox + preview in the designer) and Deploy copies it.
            string uiKitProject = ProjectUiKit.Find(request.ParentDirectory, _useMachineFolders);
            if (uiKitProject != null)
            {
                string include = ProjectUiKit.IncludePath(target, uiKitProject);
                if (CsprojPatcher.EnsureProjectReference(csprojPath, include))
                {
                    Report(progress, "  ProjectReference -> " + include);
                }
            }

            string sampleId = request.SampleId == null ? string.Empty : request.SampleId.Trim();
            if (sampleId.Length > 0 || request.BaseKind == PluginBaseKind.Script)
            {
                // Without a sample, a Script cannot come out of the template (which ships an IPlugin):
                // the Samples.Empty skeleton is written with the chosen base.
                string sample = sampleId.Length > 0 ? sampleId : Samples.Empty;
                string samplePath = Samples.Write(
                    target, sample, request.Name, request.Author, request.BaseKind);
                if (samplePath != null)
                {
                    string what = sampleId.Length > 0
                        ? Localization.M("ejemplo '{0}'", "sample '{0}'", sample)
                        : Localization.M("base '{0}'", "base '{0}'", request.BaseKind);
                    Report(progress, "  " + what + " -> " + Path.GetFileName(samplePath));
                }
            }
            cancellationToken.ThrowIfCancellationRequested();

            Report(progress, Localization.M(
                "[5/6] Compilando y desplegando...", "[5/6] Building and deploying..."));
            ProcessRunResult build = await _dotnet.BuildAsync(
                csprojPath, true, progress, cancellationToken).ConfigureAwait(false);

            if (!build.Succeeded)
            {
                throw new StudioException(Localization.M(
                    "El build con Deploy fallo. Revisa la salida de dotnet.\n{0}",
                    "The build with Deploy failed. Check the dotnet output.\n{0}",
                    DotnetProjectService.Tail(build.CombinedOutput)));
            }

            Report(progress, Localization.M(
                "[6/6] Verificando la version resuelta...",
                "[6/6] Verifying the resolved version..."));
            string resolved = await _dotnet.GetResolvedVersionAsync(
                csprojPath, progress, cancellationToken).ConfigureAwait(false);

            if (resolved == null)
            {
                warnings.Add(Localization.M(
                    "No se pudo leer la version resuelta de {0}; revisa el log del build.",
                    "Could not read the resolved version of {0}; check the build log.",
                    PackageVersions.PackageId));
            }
            else if (!Matches(request, resolved))
            {
                warnings.Add(Localization.M(
                    "La version resuelta ({0}) no coincide con la fijada ({1}). " +
                    "Se limpia la cache HTTP y se reintenta.",
                    "The resolved version ({0}) does not match the pinned one ({1}). " +
                    "Clearing the HTTP cache and retrying.",
                    resolved, request.EffectiveVersionSpec));

                await _dotnet.ClearHttpCacheAsync(progress, cancellationToken).ConfigureAwait(false);
                await _dotnet.RestoreAsync(csprojPath, progress, cancellationToken).ConfigureAwait(false);

                ProcessRunResult retry = await _dotnet.BuildAsync(
                    csprojPath, true, progress, cancellationToken).ConfigureAwait(false);
                if (!retry.Succeeded)
                {
                    throw new StudioException(Localization.M(
                        "El build de reintento fallo tras limpiar la cache.\n{0}",
                        "The retry build failed after clearing the cache.\n{0}",
                        DotnetProjectService.Tail(retry.CombinedOutput)));
                }

                resolved = await _dotnet.GetResolvedVersionAsync(
                    csprojPath, progress, cancellationToken).ConfigureAwait(false);

                if (resolved != null && !Matches(request, resolved))
                {
                    warnings.Add(Localization.M(
                        "Sigue resolviendose {0} en lugar de {1}. " +
                        "Revisa las fuentes de NuGet antes de publicar.",
                        "Still resolving {0} instead of {1}. " +
                        "Check the NuGet sources before publishing.",
                        resolved, request.EffectiveVersionSpec));
                }
            }

            total.Stop();

            foreach (string warning in warnings)
                Report(progress, Localization.M("aviso: {0}", "warning: {0}", warning));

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
            LocalPackageFeed localFeed,
            List<string> warnings,
            IProgress<string> progress,
            CancellationToken cancellationToken)
        {
            string exact = request.UsesLatestVersion ? null : request.VersionSpec.Trim();

            if (exact != null)
            {
                string localExact = localFeed == null ? null : localFeed.FindTemplateFile(exact);
                if (localExact != null)
                {
                    ProcessRunResult localResult = await _dotnet.RunAsync(
                        DotnetCommands.InstallTemplate(exact, localFeed.Directory),
                        progress, cancellationToken).ConfigureAwait(false);
                    if (localResult.Succeeded || IsAlreadyInstalled(localResult))
                    {
                        if (!localResult.Succeeded)
                        {
                            Report(progress, Localization.M(
                                "La plantilla {0} ya estaba instalada.",
                                "Template {0} was already installed.", exact));
                        }
                        return;
                    }

                    string localWarning = Localization.M(
                        "No se pudo instalar la plantilla local {0}; se prueba nuget.org.",
                        "Could not install the local template {0}; trying nuget.org.", exact);
                    warnings.Add(localWarning);
                    Report(progress, Localization.M("aviso: {0}", "warning: {0}", localWarning));
                }

                ProcessRunResult result = await _dotnet.RunAsync(
                    DotnetCommands.InstallTemplate(exact), progress, cancellationToken).ConfigureAwait(false);
                if (result.Succeeded || IsAlreadyInstalled(result))
                {
                    if (!result.Succeeded)
                    {
                        Report(progress, Localization.M(
                            "La plantilla {0} ya estaba instalada.",
                            "Template {0} was already installed.", exact));
                    }
                    return;
                }

                string message = Localization.M(
                    "No se pudo instalar la plantilla {0}; se prueba la ultima disponible.",
                    "Could not install template {0}; trying the latest available.", exact);
                warnings.Add(message);
                Report(progress, Localization.M("aviso: {0}", "warning: {0}", message));
            }
            else if (localFeed != null)
            {
                string localLatest = localFeed.LatestTemplateVersion();
                string localFile = localLatest == null ? null : localFeed.FindTemplateFile(localLatest);
                if (localFile != null)
                {
                    // Prefer the newest local artifacts package (1.6.0 here) unless nuget.org has
                    // an even newer published version. Offline, the local one still works.
                    bool useLocal = true;
                    if (_catalog != null)
                    {
                        try
                        {
                            VersionCatalogResult catalog = await _catalog.GetVersionsAsync(cancellationToken)
                                .ConfigureAwait(false);
                            if (!string.IsNullOrEmpty(catalog.LatestOneX)
                                && PackageVersions.IsNewer(catalog.LatestOneX, localLatest))
                            {
                                useLocal = false;
                            }
                        }
                        catch (Exception ex) when (!(ex is OperationCanceledException))
                        {
                            useLocal = true;
                        }
                    }

                    if (useLocal)
                    {
                        ProcessRunResult localResult = await _dotnet.RunAsync(
                            DotnetCommands.InstallTemplate(localLatest, localFeed.Directory),
                            progress, cancellationToken).ConfigureAwait(false);
                        if (localResult.Succeeded || IsAlreadyInstalled(localResult))
                        {
                            if (!localResult.Succeeded)
                            {
                                Report(progress, Localization.M(
                                    "La plantilla {0} ya estaba instalada.",
                                    "Template {0} was already installed.", localLatest));
                            }
                            return;
                        }

                        string localWarning = Localization.M(
                            "No se pudo instalar la plantilla local {0}; se prueba la ultima publicada.",
                            "Could not install the local template {0}; trying the latest published one.",
                            localLatest);
                        warnings.Add(localWarning);
                        Report(progress, Localization.M("aviso: {0}", "warning: {0}", localWarning));
                    }
                }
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
                warnings.Add(Localization.M(
                    "Sin conexion: se usa la plantilla gtabridge-plugin ya instalada.",
                    "Offline: using the already installed gtabridge-plugin template."));
                Report(progress, Localization.M("aviso: {0}", "warning: {0}", warnings[warnings.Count - 1]));
                return;
            }

            throw new StudioException(Localization.M(
                "No se pudo instalar la plantilla gtabridge-plugin. Comprueba la conexion o instala " +
                "GTABridge.VC.Templates a mano.\n{0}",
                "Could not install the gtabridge-plugin template. Check your connection or install " +
                "GTABridge.VC.Templates by hand.\n{0}",
                DotnetProjectService.Tail(latest.CombinedOutput)));
        }

        private static void Report(IProgress<string> progress, string line)
        {
            if (progress != null)
                progress.Report(line);
        }

        /// <summary>
        /// Template parameter <c>--Artifacts</c> when the feed is not the default sibling
        /// <c>..\artifacts</c> the template already adds on its own.
        /// </summary>
        private static string ArtifactsOverride(string parentDirectory, LocalPackageFeed localFeed)
        {
            if (localFeed == null || string.IsNullOrWhiteSpace(localFeed.Directory))
                return null;

            try
            {
                string sibling = Path.GetFullPath(Path.Combine(parentDirectory ?? string.Empty, "artifacts"))
                    .TrimEnd('\\', '/');
                string feed = Path.GetFullPath(localFeed.Directory).TrimEnd('\\', '/');
                if (string.Equals(sibling, feed, StringComparison.OrdinalIgnoreCase))
                    return null;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException ||
                                       ex is PathTooLongException)
            {
            }

            return localFeed.Directory;
        }

        /// <summary>
        /// `dotnet new install` returns 106 when the template is already installed. For
        /// Studio that is a success: the requested version is the one that will be used.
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
