# Building and deploying GTABridge

> **Scope:** GTA Vice City **1.0 EN**, .NET Framework **4.8**, **x86**.
> This page is for whoever is going to touch the SDK or the internal tools, not for installing the mod
> (that is in the README).

---

## 1. Requirements

| | |
|---|---|
| .NET SDK | 6.0 or higher (tested with 11.0). It brings `dotnet build` and the MSBuild we need. |
| Target pack | .NET Framework **4.8** (installed by Visual Studio; the *Developer Pack* also works). |
| Windows | Mandatory: `net48` only compiles on Windows. |
| For the loader | Visual Studio MSBuild (the project is C++/CLI, see §6). |

Check:

```powershell
dotnet --version
```

If `dotnet` does not exist, install the **.NET SDK** from <https://dotnet.microsoft.com/download>.

---

## 2. Build (3 commands)

```powershell
dotnet build GTABridge.Managed.slnf              # SDK + the 5 mods + tests + smoke, Debug
dotnet build GTABridge.Managed.slnf -c Release   # Release
dotnet build GTABridge.Managed.slnf -t:Deploy    # builds and copies to the game folder
```

`GTABridge.Managed.slnf` is a **solution filter**: the real solution (`GTABridge.sln`) without the
C++/CLI project, which the .NET SDK does not understand. The SDK and the five mods are output to
`<project>\bin\<Configuration>\`.

> `dotnet build GTABridge.sln` also works (the `Any CPU` configuration does not select the
> `.vcxproj`), but it also builds the frozen III/SA examples —and `IIIExample` still writes to its old
> `GTA III` path—, so for day-to-day work use the `.slnf`.

- Adding a `.cs` file to `GTABridge\` **does not require touching any `.csproj`**: the projects are
  SDK-style and compile everything in the folder.
- Dependencies (EasyHook, `System.Memory`…) are restored with NuGet automatically.

### What if I use Visual Studio MSBuild?

It works, as long as the VS installation has the **.NET SDK** component (Visual Studio Installer →
*Individual components* → *.NET SDK*). Without that component, the VS MSBuild cannot resolve
`Microsoft.NET.Sdk` and fails with:

```
error MSB4236: El SDK "Microsoft.NET.Sdk" especificado no se pudo encontrar.
```

Two ways out:

1. **Use `dotnet build`** (recommended; it is what CI uses).
2. Give VS the system SDK (only if you cannot install the component):

   ```powershell
   $env:MSBuildSDKsPath = (Join-Path (Split-Path (Get-Command dotnet).Source) "sdk\<version>\Sdks")
   $env:MSBuildEnableWorkloadResolver = "false"
   ```

   You can check the path with `dotnet --list-sdks`.

> The **C++/CLI** project (`GTABridgeLoader`) is not built with `dotnet build`: it uses VS MSBuild (§6).

---

## 3. Deploy to the game

`Build` **does not** copy anything to the game folder. The only way is the `Deploy` target, which needs
to know where to deploy. There are two ways, the same variable:

**A. `local.props`** (recommended; it is not versioned):

```powershell
Copy-Item local.props.example local.props
notepad local.props
```

```xml
<Project>
  <PropertyGroup>
    <!-- The PLUGINS folder: where GTABridge.dll is, inside the game. -->
    <GTABRIDGE_GAME_FOLDER>D:\Juegos\GTA Vice City\GTABridge</GTABRIDGE_GAME_FOLDER>
  </PropertyGroup>
</Project>
```

**B. environment variable** (useful in scripts):

```powershell
$env:GTABRIDGE_GAME_FOLDER = "D:\Juegos\GTA Vice City\GTABridge"
dotnet build GTABridge.Managed.slnf -t:Deploy
```

What each project deploys:

| Project | What it deploys |
|---|---|
| `GTABridge` | The complete runtime: `GTABridge.dll`, `.pdb`, `EasyHook*.dll`, `System.*.dll` |
| Each mod | Its `X.net.dll` + `.pdb`, and the freshly built copy of `GTABridge.dll` |

With the game **open**, the copy may fail (`Access denied`): close `gta-vc.exe` before deploying.

Afterwards, launch `gta-vc.exe` **from its folder** and check the log
(`GTABridge\logs\gtabridge-<fecha>.log`): the first line carries the version and the last line of
startup, `hooks: 10 | plugins: N`. `hooks: 0` means the `.exe` is not VC 1.0 EN (or the *fingerprint*
does not match): the SDK installs nothing.

### 3.1 Development loop (`dev.ps1`)

So as not to repeat "stop the game -> build -> Deploy -> launch -> load save game" on every change:

```powershell
.\dev.ps1                    # watches, builds, deploys and relaunches when you save
.\dev.ps1 -Once -NoLaunch    # one pass (CI, check the script)
.\dev.ps1 -NoRestart         # does not close the game: you close it and press Enter
.\dev.ps1 -Once -Smoke       # launches with GTABRIDGE_SMOKE=1
.\dev.ps1 -Project MiMod\MiMod.csproj   # watches/deploys a single mod
```

It reads `GameFolder` the same way as `Deploy` (first `local.props`, then `GTABRIDGE_GAME_FOLDER`) and derives
`gta-vc.exe` from the parent folder; `-GameExe` overrides it. If the game is open, it closes it
**before** copying (it keeps the DLLs locked) and relaunches it when done: save the game before
touching code, because closing does not ask. There is no real hot-reload: assemblies cannot be
unloaded from the AppDomain, so every change is a relaunch.

---

## 4. Build structure

| File | What it does |
|---|---|
| `Directory.Build.props` | `net48`, `x86`, `LangVersion 7.3`, version, `GameFolder` |
| `Directory.Build.targets` | `Deploy` target for the repo's mods |
| `local.props` | Machine overrides (gitignored) |
| `GTABridge.Managed.slnf` | Filtered solution for `dotnet build` |
| `.editorconfig` | Style and analyzer severities |
| `pack.ps1` | Builds the `.nupkg` (§8) |
| `packaging/GTABridge.VC/` | Package csproj + `build/*.props`/`*.targets` |
| `packaging/GTABridge.VC.Templates/` | Templates package csproj |
| `templates/gtabridge-plugin/` | `dotnet new` template (source of that package) |

**Version:** `<Version>` lives in `Directory.Build.props`. `AssemblyVersion` deliberately stays at
`1.0.0.0`: the assembly is not strong-name signed and binding is by simple name, so bumping it in a
*minor* adds nothing and can break. What the user sees (banner and log) is
`FileVersion`/`InformationalVersion`.

**`Properties\AssemblyInfo.cs`:** it no longer exists. SDK-style projects generate the assembly
attributes (`AssemblyVersion`, `FileVersion`, `InformationalVersion`, `Title`…) from the `.csproj`
properties, so keeping the file by hand only produced duplicates (`CS0579`). If some day an attribute
the SDK does not generate is needed (`InternalsVisibleTo`, for example), it is added in a loose `.cs`,
**not** by reactivating `AssemblyInfo.cs`.

---

## 5. Known problems

| Symptom | Cause / solution |
|---|---|
| `MSB3644: no se encontraron las referencias para .NETFramework,Version=v4.8` | Missing the 4.8 *Developer Pack*. Install it or add `/p:TargetFrameworkRootPath=...`. |
| `MSB4236: El SDK "Microsoft.NET.Sdk" ... no se pudo encontrar` | VS MSBuild without the .NET SDK component. Use `dotnet build` (§2). |
| `Build error` in `Deploy`: *GTABRIDGE_GAME_FOLDER is not set* | Missing `local.props` or the environment variable (§3). |
| `Access denied` when deploying | The game is open. |
| The plugin loads an old version of the SDK | You only built the mod without `Deploy`: the target also copies the freshly built `GTABridge.dll`. If you still see it, check the `GameFolder` path. |

---

## 6. The loader (C++/CLI) — Visual Studio MSBuild

`GTABridgeLoader` has not been touched and is built separately (it does not enter the filtered solution):

```powershell
$MSB = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
& $MSB GTABridgeLoader\GTABridgeLoader.vcxproj /p:Configuration=Debug /p:Platform=Win32 `
  /p:PlatformToolset=v145 /p:WindowsTargetPlatformVersion=10.0.26100.0 `
  /p:OutDir="$env:TEMP\opencode\loader\" /v:minimal /nologo
```

- The `.vcxproj` asks for `v141` and SDK `10.0.17763.0`, which you probably do not have: pass
  `PlatformToolset` and `WindowsTargetPlatformVersion` with whatever is installed (`v145` /
  `10.0.26100.0` in VS 18).
- `OutDir` is mandatory because the project's is a fixed path that may not exist.
- Output: `GTABridgeLoader.asi` → copy it to the **root** of the game (next to `gta-vc.exe`), not to
  `GTABridge\`.

The compiled binary is versioned in `GTABridgeLoader\prebuilt\GTABridgeLoader.asi` so that the NuGet
package and CI can package it without the C++/CLI toolset. `release.ps1` copies the freshly built
binary there if it finds it and **fails** if there is none. `dotnet build -t:Deploy` copies it next to
`gta-vc.exe`; the end user does not download anything separately.

---

## 7. Starting a new mod

### With the template (recommended)

With the package published on nuget.org:

```powershell
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiMod --Author "Tu nombre"
```

If you work from the repo (or the package is not published yet), build the packages and install the
template from the local output (once per version):

```powershell
.\pack.ps1
$tpl = Get-ChildItem .\artifacts\GTABridge.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1
dotnet new install $tpl.FullName

dotnet new gtabridge-plugin -n MiMod --Author "Tu nombre"
```

The template adds `..\artifacts` as an additional source **only if the folder exists**, so a project
created at the **root** of the repo (`SDK\MiMod`) restores without touching anything. If you create it
in another folder, pass it the absolute path:

```powershell
dotnet new gtabridge-plugin -n MiMod --Artifacts C:\ruta\al\SDK\artifacts
```

In both cases, the project brings `PackageReference GTABridge.VC`, `Plugin.cs`, `.gitignore` and
`local.props.example`. Afterwards:

```powershell
cd MiMod
Copy-Item local.props.example local.props   # and edit the plugins folder
dotnet build -t:Deploy
```

### By hand

The **complete** `.csproj` is this:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net48</TargetFramework>
    <PlatformTarget>x86</PlatformTarget>
    <LangVersion>7.3</LangVersion>
    <OutputType>Library</OutputType>

    <AssemblyName>MiMod.net</AssemblyName>
    <AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>
  </PropertyGroup>

  <PropertyGroup Condition="Exists('..\artifacts')">
    <RestoreAdditionalProjectSources>$(RestoreAdditionalProjectSources);..\artifacts</RestoreAdditionalProjectSources>
  </PropertyGroup>

  <ItemGroup>
    <!-- Framework references: they do not travel inside a NuGet package. -->
    <Reference Include="System.Windows.Forms" />
    <Reference Include="System.Drawing" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="GTABridge.VC" Version="1.*" />
  </ItemGroup>
</Project>
```

`AssemblyName` and the `Reference`s are declared **also** here, not only in the package: on the first
`dotnet build`, MSBuild restores the package and evaluates the project in the same pass, so its
`.props`/`.targets` do not exist yet. Without these lines the first build would fail (`Keys` without
`System.Windows.Forms`) or would generate `MiMod.dll` instead of `MiMod.net.dll`. The package repeats
them as a safety net for the rest of the builds.

The `PackageReference` version is **floating** (`1.*`) on purpose: the template cannot pin itself to a
specific SDK version because it would fall behind on the next publication and the mod would compile
against an old API without warning. If you want to freeze it, change it in your project.

If the mod lives **inside this repo** (like the development plugins), do not use the package:
`ProjectReference` to `GTABridge\GTABridge.csproj`, `<GTABridgeDeploy>true</GTABridgeDeploy>` and
`<AssemblyName>X.net</AssemblyName>`; `Directory.Build.props` sets the rest.

### The plugin is a class

```csharp
using System.Windows.Forms;
using GTABridge;
using GTABridge.ViceCity;

[PluginInfo(Author = "yo", Version = "1.0", Id = "MiMod", Game = "VC")]
public class MiMod : VCPlugin
{
    public MiMod() { GameTicking += OnTick; }   // tick per frame, game thread

    private void OnTick()
    {
        if (IsKeyJustPressed(Keys.F5)) { /* ... */ }
    }
}
```

- **Do not call `VCPlugin.PluginInit()`**: the loader does it once per process before constructing the
  plugins. (The old `PluginVC\` scaffolding asked for it and that is why it was retired.)
- Tick → `GameTicking`; per-frame drawing → static events `GameEvents.Draw` / `GameEvents.DrawHud`
  (`Draw` goes before the game HUD, `DrawHud` after: use it for a HUD above the radar).
- Keys: `IsKeyJustPressed` / `IsKeyJustReleased` (real transitions), `IsKeyPressed` (state).
- Build with `dotnet build -t:Deploy` (§3) and launch the game from its folder.

---

## 8. Packaging the SDK (NuGet)

```powershell
.\pack.ps1                    # Release -> artifacts\
.\pack.ps1 -Version 1.0.0     # overrides <Version> in Directory.Build.props
```

| Package | Contents |
|---|---|
| `GTABridge.VC.<version>.nupkg` | `lib/net48/GTABridge.dll` + `.xml`, `build/` (`Deploy` target, `X.net.dll` name, framework references) and `build/native/` (EasyHook natives) |
| `GTABridge.VC.Templates.<version>.nupkg` | `dotnet new gtabridge-plugin` template |

`GTABridge.xml` is generated **only when packaging** (with `NoWarn=1591`), not in the normal build:
full summary coverage arrives in Phase 4.

### Onboarding from nuget.org (recommended)

```powershell
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiMod --Author "Tu nombre"
cd MiMod
Copy-Item local.props.example local.props
dotnet build -t:Deploy
```

The project restores `GTABridge.VC` from nuget.org; `artifacts\` is not needed.

### Onboarding with local packages (repo or offline)

If you work with a local build of the SDK (or there is no network), `GTABridge.VC` and
`GTABridge.VC.Templates` are built with `pack.ps1` and installed from `artifacts\`. The complete flow,
in order:

```powershell
.\pack.ps1                                      # artifacts\GTABridge.VC.*.nupkg
$tpl = Get-ChildItem .\artifacts\GTABridge.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1
dotnet new install $tpl.FullName

dotnet new gtabridge-plugin -n MiMod            # at the root: ..\artifacts is added if it exists
cd MiMod
Copy-Item local.props.example local.props       # and edit the game's plugins folder
dotnet build -t:Deploy
```

If the project does not live inside the repo, set the packages folder when creating it
(`--Artifacts C:\ruta\al\SDK\artifacts`). The template writes that path into the `.csproj` and only
adds the source if the folder exists:

```xml
<PropertyGroup Condition="Exists('C:\ruta\al\SDK\artifacts')">
  <RestoreAdditionalProjectSources>$(RestoreAdditionalProjectSources);C:\ruta\al\SDK\artifacts</RestoreAdditionalProjectSources>
</PropertyGroup>
```

There is no `nuget.config`: the global NuGet configuration is not touched, and the project restores
from nuget.org when `artifacts\` does not exist. The rest of the dependencies (`EasyHook`, `System.*`)
still come from nuget.org; "offline" here means *without publishing GTABridge*, not without a network.

---

## 9. Tests (outside the game)

`GTABridge.Tests` is an xUnit project (`net48`, x86) that checks what **does not** need
`gta-vc.exe`:

| Group | What it locks down |
|---|---|
| `MemoryTests` | reads/writes, bits, strings, `MakeNop`, `CallVirtualFunction` |
| `LayoutTests` | `_Size` sizes of the 60+ structs, field offsets and `Marshal.SizeOf` of the blittable ones |
| `ScriptingTests` | SCM encoding: tags 0x01..0x06, `GlobalVar`/`LocalVar`/`ScriptString` |
| `MathTests` | `CVector` component-by-component operators, `CRGBA`, `CMatrix` |
| `AddrTests` | embedded `offsets.json` table (round-trip, user space) |
| `PluginTests` | `SafeInvoke`, base class discovery and manifest rules |
| `DiagnosticsTests` | levels, retention, `GTABRIDGE_LOG*`, `GTABRIDGE_DISABLE`, duplicate cache |
| `SourceCompilerTests` | that a `.cs` plugin compiles against the SDK references; with a toolchain, that it supports modern C# |
| `AllocationTests` | that event dispatch and `Memory.CallFunction` allocate no memory (0 B/call) |
| `GameInfoTests` | unknown/nonexistent executable and, **if the game is present**, fingerprint and function bytes |

```powershell
dotnet test GTABridge.Tests\GTABridge.Tests.csproj
dotnet test GTABridge.Tests\GTABridge.Tests.csproj --filter "FullyQualifiedName~LayoutTests"
```

Tests that need the executable look for `GTABRIDGE_VC_EXE` and, failing that, the typical installation
path; when neither exists they **do not fail**: they are skipped. That is what lets CI
(`.github/workflows/ci.yml`, `windows-latest`) stay green without the game.

**Do not touch a type with native delegates in a test outside the game.** `CQuaternion`,
`CWheel`… initialize static fields with `Marshal.GetDelegateForFunctionPointer(0x4DFD30…)` and, outside
`gta-vc.exe`, that address is not mapped: a native AV (0xC0000005) occurs that `try/catch` **does not**
catch. The sizes of those types are checked with their constants (`LayoutTests`), which do not
initialize the class.

---

## 10. Release

```powershell
.\release.ps1 -Version 1.0.0                # tests + packages + zip + Studio (does not publish)
.\release.ps1 -Version 1.0.0 -Tag           # also creates the v1.0.0 tag
.\release.ps1 -Version 1.0.0 -Tag -Publish  # also creates the release draft with gh
.\release.ps1 -Version 1.0.0 -Update -Publish # replaces the assets of an already published release
```

The script requires a clean tree and the `master` branch, checks that the precompiled loader exists,
runs the tests, packages with `pack.ps1`, publishes GTABridge Studio with `pack-studio.ps1`,
publishes GTABridge Designer with `pack-designer.ps1` and leaves
`artifacts\GTABridge.VC-<version>.zip` with `GTABridgeLoader.asi` at the root and the `GTABridge\`
folder with the complete runtime. **The zip carries no factory mods**: neither smoke nor test projects.
It also leaves `GTABridgeLoader.asi` loose, `GTABridge.Studio-<version>.zip` and
`GTABridge.Designer-<version>.zip`. With `-Tag` it tags;
with `-Publish` it pushes the tag and opens the release draft on GitHub with `gh`, attaching the zip,
Studio, the designer, the loader and the `.nupkg`; the notes are reviewed and published by hand. With
`-Update` no tag is created: the artifacts are rebuilt and the assets of the existing release are
replaced.

> The branch of this worktree may not be called `master`: pass `-Branch "ete-okkk/SDK"` (or yours).

Before publishing there is a **human** gate that CI cannot cover:

1. In game, with `GTABRIDGE_SMOKE=1` (or pressing **F7**), `GTABridge.Smoke` writes `SMOKE OK`
   to the log (per-frame events, D3D8 overlay, one vehicle of each subtype and the per-frame
   allocations). The verdict **arrives a few seconds after** the checks: the allocation probe needs
   180 real frames, so do not close or pause the game as soon as you see the last check (the log warns
   with `midiendo asignaciones: …`). The gate is **< 64 KB/frame** (the measured reference is
   **3,176 B/frame** with six plugins); it can be tightened with `GTABRIDGE_SMOKE_MAX_ALLOC_KB=32` and
   the log always prints the current budget.
2. Saving and loading a save game, and entering/leaving a cutscene. With `GTABRIDGE_SMOKE=guided` the
   log leaves evidence of those steps (`RestartGame`, the freshly written `GTAVCsf#.b`, cutscene
   transitions and player state) to attach to the report.
3. Open the zip and check that it only carries `GTABridgeLoader.asi` and the `GTABridge\` folder:
   neither `GTABridge.Smoke.net.dll` nor any other factory `.net.dll`.
