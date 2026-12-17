using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GTABridge.Studio.Core;
using Xunit;

namespace GTABridge.Studio.Tests
{
    public sealed class CreationOrchestratorTests
    {
        private static CreatePluginRequest Request(TempDirectory temp, string version = "1.0.1")
        {
            return new CreatePluginRequest
            {
                Name = "MiPlugin",
                Author = "Tester",
                ParentDirectory = temp.Combine("projects"),
                GameFolder = temp.Combine("game"),
                VersionSpec = version
            };
        }

        [Fact]
        public async Task Creates_patches_builds_and_verifies()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                var runner = Fixtures.CreateOrchestratorRunner();
                var orchestrator = new CreationOrchestrator(runner, null, false);
                var lines = new List<string>();

                CreatePluginResult result = await orchestrator.CreateAsync(
                    Request(temp), new CollectingProgress(lines.Add), CancellationToken.None);

                Assert.Equal("MiPlugin", result.ProjectName);
                Assert.Equal("1.0.1", result.PinnedVersion);
                Assert.Equal("1.0.1", result.ResolvedVersion);
                Assert.True(File.Exists(result.CsprojPath));
                Assert.Equal("1.0.1", CsprojPatcher.ReadPinnedVersion(result.CsprojPath));
                Assert.Equal(
                    Path.Combine(temp.Combine("game"), "GTABridge"),
                    LocalProps.Read(result.ProjectDirectory));

                List<string> commands = runner.Requests.Select(r => string.Join(" ", r.Arguments)).ToList();
                Assert.Equal("--version", commands[0]);
                Assert.Contains("new install GTABridge.VC.Templates::1.0.1", commands);
                Assert.Contains(commands, c => c.StartsWith("new gtabridge-plugin -n MiPlugin", StringComparison.Ordinal));
                Assert.Contains(commands, c => c.Contains("-t:Deploy"));
                Assert.Contains(commands, c => c.StartsWith("list ", StringComparison.Ordinal) && c.EndsWith("--format json"));
                Assert.Contains(lines, l => l.Contains("[6/6]"));
            }
        }

        [Fact]
        public async Task Latest_version_keeps_floating_reference_and_resolves_it()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                var runner = Fixtures.CreateOrchestratorRunner(resolvedVersion: "1.0.1");
                var orchestrator = new CreationOrchestrator(runner, null, false);

                CreatePluginResult result = await orchestrator.CreateAsync(
                    Request(temp, "1.*"), null, CancellationToken.None);

                Assert.Equal("1.*", CsprojPatcher.ReadPinnedVersion(result.CsprojPath));
                Assert.Equal("1.0.1", result.ResolvedVersion);
                Assert.DoesNotContain(runner.Requests, r => r.Arguments.Contains("GTABridge.VC.Templates::1.*"));
                Assert.Contains(runner.Requests, r =>
                    r.Arguments.Count == 3 && r.Arguments[2] == "GTABridge.VC.Templates");
            }
        }

        [Fact]
        public async Task Version_mismatch_clears_http_cache_and_rebuilds_once()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                bool cleared = false;
                var runner = Fixtures.CreateOrchestratorRunner(overrides: request =>
                {
                    if (request.Arguments.Count > 0 && request.Arguments[0] == "nuget")
                    {
                        cleared = true;
                        return new ProcessRunResult(0, "cache borrada", string.Empty, TimeSpan.Zero);
                    }

                    if (request.Arguments.Count > 0 && request.Arguments[0] == "list")
                    {
                        return new ProcessRunResult(0,
                            Fixtures.PackageListJson(cleared ? "1.0.1" : "1.0.0"),
                            string.Empty, TimeSpan.Zero);
                    }

                    return null;
                });

                var orchestrator = new CreationOrchestrator(runner, null, false);
                CreatePluginResult result = await orchestrator.CreateAsync(
                    Request(temp), null, CancellationToken.None);

                Assert.True(cleared);
                Assert.Equal("1.0.1", result.ResolvedVersion);
                Assert.Contains(result.Warnings, w => w.Contains("no coincide"));
                Assert.Equal(2, runner.Requests.Count(r => r.Arguments.Count > 0 && r.Arguments[0] == "build"));
                Assert.Contains(runner.Requests, r => r.Arguments.Count > 0 && r.Arguments[0] == "restore");
            }
        }

        [Fact]
        public async Task Already_installed_template_is_success_not_warning()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                var runner = Fixtures.CreateOrchestratorRunner(overrides: request =>
                {
                    if (request.Arguments.Count >= 3
                        && request.Arguments[0] == "new"
                        && request.Arguments[1] == "install"
                        && request.Arguments[2].EndsWith("::1.0.1", StringComparison.Ordinal))
                    {
                        return new ProcessRunResult(106,
                            "GTABridge.VC.Templates@1.0.1 ya se ha instalado.", string.Empty,
                            TimeSpan.Zero);
                    }

                    return null;
                });

                var orchestrator = new CreationOrchestrator(runner, null, false);
                CreatePluginResult result = await orchestrator.CreateAsync(
                    Request(temp), null, CancellationToken.None);

                Assert.Empty(result.Warnings);
                Assert.Equal("1.0.1", result.ResolvedVersion);
                Assert.DoesNotContain(runner.Requests, r =>
                    r.Arguments.Count == 3 && r.Arguments[2] == "GTABridge.VC.Templates");
            }
        }

        [Fact]
        public async Task Exact_template_install_falls_back_to_latest_with_warning()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                var runner = Fixtures.CreateOrchestratorRunner(overrides: request =>
                {
                    if (request.Arguments.Count >= 3
                        && request.Arguments[0] == "new"
                        && request.Arguments[1] == "install"
                        && request.Arguments[2].EndsWith("::1.0.1", StringComparison.Ordinal))
                    {
                        return new ProcessRunResult(1, string.Empty, "no existe esa version", TimeSpan.Zero);
                    }

                    return null;
                });

                var orchestrator = new CreationOrchestrator(runner, null, false);
                CreatePluginResult result = await orchestrator.CreateAsync(
                    Request(temp), null, CancellationToken.None);

                Assert.Contains(result.Warnings, w => w.Contains("ultima disponible"));
                Assert.Contains(runner.Requests, r =>
                    r.Arguments.Count == 3 && r.Arguments[2] == "GTABridge.VC.Templates");
                Assert.Equal("1.0.1", result.ResolvedVersion);
            }
        }

        [Fact]
        public async Task Offline_with_installed_template_is_accepted_with_warning()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                var runner = Fixtures.CreateOrchestratorRunner(overrides: request =>
                {
                    if (request.Arguments.Count >= 3 && request.Arguments[0] == "new"
                        && request.Arguments[1] == "install")
                    {
                        return new ProcessRunResult(1, string.Empty, "sin red", TimeSpan.Zero);
                    }

                    if (request.Arguments.Count >= 2 && request.Arguments[0] == "new"
                        && request.Arguments[1] == "list")
                    {
                        return new ProcessRunResult(0,
                            "gtabridge-plugin  GTABridge.VC.Plugin", string.Empty, TimeSpan.Zero);
                    }

                    return null;
                });

                var orchestrator = new CreationOrchestrator(runner, null, false);
                CreatePluginResult result = await orchestrator.CreateAsync(
                    Request(temp), null, CancellationToken.None);

                Assert.Contains(result.Warnings, w => w.Contains("ya instalada"));
                Assert.True(File.Exists(result.CsprojPath));
            }
        }

        [Fact]
        public async Task Missing_template_without_network_aborts_with_instructions()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                var runner = Fixtures.CreateOrchestratorRunner(overrides: request =>
                {
                    if (request.Arguments.Count > 0 && request.Arguments[0] == "new"
                        && request.Arguments.Count > 1 && request.Arguments[1] != "gtabridge-plugin")
                    {
                        return new ProcessRunResult(1, string.Empty, "sin red", TimeSpan.Zero);
                    }

                    return null;
                });

                var orchestrator = new CreationOrchestrator(runner, null, false);
                StudioException error = await Assert.ThrowsAsync<StudioException>(
                    () => orchestrator.CreateAsync(Request(temp), null, CancellationToken.None));

                Assert.Contains("GTABridge.VC.Templates", error.Message);
            }
        }

        [Fact]
        public async Task Non_empty_target_is_rejected_without_running_dotnet()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                string target = temp.Combine("projects", "MiPlugin");
                Directory.CreateDirectory(target);
                File.WriteAllText(Path.Combine(target, "algo.txt"), "x");
                var runner = new FakeProcessRunner();
                var orchestrator = new CreationOrchestrator(runner, null, false);

                StudioException error = await Assert.ThrowsAsync<StudioException>(
                    () => orchestrator.CreateAsync(Request(temp), null, CancellationToken.None));

                Assert.Contains("no esta vacia", error.Message);
                Assert.Empty(runner.Requests);
            }
        }

        [Fact]
        public async Task Resume_reuses_existing_csproj_without_dotnet_new()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                string target = temp.Combine("projects", "MiPlugin");
                Directory.CreateDirectory(target);
                File.WriteAllText(Path.Combine(target, "MiPlugin.csproj"),
                    Fixtures.CsprojWithFloatingVersion);
                var runner = Fixtures.CreateOrchestratorRunner();
                var orchestrator = new CreationOrchestrator(runner, null, false);

                CreatePluginResult result = await orchestrator.CreateAsync(
                    Request(temp), null, CancellationToken.None);

                Assert.DoesNotContain(runner.Requests, r =>
                    r.Arguments.Count > 1 && r.Arguments[1] == "gtabridge-plugin");
                Assert.Equal("1.0.1", CsprojPatcher.ReadPinnedVersion(result.CsprojPath));
            }
        }

        [Fact]
        public async Task Template_without_package_reference_fails_clearly()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                var runner = Fixtures.CreateOrchestratorRunner(
                    csprojContent: "<Project><PropertyGroup /></Project>");
                var orchestrator = new CreationOrchestrator(runner, null, false);

                StudioException error = await Assert.ThrowsAsync<StudioException>(
                    () => orchestrator.CreateAsync(Request(temp), null, CancellationToken.None));

                Assert.Contains("PackageReference", error.Message);
                Assert.DoesNotContain(runner.Requests, r =>
                    r.Arguments.Count > 0 && r.Arguments[0] == "build");
            }
        }

        [Fact]
        public async Task Latest_installs_the_newest_local_template_from_artifacts()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                string parent = temp.Combine("projects");
                string templateFile = temp.WriteFile(
                    "projects/artifacts/GTABridge.VC.Templates.1.6.0.nupkg", "zip");
                temp.WriteFile("projects/artifacts/GTABridge.VC.1.6.0.nupkg", "zip");
                var runner = Fixtures.CreateOrchestratorRunner(resolvedVersion: "1.6.0");
                var orchestrator = new CreationOrchestrator(runner, null, false);

                CreatePluginResult result = await orchestrator.CreateAsync(
                    Request(temp, "1.*"), null, CancellationToken.None);

                Assert.Equal("1.6.0", result.ResolvedVersion);
                string artifacts = Path.GetFullPath(temp.Combine("projects", "artifacts"));
                Assert.Contains(runner.Requests, r =>
                    r.Arguments.Count == 5 && r.Arguments[0] == "new" && r.Arguments[1] == "install"
                    && r.Arguments[2] == "GTABridge.VC.Templates::1.6.0"
                    && r.Arguments[3] == "--nuget-source"
                    && string.Equals(r.Arguments[4], artifacts, StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain(runner.Requests, r =>
                    r.Arguments.Count == 3 && r.Arguments[0] == "new" && r.Arguments[1] == "install"
                    && r.Arguments[2] == "GTABridge.VC.Templates");
                // parent\artifacts is the template's own ..\artifacts default: no --Artifacts override.
                Assert.DoesNotContain(runner.Requests, r =>
                    r.Arguments.Contains("--Artifacts"));
            }
        }

        [Fact]
        public async Task Project_gets_the_sibling_UiKit_project_reference_once()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                temp.WriteFile("projects/UiKit/UiKit.csproj", "<Project />");
                var runner = Fixtures.CreateOrchestratorRunner();
                var orchestrator = new CreationOrchestrator(runner, null, false);

                CreatePluginResult result = await orchestrator.CreateAsync(
                    Request(temp, "1.*"), null, CancellationToken.None);

                string text = File.ReadAllText(result.CsprojPath);
                Assert.Contains(
                    "<ProjectReference Include=\"..\\UiKit\\UiKit.csproj\" />", text);
                Assert.Equal(1,
                    text.Split(new[] { "UiKit.csproj" }, StringSplitOptions.None).Length - 1);
            }
        }

        [Fact]
        public async Task Build_failure_reports_dotnet_output()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                var runner = Fixtures.CreateOrchestratorRunner(overrides: request =>
                {
                    if (request.Arguments.Count > 0 && request.Arguments[0] == "build")
                        return new ProcessRunResult(1, string.Empty, "CS0103: nombre no existe", TimeSpan.Zero);

                    return null;
                });
                var orchestrator = new CreationOrchestrator(runner, null, false);

                StudioException error = await Assert.ThrowsAsync<StudioException>(
                    () => orchestrator.CreateAsync(Request(temp), null, CancellationToken.None));

                Assert.Contains("CS0103", error.Message);
            }
        }
    }

    public sealed class CreatePluginRequestTests
    {
        [Fact]
        public void Valid_request_computes_target_directory()
        {
            var request = new CreatePluginRequest
            {
                Name = "Mi_Plugin.2",
                Author = "Yo",
                ParentDirectory = Path.GetTempPath(),
                GameFolder = Path.GetTempPath(),
                VersionSpec = "1.*"
            };

            request.Validate();

            Assert.True(request.UsesLatestVersion);
            Assert.Equal("1.*", request.EffectiveVersionSpec);
            Assert.EndsWith("Mi_Plugin.2", request.TargetDirectory);
        }

        [Theory]
        [InlineData("")]
        [InlineData("2EmpiezaMal")]
        [InlineData("con espacio")]
        [InlineData("acentué")]
        [InlineData("GTABridge")]
        public void Invalid_names_are_rejected(string name)
        {
            var request = new CreatePluginRequest
            {
                Name = name,
                ParentDirectory = Path.GetTempPath(),
                GameFolder = Path.GetTempPath()
            };

            Assert.Throws<StudioException>(request.Validate);
        }

        [Fact]
        public void Relative_parent_is_rejected()
        {
            var request = new CreatePluginRequest
            {
                Name = "MiPlugin",
                ParentDirectory = "relativa",
                GameFolder = Path.GetTempPath()
            };

            Assert.Throws<StudioException>(request.Validate);
        }

        [Fact]
        public void Invalid_version_is_rejected()
        {
            var request = new CreatePluginRequest
            {
                Name = "MiPlugin",
                ParentDirectory = Path.GetTempPath(),
                GameFolder = Path.GetTempPath(),
                VersionSpec = "latest"
            };

            Assert.Throws<StudioException>(request.Validate);
        }
    }
}
