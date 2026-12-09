# GTABridge Designer

Design host for GTABridge forms. It opens a plugin's `*.Designer.cs` with the `UiKit` controls in
the toolbox, without hiding assemblies, without choosing a `bin` folder and without the workarounds
of a generic designer.

> **Status: 0.1.0 skeleton (D1.0–D1.2).** The command line, the window, the project host and the
> design surface work: the project is built, its assemblies are resolved from the output, and the
> compiled form opens on a `DesignSurface` with the `UiKit` toolbox and a property grid. Saving to
> `*.Designer.cs` (D1.4) is the next step. The plan, the diagnosis of the previous designer and the
> compatibility contract are in [`TASKS.md`](../../TASKS.md) §8.

## Why its own host

The plugins, `GTABridge.dll` and `EasyHook` are marked **x86** (`32BITREQUIRED`). A 64-bit designer
cannot load them, so the `UiKit` controls never appear in its toolbox. This host is **32-bit** on
purpose, and that is also why it runs as **DPI-unaware** like `gta-vc.exe`: the canvas has to show
the same pixels as the game.

## Requirements

- Windows 10/11.
- **.NET Framework 4.8** (already present on Windows 10/11).
- The .NET SDK only to build this tool, not to run it.
- The mod project must follow the designability contract in `TASKS.md` §8.5 (layout in
  `InitializeComponent`, `partial class`, parameterless constructor, no game calls in it).

## Build and test

```powershell
dotnet build tools\Designer\GTABridge.Designer\GTABridge.Designer.csproj
dotnet test  tools\Designer\GTABridge.Designer.Tests\GTABridge.Designer.Tests.csproj
```

Both projects inherit `net48` and `x86` from the repo's `Directory.Build.props`, so the tests run on
the same runtime as the designer and the game. They are **not** part of `GTABridge.Managed.slnf`:
the SDK build does not depend on this tool.

## Run

```powershell
tools\Designer\GTABridge.Designer\bin\Debug\GTABridge.Designer.exe --project <path.csproj> --form <path.Designer.cs>
```

| Option | Meaning |
|---|---|
| `--project` | Plugin or test project to build and design against. |
| `--form` | `*.Designer.cs` to open. Requires `--project`. |
| `--configuration` | `Debug` (default) or `Release`, used by the project host. |
| `--help`, `-h`, `/?` | Usage text. |
| `--version` | Version. |

Without arguments the window opens without a target. `--help`, `--version` and command line errors
also show a dialog, because the tool is usually launched from Explorer or Studio and a `WinExe` has
no console to write to. Errors exit with code `2`.

## Project host

`ProjectHost` runs `dotnet build <project> -c <configuration>` in the project folder and then
`dotnet msbuild -getProperty:TargetPath -getProperty:AssemblyName`, so it uses the path the compiler
actually produced: `bin\Debug` with flat output (the GTABridge convention), `bin\Debug\net48` with
the default layout, or whatever the project configures. A failed build becomes a
`DesignerException` with the last 20 lines of the log; there is no guessing of a `bin` folder and
no Configuration dialog.

`AssemblyResolver` then resolves the plugin's dependencies (`GTABridge.dll`, `UiKit.dll`, …) from
that same output folder while the designer is open, and stops on `Dispose`.

## The window

`GTABridge.Designer.exe --project MiUI.csproj --form MiForm.Designer.cs` builds the project and then:

- **Toolbox** — `Windows Forms` plus one category per assembly in the output that contains controls
  (`UiKit`: `UiButton`, `UiCard`, `UiList`, …). Double click an item to add it to the form. Forms are
  not listed: you design a form, you do not drop one on another.
- **Canvas** — the compiled form on a `DesignSurface`, with the same layout the game runs. Selection,
  move, resize and snap lines come from the framework designer.
- **Properties** — the standard grid for the selected control (`Style`, `Items`, …).
- **Status bar** — loaded type, number of controls, output folder and the 32-bit host.

If the form constructor is not design-safe (it touches `Player`, `Game` or a native address), the
canvas falls back to a plain `Form` and the reason is shown; the process does not crash. Changes are
in memory for now: saving them to `*.Designer.cs` is D1.4.

## Tests

```powershell
dotnet test tools\Designer\GTABridge.Designer.Tests\GTABridge.Designer.Tests.csproj

# Includes the two real-project tests: builds the project and loads its form type.
$env:GTABRIDGE_DESIGNER_PROJECT = 'C:\...\MiUI\MiUI.csproj'
dotnet test tools\Designer\GTABridge.Designer.Tests\GTABridge.Designer.Tests.csproj
```

The real-project tests skip themselves when `GTABRIDGE_DESIGNER_PROJECT` is not set: CI has no
plugin to build.

## Layout

```
tools/Designer/
├── GTABridge.Designer.Core/    net48, x86: command line, project host, resolver, design host, toolbox
├── GTABridge.Designer/         net48, x86, WinForms: the window (GTABridge.Designer.exe)
└── GTABridge.Designer.Tests/   net48, x86: xUnit
```

`GTABridge.dll` is loaded by reflection from the project output, never referenced at compile time,
so the designer keeps working when the SDK version changes.
