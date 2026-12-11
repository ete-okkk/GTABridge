using System;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    public sealed class DesignerCommandLineTests
    {
        [Fact]
        public void NoArguments_OpensAnEmptyDesignSession()
        {
            DesignerOptions options = DesignerCommandLine.Parse(new string[0]);

            Assert.Equal(DesignerMode.Design, options.Mode);
            Assert.Null(options.ProjectPath);
            Assert.Null(options.FormPath);
            Assert.False(options.HasTarget);
            Assert.Equal("Debug", options.Configuration);
        }

        [Fact]
        public void ProjectAndForm_AreReadAsGiven()
        {
            DesignerOptions options = DesignerCommandLine.Parse(new[]
            {
                "--project", @"C:\mods\MiUI\MiUI.csproj",
                "--form", @"C:\mods\MiUI\MiForm.Designer.cs"
            });

            Assert.Equal(DesignerMode.Design, options.Mode);
            Assert.Equal(@"C:\mods\MiUI\MiUI.csproj", options.ProjectPath);
            Assert.Equal(@"C:\mods\MiUI\MiForm.Designer.cs", options.FormPath);
            Assert.True(options.HasTarget);
        }

        [Fact]
        public void Help_DoesNotNeedATarget()
        {
            DesignerOptions options = DesignerCommandLine.Parse(new[] { "--help" });

            Assert.Equal(DesignerMode.Help, options.Mode);
            Assert.False(options.HasTarget);
        }

        [Theory]
        [InlineData("-h")]
        [InlineData("/?")]
        public void HelpAliases_AreAccepted(string alias)
        {
            Assert.Equal(DesignerMode.Help, DesignerCommandLine.Parse(new[] { alias }).Mode);
        }

        [Fact]
        public void Version_IsItsOwnMode()
        {
            Assert.Equal(DesignerMode.Version, DesignerCommandLine.Parse(new[] { "--version" }).Mode);
        }

        [Fact]
        public void Configuration_DefaultsToDebug()
        {
            DesignerOptions options = DesignerCommandLine.Parse(new[] { "--project", "mod.csproj" });

            Assert.Equal("Debug", options.Configuration);
            Assert.False(options.ConfigurationSpecified);
        }

        [Fact]
        public void Configuration_IsExplicitOnlyWhenTheSwitchIsPassed()
        {
            DesignerOptions options = DesignerCommandLine.Parse(
                new[] { "--project", "mod.csproj", "--configuration", "Release" });

            Assert.Equal("Release", options.Configuration);
            Assert.True(options.ConfigurationSpecified);
        }

        [Theory]
        [InlineData("release", "Release")]
        [InlineData("DEBUG", "Debug")]
        public void Configuration_IsNormalized(string given, string expected)
        {
            DesignerOptions options = DesignerCommandLine.Parse(new[] { "--configuration", given });

            Assert.Equal(expected, options.Configuration);
        }

        [Fact]
        public void FormWithoutProject_IsRejected()
        {
            DesignerException error = Assert.Throws<DesignerException>(
                () => DesignerCommandLine.Parse(new[] { "--form", "MiForm.Designer.cs" }));

            Assert.Contains("--project", error.Message);
        }

        [Theory]
        [InlineData("--project")]
        [InlineData("--form")]
        [InlineData("--configuration")]
        public void MissingValue_IsRejected(string name)
        {
            Assert.Throws<DesignerException>(() => DesignerCommandLine.Parse(new[] { name }));
        }

        [Fact]
        public void UnknownArgument_IsRejected()
        {
            DesignerException error = Assert.Throws<DesignerException>(
                () => DesignerCommandLine.Parse(new[] { "--bin", "Debug" }));

            Assert.Contains("--bin", error.Message);
            Assert.Contains("--project", error.Message);
        }

        [Fact]
        public void HelpText_DocumentsEverySwitch()
        {
            Assert.Contains("--project", DesignerCommandLine.HelpText);
            Assert.Contains("--form", DesignerCommandLine.HelpText);
            Assert.Contains("--new-form", DesignerCommandLine.HelpText);
            Assert.Contains("--folder", DesignerCommandLine.HelpText);
            Assert.Contains("--configuration", DesignerCommandLine.HelpText);
            Assert.Contains("--help", DesignerCommandLine.HelpText);
            Assert.Contains("--version", DesignerCommandLine.HelpText);
        }

        [Fact]
        public void NewForm_ReadsTheNameAndTheFolder()
        {
            DesignerOptions options = DesignerCommandLine.Parse(new[]
            {
                "--project", @"C:\mods\mimenu\mimenu.csproj",
                "--new-form", "MenuForm",
                "--folder", @"C:\mods\mimenu\Menus"
            });

            Assert.Equal("MenuForm", options.NewFormName);
            Assert.Equal(@"C:\mods\mimenu\Menus", options.NewFormFolder);
            Assert.True(options.HasNewForm);
            Assert.False(options.HasTarget);
        }

        [Fact]
        public void NewForm_DefaultsTheFolderToTheProjectOne()
        {
            DesignerOptions options = DesignerCommandLine.Parse(
                new[] { "--project", "mimenu.csproj", "--new-form", "MenuForm" });

            Assert.Null(options.NewFormFolder);
            Assert.True(options.HasNewForm);
        }

        [Fact]
        public void NewFormWithoutProject_IsRejected()
        {
            DesignerException error = Assert.Throws<DesignerException>(
                () => DesignerCommandLine.Parse(new[] { "--new-form", "MenuForm" }));

            Assert.Contains("--project", error.Message);
        }

        [Fact]
        public void NewFormAndForm_AreExclusive()
        {
            Assert.Throws<DesignerException>(() => DesignerCommandLine.Parse(new[]
            {
                "--project", "mimenu.csproj",
                "--new-form", "MenuForm",
                "--form", "Main.Designer.cs"
            }));
        }

        [Fact]
        public void FolderWithoutNewForm_IsRejected()
        {
            DesignerException error = Assert.Throws<DesignerException>(
                () => DesignerCommandLine.Parse(new[] { "--project", "mimenu.csproj", "--folder", "Menus" }));

            Assert.Contains("--new-form", error.Message);
        }

        [Theory]
        [InlineData("1Form")]
        [InlineData("Menu Form")]
        [InlineData("class")]
        public void NewFormWithAnInvalidName_IsRejected(string name)
        {
            Assert.Throws<DesignerException>(() => DesignerCommandLine.Parse(
                new[] { "--project", "mimenu.csproj", "--new-form", name }));
        }
    }
}
