# Depurar un plugin de GTABridge

Una AV nativa (`0xC0000005`) **no la captura `try/catch`** en .NET Framework 4 (regla 13 de
[`gotchas.md`](gotchas.md)). Por eso el SDK está pensado para dejar rastro antes de que el proceso
muera: log, breadcrumbs y minidump. Esta guía cubre las dos rutas: depurador para la lógica y
artefactos para el fallo nativo.

## 0. Antes de tocar el depurador

1. **Compila en `Debug` y despliega**: los `.pdb` de `GTABridge.dll` y de tu `X.net.dll` se copian a
   la carpeta de plugins. Sin ellos, el depurador solo enseña direcciones.
2. **Arranca el juego desde su carpeta** (no desde otro directorio de trabajo): así encuentra
   `models/`, `audio/` y la carpeta `GTABridge`.
3. **Confirma que el SDK cargó**. En `GTABridge\logs\gtabridge-<fecha>.log` debe estar la cabecera con
   la versión, el fingerprint `exact` y la lista de plugins. Si no aparece nada, mira
   `%TEMP%\GTABridge.startup.log` (traza de arranque, se reescribe en cada inicio).

```powershell
# Bucle normal: compila, despliega y relanza al guardar
.\dev.ps1

# Solo compilar/desplegar (sin lanzar el juego)
.\dev.ps1 -Once -NoLaunch

# Arrancar con el smoke automático
.\dev.ps1 -Once -Smoke

# Smoke guiado: checklist + evidencia de guardar/cargar, cutscene y Wasted/Busted
$env:GTABRIDGE_SMOKE = 'guided'
.\dev.ps1
```

## 1. Adjuntar Visual Studio

**Opción A — adjuntar al juego ya arrancado** (vale para `OnTick`, `OnDraw`, teclas y eventos que
ocurren después de cargar partida):

1. Arranca `gta-vc.exe` normalmente.
2. En Visual Studio: *Depurar → Adjuntar al proceso…* → `gta-vc.exe`.
3. En *Adjuntar a* elige **Administrado (v4.x)**. Si además necesitas ver el frame nativo que llamó
   al wrapper, elige **Administrado + Nativo** (las funciones de `gta-vc.exe` saldrán sin nombres:
   el binario de 2003 no trae símbolos).

**Opción B — lanzarlo desde Visual Studio** (para parar en el constructor o en `PluginInit`):

1. Propiedades del proyecto → *Depurar* → *Iniciar programa externo* = `...\gta-vc.exe`,
   *Directorio de trabajo* = la carpeta del juego.
2. *Depurar → Iniciar depuración*.

Si el CLR arranca dentro del proceso nativo antes de que VS se enganche, usa el truco explícito en
el constructor del plugin (o en la primera línea de `OnTick`):

```csharp
#if DEBUG
if (!System.Diagnostics.Debugger.IsAttached)
    System.Diagnostics.Debugger.Launch();   // elige la instancia de VS en el diálogo
#endif
```

> `Debugger.Launch()` abre un diálogo cada vez. Protégelo con una variable de entorno propia
> (`if (Environment.GetEnvironmentVariable("MIMOD_DEBUG") == "1")`) para no molestar al resto del
> equipo.

**Just My Code**: déjalo activado. Desactivarlo mete en la pila todo el runtime y el marshalling y
hace ilegible un `OnTick`. Solo lo necesitas si estás depurando dentro del SDK y quieres ver los
frames de `Memory.CallFunction`.

## 2. Dónde poner breakpoints

| Qué | Dónde | Nota |
|---|---|---|
| Lógica por frame | `OnTick` | Se dispara ~30 veces/s: pon la condición en el `if` de la tecla, no un breakpoint suelto |
| HUD | `OnDraw`/`DrawHud` | Igual: rompe solo cuando `Game.Input.IsKeyJust(...)` sea true |
| Arranque | Constructor del plugin, `PluginInit` | Corre una sola vez, antes de que haya partida |
| Eventos | Handler de `GameEvents.Wasted`, `RestartGame`… | Útil para guardado/cutscene |
| Wrapper nativo | El método de `GTABridge.ViceCity` que llama | Comprueba antes los punteros: un `null` aquí es una AV, no una excepción |

Un breakpoint en `OnTick` **congela el juego**, no la consola. Si el juego se queda en negro con el
depurador parado, es lo esperado: pulsa *Continuar*.

## 3. Cuando el fallo es una AV nativa

El depurador se para con `0xC0000005` y una pila sin nombres. Para que se pare **en el punto exacto**
(y no solo cuando Windows mata el proceso):

- *Depurar → Ventanas → Configuración de excepciones → Excepciones Win32* → marca
  `0xC0000005 Access violation`.
- Con *Administrado + Nativo* verás el último frame nativo; con solo administrado, el último wrapper
  de C# que llamó.

El orden de investigación es siempre el mismo:

1. **Lee el breadcrumb**. El log y `context.txt` guardan las últimas ~200 acciones con el plugin y la
   función. La última línea es lo que se estaba intentando cuando murió.
2. **Valida el puntero antes de volver a llamar**: `Memory.IsReadable(ptr, tamaño)`,
   `Memory.IsValidPointer(ptr)`, `Memory.TryReadPointer(...)`. No envuelvas la llamada en
   `try/catch`: no sirve y esconde el siguiente fallo.
3. **Añade el breadcrumb que falta** (`Diagnostics.Breadcrumb("MiMod: ...")`) antes de la llamada
   peligrosa y repite. Un breadcrumb por llamada nativa, no por línea.
4. Si el fallo está en un layout (offset/tamaño/vtable), contrástalo con
   [`cobertura-vc.md`](cobertura-vc.md) y con el método de [`verificacion.md`](verificacion.md).

## 4. Minidump y artefactos del crash

Con `GTABRIDGE_MINIDUMP` activado (por defecto), una AV deja en `GTABridge\logs\` una carpeta
`crash-<AAAAMMDD-HHMMSS>\` con:

| Fichero | Contenido |
|---|---|
| `dump.dmp` | Minidump con pilas, módulos y el registro de excepción |
| `session.log` | Copia del log de la sesión (no se pierde al morir el proceso) |
| `context.txt` | Versión, fingerprint, plugins cargados y breadcrumbs en texto |

Para analizarlo: *Archivo → Abrir → Archivo* en VS, o `windbg -z dump.dmp`. Selecciona
**depuración administrada** si el fallo está en C#; para la pila nativa hace falta el modo mixto.
El dump es `MiniDumpNormal`: tienes pilas y módulos, pero **no** memoria completa, así que los
locales pueden faltar. Para eso está el breadcrumb y el log, no el dump.

`GTABRIDGE_MINIDUMP=0` desactiva la escritura si otro depurador ya está enganchado o si el disco está
lleno.

## 5. Bisección sin borrar archivos

| Variable | Efecto |
|---|---|
| `GTABRIDGE_SAFEMODE=1` | Carga el SDK pero **no instala hooks ni plugins**. Separa "falla el SDK" de "falla un mod" |
| `GTABRIDGE_DISABLE=MiMod,OtroMod` | Omite esos plugins (por `Id` o nombre de clase). El resto carga normal |
| `GTABRIDGE_TRACE_OPCODES=1` | Breadcrumb con el número de opcode antes de cada comando de `GTABridge.Gameplay`: el dump/log dice **qué opcode** cayó, no solo qué método |
| `GTABRIDGE_LOGLEVEL=Debug` | Añade detalle de settings, hooks y carga |
| `GTABRIDGE_LOGLEVEL=Trace` | Todo; útil para ver el orden exacto de eventos |
| `GTABRIDGE_LOG=0` | Sin fichero (solo consola) |
| `GTABRIDGE_LOGDIR=<ruta>` | Cambia la carpeta del log |
| `GTABRIDGE_CONSOLE=0` | No abre la consola del SDK |
| `GTABRIDGE_CONSOLE_STYLE=plain\|color` | Quita o fuerza los colores ANSI/VT de la consola (`NO_COLOR` también los quita) |
| `GTABRIDGE_ALLOWPATCHEDEXE=1` | Permite instalar hooks con un ejecutable que no coincide con el fingerprint (solo para diagnosticar) |

Empieza por `GTABRIDGE_SAFEMODE=1`. Si con safe mode no falla y con un solo plugin sí, el culpable está
identificado sin tocar el juego. El log dice qué plugins se omitieron y por qué.

## 6. Fallos frecuentes y qué mirar

| Síntoma | Causa probable | Dónde mirar |
|---|---|---|
| El juego arranca pero el SDK no hace nada | Fingerprint distinto (no es VC 1.0 EN) o `.asi` no cargado | Cabecera del log y `%TEMP%\GTABridge.startup.log` |
| `MiMod` no aparece en el log | El DLL no se llama `MiMod.net.dll`, `MinSdk` es mayor o lo omite una dependencia | Log de `PluginsLoader` |
| `MissingMethodException` al cargar | Plugin compilado contra un SDK más nuevo que el desplegado | Recompila el mod **con** `-t:Deploy` (copia `GTABridge.dll`) |
| Nada de HUD ni teclas | El plugin no implementa `IPlugin` o se desactivó en runtime | Log y `GameEvents.IsPluginEnabled` |
| Cuelgue al guardar/cargar o en cutscene | Ruta poco ejercitada; breadcrumb del último evento | Log + smoke guiado |
| Funciona sin depurador y falla con él | Cambio de tiempos: el bug es una carrera | Log con `Trace`, no el depurador |
| La consola no sale | `GTABRIDGE_CONSOLE=0` o el juego se lanzó sin consola | Variable de entorno |

## 7. Qué adjuntar a un reporte

Sigue [`reportar-bug.md`](reportar-bug.md): versión del log, mod + otros plugins, pasos, esperado vs
real, reproducibilidad y la carpeta `crash-*` completa (o el log y `context.txt`). Sin eso, un AV es
"a mí me peta" y no hay nada que investigar.
