# tools/CommandGen

Generates the `GTABridge.Gameplay` command catalog and its data catalogs:

- `GTABridge/Gameplay/Generated/NativeTable.g.cs` — the 1,436 VC 1.0 EN natives.
- `GTABridge/Gameplay/Generated/Enums.g.cs` — the Sanny enums that do not already exist in the SDK.
- `GTABridge/Gameplay/Generated/Models.g.cs` — peds and vehicles.
- `GTABridge/Gameplay/Generated/WeaponModels.g.cs` — the 37 weapon models.
- `GTABridge/Gameplay/Generated/ObjectModels.g.cs` — common objects.
- `GTABridge/Gameplay/Generated/Zones.g.cs` — the 44 zones of `info.zon`.
- `GTABridge/Gameplay/Generated/GxtKeys.g.cs` — the 2,449 GXT keys.
- `GTABridge/Gameplay/Generated/Commands/Ped.g.cs` and `Text.g.cs` — Phase 1 pilot:
  typed wrappers of the Sanny classes `Char` and `Text`, with `[Sanny]` and `CoveredBy`.
- `GTABridge/Gameplay/Generated/Commands/*.g.cs` — Phase 2: `Cutscene`, `CutsceneObject`,
  `ObjectPath`, `CardDecks`, `Debugger` and the rest of the classes with a typed wrapper.
- `docs/comandos-vc.md`, `docs/catalogos-vc.md` and `docs/coverage.json`.

Also, **`data/descriptions.json`** stores the hand-reviewed texts (summary, `param` and
`returns` in Spanish) of **the 637 generated wrappers**. Each summary is three or four sentences
(what it does, what it returns, when it is used and what limit it has). It does not generate a
separate file: it is emitted as XML documentation of the wrappers in `Generated/Commands/`, so
IntelliSense and the API reference show what the command does and what each argument means, not
just "Sanny X". A key that does not exist in the catalog or a misspelled parameter **makes
generation fail**.

It is a net8 tool, not part of the SDK (net48/x86). The generated files are committed; CI checks
that they are up to date.

## Usage

```powershell
# Regenerate after changing any snapshot or template
dotnet run --project tools\CommandGen -- --generate

# Check without writing (CI)
dotnet run --project tools\CommandGen -- --check

# Emit the 4,142 .ide objects instead of the 317 common ones
dotnet run --project tools\CommandGen -- --generate --objects=all

# Parser, naming and count tests
dotnet run --project tools\CommandGen -- --self-test

# Refresh everything (needs network and a VC 1.0 EN install)
dotnet run --project tools\CommandGen -- --refresh-data

# Only one source
dotnet run --project tools\CommandGen -- --refresh-sanny
dotnet run --project tools\CommandGen -- --refresh-game --game-root "D:\GTA Vice City"
```

`--refresh-sanny` downloads `vc.json` and `enums.json` from the pinned commit
`4ea6da3c50e25a4607df826dd1114b290549cfde` of `sannybuilder/library`. The full JSON is not
vendored: the snapshots (`data/natives.json`, `data/enums.json`) only store opcodes, names, types
and values, which are factual data, and do not copy descriptions or GXT text.

`--refresh-game` reads `data/default.ide`, `data/maps/**/*.ide`, `data/info.zon` and
`TEXT/american.gxt`. The game root is resolved in this order:

1. `--game-root`.
2. `GTABRIDGE_VC_ROOT`.
3. The parent of `GTABRIDGE_GAME_FOLDER` (the plugins folder).
4. `local.props`.
5. `C:\Program Files (x86)\Grand Theft Auto Vice City`.

## Data and rules

| Snapshot | Source | Content |
|---|---|---|
| `data/natives.json` | `vc/vc.json` (pinned commit) | opcode, name, class, member, arguments, flags |
| `data/enums.json` | `vc/enums.json` | enums and values; `null` is resolved with auto-increment |
| `data/models.json` | `.ide` | id, name, type and source file |
| `data/zones.json` | `info.zon` | zone keys (max. 7 characters) |
| `data/gxt-keys.json` | `american.gxt` (TKEY) | keys (max. 7 characters), never the text |
| `spec/verified.json` | **hand review** | commands exercised in a game session: `sanny`, `date`, `evidence` (log) and `how` |
| `data/descriptions.json` | **hand review** | summary, parameters and return in Spanish; emitted as the wrappers' XML |

- Models are resolved **by name** at runtime; the `.ide` id is only documented.
- Normalized-name collisions **make the generator fail**; one is not chosen at random.
- Enums that already exist in the SDK (`PedType`, `Weather`, `PickupType`, `GarageType`,
  `BlipColor`, `BlipDisplay`, `DayOrNight`, `GangId`) are not duplicated.
- `Font` is emitted as `TextFont` so it does not clash with `System.Drawing.Font`.
- `SfxMission` and `FileMode` are strings in Sanny: they are not generated as enums.
- Wrappers already covered by a curated member are omitted with `CoveredBy`
  (`CuratedCommandCoverage` in `EmitCommands.cs`) instead of duplicating the signature.
- The per-command status comes from three unambiguous sources: `Generated` (only the generator's
  wrapper), `Ported` (covered by a curated member) and `Verified` (there is an entry in
  `spec/verified.json`). `--check` fails if a `Verified` does not exist, has no class or belongs to
  an excluded class; **nothing** is marked just for compiling.
- A **C# type** emits a single file even if several Sanny classes feed it (`World` + `Weather`,
  `Audio` + `Sound`). Previously they overwrote each other.
- The output is deterministic and LF; `--check` also detects leftover `.cs` files in `Generated/`.

## Coverage audit

`verify-coverage.ps1` does not trust the generator: it cross-checks `data/natives.json`, the table
published in `docs/comandos-vc.md`, the `[Sanny]` attributes of `Generated/Commands/*.g.cs` and
the `CuratedCommandCoverage` signatures by reflection over `GTABridge.dll`. It fails if an
in-scope command is left without a wrapper or `CoveredBy`, if a `Generated`/`Ported`/`Verified`
status does not add up, if a curated signature no longer exists or if a `Verified` has no log.
Because the SDK is `net48`/`x86`, the script relaunches itself in 32-bit PowerShell.

```powershell
dotnet build GTABridge\GTABridge.csproj
.\tools\CommandGen\verify-coverage.ps1
```

It also checks the scope: the 608 commands without a class are out of scope (C# covers `if`,
`while`, variables and `Math`) and the snapshot does not bring opcodes `>= 0A00` (CLEO Redux
extensions).
