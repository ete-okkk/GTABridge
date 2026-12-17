using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTABridge.Studio.Core;
using Xunit;

namespace GTABridge.Studio.Tests
{
    public sealed class DotnetCommandsTests
    {
        [Fact]
        public void Version_command()
        {
            Assert.Equal(new[] { "--version" }, DotnetCommands.Version().Arguments.ToArray());
        }

        [Fact]
        public void Install_template_command_pinned_and_floating()
        {
            Assert.Equal(
                new[] { "new", "install", "GTABridge.VC.Templates::1.0.1" },
                DotnetCommands.InstallTemplate("1.0.1").Arguments.ToArray());

            Assert.Equal(
                new[] { "new", "install", "GTABridge.VC.Templates" },
                DotnetCommands.InstallTemplate(null).Arguments.ToArray());
        }

        [Fact]
        public void New_plugin_command_uses_author_and_output()
        {
            ProcessRunRequest request = DotnetCommands.NewPlugin("MiPlugin", "Yo Mismo", @"C:\Mis Mods\MiPlugin");

            Assert.Equal(
                new[] { "new", "gtabridge-plugin", "-n", "MiPlugin", "--Author", "Yo Mismo", "-o", @"C:\Mis Mods\MiPlugin" },
                request.Arguments.ToArray());
        }

        [Fact]
        public void New_plugin_command_passes_local_artifacts_when_given()
        {
            ProcessRunRequest request = DotnetCommands.NewPlugin(
                "MiPlugin", "Tester", @"C:\mods\MiPlugin", @"C:\feed\artifacts");

            Assert.Equal(
                new[] { "new", "gtabridge-plugin", "-n", "MiPlugin", "--Author", "Tester",
                        "-o", @"C:\mods\MiPlugin", "--Artifacts", @"C:\feed\artifacts" },
                request.Arguments.ToArray());
        }

        [Fact]
        public void Install_template_from_local_artifacts_uses_the_package_id_and_source()
        {
            Assert.Equal(
                new[] { "new", "install", "GTABridge.VC.Templates::1.6.0",
                        "--nuget-source", @"C:\feed\artifacts" },
                DotnetCommands.InstallTemplate("1.6.0", @"C:\feed\artifacts").Arguments.ToArray());
        }

        [Fact]
        public void Build_command_includes_deploy_only_when_asked()
        {
            Assert.Equal(
                new[] { "build", @"C:\x\MiPlugin.csproj", "-v:minimal" },
                DotnetCommands.Build(@"C:\x\MiPlugin.csproj", false).Arguments.ToArray());

            Assert.Equal(
                new[] { "build", @"C:\x\MiPlugin.csproj", "-t:Deploy", "-v:minimal" },
                DotnetCommands.Build(@"C:\x\MiPlugin.csproj", true).Arguments.ToArray());
        }

        [Fact]
        public void List_package_command_requests_json()
        {
            Assert.Equal(
                new[] { "list", @"C:\x\MiPlugin.csproj", "package", "--format", "json" },
                DotnetCommands.ListPackage(@"C:\x\MiPlugin.csproj").Arguments.ToArray());
        }

        [Fact]
        public void Cache_and_restore_commands()
        {
            Assert.Equal(
                new[] { "nuget", "locals", "http-cache", "--clear" },
                DotnetCommands.ClearHttpCache().Arguments.ToArray());

            Assert.Equal(
                new[] { "restore", @"C:\x\MiPlugin.csproj", "--force-evaluate" },
                DotnetCommands.Restore(@"C:\x\MiPlugin.csproj").Arguments.ToArray());
        }

        [Fact]
        public void Display_string_quotes_paths_with_spaces()
        {
            ProcessRunRequest request = DotnetCommands.Build(@"C:\Mis Mods\MiPlugin.csproj", true);
            Assert.Contains("\"C:\\Mis Mods\\MiPlugin.csproj\"", request.ToDisplayString());
        }

        [Fact]
        public void Sdk_version_parsing()
        {
            Assert.Equal(new Version(8, 0, 100), DotnetInfo.ParseSdkVersion("8.0.100\n"));
            Assert.Equal(new Version(11, 0, 100), DotnetInfo.ParseSdkVersion("11.0.100\r\n"));
            Assert.Equal(new Version(9, 0, 200), DotnetInfo.ParseSdkVersion("9.0.200-preview.1"));
            Assert.Null(DotnetInfo.ParseSdkVersion("no es una version"));

            Assert.True(DotnetInfo.IsSupported(new Version(8, 0, 100)));
            Assert.True(DotnetInfo.IsSupported(new Version(11, 0, 100)));
            Assert.False(DotnetInfo.IsSupported(new Version(7, 0, 400)));
            Assert.False(DotnetInfo.IsSupported(null));
        }

        [Fact]
        public void Package_list_parser_reads_json()
        {
            string resolved = DotnetPackageListParser.ParseResolvedVersion(
                Fixtures.PackageListJson("1.0.1"));
            Assert.Equal("1.0.1", resolved);
        }

        [Fact]
        public void Package_list_parser_ignores_other_packages_and_bad_json()
        {
            const string json =
                "{\"projects\":[{\"frameworks\":[{\"topLevelPackages\":[" +
                "{\"id\":\"Otra.Cosa\",\"resolvedVersion\":\"9.9.9\"}]}]}]}";

            Assert.Null(DotnetPackageListParser.ParseResolvedVersion(json));
            Assert.Null(DotnetPackageListParser.ParseResolvedVersion("no json"));
        }

        [Fact]
        public void Package_list_text_fallback()
        {
            const string text =
                "   [net48]:\n" +
                "   Top-level Package      Requested   Resolved\n" +
                "   > GTABridge.VC         1.*         1.0.1\n";

            Assert.Equal("1.0.1", DotnetPackageListParser.ParseResolvedVersionFromText(text));
        }
    }

    public sealed class ProcessRunnerTests
    {
        [Fact]
        public async Task Captures_stdout_stderr_and_exit_code()
        {
            var runner = new ProcessRunner();
            var request = new ProcessRunRequest("cmd.exe");
            request.Arguments.Add("/c");
            request.Arguments.Add("echo salida & echo error 1>&2 & exit /b 3");

            var lines = new System.Collections.Generic.List<string>();
            var result = await runner.RunAsync(request,
                new CollectingProgress(lines.Add), CancellationToken.None);

            Assert.Equal(3, result.ExitCode);
            Assert.False(result.Succeeded);
            Assert.Contains("salida", result.StandardOutput);
            Assert.Contains("error", result.StandardError);
            Assert.Contains(lines, line => line.Contains("salida"));
            Assert.Contains(lines, line => line.Contains("error"));
        }

        [Fact]
        public async Task Cancellation_kills_the_process_tree()
        {
            var runner = new ProcessRunner();
            var request = new ProcessRunRequest("cmd.exe");
            request.Arguments.Add("/c");
            request.Arguments.Add("ping -n 10 127.0.0.1 > nul");

            using (var cancellation = new CancellationTokenSource(200))
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => runner.RunAsync(request, null, cancellation.Token));
            }
        }

        [Fact]
        public async Task Missing_executable_is_a_studio_error()
        {
            var runner = new ProcessRunner();
            var request = new ProcessRunRequest("no-existe-este-comando-xyz.exe");

            StudioException error = await Assert.ThrowsAsync<StudioException>(
                () => runner.RunAsync(request, null, CancellationToken.None));

            Assert.Contains("No se pudo ejecutar", error.Message);
        }
    }

    internal sealed class CollectingProgress : IProgress<string>
    {
        private readonly Action<string> _sink;
        private readonly object _gate = new object();

        public CollectingProgress(Action<string> sink)
        {
            _sink = sink;
        }

        public void Report(string value)
        {
            // stdout and stderr arrive on two threads: List<T>.Add is not safe without a lock.
            lock (_gate)
            {
                _sink(value);
            }
        }
    }
}
