using System.Collections.Generic;
using System.IO;
using GTABridge;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// The settings file is read inside the game process, where a JSON library would be one
    /// more dependency that can fail to load: the SDK ships its own reader
    /// (<see cref="JsonValue"/>) and its own binder (<see cref="SettingsBinder"/>), so both are
    /// covered here.
    /// </summary>
    public class SettingsTests
    {
        private class Basic
        {
            public int SpawnDistance;
            public string Message;
            public bool DrawHud;
            public float Scale;

            public Basic()
            {
                SpawnDistance = 5;
                Message = "default";
                DrawHud = true;
                Scale = 1.0f;
            }
        }

        public enum Mode { Off, Fast, Slow }

        private class WithEnumAndNested
        {
            public Mode Mode = Mode.Off;
            public Basic Nested = new Basic();
            public string[] Names = new string[0];
        }

        private class WithProperties
        {
            public int Value { get; set; }
            public string Name { get; set; }

            public WithProperties()
            {
                Value = 42;
                Name = "prop-default";
            }
        }

        [Fact]
        public void ParsesObjectsArraysAndComments()
        {
            var root = JsonValue.Parse(@"{
                // a comment
                ""a"": 1,
                ""b"": [true, false, null, ""x""],
                /* block comment */
                ""c"": { ""d"": -2.5e2 }
            }");

            Assert.Equal(JsonKind.Object, root.Kind);
            Assert.Equal(1, root["a"].Number);
            Assert.Equal(4, root["b"].Items.Count);
            Assert.True(root["b"].Items[0].Bool);
            Assert.Equal(JsonKind.Null, root["b"].Items[2].Kind);
            Assert.Equal("x", root["b"].Items[3].Text);
            Assert.Equal(-250.0, root["c"]["d"].Number, 6);
        }

        [Fact]
        public void MalformedDocumentsAreRejectedWithAMessage()
        {
            JsonValue value;
            string error;

            Assert.False(JsonValue.TryParse("{\"a\": }", out value, out error));
            Assert.NotNull(error);

            Assert.False(JsonValue.TryParse("[1, 2", out value, out error));
            Assert.False(JsonValue.TryParse("", out value, out error));
            Assert.False(JsonValue.TryParse("{\"a\":1} basura", out value, out error));
        }

        [Fact]
        public void GetReadsTheFileNextToTheSettingsAssembly()
        {
            string directory = Path.GetDirectoryName(typeof(SettingsTests).Assembly.Location);
            string id = typeof(SettingsTests).Assembly.GetName().Name;
            string file = Path.Combine(directory, id + ".json");

            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", TestSupport.NewTempDirectory("settings-get")))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    File.WriteAllText(file, "{ \"spawnDistance\": 11, \"message\": \"from-file\" }");

                    var settings = Settings.Get<Basic>();
                    Assert.Equal(11, settings.SpawnDistance);
                    Assert.Equal("from-file", settings.Message);
                    Assert.True(settings.DrawHud);       // not in the file: default
                }
            }
            finally
            {
                try { File.Delete(file); } catch { }
                TestSupport.ResetDiagnostics();
            }
        }

        [Fact]
        public void ReloadAppliesOnlyTheKeysPresentInTheFile()
        {
            string directory = Path.GetDirectoryName(typeof(SettingsTests).Assembly.Location);
            string id = typeof(SettingsTests).Assembly.GetName().Name;
            string file = Path.Combine(directory, id + ".json");

            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", TestSupport.NewTempDirectory("settings-logs")))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    File.WriteAllText(file, "{ \"spawnDistance\": 42, \"drawHud\": false }");

                    var settings = new Basic();
                    Assert.True(Settings.Reload(settings));
                    Assert.Equal(42, settings.SpawnDistance);
                    Assert.False(settings.DrawHud);
                    Assert.Equal("default", settings.Message);   // not in the file
                    Assert.Equal(1.0f, settings.Scale);          // not in the file

                    // A key removed from the file keeps the last value, not the default.
                    settings.Message = "edited";
                    File.WriteAllText(file, "{ \"spawnDistance\": 7 }");
                    Assert.True(Settings.Reload(settings));
                    Assert.Equal(7, settings.SpawnDistance);
                    Assert.Equal("edited", settings.Message);
                }
            }
            finally
            {
                try { File.Delete(file); } catch { }
                TestSupport.ResetDiagnostics();
            }
        }

        [Fact]
        public void ReloadWithoutAValidFileLeavesTheTargetUntouched()
        {
            string directory = Path.GetDirectoryName(typeof(SettingsTests).Assembly.Location);
            string brokenId = "BrokenFormat-" + System.Guid.NewGuid().ToString("N");
            string brokenFile = Path.Combine(directory, brokenId + ".json");

            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", TestSupport.NewTempDirectory("settings-empty")))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    var settings = new Basic();
                    settings.SpawnDistance = 9;
                    settings.Message = "keep";

                    Assert.False(Settings.Reload(settings));     // no file for this assembly
                    Assert.Equal(9, settings.SpawnDistance);
                    Assert.Equal("keep", settings.Message);

                    File.WriteAllText(brokenFile, "{ nope");
                    var broken = new Basic();
                    Assert.False(Settings.Reload(broken, brokenId));
                    Assert.Equal(5, broken.SpawnDistance);
                    Assert.Equal("default", broken.Message);
                }
            }
            finally
            {
                try { File.Delete(brokenFile); } catch { }
                TestSupport.ResetDiagnostics();
            }
        }

        [Fact]
        public void BinderKeepsDefaultsForMissingKeys()
        {
            var settings = new Basic();
            var problems = new List<string>();

            int applied = SettingsBinder.Fill(settings, JsonValue.Parse("{\"spawnDistance\": 12}"),
                string.Empty, problems);

            Assert.Equal(1, applied);
            Assert.Empty(problems);
            Assert.Equal(12, settings.SpawnDistance);
            Assert.Equal("default", settings.Message);
            Assert.True(settings.DrawHud);
        }

        [Fact]
        public void BinderAcceptsCamelCaseAndReportsUnknownKeys()
        {
            var settings = new Basic();
            var problems = new List<string>();

            SettingsBinder.Fill(settings,
                JsonValue.Parse("{\"message\": \"hola\", \"drawHud\": false, \"spawnDistnace\": 3}"),
                string.Empty, problems);

            Assert.Equal("hola", settings.Message);
            Assert.False(settings.DrawHud);
            Assert.Equal(5, settings.SpawnDistance);          // typo: default kept
            Assert.Single(problems);
            Assert.Contains("spawnDistnace", problems[0]);
        }

        [Fact]
        public void BinderReportsBadValuesAndLeavesTheDefault()
        {
            var settings = new Basic();
            var problems = new List<string>();

            SettingsBinder.Fill(settings,
                JsonValue.Parse("{\"spawnDistance\": \"far\", \"scale\": 2}"),
                string.Empty, problems);

            Assert.Equal(5, settings.SpawnDistance);          // a string is not a number
            Assert.Equal(2.0f, settings.Scale);               // an integer is a valid float
            Assert.Single(problems);
            Assert.Contains("SpawnDistance", problems[0]);
        }

        [Fact]
        public void BinderMapsEnumsNestedObjectsAndArrays()
        {
            var settings = new WithEnumAndNested();
            var problems = new List<string>();

            SettingsBinder.Fill(settings, JsonValue.Parse(@"{
                ""mode"": ""Slow"",
                ""nested"": { ""message"": ""nested"", ""spawnDistance"": 9 },
                ""names"": [""a"", ""b""]
            }"), string.Empty, problems);

            Assert.Empty(problems);
            Assert.Equal(Mode.Slow, settings.Mode);
            Assert.Equal("nested", settings.Nested.Message);
            Assert.Equal(9, settings.Nested.SpawnDistance);
            Assert.True(settings.Nested.DrawHud);             // untouched nested default
            Assert.Equal(new[] { "a", "b" }, settings.Names);
        }

        [Fact]
        public void BinderAcceptsNumericEnums()
        {
            var settings = new WithEnumAndNested();
            SettingsBinder.Fill(settings, JsonValue.Parse("{\"mode\": 1}"), string.Empty, new List<string>());
            Assert.Equal(Mode.Fast, settings.Mode);
        }

        [Fact]
        public void BinderFillsPropertiesToo()
        {
            var settings = new WithProperties();
            var problems = new List<string>();

            SettingsBinder.Fill(settings, JsonValue.Parse("{\"value\": 7}"), string.Empty, problems);

            Assert.Empty(problems);
            Assert.Equal(7, settings.Value);
            Assert.Equal("prop-default", settings.Name);
        }

        [Fact]
        public void BinderRejectsANonObjectDocument()
        {
            var settings = new Basic();
            Assert.Equal(0, SettingsBinder.Fill(settings, JsonValue.Parse("[1,2]"), string.Empty, new List<string>()));
            Assert.Equal(5, settings.SpawnDistance);
        }
    }
}
