using System;
using System.IO;
using GTABridge;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Console presentation (11.1): the pure formatting keeps the log line exact, the ANSI
    /// codes wrap only the presentation parts, the colour switch honours the environment and
    /// the log file never receives escape sequences. The real window (title, banner, VT
    /// colours) is checked in game by <c>11.1-console</c>.
    /// </summary>
    public class ConsolePresentationTests
    {
        [Fact]
        public void PlainFormatKeepsTheLogShape()
        {
            string line = ConsolePresentation.FormatLine(LogLevel.Info, "12:00:00.000",
                "INFO ", "[mod] ", "hello", false);

            Assert.Equal("12:00:00.000 INFO  [mod] hello", line);
            Assert.DoesNotContain("\x1b", line);
        }

        [Fact]
        public void ColoredFormatStripsBackToThePlainLine()
        {
            LogLevel[] levels = { LogLevel.Trace, LogLevel.Debug, LogLevel.Info, LogLevel.Warn, LogLevel.Error };
            foreach (LogLevel level in levels)
            {
                string plain = ConsolePresentation.FormatLine(level, "12:00:00.000", "INFO ",
                    "[mod] ", "message", false);
                string colored = ConsolePresentation.FormatLine(level, "12:00:00.000", "INFO ",
                    "[mod] ", "message", true);

                Assert.Contains("\x1b[", colored);
                Assert.EndsWith("\x1b[0m", colored);
                Assert.Equal(plain, ConsolePresentation.StripAnsi(colored));
            }
        }

        [Fact]
        public void ColoredFormatHasNoContextCodeWithoutAPlugin()
        {
            string colored = ConsolePresentation.FormatLine(LogLevel.Info, "12:00:00.000",
                "INFO ", string.Empty, "sdk-line", true);

            // The same sequence still strips to the plain line; no context color is emitted.
            Assert.Equal("12:00:00.000 INFO  sdk-line", ConsolePresentation.StripAnsi(colored));
            Assert.DoesNotContain("\x1b[35m", colored);
        }

        [Fact]
        public void LevelsUseDifferentColors()
        {
            string info = ConsolePresentation.FormatLine(LogLevel.Info, "t", "INFO ", "", "m", true);
            string warn = ConsolePresentation.FormatLine(LogLevel.Warn, "t", "WARN ", "", "m", true);
            string error = ConsolePresentation.FormatLine(LogLevel.Error, "t", "ERROR", "", "m", true);
            string context = ConsolePresentation.FormatLine(LogLevel.Info, "t", "INFO ", "[p] ", "m", true);

            Assert.NotEqual(info, warn);
            Assert.NotEqual(info, error);
            Assert.Contains("\x1b[35m", context);
        }

        [Fact]
        public void ColorPolicyHonoursEnvironmentAndRedirection()
        {
            Assert.True(ConsolePresentation.ShouldUseColor(null, null, false));
            Assert.True(ConsolePresentation.ShouldUseColor("auto", "", false));
            Assert.True(ConsolePresentation.ShouldUseColor(" COLOR ", null, false));
            Assert.True(ConsolePresentation.ShouldUseColor("color", null, true));

            Assert.False(ConsolePresentation.ShouldUseColor(" plain ", null, false));
            Assert.False(ConsolePresentation.ShouldUseColor("plain", null, false));
            Assert.False(ConsolePresentation.ShouldUseColor("plain", null, true));
            Assert.False(ConsolePresentation.ShouldUseColor(null, "1", false));
            Assert.False(ConsolePresentation.ShouldUseColor("color", "1", false));
            Assert.False(ConsolePresentation.ShouldUseColor(null, null, true));
        }

        [Fact]
        public void StripAnsiIgnoresOtherText()
        {
            Assert.Equal("abc", ConsolePresentation.StripAnsi("abc"));
            Assert.Equal("a b", ConsolePresentation.StripAnsi("a \x1b[1;31mb\x1b[0m"));
            Assert.Equal("\x1b[xtail", ConsolePresentation.StripAnsi("\x1b[xtail"));
            Assert.Null(ConsolePresentation.StripAnsi(null));
        }

        [Fact]
        public void BannerIsPlainAsciiAndFitsTheConsole()
        {
            string banner = ConsolePresentation.Banner;
            string[] lines = banner.Split(new[] { Environment.NewLine }, StringSplitOptions.None);

            Assert.True(lines.Length >= 5, "the banner has the figurative lines");
            foreach (string line in lines)
            {
                Assert.True(line.Length <= 80, "banner line fits 80 columns: " + line);
                Assert.DoesNotContain("\t", line);
                Assert.DoesNotContain("\x1b", line);
            }
            Assert.Contains("____", banner);
            Assert.Contains("GTABridge", ConsolePresentation.Title);
            Assert.Contains("GTA Vice City", ConsolePresentation.Title);
            Assert.Contains(Diagnostics.Version, ConsolePresentation.Title);
        }

        [Fact]
        public void LogFileAndRecentLinesNeverContainAnsiCodes()
        {
            string dir = TestSupport.NewTempDirectory("console");
            try
            {
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();

                    string previous = Diagnostics.EnterPlugin("ConsoleTest");
                    try
                    {
                        Diagnostics.Info("plain-console-test-line");
                        Diagnostics.Warn("plain-console-warn-line");
                    }
                    finally
                    {
                        Diagnostics.ExitPlugin(previous);
                    }
                    Diagnostics.Flush();

                    string text = TestSupport.ReadShared(Diagnostics.LogFile);
                    Assert.DoesNotContain("\u001b", text);
                    Assert.Contains("[ConsoleTest] plain-console-test-line", text);

                    foreach (string recent in Diagnostics.RecentLines(2))
                        Assert.DoesNotContain("\u001b", recent);
                }
            }
            finally
            {
                TestSupport.ResetDiagnostics();
            }
        }
    }
}
