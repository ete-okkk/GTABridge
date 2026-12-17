using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GTABridge.DevConsole.Core.Client;
using GTABridge.DevConsole.Core.Commands;
using GTABridge.DevConsole.Core.Formatting;
using GTABridge.DevConsole.Core.Protocol;
using GTABridge.DevConsole.Core.Session;
using Spectre.Console;
using Xunit;

namespace GTABridge.DevConsole.Tests
{
    public class ProtocolTests
    {
        [Fact]
        public void ParsesGoldenHelloAndLogFromSdkContract()
        {
            string helloLine = "{\"type\":\"hello\",\"protocol\":1,\"sessionId\":\"a4e15a6\",\"pid\":1234," +
                "\"sdkVersion\":\"1.6.0\",\"gameVersion\":\"VC 1.0 EN\"," +
                "\"startedUtc\":\"2026-12-16T10:00:00.000Z\"," +
                "\"capabilities\":[\"log\",\"state\",\"event\",\"metric\",\"command\"]," +
                "\"stateHz\":4,\"ringCapacity\":512}";
            ProtocolMessage message;
            string error;
            Assert.True(DevConsoleParser.TryParse(helloLine, out message, out error));
            var hello = Assert.IsType<HelloMessage>(message);
            Assert.Equal(1, hello.Protocol);
            Assert.Equal("a4e15a6", hello.SessionId);
            Assert.Equal(1234, hello.Pid);
            Assert.Equal("1.6.0", hello.SdkVersion);
            Assert.Equal("VC 1.0 EN", hello.GameVersion);
            Assert.Equal(new[] { "log", "state", "event", "metric", "command" }, hello.Capabilities);
            Assert.Equal(4, hello.StateHz);
            Assert.Equal(512, hello.RingCapacity);
            Assert.Equal(string.Empty, hello.LogDirectory);

            Assert.True(DevConsoleParser.TryParse(
                helloLine.Substring(0, helloLine.Length - 1) + ",\"logDir\":\"C:\\\\game\\\\GTABridge\\\\logs\"}",
                out message, out error));
            Assert.Equal(@"C:\game\GTABridge\logs",
                Assert.IsType<HelloMessage>(message).LogDirectory);

            Assert.True(DevConsoleParser.TryParse(
                helloLine.Replace("\"command\"]", "\"command\",\"eval\"]"),
                out message, out error));
            Assert.Contains("eval", Assert.IsType<HelloMessage>(message).Capabilities);

            string logLine = "{\"type\":\"log\",\"seq\":41,\"time\":\"14:32:10.120\",\"level\":\"Warn\"," +
                "\"source\":\"Demo\",\"message\":\"Model not loaded\"}";
            Assert.True(DevConsoleParser.TryParse(logLine, out message, out error));
            var log = Assert.IsType<LogMessage>(message);
            Assert.Equal(41, log.Seq);
            Assert.Equal("Warn", log.Level);
            Assert.Equal("Demo", log.Source);
            Assert.Equal("Model not loaded", log.Message);
            Assert.Equal(1, log.Repeat);

            string repeatLine = "{\"type\":\"log\",\"seq\":42,\"time\":\"14:32:11.000\",\"level\":\"Info\"," +
                "\"source\":\"\",\"message\":\"same\",\"repeat\":3}";
            Assert.True(DevConsoleParser.TryParse(repeatLine, out message, out error));
            Assert.Equal(3, Assert.IsType<LogMessage>(message).Repeat);
        }

        [Fact]
        public void ParsesEventStateMetricAndCommandResult()
        {
            ProtocolMessage message;
            string error;

            Assert.True(DevConsoleParser.TryParse(
                "{\"type\":\"event\",\"seq\":7,\"kind\":\"missionStart\",\"source\":\"GTABridge\",\"payload\":{\"id\":1}}",
                out message, out error));
            var evt = Assert.IsType<EventMessage>(message);
            Assert.Equal("missionStart", evt.KindName);
            Assert.Equal("GTABridge", evt.Source);
            Assert.Equal("{\"id\":1}", evt.PayloadJson);

            string stateLine = "{\"type\":\"state\",\"seq\":42,\"uptimeMs\":872340,\"gameState\":\"Running\"," +
                "\"fps\":60,\"frameMs\":16.5,\"player\":{\"health\":100,\"armour\":0,\"money\":400," +
                "\"wanted\":2,\"weapon\":\"M4\",\"inCar\":true,\"vehicle\":769}," +
                "\"world\":{\"zone\":\"STREET3\",\"weather\":\"Clear\",\"gameTimeMs\":1000}," +
                "\"mission\":{\"active\":false,\"name\":\"\"}," +
                "\"plugins\":[{\"id\":\"MiMod\",\"events\":128,\"errors\":0}]," +
                "\"pluginsSummary\":{\"count\":1,\"events\":128,\"errors\":0}}";
            Assert.True(DevConsoleParser.TryParse(stateLine, out message, out error));
            var state = Assert.IsType<StateMessage>(message);
            Assert.Equal(42, state.Seq);
            Assert.Equal("Running", state.GameState);
            Assert.Equal(60, state.Fps);
            Assert.Equal(100, state.Player.Health);
            Assert.Equal(400, state.Player.Money);
            Assert.Equal(769, state.Player.VehicleHandle);
            Assert.True(state.Player.InCar);
            Assert.Equal("STREET3", state.World.Zone);
            Assert.False(state.Mission.Active);
            Assert.Single(state.Plugins);
            Assert.Equal("MiMod", state.Plugins[0].Id);
            Assert.Equal(128, state.PluginsSummary.Events);

            string commandState = stateLine.Replace("\"pluginsSummary\":{\"count\":1,\"events\":128,\"errors\":0}}",
                "\"pluginsSummary\":{\"count\":1,\"events\":128,\"errors\":0}," +
                "\"commands\":[{\"name\":\"mymod.status\",\"summary\":\"Show status\",\"mutation\":true}]}");
            Assert.True(DevConsoleParser.TryParse(commandState, out message, out error));
            var withCommands = Assert.IsType<StateMessage>(message);
            Assert.Single(withCommands.Commands);
            Assert.Equal("mymod.status", withCommands.Commands[0].Name);
            Assert.Equal("Show status", withCommands.Commands[0].Summary);
            Assert.True(withCommands.Commands[0].Mutation);
            Assert.Empty(withCommands.Panels);

            string panelState = stateLine.Replace("\"pluginsSummary\":{\"count\":1,\"events\":128,\"errors\":0}}",
                "\"pluginsSummary\":{\"count\":1,\"events\":128,\"errors\":0}," +
                "\"panels\":[{\"id\":\"mymod.status\",\"title\":\"MiMod\",\"lines\":[\"line one\",\"line two\"]}]}");
            Assert.True(DevConsoleParser.TryParse(panelState, out message, out error));
            var withPanels = Assert.IsType<StateMessage>(message);
            Assert.Single(withPanels.Panels);
            Assert.Equal("mymod.status", withPanels.Panels[0].Id);
            Assert.Equal("MiMod", withPanels.Panels[0].Title);
            Assert.Equal(new[] { "line one", "line two" }, withPanels.Panels[0].Lines);

            string withArtifacts = stateLine.Replace("\"pluginsSummary\":{\"count\":1,\"events\":128,\"errors\":0}}",
                "\"pluginsSummary\":{\"count\":1,\"events\":128,\"errors\":0}," +
                "\"artifacts\":[{\"id\":\"mymod.shot\",\"kind\":\"screenshot\",\"label\":\"Beach <1>\",\"path\":\"C:\\\\shots\\\\beach.png\"}]}");
            Assert.True(DevConsoleParser.TryParse(withArtifacts, out message, out error));
            var withArtifactsMessage = Assert.IsType<StateMessage>(message);
            Assert.Single(withArtifactsMessage.Artifacts);
            Assert.Equal("mymod.shot", withArtifactsMessage.Artifacts[0].Id);
            Assert.Equal("screenshot", withArtifactsMessage.Artifacts[0].Kind);
            Assert.Equal("Beach <1>", withArtifactsMessage.Artifacts[0].Label);
            Assert.Equal(@"C:\shots\beach.png", withArtifactsMessage.Artifacts[0].Path);
            Assert.Empty(withArtifactsMessage.Panels);

            string emptyState = "{\"type\":\"state\",\"seq\":1,\"uptimeMs\":0,\"gameState\":\"Menu\"," +
                "\"fps\":0,\"frameMs\":0,\"player\":null,\"world\":null,\"mission\":null," +
                "\"plugins\":[],\"pluginsSummary\":{\"count\":0,\"events\":0,\"errors\":0}}";
            Assert.True(DevConsoleParser.TryParse(emptyState, out message, out error));
            var menu = Assert.IsType<StateMessage>(message);
            Assert.Null(menu.Player);
            Assert.Null(menu.World);
            Assert.Null(menu.Mission);

            string metricLine = "{\"type\":\"metric\",\"seq\":9,\"scope\":\"mymod\",\"key\":\"active\"," +
                "\"value\":3,\"unit\":\"peds\",\"tags\":null,\"updatedUtc\":\"2026-12-16T10:00:00.000Z\"}";
            Assert.True(DevConsoleParser.TryParse(metricLine, out message, out error));
            var metric = Assert.IsType<MetricMessage>(message);
            Assert.Equal("mymod", metric.Scope);
            Assert.Equal("active", metric.Key);
            Assert.Equal("3", metric.ValueText);
            Assert.Equal("peds", metric.Unit);
            Assert.Null(metric.TagsJson);

            string resultLine = "{\"type\":\"commandResult\",\"id\":\"c7\",\"ok\":true," +
                "\"lines\":[\"Ped#77 model=110\"],\"error\":null,\"durationMs\":8}";
            Assert.True(DevConsoleParser.TryParse(resultLine, out message, out error));
            var result = Assert.IsType<CommandResultMessage>(message);
            Assert.Equal("c7", result.Id);
            Assert.True(result.Ok);
            Assert.Equal(new[] { "Ped#77 model=110" }, result.Lines);
            Assert.Null(result.Error);
            Assert.Equal(8, result.DurationMs);

            Assert.True(DevConsoleParser.TryParse("{\"type\":\"pong\",\"id\":\"p1\"}", out message, out error));
            Assert.Equal("p1", Assert.IsType<PongMessage>(message).Id);
        }

        [Fact]
        public void RejectsMalformedAndReportsUnknownTypeSeparately()
        {
            ProtocolMessage message;
            string error;
            Assert.False(DevConsoleParser.TryParse("{not json", out message, out error));
            Assert.NotNull(error);
            Assert.False(DevConsoleParser.TryParse("[]", out message, out error));
            Assert.False(DevConsoleParser.TryParse("{\"noType\":1}", out message, out error));
            Assert.False(DevConsoleParser.TryParse(new string(' ', DevConsoleProtocol.MaxLineLength + 1),
                out message, out error));

            Assert.True(DevConsoleParser.TryParse("{\"type\":\"futureThing\",\"x\":1}", out message, out error));
            Assert.Equal("futureThing", Assert.IsType<UnknownMessage>(message).TypeName);
        }

        [Fact]
        public void EncodesCommandsAndPingLikeTheContract()
        {
            string command = DevConsoleProtocol.EncodeCommand("c7", "inspect", new[] { "ped", "77" });
            Assert.Equal("{\"type\":\"command\",\"id\":\"c7\",\"name\":\"inspect\",\"args\":[\"ped\",\"77\"]}",
                command);

            string confirmed = DevConsoleProtocol.EncodeCommand("c8", "tp", new[] { "1", "2", "3" }, true);
            Assert.Equal("{\"type\":\"command\",\"id\":\"c8\",\"name\":\"tp\",\"args\":[\"1\",\"2\",\"3\"]," +
                "\"confirmed\":true}", confirmed);

            string escaped = DevConsoleProtocol.EncodeCommand("c9", "say", new[] { "a\"b\\c\n" });
            Assert.Contains("a\\\"b\\\\c\\n", escaped);
            Assert.Equal("{\"type\":\"ping\",\"id\":\"p1\"}", DevConsoleProtocol.EncodePing("p1"));
        }
    }

    public class PipeNamingTests
    {
        [Fact]
        public void PipeDiscoveryAndClientKeepTheFullProtocolName()
        {
            int pid;
            Assert.True(PipeDiscovery.TryGetPid("GTABridge.DevConsole.1234", out pid));
            Assert.Equal(1234, pid);
            Assert.True(PipeDiscovery.TryGetPid(@"\\.\pipe\GTABridge.DevConsole.99", out pid));
            Assert.Equal(99, pid);
            Assert.False(PipeDiscovery.TryGetPid("GTABridge.DevConsole.abc", out pid));
            Assert.False(PipeDiscovery.TryGetPid("other", out pid));

            Assert.Equal("GTABridge.DevConsole.1234",
                DevConsoleClient.NormalizePipeName(@"\\.\pipe\GTABridge.DevConsole.1234"));
            Assert.Equal("GTABridge.DevConsole.1234",
                DevConsoleClient.NormalizePipeName("GTABridge.DevConsole.1234"));
            Assert.Equal("GTABridge.DevConsole.Test.abc",
                DevConsoleClient.NormalizePipeName("GTABridge.DevConsole.Test.abc"));
        }
    }

    public class HistoryTests
    {        private static LogMessage Log(long seq, string level, string source, string message)
        {
            return new LogMessage(seq) { Time = "14:32:10.120", Level = level, Source = source, Message = message };
        }

        [Fact]
        public void RingIsBoundedCountsLevelsAndDropsOldest()
        {
            var history = new EventHistory(3);
            Assert.True(history.AddLog(Log(1, "Info", "Mod", "one")));
            Assert.True(history.AddLog(Log(2, "Warn", "Mod", "two")));
            Assert.True(history.AddLog(Log(3, "Error", "Mod", "three")));
            Assert.True(history.AddLog(Log(4, "Error", "Mod", "four")));

            Assert.Equal(3, history.Count);
            HistoryQueryResult result = history.Query();
            Assert.Equal(new[] { "two", "three", "four" }, result.Entries.Select(e => e.Message));
            Assert.Equal(1, result.Counts.Dropped);
            Assert.Equal(1, result.Counts.Warn);
            Assert.Equal(2, result.Counts.Error);
            Assert.Equal(0, result.Counts.Info);
            Assert.Equal(4, result.Counts.TotalAdded);

            Assert.True(history.AddEvent(new EventMessage(5) { KindName = "missionStart", Source = "GTABridge" }));
            Assert.Equal(1, history.Counts.Events);
            Assert.Equal("Event", history.Query().Entries.Last().Level);
        }

        [Fact]
        public void FiltersByLevelSourceAndText()
        {
            var history = new EventHistory();
            history.AddLog(Log(1, "Trace", "A", "trace message"));
            history.AddLog(Log(2, "Info", "A", "hello world"));
            history.AddLog(Log(3, "Warn", "B", "careful"));
            history.AddLog(Log(4, "Error", "B", "boom in B"));
            history.AddEvent(new EventMessage(5) { KindName = "save", Source = "GTABridge", PayloadJson = "{\"slot\":1}" });

            Assert.Equal(5, history.Query(new HistoryFilter()).Matched);
            Assert.Equal(4, history.Query(new HistoryFilter { Level = LevelFilter.InfoAndAbove }).Matched);
            Assert.Equal(2, history.Query(new HistoryFilter { Level = LevelFilter.WarnAndAbove }).Matched);
            Assert.Equal(1, history.Query(new HistoryFilter { Level = LevelFilter.ErrorsOnly }).Matched);
            Assert.Equal(2, history.Query(new HistoryFilter { Source = "B" }).Matched);
            Assert.Equal(1, history.Query(new HistoryFilter { Text = "hello" }).Matched);
            Assert.Equal(1, history.Query(new HistoryFilter { Text = "slot" }).Matched);
            Assert.Equal(1, history.Query(new HistoryFilter { Source = "B", Level = LevelFilter.ErrorsOnly }).Matched);

            HistoryQueryResult limited = history.Query(new HistoryFilter(), 2);
            Assert.Equal(2, limited.Entries.Length);
            Assert.Equal(new[] { "boom in B", "save" }, limited.Entries.Select(e => e.Message));
            Assert.Equal(5, limited.Matched);
        }

        [Fact]
        public void SparklineUsesRecentActivityAndAsciiFallback()
        {
            var history = new EventHistory();
            history.AddLog(Log(1, "Info", "Mod", "x"));
            history.AddLog(Log(2, "Info", "Mod", "y"));
            int[] samples = history.SampleActivity(5);
            Assert.Equal(5, samples.Length);
            Assert.True(samples[4] >= 2);

            string unicode = TextFormatting.FormatSparkline(new[] { 0, 1, 2, 4 }, true);
            string ascii = TextFormatting.FormatSparkline(new[] { 0, 1, 2, 4 }, false);
            Assert.Equal(4, unicode.Length);
            Assert.Equal(4, ascii.Length);
            Assert.Equal(ascii.Length, unicode.Length);
            Assert.NotEqual(unicode, ascii);

            history.Clear();
            Assert.Equal(0, history.Count);
            Assert.Equal(0, history.Counts.Error);
        }
    }

    public class CommandTests
    {
        [Fact]
        public void ParsesQuotedAndEscapedArguments()
        {
            ParsedCommand command;
            string error;
            Assert.True(CommandLineParser.TryParse("  spawn \"admiral\" 1 2 3 ", out command, out error));
            Assert.Equal("spawn", command.Name);
            Assert.Equal(new[] { "admiral", "1", "2", "3" }, command.Args);

            Assert.True(CommandLineParser.TryParse("say \"a \\\"b\\\" c\" 'd e'", out command, out error));
            Assert.Equal(new[] { "a \"b\" c", "d e" }, command.Args);

            Assert.True(CommandLineParser.TryParse("   ", out command, out error));
            Assert.True(command.IsEmpty);

            Assert.False(CommandLineParser.TryParse("say \"unterminated", out command, out error));
            Assert.Contains("unterminated", error);
            Assert.False(CommandLineParser.TryParse(new string('a', CommandLineParser.MaxLineLength + 1),
                out command, out error));
        }

        [Fact]
        public void CatalogProvidesHelpValidationCompletionAndMutationFlags()
        {
            Assert.Contains("tp <x> <y> <z>", CommandCatalog.FormatHelp());
            Assert.Contains("teleporta", CommandCatalog.FormatHelp("tp"), StringComparison.OrdinalIgnoreCase);
            Assert.True(CommandCatalog.IsMutation("tp"));
            Assert.True(CommandCatalog.IsMutation("spawn"));
            Assert.False(CommandCatalog.IsMutation("player"));

            ParsedCommand command;
            string error;
            Assert.True(CommandLineParser.TryParse("tp 1 2 3", out command, out error));
            Assert.True(CommandCatalog.TryValidate(command, out error));

            Assert.True(CommandLineParser.TryParse("tp 1 two 3", out command, out error));
            Assert.False(CommandCatalog.TryValidate(command, out error));
            Assert.Contains("tp <x> <y> <z>", error);

            Assert.True(CommandLineParser.TryParse("unknown.pluginCommand", out command, out error));
            Assert.True(CommandCatalog.TryValidate(command, out error));

            Assert.Contains("inspect", CommandCatalog.Complete("in"));
            Assert.Contains("player", CommandCatalog.Complete("pl"));
            Assert.Contains("info", CommandCatalog.Complete("plugins i"));
            Assert.Contains("ped", CommandCatalog.Complete("inspect p"));
            Assert.Equal("player ", CommandCatalog.ApplyCompletion("pla", null));
            Assert.Equal("mymod.status ", CommandCatalog.ApplyCompletion("mymod.st", new[] { "mymod.status" }));
        }

        [Fact]
        public void CatalogDescribesOptInEvalAndValidatesExpressionLimits()
        {
            Assert.True(CommandCatalog.IsMutation("eval"));
            CommandSpec eval = CommandCatalog.Find("eval");
            Assert.NotNull(eval);
            Assert.False(eval.LocalOnly);
            string help = CommandCatalog.FormatHelp("eval");
            Assert.Contains("GTABRIDGE_DEVCONSOLE_EVAL=1", help);
            Assert.Contains("C# arbitrario", help);
            Assert.Contains("sandbox", help, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("GTABRIDGE_DEVCONSOLE_EVAL=1", CommandCatalog.FormatHelp());
            Assert.Equal(new[] { "eval" }, CommandCatalog.Complete("ev"));

            ParsedCommand command;
            string error;
            Assert.True(CommandLineParser.TryParse("eval 1 + 1", out command, out error));
            Assert.True(CommandCatalog.TryValidate(command, out error));

            Assert.True(CommandLineParser.TryParse("eval", out command, out error));
            Assert.False(CommandCatalog.TryValidate(command, out error));
            Assert.Contains("usage: eval <expresion C#>", error);

            Assert.True(CommandLineParser.TryParse("eval " + new string('x', CommandCatalog.EvalMaxExpressionLength + 1),
                out command, out error));
            Assert.False(CommandCatalog.TryValidate(command, out error));
            Assert.Contains("too long", error);

            string expression;
            Assert.True(CommandCatalog.TryGetEvalExpression("eval \"hola mundo\".Length", out expression));
            Assert.Equal("\"hola mundo\".Length", expression);
            Assert.True(CommandCatalog.TryGetEvalExpression("EVAL  1 + 1", out expression));
            Assert.Equal("1 + 1", expression);
            Assert.True(CommandCatalog.TryGetEvalExpression("eval", out expression));
            Assert.Equal(string.Empty, expression);
            Assert.False(CommandCatalog.TryGetEvalExpression("evaluate x", out expression));
        }

        [Fact]
        public void TrackerMatchesCompletesAndExpiresPendingCommands()
        {
            var tracker = new CommandTracker();
            tracker.Begin("c1", "ping", TimeSpan.FromMilliseconds(50));
            tracker.Begin("c2", "player", TimeSpan.FromSeconds(10));

            CommandTracker.Pending pending;
            Assert.True(tracker.Complete("c1", out pending));
            Assert.Equal("ping", pending.Name);
            Assert.False(tracker.Complete("c1", out pending));
            Assert.Equal(1, tracker.Count);

            CommandTracker.Pending[] expired = tracker.TakeTimedOut(DateTimeOffset.UtcNow.AddSeconds(11));
            Assert.Single(expired);
            Assert.Equal("c2", expired[0].Id);
            Assert.Equal(0, tracker.Count);
        }

    }

    public class PipeClientTests
    {
        private static string UniquePipe(string tag)
        {
            return "GTABridge.DevConsole.TestCore." + tag + "." + Guid.NewGuid().ToString("N");
        }

        private static bool WaitFor(Func<bool> condition, int timeoutMs = 4000)
        {
            var watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < timeoutMs)
            {
                if (condition())
                    return true;
                Thread.Sleep(20);
            }
            return condition();
        }

        [Fact]
        public void ClientConnectsReceivesMessagesSendsCommandsDetectsGapsAndReconnects()
        {
            string pipe = UniquePipe("client");
            var messages = new ConcurrentQueue<ProtocolMessage>();
            var results = new ConcurrentQueue<CommandResultMessage>();
            var warnings = new ConcurrentQueue<string>();
            var wires = new ConcurrentQueue<string>();
            var gaps = new ConcurrentQueue<(long, long)>();
            string receivedCommand = null;
            int connectionNumber = 0;

            var serverReady = new ManualResetEventSlim(false);
            var server = new Thread(() =>
            {
                try
                {
                    for (int attempt = 0; attempt < 2; attempt++)
                    {
                        int generation = Interlocked.Increment(ref connectionNumber);
                        using (var pipeServer = new NamedPipeServerStream(pipe, PipeDirection.InOut, 1,
                            PipeTransmissionMode.Byte, PipeOptions.Asynchronous))
                        {
                            serverReady.Set();
                            pipeServer.WaitForConnection();
                            var writer = new StreamWriter(pipeServer, new UTF8Encoding(false), 4096, true)
                            {
                                AutoFlush = true,
                                NewLine = "\n"
                            };
                            var reader = new StreamReader(pipeServer, new UTF8Encoding(false), false, 4096, true);

                            writer.WriteLine("{\"type\":\"hello\",\"protocol\":1,\"sessionId\":\"sess1\",\"pid\":1234," +
                                "\"sdkVersion\":\"1.6.0\",\"gameVersion\":\"VC 1.0 EN\"," +
                                "\"startedUtc\":\"2026-12-16T10:00:00.000Z\"," +
                                "\"capabilities\":[\"log\",\"state\",\"command\"],\"stateHz\":4,\"ringCapacity\":512}");

                            if (generation == 1)
                            {
                                writer.WriteLine("{\"type\":\"log\",\"seq\":1,\"time\":\"14:32:10.120\",\"level\":\"Info\"," +
                                    "\"source\":\"Demo\",\"message\":\"first\"}");
                                // seq 2 skipped on purpose
                                writer.WriteLine("{\"type\":\"log\",\"seq\":3,\"time\":\"14:32:10.121\",\"level\":\"Warn\"," +
                                    "\"source\":\"Demo\",\"message\":\"gap\"}");
                                writer.WriteLine("{\"type\":\"commandResult\",\"id\":\"c1\",\"ok\":true," +
                                    "\"lines\":[\"pong\"],\"error\":null,\"durationMs\":2}");

                                string line = reader.ReadLine();
                                receivedCommand = line;
                                writer.WriteLine("{\"type\":\"state\",\"seq\":4,\"uptimeMs\":10,\"gameState\":\"Running\"," +
                                    "\"fps\":60,\"frameMs\":16,\"player\":null,\"world\":null,\"mission\":null," +
                                    "\"plugins\":[],\"pluginsSummary\":{\"count\":0,\"events\":0,\"errors\":0}}");
                                Thread.Sleep(250);
                                // Closing the server causes the client to reconnect.
                            }
                            else
                            {
                                writer.WriteLine("{\"type\":\"event\",\"seq\":10,\"kind\":\"load\",\"source\":\"GTABridge\",\"payload\":null}");
                                Thread.Sleep(150);
                            }
                        }
                    }
                }
                catch
                {
                    // Test server ends on disposal.
                }
            });
            server.IsBackground = true;
            server.Start();
            Assert.True(serverReady.Wait(3000));

            using (var client = new DevConsoleClient(pipe, 1000, 200))
            {
                client.MessageReceived += m => messages.Enqueue(m);
                client.CommandResultReceived += r => results.Enqueue(r);
                client.ProtocolWarning += w => warnings.Enqueue(w);
                client.SequenceGap += (a, b) => gaps.Enqueue((a, b));
                client.WireLine += wire => wires.Enqueue(wire);
                client.Start();

                Assert.True(WaitFor(() => client.IsConnected), "client connects");
                Assert.True(WaitFor(() => messages.Any(m => m is HelloMessage)), "hello is delivered to subscribers");
                Assert.True(WaitFor(() => wires.Any(l => l.Contains("\"type\":\"hello\"") && l.Contains("sess1"))));
                var deliveredHello = messages.OfType<HelloMessage>().First();
                Assert.Equal("1.6.0", deliveredHello.SdkVersion);
                Assert.Equal(1234, deliveredHello.Pid);
                Assert.True(WaitFor(() => messages.Any(m => m is LogMessage l && l.Message == "gap")));
                Assert.Contains(wires, l => l.Contains("\"message\":\"gap\""));
                Assert.Equal(1, client.GapCount);
                Assert.True(gaps.TryDequeue(out (long, long) gap));
                Assert.Equal((1L, 3L), gap);

                string id = client.SendCommand("ping", Array.Empty<string>());
                Assert.Equal("c1", id);
                Assert.True(WaitFor(() => receivedCommand != null), "server receives command");
                Assert.Contains("\"type\":\"command\"", receivedCommand);
                Assert.Contains("\"name\":\"ping\"", receivedCommand);

                Assert.True(WaitFor(() => !results.IsEmpty), "command result reaches client");
                Assert.True(results.TryDequeue(out CommandResultMessage result));
                Assert.Equal("c1", result.Id);
                Assert.Equal(new[] { "pong" }, result.Lines);

                Assert.True(WaitFor(() => client.ReconnectCount >= 1 && messages.Any(m => m is EventMessage),
                    4000), "client reconnects and receives event after reconnect");
                Assert.Equal(2, connectionNumber);
                Assert.True(client.IsConnected);
            }
            server.Join(1000);
        }

        [Fact]
        public void ClientRejectsProtocolMismatchAndWarnsUnknownMessagesOnce()
        {
            string pipe = UniquePipe("mismatch");
            var ready = new ManualResetEventSlim(false);
            var server = new Thread(() =>
            {
                using var pipeServer = new NamedPipeServerStream(pipe, PipeDirection.InOut, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                ready.Set();
                pipeServer.WaitForConnection();
                var writer = new StreamWriter(pipeServer, new UTF8Encoding(false), 4096, true)
                {
                    AutoFlush = true,
                    NewLine = "\n"
                };
                writer.WriteLine("{\"type\":\"hello\",\"protocol\":2,\"sessionId\":\"s\",\"pid\":1}");
                Thread.Sleep(200);
            });
            server.IsBackground = true;
            server.Start();
            Assert.True(ready.Wait(3000));

            using (var client = new DevConsoleClient(pipe, 1000, 200))
            {
                client.Start();
                Assert.True(WaitFor(() => client.State == ConnectionState.ProtocolMismatch));
                Assert.Contains("protocol mismatch", client.LastError);
                Assert.False(client.IsConnected);
            }
            server.Join(1000);

            string pipe2 = UniquePipe("unknown");
            var ready2 = new ManualResetEventSlim(false);
            var server2 = new Thread(() =>
            {
                using var pipeServer = new NamedPipeServerStream(pipe2, PipeDirection.InOut, 1,
                    PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                ready2.Set();
                pipeServer.WaitForConnection();
                var writer = new StreamWriter(pipeServer, new UTF8Encoding(false), 4096, true)
                {
                    AutoFlush = true,
                    NewLine = "\n"
                };
                writer.WriteLine("{\"type\":\"hello\",\"protocol\":1,\"sessionId\":\"s\",\"pid\":1}");
                writer.WriteLine("{\"type\":\"future\",\"seq\":1}");
                writer.WriteLine("{\"type\":\"future\",\"seq\":2}");
                writer.WriteLine("{broken json");
                Thread.Sleep(200);
            });
            server2.IsBackground = true;
            server2.Start();
            Assert.True(ready2.Wait(3000));

            using (var client = new DevConsoleClient(pipe2, 1000, 200))
            {
                var warnings = new ConcurrentQueue<string>();
                client.ProtocolWarning += w => warnings.Enqueue(w);
                client.Start();
                Assert.True(WaitFor(() => warnings.Count >= 2));
                Assert.True(WaitFor(() => client.ParseErrorCount >= 1));
                Assert.Equal(1, warnings.Count(w => w.Contains("unknown message type")));
                Assert.Equal(1, warnings.Count(w => w.Contains("line ignored")));
            }
            server2.Join(1000);
        }
    }

    public class Phase6SessionToolsTests
    {
        private const string HelloLine = "{\"type\":\"hello\",\"protocol\":1,\"sessionId\":\"sess42\",\"pid\":1234," +
            "\"sdkVersion\":\"1.6.0\",\"gameVersion\":\"VC 1.0 EN\"," +
            "\"startedUtc\":\"2026-12-16T10:00:00.000Z\"," +
            "\"capabilities\":[\"log\",\"state\",\"event\",\"metric\",\"command\"],\"stateHz\":4,\"ringCapacity\":512}";
        private const string LogLine = "{\"type\":\"log\",\"seq\":1,\"time\":\"14:32:10.120\",\"level\":\"Info\"," +
            "\"source\":\"Demo\",\"message\":\"first <script>alert(1)</script>\"}";
        private const string StateLine = "{\"type\":\"state\",\"seq\":2,\"uptimeMs\":1000,\"gameState\":\"Running\"," +
            "\"fps\":60,\"frameMs\":16,\"player\":{\"health\":100,\"armour\":0,\"money\":400,\"wanted\":0," +
            "\"weapon\":\"M4\",\"inCar\":false},\"world\":{\"zone\":\"STREET3\",\"weather\":\"Clear\",\"gameTimeMs\":1000}," +
            "\"mission\":{\"active\":false,\"name\":\"\"},\"plugins\":[],\"pluginsSummary\":{\"count\":0,\"events\":0,\"errors\":0}}";
        private const string MetricLine = "{\"type\":\"metric\",\"seq\":3,\"scope\":\"mymod\",\"key\":\"active\"," +
            "\"value\":3,\"unit\":\"peds\",\"tags\":null,\"updatedUtc\":\"2026-12-16T10:00:00.000Z\"}";
        private const string EventLine = "{\"type\":\"event\",\"seq\":4,\"kind\":\"missionStart\",\"source\":\"GTABridge\",\"payload\":{\"id\":1}}";

        private static string TempFile(string name)
        {
            string dir = Path.Combine(Path.GetTempPath(), "gtabridge-devconsole-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, name);
        }

        private static void Cleanup(string path)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    Directory.Delete(dir, true);
            }
            catch { }
        }

        [Fact]
        public void RecorderWritesRawLinesAndReplayReportsMalformedLines()
        {
            string path = TempFile("session.ndjson");
            try
            {
                using (var recorder = new SessionRecorder(path))
                {
                    string error;
                    Assert.True(recorder.TryWrite(HelloLine, out error));
                    Assert.True(recorder.TryWrite(LogLine, out error));
                    Assert.True(recorder.TryWrite("{broken json", out error));
                    Assert.True(recorder.TryWrite(StateLine, out error));
                    Assert.True(recorder.TryWrite(MetricLine, out error));
                    Assert.True(recorder.TryWrite(EventLine, out error));
                    Assert.Equal(6, recorder.Count);
                }

                var messages = new List<ProtocolMessage>();
                var warnings = new List<string>();
                SessionReplayResult result = SessionArchive.ReplayFile(path, messages.Add, warnings.Add);
                Assert.Equal(6, result.Lines);
                Assert.Equal(5, result.Messages);
                Assert.Equal(1, result.Warnings);
                Assert.Equal(1, result.Logs);
                Assert.Equal(1, result.States);
                Assert.Equal(1, result.Metrics);
                Assert.Equal(1, result.Events);
                Assert.Single(warnings);
                Assert.IsType<HelloMessage>(messages[0]);
                Assert.IsType<LogMessage>(messages[1]);
                Assert.IsType<StateMessage>(messages[2]);
                Assert.IsType<MetricMessage>(messages[3]);
                Assert.IsType<EventMessage>(messages[4]);

                IReadOnlyList<ProtocolMessage> loaded = SessionArchive.LoadMessages(path, out string[] loadWarnings);
                Assert.Equal(5, loaded.Count);
                Assert.Single(loadWarnings);
                Assert.Throws<FileNotFoundException>(() => SessionArchive.ReplayFile(path + ".missing", messages.Add, warnings.Add));
            }
            finally
            {
                Cleanup(path);
            }
        }

        [Fact]
        public void ExportRendersTextAndEscapedHtmlTimeline()
        {
            string htmlPath = TempFile("timeline.html");
            string textPath = TempFile("timeline.txt");
            try
            {
                var history = new EventHistory();
                var log = new LogMessage(1) { Time = "14:32:10.120", Level = "Info", Source = "Demo", Message = "first <script>alert(1)</script>" };
                history.AddLog(log);
                history.AddEvent(new EventMessage(4) { KindName = "missionStart", Source = "GTABridge", PayloadJson = "{\"id\":1}" });
                var data = new SessionExportData
                {
                    Hello = new HelloMessage { SessionId = "sess42", Pid = 1234, SdkVersion = "1.6.0", GameVersion = "VC 1.0 EN", StartedUtc = "2026-12-16T10:00:00.000Z", Capabilities = new[] { "log", "state" }, StateHz = 4, RingCapacity = 512 },
                    State = new StateMessage(2) { UptimeMs = 1000, GameState = "Running", Fps = 60, FrameMs = 16, Player = new PlayerState { Health = 100, Money = 400, Weapon = "M4" }, World = new WorldState { Zone = "STREET3", Weather = "Clear" }, Mission = new MissionState(), Panels = new List<PanelInfo> { new PanelInfo { Id = "mymod.status", Title = "MiMod", Lines = new[] { "panel <line>" } } } },
                    Metrics = new[] { new MetricMessage(3) { Scope = "mymod", Key = "active", ValueText = "3", Unit = "peds" } },
                    Entries = history.Query(new HistoryFilter(), EventHistory.DefaultCapacity).Entries,
                    Counts = history.Counts,
                    Warnings = new[] { "record failed <x>" },
                    Artifacts = new[]
                    {
                        new ArtifactLink
                        {
                            Kind = "screenshot",
                            Label = "Shot <1>",
                            Path = @"C:\shots\beach 1.png",
                            Exists = true,
                            Source = "plugin"
                        },
                        new ArtifactLink
                        {
                            Kind = "crash",
                            Label = "crash-20261217-010101",
                            Path = @"C:\logs\crash-20261217-010101",
                            Exists = true,
                            IsDirectory = true,
                            Files = new[] { "context.txt", "dump.dmp" },
                            Source = "crash"
                        }
                    },
                    Source = "pipe GTABridge.DevConsole.1234",
                    ExportedAt = new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero)
                };

                string html = SessionExport.RenderHtml(data);
                Assert.Contains("<!DOCTYPE html>", html);
                Assert.Contains("sess42", html);
                Assert.Contains("STREET3", html);
                Assert.Contains("mymod/active = 3 peds", html);
                Assert.Contains("missionStart", html);
                Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html);
                Assert.DoesNotContain("<script>alert(1)</script>", html);
                Assert.Contains("record failed &lt;x&gt;", html);
                Assert.Contains("Paneles (1)", html);
                Assert.Contains("mymod.status - MiMod", html);
                Assert.Contains("panel &lt;line&gt;", html);
                Assert.Contains("Artefactos (2)", html);
                Assert.Contains("<a href=\"file:///", html);
                Assert.Contains("Shot &lt;1&gt;</a>", html);
                Assert.Contains("autonomo", html);

                string text = SessionExport.RenderText(data);
                Assert.Contains("context.txt, dump.dmp", text);
                Assert.Contains("GTABridge DevConsole - session timeline", text);
                Assert.Contains("Sesion: sess42", text);
                Assert.Contains("missionStart", text);
                Assert.Contains("first <script>alert(1)</script>", text);
                Assert.Contains("Metricas (1):", text);
                Assert.Contains("Paneles (1):", text);
                Assert.Contains("[mymod.status] MiMod", text);
                Assert.Contains("Artefactos (2):", text);
                Assert.Contains(@"[screenshot] Shot <1> -> C:\shots\beach 1.png", text);

                string written = SessionExport.WriteHtml(htmlPath, data);
                Assert.Equal(Path.GetFullPath(htmlPath), written);
                Assert.True(new FileInfo(htmlPath).Length > 100);
                string writtenText = SessionExport.WriteText(textPath, data);
                Assert.Equal(Path.GetFullPath(textPath), writtenText);
                Assert.Contains("missionStart", File.ReadAllText(textPath));
            }
            finally
            {
                Cleanup(htmlPath);
                Cleanup(textPath);
            }
        }

        [Fact]
        public void MacroStoreValidatesPersistsAndRoundTrips()
        {
            string path = TempFile("macros.json");
            try
            {
                var store = new CommandMacroStore(path);
                string error;
                Assert.True(store.Set("status", "inspect player", out error));
                Assert.True(store.Set("nearest", "inspect nearest ped", out error));
                Assert.False(store.Set("bad name", "ping", out error));
                Assert.False(store.Set("x", "@status", out error));
                Assert.False(store.Set("x", string.Empty, out error));
                Assert.True(store.Save(out error), error);

                var loaded = CommandMacroStore.Load(path);
                Assert.Equal(new[] { "nearest", "status" }, loaded.Names);
                string line;
                Assert.True(loaded.TryGet("STATUS", out line));
                Assert.Equal("inspect player", line);
                Assert.True(loaded.Set("MISSION", "player", out error));
                Assert.True(loaded.TryGet("mission", out line));
                Assert.Equal("player", line);
                Assert.Equal(3, loaded.All.Length);
                Assert.True(loaded.Remove("mission", out error));
                Assert.False(loaded.Remove("mission", out error));
                Assert.Equal(2, loaded.Names.Length);

                File.WriteAllText(path, "{corrupt");
                var recovered = CommandMacroStore.Load(path);
                Assert.Empty(recovered.Names);
            }
            finally
            {
                Cleanup(path);
            }
        }

        [Fact]
        public void MetricSamplerKeepsNumericRingAndSparkline()
        {
            var sampler = new MetricSampler(4);
            Assert.False(sampler.Add(new MetricMessage(1) { Scope = "m", Key = "text", ValueText = "abc" }));
            foreach (int value in new[] { 1, 2, 3, 4, 5, 6 })
                Assert.True(sampler.Add(new MetricMessage(value) { Scope = "m", Key = "fps", ValueText = value.ToString() }));

            double[] samples = sampler.GetSamples("M", "FPS");
            Assert.Equal(new[] { 3.0, 4.0, 5.0, 6.0 }, samples);
            string unicode = sampler.FormatSparkline("m", "fps", true);
            string ascii = sampler.FormatSparkline("m", "fps", false);
            Assert.Equal(4, unicode.Length);
            Assert.Equal(4, ascii.Length);
            Assert.NotEqual(unicode, ascii);
            Assert.Equal(string.Empty, sampler.FormatSparkline("m", "unknown", true));

            sampler.Add(new MetricMessage(9) { Scope = "m", Key = "single", ValueText = "7" });
            Assert.Equal(string.Empty, sampler.FormatSparkline("m", "single", true));
        }

        [Fact]
        public void ArtifactScannerFindsCrashesFiltersExtensionsAndExtractsPaths()
        {
            string root = Path.Combine(Path.GetTempPath(), "gtabridge-artifacts-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                string logs = Path.Combine(root, "logs");
                string oldCrash = Path.Combine(logs, "crash-20261217-010101");
                string newCrash = Path.Combine(logs, "crash-20261217-020202");
                Directory.CreateDirectory(oldCrash);
                Directory.CreateDirectory(newCrash);
                File.WriteAllText(Path.Combine(oldCrash, "context.txt"), "old");
                File.WriteAllText(Path.Combine(newCrash, "context.txt"), "new");
                File.WriteAllText(Path.Combine(newCrash, "dump.dmp"), "dump");
                Directory.SetLastWriteTimeUtc(oldCrash, new DateTime(2026, 12, 17, 1, 1, 1, DateTimeKind.Utc));
                Directory.SetLastWriteTimeUtc(newCrash, new DateTime(2026, 12, 17, 2, 2, 2, DateTimeKind.Utc));

                ArtifactLink[] crashes = ArtifactScanner.FindCrashLinks(logs);
                Assert.Equal(2, crashes.Length);
                Assert.Equal("crash-20261217-020202", crashes[0].Id);
                Assert.Equal("crash", crashes[0].Kind);
                Assert.True(crashes[0].Exists);
                Assert.True(crashes[0].IsDirectory);
                Assert.Equal(new[] { "context.txt", "dump.dmp" }, crashes[0].Files);
                Assert.Equal("crash-20261217-010101", crashes[1].Id);
                Assert.Empty(ArtifactScanner.FindCrashLinks(Path.Combine(root, "missing")));
                Assert.Empty(ArtifactScanner.FindCrashLinks(null));

                string shot = Path.Combine(root, "beach shot.png");
                string cmd = Path.Combine(root, "payload.cmd");
                File.WriteAllText(shot, "png");
                File.WriteAllText(cmd, "@echo off");
                Assert.True(ArtifactScanner.IsAllowedExtension(shot));
                Assert.False(ArtifactScanner.IsAllowedExtension(cmd));
                Assert.True(ArtifactScanner.IsOpenAllowed(shot));
                Assert.True(ArtifactScanner.IsOpenAllowed(newCrash));
                Assert.False(ArtifactScanner.IsOpenAllowed(cmd));
                Assert.False(ArtifactScanner.IsOpenAllowed(Path.Combine(root, "missing.png")));
                Assert.False(ArtifactScanner.IsOpenAllowed("relative.png"));

                var entry = new HistoryEntry
                {
                    Kind = HistoryEntryKind.Log,
                    Message = @"Saved " + shot + @", see ""C:\logs\context.txt""",
                    Detail = @"dup C:\shots\beach 1.png and " + shot
                };
                string[] links = ArtifactScanner.ExtractPathLinks(entry);
                Assert.Contains(shot, links);
                Assert.Contains(@"C:\logs\context.txt", links);
                Assert.Contains(@"C:\shots\beach 1.png", links);
                Assert.Equal(links.Length, links.Distinct(StringComparer.OrdinalIgnoreCase).Count());
                Assert.Empty(ArtifactScanner.ExtractPathLinks((HistoryEntry)null));

                var state = new StateMessage(3)
                {
                    Artifacts = new List<ArtifactInfo>
                    {
                        new ArtifactInfo { Id = "probe.shot", Kind = "screenshot", Label = "Beach", Path = shot }
                    }
                };
                ArtifactLink[] collected = ArtifactScanner.Collect(state, logs);
                Assert.Equal(3, collected.Length);
                ArtifactLink pluginLink = collected.First(l => l.Id == "probe.shot");
                Assert.True(pluginLink.Exists);
                Assert.Equal("screenshot", pluginLink.Kind);
                Assert.True(pluginLink.SizeBytes > 0);
            }
            finally
            {
                try { if (Directory.Exists(root)) Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void CatalogListsLocalCommandsAndCompletesMacroNames()
        {
            string help = CommandCatalog.FormatHelp();
            Assert.Contains("export [html|text] [ruta]", help);
            Assert.Contains("macro <nombre> = <comando...>", help);
            Assert.Contains("run <nombre>", help);
            Assert.True(CommandCatalog.Find("export").LocalOnly);
            Assert.False(CommandCatalog.IsMutation("export"));
            Assert.True(CommandCatalog.Find("open").LocalOnly);
            Assert.True(CommandCatalog.Find("artifacts").LocalOnly);
            Assert.Contains("run", CommandCatalog.Complete("ru"));
            Assert.Equal(new[] { "artifacts" },
                CommandCatalog.Complete("art"));
            Assert.Equal(new[] { "status" },
                CommandCatalog.Complete("run st", null, new[] { "status" }));
            Assert.Equal("run status ", CommandCatalog.ApplyCompletion("run st", null, 0, new[] { "status" }));
            Assert.Contains("unmacro", CommandCatalog.GetCommandNames());
        }

        [Fact]
        public void CompletionItemsIncludeDetailsContextAndPluginIds()
        {
            CommandCatalog.CommandCompletion[] help = CommandCatalog.CompleteItems("he");
            CommandCatalog.CommandCompletion helpItem = Assert.Single(help, i => i.Value == "help");
            Assert.False(string.IsNullOrEmpty(helpItem.Detail));
            Assert.Equal("help ", helpItem.CompletedLine);
            Assert.Equal("comando", helpItem.Kind);

            CommandCatalog.CommandCompletion[] helpArgs = CommandCatalog.CompleteItems("help pl");
            Assert.Contains(helpArgs, i => i.Value == "player" && i.CompletedLine == "help player");
            Assert.Contains(helpArgs, i => i.Value == "plugins");

            CommandCatalog.CommandCompletion[] pluginArgs = CommandCatalog.CompleteItems("plugins info ",
                new[] { "mymod.status", "mymod.reset", "other.cmd" });
            Assert.Equal(new[] { "mymod", "other" }, pluginArgs.Select(i => i.Value).ToArray());
            Assert.All(pluginArgs, i => Assert.Equal("plugin id", i.Detail));

            CommandCatalog.CommandCompletion[] inspectArgs = CommandCatalog.CompleteItems("inspect p");
            Assert.Contains(inspectArgs, i => i.Value == "player" && !string.IsNullOrEmpty(i.Detail));
            Assert.Contains(inspectArgs, i => i.Value == "ped" && !string.IsNullOrEmpty(i.Detail));
            Assert.Equal(new[] { "ped" },
                CommandCatalog.CompleteItems("inspect nearest p").Select(i => i.Value).ToArray());

            Assert.Equal(new[] { "html" }, CommandCatalog.CompleteItems("export h").Select(i => i.Value).ToArray());
            Assert.Equal(new[] { "text" }, CommandCatalog.CompleteItems("export t").Select(i => i.Value).ToArray());
            Assert.Equal(new[] { "tail" }, CommandCatalog.CompleteItems("log t").Select(i => i.Value).ToArray());

            CommandCatalog.CommandCompletion[] macros = CommandCatalog.CompleteItems("@st", null, new[] { "status", "spawn" });
            CommandCatalog.CommandCompletion macro = Assert.Single(macros);
            Assert.Equal("@status", macro.Value);
            Assert.Equal("@status ", macro.CompletedLine);
            Assert.Equal("macro", macro.Kind);
        }
    }

    public class SpectreOutputTests
    {
        [Fact]
        public void ParsesAnsiStylesColorsAndLines()
        {
            RichDocument doc = AnsiDocumentParser.Parse(
                "\u001b[1;38;2;255;0;0mred\u001b[0m plain\n" +
                "\u001b[38;5;2mgreen\u001b[0m \u001b[3;4mstyled\u001b[0m");
            Assert.Equal(2, doc.Lines.Count);
            RichLine first = doc.Lines[0];
            Assert.Equal(2, first.Spans.Count);
            Assert.Equal("red", first.Spans[0].Text);
            Assert.True(first.Spans[0].Style.Bold);
            Assert.Equal(new RichColor(255, 0, 0), first.Spans[0].Style.Foreground.Value);
            Assert.Equal(" plain", first.Spans[1].Text);
            Assert.True(first.Spans[1].Style.IsDefault);

            RichLine second = doc.Lines[1];
            Assert.Equal("green", second.Spans[0].Text);
            Assert.Equal(new RichColor(0, 128, 0), second.Spans[0].Style.Foreground.Value);
            Assert.Equal("styled", second.Spans[2].Text);
            Assert.True(second.Spans[2].Style.Italic);
            Assert.True(second.Spans[2].Style.Underline);
            Assert.Equal("red plain\ngreen styled", doc.ToPlainText());

            RichDocument reset = AnsiDocumentParser.Parse("\u001b[31mred\u001b[39mdefault");
            Assert.Null(reset.Lines[0].Spans[1].Style.Foreground);
        }

        [Fact]
        public void SpectreRendererCapturesMarkupAndTables()
        {
            RichDocument markup = SpectreRichRenderer.Render(50, console =>
            {
                console.MarkupLine("[bold #ff0000]red[/] [italic]plain[/]");
            });
            Assert.Single(markup.Lines);
            Assert.Equal("red plain", markup.Lines[0].PlainText);
            Assert.True(markup.Lines[0].Spans[0].Style.Bold);
            Assert.Equal(new RichColor(255, 0, 0), markup.Lines[0].Spans[0].Style.Foreground.Value);
            Assert.True(markup.Lines.First(s => s.PlainText.Contains("plain")).Spans.Last().Style.Italic);

            RichDocument table = SpectreRichRenderer.Render(50, console =>
            {
                var grid = new Spectre.Console.Table().Border(Spectre.Console.TableBorder.Rounded);
                grid.AddColumn("Name");
                grid.AddColumn("Value");
                grid.AddRow("player", "100");
                console.Write(grid);
            });
            Assert.True(table.Lines.Count >= 4);
            Assert.Contains("player", table.ToPlainText());
            Assert.False(table.ToPlainText().Contains('\u001b'), "ESC in: " + table.ToPlainText().Replace("\u001b", "<ESC>"));

            RichDocument plain = SpectreRichRenderer.Render(40, console =>
            {
                console.MarkupLine("[bold #ff0000]red[/]");
            }, false);
            Assert.Equal("red", plain.ToPlainText().Trim());
            Assert.True(plain.Lines[0].Spans[0].Style.IsDefault);
        }
    }

    public class RemoteAttachTests
    {
        private const string TestToken = "0123456789abcdef0123456789ABCDEF";

        [Fact]
        public void ParsesRemoteHelloFieldsAndDefaultsOldHostsToPipe()
        {
            string remoteHello = "{\"type\":\"hello\",\"protocol\":1,\"sessionId\":\"sess1\",\"pid\":1234," +
                "\"sdkVersion\":\"1.6.0\",\"gameVersion\":\"VC 1.0 EN\"," +
                "\"startedUtc\":\"2026-12-17T10:00:00.000Z\"," +
                "\"capabilities\":[\"log\",\"state\",\"event\",\"metric\",\"command\"]," +
                "\"stateHz\":4,\"ringCapacity\":512,\"transport\":\"tls\",\"remotePolicy\":\"observe\"," +
                "\"logDir\":\"C:\\\\game\\\\logs\"}";
            ProtocolMessage message;
            string error;
            Assert.True(DevConsoleParser.TryParse(remoteHello, out message, out error));
            var hello = Assert.IsType<HelloMessage>(message);
            Assert.Equal("tls", hello.Transport);
            Assert.Equal("observe", hello.RemotePolicy);
            Assert.True(hello.IsRemote);
            Assert.Equal(@"C:\game\logs", hello.LogDirectory);

            string oldHello = "{\"type\":\"hello\",\"protocol\":1,\"sessionId\":\"s\",\"pid\":1," +
                "\"sdkVersion\":\"1.6.0\",\"gameVersion\":\"VC 1.0 EN\",\"startedUtc\":\"x\"," +
                "\"capabilities\":[\"log\"],\"stateHz\":4,\"ringCapacity\":512}";
            Assert.True(DevConsoleParser.TryParse(oldHello, out message, out error));
            var old = Assert.IsType<HelloMessage>(message);
            Assert.Equal("pipe", old.Transport);
            Assert.False(old.IsRemote);
            Assert.Equal(string.Empty, old.RemotePolicy);

            Assert.Equal("{\"type\":\"auth\",\"protocol\":1,\"token\":\"" + TestToken + "\"}",
                DevConsoleProtocol.EncodeAuth(TestToken));
        }

        [Fact]
        public void ValidatesRemoteEndpointFingerprintAndPolicyRefusals()
        {
            string host;
            int port;
            string error;
            Assert.True(TlsConnectionOptions.TryParseEndpoint("192.168.1.20:47123", out host, out port, out error));
            Assert.Equal("192.168.1.20", host);
            Assert.Equal(47123, port);
            Assert.True(TlsConnectionOptions.TryParseEndpoint("game-pc:54321", out host, out port, out error));
            Assert.Equal("game-pc", host);
            Assert.True(TlsConnectionOptions.TryParseEndpoint("[::1]:47124", out host, out port, out error));
            Assert.Equal("::1", host);
            Assert.False(TlsConnectionOptions.TryParseEndpoint("host", out host, out port, out error));
            Assert.False(TlsConnectionOptions.TryParseEndpoint("host:0", out host, out port, out error));
            Assert.False(TlsConnectionOptions.TryParseEndpoint("host:70000", out host, out port, out error));
            Assert.False(TlsConnectionOptions.TryParseEndpoint(":47123", out host, out port, out error));

            string normalized;
            string upper = new string('A', 64);
            Assert.True(TlsConnectionOptions.TryNormalizeFingerprint(
                upper.Substring(0, 16) + ":" + upper.Substring(16, 16) + "-" + upper.Substring(32),
                out normalized, out error));
            Assert.Equal(new string('a', 64), normalized);
            Assert.False(TlsConnectionOptions.TryNormalizeFingerprint("abc", out normalized, out error));
            Assert.False(TlsConnectionOptions.TryNormalizeFingerprint(new string('z', 64), out normalized, out error));
            Assert.False(TlsConnectionOptions.TryNormalizeFingerprint("", out normalized, out error));

            var options = new TlsConnectionOptions("127.0.0.1", 47123, TestToken, upper);
            Assert.Equal("127.0.0.1:47123", options.Endpoint);
            Assert.Equal(new string('a', 64), options.Fingerprint);
            Assert.DoesNotContain(TestToken, options.Endpoint);
            Assert.Throws<ArgumentException>(() => new TlsConnectionOptions("127.0.0.1", 1, TestToken, "bad"));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TlsConnectionOptions("127.0.0.1", 0, TestToken, upper));

            Assert.Equal("observe", DevConsoleRemotePolicies.Normalize(""));
            Assert.Equal("observe", DevConsoleRemotePolicies.Normalize("unknown"));
            Assert.Equal("control", DevConsoleRemotePolicies.Normalize(" CONTROL "));
            Assert.Equal("full", DevConsoleRemotePolicies.Normalize("Full"));

            Assert.Null(DevConsoleRemotePolicies.GetRefusal(false, "observe", "tp", true));
            Assert.Null(DevConsoleRemotePolicies.GetRefusal(true, "observe", "ping", false));
            Assert.Contains("does not allow mutating command 'tp'",
                DevConsoleRemotePolicies.GetRefusal(true, "observe", "tp", true));
            Assert.Contains("host-write command 'snapshot'",
                DevConsoleRemotePolicies.GetRefusal(true, "observe", "snapshot", false));
            Assert.Contains("does not allow 'eval'",
                DevConsoleRemotePolicies.GetRefusal(true, "observe", "eval", true));
            Assert.Null(DevConsoleRemotePolicies.GetRefusal(true, "control", "tp", true));
            Assert.Null(DevConsoleRemotePolicies.GetRefusal(true, "control", "snapshot", false));
            Assert.Contains("does not allow 'eval'",
                DevConsoleRemotePolicies.GetRefusal(true, "control", "eval", true));
            Assert.Null(DevConsoleRemotePolicies.GetRefusal(true, "full", "eval", true));
            Assert.Null(DevConsoleRemotePolicies.GetRefusal(true, "full", "tp", true));
        }

        private sealed class TestTlsServer : IDisposable
        {
            private readonly string _response;
            private readonly TcpListener _listener;
            private readonly X509Certificate2 _certificate;
            private readonly Thread _thread;
            public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
            public string Fingerprint { get; }
            public string ReceivedAuth;
            public Exception ServerError;
            public string SentHello = "{\"type\":\"hello\",\"protocol\":1,\"sessionId\":\"s\",\"pid\":1," +
                "\"sdkVersion\":\"1.6.0\",\"gameVersion\":\"VC 1.0 EN\",\"startedUtc\":\"x\"," +
                "\"capabilities\":[\"log\"],\"stateHz\":4,\"ringCapacity\":512,\"transport\":\"tls\"," +
                "\"remotePolicy\":\"observe\"}";

            public TestTlsServer(string response)
            {
                _response = response;
                using (RSA rsa = RSA.Create())
                {
                    rsa.KeySize = 2048;
                    var request = new CertificateRequest("CN=DevConsoleTest", rsa,
                        HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                    X509Certificate2 generated = request.CreateSelfSigned(
                        DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(12));
                    byte[] pfx = generated.Export(X509ContentType.Pfx);
                    generated.Dispose();
                    _certificate = X509CertificateLoader.LoadPkcs12(pfx, null);
                }
                Fingerprint = Convert.ToHexString(SHA256.HashData(_certificate.RawData)).ToLowerInvariant();
                _listener = new TcpListener(IPAddress.Loopback, 0);
                _listener.Start();
                _thread = new Thread(Serve) { IsBackground = true, Name = "DevConsole.TestTlsServer" };
                _thread.Start();
            }

            private void Serve()
            {
                try
                {
                    using (TcpClient client = _listener.AcceptTcpClient())
                    {
                        client.ReceiveTimeout = 4000;
                        client.SendTimeout = 4000;
                        using (SslStream ssl = new SslStream(client.GetStream(), false))
                        {
                            ssl.AuthenticateAsServer(_certificate, false, SslProtocols.Tls12, false);
                            using (var reader = new StreamReader(ssl, new UTF8Encoding(false), false, 4096, true))
                            {
                                ReceivedAuth = reader.ReadLine();
                            }
                            if (_response != null)
                            {
                                byte[] bytes = Encoding.UTF8.GetBytes(_response + "\n");
                                ssl.Write(bytes, 0, bytes.Length);
                                ssl.Flush();
                            }
                            if (_response != null && _response.Contains("authOk"))
                            {
                                byte[] hello = Encoding.UTF8.GetBytes(SentHello + "\n");
                                ssl.Write(hello, 0, hello.Length);
                                ssl.Flush();
                                Thread.Sleep(300);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    ServerError = ex;
                }
            }

            public void Dispose()
            {
                try { _listener.Stop(); } catch { }
                try { _thread.Join(1000); } catch { }
                try { _certificate.Dispose(); } catch { }
            }
        }

        [Fact]
        public void TlsTransportPinsCertificateSendsTokenAndConsumesAuthExchange()
        {
            using (var server = new TestTlsServer("{\"type\":\"authOk\",\"protocol\":1}"))
            {
                var transport = new TlsTcpTransport(new TlsConnectionOptions("127.0.0.1", server.Port,
                    TestToken, server.Fingerprint));
                bool fatal;
                string error;
                Stream stream = transport.Connect(3000, out fatal, out error);
                Assert.True(stream != null, error ?? "null stream");
                Assert.False(fatal, error ?? "fatal");
                Assert.Null(error);
                using (stream)
                {
                    Assert.Equal(DevConsoleProtocol.EncodeAuth(TestToken), server.ReceivedAuth);
                    using (var reader = new StreamReader(stream, new UTF8Encoding(false), false, 4096, true))
                    {
                        string hello = reader.ReadLine();
                        Assert.NotNull(hello);
                        Assert.Contains("\"type\":\"hello\"", hello);
                        Assert.Contains("\"transport\":\"tls\"", hello);
                        Assert.DoesNotContain("authOk", hello);
                    }
                }
            }
        }

        [Fact]
        public void TlsTransportFailsFatalOnPinMismatchAndAuthFailAndRetriesRefused()
        {
            using (var server = new TestTlsServer("{\"type\":\"authOk\",\"protocol\":1}"))
            {
                var wrongPin = new TlsTcpTransport(new TlsConnectionOptions("127.0.0.1", server.Port,
                    TestToken, new string('0', 64)));
                bool fatal;
                string error;
                Stream stream = wrongPin.Connect(3000, out fatal, out error);
                Assert.Null(stream);
                Assert.True(fatal, error ?? "not fatal");
                Assert.Contains("fingerprint mismatch", error);
            }

            using (var server = new TestTlsServer("{\"type\":\"authFail\",\"error\":\"authentication failed\"}"))
            {
                var transport = new TlsTcpTransport(new TlsConnectionOptions("127.0.0.1", server.Port,
                    TestToken, server.Fingerprint));
                bool fatal;
                string error;
                Stream stream = transport.Connect(3000, out fatal, out error);
                Assert.Null(stream);
                Assert.True(fatal);
                Assert.Contains("authentication failed", error);
                Assert.Equal(DevConsoleProtocol.EncodeAuth(TestToken), server.ReceivedAuth);
            }

            // Refused port: retryable (not fatal), the game may still be starting.
            int closedPort;
            using (var temporary = new TcpListener(IPAddress.Loopback, 0))
            {
                temporary.Start();
                closedPort = ((IPEndPoint)temporary.LocalEndpoint).Port;
                temporary.Stop();
            }
            var refused = new TlsTcpTransport(new TlsConnectionOptions("127.0.0.1", closedPort,
                TestToken, new string('a', 64)));
            bool closedFatal;
            string closedError;
            Assert.Null(refused.Connect(300, out closedFatal, out closedError));
            Assert.False(closedFatal);
            Assert.False(string.IsNullOrEmpty(closedError));
        }
    }
}
