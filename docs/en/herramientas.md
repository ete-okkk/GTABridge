# Development tools

> This page is for whoever works **inside the repository**. None of these tools travel in the
> release: the player zip only carries `GTABridgeLoader.asi` and the `GTABridge\` folder with the
> runtime. The test projects at the root stay in the development tree and are not documented as
> examples or published.

## Build and test

| Tool | What it does |
|---|---|
| `GTABridge.Tests/` | xUnit tests outside the game: memory, layouts, SCM, manifest, settings, diagnostics and allocations. What needs `gta-vc.exe` is skipped if it is not there. |
| `GTABridge.Smoke/` | Internal verification plugin **in game**. It counts per-frame events, checks the overlay, creates one vehicle of each subtype, validates `CMessages`, measures allocations and creates/reads/modifies/deletes the families with an entity inside a `MissionScope`. It is activated with `GTABRIDGE_SMOKE=1` or **F7** and leaves `SMOKE OK`/`SMOKE FAIL`; with `GTABRIDGE_SMOKE=guided` it prints a checklist and records the evidence for saving/loading, cutscene and Wasted/Busted. **It is not included in the release.** |
| `tools/CrashTest/` | Forces a native AV to verify logs, breadcrumbs and minidump. **Only on a test installation.** |
| `mimenu` (external, `C:\Users\ete\Documents\GTABridge\mimenu`) | In-game menu and test queue: **Tests** tab, one button, 10 s between tests and persisted PASS. The contract for adding a test is in [`pruebas-mimenu.md`](pruebas-mimenu.md). |

## Generators

| Tool | What it does |
|---|---|
| `tools/Generator/` | Generates `GTABridge/Generated/ViceCity` from `tools/Generator/spec/*.json`. `--check` in CI. |
| `tools/CommandGen/` | Generates the `GTABridge.Gameplay` catalog (table of 1,436 natives, enums, models, zones, GXT, documentation and `coverage.json`). `--check` and `--self-test` in CI. |
| `docs/web/tools/gen-api.js` | Generates `docs/web/api.json` and `docs/web/content/api-data.js` from the C# code. `node docs\web\tools\gen-api.js`. |
| `docs/web/tools/gen-text.js` | Generates the web's text mirror (`llms.txt`, `llms-core.txt`, `llms-full.txt`, `md/`) for readers without JavaScript and AI agents; the files that do not fit in one URL read are split. `node docs\web\tools\gen-text.js`. |

## GTABridge Studio

`tools/Studio/` is the desktop application that creates, builds, deploys and launches plugins without
a terminal. It is published separately with `.\pack-studio.ps1` and its zip is one more asset of the
SDK release (`GTABridge.Studio-<version>.zip`). It is not part of the runtime that is copied to the
game.

## GTABridge Designer

`tools/Designer/` is the design host for GTABridge forms (x86, net48). It is published with
`.\pack-designer.ps1` and its zip (`GTABridge.Designer-<version>.zip`) is another release asset.
Studio opens it with the *Design* button; it can also be run by hand:

```powershell
tools\Designer\GTABridge.Designer\bin\Debug\GTABridge.Designer.exe --project <mod.csproj> --form <Form.Designer.cs>
```

## Development flow

```powershell
dotnet build GTABridge.Managed.slnf              # SDK + tests + smoke + tools
dotnet build GTABridge.Managed.slnf -c Release   # Release
dotnet test GTABridge.Tests\GTABridge.Tests.csproj
.\dev.ps1                                         # watches, builds, deploys and relaunches
```

`GTABridge.Managed.slnf` leaves out the C++/CLI loader and the frozen III/SA examples. The
loader is built separately with Visual Studio MSBuild when startup changes; the precompiled
binary lives in `GTABridgeLoader/prebuilt/`.
