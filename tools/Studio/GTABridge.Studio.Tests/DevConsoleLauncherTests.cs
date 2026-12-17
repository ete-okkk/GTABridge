using System;
using System.Diagnostics;
using System.IO;
using GTABridge.Studio.Core;
using Xunit;

namespace GTABridge.Studio.Tests
{
    public sealed class DevConsoleLauncherTests
    {
        private static string CreateExecutable(TempDirectory temp, string relativePath)
        {
            return temp.WriteFile(relativePath, "MZ fake devconsole");
        }

        [Fact]
        public void FindExecutable_UsesTheConfiguredFileAndFolder()
        {
            using (var temp = new TempDirectory())
            {
                string exe = CreateExecutable(temp, "tools/GTABridge.DevConsole.exe");
                Assert.Equal(Path.GetFullPath(exe), DevConsoleLauncher.FindExecutable(exe));

                Directory.CreateDirectory(temp.Combine("console"));
                string nested = CreateExecutable(temp, "console/GTABridge.DevConsole.exe");
                Assert.Equal(Path.GetFullPath(nested),
                    DevConsoleLauncher.FindExecutable(temp.Combine("console")));
            }
        }

        [Fact]
        public void FindExecutable_MissingConfiguredPathHasAClearError()
        {
            using (var temp = new TempDirectory())
            {
                StudioException error = Assert.Throws<StudioException>(
                    () => DevConsoleLauncher.FindExecutable(temp.Combine("missing.exe")));
                Assert.Contains("no existe", error.Message);
            }
        }

        [Fact]
        public void FindExecutable_PrefersTheGameInstallLayout()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp, "game");
                string expected = CreateExecutable(temp,
                    "game/GTABridge/DevConsole/GTABridge.DevConsole.exe");
                CreateExecutable(temp, "studio/GTABridge.DevConsole.exe");

                string found = DevConsoleLauncher.FindExecutable(
                    null, temp.Combine("game"), temp.Combine("studio"));

                Assert.Equal(Path.GetFullPath(expected), found);
            }
        }

        [Fact]
        public void FindExecutable_AcceptsThePluginsFolderAsGameRoot()
        {
            using (var temp = new TempDirectory())
            {
                Fixtures.CreateGame(temp, "game");
                string expected = CreateExecutable(temp,
                    "game/GTABridge/DevConsole/GTABridge.DevConsole.exe");

                string found = DevConsoleLauncher.FindExecutable(
                    null, temp.Combine("game", "GTABridge"), temp.Combine("nowhere"));

                Assert.Equal(Path.GetFullPath(expected), found);
            }
        }

        [Fact]
        public void FindExecutable_FindsNextToStudioAndInTheDevConsoleSubfolder()
        {
            using (var temp = new TempDirectory())
            {
                Directory.CreateDirectory(temp.Combine("studio"));
                string expected = CreateExecutable(temp, "studio/DevConsole/GTABridge.DevConsole.exe");
                string found = DevConsoleLauncher.FindExecutable(null, null, temp.Combine("studio"));
                Assert.Equal(Path.GetFullPath(expected), found);
            }
        }

        [Fact]
        public void FindExecutable_FindsAVersionedSetupSibling()
        {
            using (var temp = new TempDirectory())
            {
                Directory.CreateDirectory(temp.Combine("setup", "GTABridge.Studio-0.4.2", "bin"));
                string expected = CreateExecutable(temp,
                    "setup/GTABridge.DevConsole-0.2.0/GTABridge.DevConsole.exe");

                string found = DevConsoleLauncher.FindExecutable(null, null,
                    temp.Combine("setup", "GTABridge.Studio-0.4.2", "bin"));

                Assert.Equal(Path.GetFullPath(expected), found);
            }
        }

        [Fact]
        public void FindExecutable_FallsBackToTheRepositoryBuild()
        {
            using (var temp = new TempDirectory())
            {
                Directory.CreateDirectory(temp.Combine("repo", "app", "bin"));
                string expected = CreateExecutable(temp,
                    "repo/tools/DevConsole/GTABridge.DevConsole/bin/Release/GTABridge.DevConsole.exe");

                string found = DevConsoleLauncher.FindExecutable(null, null,
                    temp.Combine("repo", "app", "bin"));

                Assert.Equal(Path.GetFullPath(expected), found);
            }
        }

        [Fact]
        public void FindExecutable_MissingInstallHasTheZipAndFolderHint()
        {
            using (var temp = new TempDirectory())
            {
                Directory.CreateDirectory(temp.Combine("empty"));
                StudioException error = Assert.Throws<StudioException>(
                    () => DevConsoleLauncher.FindExecutable(null, null, temp.Combine("empty")));

                Assert.Contains("GTABridge.DevConsole-<versión>.zip", error.Message);
                Assert.Contains("DevConsole", error.Message);
            }
        }

        [Fact]
        public void StartInfo_PassesPidOnlyWhenTheGameIsRunning()
        {
            using (var temp = new TempDirectory())
            {
                string exe = CreateExecutable(temp, "devconsole/GTABridge.DevConsole.exe");

                ProcessStartInfo withPid = DevConsoleLauncher.StartInfo(exe, 4242);
                Assert.Equal(Path.GetFullPath(exe), withPid.FileName);
                Assert.Equal("--pid 4242", withPid.Arguments);
                Assert.True(withPid.UseShellExecute);
                Assert.Equal(Path.GetDirectoryName(Path.GetFullPath(exe)), withPid.WorkingDirectory);

                ProcessStartInfo withoutPid = DevConsoleLauncher.StartInfo(exe, null);
                Assert.Equal(string.Empty, withoutPid.Arguments);
            }
        }

        [Fact]
        public void LaunchUsesTheStarterAndWrapsFailures()
        {
            using (var temp = new TempDirectory())
            {
                string exe = CreateExecutable(temp, "GTABridge.DevConsole.exe");
                ProcessStartInfo captured = null;
                DevConsoleLauncher.Launch(exe, 77, psi => captured = psi);
                Assert.NotNull(captured);
                Assert.Equal("--pid 77", captured.Arguments);

                StudioException error = Assert.Throws<StudioException>(
                    () => DevConsoleLauncher.Launch(exe, null, psi => throw new InvalidOperationException("boom")));
                Assert.Contains("boom", error.Message);
            }
        }
    }
}
