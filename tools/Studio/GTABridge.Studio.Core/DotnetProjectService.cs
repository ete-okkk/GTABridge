using System;
using System.Threading;
using System.Threading.Tasks;

namespace GTABridge.Studio.Core
{
    /// <summary>Envoltorio de los comandos de proyecto (build, list, restore) con log uniforme.</summary>
    public sealed class DotnetProjectService
    {
        private readonly IProcessRunner _runner;

        public DotnetProjectService(IProcessRunner runner)
        {
            _runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        public IProcessRunner Runner { get { return _runner; } }

        public async Task<ProcessRunResult> RunAsync(
            ProcessRunRequest request,
            IProgress<string> output,
            CancellationToken cancellationToken)
        {
            if (output != null)
                output.Report("> " + request.ToDisplayString());

            return await _runner.RunAsync(request, output, cancellationToken).ConfigureAwait(false);
        }

        public async Task<Version> GetSdkVersionAsync(
            IProgress<string> output, CancellationToken cancellationToken)
        {
            ProcessRunResult result = await RunAsync(
                DotnetCommands.Version(), output, cancellationToken).ConfigureAwait(false);

            if (!result.Succeeded)
            {
                throw new StudioException(Localization.M(
                    "No se pudo ejecutar 'dotnet --version'. Instala el SDK de .NET 8 o superior " +
                    "(https://dotnet.microsoft.com/download).\n{0}",
                    "Could not run 'dotnet --version'. Install the .NET 8 SDK or newer " +
                    "(https://dotnet.microsoft.com/download).\n{0}",
                    Tail(result.CombinedOutput)));
            }

            Version version = DotnetInfo.ParseSdkVersion(result.StandardOutput);
            if (!DotnetInfo.IsSupported(version))
            {
                throw new StudioException(Localization.M(
                    "Se necesita el SDK de .NET 8 o superior y 'dotnet --version' devolvio '{0}'.",
                    "The .NET 8 SDK or newer is required and 'dotnet --version' returned '{0}'.",
                    result.StandardOutput.Trim()));
            }

            return version;
        }

        public async Task<ProcessRunResult> BuildAsync(
            string csprojPath, bool deploy, IProgress<string> output, CancellationToken cancellationToken)
        {
            ProcessRunResult result = await RunAsync(
                DotnetCommands.Build(csprojPath, deploy), output, cancellationToken).ConfigureAwait(false);
            return result;
        }

        public async Task<string> GetResolvedVersionAsync(
            string csprojPath, IProgress<string> output, CancellationToken cancellationToken)
        {
            ProcessRunResult result = await RunAsync(
                DotnetCommands.ListPackage(csprojPath), output, cancellationToken).ConfigureAwait(false);

            if (!result.Succeeded)
                return null;

            return DotnetPackageListParser.ParseResolvedVersion(result.StandardOutput)
                ?? DotnetPackageListParser.ParseResolvedVersionFromText(result.CombinedOutput);
        }

        public Task<ProcessRunResult> ClearHttpCacheAsync(
            IProgress<string> output, CancellationToken cancellationToken)
        {
            return RunAsync(DotnetCommands.ClearHttpCache(), output, cancellationToken);
        }

        public Task<ProcessRunResult> RestoreAsync(
            string csprojPath, IProgress<string> output, CancellationToken cancellationToken)
        {
            return RunAsync(DotnetCommands.Restore(csprojPath), output, cancellationToken);
        }

        public static string Tail(string text, int maxLength = 8000)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
                return text ?? string.Empty;

            return "..." + Environment.NewLine + text.Substring(text.Length - maxLength);
        }
    }
}
