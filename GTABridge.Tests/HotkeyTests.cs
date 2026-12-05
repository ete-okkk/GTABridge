using System;
using System.Linq;
using GTABridge;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Declared hotkeys: the SDK does not register them, but it must make a conflict
    /// visible at startup instead of letting two mods fight over the same key in silence.
    /// </summary>
    public class HotkeyTests
    {
        [PluginInfo(Id = "HotkeyOne", Version = "1.0", Hotkeys = "F5, F7;F5")]
        private class First { }

        [PluginInfo(Id = "HotkeyTwo", Version = "1.0", Hotkeys = "F5,F8")]
        private class Second { }

        [PluginInfo(Id = "HotkeyThree", Hotkeys = "F9")]
        private class Third { }

        [Fact]
        public void ParseHotkeysSplitsAndTrimsSeparators()
        {
            Assert.Equal(new[] { "F5", "F7", "F9" },
                PluginsLoader.ParseHotkeys("F5, F7;F9").ToArray());
            Assert.Empty(PluginsLoader.ParseHotkeys(null));
            Assert.Empty(PluginsLoader.ParseHotkeys(" , ; "));
        }

        [Fact]
        public void ReportHotkeysWarnsExactlyOncePerConflict()
        {
            string dir = TestSupport.NewTempDirectory("hotkeys");
            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    PluginsLoader.ReportHotkeys(new[]
                    {
                        typeof(First), typeof(Second), typeof(Third)
                    });

                    Diagnostics.Flush();
                    string text = TestSupport.ReadShared(Diagnostics.LogFile);

                    // F5 is declared by two plugins; the duplicate inside First is ignored.
                    Assert.Equal(1, TestSupport.CountOccurrences(text, "hotkey F5 declared by"));
                    Assert.Contains("HotkeyOne", text);
                    Assert.Contains("HotkeyTwo", text);

                    // F7, F8 and F9 are exclusive: no warning for them.
                    Assert.DoesNotContain("hotkey F7 declared by", text);
                    Assert.DoesNotContain("hotkey F8 declared by", text);
                    Assert.DoesNotContain("hotkey F9 declared by", text);
                }
            }
            finally
            {
                TestSupport.ResetDiagnostics();
            }
        }
    }
}
