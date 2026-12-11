using System;
using System.IO;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    /// <summary>
    /// The designer's private-font folder: the profile path, the README, the file filter, the
    /// copy into the project output and the merge into <c>GTABRIDGE_FONTS</c>.
    /// </summary>
    public sealed class DesignerFontsTests
    {
        [Fact]
        public void DefaultFolder_UsesTheEnvironmentOverride()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string previous = Environment.GetEnvironmentVariable(DesignerFonts.FolderVariable);
                try
                {
                    Environment.SetEnvironmentVariable(DesignerFonts.FolderVariable, temp.Path);

                    Assert.Equal(Path.GetFullPath(temp.Path), DesignerFonts.DefaultFolder);
                }
                finally
                {
                    Environment.SetEnvironmentVariable(DesignerFonts.FolderVariable, previous);
                }
            }
        }

        [Fact]
        public void EnsureFolder_CreatesTheFolderAndItsReadme()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string folder = Path.Combine(temp.Path, "Fonts");

                WithFolder(folder, delegate
                {
                    string created = DesignerFonts.EnsureFolder();

                    Assert.Equal(Path.GetFullPath(folder), created);
                    Assert.True(Directory.Exists(created));
                    Assert.True(File.Exists(Path.Combine(created, DesignerFonts.ReadmeName)));
                    Assert.Contains("GTABRIDGE_FONTS", File.ReadAllText(
                        Path.Combine(created, DesignerFonts.ReadmeName)), StringComparison.OrdinalIgnoreCase);
                });
            }
        }

        [Fact]
        public void FontFiles_ReturnsOnlyTheFontExtensionsInNameOrder()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string folder = Path.Combine(temp.Path, "Fonts");
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "b.otf"), "x");
                File.WriteAllText(Path.Combine(folder, "a.ttf"), "x");
                File.WriteAllText(Path.Combine(folder, "c.TTC"), "x");
                File.WriteAllText(Path.Combine(folder, "notes.txt"), "x");

                WithFolder(folder, delegate
                {
                    var files = DesignerFonts.FontFiles();

                    Assert.Equal(3, files.Count);
                    Assert.Equal("a.ttf", Path.GetFileName(files[0]));
                    Assert.Equal("b.otf", Path.GetFileName(files[1]));
                    Assert.Equal("c.TTC", Path.GetFileName(files[2]));
                });
            }
        }

        [Fact]
        public void CopyTo_LeavesTheFontsInTheOutputFontsFolder()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string fonts = Path.Combine(temp.Path, "DesignerFonts");
                string output = Path.Combine(temp.Path, "bin");
                Directory.CreateDirectory(fonts);
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(fonts, "rage italic.ttf"), "x");
                File.WriteAllText(Path.Combine(fonts, "readme.md"), "x");

                WithFolder(fonts, delegate
                {
                    int copied = DesignerFonts.CopyTo(output);

                    Assert.Equal(1, copied);
                    Assert.True(File.Exists(Path.Combine(output, "Fonts", "rage italic.ttf")));
                });
            }
        }

        [Fact]
        public void CopyTo_AProjectThatHasNoDesignerFontsDoesNothing()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string fonts = Path.Combine(temp.Path, "DesignerFonts");
                string output = Path.Combine(temp.Path, "bin");
                Directory.CreateDirectory(fonts);
                Directory.CreateDirectory(output);

                WithFolder(fonts, delegate
                {
                    Assert.Equal(0, DesignerFonts.CopyTo(output));
                    Assert.False(Directory.Exists(Path.Combine(output, "Fonts")));
                });
            }
        }

        [Fact]
        public void MergeFolders_KeepsTheListAndDoesNotDuplicate()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string first = Path.Combine(temp.Path, "one");
                string second = Path.Combine(temp.Path, "two");

                Assert.Equal(Path.GetFullPath(first), DesignerFonts.MergeFolders(null, first));
                Assert.Equal(Path.GetFullPath(second) + ";" + first,
                    DesignerFonts.MergeFolders(first, second));

                string merged = DesignerFonts.MergeFolders(first, second);
                Assert.Equal(merged, DesignerFonts.MergeFolders(merged, second));
            }
        }

        [Fact]
        public void Register_AddsTheDesignerFolderToGtabridgeFonts()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string folder = Path.Combine(temp.Path, "Fonts");
                string previousFolder = Environment.GetEnvironmentVariable(DesignerFonts.FolderVariable);
                string previousList = Environment.GetEnvironmentVariable(DesignerFonts.UiKitVariable);

                try
                {
                    Environment.SetEnvironmentVariable(DesignerFonts.FolderVariable, folder);
                    Environment.SetEnvironmentVariable(DesignerFonts.UiKitVariable, null);

                    DesignerFonts.Register();

                    string configured = Environment.GetEnvironmentVariable(DesignerFonts.UiKitVariable);
                    Assert.NotNull(configured);
                    Assert.Contains(Path.GetFullPath(folder), configured, StringComparison.OrdinalIgnoreCase);
                }
                finally
                {
                    Environment.SetEnvironmentVariable(DesignerFonts.FolderVariable, previousFolder);
                    Environment.SetEnvironmentVariable(DesignerFonts.UiKitVariable, previousList);
                }
            }
        }

        private static void WithFolder(string folder, Action action)
        {
            string previous = Environment.GetEnvironmentVariable(DesignerFonts.FolderVariable);
            try
            {
                Environment.SetEnvironmentVariable(DesignerFonts.FolderVariable, folder);
                action();
            }
            finally
            {
                Environment.SetEnvironmentVariable(DesignerFonts.FolderVariable, previous);
            }
        }
    }
}
