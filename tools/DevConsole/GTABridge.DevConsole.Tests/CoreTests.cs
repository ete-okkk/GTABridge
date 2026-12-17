using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GTABridge.DevConsole.Core.Client;
using GTABridge.DevConsole.Core.Commands;
using GTABridge.DevConsole.Core.Formatting;
using GTABridge.DevConsole.Core.Protocol;
using GTABridge.DevConsole.Core.Session;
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

    public class HistoryTests
    {
        private static LogMessage Log(long seq, string level, string source, string message)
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
                client.Start();

                Assert.True(WaitFor(() => client.IsConnected), "client connects");
                Assert.True(WaitFor(() => messages.Any(m => m is HelloMessage)), "hello is delivered to subscribers");
                var deliveredHello = messages.OfType<HelloMessage>().First();
                Assert.Equal("1.6.0", deliveredHello.SdkVersion);
                Assert.Equal(1234, deliveredHello.Pid);
                Assert.True(WaitFor(() => messages.Any(m => m is LogMessage l && l.Message == "gap")));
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
}
