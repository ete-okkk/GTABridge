# VCGlobalVarDemo

Ejemplo mínimo de una **variable global propia** dentro del espacio de variables del
`main.scm` de Vice City: la crea, la lee, responde a su valor y sobrevive a guardar y cargar
la partida (sin ficheros propios).

## Qué demuestra

- **Crear**: la primera vez el slot está a cero y el mod escribe un *magic* en los 24 bits
  altos (`0x47564200`, "GVB"). En ese momento la variable "existe".
- **Leer**: cada frame relee el slot; al arrancar (partida nueva o save cargado) lo lee antes
  de nada.
- **Responder**: el valor es el progreso de una "misión" (0 a 3). Al llegar a 3 avisa de que
  está completada; si al cargar ya vale 3, dice "la misión ya estaba completada" en vez de
  ofrecerla otra vez.
- **Persistir**: `CTheScripts::SaveAllScripts` guarda el espacio de variables entero en la
  partida y `LoadAllScripts` lo restaura. No hay JSON, ni INI de estado, ni sidecar: el valor
  viaja dentro del save del juego.
- **No pisar al juego**: si el slot contiene algo que no es el magic, el mod lo marca como
  *ocupado* y no escribe. Si el juego lo sobrescribe después, lo detecta en caliente y se
  desactiva.

## Teclas

| Tecla | Acción |
|---|---|
| **F5** | Leer y mostrar el valor actual (no escribe). |
| **F11** | Avanzar la "misión" (0 → 1 → 2 → 3). |
| **Shift+F11** | Reiniciar la variable a 0. |

El arranque y cada tecla dejan una línea en el log `GTABridge\logs\gtabridge-*.log` con el
slot, el offset y el valor.

## Compilar y desplegar

```powershell
dotnet build VCGlobalVarDemo\VCGlobalVarDemo.csproj -c Release
```

Copia `VCGlobalVarDemo\bin\Release\VCGlobalVarDemo.net.dll` (y el `.pdb` si quieres) a la
carpeta de plugins, por ejemplo:

```text
C:\Program Files (x86)\Grand Theft Auto Vice City\GTABridge\
```

O, con `GameFolder` configurado en `local.props`:

```powershell
dotnet build VCGlobalVarDemo\VCGlobalVarDemo.csproj -c Release -t:Deploy
```

## Elegir el slot

El índice es el mismo que el `$n` de Sanny; el offset en bytes es `n * 4`.

Sin `VCGlobalVarDemo.ini` usa el **primer global por encima del espacio original del juego**
(`$8584` con un `main.scm` de 51.204 bytes de variables, `$12800` es el último). Ese rango es
seguro porque el script original no puede referenciar índices mayores que
`34336 / 4 - 1 = 8583`: su espacio de variables mide 34.336 bytes.

Para forzar otro slot, crea `VCGlobalVarDemo.ini` junto al `.net.dll`:

```ini
; 0 o ausente = automatico
slot=8584
```

Con el `main.scm` **original** (34.336 bytes de variables) no hay hueco por encima del juego:
el mod avisa por el log y usa el último global, que puede ser una variable del juego. Ahí lo
limpio es declarar la variable en el `main.scm` (Sanny) y compilar; el mod no puede crear
espacio nuevo en un `main.scm` ya compilado.

## Slots concretos ($300, $301, $302, $303…)

Un slot no se crea: el array de variables lo fija el `main.scm` y `$n` existe siempre en el
offset `n * 4`. Elegir `$300` es **reclamar** ese hueco, igual que
`SCM.bind({ MI_VAR: 300 })` en CLEO Redux: no reserva nada, solo le pone nombre.

- En el `main.scm` original de VC el juego asigna `$2..$8583`; `$300`–`$303` son casi seguro
  variables del juego. No las uses ahí.
- En un `main.scm` propio (como el de 51.204 bytes de este ejemplo) puedes usar slots bajos
  que ese script no referencie, pero es una propiedad de ese `main.scm`, no una garantía: los
  scripts de misión originales también comparten el mismo array.
- La opción sin tocar el `main.scm` es el arena por encima de `$8583`, que es lo que usa el mod.

Para leerlas por nombre, el helper del SDK (`GTABridge.Gameplay.ScriptGlobals`) ya hace el
`* 4`, la validación de rango y el registro de slots reclamados:

```csharp
private static readonly ScriptBindings Vars = ScriptGlobals.Bind("MiMod")
    .Add("stage", 300)
    .Add("flag_a", 301);

// $n -> offset n * 4, con validación en cada acceso
Vars["stage"].Value = 2;
int stage = Vars["stage"].Value;
```

O una propiedad por slot, si prefieres el acceso directo:

```csharp
private static int MissionStage
{
    get { return ScriptGlobals.GetInt(300); }
    set { ScriptGlobals.SetInt(300, value); }
}
```

Documentado en `docs/comandos-gameplay.md` §5.16.

## Verificado en partida

2026-12-06, log `gtabridge-2026-12-06_221644.log`: `$8584` creada a las 22:16:49, **F11**
hasta 3, guardado a las 22:17:13 y cargado a las 22:17:18 con "cargada con valor 3". El save
guarda `0x47564203` en el slot (magic + 3).


## Prueba de persistencia (la que cierra el ejemplo)

1. Carga una partida (o empieza una nueva). Debe salir "Variable propia creada: $8584" o
   "Variable propia $8584 = N/3".
2. Pulsa **F11** tres veces: 1/3, 2/3 y "MISIÓN COMPLETADA".
3. Guarda con el menú del juego (no hace falta que sea autoguardado).
4. Vuelve al menú principal y carga la misma partida (o cierra el juego y vuelve a entrar).
5. Debe salir "La misión ya estaba completada ($8584 = 3)." Pulsa **F5** para confirmar.
6. **Shift+F11** la deja a 0 y vuelve a empezar.

Si en el paso 5 sale "Variable propia creada" otra vez, el valor no estaba entrando en el
save: revisa que el slot sea el mismo (mira el log de las dos sesiones) y que la partida se
haya guardado de verdad.

## Dónde está el código

- `GlobalVariable.cs`: la variable (magic, detección de ocupado/perdido y lectura del INI). El
  acceso al slot y las validaciones de rango los pone el SDK
  (`GTABridge.Gameplay.ScriptGlobals`), no el demo.
- `GlobalVarDemoScript.cs`: el `Script` con el bucle de teclas y las respuestas.

La variable se lee en `Main`, **no** en `OnRestart`: al cargar, `RestartGame` se dispara antes
de que `LoadAllScripts` restaure el espacio de variables, así que `OnRestart` vería el save
todavía sin cargar. `Main` empieza en el frame siguiente, ya con los valores restaurados.
