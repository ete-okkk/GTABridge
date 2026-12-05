using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GTABridge.Studio.Core;
using Xunit;

namespace GTABridge.Studio.Tests
{
    public sealed class DeployedPluginsTests
    {
        [Fact]
        public void Reads_enabled_and_disabled_and_ignores_other_files()
        {
            using (var temp = new TempDirectory())
            {
                temp.WriteFile("MiPlugin.net.dll", "plugin");
                temp.WriteFile("Demo.net.dll.disabled", "plugin");
                temp.WriteFile("GTABridge.dll", "runtime");
                temp.WriteFile("notes.txt", "no es un plugin");

                IReadOnlyList<DeployedPlugin> plugins = DeployedPlugins.Read(temp.Path);

                Assert.Equal(2, plugins.Count);
                DeployedPlugin enabled = plugins.Single(p => p.Enabled);
                Assert.Equal("MiPlugin", enabled.DisplayName);
                Assert.Equal("MiPlugin.net.dll", enabled.FileName);

                DeployedPlugin disabled = plugins.Single(p => !p.Enabled);
                Assert.Equal("Demo", disabled.DisplayName);
                Assert.Equal("Demo.net.dll.disabled", disabled.FileName);
            }
        }

        [Fact]
        public void Toggle_renames_both_ways_without_touching_content()
        {
            using (var temp = new TempDirectory())
            {
                string original = temp.WriteFile("MiPlugin.net.dll", "contenido");
                DeployedPlugin plugin = DeployedPlugins.Read(temp.Path).Single();

                DeployedPlugin disabled = DeployedPlugins.Toggle(plugin);

                Assert.False(disabled.Enabled);
                Assert.True(File.Exists(temp.Combine("MiPlugin.net.dll.disabled")));
                Assert.False(File.Exists(temp.Combine("MiPlugin.net.dll")));
                Assert.Equal("contenido", File.ReadAllText(disabled.FullPath));

                DeployedPlugin enabled = DeployedPlugins.Toggle(disabled);

                Assert.True(enabled.Enabled);
                Assert.True(File.Exists(temp.Combine("MiPlugin.net.dll")));
                Assert.False(File.Exists(temp.Combine("MiPlugin.net.dll.disabled")));
                Assert.Equal(original, enabled.FullPath);
            }
        }

        [Fact]
        public void Toggle_refuses_to_overwrite_an_existing_target()
        {
            using (var temp = new TempDirectory())
            {
                temp.WriteFile("MiPlugin.net.dll", "activo");
                temp.WriteFile("MiPlugin.net.dll.disabled", "desactivado");
                DeployedPlugin plugin = DeployedPlugins.Read(temp.Path).Single(p => p.Enabled);

                StudioException error = Assert.Throws<StudioException>(
                    () => DeployedPlugins.Toggle(plugin));

                Assert.Contains("Ya existe", error.Message);
                Assert.True(File.Exists(temp.Combine("MiPlugin.net.dll")));
                Assert.True(File.Exists(temp.Combine("MiPlugin.net.dll.disabled")));
            }
        }

        [Fact]
        public void Missing_folder_returns_an_empty_list()
        {
            using (var temp = new TempDirectory())
            {
                Assert.Empty(DeployedPlugins.Read(temp.Combine("no-existe")));
                Assert.Empty(DeployedPlugins.Read(null));
            }
        }
    }

    public sealed class GameLogTests
    {
        private const string SampleLog =
            "19:05:25.149 INFO  [GTABridge] version 1.0.1 | fingerprint: exact\n" +
            "19:05:25.150 INFO  [GTABridge] ViceCity ViceCity10en | C:\\juego\\gta-vc.exe (3088896 bytes, PE checksum 0x002F4042)\n" +
            "19:05:25.199 WARN  [GTABridge] hotkey G declared by MiPlugin and test\n" +
            "19:05:25.210 INFO  [GTABridge] ViceCity ViceCity10en | hooks: 11 | plugins: 2\n" +
            "19:05:25.210 INFO  [plugins] Demo [1.0] | MiPlugin.Plugin [MiPlugin 1.0.0]\n" +
            "19:05:25.210 INFO  [GTABridge]   loaded Demo [1.0]\n" +
            "19:05:25.211 INFO  [GTABridge]   loaded MiPlugin.Plugin [MiPlugin 1.0.0]\n" +
            "19:05:26.000 ERROR [GTABridge] Unhandled exception 0xC0000005\n";

        [Fact]
        public void Summary_reads_header_loaded_plugins_and_counts()
        {
            GameLogSummary summary = GameLogs.ParseSummary(SampleLog);

            Assert.Equal("1.0.1", summary.Version);
            Assert.Equal("exact", summary.Fingerprint);
            Assert.Equal(11, summary.Hooks);
            Assert.Equal(2, summary.Plugins);
            Assert.Equal(
                new[] { "Demo [1.0]", "MiPlugin.Plugin [MiPlugin 1.0.0]" },
                summary.LoadedPlugins.ToArray());
            Assert.Equal(1, summary.Errors);
            Assert.Equal(1, summary.Warnings);
            Assert.True(summary.HasHeader);
        }

        [Fact]
        public void Classifier_highlights_errors_avs_and_loaded_lines()
        {
            Assert.Equal(LogLineKind.Error,
                GameLogLines.Classify("10:00:00.000 ERROR [GTABridge] algo fallo"));
            Assert.Equal(LogLineKind.Error,
                GameLogLines.Classify("10:00:00.000 ERROR [GTABridge] 0xC0000005"));
            Assert.Equal(LogLineKind.Error,
                GameLogLines.Classify("10:00:00.000 ERROR [GTABridge] access violation"));
            Assert.Equal(LogLineKind.Warning,
                GameLogLines.Classify("10:00:00.000 WARN  [GTABridge] aviso: prueba"));
            Assert.Equal(LogLineKind.Loaded,
                GameLogLines.Classify("10:00:00.000 INFO  [GTABridge]   loaded MiPlugin"));
            Assert.Equal(LogLineKind.Header,
                GameLogLines.Classify("10:00:00.000 INFO  [GTABridge] version 1.0.1"));
            Assert.Equal(LogLineKind.Normal,
                GameLogLines.Classify("10:00:00.000 INFO  algo sin marcador"));

            // El checksum de la cabecera no es una AV.
            Assert.Equal(LogLineKind.Header,
                GameLogLines.Classify(
                    "10:00:00.000 INFO  [GTABridge] gta-vc.exe (3088896 bytes, PE checksum 0x002F4042)"));
        }

        [Fact]
        public void Find_latest_uses_the_newest_file()
        {
            using (var temp = new TempDirectory())
            {
                string logs = temp.Combine("GTABridge", "logs");
                Directory.CreateDirectory(logs);
                string older = Path.Combine(logs, "gtabridge-2026-12-05_100000.log");
                string newer = Path.Combine(logs, "gtabridge-2026-12-05_110000.log");
                File.WriteAllText(older, "viejo");
                File.WriteAllText(newer, "nuevo");
                File.SetLastWriteTimeUtc(older, new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc));
                File.SetLastWriteTimeUtc(newer, new DateTime(2026, 12, 5, 11, 0, 0, DateTimeKind.Utc));

                Assert.Equal(newer, GameLogs.FindLatest(Path.Combine(temp.Path, "GTABridge")));
                Assert.Null(GameLogs.FindLatest(temp.Combine("GTABridge", "no-logs")));
            }
        }

        [Fact]
        public void Tail_and_incremental_read_follow_an_open_file()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("gtabridge.log", "linea 1\nlinea 2\n");

                Assert.Equal("linea 1\nlinea 2\n", GameLogs.ReadTail(path, 1024));
                Assert.Equal("linea 2\n", GameLogs.ReadTail(path, 8));

                long offset = new FileInfo(path).Length;
                Assert.Equal(string.Empty, GameLogs.ReadNew(path, offset).Text);

                File.AppendAllText(path, "linea 3\n");
                LogReadResult read = GameLogs.ReadNew(path, offset);

                Assert.False(read.Reset);
                Assert.Equal("linea 3\n", read.Text);
                Assert.Equal(new FileInfo(path).Length, read.Offset);

                File.WriteAllText(path, "nuevo\n");
                LogReadResult afterTruncate = GameLogs.ReadNew(path, read.Offset);
                Assert.True(afterTruncate.Reset);
            }
        }

        [Fact]
        public void Incremental_read_does_not_split_a_utf8_character()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.Combine("utf8.log");
                File.WriteAllBytes(path, Encoding.UTF8.GetBytes("a\u00e9b"));

                LogReadResult first = GameLogs.ReadNew(path, 0, maxBytes: 2);
                Assert.Equal("a", first.Text);
                Assert.Equal(1, first.Offset);

                LogReadResult second = GameLogs.ReadNew(path, first.Offset, maxBytes: 2);
                Assert.Equal("\u00e9", second.Text);
                Assert.Equal(3, second.Offset);
            }
        }

        [Fact]
        public void Summary_reads_a_file_on_disk()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("gtabridge.log", SampleLog);
                GameLogSummary summary = GameLogs.ReadSummary(path);

                Assert.Equal("1.0.1", summary.Version);
                Assert.Equal(1, summary.Errors);
                Assert.False(summary.PartialScan);
            }
        }
    }

    public sealed class DevLoopTests
    {
        [Fact]
        public void Start_info_runs_powershell_with_the_script_and_working_directory()
        {
            using (var temp = new TempDirectory())
            {
                temp.WriteFile("dev.ps1", "# dev");

                System.Diagnostics.ProcessStartInfo info = DevLoop.StartInfo(temp.Path);

                Assert.Equal("powershell.exe", info.FileName);
                Assert.Contains("-ExecutionPolicy Bypass", info.Arguments);
                Assert.Contains("-File \"" + temp.Combine("dev.ps1") + "\"", info.Arguments);
                Assert.Equal(temp.Path, info.WorkingDirectory);
                Assert.True(info.UseShellExecute);
            }
        }

        [Fact]
        public void Missing_script_has_a_clear_error()
        {
            using (var temp = new TempDirectory())
            {
                StudioException error = Assert.Throws<StudioException>(
                    () => DevLoop.StartInfo(temp.Path));
                Assert.Contains("dev.ps1", error.Message);
            }
        }

        [Fact]
        public void Launch_uses_the_starter_without_opening_windows()
        {
            using (var temp = new TempDirectory())
            {
                temp.WriteFile("dev.ps1", "# dev");
                System.Diagnostics.ProcessStartInfo captured = null;

                DevLoop.Launch(temp.Path, psi => captured = psi);

                Assert.NotNull(captured);
                Assert.Equal(temp.Path, captured.WorkingDirectory);
            }
        }
    }

    public sealed class VersionChangeTests
    {
        private static FakeProcessRunner RunnerFor(string resolved, Func<ProcessRunRequest, ProcessRunResult> overrides = null)
        {
            var runner = new FakeProcessRunner();
            runner.Handler = request =>
            {
                if (overrides != null)
                {
                    ProcessRunResult custom = overrides(request);
                    if (custom != null)
                        return custom;
                }

                string first = request.Arguments.Count > 0 ? request.Arguments[0] : string.Empty;
                if (first == "list")
                    return new ProcessRunResult(0, Fixtures.PackageListJson(resolved), string.Empty, TimeSpan.Zero);

                return new ProcessRunResult(0, string.Empty, string.Empty, TimeSpan.Zero);
            };
            return runner;
        }

        [Fact]
        public async Task Changes_exact_version_and_verifies_it()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("MiPlugin.csproj",
                    Fixtures.CsprojWithFloatingVersion.Replace("1.*", "1.0.1"), bom: true);

                var orchestrator = new VersionChangeOrchestrator(RunnerFor("1.0.0"));
                VersionChangeResult result = await orchestrator.ChangeAsync(
                    path, "1.0.0", null, CancellationToken.None);

                Assert.True(result.Changed);
                Assert.Equal("1.0.1", result.PreviousSpec);
                Assert.Equal("1.0.0", result.NewSpec);
                Assert.Equal("1.0.0", result.ResolvedVersion);
                Assert.Contains("Version=\"1.0.0\"", File.ReadAllText(path));
            }
        }

        [Fact]
        public async Task Floating_version_accepts_any_stable_one_x()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("MiPlugin.csproj",
                    Fixtures.CsprojWithFloatingVersion.Replace("1.*", "1.0.1"));
                var orchestrator = new VersionChangeOrchestrator(RunnerFor("1.2.0"));

                VersionChangeResult result = await orchestrator.ChangeAsync(
                    path, "1.*", null, CancellationToken.None);

                Assert.True(result.Changed);
                Assert.Equal("1.*", result.NewSpec);
                Assert.Equal("1.2.0", result.ResolvedVersion);
                Assert.Contains("Version=\"1.*\"", File.ReadAllText(path));
            }
        }

        [Fact]
        public async Task Same_version_is_a_no_op()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("MiPlugin.csproj",
                    Fixtures.CsprojWithFloatingVersion.Replace("1.*", "1.0.1"));
                var runner = RunnerFor("1.0.1");
                var orchestrator = new VersionChangeOrchestrator(runner);

                VersionChangeResult result = await orchestrator.ChangeAsync(
                    path, "1.0.1", null, CancellationToken.None);

                Assert.False(result.Changed);
                Assert.Equal("1.0.1", result.ResolvedVersion);
                Assert.Single(runner.Requests);
                Assert.Equal("list", runner.Requests[0].Arguments[0]);
            }
        }

        [Fact]
        public async Task Restore_failure_rolls_back_the_csproj()
        {
            using (var temp = new TempDirectory())
            {
                string content = Fixtures.CsprojWithFloatingVersion.Replace("1.*", "1.0.1");
                string path = temp.WriteFile("MiPlugin.csproj", content, bom: true);
                byte[] before = File.ReadAllBytes(path);

                var runner = RunnerFor("1.0.0", request =>
                    request.Arguments[0] == "restore"
                        ? new ProcessRunResult(1, string.Empty, "restore roto", TimeSpan.Zero)
                        : null);
                var orchestrator = new VersionChangeOrchestrator(runner);

                StudioException error = await Assert.ThrowsAsync<StudioException>(
                    () => orchestrator.ChangeAsync(path, "1.0.0", null, CancellationToken.None));

                Assert.Contains("restore", error.Message);
                Assert.Equal(before, File.ReadAllBytes(path));
            }
        }

        [Fact]
        public async Task Version_mismatch_after_retry_rolls_back()
        {
            using (var temp = new TempDirectory())
            {
                string content = Fixtures.CsprojWithFloatingVersion.Replace("1.*", "1.0.1");
                string path = temp.WriteFile("MiPlugin.csproj", content);
                byte[] before = File.ReadAllBytes(path);
                int listCalls = 0;

                var runner = RunnerFor("1.0.0", request =>
                {
                    if (request.Arguments[0] != "list")
                        return null;

                    listCalls++;
                    return new ProcessRunResult(0, Fixtures.PackageListJson("1.0.0"),
                        string.Empty, TimeSpan.Zero);
                });
                var orchestrator = new VersionChangeOrchestrator(runner);

                StudioException error = await Assert.ThrowsAsync<StudioException>(
                    () => orchestrator.ChangeAsync(path, "1.9.9", null, CancellationToken.None));

                Assert.Contains("1.9.9", error.Message);
                Assert.Contains("restaura", error.Message);
                Assert.True(listCalls >= 1);
                Assert.Equal(before, File.ReadAllBytes(path));
                Assert.Contains("Version=\"1.0.1\"", File.ReadAllText(path));
            }
        }

        [Fact]
        public async Task Project_without_the_reference_is_rejected_without_touching_it()
        {
            using (var temp = new TempDirectory())
            {
                const string content = "<Project><PropertyGroup></PropertyGroup></Project>";
                string path = temp.WriteFile("MiPlugin.csproj", content);
                var orchestrator = new VersionChangeOrchestrator(RunnerFor("1.0.1"));

                StudioException error = await Assert.ThrowsAsync<StudioException>(
                    () => orchestrator.ChangeAsync(path, "1.0.0", null, CancellationToken.None));

                Assert.Contains("GTABridge.VC", error.Message);
                Assert.Equal(content, File.ReadAllText(path));
            }
        }

        [Fact]
        public async Task Unreadable_resolved_version_keeps_the_patch_with_a_warning()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("MiPlugin.csproj",
                    Fixtures.CsprojWithFloatingVersion.Replace("1.*", "1.0.1"));

                var runner = RunnerFor("1.0.0", request =>
                    request.Arguments[0] == "list"
                        ? new ProcessRunResult(1, string.Empty, "sin list", TimeSpan.Zero)
                        : null);
                var orchestrator = new VersionChangeOrchestrator(runner);

                VersionChangeResult result = await orchestrator.ChangeAsync(
                    path, "1.0.0", null, CancellationToken.None);

                Assert.True(result.Changed);
                Assert.Null(result.ResolvedVersion);
                Assert.Single(result.Warnings);
                Assert.Contains("Version=\"1.0.0\"", File.ReadAllText(path));
            }
        }
    }

    public sealed class PackageVersionsMatchTests
    {
        [Fact]
        public void Exact_and_floating_specs()
        {
            Assert.True(PackageVersions.MatchesSpec("1.0.1", "1.0.1"));
            Assert.False(PackageVersions.MatchesSpec("1.0.1", "1.0.0"));
            Assert.True(PackageVersions.MatchesSpec("1.*", "1.2.0"));
            Assert.False(PackageVersions.MatchesSpec("1.*", "2.0.0"));
            Assert.False(PackageVersions.MatchesSpec("1.*", "1.1.0-beta"));
            Assert.False(PackageVersions.MatchesSpec("1.*", null));
        }
    }
}
