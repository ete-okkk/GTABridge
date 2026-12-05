using System.IO;
using GTABridge.Studio.Core;
using Xunit;

namespace GTABridge.Studio.Tests
{
    public sealed class GameInstallTests
    {
        [Fact]
        public void Resolve_game_root_normalizes_plugins_folder()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                string root = temp.Combine("game");

                GameLocation location = GameInstall.Resolve(root);

                Assert.Equal(Path.GetFullPath(root).TrimEnd('\\'), location.GameRoot);
                Assert.Equal(Path.Combine(root, "GTABridge"), location.PluginsFolder);
                Assert.True(location.HasExpectedSize);
            }
        }

        [Fact]
        public void Resolve_accepts_the_plugins_folder_itself()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                string plugins = Path.Combine(temp.Combine("game"), "GTABridge");
                Directory.CreateDirectory(plugins);

                GameLocation location = GameInstall.Resolve(plugins);

                Assert.Equal(Path.GetFullPath(temp.Combine("game")).TrimEnd('\\'), location.GameRoot);
            }
        }

        [Fact]
        public void Resolve_missing_executable_has_clear_error()
        {
            using (var temp = new TempDirectory())
            {
                StudioException error = Assert.Throws<StudioException>(
                    () => GameInstall.Resolve(temp.Combine("nada")));

                Assert.Contains("gta-vc.exe", error.Message);
            }
        }

        [Fact]
        public void Size_mismatch_warns_but_resolves()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp, size: 1234);
                GameLocation location = GameInstall.Resolve(temp.Combine("game"));

                Assert.False(location.HasExpectedSize);
                Assert.Contains("aviso", GameInstall.DescribeSize(location));
                Assert.Contains("1234", GameInstall.DescribeSize(location));
            }
        }

        [Fact]
        public void Probe_write_creates_and_removes_the_temporary_file()
        {
            using (var temp = new TempDirectory())
            {
                string plugins = temp.Combine("GTABridge");

                WriteProbeResult result = GameInstall.ProbeWrite(plugins);

                Assert.True(result.CanWrite);
                Assert.Null(result.Error);
                Assert.Empty(Directory.GetFiles(plugins));
            }
        }

        [Fact]
        public void Probe_write_reports_failure_when_the_path_is_a_file()
        {
            using (var temp = new TempDirectory())
            {
                string blocked = temp.WriteFile("bloqueado", "x");

                WriteProbeResult result = GameInstall.ProbeWrite(blocked);

                Assert.False(result.CanWrite);
                Assert.NotNull(result.Error);
                Assert.True(result.NeedsElevation);
            }
        }

        [Fact]
        public void Deployed_path_uses_assembly_name()
        {
            string path = GameInstall.DeployedPluginPath(@"C:\juego\GTABridge", "MiPlugin.net");
            Assert.Equal(@"C:\juego\GTABridge\MiPlugin.net.dll", path);
        }
    }

    public sealed class ProjectInspectorTests
    {
        [Fact]
        public void Inspect_reads_name_version_and_deployed_state()
        {
            using (var temp = new TempDirectory())
            {
                string plugins = temp.Combine("game", "GTABridge");
                string csproj = Fixtures.CreateProject(temp, "MiPlugin", "MiPlugin", "1.0.1", plugins);

                ProjectDetails details = ProjectInspector.Inspect(csproj, new StudioSettings());

                Assert.Equal("MiPlugin", details.Name);
                Assert.Equal("MiPlugin.net", details.AssemblyName);
                Assert.Equal("1.0.1", details.PinnedVersion);
                Assert.Equal(plugins, details.PluginsFolder);
                Assert.True(details.IsDeployed);
                Assert.Equal(Path.Combine(plugins, "MiPlugin.net.dll"), details.DeployedDllPath);
            }
        }

        [Fact]
        public void Inspect_without_local_props_uses_settings_fallback()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp);
                string csproj = Fixtures.CreateProject(temp, "MiPlugin", "MiPlugin", "1.0.1");
                var settings = new StudioSettings { DefaultGameFolder = temp.Combine("game") };

                ProjectDetails details = ProjectInspector.Inspect(csproj, settings);

                Assert.Equal(Path.Combine(temp.Combine("game"), "GTABridge"), details.PluginsFolder);
                Assert.False(details.IsDeployed);
            }
        }

        [Fact]
        public void Inspect_without_any_game_location_has_no_plugins_folder()
        {
            using (var temp = new TempDirectory())
            {
                string csproj = Fixtures.CreateProject(temp, "MiPlugin", "MiPlugin", "1.0.1");

                ProjectDetails details = ProjectInspector.Inspect(csproj, new StudioSettings());

                Assert.Null(details.PluginsFolder);
                Assert.False(details.IsDeployed);
            }
        }

        [Fact]
        public void Inspect_missing_project_throws()
        {
            using (var temp = new TempDirectory())
            {
                Assert.Throws<StudioException>(
                    () => ProjectInspector.Inspect(temp.Combine("nope.csproj"), new StudioSettings()));
            }
        }

        [Fact]
        public void Resolve_accepts_a_directory_with_one_csproj()
        {
            using (var temp = new TempDirectory())
            {
                string csproj = Fixtures.CreateProject(temp, "MiPlugin", "MiPlugin", "1.0.1");

                Assert.Equal(csproj, ProjectInspector.ResolveCsproj(temp.Combine("MiPlugin")));
                ProjectDetails details = ProjectInspector.Inspect(temp.Combine("MiPlugin"), new StudioSettings());
                Assert.Equal("MiPlugin", details.Name);
            }
        }

        [Fact]
        public void Resolve_rejects_directory_without_csproj()
        {
            using (var temp = new TempDirectory())
            {
                Directory.CreateDirectory(temp.Combine("vacia"));
                StudioException error = Assert.Throws<StudioException>(
                    () => ProjectInspector.ResolveCsproj(temp.Combine("vacia")));
                Assert.Contains("ningun .csproj", error.Message);
            }
        }

        [Fact]
        public void Resolve_rejects_directory_with_several_csproj()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateProject(temp, "varios", "A", "1.0.1");
                Directory.CreateDirectory(temp.Combine("varios"));
                File.WriteAllText(temp.Combine("varios", "B.csproj"), "<Project />");

                StudioException error = Assert.Throws<StudioException>(
                    () => ProjectInspector.ResolveCsproj(temp.Combine("varios")));
                Assert.Contains("varios .csproj", error.Message);
            }
        }

        [Fact]
        public void Resolve_rejects_non_csproj_files_and_missing_paths()
        {
            using (var temp = new TempDirectory())
            {
                string text = temp.WriteFile("notas.txt", "x");
                Assert.Throws<StudioException>(() => ProjectInspector.ResolveCsproj(text));
                Assert.Throws<StudioException>(() => ProjectInspector.ResolveCsproj(temp.Combine("nope")));
            }
        }

        [Fact]
        public void Display_name_strips_net_suffix()
        {
            Assert.Equal("MiPlugin", PluginNaming.DisplayNameFromAssembly("MiPlugin.net"));
            Assert.Equal("Otro", PluginNaming.DisplayNameFromAssembly("Otro"));
        }
    }
}
