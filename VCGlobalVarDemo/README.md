# VCGlobalVarDemo

Minimal example of a **global variable of your own** inside the variable space of Vice City's
`main.scm`: it creates it, reads it, responds to its value and survives saving and loading the game
(without its own files).

## What it demonstrates

- **Create**: the first time the slot is zero and the mod writes a *magic* in the top 24 bits
  (`0x47564200`, "GVB"). At that point the variable "exists".
- **Read**: every frame it re-reads the slot; on startup (new game or loaded save) it reads it
  before anything else.
- **Respond**: the value is the progress of a "mission" (0 to 3). When it reaches 3 it announces
  that it is complete; if it is already 3 when loading, it says "the mission was already complete"
  instead of offering it again.
- **Persist**: `CTheScripts::SaveAllScripts` saves the whole variable space in the game save and
  `LoadAllScripts` restores it. There is no JSON, no state INI, no sidecar: the value travels
  inside the game's save.
- **Not stepping on the game**: if the slot contains something that is not the magic, the mod marks
  it as *busy* and does not write. If the game overwrites it later, it detects it live and
  deactivates itself.

## Keys

| Key | Action |
|---|---|
| **F5** | Reads and shows the current value (does not write). |
| **F11** | Advances the "mission" (0 → 1 → 2 → 3). |
| **Shift+F11** | Resets the variable to 0. |

Startup and each key leave a line in the `GTABridge\logs\gtabridge-*.log` log with the slot, the
offset and the value.

## Build and deploy

```powershell
dotnet build VCGlobalVarDemo\VCGlobalVarDemo.csproj -c Release
```

Copy `VCGlobalVarDemo\bin\Release\VCGlobalVarDemo.net.dll` (and the `.pdb` if you want) to the
plugins folder, for example:

```text
C:\Program Files (x86)\Grand Theft Auto Vice City\GTABridge\
```

Or, with `GameFolder` configured in `local.props`:

```powershell
dotnet build VCGlobalVarDemo\VCGlobalVarDemo.csproj -c Release -t:Deploy
```

## Choosing the slot

The index is the same as Sanny's `$n`; the offset in bytes is `n * 4`.

Without `VCGlobalVarDemo.ini` it uses the **first global above the game's original space**
(`$8584` with a `main.scm` of 51,204 bytes of variables, `$12800` is the last one). That range is
safe because the original script cannot reference indices greater than
`34336 / 4 - 1 = 8583`: its variable space measures 34,336 bytes.

To force another slot, create `VCGlobalVarDemo.ini` next to the `.net.dll`:

```ini
; 0 o ausente = automatico
slot=8584
```

With the **original** `main.scm` (34,336 bytes of variables) there is no gap above the game: the
mod warns in the log and uses the last global, which may be a game variable. There the clean
thing is to declare the variable in `main.scm` (Sanny) and compile; the mod cannot create new
space in an already compiled `main.scm`.

## Specific slots ($300, $301, $302, $303…)

A slot is not created: the variable array is fixed by `main.scm` and `$n` always exists at offset
`n * 4`. Choosing `$300` is **claiming** that gap, just like `SCM.bind({ MI_VAR: 300 })` in CLEO
Redux: it reserves nothing, it only gives it a name.

- In VC's original `main.scm` the game assigns `$2..$8583`; `$300`–`$303` are almost certainly
  game variables. Do not use them there.
- In your own `main.scm` (like the 51,204-byte one in this example) you can use low slots that
  script does not reference, but that is a property of that `main.scm`, not a guarantee: the
  original mission scripts also share the same array.
- The option without touching `main.scm` is the area above `$8583`, which is what the mod uses.

To read them by name, the SDK helper (`GTABridge.Gameplay.ScriptGlobals`) already does the
`* 4`, the range validation and the registry of claimed slots:

```csharp
private static readonly ScriptBindings Vars = ScriptGlobals.Bind("MiMod")
    .Add("stage", 300)
    .Add("flag_a", 301);

// $n -> offset n * 4, with validation on every access
Vars["stage"].Value = 2;
int stage = Vars["stage"].Value;
```

Or one property per slot, if you prefer direct access:

```csharp
private static int MissionStage
{
    get { return ScriptGlobals.GetInt(300); }
    set { ScriptGlobals.SetInt(300, value); }
}
```

Documented in `docs/comandos-gameplay.md` §5.16.

## Verified in a game session

2026-12-06, log `gtabridge-2026-12-06_221644.log`: `$8584` created at 22:16:49, **F11** up to 3,
saved at 22:17:13 and loaded at 22:17:18 with "cargada con valor 3". The save stores `0x47564203`
in the slot (magic + 3).


## Persistence test (the one that closes the example)

1. Load a save (or start a new one). It should print "Custom variable created: $8584" or
   "Custom variable $8584 = N/3".
2. Press **F11** three times: 1/3, 2/3 and "MISSION COMPLETE".
3. Save with the game menu (it does not have to be an autosave).
4. Go back to the main menu and load the same save (or close the game and come back in).
5. It should print "The mission was already completed ($8584 = 3)." Press **F5** to confirm.
6. **Shift+F11** sets it back to 0 and starts over.

If in step 5 "Variable propia creada" appears again, the value was not making it into the save:
check that the slot is the same (look at the log of both sessions) and that the game was actually
saved.

## Where the code is

- `GlobalVariable.cs`: the variable (magic, busy/lost detection and INI reading). Slot access and
  range validations are provided by the SDK (`GTABridge.Gameplay.ScriptGlobals`), not by the demo.
- `GlobalVarDemoScript.cs`: the `Script` with the key loop and the responses.

The variable is read in `Main`, **not** in `OnRestart`: when loading, `RestartGame` fires before
`LoadAllScripts` restores the variable space, so `OnRestart` would see the save still not loaded.
`Main` starts on the next frame, with the values already restored.
