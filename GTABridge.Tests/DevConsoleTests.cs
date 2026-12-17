using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GTABridge;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// DevConsole Phase 1: NDJSON protocol, bounded queue/drop policy, command registry,
    /// named-pipe host end to end and the plain-log/fallback guarantees.
    /// </summary>
    public class DevConsoleTests
    {
        private static DevConsoleHostOptions NewOptions(string pipeName)
        {
            return new DevConsoleHostOptions
            {
                PipeName = pipeName,
                CollectState = false,
                StartPipeThread = true,
                StateHz = 4,
                QueueCapacity = 64,
                ReplayCapacity = 32,
                PipeWriteTimeoutMs = 150,
                SessionId = "test-session",
                GameVersion = "VC 1.0 EN"
            };
        }

        private static string UniquePipe(string tag)
        {
            return "GTABridge.DevConsole.Test." + tag + "." + Guid.NewGuid().ToString("N");
        }

        private static DevConsolePipeLinePump NewPump(NamedPipeClientStream client)
        {
            var reader = new StreamReader(client, new UTF8Encoding(false), false, 4096, true);
            return new DevConsolePipeLinePump(reader);
        }

        [Fact]
        public void ProtocolGoldenLinesMatchTheContract()
        {
            string hello = DevConsoleProtocol.EncodeHello("a4e15a6", 1234, "1.6.0", "VC 1.0 EN",
                "2026-12-16T10:00:00.000Z", 4, 512);
            Assert.Equal(
                "{\"type\":\"hello\",\"protocol\":1,\"sessionId\":\"a4e15a6\",\"pid\":1234," +
                "\"sdkVersion\":\"1.6.0\",\"gameVersion\":\"VC 1.0 EN\"," +
                "\"startedUtc\":\"2026-12-16T10:00:00.000Z\"," +
                "\"capabilities\":[\"log\",\"state\",\"event\",\"metric\",\"command\"]," +
                "\"stateHz\":4,\"ringCapacity\":512,\"transport\":\"pipe\"}", hello);

            string log = DevConsoleProtocol.EncodeLog(41, "14:32:10.120", LogLevel.Warn, "Demo",
                "Model not loaded", 1);
            Assert.Equal(
                "{\"type\":\"log\",\"seq\":41,\"time\":\"14:32:10.120\",\"level\":\"Warn\"," +
                "\"source\":\"Demo\",\"message\":\"Model not loaded\"}", log);

            string repeated = DevConsoleProtocol.EncodeLog(42, "14:32:11.000", LogLevel.Info, "",
                "same", 3);
            Assert.Equal(
                "{\"type\":\"log\",\"seq\":42,\"time\":\"14:32:11.000\",\"level\":\"Info\"," +
                "\"source\":\"\",\"message\":\"same\",\"repeat\":3}", repeated);

            string evt = DevConsoleProtocol.EncodeEvent(7, "missionStart", "GTABridge", "{\"id\":1}");
            Assert.Equal(
                "{\"type\":\"event\",\"seq\":7,\"kind\":\"missionStart\",\"source\":\"GTABridge\"," +
                "\"payload\":{\"id\":1}}", evt);

            string result = DevConsoleProtocol.EncodeCommandResult("c7", true,
                new[] { "Ped#77 model=110" }, null, 8);
            Assert.Equal(
                "{\"type\":\"commandResult\",\"id\":\"c7\",\"ok\":true," +
                "\"lines\":[\"Ped#77 model=110\"],\"error\":null,\"durationMs\":8}", result);

            string pong = DevConsoleProtocol.EncodePong("p1");
            Assert.Equal("{\"type\":\"pong\",\"id\":\"p1\"}", pong);
        }

        [Fact]
        public void ProtocolStateEncodesCommandCatalogAndClientCommandRoundTrips()
        {
            var snapshot = new DevConsoleStateSnapshot
            {
                GameState = "Running",
                Plugins = new DevConsolePluginState[0],
                PluginsSummary = new DevConsolePluginsSummary(),
                Commands = new[]
                {
                    new DevConsoleCommandState
                    {
                        Name = "mymod.status",
                        Summary = "Show status",
                        Mutation = false
                    }
                }
            };
            string state = DevConsoleProtocol.EncodeState(5, snapshot);
            Assert.Contains("\"commands\":[{\"name\":\"mymod.status\",\"summary\":\"Show status\",\"mutation\":false}]", state);

            string line = DevConsoleProtocol.EncodeClientCommand("c7", "inspect", new[] { "ped", "77" }, false);
            DevConsoleClientMessage message;
            string error;
            Assert.True(DevConsoleProtocol.TryDecodeClientMessage(line, out message, out error));
            Assert.Equal("c7", message.Id);
            Assert.Equal("inspect", message.Name);
            Assert.Equal(new[] { "ped", "77" }, message.Args);
            Assert.False(message.Confirmed);

            string confirmed = DevConsoleProtocol.EncodeClientCommand("c8", "tp", new[] { "1", "2", "3" }, true);
            JsonValue root;
            Assert.True(JsonValue.TryParse(confirmed, out root, out error));
            Assert.True(root["confirmed"].Bool);
        }

        [Fact]
        public void ProtocolStateAndMetricAreNullSafeAndOrdered()
        {
            var snapshot = new DevConsoleStateSnapshot
            {
                UptimeMs = 872340,
                GameState = "Running",
                Fps = 60,
                FrameMs = 16.666,
                Player = new DevConsolePlayerState
                {
                    Health = 100,
                    Armour = 0,
                    Money = 400,
                    Wanted = 2,
                    Weapon = "M4",
                    InCar = false,
                    VehicleHandle = null
                },
                World = new DevConsoleWorldState
                {
                    Zone = "STREET3",
                    Weather = "Clear",
                    GameTimeMs = 1000
                },
                Mission = new DevConsoleMissionState { Active = false, Name = "" },
                Plugins = new[]
                {
                    new DevConsolePluginState { Id = "MiMod", Events = 128, Errors = 0 }
                },
                PluginsSummary = new DevConsolePluginsSummary { Count = 1, Events = 128, Errors = 0 }
            };

            string state = DevConsoleProtocol.EncodeState(42, snapshot);
            Assert.Contains("\"type\":\"state\",\"seq\":42,\"uptimeMs\":872340,\"gameState\":\"Running\"", state);
            Assert.Contains("\"player\":{\"health\":100,\"armour\":0,\"money\":400,\"wanted\":2," +
                "\"weapon\":\"M4\",\"inCar\":false,\"vehicle\":null}", state);
            Assert.Contains("\"mission\":{\"active\":false,\"name\":\"\"}", state);
            Assert.Contains("\"plugins\":[{\"id\":\"MiMod\",\"events\":128,\"errors\":0}]", state);
            Assert.Contains("\"pluginsSummary\":{\"count\":1,\"events\":128,\"errors\":0}", state);

            // Null sections stay null instead of crashing or inventing data.
            string empty = DevConsoleProtocol.EncodeState(1, new DevConsoleStateSnapshot());
            Assert.Contains("\"player\":null,\"world\":null,\"mission\":null,\"plugins\":[],", empty);
            Assert.Contains("\"fps\":0,\"frameMs\":0", empty);

            var metric = new DevConsoleMetricSnapshot
            {
                Scope = "mymod",
                Key = "active",
                ValueJson = "3",
                Unit = "peds",
                TagsJson = null,
                UpdatedUtc = "2026-12-16T10:00:00.000Z"
            };
            string metricLine = DevConsoleProtocol.EncodeMetric(9, metric);
            Assert.Equal(
                "{\"type\":\"metric\",\"seq\":9,\"scope\":\"mymod\",\"key\":\"active\",\"value\":3," +
                "\"unit\":\"peds\",\"tags\":null,\"updatedUtc\":\"2026-12-16T10:00:00.000Z\"}",
                metricLine);

            string special = DevConsoleProtocol.EncodeLog(1, "t", LogLevel.Info, "s",
                "quote\" slash\\ newline\n tab\t bell\u0007", 1);
            Assert.Contains("quote\\\" slash\\\\ newline\\n tab\\t bell\\u0007", special);
        }

        [Fact]
        public void ProtocolDecodeAcceptsValidCommandsAndRejectsBadInput()
        {
            DevConsoleClientMessage message;
            string error;
            Assert.True(DevConsoleProtocol.TryDecodeClientMessage(
                "{\"type\":\"command\",\"id\":\"c7\",\"name\":\"inspect\",\"args\":[\"ped\",\"77\"],\"confirmed\":true}",
                out message, out error));
            Assert.Equal("command", message.Type);
            Assert.Equal("c7", message.Id);
            Assert.Equal("inspect", message.Name);
            Assert.Equal(new[] { "ped", "77" }, message.Args);
            Assert.True(message.Confirmed);

            Assert.True(DevConsoleProtocol.TryDecodeClientMessage(
                "{\"type\":\"ping\",\"id\":\"x\"}", out message, out error));
            Assert.Equal("ping", message.Type);
            Assert.Equal("x", message.Id);

            Assert.False(DevConsoleProtocol.TryDecodeClientMessage("not json", out message, out error));
            Assert.NotNull(error);

            Assert.False(DevConsoleProtocol.TryDecodeClientMessage(
                "{\"type\":\"command\",\"id\":\"\",\"name\":\"ping\"}", out message, out error));

            Assert.False(DevConsoleProtocol.TryDecodeClientMessage(
                "{\"type\":\"command\",\"id\":\"1\",\"name\":\"ping\",\"args\":\"x\"}", out message, out error));

            Assert.False(DevConsoleProtocol.TryDecodeClientMessage(
                "{\"type\":\"wat\"}", out message, out error));
            Assert.Equal("wat", message.Type);

            string oversized = new string(' ', DevConsoleProtocol.MaxLineLength + 1);
            Assert.False(DevConsoleProtocol.TryDecodeClientMessage(oversized, out message, out error));

            var tooMany = new StringBuilder("{\"type\":\"command\",\"id\":\"1\",\"name\":\"x\",\"args\":[");
            for (int i = 0; i <= DevConsoleProtocol.MaxCommandArgs; i++)
            {
                if (i > 0) tooMany.Append(',');
                tooMany.Append("\"a\"");
            }
            tooMany.Append("]}");
            Assert.False(DevConsoleProtocol.TryDecodeClientMessage(tooMany.ToString(), out message, out error));
        }

        [Fact]
        public void QueueCoalescesRepeatedPendingLogsUntilAcknowledged()
        {
            var queue = new DevConsoleQueue(32, 16, 16, 8, 8);
            Assert.True(queue.TryEnqueueLog(LogLevel.Info, "12:00:00.000", "Mod", "same"));
            Assert.True(queue.TryEnqueueLog(LogLevel.Info, "12:00:00.001", "Mod", "same"));
            Assert.Equal(1, queue.Count);

            long cursor;
            DevConsoleRingItem[] replay = queue.SnapshotForConnect(out cursor);
            Assert.Single(replay);
            Assert.Equal(2, replay[0].Repeat);

            queue.Acknowledge(replay[0].ItemId);
            Assert.True(queue.TryEnqueueLog(LogLevel.Info, "12:00:00.002", "Mod", "same"));
            Assert.Equal(2, queue.Count);
        }

        [Fact]
        public void QueueDropsTraceDebugFirstEmitsSummaryAndNeverLosesWarnErrorSilently()
        {
            var queue = new DevConsoleQueue(16, 8, 8, 4, 4);
            for (int i = 0; i < 10; i++)
                Assert.True(queue.TryEnqueueLog(LogLevel.Trace, "t", "s", "trace-" + i));
            for (int i = 0; i < 6; i++)
                Assert.True(queue.TryEnqueueLog(LogLevel.Info, "t", "s", "info-" + i));
            Assert.Equal(16, queue.Count);

            // Adds an info entry by evicting the oldest trace; the eviction is counted.
            Assert.True(queue.TryEnqueueLog(LogLevel.Info, "t", "s", "info-6"));
            Assert.Equal(16, queue.Count);
            Assert.Equal(1, queue.DroppedTotal);

            // A full ring with no trace/debug left refuses the line and counts the drop.
            var queue2 = new DevConsoleQueue(16, 8, 8, 4, 4);
            for (int i = 0; i < 16; i++)
                Assert.True(queue2.TryEnqueueLog(LogLevel.Warn, "t", "s", "w" + i));
            Assert.False(queue2.TryEnqueueLog(LogLevel.Error, "t", "s", "lost-error"));
            Assert.Equal(1, queue2.DroppedTotal);
            Assert.Equal(16, queue2.Count);

            // Err/Warn are not evicted when a trace/drop frees room; a summary event records
            // the drops once space is available.
            var queue3 = new DevConsoleQueue(16, 16, 8, 4, 4);
            for (int i = 0; i < 8; i++)
                Assert.True(queue3.TryEnqueueLog(LogLevel.Trace, "t", "s", "tr-" + i));
            for (int i = 0; i < 8; i++)
                Assert.True(queue3.TryEnqueueLog(LogLevel.Error, "t", "s", "er-" + i));
            Assert.True(queue3.TryEnqueueLog(LogLevel.Error, "t", "s", "er-8"));
            long cursor;
            DevConsoleRingItem[] items = queue3.SnapshotForConnect(out cursor);
            bool sawSummary = false;
            int errors = 0;
            foreach (DevConsoleRingItem item in items)
            {
                if (item.Kind == DevConsoleRingKind.Event && item.EventKind == "logsDropped")
                {
                    sawSummary = true;
                    Assert.Contains("\"traceDebug\":1", item.PayloadJson);
                }
                if (item.Kind == DevConsoleRingKind.Log && item.Level == LogLevel.Error)
                    errors++;
            }
            Assert.True(sawSummary, "a single summary event reports the dropped lines");
            Assert.Equal(9, errors);
        }

        [Fact]
        public void QueueStateAndMetricsCoalesceLatestValue()
        {
            var queue = new DevConsoleQueue(32, 16, 2, 4, 4);
            queue.UpdateState(new DevConsoleStateSnapshot { GameState = "Menu" });
            queue.UpdateState(new DevConsoleStateSnapshot { GameState = "Running" });

            long version;
            DevConsoleStateSnapshot state;
            Assert.True(queue.TryTakeState(0, out version, out state));
            Assert.Equal("Running", state.GameState);
            Assert.Equal(2, version);
            Assert.False(queue.TryTakeState(version, out version, out state));

            Assert.True(queue.PublishMetric("mymod/count", 1, "peds"));
            Assert.True(queue.PublishMetric("mymod/count", 5, "peds"));
            Assert.True(queue.PublishMetric("other/flag", true, null));
            Assert.False(queue.PublishMetric("third/key", 1, null));

            DevConsoleMetricSnapshot[] metrics = queue.DrainDirtyMetrics();
            Assert.Equal(2, metrics.Length);
            DevConsoleMetricSnapshot count = null;
            foreach (DevConsoleMetricSnapshot metric in metrics)
            {
                if (metric.Key == "count") count = metric;
                Assert.Null(metric.TagsJson);
            }
            Assert.NotNull(count);
            Assert.Equal("mymod", count.Scope);
            Assert.Equal("count", count.Key);
            Assert.Equal("5", count.ValueJson);
            Assert.Equal("peds", count.Unit);

            Assert.Empty(queue.DrainDirtyMetrics());
        }

        [Fact]
        public void CommandRegistryResolvesExecutesAndConvertsErrors()
        {
            DevConsoleCommandRegistry.Clear();
            DevConsoleCommandRegistry.EnsureBuiltins();

            string error;
            Assert.True(DevConsoleCommandRegistry.Register(new DevConsoleCommandDefinition
            {
                Scope = "mymod",
                Name = "status",
                Summary = "Show status",
                Handler = delegate(string[] args) { return "ok " + string.Join(",", args); }
            }, out error));

            Assert.False(DevConsoleCommandRegistry.Register(new DevConsoleCommandDefinition
            {
                Scope = "mymod",
                Name = "status",
                Summary = "Duplicate",
                Handler = delegate(string[] args) { return "dup"; }
            }, out error));
            Assert.Contains("already registered", error);

            DevConsoleCommandDefinition resolved;
            Assert.True(DevConsoleCommandRegistry.TryResolve("mymod.status", out resolved));
            Assert.True(DevConsoleCommandRegistry.TryResolve("status", out resolved));

            DevConsoleCommandResponse response = DevConsoleCommandRegistry.Execute(
                "c1", "mymod.status", new[] { "a", "b" }, false, 100);
            Assert.True(response.Ok);
            Assert.Equal("ok a,b", string.Join("\n", response.Lines));
            Assert.Null(response.Error);

            DevConsoleCommandRegistry.Register(new DevConsoleCommandDefinition
            {
                Scope = "mymod",
                Name = "boom",
                Summary = "Throws",
                Handler = delegate(string[] args) { throw new InvalidOperationException("bad state"); }
            }, out error);
            response = DevConsoleCommandRegistry.Execute("c2", "mymod.boom", new string[0], false, 100);
            Assert.False(response.Ok);
            Assert.Contains("bad state", response.Error);

            response = DevConsoleCommandRegistry.Execute("c3", "missing", new string[0], false, 100);
            Assert.False(response.Ok);
            Assert.Contains("unknown command", response.Error);

            DevConsoleCommandRegistry.Register(new DevConsoleCommandDefinition
            {
                Scope = "mymod",
                Name = "mutate",
                Summary = "Mutates",
                Mutation = true,
                Handler = delegate(string[] args) { return "mutated"; }
            }, out error);
            response = DevConsoleCommandRegistry.Execute("c4", "mymod.mutate", new string[0], false, 100);
            Assert.False(response.Ok);
            Assert.Contains("confirmed=true", response.Error);

            DevConsoleCommandRegistry.Clear();
            DevConsoleCommandRegistry.EnsureBuiltins();
        }

        [Fact]
        public void BuiltinsRegisterAndRejectUnconfirmedMutations()
        {
            DevConsoleCommandRegistry.Clear();
            DevConsoleCommandRegistry.EnsureBuiltins();
            try
            {
                DevConsoleCommandDefinition definition;
                foreach (string name in new[] { "ping", "help", "plugins", "player", "inspect", "tp", "spawn", "hooks", "env", "log", "metrics", "snapshot" })
                    Assert.True(DevConsoleCommandRegistry.TryResolve(name, out definition), name);

                Assert.True(DevConsoleCommandRegistry.TryResolve("tp", out definition));
                Assert.True(definition.Mutation);
                Assert.True(DevConsoleCommandRegistry.TryResolve("spawn", out definition));
                Assert.True(definition.Mutation);

                DevConsoleCommandResponse help = DevConsoleCommandRegistry.Execute("c1", "help", new string[0], false, 100);
                Assert.True(help.Ok);
                Assert.Contains("Commands (", string.Join("\n", help.Lines));

                DevConsoleCommandResponse plugins = DevConsoleCommandRegistry.Execute("c2", "plugins", new string[0], false, 100);
                Assert.True(plugins.Ok);

                DevConsoleCommandResponse tp = DevConsoleCommandRegistry.Execute("c3", "tp", new[] { "1", "2", "3" }, false, 100);
                Assert.False(tp.Ok);
                Assert.Contains("confirmed=true", tp.Error);
            }
            finally
            {
                DevConsoleCommandRegistry.Clear();
                DevConsoleCommandRegistry.EnsureBuiltins();
            }
        }

        [Fact]
        public void EvalScreenerAcceptsSingleExpressionsAndRejectsDangerousConstructs()
        {
            string error;
            string[] allowed =
            {
                "1 + 1",
                "Player.Local.Health",
                "Player.Local.Position.X",
                "\"hola mundo\".Length",
                "Math.Max(1, 2)",
                "(Player.Local.Health > 0) ? \"ok\" : \"no\"",
                "Scripting.Invoke(0, 1, 2)"
            };

            foreach (string expression in allowed)
            {
                Assert.True(DevConsoleEvalScreener.TryValidate(expression, out error),
                    expression + " -> " + error);
            }

            string[] rejected =
            {
                "",
                "   ",
                "1; 2",
                "new object()",
                "while (true) 1",
                "for (int i = 0; i < 3; i++) i",
                "x => x",
                "typeof(int)",
                "System.IO.File.ReadAllText(\"x\")",
                "File.ReadAllText(\"x\")",
                "Directory.Delete(\"x\")",
                "Process.Start(\"cmd\")",
                "Thread.Sleep(1)",
                "Task.Run(() => 1)",
                "Environment.Exit(0)",
                "Console.WriteLine(1)",
                "GetType()",
                "new object().GetType()",
                "$\"{1}\"",
                "@\"x\"",
                "1 /* comment */",
                "1 // comment",
                "global::System.Math.PI",
                "\\u0046ile.ReadAllText(\"x\")",
                "\"unterminated",
                "'x",
                "1\n+ 2",
                "1\u00a0+ 2"
            };
            foreach (string expression in rejected)
            {
                Assert.False(DevConsoleEvalScreener.TryValidate(expression, out error),
                    "must be rejected: " + expression);
                Assert.False(string.IsNullOrEmpty(error));
            }

            string tooLong = new string('1', DevConsoleEvalScreener.MaxExpressionLength + 1);
            Assert.False(DevConsoleEvalScreener.TryValidate(tooLong, out error));
            Assert.Contains("too long", error);
        }

        [Fact]
        public void EvalCompilerRunsSnippetOutOfProcessAndReportsCompileErrors()
        {
            string error;
            long elapsed;
            MethodInfo entry;
            Assert.False(DevConsoleEvalCompiler.Compile("new object()", out entry, out error, out elapsed));
            Assert.Contains("eval rejected", error);

            if (SourceCompiler.LocateToolchain() == null)
                return; // no Roslyn on this machine: only the screen path is testable

            Assert.True(DevConsoleEvalCompiler.Compile("1 + 2 * 3", out entry, out error, out elapsed),
                error ?? "compile failed");
            Assert.NotNull(entry);
            string text;
            long runMs;
            Assert.True(DevConsoleEvalRunner.TryExecute(entry, out text, out error, out runMs), error);
            Assert.Equal("= 7", text);

            Assert.True(DevConsoleEvalCompiler.Compile("\"hola\".ToUpper()", out entry, out error, out elapsed),
                error ?? "compile failed");
            Assert.True(DevConsoleEvalRunner.TryExecute(entry, out text, out error, out runMs), error);
            Assert.Equal("= HOLA", text);

            Assert.True(DevConsoleEvalCompiler.Compile("null", out entry, out error, out elapsed),
                error ?? "compile failed");
            Assert.True(DevConsoleEvalRunner.TryExecute(entry, out text, out error, out runMs), error);
            Assert.Equal("= null", text);

            // The SDK and gameplay namespaces are in scope for the snippet.
            Assert.True(DevConsoleEvalCompiler.Compile("Player.Local.Health", out entry, out error, out elapsed),
                error ?? "compile failed");
            Assert.NotNull(entry);
            Assert.True(DevConsoleEvalCompiler.Compile("Math.Round(2.5)", out entry, out error, out elapsed),
                error ?? "compile failed");
            Assert.True(DevConsoleEvalRunner.TryExecute(entry, out text, out error, out runMs), error);
            Assert.Equal("= 2", text);

            // Compiler diagnostics come back through the command error, remapped to the
            // expression's own line 1 (the wrapper template is not exposed).
            Assert.False(DevConsoleEvalCompiler.Compile("Player.Local.", out entry, out error, out elapsed));
            Assert.Contains("eval compile failed", error);
            Assert.Contains("CS", error);
            Assert.Contains("eval(1,", error);

            // Runtime exceptions become command errors instead of escaping the host.
            Assert.True(DevConsoleEvalCompiler.Compile("((string)null).Length", out entry, out error, out elapsed),
                error ?? "compile failed");
            Assert.False(DevConsoleEvalRunner.TryExecute(entry, out text, out error, out runMs));
            Assert.Contains("NullReferenceException", error);
        }

        [Fact]
        public void EvalHostEnforcesOptInConfirmationAndExpressionScreen()
        {
            string pipe = UniquePipe("eval");
            var options = NewOptions(pipe);
            options.CollectState = false;
            var host = new DevConsoleHost(options);
            host.Start();
            try
            {
                host.Queue.TryEnqueueCommand(new DevConsoleCommandRequest
                {
                    Id = "e-off",
                    Name = "eval",
                    Args = new[] { "1 + 1" },
                    Confirmed = true,
                    EnqueuedTicks = NowTicks()
                });
                host.DrainOneCommand();
                DevConsoleCommandResponse[] results = host.Queue.DrainResults();
                Assert.Single(results);
                Assert.False(results[0].Ok);
                Assert.Contains("disabled (opt-in)", results[0].Error);
            }
            finally
            {
                host.Stop();
            }

            options.EvalEnabled = true;
            host = new DevConsoleHost(options);
            host.Start();
            try
            {
                host.Queue.TryEnqueueCommand(new DevConsoleCommandRequest
                {
                    Id = "e-unconfirmed",
                    Name = "eval",
                    Args = new[] { "1 + 1" },
                    Confirmed = false,
                    EnqueuedTicks = NowTicks()
                });
                host.DrainOneCommand();
                DevConsoleCommandResponse[] results = host.Queue.DrainResults();
                Assert.Single(results);
                Assert.False(results[0].Ok);
                Assert.Contains("requires confirmed=true", results[0].Error);

                host.Queue.TryEnqueueCommand(new DevConsoleCommandRequest
                {
                    Id = "e-screen",
                    Name = "eval",
                    Args = new[] { "new", "object()" },
                    Confirmed = true,
                    EnqueuedTicks = NowTicks()
                });
                host.DrainOneCommand();
                results = host.Queue.DrainResults();
                Assert.Single(results);
                Assert.False(results[0].Ok);
                Assert.Contains("eval rejected", results[0].Error);

                // Outside the game Game.IsPlaying is false: a valid snippet stays rejected
                // until a game is actually running. No compile thread is started.
                host.Queue.TryEnqueueCommand(new DevConsoleCommandRequest
                {
                    Id = "e-playing",
                    Name = "eval",
                    Args = new[] { "1 + 1" },
                    Confirmed = true,
                    EnqueuedTicks = NowTicks()
                });
                host.DrainOneCommand();
                results = host.Queue.DrainResults();
                Assert.Single(results);
                Assert.False(results[0].Ok);
                Assert.Contains("needs a game in progress", results[0].Error);
            }
            finally
            {
                host.Stop();
            }

            string hello = DevConsoleProtocol.EncodeHello("s1", 1, "1.6.0", "VC 1.0 EN",
                "2026-12-17T10:00:00.000Z", 4, 512, @"C:\logs", true);
            Assert.Contains("\"capabilities\":[\"log\",\"state\",\"event\",\"metric\",\"command\",\"eval\"]", hello);
            Assert.Contains("\"logDir\":\"C:\\\\logs\"", hello);
        }

        private static long NowTicks()
        {
            return Stopwatch.GetTimestamp();
        }

        [Fact]
        public void PanelRegistryValidatesSnapshotsAndStateEncodesPanels()
        {
            DevConsolePanelRegistry.Clear();
            try
            {
                Assert.True(DevConsole.RegisterPanel("probe", "status", "Probe Panel",
                    delegate { return "line one\nline two"; }));
                Assert.False(DevConsole.RegisterPanel("probe", "status", "Duplicate",
                    delegate { return "x"; }));
                Assert.False(DevConsole.RegisterPanel("bad name", "x", "Title", delegate { return ""; }));
                Assert.False(DevConsole.RegisterPanel("probe", "no-content", "Title", null));
                Assert.True(DevConsole.RegisterPanel("probe", "boom", "Boom",
                    delegate { throw new InvalidOperationException("kaboom"); }));
                Assert.True(DevConsole.RegisterPanel(null, "long", null, delegate
                {
                    var sb = new StringBuilder();
                    for (int i = 1; i <= DevConsolePanelRegistry.MaxLines + 5; i++)
                    {
                        if (i > 1) sb.Append('\n');
                        sb.Append("line ").Append(i);
                    }
                    return sb.ToString();
                }));

                DevConsolePanelState[] panels = DevConsolePanelRegistry.Snapshot();
                Assert.Equal(3, panels.Length);
                Assert.Equal(new[] { "long", "probe.boom", "probe.status" },
                    panels.Select(p => p.Id).ToArray());

                DevConsolePanelState status = panels.First(p => p.Id == "probe.status");
                Assert.Equal("Probe Panel", status.Title);
                Assert.Equal(new[] { "line one", "line two" }, status.Lines);

                DevConsolePanelState boom = panels.First(p => p.Id == "probe.boom");
                Assert.StartsWith("panel error: kaboom", boom.Lines[0]);

                DevConsolePanelState longPanel = panels.First(p => p.Id == "long");
                Assert.Equal("long", longPanel.Title);
                Assert.Equal(DevConsolePanelRegistry.MaxLines, longPanel.Lines.Length);
                Assert.StartsWith("... (", longPanel.Lines[DevConsolePanelRegistry.MaxLines - 1]);

                string state = DevConsoleProtocol.EncodeState(9, new DevConsoleStateSnapshot
                {
                    GameState = "Running",
                    Panels = panels,
                    Plugins = new DevConsolePluginState[0]
                });
                Assert.Contains("\"panels\":[{\"id\":\"long\",\"title\":\"long\",\"lines\":[\"line 1\",\"line 2\"", state);
                Assert.Contains("{\"id\":\"probe.status\",\"title\":\"Probe Panel\",\"lines\":[\"line one\",\"line two\"]}", state);

                string empty = DevConsoleProtocol.EncodeState(10, new DevConsoleStateSnapshot());
                Assert.Contains("\"panels\":[]", empty);
            }
            finally
            {
                DevConsolePanelRegistry.Clear();
            }
        }

        [Fact]
        public void ArtifactRegistryPublishesLatestBoundedPathsAndStateEncodesThem()
        {
            DevConsoleArtifactRegistry.Clear();
            try
            {
                Assert.True(DevConsole.PublishArtifact("probe", "shot", "screenshot", "Beach <1>",
                    @"C:\shots\beach.png"));
                Assert.True(DevConsole.PublishArtifact("probe", "shot", "screenshot", "Beach <2>",
                    @"C:\shots\beach2.png"));
                Assert.False(DevConsole.PublishArtifact("probe", "rel", "file", "Rel", @"relative\a.txt"));
                Assert.False(DevConsole.PublishArtifact("probe", "bad", "bad kind", "x", @"C:\a.txt"));
                Assert.False(DevConsole.PublishArtifact("probe", "empty", "file", "x", ""));
                Assert.False(DevConsole.PublishArtifact("probe", "newline", "file", "x", "C:\\a\nb"));
                Assert.True(DevConsole.PublishArtifact(null, "file1", "file", "Context",
                    @"C:\logs\context.txt"));

                DevConsoleArtifactState[] artifacts = DevConsoleArtifactRegistry.Snapshot();
                Assert.Equal(2, artifacts.Length);
                Assert.Equal("file1", artifacts[0].Id);
                Assert.Equal("file", artifacts[0].Kind);
                Assert.Equal("Context", artifacts[0].Label);
                Assert.Equal(@"C:\logs\context.txt", artifacts[0].Path);
                Assert.Equal("probe.shot", artifacts[1].Id);
                Assert.Equal("screenshot", artifacts[1].Kind);
                Assert.Equal("Beach <2>", artifacts[1].Label);
                Assert.Equal(@"C:\shots\beach2.png", artifacts[1].Path);

                string state = DevConsoleProtocol.EncodeState(11, new DevConsoleStateSnapshot
                {
                    GameState = "Running",
                    Plugins = new DevConsolePluginState[0],
                    Artifacts = artifacts
                });
                Assert.Contains("\"artifacts\":[{\"id\":\"file1\",\"kind\":\"file\",\"label\":\"Context\"", state);
                Assert.Contains("{\"id\":\"probe.shot\",\"kind\":\"screenshot\",\"label\":\"Beach <2>\",\"path\":", state);
                Assert.Contains("\"artifacts\":[]", DevConsoleProtocol.EncodeState(12, new DevConsoleStateSnapshot()));

                string hello = DevConsoleProtocol.EncodeHello("s1", 1, "1.6.0", "VC 1.0 EN",
                    "2026-12-16T10:00:00.000Z", 4, 512, @"C:\game\GTABridge\logs");
                Assert.Contains("\"logDir\":\"", hello);
                Assert.Contains("GTABridge", hello);
            }
            finally
            {
                DevConsoleArtifactRegistry.Clear();
            }
        }

        [Fact]
        public void HostNormalizesWindowsPipePathWithoutLosingProtocolPrefix()
        {
            string full = DevConsoleProtocol.PipeNameFor(Process.GetCurrentProcess().Id);
            var host = new DevConsoleHost(NewOptions(full));
            Assert.Equal(full.Substring(@"\\.\pipe\".Length), host.PipeName);
            Assert.StartsWith(DevConsoleProtocol.PipePrefix, @"\\.\pipe\" + host.PipeName);
            Assert.Equal(full, @"\\.\pipe\" + host.PipeName);
        }

        [Fact]
        public void PipeHostStreamsHelloLogEventMetricStateAndCommands()
        {
            DevConsoleCommandRegistry.Clear();
            DevConsoleCommandRegistry.EnsureBuiltins();
            string pipe = UniquePipe("e2e");
            var host = new DevConsoleHost(NewOptions(pipe));
            string error;
            DevConsoleCommandRegistry.Register(new DevConsoleCommandDefinition
            {
                Scope = "test",
                Name = "echo",
                Summary = "Echo args",
                Handler = delegate(string[] args) { return "echo:" + string.Join(",", args); }
            }, out error);
            DevConsoleCommandRegistry.Register(new DevConsoleCommandDefinition
            {
                Scope = "test",
                Name = "fail",
                Summary = "Fail",
                Handler = delegate(string[] args) { throw new ApplicationException("kaboom"); }
            }, out error);

            host.Start();
            try
            {
                using (var client = new NamedPipeClientStream(".", pipe, PipeDirection.InOut, PipeOptions.Asynchronous))
                {
                    client.Connect(3000);
                    using (var pump = NewPump(client))
                    {
                        var writer = new StreamWriter(client, new UTF8Encoding(false), 4096, true)
                        {
                            AutoFlush = true,
                            NewLine = "\n"
                        };

                        string hello;
                        Assert.True(pump.TryRead(2000, out hello), "hello received");
                        Assert.Contains("\"type\":\"hello\"", hello);
                        Assert.Contains("\"protocol\":1", hello);
                        Assert.Contains("\"sessionId\":\"test-session\"", hello);
                        Assert.Contains("\"stateHz\":0", hello);

                        host.OnLog(LogLevel.Warn, "14:32:10.120", "Demo", "pipe-log-line");
                        host.OnEvent("missionStart", "GTABridge", null);
                        host.PublishMetric("mymod/active", 3, "peds");
                        host.Queue.UpdateState(new DevConsoleStateSnapshot
                        {
                            GameState = "Running",
                            UptimeMs = 1234,
                            Plugins = new DevConsolePluginState[0]
                        });

                        string logLine;
                        Assert.True(pump.TryReadUntil(l => l.Contains("pipe-log-line"), 3000, out logLine));
                        Assert.Contains("\"level\":\"Warn\"", logLine);
                        Assert.Contains("\"source\":\"Demo\"", logLine);

                        string eventLine;
                        Assert.True(pump.TryReadUntil(l => l.Contains("\"type\":\"event\""), 3000, out eventLine));
                        Assert.Contains("\"kind\":\"missionStart\"", eventLine);

                        string metricLine = null;
                        string stateLine = null;
                        var stateWatch = Stopwatch.StartNew();
                        while (stateWatch.ElapsedMilliseconds < 3000 && (metricLine == null || stateLine == null))
                        {
                            string line;
                            if (!pump.TryRead(250, out line))
                                continue;
                            if (line.Contains("\"type\":\"metric\"")) metricLine = line;
                            if (line.Contains("\"type\":\"state\"")) stateLine = line;
                        }
                        Assert.NotNull(metricLine);
                        Assert.Contains("\"scope\":\"mymod\"", metricLine);
                        Assert.Contains("\"key\":\"active\"", metricLine);
                        Assert.Contains("\"value\":3", metricLine);
                        Assert.NotNull(stateLine);
                        Assert.Contains("\"gameState\":\"Running\"", stateLine);

                        writer.WriteLine("{\"type\":\"command\",\"id\":\"c-echo\",\"name\":\"test.echo\",\"args\":[\"x\",\"y\"]}");
                        string echoResult = null;
                        var watch = Stopwatch.StartNew();
                        while (watch.ElapsedMilliseconds < 3000 && echoResult == null)
                        {
                            host.DrainOneCommand();
                            string line;
                            if (pump.TryRead(50, out line) && line.Contains("c-echo"))
                                echoResult = line;
                        }
                        Assert.NotNull(echoResult);
                        Assert.Contains("\"ok\":true", echoResult);
                        Assert.Contains("\"lines\":[\"echo:x,y\"]", echoResult);

                        writer.WriteLine("{\"type\":\"command\",\"id\":\"c-fail\",\"name\":\"test.fail\",\"args\":[]}");
                        string failResult = null;
                        watch.Restart();
                        while (watch.ElapsedMilliseconds < 3000 && failResult == null)
                        {
                            host.DrainOneCommand();
                            string line;
                            if (pump.TryRead(50, out line) && line.Contains("c-fail"))
                                failResult = line;
                        }
                        Assert.NotNull(failResult);
                        Assert.Contains("\"ok\":false", failResult);
                        Assert.Contains("ApplicationException: kaboom", failResult);

                        writer.WriteLine("{\"type\":\"ping\",\"id\":\"p1\"}");
                        string pong;
                        Assert.True(pump.TryReadUntil(l => l.Contains("\"type\":\"pong\""), 3000, out pong));
                        Assert.Contains("\"id\":\"p1\"", pong);
                    }
                }

                // Disconnect closes only that client; the host accepts a reconnect and replays.
                Thread.Sleep(150);
                using (var client2 = new NamedPipeClientStream(".", pipe, PipeDirection.InOut, PipeOptions.Asynchronous))
                {
                    client2.Connect(3000);
                    using (var pump2 = NewPump(client2))
                    {
                        string hello2;
                        Assert.True(pump2.TryRead(2000, out hello2));
                        Assert.Contains("\"type\":\"hello\"", hello2);
                        string replay;
                        Assert.True(pump2.TryReadUntil(l => l.Contains("pipe-log-line"), 3000, out replay));
                    }
                }
            }
            finally
            {
                host.Stop();
                DevConsoleCommandRegistry.Clear();
                DevConsoleCommandRegistry.EnsureBuiltins();
            }
        }

        [Fact]
        public void HostEnqueueNeverBlocksWithoutReaderAndTimeoutConvertsToError()
        {
            string pipe = UniquePipe("noreader");
            var options = NewOptions(pipe);
            options.CollectState = false;
            options.QueueCapacity = 32;
            options.CommandTimeoutMs = 20;
            var host = new DevConsoleHost(options);
            host.Start();
            try
            {
                var watch = Stopwatch.StartNew();
                for (int i = 0; i < 5000; i++)
                    host.OnLog(LogLevel.Info, "t", "s", "line-" + i);
                watch.Stop();

                Assert.True(watch.ElapsedMilliseconds < 1000, "enqueue must not wait for a client");
                Assert.True(host.Queue.DroppedTotal > 0, "full ring counts dropped lines");

                // Timeout: the queued request is older than the configured timeout, so the
                // game-thread drain converts it into an ok:false response.
                host.Queue.TryEnqueueCommand(new DevConsoleCommandRequest
                {
                    Id = "old",
                    Name = "ping",
                    Args = new string[0],
                    Confirmed = false,
                    EnqueuedTicks = Stopwatch.GetTimestamp() - Stopwatch.Frequency * 5
                });
                host.DrainOneCommand();
                DevConsoleCommandResponse[] results = host.Queue.DrainResults();
                Assert.Single(results);
                Assert.False(results[0].Ok);
                Assert.Contains("timed out", results[0].Error);
                Assert.Equal("old", results[0].Id);
            }
            finally
            {
                host.Stop();
            }
        }

        [Fact]
        public void DiagnosticsMirrorsPlainLogToHostRingWithoutAnsi()
        {
            string dir = TestSupport.NewTempDirectory("devconsole-logs");
            string pipe = UniquePipe("diag");
            var previousHost = DevConsoleRuntime.Active;
            try
            {
                DevConsoleRuntime.Stop();
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir, "GTABRIDGE_CONSOLE_HOST", "internal"))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();
                    DevConsoleRuntime.Start(dir);
                    Assert.NotNull(DevConsoleRuntime.Active);

                    Diagnostics.Info("devconsole-mirror-line");
                    Diagnostics.Warn("devconsole-mirror-warn");
                    Diagnostics.Flush();

                    string text = TestSupport.ReadShared(Diagnostics.LogFile);
                    Assert.DoesNotContain("\u001b", text);
                    Assert.Contains("INFO  devconsole-mirror-line", text);
                    Assert.Contains("WARN  devconsole-mirror-warn", text);

                    DevConsoleHost host = DevConsoleRuntime.Active;
                    long cursor;
                    DevConsoleRingItem[] items = host.Queue.SnapshotForConnect(out cursor);
                    bool sawInfo = false;
                    bool sawHostStart = false;
                    foreach (DevConsoleRingItem item in items)
                    {
                        if (item.Kind == DevConsoleRingKind.Log && item.Message == "devconsole-mirror-line")
                        {
                            sawInfo = true;
                            Assert.Equal(LogLevel.Info, item.Level);
                        }
                        if (item.Kind == DevConsoleRingKind.Log && item.Message.StartsWith("[DevConsole] host started"))
                            sawHostStart = true;
                    }
                    Assert.True(sawInfo, "Diagnostics.Info reaches the DevConsole ring");
                    Assert.True(sawHostStart, "host start is logged as plain text");
                }
            }
            finally
            {
                DevConsoleRuntime.Stop();
                if (previousHost != null)
                { /* tests run sequentially; the previous host belongs to another test only */ }
                TestSupport.ResetDiagnostics();
            }
        }

        [Fact]
        public void ConsoleHostOffDisablesTheHostAndInternalKeepsFallback()
        {
            string dir = TestSupport.NewTempDirectory("devconsole-mode");
            try
            {
                DevConsoleRuntime.Stop();
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir, "GTABRIDGE_CONSOLE_HOST", "off"))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();
                    DevConsoleRuntime.Start(dir);
                    Assert.Null(DevConsoleRuntime.Active);
                }

                DevConsoleRuntime.Stop();
                using (new TestSupport.EnvScope("GTABRIDGE_LOGDIR", dir, "GTABRIDGE_CONSOLE_HOST", "internal"))
                {
                    TestSupport.ResetDiagnostics();
                    Diagnostics.Init();
                    DevConsoleRuntime.Start(dir);
                    Assert.NotNull(DevConsoleRuntime.Active);
                    Assert.Equal("internal", DevConsoleRuntime.Mode);
                    Diagnostics.Info("internal-mode-still-plain");
                    Diagnostics.Flush();
                    string text = TestSupport.ReadShared(Diagnostics.LogFile);
                    Assert.DoesNotContain("\u001b", text);
                    Assert.Contains("internal-mode-still-plain", text);
                }
            }
            finally
            {
                DevConsoleRuntime.Stop();
                TestSupport.ResetDiagnostics();
                DevConsoleCommandRegistry.Clear();
                DevConsoleCommandRegistry.EnsureBuiltins();
            }
        }

        private const string RemoteTestToken = "0123456789abcdef0123456789ABCDEF";

        private static DevConsoleRemoteConfig NewRemoteConfig(string policy, string token = RemoteTestToken)
        {
            string warning;
            DevConsoleRemoteConfig config = DevConsoleRemote.Build("127.0.0.1:0", token, policy,
                out warning);
            Assert.NotNull(config);
            Assert.Null(warning);
            return config;
        }

        [Fact]
        public void RemoteProtocolHelloPolicyAndAuthLinesMatchContract()
        {
            string remoteObserve = DevConsoleProtocol.EncodeHello("s1", 1, "1.6.0", "VC 1.0 EN",
                "2026-12-17T10:00:00.000Z", 4, 512, @"C:\logs", true,
                DevConsoleProtocol.TransportTls, "observe");
            Assert.Contains("\"transport\":\"tls\"", remoteObserve);
            Assert.Contains("\"remotePolicy\":\"observe\"", remoteObserve);
            Assert.DoesNotContain("\"eval\"", remoteObserve);

            string remoteControl = DevConsoleProtocol.EncodeHello("s1", 1, "1.6.0", "VC 1.0 EN",
                "2026-12-17T10:00:00.000Z", 4, 512, null, true,
                DevConsoleProtocol.TransportTls, "control");
            Assert.Contains("\"remotePolicy\":\"control\"", remoteControl);
            Assert.DoesNotContain("\"eval\"", remoteControl);

            string remoteFull = DevConsoleProtocol.EncodeHello("s1", 1, "1.6.0", "VC 1.0 EN",
                "2026-12-17T10:00:00.000Z", 4, 512, null, true,
                DevConsoleProtocol.TransportTls, "full");
            Assert.Contains("\"remotePolicy\":\"full\"", remoteFull);
            Assert.Contains("\"capabilities\":[\"log\",\"state\",\"event\",\"metric\",\"command\",\"eval\"]",
                remoteFull);

            string remoteFullNoOptIn = DevConsoleProtocol.EncodeHello("s1", 1, "1.6.0", "VC 1.0 EN",
                "2026-12-17T10:00:00.000Z", 4, 512, null, false,
                DevConsoleProtocol.TransportTls, "full");
            Assert.DoesNotContain("\"eval\"", remoteFullNoOptIn);

            string local = DevConsoleProtocol.EncodeHello("s1", 1, "1.6.0", "VC 1.0 EN",
                "2026-12-17T10:00:00.000Z", 4, 512, null, true);
            Assert.Contains("\"transport\":\"pipe\"", local);
            Assert.Contains("\"eval\"", local);

            string authLine = DevConsoleProtocol.EncodeAuth(RemoteTestToken);
            Assert.Equal("{\"type\":\"auth\",\"protocol\":1,\"token\":\"" + RemoteTestToken + "\"}", authLine);
            int protocol;
            string token;
            string error;
            Assert.True(DevConsoleProtocol.TryDecodeAuthLine(authLine, out protocol, out token, out error));
            Assert.Equal(1, protocol);
            Assert.Equal(RemoteTestToken, token);

            Assert.False(DevConsoleProtocol.TryDecodeAuthLine("not json", out protocol, out token, out error));
            Assert.False(DevConsoleProtocol.TryDecodeAuthLine(
                "{\"type\":\"command\",\"protocol\":1,\"token\":\"x\"}", out protocol, out token, out error));
            Assert.False(DevConsoleProtocol.TryDecodeAuthLine(
                "{\"type\":\"auth\",\"protocol\":1}", out protocol, out token, out error));
            Assert.False(DevConsoleProtocol.TryDecodeAuthLine(
                "{\"type\":\"auth\",\"protocol\":1,\"token\":\"" + new string('x', 513) + "\"}",
                out protocol, out token, out error));
            Assert.False(DevConsoleProtocol.TryDecodeAuthLine(
                "{\"type\":\"auth\",\"protocol\":1,\"token\":\"" + new string('x', 8192) + "\"}",
                out protocol, out token, out error));

            Assert.Equal("{\"type\":\"authOk\",\"protocol\":1}", DevConsoleProtocol.EncodeAuthOk());
            Assert.Equal("{\"type\":\"authFail\",\"error\":\"authentication failed\"}",
                DevConsoleProtocol.EncodeAuthFail());
        }

        [Fact]
        public void RemoteConfigParsesListenTokenPolicyAndFailsClosed()
        {
            IPAddress address;
            int port;
            string error;
            Assert.True(DevConsoleRemote.TryParseListen("127.0.0.1:47123", out address, out port, out error));
            Assert.Equal(IPAddress.Loopback, address);
            Assert.Equal(47123, port);
            Assert.True(DevConsoleRemote.TryParseListen("[::1]:0", out address, out port, out error));
            Assert.Equal(IPAddress.IPv6Loopback, address);
            Assert.Equal(0, port);
            Assert.False(DevConsoleRemote.TryParseListen("127.0.0.1", out address, out port, out error));
            Assert.False(DevConsoleRemote.TryParseListen("127.0.0.1:99999", out address, out port, out error));
            Assert.False(DevConsoleRemote.TryParseListen("::1:47123", out address, out port, out error));
            Assert.False(DevConsoleRemote.TryParseListen("localhost:47123", out address, out port, out error));
            Assert.False(DevConsoleRemote.TryParseListen(":47123", out address, out port, out error));

            string warning;
            DevConsoleRemotePolicy policy;
            Assert.True(DevConsoleRemote.TryParsePolicy("", out policy));
            Assert.Equal(DevConsoleRemotePolicy.Observe, policy);
            Assert.True(DevConsoleRemote.TryParsePolicy("CONTROL", out policy));
            Assert.Equal(DevConsoleRemotePolicy.Control, policy);
            Assert.True(DevConsoleRemote.TryParsePolicy("full", out policy));
            Assert.Equal(DevConsoleRemotePolicy.Full, policy);
            Assert.False(DevConsoleRemote.TryParsePolicy("bogus", out policy));
            Assert.Equal(DevConsoleRemotePolicy.Observe, policy);

            Assert.Null(DevConsoleRemote.Build("127.0.0.1:47123", null, "observe", out warning));
            Assert.Contains("disabled", warning);
            Assert.Null(DevConsoleRemote.Build("127.0.0.1:47123", "short", "observe", out warning));
            Assert.Contains("token", warning);
            Assert.Null(DevConsoleRemote.Build("bad", RemoteTestToken, "observe", out warning));
            Assert.Contains("LISTEN", warning);

            DevConsoleRemoteConfig config = DevConsoleRemote.Build(" 127.0.0.1:47123 ",
                "  " + RemoteTestToken + "  ", "FULL", out warning);
            Assert.NotNull(config);
            Assert.Null(warning);
            Assert.True(config.IsEnabled);
            Assert.Equal(DevConsoleRemotePolicy.Full, config.Policy);
            Assert.Equal(32, config.TokenHash.Length);
            Assert.True(DevConsoleRemote.TokenMatches(config.TokenHash, RemoteTestToken));
            Assert.False(DevConsoleRemote.TokenMatches(config.TokenHash, RemoteTestToken + "x"));
            Assert.False(DevConsoleRemote.TokenMatches(config.TokenHash, "short"));

            Assert.NotNull(DevConsoleRemote.Build("127.0.0.1:47123", RemoteTestToken, "weird", out warning));
            Assert.Contains("unknown", warning);

            // Environment parsing: unset listen = no listener; token file first line; token env wins.
            string file = Path.Combine(TestSupport.NewTempDirectory("devconsole-token"),
                "token.txt");
            try
            {
                File.WriteAllText(file, "  " + RemoteTestToken + "  \r\nsecond line ignored");
                var env = new Dictionary<string, string>
                {
                    { DevConsoleRemote.ListenVariable, "127.0.0.1:47124" },
                    { DevConsoleRemote.TokenFileVariable, file },
                    { DevConsoleRemote.PolicyVariable, "control" }
                };
                config = DevConsoleRemote.FromEnvironment(name =>
                {
                    string value;
                    return env.TryGetValue(name, out value) ? value : null;
                }, out warning);
                Assert.NotNull(config);
                Assert.Null(warning);
                Assert.Equal(47124, config.Port);
                Assert.Equal(DevConsoleRemotePolicy.Control, config.Policy);
                Assert.True(DevConsoleRemote.TokenMatches(config.TokenHash, RemoteTestToken));

                env[DevConsoleRemote.ListenVariable] = "";
                Assert.Null(DevConsoleRemote.FromEnvironment(name =>
                {
                    string value;
                    return env.TryGetValue(name, out value) ? value : null;
                }, out warning));
                Assert.Null(warning);

                env[DevConsoleRemote.ListenVariable] = "127.0.0.1:47124";
                env[DevConsoleRemote.TokenFileVariable] = file + ".missing";
                Assert.Null(DevConsoleRemote.FromEnvironment(name =>
                {
                    string value;
                    return env.TryGetValue(name, out value) ? value : null;
                }, out warning));
                Assert.Contains("token file", warning);
                Assert.DoesNotContain(file, warning);

                env[DevConsoleRemote.TokenVariable] = RemoteTestToken;
                config = DevConsoleRemote.FromEnvironment(name =>
                {
                    string value;
                    return env.TryGetValue(name, out value) ? value : null;
                }, out warning);
                Assert.NotNull(config);
                Assert.Null(warning);
            }
            finally
            {
                try { if (Directory.Exists(Path.GetDirectoryName(file))) Directory.Delete(Path.GetDirectoryName(file), true); } catch { }
            }
        }

        [Fact]
        public void RemoteCertificateIsEphemeralAndPinsSha256Fingerprint()
        {
            X509Certificate2 certificate;
            string fingerprint;
            string error;
            Assert.True(DevConsoleRemote.TryCreateCertificate("test-session", out certificate,
                out fingerprint, out error), error);
            try
            {
                Assert.True(certificate.HasPrivateKey);
                Assert.Matches("^[0-9a-f]{64}$", fingerprint);
                Assert.Equal(fingerprint, DevConsoleRemote.ComputeFingerprint(certificate));
            }
            finally
            {
                certificate.Dispose();
            }

            X509Certificate2 second;
            string secondFingerprint;
            Assert.True(DevConsoleRemote.TryCreateCertificate("test-session", out second,
                out secondFingerprint, out error), error);
            try
            {
                Assert.NotEqual(fingerprint, secondFingerprint);
            }
            finally
            {
                second.Dispose();
            }
        }

        [Fact]
        public void RemoteCommandPolicyMatrixIsEnforcedByHost()
        {
            DevConsoleCommandRegistry.Clear();
            DevConsoleCommandRegistry.EnsureBuiltins();
            string error;
            Assert.True(DevConsoleCommandRegistry.Register(new DevConsoleCommandDefinition
            {
                Scope = "probe",
                Name = "mutate",
                Summary = "Mutation probe",
                Mutation = true,
                Handler = delegate(string[] args) { return "mutated"; }
            }, out error), error);

            Assert.Null(DevConsoleRemote.CheckCommandPolicy(DevConsoleRemotePolicy.Observe, "ping"));
            Assert.Null(DevConsoleRemote.CheckCommandPolicy(DevConsoleRemotePolicy.Observe, "player"));
            Assert.NotNull(DevConsoleRemote.CheckCommandPolicy(DevConsoleRemotePolicy.Observe, "probe.mutate"));

            string denial = DevConsoleRemote.CheckCommandPolicy(DevConsoleRemotePolicy.Observe, "probe.mutate");
            Assert.NotNull(denial);
            Assert.Contains("remote policy 'observe' does not allow mutating command 'probe.mutate'", denial);
            Assert.Contains("mutating command", DevConsoleRemote.CheckCommandPolicy(
                DevConsoleRemotePolicy.Observe, "tp"));
            Assert.Contains("host-write command 'snapshot'", DevConsoleRemote.CheckCommandPolicy(
                DevConsoleRemotePolicy.Observe, "snapshot"));
            Assert.Contains("does not allow 'eval'", DevConsoleRemote.CheckCommandPolicy(
                DevConsoleRemotePolicy.Observe, "eval"));

            Assert.Null(DevConsoleRemote.CheckCommandPolicy(DevConsoleRemotePolicy.Control, "probe.mutate"));
            Assert.Null(DevConsoleRemote.CheckCommandPolicy(DevConsoleRemotePolicy.Control, "snapshot"));
            Assert.Contains("does not allow 'eval'", DevConsoleRemote.CheckCommandPolicy(
                DevConsoleRemotePolicy.Control, "eval"));
            Assert.Null(DevConsoleRemote.CheckCommandPolicy(DevConsoleRemotePolicy.Full, "eval"));

            string pipe = UniquePipe("remote-policy");
            var options = NewOptions(pipe);
            options.CollectState = false;
            options.EvalEnabled = true;
            var host = new DevConsoleHost(options);
            host.Start();
            try
            {
                host.Queue.TryEnqueueCommand(new DevConsoleCommandRequest
                {
                    Id = "r-mut",
                    Name = "probe.mutate",
                    Args = new string[0],
                    Confirmed = true,
                    EnqueuedTicks = NowTicks(),
                    IsRemote = true,
                    RemotePolicy = DevConsoleRemotePolicy.Observe
                });
                host.DrainOneCommand();
                DevConsoleCommandResponse[] results = host.Queue.DrainResults();
                Assert.Single(results);
                Assert.False(results[0].Ok);
                Assert.Contains("remote policy 'observe' does not allow mutating command 'probe.mutate'",
                    results[0].Error);

                host.Queue.TryEnqueueCommand(new DevConsoleCommandRequest
                {
                    Id = "r-snap",
                    Name = "snapshot",
                    Args = new string[] { "x.txt" },
                    Confirmed = false,
                    EnqueuedTicks = NowTicks(),
                    IsRemote = true,
                    RemotePolicy = DevConsoleRemotePolicy.Observe
                });
                host.DrainOneCommand();
                results = host.Queue.DrainResults();
                Assert.Single(results);
                Assert.Contains("host-write command 'snapshot'", results[0].Error);

                host.Queue.TryEnqueueCommand(new DevConsoleCommandRequest
                {
                    Id = "r-eval-observe",
                    Name = "eval",
                    Args = new[] { "1 + 1" },
                    Confirmed = true,
                    EnqueuedTicks = NowTicks(),
                    IsRemote = true,
                    RemotePolicy = DevConsoleRemotePolicy.Observe
                });
                host.DrainOneCommand();
                results = host.Queue.DrainResults();
                Assert.Single(results);
                Assert.Contains("does not allow 'eval'", results[0].Error);

                host.Queue.TryEnqueueCommand(new DevConsoleCommandRequest
                {
                    Id = "r-eval-control",
                    Name = "eval",
                    Args = new[] { "1 + 1" },
                    Confirmed = true,
                    EnqueuedTicks = NowTicks(),
                    IsRemote = true,
                    RemotePolicy = DevConsoleRemotePolicy.Control
                });
                host.DrainOneCommand();
                results = host.Queue.DrainResults();
                Assert.Single(results);
                Assert.Contains("does not allow 'eval'", results[0].Error);

                // Full reaches the normal eval handler, which then enforces the opt-in and the
                // running-game check (outside the game no compile thread starts).
                host.Queue.TryEnqueueCommand(new DevConsoleCommandRequest
                {
                    Id = "r-eval-full",
                    Name = "eval",
                    Args = new[] { "1 + 1" },
                    Confirmed = true,
                    EnqueuedTicks = NowTicks(),
                    IsRemote = true,
                    RemotePolicy = DevConsoleRemotePolicy.Full
                });
                host.DrainOneCommand();
                results = host.Queue.DrainResults();
                Assert.Single(results);
                Assert.Contains("needs a game in progress", results[0].Error);

                // Local requests remain unaffected by the remote policy.
                host.Queue.TryEnqueueCommand(new DevConsoleCommandRequest
                {
                    Id = "l-mut",
                    Name = "probe.mutate",
                    Args = new string[0],
                    Confirmed = true,
                    EnqueuedTicks = NowTicks()
                });
                host.DrainOneCommand();
                results = host.Queue.DrainResults();
                Assert.Single(results);
                Assert.False(results[0].Ok);
                Assert.Contains("needs a game in progress", results[0].Error);
                Assert.DoesNotContain("remote policy", results[0].Error);
            }
            finally
            {
                host.Stop();
                DevConsoleCommandRegistry.Clear();
                DevConsoleCommandRegistry.EnsureBuiltins();
            }
        }

        [Fact]
        public void EnvRedactsRemoteTokenAndShowsRemoteSwitches()
        {
            using (new TestSupport.EnvScope(
                DevConsoleRemote.TokenVariable, RemoteTestToken,
                DevConsoleRemote.TokenFileVariable, @"C:\secret\token.txt",
                DevConsoleRemote.ListenVariable, "127.0.0.1:47123",
                DevConsoleRemote.PolicyVariable, "control"))
            {
                var sb = new StringBuilder();
                DevConsoleBuiltins.AppendRemoteEnvironment(sb);
                string text = sb.ToString();
                Assert.DoesNotContain(RemoteTestToken, text);
                Assert.Contains(DevConsoleRemote.TokenVariable + "=<redacted>", text);
                Assert.Contains(DevConsoleRemote.TokenFileVariable + "=<redacted path>", text);
                Assert.Contains(DevConsoleRemote.ListenVariable + "=127.0.0.1:47123", text);
                Assert.Contains(DevConsoleRemote.PolicyVariable + "=control", text);
            }
        }

        private static void DrainPendingCommand(DevConsoleHost host)
        {
            var watch = Stopwatch.StartNew();
            while (watch.ElapsedMilliseconds < 2000)
            {
                if (host.Queue.PendingCommandCount > 0)
                {
                    host.DrainOneCommand();
                    return;
                }
                Thread.Sleep(10);
            }
            Assert.True(host.Queue.PendingCommandCount > 0, "command was not enqueued");
            host.DrainOneCommand();
        }

        private sealed class RemoteTestClient : IDisposable
        {
            public TcpClient Tcp;
            public SslStream Ssl;
            public StreamReader Reader;
            public StreamWriter Writer;
            public string AuthResponse;

            public static RemoteTestClient Connect(int port, string token, string fingerprint)
            {
                var client = new RemoteTestClient();
                try
                {
                    client.Tcp = new TcpClient();
                    client.Tcp.ReceiveTimeout = 4000;
                    client.Tcp.SendTimeout = 4000;
                    client.Tcp.Connect(IPAddress.Loopback, port);
                    client.Ssl = new SslStream(client.Tcp.GetStream(), false, delegate(
                        object sender, X509Certificate certificate, X509Chain chain,
                        SslPolicyErrors errors)
                    {
                        string actual = DevConsoleRemote.ComputeFingerprint(
                            new X509Certificate2(certificate));
                        return string.Equals(actual, fingerprint, StringComparison.Ordinal);
                    });
                    client.Ssl.AuthenticateAsClient("gtabridge", null, SslProtocols.Tls12, false);
                    client.Writer = new StreamWriter(client.Ssl, new UTF8Encoding(false), 4096, true)
                    {
                        AutoFlush = true,
                        NewLine = "\n"
                    };
                    client.Reader = new StreamReader(client.Ssl, new UTF8Encoding(false), false, 4096, true);
                    client.Writer.WriteLine(DevConsoleProtocol.EncodeAuth(token));
                    client.AuthResponse = client.Reader.ReadLine();
                    return client;
                }
                catch
                {
                    client.Dispose();
                    throw;
                }
            }

            public string ReadLine()
            {
                return Reader.ReadLine();
            }

            public string ReadUntil(string fragment, int timeoutMs)
            {
                var watch = Stopwatch.StartNew();
                while (watch.ElapsedMilliseconds < timeoutMs)
                {
                    string line;
                    try { line = Reader.ReadLine(); }
                    catch { return null; }
                    if (line != null && line.Contains(fragment))
                        return line;
                    if (line == null)
                        return null;
                }
                return null;
            }

            public void Dispose()
            {
                try { Reader?.Dispose(); } catch { }
                try { Writer?.Dispose(); } catch { }
                try { Ssl?.Dispose(); } catch { }
                try { Tcp?.Close(); } catch { }
            }
        }

        [Fact]
        public void RemoteListenerServesTlsAuthHelloPolicyAndRejectsBadToken()
        {
            DevConsoleCommandRegistry.Clear();
            DevConsoleCommandRegistry.EnsureBuiltins();
            string pipe = UniquePipe("remote-e2e");
            var options = NewOptions(pipe);
            options.CollectState = false;
            options.EvalEnabled = true;
            options.Remote = NewRemoteConfig("observe");
            options.Remote.Port = 0;
            var host = new DevConsoleHost(options);
            host.Start();
            try
            {
                Assert.True(host.RemoteEnabled);
                Assert.True(host.RemotePort > 0);
                Assert.Equal(64, host.RemoteFingerprint.Length);
                Assert.Equal(DevConsoleRemotePolicy.Observe, host.RemotePolicy);

                host.OnLog(LogLevel.Info, "t", "RemoteProbe", "remote-ring-line");

                using (var client = RemoteTestClient.Connect(host.RemotePort, RemoteTestToken,
                    host.RemoteFingerprint))
                {
                    Assert.Equal(DevConsoleProtocol.EncodeAuthOk(), client.AuthResponse);
                    string hello = client.ReadLine();
                    Assert.Contains("\"type\":\"hello\"", hello);
                    Assert.Contains("\"transport\":\"tls\"", hello);
                    Assert.Contains("\"remotePolicy\":\"observe\"", hello);
                    Assert.DoesNotContain("\"eval\"", hello);
                    string replay = client.ReadUntil("remote-ring-line", 3000);
                    Assert.NotNull(replay);

                    client.Writer.WriteLine("{\"type\":\"ping\",\"id\":\"p1\"}");
                    string pong = client.ReadUntil("\"type\":\"pong\"", 3000);
                    Assert.NotNull(pong);
                    Assert.Contains("\"id\":\"p1\"", pong);

                    client.Writer.WriteLine(
                        "{\"type\":\"command\",\"id\":\"c-ping\",\"name\":\"ping\",\"args\":[]}");
                    DrainPendingCommand(host);
                    string readResult = client.ReadUntil("c-ping", 3000);
                    Assert.NotNull(readResult);
                    Assert.Contains("\"ok\":true", readResult);

                    client.Writer.WriteLine(
                        "{\"type\":\"command\",\"id\":\"c-tp\",\"name\":\"tp\",\"args\":[\"1\",\"2\",\"3\"],\"confirmed\":true}");
                    DrainPendingCommand(host);
                    string mutResult = client.ReadUntil("c-tp", 3000);
                    Assert.NotNull(mutResult);
                    Assert.Contains("\"ok\":false", mutResult);
                    Assert.Contains("remote policy 'observe' does not allow mutating command 'tp'", mutResult);
                }

                // Bad token: identical authFail, no hello/log data, connection closed.
                using (var bad = RemoteTestClient.Connect(host.RemotePort, "wrong-token-1234567890",
                    host.RemoteFingerprint))
                {
                    Assert.Contains("authFail", bad.AuthResponse);
                    Assert.Equal("{\"type\":\"authFail\",\"error\":\"authentication failed\"}",
                        bad.AuthResponse);
                    string afterFail;
                    try { afterFail = bad.Reader.ReadLine(); }
                    catch { afterFail = null; }
                    Assert.Null(afterFail);
                }

                // Server is still alive and accepts a good connection after the failure.
                using (var again = RemoteTestClient.Connect(host.RemotePort, RemoteTestToken,
                    host.RemoteFingerprint))
                {
                    Assert.Contains("authOk", again.AuthResponse);
                    Assert.Contains("\"type\":\"hello\"", again.ReadLine());
                }
            }
            finally
            {
                host.Stop();
                DevConsoleCommandRegistry.Clear();
                DevConsoleCommandRegistry.EnsureBuiltins();
            }
        }

        [Fact]
        public void RemoteListenerRejectsWhileLocalPipeViewerIsConnected()
        {
            DevConsoleCommandRegistry.Clear();
            DevConsoleCommandRegistry.EnsureBuiltins();
            string pipe = UniquePipe("remote-slot");
            var options = NewOptions(pipe);
            options.CollectState = false;
            options.Remote = NewRemoteConfig("control");
            var host = new DevConsoleHost(options);
            host.Start();
            try
            {
                using (var local = new NamedPipeClientStream(".", pipe, PipeDirection.InOut,
                    PipeOptions.Asynchronous))
                {
                    local.Connect(3000);
                    using (var pump = NewPump(local))
                    {
                        string hello;
                        Assert.True(pump.TryRead(2000, out hello));
                        Assert.Contains("\"transport\":\"pipe\"", hello);

                        bool rejected = false;
                        try
                        {
                            using (var remote = RemoteTestClient.Connect(host.RemotePort,
                                RemoteTestToken, host.RemoteFingerprint))
                            {
                                // The host takes the slot check before TLS and closes the socket.
                                rejected = remote.AuthResponse == null;
                            }
                        }
                        catch
                        {
                            rejected = true;
                        }
                        Assert.True(rejected, "remote viewer must be rejected while the local pipe holds the slot");
                    }
                }

                // Once the local viewer disconnects the remote slot is free again.
                Thread.Sleep(350);
                using (var remote = RemoteTestClient.Connect(host.RemotePort, RemoteTestToken,
                    host.RemoteFingerprint))
                {
                    Assert.Contains("authOk", remote.AuthResponse);
                    string hello = remote.ReadLine();
                    Assert.Contains("\"transport\":\"tls\"", hello);
                    Assert.Contains("\"remotePolicy\":\"control\"", hello);
                }
            }
            finally
            {
                host.Stop();
                DevConsoleCommandRegistry.Clear();
                DevConsoleCommandRegistry.EnsureBuiltins();
            }
        }
    }
}
