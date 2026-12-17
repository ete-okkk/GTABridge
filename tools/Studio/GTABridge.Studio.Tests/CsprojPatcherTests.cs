using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using GTABridge.Studio.Core;
using Xunit;

namespace GTABridge.Studio.Tests
{
    public sealed class CsprojPatcherTests
    {
        [Fact]
        public void Patch_preserves_bom_and_crlf()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("MiPlugin.csproj",
                    Fixtures.CsprojWithFloatingVersion, bom: true);

                string previous = CsprojPatcher.PatchPackageVersion(path, "1.0.1");

                Assert.Equal("1.*", previous);
                byte[] bytes = File.ReadAllBytes(path);
                Assert.True(bytes.Length > 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);

                string text = File.ReadAllText(path);
                Assert.Contains("Version=\"1.0.1\"", text);
                Assert.DoesNotContain("\n", text.Replace("\r\n", string.Empty));
                Assert.Equal(CountCrlf(Fixtures.CsprojWithFloatingVersion), CountCrlf(text));
            }
        }

        private static int CountCrlf(string value)
        {
            int count = 0;
            for (int i = 0; i < value.Length - 1; i++)
            {
                if (value[i] == '\r' && value[i + 1] == '\n')
                    count++;
            }
            return count;
        }

        [Fact]
        public void Patch_keeps_lf_files_without_bom()
        {
            using (var temp = new TempDirectory())
            {
                string content = Fixtures.CsprojWithFloatingVersion.Replace("\r\n", "\n");
                string path = temp.WriteFile("MiPlugin.csproj", content, bom: false);

                CsprojPatcher.PatchPackageVersion(path, "1.0.1");

                byte[] bytes = File.ReadAllBytes(path);
                Assert.False(bytes[0] == 0xEF && bytes[1] == 0xBB);
                Assert.DoesNotContain("\r\n", File.ReadAllText(path));
            }
        }

        [Fact]
        public void Patch_is_idempotent_when_already_pinned()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("MiPlugin.csproj",
                    Fixtures.CsprojWithFloatingVersion.Replace("1.*", "1.0.1"));

                string previous = CsprojPatcher.PatchPackageVersion(path, "1.0.1");

                Assert.Equal("1.0.1", previous);
                Assert.Contains("Version=\"1.0.1\"", File.ReadAllText(path));
            }
        }

        [Fact]
        public void Patch_without_package_reference_has_clear_error_and_does_not_modify()
        {
            using (var temp = new TempDirectory())
            {
                const string without = "<Project><PropertyGroup></PropertyGroup></Project>";
                string path = temp.WriteFile("MiPlugin.csproj", without);

                StudioException error = Assert.Throws<StudioException>(
                    () => CsprojPatcher.PatchPackageVersion(path, "1.0.1"));

                Assert.Contains("PackageReference", error.Message);
                Assert.Equal(without, File.ReadAllText(path));
            }
        }

        [Fact]
        public void Patch_rejects_invalid_version()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("MiPlugin.csproj", Fixtures.CsprojWithFloatingVersion);
                Assert.Throws<StudioException>(() => CsprojPatcher.PatchPackageVersion(path, "latest"));
            }
        }

        [Fact]
        public void Reads_pinned_version_and_assembly_name()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("MiPlugin.csproj",
                    Fixtures.CsprojWithFloatingVersion.Replace("1.*", "1.0.1"));

                Assert.Equal("1.0.1", CsprojPatcher.ReadPinnedVersion(path));
                Assert.Equal("MiPlugin.net", CsprojPatcher.ReadAssemblyName(path));
                Assert.Equal("MiPlugin", CsprojPatcher.ReadRootNamespace(path));
            }
        }

        [Fact]
        public void Ensure_project_reference_inserts_once_and_preserves_bom_and_crlf()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("MiPlugin.csproj",
                    Fixtures.CsprojWithFloatingVersion, bom: true);

                Assert.True(CsprojPatcher.EnsureProjectReference(path, @"..\UiKit\UiKit.csproj"));
                Assert.False(CsprojPatcher.EnsureProjectReference(path, @"..\UiKit\UiKit.csproj"));

                byte[] bytes = File.ReadAllBytes(path);
                Assert.True(bytes.Length > 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);
                string text = File.ReadAllText(path);
                Assert.Contains("<ProjectReference Include=\"..\\UiKit\\UiKit.csproj\" />", text);
                Assert.Equal(1, text.Split(new[] { "UiKit.csproj" }, System.StringSplitOptions.None).Length - 1);
                Assert.DoesNotContain("\n", text.Replace("\r\n", string.Empty));
                Assert.EndsWith("</Project>", text.TrimEnd());
            }
        }

        [Fact]
        public void Ensure_project_reference_rejects_a_file_without_closing_project()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("bad.csproj", "<Project>");
                Assert.Throws<StudioException>(
                    () => CsprojPatcher.EnsureProjectReference(path, @"..\UiKit\UiKit.csproj"));
            }
        }

        [Fact]
        public void Missing_file_returns_null_reads()
        {
            using (var temp = new TempDirectory())
            {
                Assert.Null(CsprojPatcher.ReadPinnedVersion(temp.Combine("nope.csproj")));
                Assert.Null(CsprojPatcher.ReadAssemblyName(temp.Combine("nope.csproj")));
            }
        }
    }

    public sealed class LocalPropsTests
    {
        [Fact]
        public void Writes_valid_xml_with_escaped_ampersand_and_utf8_without_bom()
        {
            using (var temp = new TempDirectory())
            {
                string project = temp.Combine("MiPlugin");
                string plugins = @"C:\Juegos & Mods\GTA Vice City\GTABridge";

                string path = LocalProps.Write(project, plugins);

                byte[] bytes = File.ReadAllBytes(path);
                Assert.False(bytes.Length > 3 && bytes[0] == 0xEF && bytes[1] == 0xBB);

                XDocument document = XDocument.Load(path);
                XElement node = document.Descendants()
                    .Single(e => e.Name.LocalName == "GTABRIDGE_GAME_FOLDER");
                Assert.Equal(plugins, node.Value);
                Assert.Contains("&amp;", File.ReadAllText(path));
            }
        }

        [Fact]
        public void Roundtrip_read_returns_written_folder()
        {
            using (var temp = new TempDirectory())
            {
                string project = temp.Combine("MiPlugin");
                string plugins = temp.Combine("juego con espacios", "GTABridge");

                LocalProps.Write(project, plugins);

                Assert.Equal(plugins, LocalProps.Read(project));
            }
        }

        [Fact]
        public void Missing_local_props_returns_null()
        {
            using (var temp = new TempDirectory())
                Assert.Null(LocalProps.Read(temp.Path));
        }

        [Fact]
        public void Invalid_xml_has_clear_error()
        {
            using (var temp = new TempDirectory())
            {
                temp.WriteFile("local.props", "<Project><oops>");
                Assert.Throws<StudioException>(() => LocalProps.Read(temp.Path));
            }
        }
    }
}
