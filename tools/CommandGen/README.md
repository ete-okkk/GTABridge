# tools/CommandGen

Genera el catálogo de comandos de `GTABridge.Gameplay` y sus catálogos de datos:

- `GTABridge/Gameplay/Generated/NativeTable.g.cs` — los 1.436 nativos de VC 1.0 EN.
- `GTABridge/Gameplay/Generated/Enums.g.cs` — los enums de Sanny que no existen ya en el SDK.
- `GTABridge/Gameplay/Generated/Models.g.cs` — peds y vehículos.
- `GTABridge/Gameplay/Generated/WeaponModels.g.cs` — los 37 modelos de arma.
- `GTABridge/Gameplay/Generated/ObjectModels.g.cs` — objetos comunes.
- `GTABridge/Gameplay/Generated/Zones.g.cs` — las 44 zonas de `info.zon`.
- `GTABridge/Gameplay/Generated/GxtKeys.g.cs` — las 2.449 claves del GXT.
- `GTABridge/Gameplay/Generated/Commands/Ped.g.cs` y `Text.g.cs` — piloto de la Fase 1:
  wrappers tipados de las clases Sanny `Char` y `Text`, con `[Sanny]` y `CoveredBy`.
- `GTABridge/Gameplay/Generated/Commands/*.g.cs` — Fase 2: `Cutscene`, `CutsceneObject`,
  `ObjectPath`, `CardDecks`, `Debugger` y el resto de clases con wrapper tipado.
- `docs/comandos-vc.md`, `docs/catalogos-vc.md` y `docs/coverage.json`.

Además, **`data/descriptions.json`** guarda los textos revisados a mano (resumen, `param` y
`returns` en español) de **los 637 wrappers generados**. Cada resumen ocupa tres o cuatro frases
(qué hace, qué devuelve, cuándo se usa y qué límite tiene). No genera un fichero aparte: se emite como
documentación XML de los wrappers de `Generated/Commands/`, así que IntelliSense y la referencia API
muestran qué hace el comando y qué significa cada argumento, no solo «Sanny X». Una clave que no
exista en el catálogo o un parámetro mal escrito **hacen fallar la generación**.

Es una herramienta net8, no forma parte del SDK (net48/x86). Los ficheros generados se
commitean; la CI comprueba que están al día.

## Uso

```powershell
# Regenerar tras cambiar cualquier snapshot o plantilla
dotnet run --project tools\CommandGen -- --generate

# Comprobar sin escribir (CI)
dotnet run --project tools\CommandGen -- --check

# Emitir los 4.142 objetos de los .ide en vez de los 317 comunes
dotnet run --project tools\CommandGen -- --generate --objects=all

# Pruebas del parser, los nombres y los conteos
dotnet run --project tools\CommandGen -- --self-test

# Refrescar todo (requiere red y una instalación de VC 1.0 EN)
dotnet run --project tools\CommandGen -- --refresh-data

# Solo una fuente
dotnet run --project tools\CommandGen -- --refresh-sanny
dotnet run --project tools\CommandGen -- --refresh-game --game-root "D:\GTA Vice City"
```

`--refresh-sanny` descarga `vc.json` y `enums.json` del commit fijado
`4ea6da3c50e25a4607df826dd1114b290549cfde` de `sannybuilder/library`. No se vendoriza el JSON
completo: los snapshots (`data/natives.json`, `data/enums.json`) solo guardan opcodes, nombres,
tipos y valores, que son datos factuales, y no copian descripciones ni texto del GXT.

`--refresh-game` lee `data/default.ide`, `data/maps/**/*.ide`, `data/info.zon` y
`TEXT/american.gxt`. La raíz del juego se resuelve en este orden:

1. `--game-root`.
2. `GTABRIDGE_VC_ROOT`.
3. El padre de `GTABRIDGE_GAME_FOLDER` (la carpeta de plugins).
4. `local.props`.
5. `C:\Program Files (x86)\Grand Theft Auto Vice City`.

## Datos y reglas

| Snapshot | Fuente | Contenido |
|---|---|---|
| `data/natives.json` | `vc/vc.json` (commit fijado) | opcode, nombre, clase, miembro, argumentos, flags |
| `data/enums.json` | `vc/enums.json` | enums y valores; `null` se resuelve con auto-incremento |
| `data/models.json` | `.ide` | id, nombre, tipo y fichero de origen |
| `data/zones.json` | `info.zon` | claves de zona (máx. 7 caracteres) |
| `data/gxt-keys.json` | `american.gxt` (TKEY) | claves (máx. 7 caracteres), nunca el texto |
| `spec/verified.json` | **revisión a mano** | comandos ejercitados en partida: `sanny`, `date`, `evidence` (log) y `how` |
| `data/descriptions.json` | **revisión a mano** | resumen, parámetros y retorno en español; se emite como XML de los wrappers |

- Los modelos se resuelven **por nombre** en runtime; el id del `.ide` solo se documenta.
- Las colisiones de nombre normalizado **hacen fallar el generador**; no se elige una al azar.
- Los enums que ya existen en el SDK (`PedType`, `Weather`, `PickupType`, `GarageType`,
  `BlipColor`, `BlipDisplay`, `DayOrNight`, `GangId`) no se duplican.
- `Font` se emite como `TextFont` para no chocar con `System.Drawing.Font`.
- `SfxMission` y `FileMode` son strings en Sanny: no se generan como enums.
- Los wrappers que ya cubre un miembro curado se omiten con `CoveredBy` (`CuratedCommandCoverage`
  en `EmitCommands.cs`) en vez de duplicar la firma.
- El estado por comando sale de tres fuentes inequívocas: `Generated` (solo el wrapper del
  generador), `Ported` (lo cubre un miembro curado) y `Verified` (hay una entrada en
  `spec/verified.json`). `--check` falla si un `Verified` no existe, no tiene clase o es de una
  clase excluida; **no** se marca nada por compilar.
- Un **tipo C#** emite un solo fichero aunque lo alimenten varias clases Sanny (`World` +
  `Weather`, `Audio` + `Sound`). Antes se pisaban entre sí.
- La salida es determinista y LF; `--check` también detecta `.cs` sobrantes en `Generated/`.

## Auditoría de cobertura

`verify-coverage.ps1` no confía en el generador: cruza `data/natives.json`, la tabla publicada en
`docs/comandos-vc.md`, los atributos `[Sanny]` de `Generated/Commands/*.g.cs` y las firmas de
`CuratedCommandCoverage` por reflexión sobre `GTABridge.dll`. Falla si un comando en alcance queda
sin wrapper ni `CoveredBy`, si un estado `Generated`/`Ported`/`Verified` no cuadra, si una firma
curada ya no existe o si un `Verified` no tiene log. Como el SDK es `net48`/`x86`, el script se
relanza solo en el PowerShell de 32 bits.

```powershell
dotnet build GTABridge\GTABridge.csproj
.\tools\CommandGen\verify-coverage.ps1
```

Comprueba también el alcance: los 608 comandos sin clase quedan fuera (C# cubre `if`, `while`,
variables y `Math`) y el snapshot no trae opcodes `>= 0A00` (extensiones de CLEO Redux).
