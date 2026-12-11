using System;
using System.IO;
using GTABridge.Designer.Core;
using Xunit;

namespace GTABridge.Designer.Tests
{
    public sealed class DesignerSettingsTests
    {
        [Fact]
        public void Defaults_MatchTheDocumentedBehaviour()
        {
            DesignerSettings settings = new DesignerSettings();

            Assert.Equal("Debug", settings.Configuration);
            Assert.Equal(DesignerPropertySort.Categorized, settings.PropertySort);
            Assert.True(settings.ConfirmSaveOnClose);
            Assert.True(settings.RunHandlersInPreview);
            Assert.True(settings.ShowGrid);
            Assert.True(settings.SnapToGrid);
            Assert.Equal(8, settings.GridSize);
            Assert.True(settings.SnapLines);
            Assert.False(settings.SmartTags);
            Assert.True(settings.RememberWindowLayout);
            Assert.False(settings.HasWindowLayout);
        }

        [Fact]
        public void SaveAndLoad_RoundTripsEveryValue()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string path = Path.Combine(temp.Path, "nested", "settings.ini");
                DesignerSettings saved = new DesignerSettings
                {
                    Configuration = "Release",
                    PropertySort = DesignerPropertySort.Alphabetical,
                    ConfirmSaveOnClose = false,
                    RunHandlersInPreview = false,
                    ShowGrid = false,
                    SnapToGrid = false,
                    GridSize = 16,
                    SnapLines = false,
                    SmartTags = true,
                    RememberWindowLayout = false,
                    WindowLeft = 120,
                    WindowTop = 80,
                    WindowWidth = 1400,
                    WindowHeight = 900,
                    WindowMaximized = true,
                    ToolboxWidth = 240,
                    PropertiesWidth = 380
                };

                saved.Save(path);
                DesignerSettings loaded = DesignerSettings.Load(path);

                Assert.True(File.Exists(path));
                Assert.Equal("Release", loaded.Configuration);
                Assert.Equal(DesignerPropertySort.Alphabetical, loaded.PropertySort);
                Assert.False(loaded.ConfirmSaveOnClose);
                Assert.False(loaded.RunHandlersInPreview);
                Assert.False(loaded.ShowGrid);
                Assert.False(loaded.SnapToGrid);
                Assert.Equal(16, loaded.GridSize);
                Assert.False(loaded.SnapLines);
                Assert.True(loaded.SmartTags);
                Assert.False(loaded.RememberWindowLayout);
                Assert.Equal(120, loaded.WindowLeft);
                Assert.Equal(80, loaded.WindowTop);
                Assert.Equal(1400, loaded.WindowWidth);
                Assert.Equal(900, loaded.WindowHeight);
                Assert.True(loaded.WindowMaximized);
                Assert.Equal(240, loaded.ToolboxWidth);
                Assert.Equal(380, loaded.PropertiesWidth);
            }
        }

        [Fact]
        public void Load_MissingFile_ReturnsDefaults()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                DesignerSettings settings = DesignerSettings.Load(Path.Combine(temp.Path, "missing.ini"));

                Assert.Equal("Debug", settings.Configuration);
                Assert.Equal(8, settings.GridSize);
                Assert.True(settings.ShowGrid);
            }
        }

        [Fact]
        public void Load_BadValues_FallBackInsteadOfThrowing()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string path = temp.File("settings.ini",
                    "# comment\r\n" +
                    "; another comment\r\n" +
                    "Configuration=Banana\r\n" +
                    "PropertySort=Diagonal\r\n" +
                    "ConfirmSaveOnClose=maybe\r\n" +
                    "GridSize=not-a-number\r\n" +
                    "ShowGrid=off\r\n" +
                    "SnapToGrid=1\r\n" +
                    "WindowWidth=-20\r\n" +
                    "UnknownKey=whatever\r\n" +
                    "broken line without equals\r\n");

                DesignerSettings settings = DesignerSettings.Load(path);

                Assert.Equal("Debug", settings.Configuration);
                Assert.Equal(DesignerPropertySort.Categorized, settings.PropertySort);
                Assert.True(settings.ConfirmSaveOnClose);
                Assert.Equal(8, settings.GridSize);
                Assert.False(settings.ShowGrid);
                Assert.True(settings.SnapToGrid);
                Assert.False(settings.HasWindowLayout);
            }
        }

        [Fact]
        public void Load_ClampsOutOfRangeValues()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string path = temp.File("settings.ini",
                    "GridSize=1000\r\n" +
                    "WindowWidth=10\r\n" +
                    "WindowHeight=10\r\n" +
                    "ToolboxWidth=4\r\n" +
                    "PropertiesWidth=4\r\n");

                DesignerSettings settings = DesignerSettings.Load(path);

                Assert.Equal(64, settings.GridSize);
                Assert.False(settings.HasWindowLayout);
                Assert.Equal(0, settings.ToolboxWidth);
                Assert.Equal(0, settings.PropertiesWidth);
            }
        }

        [Fact]
        public void Save_NormalizesBeforeWriting()
        {
            using (TempDirectory temp = new TempDirectory())
            {
                string path = Path.Combine(temp.Path, "settings.ini");
                DesignerSettings settings = new DesignerSettings
                {
                    Configuration = "release",
                    GridSize = 1
                };

                settings.Save(path);

                Assert.Equal("Release", settings.Configuration);
                Assert.Equal(2, settings.GridSize);
                Assert.Contains("GridSize=2", File.ReadAllText(path));
            }
        }

        [Fact]
        public void Clone_IsIndependent()
        {
            DesignerSettings original = new DesignerSettings { GridSize = 12, ShowGrid = false };
            DesignerSettings copy = original.Clone();

            copy.GridSize = 32;
            copy.ShowGrid = true;

            Assert.Equal(12, original.GridSize);
            Assert.False(original.ShowGrid);
            Assert.Equal(32, copy.GridSize);
            Assert.True(copy.ShowGrid);
        }

        [Fact]
        public void ResetToDefaults_RestoresEverything()
        {
            DesignerSettings settings = new DesignerSettings
            {
                Configuration = "Release",
                PropertySort = DesignerPropertySort.Alphabetical,
                ConfirmSaveOnClose = false,
                RunHandlersInPreview = false,
                ShowGrid = false,
                SnapToGrid = false,
                GridSize = 40,
                SnapLines = false,
                SmartTags = true,
                RememberWindowLayout = false,
                WindowLeft = 10,
                WindowTop = 10,
                WindowWidth = 800,
                WindowHeight = 600,
                WindowMaximized = true,
                ToolboxWidth = 300,
                PropertiesWidth = 400
            };

            settings.ResetToDefaults();

            Assert.Equal("Debug", settings.Configuration);
            Assert.Equal(DesignerPropertySort.Categorized, settings.PropertySort);
            Assert.True(settings.ConfirmSaveOnClose);
            Assert.True(settings.RunHandlersInPreview);
            Assert.True(settings.ShowGrid);
            Assert.True(settings.SnapToGrid);
            Assert.Equal(8, settings.GridSize);
            Assert.True(settings.SnapLines);
            Assert.False(settings.SmartTags);
            Assert.True(settings.RememberWindowLayout);
            Assert.False(settings.HasWindowLayout);
            Assert.False(settings.WindowMaximized);
            Assert.Equal(0, settings.ToolboxWidth);
        }

        [Fact]
        public void GetDefaultPath_HonoursTheEnvironmentOverride()
        {
            string previous = Environment.GetEnvironmentVariable(DesignerSettings.PathVariable);
            try
            {
                string expected = Path.Combine(Path.GetTempPath(), "gtabridge-designer-settings-test.ini");
                Environment.SetEnvironmentVariable(DesignerSettings.PathVariable, expected);

                Assert.Equal(expected, DesignerSettings.GetDefaultPath());
            }
            finally
            {
                Environment.SetEnvironmentVariable(DesignerSettings.PathVariable, previous);
            }
        }
    }
}
