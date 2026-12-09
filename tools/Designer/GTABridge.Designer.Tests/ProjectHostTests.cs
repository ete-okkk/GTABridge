using System;
using System.IO;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    public sealed class ProjectHostTests
    {
        [Fact]
        public void Build_WithoutProject_Throws()
        {
            DesignerException error = Assert.Throws<DesignerException>(
                () => Host(new FakeProcessRunner()).Build("   ", "Debug"));

            Assert.Contains("No project", error.Message);
        }

        [Fact]
        public void Build_MissingProject_Throws()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string project = Path.Combine(temp.Path, "Missing.csproj");

                DesignerException error = Assert.Throws<DesignerException>(
                    () => Host(new FakeProcessRunner()).Build(project, "Debug"));

                Assert.Contains("Project not found", error.Message);
            }
        }

        [Fact]
        public void Build_NonProjectFile_Throws()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string notes = temp.File("notes.txt", "not a project");

                DesignerException error = Assert.Throws<DesignerException>(
                    () => Host(new FakeProcessRunner()).Build(notes, "Debug"));

                Assert.Contains(".csproj", error.Message);
            }
        }

        [Fact]
        public void Build_Success_ReturnsTheTargetMsBuildReported()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string project = temp.File(@"mod with space\Mod.csproj", "<Project />");
                string dll = temp.File(@"mod with space\bin\Debug\Mod.net.dll", "placeholder");
                FakeProcessRunner runner = SuccessfulRunner(dll, "Mod.net");

                ProjectOutput output = Host(runner).Build(project, "Debug");

                Assert.Equal(Path.GetFullPath(project), output.ProjectPath);
                Assert.Equal(Path.GetFullPath(dll), output.TargetPath);
                Assert.Equal(Path.GetDirectoryName(Path.GetFullPath(dll)), output.OutputDirectory);
                Assert.Equal("Mod.net", output.AssemblyName);
                Assert.Equal("Debug", output.Configuration);
            }
        }

        [Fact]
        public void Build_RunsDotnetInTheProjectFolder()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string project = temp.File("Mod.csproj", "<Project />");
                string dll = temp.File(@"bin\Debug\Mod.dll", "placeholder");
                FakeProcessRunner runner = SuccessfulRunner(dll, "Mod");

                Host(runner).Build(project, "Debug");

                Assert.Equal("dotnet", runner.BuildCall.FileName);
                Assert.Equal(Path.GetDirectoryName(Path.GetFullPath(project)), runner.BuildCall.WorkingDirectory);
                Assert.Contains("--nologo", runner.BuildCall.Arguments);
            }
        }

        [Fact]
        public void Build_Release_PassesTheConfigurationToBuildAndQuery()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string project = temp.File("Mod.csproj", "<Project />");
                string dll = temp.File(@"bin\Release\Mod.dll", "placeholder");
                FakeProcessRunner runner = SuccessfulRunner(dll, "Mod");

                ProjectOutput output = Host(runner).Build(project, "Release");

                Assert.Contains("-c Release", runner.BuildCall.Arguments);
                Assert.Contains("-p:Configuration=Release", runner.QueryCall.Arguments);
                Assert.Contains("-getProperty:TargetPath", runner.QueryCall.Arguments);
                Assert.Equal("Release", output.Configuration);
            }
        }

        [Fact]
        public void Build_FailedBuild_ShowsTheCompilerError()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string project = temp.File("Mod.csproj", "<Project />");
                FakeProcessRunner runner = new FakeProcessRunner
                {
                    Handler = call => new ProcessResult(1, "MSBuild version 17", "error CS0103: The name 'Foo' does not exist")
                };

                DesignerException error = Assert.Throws<DesignerException>(
                    () => Host(runner).Build(project, "Debug"));

                Assert.Contains("did not build", error.Message);
                Assert.Contains("CS0103", error.Message);
                Assert.Single(runner.Calls);
            }
        }

        [Fact]
        public void Build_QueryFailure_IsReported()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string project = temp.File("Mod.csproj", "<Project />");
                FakeProcessRunner runner = new FakeProcessRunner
                {
                    Handler = call => call.Arguments.StartsWith("build ", StringComparison.Ordinal)
                        ? new ProcessResult(0, "Build succeeded.", string.Empty)
                        : new ProcessResult(1, string.Empty, "MSB1009: Project file does not exist.")
                };

                DesignerException error = Assert.Throws<DesignerException>(
                    () => Host(runner).Build(project, "Debug"));

                Assert.Contains("could not describe", error.Message);
                Assert.Contains("MSB1009", error.Message);
            }
        }

        [Fact]
        public void Build_WithoutTargetPath_IsReported()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string project = temp.File("Mod.csproj", "<Project />");
                FakeProcessRunner runner = new FakeProcessRunner
                {
                    Handler = call => call.Arguments.StartsWith("build ", StringComparison.Ordinal)
                        ? new ProcessResult(0, "Build succeeded.", string.Empty)
                        : new ProcessResult(0, "{ \"Properties\": { \"AssemblyName\": \"Mod\" } }", string.Empty)
                };

                DesignerException error = Assert.Throws<DesignerException>(
                    () => Host(runner).Build(project, "Debug"));

                Assert.Contains("did not return TargetPath", error.Message);
            }
        }

        [Fact]
        public void Build_MissingAssemblyAfterBuild_IsReported()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string project = temp.File("Mod.csproj", "<Project />");
                string dll = Path.Combine(temp.Path, @"bin\Debug\Mod.dll");
                FakeProcessRunner runner = SuccessfulRunner(dll, "Mod");

                DesignerException error = Assert.Throws<DesignerException>(
                    () => Host(runner).Build(project, "Debug"));

                Assert.Contains("was not found", error.Message);
                Assert.Contains(dll, error.Message);
            }
        }

        [Fact]
        public void Build_Timeout_IsReportedAsADesignerError()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string project = temp.File("Mod.csproj", "<Project />");
                FakeProcessRunner runner = new FakeProcessRunner
                {
                    Handler = call => { throw new TimeoutException("too slow"); }
                };

                DesignerException error = Assert.Throws<DesignerException>(
                    () => Host(runner).Build(project, "Debug"));

                Assert.Contains("did not finish", error.Message);
                Assert.IsType<TimeoutException>(error.InnerException);
            }
        }

        [Fact]
        public void Build_UsesTheConfiguredDotnetExecutable()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string project = temp.File("Mod.csproj", "<Project />");
                string dll = temp.File(@"bin\Debug\Mod.dll", "placeholder");
                FakeProcessRunner runner = SuccessfulRunner(dll, "Mod");

                new ProjectHost(runner, @"C:\tools\dotnet.exe").Build(project, "Debug");

                Assert.Equal(@"C:\tools\dotnet.exe", runner.BuildCall.FileName);
            }
        }

        [Fact]
        public void Build_RealProject_WhenConfigured()
        {
            // Machine-specific check (the repo has no plugin project to build): set
            // GTABRIDGE_DESIGNER_PROJECT to a real *.csproj to run it, for example MiUI.
            string project = Environment.GetEnvironmentVariable("GTABRIDGE_DESIGNER_PROJECT");
            if (string.IsNullOrWhiteSpace(project))
                return;

            ProjectOutput output = new ProjectHost().Build(project, "Debug");

            Assert.True(File.Exists(output.TargetPath), "Missing " + output.TargetPath);
            Assert.True(Directory.Exists(output.OutputDirectory));
        }

        private static ProjectHost Host(FakeProcessRunner runner)
        {
            return new ProjectHost(runner);
        }

        private static FakeProcessRunner SuccessfulRunner(string targetPath, string assemblyName)
        {
            return new FakeProcessRunner
            {
                Handler = call => call.Arguments.StartsWith("build ", StringComparison.Ordinal)
                    ? new ProcessResult(0, "Build succeeded.", string.Empty)
                    : new ProcessResult(0, Json(targetPath, assemblyName), string.Empty)
            };
        }

        private static string Json(string targetPath, string assemblyName)
        {
            return "{ \"Properties\": { \"TargetPath\": \"" + targetPath.Replace("\\", "\\\\") +
                   "\", \"AssemblyName\": \"" + assemblyName + "\" } }";
        }
    }
}
