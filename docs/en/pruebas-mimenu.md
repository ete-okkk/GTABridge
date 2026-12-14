# In-game tests in `mimenu`

> How to write a test that appears in **mimenu > Tests**, how the queue runs it and what evidence
> it must leave. This is the contract that complements rule 12 of [`AGENTS.md`](../../AGENTS.md) and
> section 6 of [`verificacion.md`](verificacion.md).

## 1. Where it lives

`mimenu` is the project's menu and test mod. It lives **outside** this repository, in
`C:\Users\ete\Documents\GTABridge\mimenu`, and is not part of the SDK build. The files that matter:

| File | Role |
|---|---|
| `Menus/GameplayTests.cs` | `GameplayTest`, `GameplayTestRunner` and every test. It is the only file to touch to add a test. |
| `Plugin.cs` | Calls `GameplayTestRunner.Tick()` every game-thread frame; it also keeps the population-event counters the tests use. |
| `Menus/MainForm.cs` | **Tests** tab: shows the status, the pending list and the button that calls `GameplayTestRunner.Start()`. |
| `Menus/MainForm.Designer.cs` | Tab controls; only touched when a test needs a new button. |

Build and deploy:

```powershell
cd C:\Users\ete\Documents\GTABridge\mimenu
dotnet build mimenu.csproj -t:Deploy -warnaserror
```

The game must be restarted to load the new `mimenu.net.dll`. A change to `GTABridge.dll` also needs
a restart.

## 2. Test contract

A test is an `internal sealed` class that derives from `GameplayTest`:

| Member | What it does |
|---|---|
| `Id` | Stable identifier, `<milestone>-<slug>` (for example `10.3-vehicles`). It is the key in the verified file and in the log lines. |
| `Name` | Text the player sees in the Tests tab. |
| `Start()` | Called once. It must call `Begin()` and set the initial state (models, entities, counters). |
| `Tick()` | Called every game-thread frame. It returns `State` while `Running` and ends in `Passed`, `Failed` or `Skipped`. |
| `Cleanup()` | **Always** called after the end, whatever happened. It restores entities, models, flags and global state. |
| `Seconds` | Seconds since `Begin()`, for timeouts and messages. Do not use `Thread.Sleep`. |
| `Require(condition, text)` | Checks a condition; on failure it logs `FAILED: text` and throws `TestAbortException`. |
| `Pass(detail)` | Sets `Passed` and logs `PASS: detail`. |
| `Fail(detail)` | Sets `Failed` and logs `FAIL: detail`. |
| `Skip(detail)` | Sets `Skipped` and logs `SKIP: detail` (for example, a model that did not load or a manual action that did not happen). |
| `Help(text)` / `HelpAndLog(text)` | Writes the instruction to the HUD and stores it in `Detail`; `HelpAndLog` also logs it. |
| `Log(text)` | Writes `mimenu test <Id>: text` to the SDK log. |

The runner catches `TestAbortException` and any other exception: a throwing test ends in `Failed`
and never leaves the game stuck.

## 3. How it appears in the Tests tab

There is no reflection or attribute registration. The list is explicit in
`GameplayTestRunner.CreateTests()`:

```csharp
private static List<GameplayTest> CreateTests()
{
    return new List<GameplayTest>
    {
        new EntityQueriesTest(),
        new ClassificationTest(),
        new SpawnEventsTest(),
        new EmptyCityTest("9.3-empty-city-save",
            "9.3 Empty city 5 min after a save load", false),
        new EmptyCityTest("9.3-empty-city-mission",
            "9.3 Empty city 5 min after a mission end", true)
        // new VehiclesTest(),   <-- the new test goes here
    };
}
```

After adding the class and its line in `CreateTests()`:

- `PendingCount` and `PendingNames()` include it automatically when its `Id` is not in the verified
  file.
- The tab button changes to `Run N tests` and `Start()` queues it.
- The tab needs no change unless the test adds its own button.

The button calls `GameplayTestRunner.Start()` inside `UiWindow<MainForm>.RunInGame(...)`, that is,
on the game thread. No threads or timers are needed.

## 4. What the queue does

1. `Start()` reloads `%APPDATA%\GTABridge\mimenu-tests.txt`, creates every test and queues only the
   ones that are not verified.
2. Before every test it calls `Population.Reset()`: density, caps, `ForcedType`, `ModelOverride`
   and `Spawning` return to their defaults. A test **cannot depend** on the population the save
   happens to have; if it needs zombies, it enables them itself after `Start()`.
3. There are **10 seconds** between tests. The HUD shows the countdown and the status.
4. Every `Tick()` runs on the game thread, from the `Plugin.Main` loop. It must not block.
5. At the end it calls `Cleanup()`. When the state is `Passed`, it records the `Id` in the file and
   removes it from the queue. `Failed` and `Skipped` are **not** recorded: they run again next
   time.
6. The verified file starts with `# mimenu tests v2` (`GameplayTestRunner.VerifiedHeader`). A file
   without that header is ignored and every test runs. **Bump the version** (v3, v4...) when you
   change a test in a way that makes an old `PASS` stale. Adding a new test does not require a
   bump.
7. To rerun a test, delete `%APPDATA%\GTABridge\mimenu-tests.txt` (or its line). The button stays
   in the tab even when nothing is pending.

## 5. Rules for writing one

1. **Self-contained.** Create your own entities (`Ped.Create`, `Car.Create`, `MapObject.Create`)
   and check handles with `TryFromHandle`. Do not rely on ambient peds or cars: `Population.Reset()`
   and the loaded save may not have any.
2. **Always restore.** `Cleanup()` must delete the created entities, release models to
   `ReleaseKeepLoaded` when the test requested them, restore `Population.ModelOverride`,
   `Population.Spawning`, mission flags and any invulnerability. The player must not be left
   protected or inside a mission.
3. **Never block.** No `Thread.Sleep`, long `while` loops or synchronous waits. Advance with
   `Tick()` and `Seconds`; if something does not happen, `Skip` with the reason.
4. **The HUD guides.** If the player must do something (drive, load a save), use `Help`/`HelpAndLog`
   with a countdown and a timeout. Do not ask the player to find a mission.
5. **Timeout and SKIP.** Models that do not load, a save that does not load or an action that
   does not happen end in `Skip`, not in a hang. A real API failure is `Fail`.
6. **Streaming.** For a new model: `Streaming.RequestModel`, `Streaming.Pump()` every tick and
   `Streaming.HasModelLoaded`; if the test needs it across frames, `Streaming.KeepLoaded` and
   release it in `Cleanup`.
7. **Mission.** On this install `main.scm` has no mission table and `Mission.LoadAndLaunch`
   restarts the script. The empty-city test raises `MissionStart`/`MissionEnd` by setting the
   mission flag to 1 and back to 0 (slot `$8584` when the script does not declare it) and restores
   it. Do not launch a mission that does not exist.
8. **Save/load.** VC does not expose `CGame::LoadGame`/`SaveGame` in plugin-sdk. Ask the player to
   save/load, detect `GameEvents.RestartGame`/`InitGame` and continue. `9.3-empty-city-save` is the
   example.
9. **One test, one `Id`.** If you change the meaning of an existing test, bump the version header;
   if you only add a new one, no bump is needed.
10. **Evidence in the log.** `Log`, `Require`, `Pass`, `Fail` and `Skip` already write the
    `mimenu test <Id>: ` prefix. Do not use `Console.WriteLine` or `Debug.WriteLine`: the SDK log is
    the evidence that gets cited.

## 6. Skeleton

```csharp
internal sealed class VehiclesTest : GameplayTest
{
    private bool _done;
    private int _lastHelpSecond = -1;
    private Car _car;

    public override string Id { get { return "10.3-vehicles"; } }
    public override string Name { get { return "10.3 Vehicles"; } }

    public override void Start()
    {
        Begin();
    }

    public override TestState Tick()
    {
        if (_done)
            return State;

        try
        {
            if (_car == null)
            {
                // Request the model and wait; never block the thread.
                Streaming.RequestModel(Model.Admiral);
                Streaming.Pump();
                if (!Streaming.HasModelLoaded(Model.Admiral))
                {
                    if (Seconds > 30)
                    {
                        Skip("the admiral model did not load in 30 s");
                        _done = true;
                    }
                    return TestState.Running;
                }

                _car = Car.Create(Model.Admiral, Player.Local.Position, 0f);
                Require(_car.Exists, "Car.Create creates the admiral");
            }

            Require(_car.Driver == null, "the new admiral has no driver");

            Pass("vehicle checks");
            _done = true;
            return State;
        }
        catch (TestAbortException ex)
        {
            Fail(ex.Message);
            _done = true;
            return State;
        }
        catch (Exception ex)
        {
            Fail(ex.ToString());
            _done = true;
            return State;
        }
    }

    public override void Cleanup()
    {
        if (_car != null && _car.Exists)
            _car.Delete();
        Streaming.ReleaseModel(Model.Admiral);
    }
}
```

`Pass` already sets `State = Passed`; `_done` only prevents the logic from running again while the
runner calls `Cleanup()`.

## 7. Running and closing

1. Build and deploy `mimenu`; restart GTA VC.
2. **NumPad0 > Tests > Run N tests**. The HUD tells the player what to do and how long is left.
3. The log shows `mimenu tests: start (...)`, the `ok:`/`FAILED:` lines and finally
   `mimenu test <id>: PASS ...`, `FAIL ...` or `SKIP ...`.
4. A `PASS` is recorded in `%APPDATA%\GTABridge\mimenu-tests.txt` and disappears from the queue.
5. The evidence to cite is the `PASS` line. Then update `AGENTS.md` (milestone status), `PLAN.md`,
   `TASKS.md` and `CHANGELOG.md`, plus the documentation of the tested feature.

## 8. Quick checklist

- [ ] The class derives from `GameplayTest` and has unique `Id` and `Name`.
- [ ] It is added to `GameplayTestRunner.CreateTests()`.
- [ ] `Start()` calls `Begin()`.
- [ ] `Tick()` does not block and has timeouts with `Skip`.
- [ ] `Cleanup()` deletes entities and restores global state.
- [ ] The HUD explains any manual action.
- [ ] The test creates its own entities when needed.
- [ ] It builds with `-warnaserror` and is deployed.
- [ ] The `PASS` is in a log and cited in the milestone documents.
