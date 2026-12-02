using System;
using System.IO;
using System.Reflection;
using GTASDK;
using Xunit;

namespace GTASDKNET.Tests
{
    /// <summary>
    /// File logging, levels, retention, breadcrumbs, the GTASDK_* switches and the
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
                File.WriteAllText(Path.Combine(dir, "gtasdk-2000-01-01_0000" + i.ToString("00") + ".log"), "stale");

            try
            {
                using (new TestSupport.EnvScope("GTASDK_LOGDIR", dir))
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

                    Assert.True(Directory.GetFiles(dir, "gtasdk-*.log").Length <= 10,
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
                using (new TestSupport.EnvScope("GTASDK_LOGDIR", dir, "GTASDK_LOGLEVEL", "Warn"))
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
                using (new TestSupport.EnvScope("GTASDK_LOGDIR", dir, "GTASDK_LOG", "0"))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();
                    Diagnostics.Info("goes-nowhere");

                    Assert.Null(Diagnostics.LogFile);
                    Assert.Empty(Directory.GetFiles(dir, "gtasdk-*.log"));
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
                using (new TestSupport.EnvScope("GTASDK_DISABLE", "VCTerritory, VCTrainer"))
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
                using (new TestSupport.EnvScope("GTASDK_LOGDIR", dir))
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
    }
}
