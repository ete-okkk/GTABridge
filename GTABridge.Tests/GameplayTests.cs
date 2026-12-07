using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using GTABridge;
using GTABridge.Gameplay;
using Xunit;

namespace GTABridge.Tests
{
    /// <summary>
    /// Pure parts of <c>GTABridge.Gameplay</c>: the wait conditions and the value handles that
    /// must be safe to touch before the game exists (a default handle is invalid, not a live
    /// pointer at address 0).
    /// </summary>
    public class GameplayTests
    {
        [Fact]
        public void UntilWaitsForTheCondition()
        {
            int value = 0;
            Wait wait = Wait.Until(() => value > 0);
            wait.Start(10, 1000);

            Assert.False(wait.IsSatisfied(11, 1000));
            value = 1;
            Assert.True(wait.IsSatisfied(12, 1000));
        }

        [Fact]
        public void WhileWaitsUntilTheConditionIsFalse()
        {
            bool value = true;
            Wait wait = Wait.While(() => value);
            wait.Start(0, 0);

            Assert.False(wait.IsSatisfied(1, 10));
            value = false;
            Assert.True(wait.IsSatisfied(2, 20));
        }

        [Fact]
        public void FramesUseTheFrameClock()
        {
            Wait wait = Wait.Frames(3);
            wait.Start(100, 0);

            Assert.False(wait.IsSatisfied(100, 0));
            Assert.False(wait.IsSatisfied(102, 0));
            Assert.True(wait.IsSatisfied(103, 0));
        }

        [Fact]
        public void MillisecondsUseTheGameClock()
        {
            Wait wait = Wait.Ms(500);
            wait.Start(0, 1000);

            Assert.False(wait.IsSatisfied(0, 1499));
            Assert.True(wait.IsSatisfied(0, 1500));
        }

        [Fact]
        public void ReusingAWaitRestartsItsClock()
        {
            Wait wait = Wait.Frames(2);
            wait.Start(0, 0);
            Assert.False(wait.IsSatisfied(1, 0));

            wait.Start(10, 0);
            Assert.False(wait.IsSatisfied(11, 0));
            Assert.True(wait.IsSatisfied(12, 0));
        }

        [Fact]
        public void DefaultHandlesAreInvalidAndSafe()
        {
            Assert.False(default(Model).IsValid);
            Assert.False(default(Ped).Exists);
            Assert.False(default(Car).Exists);
            Assert.False(default(Blip).Exists);
            Assert.False(default(MapObject).Exists);
            Assert.False(default(Sphere).Exists);
            Assert.False(default(Pickup).Exists);
            Assert.False(default(Sound).Exists);
            Assert.False(default(ScriptFire).Exists);
            Assert.False(default(Player).Exists);
            Assert.False(default(Garage).Exists);
            Assert.False(default(Phone).Exists);
            Assert.False(default(RoadNode).IsValid);
            Assert.False(default(StraightRoad).IsValid);
            Assert.False(default(ZoneInfo).IsValid);
            Assert.True(default(Ped).IsDead);
            Assert.True(default(Car).IsDead);
        }

        [Fact]
        public void PhonePositionStaysOffTheGameUntilTheHandleIsBound()
        {
            // default(Phone).Handle is 0, not -1, so Position must check _bound before it
            // touches gPhoneInfo: a test host has nothing at 0x817CF0.
            Assert.Throws<GameplayException>(() => default(Phone).Position);
        }

        [Fact]
        public void AdoptingAThreadDoesNotAttachTheGame()
        {
            // The runtime learns the game thread from a real GameProcess/RestartGame event.
            // Adopting the first caller only enables the thread check; it must not make
            // MissionScope believe it can read gta-vc.exe memory (see §5.17 of the bitácora).
            Assert.False(GameplayRuntime.IsAttached);

            GameplayRuntime.EnsureGameThread();

            Assert.False(GameplayRuntime.IsAttached);
        }

        [Fact]
        public void MissionScopeRunsCustomCleanupOnce()
        {
            int calls = 0;

            using (MissionScope scope = MissionScope.Begin("test"))
            {
                scope.OnCleanup(() => calls++);
                Assert.True(scope.IsActive);
                Assert.Same(scope, MissionScope.Current);
            }

            Assert.Equal(1, calls);
            Assert.Null(MissionScope.Current);
        }

        [Fact]
        public void MissionScopeCleansInnerScopeFirst()
        {
            List<string> order = new List<string>();

            using (MissionScope outer = MissionScope.Begin("outer"))
            {
                outer.OnCleanup(() => order.Add("outer"));

                using (MissionScope inner = MissionScope.Begin("inner"))
                {
                    inner.OnCleanup(() => order.Add("inner"));
                }
            }

            Assert.Equal(new[] { "inner", "outer" }, order);
        }

        [Fact]
        public void MissionScopeCleanupModeIsExplicitAndPerEntity()
        {
            using (MissionScope scope = MissionScope.Begin("mode"))
            {
                // Sanny's default: clean everything at once.
                Assert.Equal(CleanupMode.Delete, scope.CleanupMode);

                // Keep() overrides the mode for one entity; a default entity is not registered.
                Assert.Same(scope, scope.Keep(default(Ped)));
                Assert.Same(scope, scope.Keep(default(Car)));
                Assert.Same(scope, scope.Keep(default(MapObject)));

                scope.CleanupMode = CleanupMode.MarkAsNoLongerNeeded;
                Assert.Equal(CleanupMode.MarkAsNoLongerNeeded, scope.CleanupMode);
            }
        }

        [Fact]
        public void MissionScopeBeginTakesTheCleanupMode()
        {
            using (MissionScope scope = MissionScope.Begin("mode", CleanupMode.MarkAsNoLongerNeeded))
                Assert.Equal(CleanupMode.MarkAsNoLongerNeeded, scope.CleanupMode);
        }

        [Fact]
        public void MissionScopeDoesNotCaptureAnotherScriptsWork()
        {
            TestScript owner = new TestScript();
            int ownerCalls = 0;
            int otherCalls = 0;

            try
            {
                using (ScriptContext.Enter(owner))
                {
                    MissionScope scope = MissionScope.Begin("owner");
                    scope.OnCleanup(() => ownerCalls++);

                    using (ScriptContext.Enter(owner))
                    {
                        MissionScope.TrackCleanup(() => ownerCalls++);
                    }
                }

                // No script is running now: this cleanup must not land in owner's scope.
                MissionScope.TrackCleanup(() => otherCalls++);

                MissionScope cleanup = null;
                using (ScriptContext.Enter(owner))
                {
                    cleanup = MissionScope.Current;
                }
                Assert.NotNull(cleanup);
                cleanup.Cleanup();
            }
            finally
            {
                owner.Shutdown();
            }

            Assert.Equal(2, ownerCalls);
            Assert.Equal(0, otherCalls);
        }

        [Fact]
        public void MissionScopeCleansWhenItsScriptStops()
        {
            TestScript owner = new TestScript();
            int calls = 0;

            try
            {
                using (ScriptContext.Enter(owner))
                {
                    MissionScope scope = MissionScope.Begin("auto");
                    scope.OnCleanup(() => calls++);
                }

                Assert.True(MissionScope.Current == null);
                MissionScope.CleanupForScript(owner);
            }
            finally
            {
                owner.Shutdown();
            }

            Assert.Equal(1, calls);
        }

        [Fact]
        public void ScriptClosesItsScopeWhenTheWaitEnds()
        {
            // The path a real mission uses: `using` + `yield return Wait`. The scheduler must
            // resume the coroutine and the iterators' finally must dispose the scope, or the
            // ped/blip would stay in the world with no second chance to clean them.
            ScopedScript script = new ScopedScript();

            try
            {
                for (int tick = 0; tick < 5 && script.CleanupCalls == 0; tick++)
                    script.OnTick();

                Assert.Equal(1, script.CleanupCalls);
                Assert.NotNull(script.Scope);
                Assert.False(script.Scope.IsActive);
                Assert.Null(MissionScope.Current);
                Assert.False(script.IsRunning);
            }
            finally
            {
                script.Shutdown();
            }
        }

        [Fact]
        public void ScriptStartsMainAgainAfterQuittingToTheFrontend()
        {
            // The reported path: play, press Esc, go back to the menu and start a new game.
            // CGame::Shutdown raises ExitGame (the loader also calls Shutdown), but the plugin
            // is never unloaded: InitGame must start Main again or the mod is dead until the
            // process restarts. Game.IsShuttingDown has to be cleared at the same time or
            // Game.Hud.Print keeps returning false for the rest of the process.
            RestartableScript script = new RestartableScript();

            Assert.False(Game.IsShuttingDown);

            try
            {
                script.OnTick();
                Assert.Equal(1, script.Steps);
                Assert.True(script.IsRunning);

                RaiseGameEvent("ExitGame");
                script.Shutdown(); // what PluginsLoader does on ExitGame

                Assert.True(Game.IsShuttingDown);
                Assert.False(script.IsRunning);

                int before = script.Steps;
                script.OnTick();
                Assert.Equal(before, script.Steps); // frozen: that world does not exist

                RaiseGameEvent("InitGame"); // "start a new game" from the menu
                Assert.False(Game.IsShuttingDown);

                // The event is synthetic: gta-vc.exe is not behind this process, so the runtime
                // must not stay "attached" or the next Wait reads CTimer and faults.
                TestSupport.ResetGameplayRuntime();

                script.OnTick();
                Assert.Equal(before + 1, script.Steps); // Main started from the top
                Assert.Equal(2, script.Starts);
                Assert.Equal(1, script.Restarts);
            }
            finally
            {
                RaiseGameEvent("InitGame"); // leave the shared facade flag clean
                TestSupport.ResetGameplayRuntime();
                script.Shutdown();
            }
        }

        [Fact]
        public void ScriptStartsMainAgainWhenASaveIsLoaded()
        {
            // Loading a save from the pause menu is RestartGame (CGame::InitialiseWhenRestarting),
            // not InitGame. Both events must reset the coroutine.
            RestartableScript script = new RestartableScript();

            try
            {
                script.OnTick();
                Assert.Equal(1, script.Steps);

                RaiseGameEvent("RestartGame");

                // The event is synthetic: gta-vc.exe is not behind this process, so the runtime
                // must not stay "attached" or the next Wait reads CTimer and faults.
                TestSupport.ResetGameplayRuntime();

                script.OnTick();

                Assert.Equal(2, script.Steps);
                Assert.Equal(2, script.Starts);
                Assert.Equal(1, script.Restarts);
            }
            finally
            {
                TestSupport.ResetGameplayRuntime();
                script.Shutdown();
            }
        }

        /// <summary>Raises a catalog event from a test (the delegate field of the event).</summary>
        private static void RaiseGameEvent(string name)
        {
            FieldInfo field = typeof(GameEvents).GetField(
                name, BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(field);

            GameEvents.RaiseEvent((GameEventHandler)field.GetValue(null));
        }

        [Fact]
        public void TheRuntimeClockNeverGoesBackwards()
        {
            // A save load zeroes CTimer::Initialise and the runtime switches source from
            // Environment.TickCount to CTimer when it attaches. A Wait.Ms that crossed either
            // jump used to need the whole old value to finish: the single-file example stayed
            // 88 minutes behind (gtasdk-2026-12-05_120344.log, §5.34).
            GameplayRuntime.MonotonicClock clock = new GameplayRuntime.MonotonicClock();

            Assert.Equal(1000, clock.Read(1000));
            Assert.Equal(1500, clock.Read(1500));

            // The game clock restarts at 0 while the wait is running: time continues.
            Assert.Equal(1500, clock.Read(1));
            Assert.Equal(1599, clock.Read(100));
            Assert.Equal(1600, clock.Read(101));
        }

        [Fact]
        public void GangAndGarageEnumValuesMatchTheSannyLibrary()
        {
            Assert.Equal(0, (int)GangId.Cuban);
            Assert.Equal(3, (int)GangId.Diaz);
            Assert.Equal(8, (int)GangId.Gang9);

            Assert.Equal(0, (int)GarageType.None);
            Assert.Equal(5, (int)GarageType.Respray);
            Assert.Equal(13, (int)GarageType.Crusher);
            Assert.Equal(32, (int)GarageType.HideoutTwelve);

            Assert.Equal(0, (int)DayOrNight.Night);
            Assert.Equal(1, (int)DayOrNight.Day);
        }

        [Fact]
        public void TxdRejectsBadNamesBeforeTouchingTheGame()
        {
            // SCM strings are 7 chars + null. Validating before the thread check keeps the
            // error friendly even when the test runs outside the game.
            Assert.Throws<GameplayException>(() => Txd.LoadDictionary(""));
            Assert.Throws<GameplayException>(() => Txd.LoadDictionary("toolongname"));
            Assert.Throws<GameplayException>(() => Txd.LoadSprite(1, "toolongname"));
        }

        [Fact]
        public void ZoneRejectsBadKeysBeforeTouchingTheGame()
        {
            Assert.Throws<GameplayException>(() => Zone.IsPlayerIn(""));
            Assert.Throws<GameplayException>(() => Zone.IsPlayerIn("TOOLONGKEY"));
            Assert.Throws<GameplayException>(() => Zone.SetGroup("TOOLONGKEY",
                DayOrNight.Day, 0));
        }

        [Fact]
        public void TerritoryContainsItsBounds()
        {
            Territory territory = Territory.CreateAround(new GTABridge.CVector(100f, 200f, 0f), 10f);

            Assert.True(territory.Contains(new GTABridge.CVector(100f, 200f, 0f)));
            Assert.True(territory.Contains(new GTABridge.CVector(110f, 210f, 0f)));
            Assert.False(territory.Contains(new GTABridge.CVector(110.1f, 200f, 0f)));
            Assert.Equal(20f, territory.Width);
            Assert.Equal(400f, territory.Area);
        }

        [Fact]
        public void TerritoryOnlyCapturesAfterEntering()
        {
            Territory territory = new Territory("TEST", 0f, 0f, 10f, 10f);
            territory.CaptureSeconds = 1f;

            // Spawn inside: it does not count until the player leaves and enters again.
            Assert.Equal(TerritoryUpdate.None,
                territory.Update(new GTABridge.CVector(5f, 5f, 0f), 0.1f));
            Assert.Equal(0f, territory.CaptureProgress);

            // Leave and enter.
            Assert.Equal(TerritoryUpdate.Left,
                territory.Update(new GTABridge.CVector(20f, 20f, 0f), 0.1f));
            Assert.Equal(TerritoryUpdate.Entered,
                territory.Update(new GTABridge.CVector(5f, 5f, 0f), 0.1f));

            // One second inside captures (delta is capped at 0.25 per call).
            Assert.Equal(TerritoryUpdate.Capturing,
                territory.Update(new GTABridge.CVector(5f, 5f, 0f), 0.25f));
            territory.Update(new GTABridge.CVector(5f, 5f, 0f), 0.25f);
            territory.Update(new GTABridge.CVector(5f, 5f, 0f), 0.25f);
            Assert.Equal(TerritoryUpdate.Captured,
                territory.Update(new GTABridge.CVector(5f, 5f, 0f), 0.25f));
            Assert.Equal(TerritoryOwner.Player, territory.Owner);
        }

        [Fact]
        public void TerritoryProgressDecaysWhenLeaving()
        {
            Territory territory = new Territory("TEST", 0f, 0f, 10f, 10f);
            territory.CaptureSeconds = 1f;
            territory.DecayFactor = 2f;

            territory.Update(new GTABridge.CVector(20f, 20f, 0f), 0.1f);
            territory.Update(new GTABridge.CVector(5f, 5f, 0f), 0.1f);
            territory.Update(new GTABridge.CVector(5f, 5f, 0f), 0.5f);
            Assert.True(territory.CaptureProgress > 0f);

            Assert.Equal(TerritoryUpdate.Left,
                territory.Update(new GTABridge.CVector(20f, 20f, 0f), 0.1f));
            Assert.True(territory.CaptureProgress < 0.5f);
        }

        [Fact]
        public void TerritoryManagerForwardsCapture()
        {
            TerritoryManager manager = new TerritoryManager();
            Territory territory = manager.Add(new Territory("TEST", 0f, 0f, 10f, 10f));
            territory.CaptureSeconds = 1f;

            Territory captured = null;
            manager.Captured += t => captured = t;

            manager.Update(new GTABridge.CVector(20f, 20f, 0f), 0.1f);
            manager.Update(new GTABridge.CVector(5f, 5f, 0f), 0.1f);
            manager.Update(new GTABridge.CVector(5f, 5f, 0f), 0.25f);
            manager.Update(new GTABridge.CVector(5f, 5f, 0f), 0.25f);
            manager.Update(new GTABridge.CVector(5f, 5f, 0f), 0.25f);
            manager.Update(new GTABridge.CVector(5f, 5f, 0f), 0.25f);

            Assert.Same(territory, captured);
            Assert.Equal(TerritoryOwner.Player, territory.Owner);
            manager.Dispose();
        }

        [Fact]
        public void RawScriptParamKeepsFloatBits()
        {
            int raw = BitConverter.ToInt32(BitConverter.GetBytes(12.5f), 0);
            ScriptParam param = ScriptParam.FromRaw(raw);

            Assert.Equal(raw, param.IntValue);
            Assert.Equal(12.5f, param.FloatValue);
            Assert.Equal(12.5f, param.As<float>());
        }

        [Fact]
        public void TerritoryOverlayFollowsOwnerAndKeepsCustomColors()
        {
            Territory territory = Territory.CreateAround(new GTABridge.CVector(0f, 0f, 0f), 10f);

            Assert.True(territory.AutoColors);
            Assert.False(territory.OverlayVisible);

            territory.ShowOverlay();
            Assert.True(territory.OverlayVisible);

            CRGBA enemyFill = territory.FillColor;
            territory.GiveToPlayer();
            Assert.NotEqual(enemyFill, territory.FillColor);
            Assert.Equal(TerritoryOwner.Player, territory.Owner);

            territory.HideOverlay();
            Assert.False(territory.OverlayVisible);

            territory.AutoColors = false;
            CRGBA custom = new CRGBA(1, 2, 3, 4);
            territory.FillColor = custom;
            territory.GiveToEnemy();

            Assert.Equal(custom, territory.FillColor);
            Assert.Equal(1, territory.FillColor.r);
            Assert.Equal(4, territory.FillColor.a);
        }

        [Fact]
        public void CarGeneratorHandleIsInertUntilBound()
        {
            CarGenerator unbound = default(CarGenerator);

            Assert.False(unbound.Exists);
            Assert.False(CarGenerator.FromHandle(-1).Exists);
            Assert.Equal("CarGenerator(invalid)", unbound.ToString());

            CarGenerator bound = CarGenerator.FromHandle(3);

            Assert.True(bound.Exists);
            Assert.Equal(3, bound.Handle);
            Assert.Equal("CarGenerator(3)", bound.ToString());
            Assert.True(bound == CarGenerator.FromHandle(3));
            Assert.True(bound != CarGenerator.FromHandle(4));
        }

        [Fact]
        public void CutsceneAndObjectPathHandlesAreInertUntilBound()
        {
            CutsceneObject cutsceneObject = default(CutsceneObject);
            Assert.False(cutsceneObject.Exists);
            Assert.False(CutsceneObject.FromHandle(-1).Exists);
            Assert.Equal("CutsceneObject(invalid)", cutsceneObject.ToString());

            CutsceneObject cutsceneBound = CutsceneObject.FromHandle(7);
            Assert.True(cutsceneBound.Exists);
            Assert.Equal(7, cutsceneBound.Handle);
            Assert.Equal("CutsceneObject(7)", cutsceneBound.ToString());
            Assert.True(cutsceneBound == CutsceneObject.FromHandle(7));
            Assert.True(cutsceneBound != CutsceneObject.FromHandle(8));

            ObjectPath path = default(ObjectPath);
            Assert.False(path.Exists);
            Assert.False(ObjectPath.FromHandle(-1).Exists);
            Assert.Equal("ObjectPath(invalid)", path.ToString());

            ObjectPath pathBound = ObjectPath.FromHandle(2);
            Assert.True(pathBound.Exists);
            Assert.Equal(2, pathBound.Handle);
            Assert.Equal("ObjectPath(2)", pathBound.ToString());
            Assert.True(pathBound != ObjectPath.FromHandle(3));
        }

        [Fact]
        public void Phase2GeneratedClassesArePresentAndCarrySannyMetadata()
        {
            MethodInfo load = typeof(Cutscene).GetMethod("Load", new[] { typeof(ScriptString) });
            Assert.NotNull(load);
            Assert.Equal("LOAD_CUTSCENE", load.GetCustomAttribute<SannyAttribute>().Name);

            MethodInfo create = typeof(CutsceneObject).GetMethod("Create", new[] { typeof(Model) });
            Assert.NotNull(create);
            Assert.Equal(typeof(CutsceneObject), create.ReturnType);
            Assert.Equal("CREATE_CUTSCENE_OBJECT",
                create.GetCustomAttribute<SannyAttribute>().Name);

            MethodInfo initialise = typeof(ObjectPath).GetMethod("Initialise",
                new[] { typeof(int), typeof(float) });
            Assert.NotNull(initialise);
            Assert.Equal(typeof(ObjectPath), initialise.ReturnType);
            Assert.Equal("INITIALISE_OBJECT_PATH",
                initialise.GetCustomAttribute<SannyAttribute>().Name);

            Assert.NotNull(typeof(CardDecks).GetMethod("Shuffle", new[] { typeof(int) }));
            Assert.NotNull(typeof(CardDecks).GetMethod("FetchNextCard", Type.EmptyTypes));
            Assert.NotNull(typeof(Debugger).GetMethod("Line",
                new[] { typeof(float), typeof(float), typeof(float),
                        typeof(float), typeof(float), typeof(float) }));

            // Fase 2 extras: they are native C# members, not CLEO opcodes.
            Assert.NotNull(typeof(Camera).GetProperty("IsWidescreen"));
            Assert.NotNull(typeof(Weapon).GetMethod("GetModel", new[] { typeof(WeaponType) }));
            Assert.NotNull(typeof(Weapon).GetMethod("GetTypeForModel", new[] { typeof(Model) }));
            Assert.NotNull(typeof(Streaming).GetMethod("GetNameOfVehicleModel",
                new[] { typeof(Model) }));
            Assert.NotNull(typeof(World).GetProperty("CurrentWeather"));
            Assert.NotNull(typeof(World).GetMethod("RandomCharInSphere",
                new[] { typeof(CVector), typeof(float), typeof(bool) }));
            Assert.NotNull(typeof(World).GetMethod("RandomCarInSphere",
                new[] { typeof(CVector), typeof(float), typeof(bool) }));
            Assert.NotNull(typeof(World).GetMethod("RandomObjectInSphere",
                new[] { typeof(CVector), typeof(float) }));
            Assert.NotNull(typeof(Ped).GetMethod("PlayAnimation",
                new[] { typeof(int), typeof(float) }));
            Assert.NotNull(typeof(Pad).GetMethod("TestCheat", new[] { typeof(string) }));
        }

        [Fact]
        public void OpcodeTraceIsOptIn()
        {            // The breadcrumb per opcode is a debugging tool, not a hot path: a mod that runs
            // commands every frame must not pay a string per call unless it asks for it.
            bool previous = ScriptCall.TraceOpcodes;
            try
            {
                ScriptCall.TraceOpcodes = false;
                Assert.False(ScriptCall.TraceOpcodes);

                ScriptCall.TraceOpcodes = true;
                Assert.True(ScriptCall.TraceOpcodes);
            }
            finally
            {
                ScriptCall.TraceOpcodes = previous;
            }
        }

        /// <summary>A real Script instance only to give MissionScope a stable owner.</summary>
        private sealed class TestScript : Script
        {
        }

        /// <summary>Counts starts and steps; never ends, like a plugin with a per-frame loop.</summary>
        private sealed class RestartableScript : Script
        {
            public int Starts;
            public int Steps;
            public int Restarts;

            protected override void OnScriptStarted()
            {
                Starts++;
            }

            protected override void OnRestart()
            {
                Restarts++;
            }

            protected override IEnumerator Main()
            {
                while (true)
                {
                    Steps++;
                    yield return Wait.Frames(1);
                }
            }
        }

        /// <summary>Opens a scope, waits and lets the <c>using</c> close it, like a mission.</summary>
        private sealed class ScopedScript : Script
        {
            public MissionScope Scope;
            public int CleanupCalls;

            protected override IEnumerator Main()
            {
                using (Scope = MissionScope.Begin("script"))
                {
                    Scope.OnCleanup(() => CleanupCalls++);
                    yield return Wait.Frames(2);
                }
            }
        }
    }
}
