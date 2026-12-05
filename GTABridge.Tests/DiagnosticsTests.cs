using System;
using System.IO;
using System.Reflection;
using GTABridge;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// File logging, levels, retention, breadcrumbs, the GTABRIDGE_* switches and the
    /// duplicate-message cache. Diagnostics.Init is once-per-process; TestSupport
    /// .ResetDiagnostics puts it back so each test reproduces a real startup.
    /// </summary>
    public class DiagnosticsTests
    {
        private static string NewLogDirectory()
        {
            return TestSupport.NewTempDirectory("logs");
        }

        [Fact]
        public void WritesLevelsAndBreadcrumbs()
        {
            string dir = NewLogDirectory();

            // 15 stale logs must be pruned down to the retention limit.
            for (int i = 0; i < 15; i++)
                File.WriteAllText(Path.Combine(dir, "gtabridge-2000-01-01_0000" + i.ToString("00") + ".log"), "stale");

            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    Assert.NotNull(Diagnostics.LogFile);
                    Assert.True(File.Exists(Diagnostics.LogFile));
                    Assert.EndsWith(".log", Diagnostics.LogFile);

                    Diagnostics.Info("info-line");
                    Diagnostics.Warn("warn-line");
                    Diagnostics.Breadcrumb("crumb-one");
                    Diagnostics.Breadcrumb("crumb-two");
                    Diagnostics.Error("boom");
                    Diagnostics.Flush();

                    string text = TestSupport.ReadShared(Diagnostics.LogFile);

                    Assert.Contains("INFO  info-line", text);
                    Assert.Contains("WARN  warn-line", text);
                    Assert.Contains("ERROR boom", text);
                    Assert.Contains("--- breadcrumbs (oldest first) ---", text);
                    Assert.Contains("crumb-one", text);
                    Assert.Contains("crumb-two", text);
                    Assert.True(text.IndexOf("crumb-one", StringComparison.Ordinal) <
                                text.IndexOf("crumb-two", StringComparison.Ordinal),
                        "breadcrumbs are dumped oldest first");

                    Assert.False(Diagnostics.SafeMode);
                    Assert.True(Diagnostics.CrashDumpsEnabled);
                    Assert.True(Diagnostics.ConsoleEnabled);

                    Assert.True(Directory.GetFiles(dir, "gtabridge-*.log").Length <= 10,
                        "retention keeps at most 10 logs");
                }
            }
            finally
            {
                TestSupport.ResetDiagnostics();
            }
        }

        [Fact]
        public void VersionMatchesTheAssembly()
        {
            Assembly sdk = typeof(Diagnostics).Assembly;
            string informational = sdk.GetCustomAttribute<AssemblyInformationalVersionAttribute>() != null
                ? sdk.GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion
                : sdk.GetName().Version.ToString();

            Assert.Equal(informational, Diagnostics.Version);
            Assert.False(string.IsNullOrEmpty(Diagnostics.Version));
        }

        [Fact]
        public void LogLevelSwitchDropsLowerLevels()
        {
            string dir = NewLogDirectory();
            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir, "GTABRIDGE_LOGLEVEL", "Warn"))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    Assert.Equal(LogLevel.Warn, Diagnostics.Level);

                    Diagnostics.Info("dropped-info");
                    Diagnostics.Warn("kept-warn");
                    Diagnostics.Flush();

                    string text = TestSupport.ReadShared(Diagnostics.LogFile);
                    Assert.DoesNotContain("dropped-info", text);
                    Assert.Contains("kept-warn", text);
                }
            }
            finally
            {
                TestSupport.ResetDiagnostics();
            }
        }

        [Fact]
        public void LogSwitchDisablesTheFile()
        {
            string dir = NewLogDirectory();
            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir, "GTABRIDGE_LOG", "0"))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();
                    Diagnostics.Info("goes-nowhere");

                    Assert.Null(Diagnostics.LogFile);
                    Assert.Empty(Directory.GetFiles(dir, "gtabridge-*.log"));
                }
            }
            finally
            {
                TestSupport.ResetDiagnostics();
            }
        }

        [Fact]
        public void DisableListIsParsedCaseInsensitively()
        {
            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_DISABLE", "VCTerritory, VCTrainer"))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    Assert.Equal(2, Diagnostics.DisabledPlugins.Length);
                    Assert.True(Diagnostics.AnyPluginDisabled);
                    Assert.True(Diagnostics.IsPluginDisabled("VCTerritory"));
                    Assert.True(Diagnostics.IsPluginDisabled("vcterritory"));
                    Assert.True(Diagnostics.IsPluginDisabled(" VCTrainer "));
                    Assert.False(Diagnostics.IsPluginDisabled("VCTest"));
                }
            }
            finally
            {
                TestSupport.ResetDiagnostics();
            }
        }

        [Fact]
        public void DuplicateCacheEvictsTheOldestEntry()
        {
            string dir = NewLogDirectory();
            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    for (int i = 0; i < 51; i++)
                        PluginEventsManager.Report("t", "msg" + i.ToString("00"));

                    // msg00 was the oldest and must have been evicted (re-reportable).
                    PluginEventsManager.Report("t", "msg00");
                    // An immediate duplicate must still be suppressed.
                    PluginEventsManager.Report("t", "msg50");
                    Diagnostics.Flush();

                    string text = TestSupport.ReadShared(Diagnostics.LogFile);

                    Assert.Equal(2, TestSupport.CountOccurrences(text, "t: msg00"));
                    Assert.Equal(1, TestSupport.CountOccurrences(text, "t: msg50"));
                    Assert.Equal(1, TestSupport.CountOccurrences(text, "t: msg01"));
                }
            }
            finally
            {
                TestSupport.ResetDiagnostics();
            }
        }

        [Fact]
        public void OnceWritesTheFirstLineAndCountsTheRest()
        {
            string dir = NewLogDirectory();
            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    Assert.True(Diagnostics.Once("frame-warn", LogLevel.Warn, "once-line"));
                    Assert.False(Diagnostics.Once("frame-warn", LogLevel.Warn, "once-line"));
                    Assert.False(Diagnostics.Once("frame-warn", LogLevel.Warn, "once-line"));
                    Assert.Equal(3, Diagnostics.OnceCount("frame-warn"));

                    Assert.True(Diagnostics.Once("another", "unique-line"));
                    Assert.Equal(1, Diagnostics.OnceCount("another"));
                    Assert.Equal(0, Diagnostics.OnceCount("never-used"));

                    Diagnostics.Flush();
                    string text = TestSupport.ReadShared(Diagnostics.LogFile);
                    Assert.Equal(1, TestSupport.CountOccurrences(text, "once-line"));
                    Assert.Equal(1, TestSupport.CountOccurrences(text, "unique-line"));

                    // Resetting one key lets it be written again; null resets all of them.
                    Diagnostics.ResetOnce("frame-warn");
                    Assert.Equal(0, Diagnostics.OnceCount("frame-warn"));
                    Assert.True(Diagnostics.Once("frame-warn", LogLevel.Warn, "once-line"));

                    Diagnostics.ResetOnce(null);
                    Assert.Equal(0, Diagnostics.OnceCount("frame-warn"));
                    Assert.Equal(0, Diagnostics.OnceCount("another"));
                }
            }
            finally
            {
                TestSupport.ResetDiagnostics();
            }
        }

        [Fact]
        public void RecentLinesKeepsTheLastFormattedLinesInOrder()
        {
            string dir = NewLogDirectory();
            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    Diagnostics.Info("first-line");
                    Diagnostics.Warn("second-line");
                    Diagnostics.Info("third-line");

                    string[] all = Diagnostics.RecentLines(10);
                    Assert.Equal(3, all.Length);
                    Assert.Contains("first-line", all[0]);
                    Assert.Contains("WARN ", all[1]);
                    Assert.Contains("third-line", all[2]);

                    // Asking for fewer lines returns the newest ones, still oldest first.
                    string[] last = Diagnostics.RecentLines(2);
                    Assert.Equal(2, last.Length);
                    Assert.Contains("second-line", last[0]);
                    Assert.Contains("third-line", last[1]);

                    Assert.Empty(Diagnostics.RecentLines(0));
                    Assert.Empty(Diagnostics.RecentLines(-1));
                }
            }
            finally
            {
                TestSupport.ResetDiagnostics();
            }
        }

        [Fact]
        public void RecentLinesSurviveWithoutTheLogFile()
        {
            string dir = NewLogDirectory();
            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir, "GTABRIDGE_LOG", "0"))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    Diagnostics.Info("memory-only");

                    Assert.Null(Diagnostics.LogFile);
                    string[] lines = Diagnostics.RecentLines(1);
                    Assert.Single(lines);
                    Assert.Contains("memory-only", lines[0]);
                }
            }
            finally
            {
                TestSupport.ResetDiagnostics();
            }
        }

        [Fact]
        public void PluginContextPrefixesLinesAndBreadcrumbs()
        {
            string dir = NewLogDirectory();
            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    string previous = Diagnostics.EnterPlugin("VCTest");
                    try
                    {
                        Assert.Equal("VCTest", Diagnostics.PluginContext);
                        Diagnostics.Info("inside-plugin");
                        Diagnostics.Breadcrumb("plugin-crumb");
                    }
                    finally
                    {
                        Diagnostics.ExitPlugin(previous);
                    }

                    Assert.Null(Diagnostics.PluginContext);
                    Diagnostics.Info("outside-plugin");
                    Diagnostics.Error("dump");
                    Diagnostics.Flush();

                    string text = TestSupport.ReadShared(Diagnostics.LogFile);
                    Assert.Contains("[VCTest] inside-plugin", text);
                    Assert.Contains("[VCTest] plugin-crumb", text);
                    Assert.Contains("outside-plugin", text);
                    Assert.DoesNotContain("[VCTest] outside-plugin", text);
                }
            }
            finally
            {
                TestSupport.ResetDiagnostics();
            }
        }
    }
}
