using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using GTABridge.Studio.Core;
using Xunit;

namespace GTABridge.Studio.Tests
{
    public sealed class DesignerLauncherTests
    {
        private static string CreateExecutable(TempDirectory temp, string relativePath)
        {
            return temp.WriteFile(relativePath, "MZ fake designer");
        }

        [Fact]
        public void FindExecutable_UsesTheConfiguredFile()
        {
            using (var temp = new TempDirectory())
            {
                string expected = CreateExecutable(temp, "tools/GTABridge.Designer.exe");

                string found = DesignerLauncher.FindExecutable(expected);

                Assert.Equal(Path.GetFullPath(expected), found);
            }
        }

        [Fact]
        public void FindExecutable_UsesTheConfiguredFolder()
        {
            using (var temp = new TempDirectory())
            {
                Directory.CreateDirectory(temp.Combine("designer"));
                string expected = CreateExecutable(temp, "designer/GTABridge.Designer.exe");

                string found = DesignerLauncher.FindExecutable(temp.Combine("designer"));

                Assert.Equal(Path.GetFullPath(expected), found);
            }
        }

        [Fact]
        public void FindExecutable_MissingConfiguredPathHasAClearError()
        {
            using (var temp = new TempDirectory())
            {
                StudioException error = Assert.Throws<StudioException>(
                    () => DesignerLauncher.FindExecutable(temp.Combine("no-existe.exe")));

                Assert.Contains("no existe", error.Message);
                Assert.Contains("Ajustes", error.Message);
            }
        }

        [Fact]
        public void FindExecutable_PrefersTheFileNextToStudio()
        {
            using (var temp = new TempDirectory())
            {
                Directory.CreateDirectory(temp.Combine("studio"));
                string expected = CreateExecutable(temp, "studio/GTABridge.Designer.exe");

                string found = DesignerLauncher.FindExecutable(null, temp.Combine("studio"));

                Assert.Equal(Path.GetFullPath(expected), found);
            }
        }

        [Fact]
        public void FindExecutable_UsesTheDesignerSubfolder()
        {
            using (var temp = new TempDirectory())
            {
                Directory.CreateDirectory(temp.Combine("studio"));
                string expected = CreateExecutable(temp, "studio/Designer/GTABridge.Designer.exe");

                string found = DesignerLauncher.FindExecutable(null, temp.Combine("studio"));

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
                    "repo/tools/Designer/GTABridge.Designer/bin/Release/GTABridge.Designer.exe");

                string found = DesignerLauncher.FindExecutable(null, temp.Combine("repo", "app", "bin"));

                Assert.Equal(Path.GetFullPath(expected), found);
            }
        }

        [Fact]
        public void FindForms_FindsTheDesignerFilesAndSkipsBuildFolders()
        {
            using (var temp = new TempDirectory())
            {
                string main = temp.WriteFile("UI/MainForm.Designer.cs", "// main");
                temp.WriteFile("bin/Debug/Copied.Designer.cs", "// old build");
                temp.WriteFile("obj/Debug/Generated.Designer.cs", "// obj");

                IReadOnlyList<string> forms = DesignerLauncher.FindForms(temp.Path);

                Assert.Single(forms);
                Assert.Equal(Path.GetFullPath(main), forms[0]);
            }
        }

        [Fact]
        public void FindForms_SortsSeveralForms()
        {
            using (var temp = new TempDirectory())
            {
                string second = temp.WriteFile("UI/Zeta.Designer.cs", "// z");
                string first = temp.WriteFile("UI/Alpha.Designer.cs", "// a");

                IReadOnlyList<string> forms = DesignerLauncher.FindForms(temp.Path);

                Assert.Equal(new[] { Path.GetFullPath(first), Path.GetFullPath(second) }, forms);
            }
        }

        [Fact]
        public void FindForms_WithoutFormsHasAClearError()
        {
            using (var temp = new TempDirectory())
            {
                StudioException error = Assert.Throws<StudioException>(
                    () => DesignerLauncher.FindForms(temp.Path));

                Assert.Contains("formulario", error.Message);
                Assert.Contains("*.Designer.cs", error.Message);
            }
        }

        [Fact]
        public void FindFormsOrEmpty_returns_empty_for_a_fresh_project()
        {
            using (var temp = new TempDirectory())
            {
                Assert.Empty(DesignerLauncher.FindFormsOrEmpty(temp.Path));
            }
        }

        [Fact]
        public void FindExecutable_FindsAVersionedDesignerSiblingOfStudio()
        {
            using (var temp = new TempDirectory())
            {
                Directory.CreateDirectory(temp.Combine("setup", "GTABridge.Studio-0.4.1", "bin"));
                string expected = CreateExecutable(temp,
                    "setup/GTABridge.Designer-0.2.6/GTABridge.Designer.exe");

                string found = DesignerLauncher.FindExecutable(
                    null, temp.Combine("setup", "GTABridge.Studio-0.4.1", "bin"));

                Assert.Equal(Path.GetFullPath(expected), found);
            }
        }

        [Fact]
        public void NewFormStartInfo_passesNewFormAndConfiguration()
        {
            using (var temp = new TempDirectory())
            {
                string executable = CreateExecutable(temp, "designer/GTABridge.Designer.exe");
                string project = temp.WriteFile("plugin/MiPlugin.csproj", "<Project />");

                ProcessStartInfo info = DesignerLauncher.NewFormStartInfo(executable, project, "MainForm");

                Assert.Contains("--project \"" + project + "\"", info.Arguments);
                Assert.Contains("--new-form \"MainForm\"", info.Arguments);
                Assert.Contains("--configuration Debug", info.Arguments);
                Assert.True(info.UseShellExecute);
            }
        }

        [Fact]
        public void StartInfo_PassesProjectFormAndConfiguration()
        {
            using (var temp = new TempDirectory())
            {
                string executable = CreateExecutable(temp, "designer/GTABridge.Designer.exe");
                string project = temp.WriteFile("plugin/MiPlugin.csproj", "<Project />");
                string form = temp.WriteFile("plugin/UI/MainForm.Designer.cs", "// form");

                ProcessStartInfo info = DesignerLauncher.StartInfo(executable, project, form);

                Assert.Equal(Path.GetFullPath(executable), info.FileName);
                Assert.Contains("--project \"" + project + "\"", info.Arguments);
                Assert.Contains("--form \"" + form + "\"", info.Arguments);
                Assert.Contains("--configuration Debug", info.Arguments);
                Assert.Equal(Path.GetDirectoryName(Path.GetFullPath(executable)), info.WorkingDirectory);
                Assert.True(info.UseShellExecute);
            }
        }

        [Fact]
        public void StartInfo_MissingFormHasAClearError()
        {
            using (var temp = new TempDirectory())
            {
                string executable = CreateExecutable(temp, "GTABridge.Designer.exe");
                string project = temp.WriteFile("MiPlugin.csproj", "<Project />");

                StudioException error = Assert.Throws<StudioException>(
                    () => DesignerLauncher.StartInfo(executable, project, temp.Combine("no.Designer.cs")));

                Assert.Contains("formulario", error.Message);
            }
        }

        [Fact]
        public void Launch_UsesTheStarterWithoutOpeningWindows()
        {
            using (var temp = new TempDirectory())
            {
                string executable = CreateExecutable(temp, "GTABridge.Designer.exe");
                string project = temp.WriteFile("MiPlugin.csproj", "<Project />");
                string form = temp.WriteFile("MainForm.Designer.cs", "// form");
                ProcessStartInfo captured = null;

                DesignerLauncher.Launch(executable, project, form, psi => captured = psi);

                Assert.NotNull(captured);
                Assert.Contains("--project", captured.Arguments);
            }
        }
    }
}
