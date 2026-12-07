using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTABridge.Studio.Core;
using Xunit;

namespace GTABridge.Studio.Tests
{
    public sealed class LocalizationTests
    {
        [Fact]
        public void EveryKeyHasSpanishAndEnglish()
        {
            int count = 0;
            foreach (string key in Localization.Keys)
            {
                string es = Localization.T(key, StudioLanguage.Spanish);
                string en = Localization.T(key, StudioLanguage.English);

                Assert.False(string.IsNullOrWhiteSpace(es), "falta el castellano de " + key);
                Assert.False(string.IsNullOrWhiteSpace(en), "falta el ingles de " + key);
                count++;
            }

            Assert.True(count > 100, "se esperaban mas de 100 textos y hay " + count);
        }

        [Fact]
        public void CurrentLanguageSwitchesTheText()
        {
            StudioLanguage original = Localization.Current;
            try
            {
                Localization.Current = StudioLanguage.Spanish;
                string es = Localization.T("New");

                Localization.Current = StudioLanguage.English;
                string en = Localization.T("New");

                Assert.Equal("Nuevo", es);
                Assert.Equal("New", en);
            }
            finally
            {
                Localization.Current = original;
            }
        }

        [Fact]
        public void UnknownKeyReturnsTheKey()
        {
            Assert.Equal("NoExiste", Localization.T("NoExiste"));
        }

        [Fact]
        public void FormatKeepsPlaceholders()
        {
            string text = Localization.Format("BuildOk", "1,5");
            Assert.Contains("1,5", text);
        }
    }

    public sealed class P2SettingsTests
    {
        [Fact]
        public void ThemeAndLanguageSurviveARoundTrip()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.Combine("projects.json");
                var store = new ProjectStore(path);
                var state = new StudioState();
                state.Settings.Theme = StudioTheme.Dark;
                state.Settings.Language = StudioLanguage.English;
                store.Save(state);

                StudioState loaded = store.Load();
                Assert.Equal(StudioTheme.Dark, loaded.Settings.Theme);
                Assert.Equal(StudioLanguage.English, loaded.Settings.Language);
            }
        }

        [Fact]
        public void OldJsonWithoutThemeOrLanguageUsesDefaults()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("projects.json",
                    "{\"Settings\":{\"DefaultGameFolder\":\"C:\\\\Juego\"},\"Projects\":[]}");
                var store = new ProjectStore(path);

                StudioState state = store.Load();
                Assert.Equal(StudioTheme.Light, state.Settings.Theme);
                Assert.Equal(StudioLanguage.Spanish, state.Settings.Language);
                Assert.Equal("C:\\Juego", state.Settings.DefaultGameFolder);
            }
        }

        [Fact]
        public void InvalidValuesFallBackToDefaults()
        {
            using (var temp = new TempDirectory())
            {
                string path = temp.WriteFile("projects.json",
                    "{\"Settings\":{\"Theme\":99,\"Language\":-5},\"Projects\":[]}");
                StudioState state = new ProjectStore(path).Load();

                Assert.Equal(StudioTheme.Light, state.Settings.Theme);
                Assert.Equal(StudioLanguage.Spanish, state.Settings.Language);
            }
        }
    }

    public sealed class SamplesTests
    {
        [Theory]
        [InlineData(Samples.Empty)]
        [InlineData(Samples.Mission)]
        [InlineData(Samples.Vehicle)]
        [InlineData(Samples.Hud)]
        public void EverySampleReplacesThePlaceholders(string id)
        {
            string source = Samples.Source(id, "MiMod", "Autor X");

            Assert.NotNull(source);
            Assert.DoesNotContain("__NAMESPACE__", source);
            Assert.DoesNotContain("__ID__", source);
            Assert.DoesNotContain("__AUTHOR__", source);
            Assert.Contains("namespace MiMod", source);
            Assert.Contains("Id = \"MiMod\"", source);
            Assert.Contains("Autor X", source);
        }

        [Theory]
        [InlineData(Samples.Mission)]
        [InlineData(Samples.Vehicle)]
        [InlineData(Samples.Hud)]
        public void EverySampleUsesTheScriptSkeleton(string id)
        {
            string source = Samples.Source(id, "MiMod", "Autor X");

            Assert.Contains("protected override IEnumerator Main()", source);
            Assert.Contains("Wait.", source);
            Assert.DoesNotContain("IEnumerator Run()", source);
        }

        [Fact]
        public void EmptySampleIsAMinimalPlugin()
        {
            string source = Samples.Source(Samples.Empty, "MiMod", "Autor X");

            Assert.Contains("class Plugin : VCPlugin, IPlugin", source);
            Assert.Contains("OnTick", source);
            Assert.DoesNotContain("Keys.", source);
            Assert.DoesNotContain("Settings.", source);
            Assert.DoesNotContain("SpawnVehicle", source);
            Assert.DoesNotContain("Hotkeys", source);
        }

        [Fact]
        public void EmptySampleCanBeAScriptCoroutine()
        {
            string source = Samples.Source(Samples.Empty, "MiMod", "Autor X", PluginBaseKind.Script);

            Assert.Contains("class Plugin : Script", source);
            Assert.Contains("protected override IEnumerator Main()", source);
            Assert.Contains("Wait.Frames(1)", source);
            Assert.DoesNotContain("IPlugin", source);
            Assert.DoesNotContain("OnTick", source);
        }

        [Fact]
        public void EmptyWriteUsesTheChosenBase()
        {
            using (var temp = new TempDirectory())
            {
                string path = Samples.Write(temp.Path, Samples.Empty, "MiMod", "Autor", PluginBaseKind.Script);

                Assert.Equal(Path.Combine(temp.Path, Samples.FileName), path);
                string source = File.ReadAllText(path);
                Assert.Contains("class Plugin : Script", source);
                Assert.Contains("IEnumerator Main()", source);
            }
        }

        [Fact]
        public void RequestDefaultsToThePluginBaseAndRejectsAnUnknownOne()
        {
            var request = new CreatePluginRequest
            {
                Name = "MiMod",
                ParentDirectory = Path.GetTempPath(),
                GameFolder = Path.GetTempPath()
            };

            Assert.Equal(PluginBaseKind.Plugin, request.BaseKind);
            request.Validate();

            request.BaseKind = (PluginBaseKind)99;
            StudioException error = Assert.Throws<StudioException>(() => request.Validate());
            Assert.Contains("base", error.Message);
        }

        [Fact]
        public void MissionSampleDoesNotCreateAScene()
        {
            string source = Samples.Source(Samples.Mission, "MiMod", "Autor X");

            Assert.DoesNotContain("Ped.Create", source);
            Assert.DoesNotContain("GiveWeapon", source);
            Assert.DoesNotContain("Blip", source);
            Assert.DoesNotContain("SetMoney", source);
        }

        [Fact]
        public void WriteCreatesPluginCsForASample()
        {
            using (var temp = new TempDirectory())
            {
                string path = Samples.Write(temp.Path, Samples.Mission, "MiMod", "Autor");

                Assert.Equal(Path.Combine(temp.Path, Samples.FileName), path);
                Assert.True(File.Exists(path));
                Assert.Contains("Mision", File.ReadAllText(path));
            }
        }

        [Fact]
        public void EverySampleWritesOnlyPluginCs()
        {
            using (var temp = new TempDirectory())
            {
                foreach (SampleInfo sample in Samples.All)
                {
                    string path = Samples.Write(temp.Path, sample.Id, "MiMod", "Autor");

                    Assert.Equal(Path.Combine(temp.Path, Samples.FileName), path);
                    Assert.Single(Directory.GetFiles(temp.Path));
                }
            }
        }

        [Fact]
        public void EmptySampleAlsoRewritesTheTemplate()
        {
            using (var temp = new TempDirectory())
            {
                File.WriteAllText(Path.Combine(temp.Path, Samples.FileName),
                    "[PluginInfo(Hotkeys = \"G\")] public class Plugin { }");

                string path = Samples.Write(temp.Path, Samples.Empty, "MiMod", "Autor");

                Assert.Equal(Path.Combine(temp.Path, Samples.FileName), path);
                string source = File.ReadAllText(path);
                Assert.Contains("class Plugin : VCPlugin, IPlugin", source);
                Assert.DoesNotContain("\"G\"", source);
            }
        }

        [Fact]
        public void UnknownSampleIsRejectedByTheRequest()
        {
            var request = new CreatePluginRequest
            {
                Name = "MiMod",
                ParentDirectory = Path.GetTempPath(),
                GameFolder = Path.GetTempPath(),
                SampleId = "no-existe"
            };

            StudioException error = Assert.Throws<StudioException>(() => request.Validate());
            Assert.Contains("galeria", error.Message);
        }

        [Fact]
        public void EmptyIsAKnownSample()
        {
            Assert.True(Samples.IsKnown(Samples.Empty));
            Assert.False(Samples.IsKnown(null));
            Assert.False(Samples.IsKnown(""));
        }
    }

    public sealed class UpdateCheckTests
    {
        [Fact]
        public void IsNewerComparesVersions()
        {
            Assert.True(PackageVersions.IsNewer("1.0.2", "1.0.1"));
            Assert.True(PackageVersions.IsNewer("1.1.0", "1.0.9"));
            Assert.False(PackageVersions.IsNewer("1.0.1", "1.0.1"));
            Assert.False(PackageVersions.IsNewer("1.0.0", "1.0.1"));
            Assert.True(PackageVersions.IsNewer("1.0.1", null));
            Assert.False(PackageVersions.IsNewer(null, "1.0.1"));
        }

        [Fact]
        public void LatestOneXSkipsPrereleases()
        {
            var versions = new List<string> { "1.0.0", "1.0.1", "1.1.0-beta", "0.9.0" };
            Assert.Equal("1.0.1", PackageVersions.LatestOneX(versions));
        }
    }
}
