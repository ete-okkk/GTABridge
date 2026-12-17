using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Reflection;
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
                "\"stateHz\":4,\"ringCapacity\":512}", hello);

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
    }
}
