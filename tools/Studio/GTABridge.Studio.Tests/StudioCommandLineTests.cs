using System;
using System.Diagnostics;
using System.IO;
using GTABridge.Studio.Core;
using Xunit;

namespace GTABridge.Studio.Tests
{
    public sealed class StudioCommandLineTests
    {
        [Fact]
        public void No_arguments_starts_the_gui()
        {
            StudioOptions options = StudioCommandLine.Parse(new string[0]);
            Assert.Equal(StudioMode.Gui, options.Mode);
            Assert.Null(options.ResumePath);
        }

        [Fact]
        public void Resume_keeps_the_pending_path()
        {
            StudioOptions options = StudioCommandLine.Parse(new[] { "--resume", @"C:\tmp\pending.json" });
            Assert.Equal(StudioMode.Gui, options.Mode);
            Assert.Equal(@"C:\tmp\pending.json", options.ResumePath);
        }

        [Fact]
        public void Headless_create_reads_all_fields()
        {
            StudioOptions options = StudioCommandLine.Parse(new[]
            {
                "--create-headless",
                "--name", "MiPlugin",
                "--author", "Tester",
                "--parent", @"C:\proyectos",
                "--game", @"C:\Juegos\GTA VC",
                "--version", "1.0.1",
                "--log", @"C:\tmp\studio.log",
                "--launch",
                "--show-console"
            });

            Assert.Equal(StudioMode.CreateHeadless, options.Mode);
            Assert.Equal("MiPlugin", options.CreateRequest.Name);
            Assert.Equal("Tester", options.CreateRequest.Author);
            Assert.Equal("1.0.1", options.CreateRequest.VersionSpec);
            Assert.Equal(@"C:\tmp\studio.log", options.LogPath);
            Assert.True(options.LaunchGame);
            Assert.True(options.ShowConsole);
        }

        [Fact]
        public void Headless_defaults_version_to_latest_and_author_to_studio()
        {
            StudioOptions options = StudioCommandLine.Parse(new[]
            {
                "--create-headless",
                "--name", "MiPlugin",
                "--parent", @"C:\proyectos",
                "--game", @"C:\Juegos\GTA VC"
            });

            Assert.True(options.CreateRequest.UsesLatestVersion);
            Assert.Equal("GTABridge Studio", options.CreateRequest.Author);
        }

        [Fact]
        public void Headless_without_required_fields_throws()
        {
            Assert.Throws<StudioException>(() => StudioCommandLine.Parse(
                new[] { "--create-headless", "--name", "MiPlugin" }));
        }

        [Fact]
        public void Unknown_argument_throws()
        {
            Assert.Throws<StudioException>(() => StudioCommandLine.Parse(new[] { "--wat" }));
        }

        [Fact]
        public void Help_returns_help_and_usage_mentions_resume()
        {
            StudioOptions options = StudioCommandLine.Parse(new[] { "--help" });
            Assert.Equal(StudioMode.Help, options.Mode);
            Assert.Contains("--resume", StudioCommandLine.HelpText);
            Assert.Contains("--create-headless", StudioCommandLine.HelpText);
        }

        [Fact]
        public void Elevation_start_info_uses_runas_and_resume()
        {
            ProcessStartInfo info = ElevationHelper.BuildElevatedStartInfo(@"C:\tmp\pending.json");

            Assert.True(info.UseShellExecute);
            Assert.Equal("runas", info.Verb);
            Assert.Contains("--resume", info.Arguments);
            Assert.Contains("pending.json", info.Arguments);
        }
    }

    public sealed class EditorLauncherTests
    {
        [Fact]
        public void VsCode_launches_code()
        {
            using (var temp = new TempDirectory())
            {
                ProcessStartInfo captured = null;

                bool result = EditorLauncher.Launch(temp.Path, EditorKind.VsCode, false, psi => captured = psi);

                Assert.True(result);
                Assert.Equal("code", captured.FileName);
                Assert.Contains(temp.Path, captured.Arguments);
            }
        }

        [Fact]
        public void Explorer_launches_explorer()
        {
            using (var temp = new TempDirectory())
            {
                ProcessStartInfo captured = null;

                EditorLauncher.Launch(temp.Path, EditorKind.Explorer, false, psi => captured = psi);

                Assert.Equal("explorer.exe", captured.FileName);
                Assert.Contains(temp.Path, captured.Arguments);
            }
        }

        [Fact]
        public void VisualStudio_without_installation_has_clear_error()
        {
            if (EditorLauncher.FindVisualStudio() != null)
                return; // en una maquina con VS hay una ruta valida; el caso ya esta cubierto

            using (var temp = new TempDirectory())
            {
                Assert.Throws<StudioException>(
                    () => EditorLauncher.Launch(temp.Path, EditorKind.VisualStudio, false, psi => { }));
            }
        }

        [Fact]
        public void Missing_directory_throws()
        {
            Assert.Throws<StudioException>(
                () => EditorLauncher.Launch(@"C:\no-existe-studio-xyz", EditorKind.Explorer, false, psi => { }));
        }
    }
}
