# Changelog

Formato basado en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/).
El proyecto usa versionado semántico para los paquetes (`GTABridge.VC`).

## [1.0.4] - 2026-12-06

### Añadido

- **`GTABridge.Gameplay.ScriptGlobals`**: acceso validado a las variables globales `$n` del
  `main.scm` (`GetInt`/`SetInt`/`GetFloat`/`SetFloat` y variantes `Try*`), con el rango real
  leído de la cabecera (`VariableSpace`, `LastSlot`, `IsValidSlot`, `IsSafeSlot`) y un registro
  por proceso para reclamar slots y no chocarse entre plugins (`Claim`, `Bind`,
  `ScriptVariable`, `ScriptBindings`). Es el equivalente de `SCM.readVar`/`writeVar`/`bind` de
  CLEO Redux. 25 tests nuevos (187 en total). El demo `VCGlobalVarDemo` pasa a usar el helper.

### Notas

- Verificado en partida con `VCGlobalVarDemo` (`gtabridge-2026-12-06_225648.log`): crea `$8584`
  con el magic y lo recupera al cargar con valor 3 (`varSpace=51204`); el ciclo completo de
  pulsar **F11**, guardar y cargar ya estaba cerrado con `gtabridge-2026-12-06_221644.log`.
- `GameplayRuntime` se suscribe a `InitGame` al cargar los plugins: así el primer `OnTick` ya
  sabe que hay partida y `ScriptGlobals` puede leer la cabecera del `main.scm` sin esperar al
  `GameProcess` del final del frame.

## [1.0.3] - 2026-12-06

### Añadido

- **GTABridge Studio 0.4.0.** El asistente deja elegir la base de *Vacío*: `Plugin`
  (`VCPlugin, IPlugin` con `OnTick`/`OnDraw`/`Shutdown`) o `Script` (corrutina con `Main` y
  `Wait`). Misión, vehículo y HUD siguen siendo `Script`; el combo se deshabilita con ellos. El
  modo headless acepta `--base plugin|script`. 146 tests.

### Corregido

- **`Script` sobrevive a volver al menú y empezar otra partida.** `CGame::Shutdown` (el evento
  `ExitGame`) también se ejecuta al volver al frontend; la clase base se desuscribía y solo
  escuchaba `RestartGame`, que es el camino de *cargar partida*, no el de *partida nueva*
  (`InitGame`). Ahora escucha los dos, no se desuscribe en `Shutdown` y, como red de seguridad,
  reinicia `Main` si `GameEvents.GameGeneration` cambió aunque el evento se haya perdido. Ver
  §5.35 de `docs/gameplay-implementacion.md`.
- **`Game.IsShuttingDown` vuelve a `false`** en `InitGame`/`RestartGame`. Antes era un latch:
  tras volver al menú, `Game.Hud.Print`, `Game.SpawnVehicle`, `GameMouse` y `UiMode` se quedaban
  inertes para el resto del proceso aunque empezaras otra partida.

### Notas

- **Retira la 1.0.2.** Su `Script` moría al volver al menú y empezar otra partida, así que el
  release `v1.0.2` y el tag se han eliminado de GitHub. La 1.0.3 es la versión que hay que usar.
- Verificado en partida (`gtabridge-2026-12-06_202926.log`): misión lanzada de nuevo tras
  `Esc` → menú → partida nueva y `MissionScope` cerrado tres veces en el mismo proceso, sin AV.

## [1.0.2] - 2026-12-06

### Añadido

- **Plantilla mínima.** `dotnet new gtabridge-plugin` genera un `Plugin.cs` vacío
  (`[PluginInfo]` + `VCPlugin, IPlugin` con `OnTick`/`OnDraw`/`Shutdown`), sin la demo del vehículo
  con **G**, `MiMod.json` ni `Settings`. El `README.md` de la plantilla explica qué trae y enlaza
  las guías; el código que quieras se escribe en `OnTick`/`OnDraw`. Sin cambios de API.
- **GTABridge Studio 0.3.1.** El *Vacío* del asistente escribe un `Plugin.cs` mínimo propio (no
  hereda la demo de la plantilla publicada); *Misión* pasa a ser un esqueleto de `Script` con
  `Main` y `Wait.Until`, y *Vehículo*/*HUD* se quedan en crear un coche y pintar un contador. La
  galería reescribe **solo** `Plugin.cs`, con tests que lo comprueban.

- **GTABridge Studio 0.2.0.** GUI WinForms (`tools/Studio/`) que crea, lista, compila, despliega y
  lanza plugins de Vice City eligiendo la versión de `GTABridge.VC` (P0 fue 0.1.0). Incluye catálogo
  de versiones con caché, parcheo del `.csproj` conservando BOM/CRLF, `local.props` automático,
  runner de `dotnet` con streaming y cancelación, cierre del juego antes de desplegar, detección de
  permisos con reanudación elevada (`--resume`), ajustes y lanzador de editor (VS Code, Visual
  Studio 2022/2026, Zed, otro o Explorador) con ruta configurable al `.exe` y detección automática.
  **P1** añade la pestaña «Juego» (plugins `*.net.dll` desplegados y activar/desactivar con
  `.disabled`), tail del `gtabridge-*.log` con `ERROR`/AV resaltados y resumen de la última partida,
  *Dev loop* (`dev.ps1` en consola) y *Cambiar versión* con restore, verificación y rollback. Se
  publica como `GTABridge.Studio-<version>.zip` (framework-dependent, net8) con `pack-studio.ps1`;
  CI y `release.ps1` lo incluyen. 118 tests de `Core` y modo `--create-headless` para verificación.
  Probado en partida desde una instalación limpia (P0: `version 1.0.1 | hooks: 11`, `loaded
  Demo`/`MiPlugin` y limpieza de `MissionScope`) y en la GUI con un proyecto temporal (P1: toggle,
  línea `ERROR`/`0xC0000005`, `Dev loop` y `1.0.1 -> 1.* -> 1.0.1`).
- **GTABridge Studio 0.3.0 (2026-12-06).** P2: galería de ejemplos (misión, vehículo y HUD) que
  escribe un `Plugin.cs` completo, comprobación de actualizaciones contra nuget.org, tema
  claro/oscuro, castellano/inglés y persistencia de tema e idioma en `projects.json`. 137 tests y
  página `/studio/` con capturas reales. Se publica como `GTABridge.Studio-0.3.0.zip` dentro del
  release `v1.0.1` (sin tag propio).
- **Guía de comandos fáciles (`docs/comandos-gameplay.md` y `#/ref-comandos`).** Documenta la capa
  `GTABridge.Gameplay` como la usaría alguien que viene de Sanny/CLEO: modelo de corrutina,
  reglas (hilo, streaming, grados, handles, `MissionScope`), mapa de las 40 clases y los comandos
  que se usan de verdad en `Ped`/`Car`/`Player`/`World`/`Text`/`Hud`/`Streaming`/`Camera`/`Blip` y
  el resto. Cada clase abre con una explicación de tres o cuatro frases (qué es, cómo se obtiene,
  qué cubre y qué cuidado tiene) pensada para quien llega nuevo. La cobertura se publica: 828
  comandos con clase, 810 con wrapper y 90 `Verified`; el catálogo completo sigue en
  `docs/comandos-vc.md`.
- **Descripciones de comandos en el código.** `tools/CommandGen/data/descriptions.json` guarda
  resumen, parámetros y retorno en español de **los 637 wrappers generados**, incluidas las familias
  de nicho `LOCATE_*`, `IS_*IN_AREA*`, `SET_*OBJ_*` y los estados raros de `Ped`/`Player`/`Car`. Cada
  resumen tiene **tres o cuatro frases** (qué hace, qué devuelve, cuándo se usa y qué límite tiene),
  no una línea. El generador los emite como documentación XML de los wrappers, así que IntelliSense
  y la referencia API dejan de mostrar solo «Sanny X»; una clave o un parámetro mal escrito hace
  fallar `--generate`/`--check`.
- **Web de documentación: portada y tema nuevos.** La URL sin hash abre una página de presentación
  (`#/home`) con el recorrido de primeros pasos, qué puedes hacer y el estado del proyecto, en vez
  de caer en una clase de la API. El tema pasa de la paleta rosa/cian de Vice City a un «manual de
  taller» propio: fondo pizarra azul-verdosa, texto hueso y un único acento ámbar, con cajas planas,
  esquinas rectas y líneas de 1 px (sin sombras ni degradados). Títulos en **Newsreader** (serif),
  texto en **IBM Plex Sans** y código/etiquetas en **IBM Plex Mono**, las tres autoalojadas en
  `docs/web/assets/fonts/` (subconjunto latin, ~150 KB) para que la web siga funcionando offline y no
  pida nada a terceros. Las tablas se envuelven solas en un contenedor con scroll horizontal, así que
  ocupan el ancho completo en escritorio sin dejar huecos. Se mantienen la búsqueda, el resaltado,
  las recetas y la navegación.
- **Ejemplo `examples/PluginModular/`.** Plugin en tres `.cs` (entrada, persistencia y menú), una
  dependencia NuGet de terceros (`Newtonsoft.Json`) y un menú con `UiMode` + `Game.Mouse` que
  guarda un contador en JSON. Se compila en CI con `-warnaserror` como ejemplo interno; ya no tiene
  página propia en la web.

### Cambiado

- **Composición del release del SDK.** `release.ps1` adjunta siempre GTABridge Studio en su versión
  actual, `GTABridgeLoader.asi` suelto y el zip `GTABridge.VC-<versión>.zip` con
  `GTABridgeLoader.asi` en la raíz y la carpeta `GTABridge/` (runtime, README y licencias). El zip
  ya **no lleva mods de fábrica**: ni el smoke ni los proyectos de prueba. `-Update -Publish`
  reconstruye y reemplaza los assets de un release existente; la v1.0.1 se corrigió en sitio con
  Studio 0.2.1 y, el 2026-12-06, con Studio 0.3.0 (el asset anterior se retiró). Los mods de prueba
  y `examples/` salieron de la web y de las guías públicas.

### Arreglado

- **Studio 0.2.1: *Añadir existente* ya no peta.** El menú (`.csproj` o carpeta) se creaba en cada
  clic y se liberaba en `Closed`; con `System.Windows.Forms` 9+ el cierre del desplegable seguía
  usando el menú ya liberado y lanzaba `ObjectDisposedException`. Ahora el menú se crea una vez por
  ventana y se libera con el formulario. Verificado en la GUI añadiendo un `.csproj` real desde el
  diálogo, sin excepción y con la fila en la lista.
- **README del paquete `GTABridge.VC.Templates`.** La 1.0.0 y la 1.0.1 llevan un README que
  empieza diciendo que `GTABridge.VC` «todavía no está publicado en nuget.org» y manda a los
  paquetes locales de `artifacts\`. Ya no es cierto: el README abre con
  `dotnet new install GTABridge.VC.Templates` y deja la ruta local como alternativa. Las versiones
  publicadas son inmutables, así que el texto corregido sale en la próxima versión.

## [1.0.1] - 2026-12-05

### Arreglado

- **Instalación limpia sin `EasyHook` en la raíz.** El loader carga `GTABridge.dll` con
  `Assembly.LoadFrom` desde `<juego>\GTABridge\`, pero el CLR no añadía esa carpeta al probing
  path. En una instalación nueva (sin una copia previa de `EasyHook.dll` junto a `gta-vc.exe`) el
  runtime fallaba con `FileNotFoundException` de EasyHook y luego de `System.*`, dejaba `hooks: 0`
  y cargaba el plugin sin tick. `Main.Init` registra ahora un `AssemblyResolve` que resuelve las
  dependencias desde la carpeta de `GTABridge.dll`, antes de `Diagnostics` y de `GameEvents`.
  Detectado por la prueba del junior en una instalación limpia. **La 1.0.0 queda deslistada: usa
  1.0.1.**

## [1.0.0] - 2026-12-05 (deslistada)

### Primera publicación de GTABridge

- `GTABridge.VC` y `GTABridge.VC.Templates` se publican como **1.0.0**. Las versiones 1.2.0/1.3.0
  fueron internas antes del renombre y no se publicaron con los IDs `GTABridge.*`.
- **Repositorio público.** El código se publica con licencia MIT, como el proyecto original, con
  GitHub Pages (`https://ete-okkk.github.io/GTABridge/`), Issues y Discussions. El proyecto sigue
  cerrado a contribuciones: no se aceptan pull requests.
- **El loader viaja dentro de `GTABridge.VC`.** `dotnet build -t:Deploy` copia
  `GTABridgeLoader.asi` junto a `gta-vc.exe` (solo si el destino lo contiene) y el runtime en
  `<juego>\GTABridge\`. Ya no hay que descargar el `.asi` aparte ni depender de un GitHub Release.
  El binario se versiona en `GTABridgeLoader\prebuilt\` para que `pack.ps1` y la CI lo incluyan;
  `GTABridgeLoaderFolder` y `GTABridgeSkipLoader` permiten cambiar el destino o desactivarlo.

### Renombre a GTABridge (2026-12-05) — cambio incompatible

- **El proyecto pasa de GTASDK.NET a GTABridge.** Identidad propia y un nombre que seguirá valiendo
  cuando se añadan GTA III y San Andreas. Rompe los mods pre-1.0 (decisión consciente antes de la
  1.0):
  - namespace `GTASDK` → `GTABridge` (`GTABridge.ViceCity`, `GTABridge.Gameplay`);
  - assembly `GTASDKNET.dll` → `GTABridge.dll`;
  - paquetes `GTASDK.NET.VC` / `.Templates` → `GTABridge.VC` / `GTABridge.VC.Templates`;
  - plantilla `gtasdk-vc-plugin` → `gtabridge-plugin`;
  - carpeta del juego `GTASDK.NET\` → `GTABridge\` y loader `GTASDKLoader.asi` →
    `GTABridgeLoader.asi`;
  - variables `GTASDK_*` → `GTABRIDGE_*` y logs `gtasdk-*.log` → `gtabridge-*.log` (los históricos
    conservan el prefijo antiguo como evidencia).
- **Licencia y marca:** `LICENSE` conserva a Zeyad A. y añade a los contribuidores; nuevo
  `THIRD-PARTY.md` con plugin-sdk (zlib), EasyHook y `System.*` (MIT), los datos de Sanny Builder y
  el aviso legal; banner e icono propios en `assets/`; README con linaje, créditos y soporte;
  metadatos NuGet con `Authors=ete-okkk`, copyright, icono y README.

### Onboarding offline desde paquetes locales (2026-12-05)

- **La plantilla añade `artifacts\` como fuente adicional solo si la carpeta existe** (parámetro
  `--Artifacts`, por defecto `..\artifacts`), sin `nuget.config`: un proyecto creado desde nuget.org
  restaura aunque `artifacts\` no exista, y uno creado en el repo encuentra los `.nupkg` locales. La
  fuente es de proyecto y no toca la configuración global de NuGet.
- **Flujo documentado en orden:** `.\pack.ps1` → `dotnet new install <nupkg local>` →
  `dotnet new gtabridge-plugin` → `dotnet build -t:Deploy`, en `docs/build.md` §7–§8, quickstart,
  plantilla, tutorial, `README` y los README de los paquetes. `pack.ps1` imprime los dos comandos
  siguientes al terminar.
- **Validado con caché NuGet vacía y hive de plantillas aislado:** proyecto en la raíz del repo
  (`..\artifacts`) y fuera (`--Artifacts <ruta>`), ambos con restore y build sin errores. El
  tutorial ya crea el ped en `Player.Local.Position`, junto al jugador.

### Estado `Verified` por comando y smoke por familia (2026-12-05)

- **`coverage.json` publica el estado de cada comando.** `typed.commands` trae `Total` (810),
  `Verified`, `Ported`, `Generated`, el desglose `ByClass` y `VerifiedCommands` con comando C#,
  Sanny, opcode, fecha, log y cómo se ejercitó. `docs/comandos-vc.md` añade `Estado` por opcode y
  `Verified` por clase. Semilla: **84 comandos** con log de las fases 0–2; la pasada en partida
  del smoke (`gtasdk-2026-12-05_133726.log`) sumó seis más y deja **90 `Verified`** (147 `Ported`,
  573 `Generated`).
- **`tools/CommandGen/spec/verified.json`** es la fuente de evidencia (`sanny` + `date` +
  `evidence` + `how`). `--check` falla si un nombre no existe, no tiene clase o es de una clase
  excluida; `--self-test` cubre el registro y el total de 810.
- **`GTABridge.Smoke.CheckFamilies`**: crea, lee, modifica y borra `Ped`, `Car`, `MapObject`,
  `Blip`, `Sphere`, `Pickup` y `ScriptFire`, y ejercita `Text`, `Hud` y `Clock`, dentro de un
  `MissionScope`; al cerrar exige que ped/coche/objeto hayan desaparecido (el blip lo quita el
  scope, pero `Exists` da un frame de gracia). Deja
  `verified-candidate: OPCODE (Tipo.Miembro)` en el log. **Validado en partida el 2026-12-05**
  (`gtasdk-2026-12-05_133726.log`, `SMOKE OK`, 7 entidades y 0 modelos sin AV); sus seis candidatos
  nuevos (`SET_CHAR_HEALTH`, `PRINT`, `GET_OBJECT_HEADING`, `SET_OBJECT_HEADING`,
  `DISPLAY_ONSCREEN_TIMER`, `CLEAR_ONSCREEN_TIMER`) están en `verified.json`.
- **Corregido el choque `World`/`Weather` en el generador.** Las dos clases Sanny comparten tipo
  C# y se emitían dos ficheros con el mismo nombre: el segundo pisaba al primero y
  `SET_ALLOW_HURRICANES` se contaba como generado sin existir. Ahora se emite un fichero por tipo
  C# (`World.g.cs` con 39 comandos) y `--self-test` lo comprueba.
- **Auditoría independiente de la cobertura:** `tools/CommandGen/verify-coverage.ps1` cruza
  `natives.json`, la tabla de `comandos-vc.md`, los **637** `[Sanny]` de `Generated/Commands` y las
  **173** firmas curadas por reflexión sobre `GTABridge.dll`. Da **810/810** comandos en alcance con
  wrapper o `CoveredBy`, **608 sin clase** fuera (los cubre C#), **18 excluidos** (`Credits`/`Math`)
  y **0 opcodes `>= 0A00`** (las extensiones de CLEO Redux no se importan). Sin huecos.

### Web al día y presupuesto de rendimiento (2026-12-05)

- **Referencia API regenerada:** 446 tipos (antes 313/376 en la copia local). Incluye
  `World.SetAllowHurricanes`, que el `api.json` commiteado no tenía.
- **Quickstart y plantilla** alineados con el build real: `dotnet build
  GTABridge.Managed.slnf`, `-t:Deploy` con `GTABRIDGE_GAME_FOLDER` y `dotnet new
  gtabridge-plugin`; el tutorial muestra la fachada `Game` y un `Script` de 30 líneas con
  `MissionScope`.
- **Errores de API corregidos en la web:** `Common` (la clase va en mayúscula),
  `FindPlayerSpeed` devuelve puntero a `CVector`, `CStats.Get/SetPedsKilledOfThisType`,
  `CWorld.GetPlayer(i)` y `Scripting` solo acepta `ScriptString` (un `string` crudo lanza
  `NotSupportedException`). `CSprite2d.DrawRect` documentado con `ref CRect`; corregidos
  `ref new CRGBA(...)` (no compila) y `CText.CKeyEntry` (el tipo es `CKeyEntry`).
- **Ejemplos actualizados:** VCVehicleSpawner (J/K/L/O), VCTrainer (F12/F4/H), VCTest
  (F1/F2/F3/F8), `VCGameplayDemo`/`VCGameDemo` en lugar del retirado `VCTerritory`.
- **Presupuesto de rendimiento:** el smoke imprime el límite de **64 KB/frame** junto a la medida,
  lo deja configurar con `GTABRIDGE_SMOKE_MAX_ALLOC_KB` y documenta la referencia de **3.176
  B/frame** con seis plugins. La evidencia en partida sigue siendo
  `gtasdk-2026-12-05_133726.log` (238 B/frame).

### Modelos tipados, plantilla y ejemplo suelto (2026-12-05)

- **`Model` en toda la API pública.** Nueva sobrecarga `Game.SpawnVehicle(Model)` y
  `Model.TryFind(string, out Model)` para nombres que vienen de configuración; demo, smoke,
  plantilla, fachada y XML docs usan `Model.*` en vez de strings sueltos. Verificado en partida
  (`gtasdk-2026-12-05_102635.log`, demo 0.9.5).
- **Plantilla `dotnet new gtabridge-plugin`.** Convierte el nombre de `MiMod.json` con
  `Model.TryFind`, llama a `Game.SpawnVehicle(Model)` y escribe en el log el vehículo creado.
- **`examples/EjemploSuelto.cs`.** Un único `.cs` que se copia a la carpeta de plugins y el loader
  compila en memoria: `Script`/`Wait`, streaming explícito, `Ped.Create` con M4, `Blip`, `Text` y
  limpieza automática con `MissionScope`. `SourceCompilerTests` lo compila en cada build de CI.
- **Corregido el arranque de fuentes `.cs` en caliente.** El assembly compilado en memoria
  referencia `GTABridge` pero se carga desde bytes, sin un directorio donde el CLR lo encuentre:
  `Assembly.GetTypes()` fallaba con `ReflectionTypeLoadException` y el plugin no aparecía.
  `SourceCompiler` registra un `AssemblyResolve` que devuelve el SDK ya cargado y `PluginsLoader`
  escribe los `LoaderExceptions` (y conserva los tipos que sí se pudieron cargar).
- **`Blip.Remove` ya no ignora el handle 0.** El primer blip de la partida recibe el handle
  `(0 << 16) | 0 = 0`, que es válido (`_bound` es lo que marca un blip usable), así que el guard
  `Handle == 0` dejaba ese blip en el radar para siempre, también al cerrar un `MissionScope`.
- **`MissionScope` deja rastro en el log al cerrarse** (`MissionScope('X') cerrado: N entidades,
  M modelos`), para que la limpieza automática se pueda comprobar sin adivinar.
- **El reloj de `GTABridge.Gameplay` ya no retrocede al cargar partida.** `Game.IsPlaying` puede ser
  cierto durante la carga, antes de que `CTimer::Initialise` ponga el reloj a 0, y el runtime pasa
  de `Environment.TickCount` a `CTimer` al primer evento; un `Wait.Ms` anclado antes del salto
  esperaba el valor anterior entero (el ejemplo suelto se quedó 5.277.245 ms por detrás y no
  limpiaba el ped ni el blip). `GameplayRuntime.NowMilliseconds` pasa por un reloj monótono
  (`MonotonicClock`, test `TheRuntimeClockNeverGoesBackwards`). Validado en partida con el ejemplo
  suelto limpio: creado a las 12:14:07 y limpiado a las 12:14:22, 15,2 s reales
  (`gtasdk-2026-12-05_121400.log`).

### X en cutscene y smoke CheckPhase2 (demo 0.9.1, 2026-12-04)

- **`VCGameplayDemo` 0.9.1 — arnés no bloqueante para la X en cutscene.** **F10** carga y
  arranca `tax_1` sin bloquear el bucle principal (el intento anterior lo hacía con una
  corrutina y la X solo llegaba como evento de teclado) y **X** alterna `UiMode`, con etiqueta
  en pantalla. **F10** otra vez cancela y hace `Cutscene.Clear()`. Verificado en partida
  (`gtasdk-2026-12-04_204914.log`): `UiMode: activo (cutscene=si, running=True, time=833 ms)`,
  cierre `Visible=False Captured=False` y `Cutscene.Clear()` sin AV. Con esto **la Fase 3 no
  tiene pendientes**.
- **Smoke `CheckPhase2` pasado con F7** y el SDK final: `SMOKE OK` y **214,2 B/frame** en
  `gtasdk-2026-12-04_204602.log` (demo 0.9.0) y **238,0 B/frame** en
  `gtasdk-2026-12-04_205439.log` (demo 0.9.1); las lecturas de `Cutscene`,
  `Camera.IsWidescreen`, `Streaming.GetNameOfVehicleModel`, `Weapon.GetModel`/`GetTypeForModel`,
  `World.CurrentWeather` y `World.Random*InSphere` sin AV.
- **`CVehicle.Delete()` y cierre limpio tras F7.** El AV de `gta-vc.exe` al cerrar después del
  smoke (§5.31) era porque los vehículos se sacaban con `CWorld.Remove` y dejaban su slot en la
  pool. Ahora `CVehicle.Delete()` valida que el puntero esté en `CPools.VehiclePool`, calcula el
  handle SCM con `CPool.GetRef` y ejecuta `DELETE_CAR` (`0x00A6`), la ruta del propio juego; el
  smoke lo usa en las 6 clases y en `Game.SpawnVehicle`. `gtasdk-2026-12-04_214638.log`:
  `SMOKE OK`, **238,0 B/frame** y cierre por el menú sin carpeta `crash-*`.

### Cutscenes, clases restantes y extras (Fase 2, cerrada en partida el 2026-12-04)

> Demo **0.8.1** con **E** (extras nativos), **A** (cutscene real de `anim/cuts.img`, que también
> ejercita `CutsceneObject`) y **W** (`ObjectPath`/`CardDecks`/`Debugger`). La pasada de cierre
> (`gtasdk-2026-12-04_113654.log`) no encontró AV ni excepciones. La primera pasada de **E**
> (demo 0.8.0) encontró y corrigió un AV en `Ped.PlayAnimation` (ver más abajo). Después de
> cerrar la fase, la demo se redujo a la **0.9.0** (ejemplo mínimo **F9**/**U**).

- **Demo 0.9.0 — se retiraron los tours de las fases 0–3.** `VCGameplayDemo` ya no mapea
  **T**/**C**/**R**/**G**/**B**/**V**/**P**/**F**/**Y**/**X**/**N**/**M**/**Q**/**S** ni
  **E**/**A**/**W** al arrancar. **A**/**W**/**S** son las teclas de movimiento del jugador y
  arrancaban una cutscene, un tour o la UI al caminar; además el arranque seguía anunciando
  `P = Fase 0`, `F = Fase 1` como si fueran la prioridad. Ahora la demo es inerte al cargar
  partida: **F9** monta/limpia un ejemplo mínimo (streaming explícito, ped con M4, blip,
  `infernus`, esfera, `GroundZ` y limpieza) y **U** sale. El código de los tours queda en el
  historial de git y su validación en `docs/gameplay-implementacion.md` §6.14.
  **Verificada en partida el 2026-12-04** (`gtasdk-2026-12-04_115417.log`, demo 0.9.0):
  arranque limpio (solo `ejemplo listo`), **F9** creó `Ped(257)` con M4 y `Car(769)` con
  `ground Z=9,27`, y **U** limpió todo sin AV.
- **Validación de cierre**: `GetTypeForModel(M4)=#26`, `PlayAnimation(0)=ok`, marchas/motor/luces
  con toggle y restauración, `ObjectPath`/`CardDecks`/`Debugger`, y `Cutscene` (`tax_1`)
  terminada o saltada con `Clear()` sin AV. `tax_1` dura ~89,8 s; el timeout de 15 s de la demo
  cortó tres pasadas. **X** durante la cutscene no se pudo ejercitar (el tour bloqueaba el bucle
  y la X solo llegó como evento de teclado): sigue pendiente en `PLAN.md` §2.3.

- **Corregido tras la primera pasada en partida** (`gtasdk-2026-12-04_102318.log`, AV en
  `0x405704`): `CEntity.RwObject`/`RwAtomic`/`RwClump` devolvían la **dirección del campo** en vez
  del puntero (placeholder del generador; `_vtable` sigue igual porque `CallVirtualFunction` espera
  la dirección del objeto). `Weapon.GetTypeForModel` fallaba porque `CWeaponInfo.GetByIndex` leía
  un puntero inexistente en `0x782A14` (ahí **está** el array `CWeaponInfo[37]`). `PlayAnimation`
  ahora comprueba `CAnimManager.HasAnimation` (límites del grupo), inicializa el
  `RpAnimBlendClumpData` del clump con `RpAnimBlendClumpInit` (`0x407520`) si falta, y el smoke usa
  `NavZoneKey.Beach1` en `IS_PLAYER_IN_ZONE`.

- **5 clases Sanny nuevas** en `GTABridge/Gameplay/Generated/Commands/`: `Cutscene` (11),
  `CutsceneObject` (5), `ObjectPath` (5), `CardDecks` (2) y `Debugger` (3). El catálogo pasa a
  **638 wrappers** (+26) y **172 `CoveredBy`**; `coverage.json` solo deja fuera `Credits` y `Math`
  con motivo. `CutsceneObject` y `ObjectPath` tienen handle parcial curado (`FromHandle`, `Exists`,
  `ToString`) y `Cutscene` añade sobrecargas con `string`, `Running` y `TimeMilliseconds`.
- **Extras nativos** (comportamiento de CLEO, sin depender de CLEO instalado):
  `Car.NumberOfGears`/`CurrentGear`/`EngineOn`/`LightsOn` (bits `m_nVehicleFlags`, handling en
  `0x120`), `Weapon.GetModel` y `GetTypeForModel` (`aWeaponInfo`), `World.RandomCharInSphere`,
  `RandomCarInSphere`, `RandomObjectInSphere` (reservorio sobre las pools, sin lista auxiliar) y
  `World.CurrentWeather`, `Streaming.GetNameOfVehicleModel` (`CVehicleModelInfo::m_szGameName`),
  `Camera.IsWidescreen` (`TheCamera` + 0x6D), `Ped.PlayAnimation` (`CAnimManager::BlendAnimation`
  sobre `m_pRwObject`), `Pad.TestCheat`/`ResetCheats` (`CPad::AddToPCCheatString`).
- **`CPools.ObjectPool`** usa el stride real del pool (`0x1A0`, `CPool<CObject, CCutsceneObject>`);
  antes era 0 y `GetAt` no podía iterar objetos.
- **`tools/CommandGen --objects=all`** emite los **4.142 objetos** de los `.ide`; por defecto se
  mantienen los 317 comunes para no inflar `ObjectModel`.
- **`GTABridge.Smoke`**: `CheckPhase2` lee `Cutscene`, cámara, clima, nombre de vehículo, armas y
  un `Random*InSphere` de cada pool.
- **Tests**: 155, con handles de `CutsceneObject`/`ObjectPath` y la presencia/metadatos `[Sanny]`
  de las clases y extras nuevos.
- **Fuera de alcance:** `Fx.DrawShadow` (VC no expone `CShadows` en plugin-sdk; no se adivina una
  dirección ni se usa el opcode `016F` de CLEO).

### Ratón y UI (Fase 3, cerrada en partida el 2026-12-04)

> Validado con `VCGameplayDemo` 0.7.3 y `gtasdk-2026-12-03_212024.log`: cursor al instante,
> recentrado al abrir, look/disparo bloqueados y `CLICK: ...` de izquierdo, derecho, central y
> rueda arriba/abajo. El 2026-12-04 (`gtasdk-2026-12-04_085631.log`, demo 0.7.4) se validaron
> además `Captured` con **N** (`ClipCursor` + recentrado), el menú de pausa y `Alt+Tab` (clip
> liberado al perder foco y reaplicado al volver). La misma fecha, con `_090606.log` (0.7.5) y
> `_091608.log` (0.7.6): anidado (**M**), 50 toggles (**Q**), cierre por `MissionScope` (**S**),
> `Captured` en ambos sentidos, Wasted con la demo reanudada, cargar partida, **X**/**N** en coche y
> pantalla completa. Queda como pendiente sin bloquear **X** durante una cutscene; ver `PLAN.md` §2.3.

- **`Game.Mouse`** (`GameMouse`): `Position` en píxeles de cliente (`GetCursorPos` +
  `ScreenToClient`), `Delta` por frame, `IsDown`/`JustPressed`/`JustReleased`, `Visible`,
  `Captured` y `ResetDelta`.
- **`Visible`/`Captured`**: `ShowCursor` re-afirmado cada frame (VC lo vuelve a ocultar) +
  detours en `user32!ShowCursor`/`SetCursor` mientras la UI manda (ignoran los `FALSE` del juego y
  reponen `IDC_ARROW`), `ClipCursor` al rect de cliente + recentrado, clip liberado al perder el
  foco y restauración en `ExitGame`/`RestartGame`. No toca el cursor del front-end
  (`CMenuManager.MenuActive`).
- **`UiMode`** (`GTABridge.Gameplay`): scope anidable que pide el cursor, lo centra al abrir y
  suspende look/disparo; `Dispose` idempotente, inerte fuera de partida y cerrado por
  `MissionScope`, `RestartGame`, `ExitGame`, `Wasted` y `Busted`.
- **Gate del look**: hook en `CPad::UpdateMouse` 0x4AD820 (prólogo verificado contra el `.exe`).
  Llama al original, copia `NewMouseControllerState` para `Game.Mouse` y pone a cero el estado de
  pad que consume el juego. Si el prólogo no coincide, `UiMode` usa `MouseAssociated = false` y lo
  restaura.
- **`CPad.NewMouseControllerState`/`OldMouseControllerState`** (0x94D788/0x936908) expuestos como
  wrappers de solo lectura.
- **`VCGameplayDemo` 0.7.6**, teclas **X**, **N**, **M**, **Q** y **S**: **X** alterna `UiMode`,
  muestra posición, delta y botones y deja `CLICK: izquierdo/derecho/central pulsado/soltado` en el
  log por cada flanco; con la UI abierta, **N** alterna `Captured` para validar `ClipCursor` y su
  liberación al perder el foco; **M** abre una segunda `UiMode` anidada, **Q** ejecuta 50 toggles
  de `Visible`/`Captured` y **S** abre una `UiMode` dentro de un `MissionScope` para validar que el
  scope la cierra. La demo **sobrevive a Wasted/Busted** (0.7.6): el bucle espera al respawn en vez
  de terminar, los eventos cierran la UI con el mundo aún vivo y las teclas vuelven al reaparecer.
  **`GTABridge.Smoke`** añade `CheckMouse` (posición, `Visible` ida y vuelta,
  `UiMode` abierto y cerrado). Tests offline nuevos (`MouseTests`).
- **Botones**: además de `NewMouseControllerState`, `Poll` fusiona el estado físico con
  `GetAsyncKeyState` cuando la ventana del juego está en primer plano, porque
  `CPad::UpdateMouse` tiene salidas tempranas que pueden saltarse la copia de un frame.

### Catálogo Sanny (Fase 1, catálogo con clase completo)

- **612 wrappers generados** (antes 189) en `GTABridge/Gameplay/Generated/Commands/` (39 ficheros)
  para **38 clases Sanny → 36 tipos** (`Ped`, `Player`, `Car`, `MapObject`, `Stats`, `World`,
  `Text`, `Camera`, `Blip`, `Garage`, `Hud`, `Streaming`, `Audio`, `Pickup`, `Clock`, `Fx`,
  `ScriptFire`, `Pad`, `Zone`, `Gang`, `Restart`, `Phone`, `Sphere`, `Mission`, `Txd`, `GameRules`,
  `Roads`, `TaxiShortcut`, `StuckCarCheck`, `KillFrenzy`, `CarGenerator`, …) con **172
  `CoveredBy`**: **784/828** comandos con clase (95 %) y 55 % de los 1.436 nativos.
- **44 comandos de 7 clases quedan excluidos a propósito** y publicados en `coverage.json`
  (`typed.excluded`) con su motivo: `Math` (macros sobre variables de script), `Cutscene`,
  `CutsceneObject`, `ObjectPath` (Fase 2), `Debugger`, `Credits` y `CardDecks`. Los otros 608
  nativos no tienen clase en Sanny y solo se alcanzan con `Native`.
- Emisor: **salidas múltiples como parámetros `out`** en el orden de Sanny (`Car.GetColors`,
  `Player.GetWheelieStats` con 6, `Pad.GetPositionOfAnalogueSticks` con 4); `Create` comprueba
  `ModelNotLoaded` **sin pedir el modelo** y registra el handle en el `MissionScope` activo;
  `SfxMission` se emite como `ScriptString` (nunca un `string` crudo); receptor `Index` para
  `Player` y `Handle` para el resto; una clase cuyos comandos ya cubre el catálogo curado no emite
  fichero. Nombres sin colisión: `Game` → `GameRules`, `Shortcut` → `TaxiShortcut`,
  `Weather` → `World`, `Path` → `Roads`. Alias `WeatherType` → `CWeather.Weather`.
- **`CarGenerator`** (struct curado nuevo): `CREATE_CAR_GENERATOR` devuelve el handle y `Switch`
  permite apagarlo; VC no tiene comando para borrar un generador, así que se documenta como parte
  del mundo de la misión.
- **`VCGameplayDemo` 0.7.1**, tecla **Y** (`TypedFamiliesTour`): wrappers generados de `Player`
  (incluidas las 6 salidas de `GetWheelieStats`), `Car` (si hay coche), `World`, `Camera`,
  `Blip.AddForCoord`, `Pad`, `GameRules`, `Roads.AddRoutePoint`/`RemoveRoute`, `StuckCarCheck`,
  `TaxiShortcut` (con `ClearTaxi`), `KillFrenzy.ReadStatus`, `CarGenerator.Create` + `Switch(0)`
  (apagado en el acto con `CCarGenerator.SwitchOff`) y `MapObject.Create` dentro de un
  `MissionScope`. **Probada a pie en partida** (`gtasdk-2026-12-03_194603.log`, demo 0.7.0 con
  la tecla `L`, ver abajo): sin AV y con el `MapObject` limpiado por el scope; la pasada con coche
  está en el bloque siguiente.

### Validado en partida (Fase 1 cerrada)

- **2026-12-03, dos sesiones sin AV ni errores** (`gtasdk-2026-12-03_194603.log` a pie y
  `gtasdk-2026-12-03_195516.log` con coche, demo 0.7.1, tecla **Y**): `Player` (`GetCoordinates`,
  `GetHeading`, `GetCurrentWeapon`, `GetWheelieStats` con las 6 salidas, `IsInZone`, `IsInAnyCar`),
  `Car` (`GetCoordinates`, `GetOffsetInWorldCoords`, `GetColors=1/1`, `GetModel=#141`, `GetSpeed`,
  `GetDriver=Ped(invalid)`, pasajeros), `World` (`GetGroundZFor3DCoord=9,27`,
  `IsAnyPickupAtCoords`), `Camera` (`IsPointOnScreen`, `GetDebugCoordinates=0,0`),
  `Blip.AddForCoord`+`Remove`, `Pad` (sticks, `GetControllerMode=0`,
  `IsInCarFireButtonPressed=False`), `GameRules` (PC/metros/cheats/idioma),
  `Roads.AddRoutePoint`/`RemoveRoute`, `StuckCarCheck` (`Add`/`IsCarStuck=False`/`Remove`),
  `TaxiShortcut` (los 4 con `ClearTaxi`), `KillFrenzy.ReadStatus=0`, `CarGenerator.Create`
  (`NumCarGenerators 0->1`, `Switch(0)` deja `Enabled=False`) y `MapObject.Create=barrel1` con el
  `MissionScope` borrándolo. Queda `Generated` lo no ejercitado y
  `GameRules.HasSaveGameFinished` (`03D9` devuelve `True` en partida nueva: falta confirmar qué
  global lee).

### Corregido (demo 0.7.1)

- **La tecla de familias tipadas era `L` y chocaba con `VCVehicleSpawner`** (que spawnea un
  `infernus` con `L`). El aviso de `Hotkeys` lo detectaba al arrancar, pero en partida el efecto
  era confuso: el tour corría **y** aparecía un coche que no era suyo. Ahora es **Y**, una tecla
  que no declara ningún plugin.
- **`GameRules.HasSaveGameFinished`** devuelve `True` en partida nueva (opcode `03D9`); queda
  `Generated` y anotado como pendiente de verificar contra el binario, porque el resto de
  `GameRules` sí coincide con lo esperado.

### Catálogo Sanny (Fase 1, piloto)

- **Corregido: AV al ejecutar `IS_PLAYER_IN_ZONE` con una clave de `info.zon`.** Los opcodes de
  zona (`IS_PLAYER_IN_ZONE`, `IS_CHAR_IN_ZONE`, `SET_ZONE_*`, `GET_RANDOM_CHAR_IN_ZONE`) buscan en
  la tabla de **navegación** (`data/navig.zon`) y comparan la etiqueta byte a byte. Pasar
  `ZoneKey.Street3` (`street3`) hacía que el juego calculase `0x94B990 + 0xFFFF * 0x38` y leyese
  `0xCCB958`; según la sesión devolvía `False` o caía con `0xC0000005` en `0x004DD75A`. Nuevo
  `NavZoneKey` (12 etiquetas de `navig.zon`, comparación ordinal) para `Zone.IsPlayerIn`/`IsPedIn`/
  `GetRandomChar`/`SetZone*`, `Ped.IsInZone` generado y los argumentos `zone_key` de `Native`; las
  sobrecargas de `string` validan antes de llamar. `ZoneKey` se queda para `Zone.At` (`info.zon`).
- **189 wrappers tipados** de las clases Sanny `Char` y `Text` en
  `GTABridge/Gameplay/Generated/Commands/Ped.g.cs` y `Text.g.cs`: constructores, acciones,
  condiciones (`bool`/propiedad), salidas (`CVector` para tres floats) y `[Sanny]` con
  `ClassName`. Los 42 comandos que ya cubre el catálogo curado se marcan `CoveredBy` y no se
  duplican.
- **`CommandGen`** emite los wrappers por clase, actualiza `coverage.json`
  (`typed.generated`/`typed.coveredBy`) y `docs/comandos-vc.md`; `--check` recorre
  `Generated/` en subcarpetas y borra `.g.cs` huérfanos.
- **`VCGameplayDemo` 0.6.1**, tecla **F**: ejercita el piloto en partida (constructor, lectura,
  acción, condiciones y `Text.Display`). **Validado en partida el 2026-12-03**
  (`gtasdk-2026-12-03_181903.log`): tres pasadas sin AV, `Ped.Create=Ped(769/1025/1281)`,
  `GetHealth=100`, `DoesExist=True`, `IsInCar=False`, `IsInZone(BEACH2)=True`, `Text` OK y el ped de
  prueba se libera a los 2,5 s; **P** también revalidada con `Zone.IsPlayerIn(NavZoneKey.Beach2)=True`.
  La demo registra además un rastro de sus atajos con `GameEvents.Keyboard`
  (`tecla <nombre> recibida (VK <n>)`) para distinguir una tecla que no llega de un borde perdido
  mientras el juego está en pausa.

### Experiencia de modder (Fase 8 · M3)

- **`Game.SpawnVehicle(nombre|id, delanteDelJugador, distancia)`**: crea un vehículo delante del
  jugador con la receta completa (`RequestModel` + `LoadAllRequestedModels` con reintento,
  `CVehicle.Create` con la subclase del `.ide`, color válido para el modelo, orientación y
  `CWorld.Add`). Devuelve `null` sin lanzar si no hay partida, el nombre no es un vehículo o el
  modelo sigue cargando; la petición queda hecha para el siguiente tick. `CPlaceable.SetHeading`
  expone la orientación (0x4BBA80) que usa.
- **`Game.Hud`** (`Print`, `PrintCentered`, `Measure`, `LineHeight`): texto con `CFont` y la escala
  ajustada a la resolución, listo para `OnDraw`/`Draw`. Fuera de partida no dibuja y devuelve
  `false`.
- **`LogOverlay`**: overlay opcional con las últimas líneas del log (`DrawAfterFade`), **desactivado
  por defecto**; `Diagnostics.RecentLines(n)` expone el anillo en memoria (también con
  `GTABRIDGE_LOG=0`).
- **Plantilla**: `Plugin.cs` baja a ~30 líneas y usa `Game.SpawnVehicle`/`Game.Hud` sin tocar
  `CStreaming`; declara `G,R` (letras: F5 suele estar cogida por CLEO para guardar), recarga
  `MiMod.json` en caliente y estrena `dev.ps1`.
- **Ejemplos**: `VCVehicleSpawner` usa `Game.SpawnVehicle` y `Game.Hud` (J/K seleccionan, L crea,
  `O` alterna el overlay del log); los nombres de la lista se corrigieron a los reales de
  `data/default.ide` (`trash`, `peren`, `blistac`, `washing`, `rancher`). El smoke comprueba la
  fachada (`infernus` → `CAutomobile`, `pcj600` → `CBike`, nombre inexistente → `null`,
  `Game.Hud.Measure > 0`).

### Experiencia de modder (Fase 8 · M1)

- **`dev.ps1`**: bucle de desarrollo. Vigila fuentes (`*.cs`, `*.csproj`, `*.props`, `*.targets`,
  `*.config`, `*.resx`, `*.slnf`), agrupa ráfagas, compila con `-t:Deploy` y relanza `gta-vc.exe`.
  Ignora `bin`, `obj`, `.git`, `artifacts` y `docs`. Lee `GameFolder` de `local.props` o
  `GTABRIDGE_GAME_FOLDER`; `-Once`, `-NoLaunch`, `-NoRestart`, `-Smoke`, `-Project` y `-GameExe`.
- **`Settings.Reload<T>(T)` / `Reload<T>(T, id)`**: relee el JSON sobre una instancia existente sin
  reiniciar el juego. Solo aplica las claves presentes (una clave borrada conserva el último valor)
  y devuelve `false` sin tocar el objeto si el fichero falta o es inválido. Documentado en
  `docs/fachada-game.md`.
- **`VCTest`** estrena un ajuste de ejemplo (`VCTest.json`): lo lee al arrancar y **F2** llama a
  `Settings.Reload`, imprimiendo en consola los valores nuevos. Sirve de prueba end-to-end de la
  recarga en caliente.

### Experiencia de modder (Fase 8 · M2)

- **Prefijo `[Id]` en el log**: el SDK pone un contexto ambiental por hilo al construir el plugin,
  en `OnTick`/`OnDraw`/`Shutdown` y alrededor de cada suscriptor de `GameEvents`; cada línea y
  breadcrumb dice qué mod la escribió (`PluginInfo.Id` o el nombre de la clase). Se consulta con
  `Diagnostics.PluginContext`, sin cambiar ninguna firma.
- **`Diagnostics.Once(clave, nivel, mensaje)`**: escribe la primera aparición y cuenta las
  siguientes; `OnceCount`/`ResetOnce` consultan y reinician el contador. Un error por frame deja de
  llenar el log, y el `context.txt` del crash muestra cuántas veces se repitió.
- **Apagado real de `IPlugin`**: `SetPluginEnabled` ahora detiene de verdad `OnTick`/`OnDraw`/
  `Shutdown` (antes solo saltaba los handlers de eventos, porque el suscriptor del ciclo de vida es
  `PluginsLoader`). Acepta el `Id`, el nombre de la clase o el nombre completo, sin distinguir
  mayúsculas. El despacho solo consulta la puerta cuando hay algún plugin desactivado, así que el
  frame normal no toma locks.
- **`VCTest`**: F3 desactiva/reactiva `VCTrainer` y `VCGameDemo` en caliente (eventos y ciclo de vida
  `IPlugin`) y F1 demuestra `Once` (cinco llamadas, un solo aviso); sus mensajes pasan por
  `Diagnostics` para verse con el prefijo.
- **Teclas declaradas**: `PluginInfo.Hotkeys` documenta las teclas de cada plugin y el loader avisa
  al arrancar si dos declaran la misma (los ejemplos ya declaran `F6`/`F7` duplicados). No registra
  ni intercepta nada: cada plugin sigue consultando sus teclas.
- **Smoke guiado**: `GTABRIDGE_SMOKE=guided` no ejecuta la batería automática; imprime el checklist y
  registra `RestartGame`, `MissionStart/End`, transiciones de cutscene y del estado del jugador,
  `Wasted`/`Busted`, y el aviso de cada `GTAVCsf#.b` recién escrito. **F7** muestra el estado
  acumulado y `Shutdown` escribe el resumen.

### GTABridge.Gameplay (vehículos especiales)

- **Lote V `Verified` en partida (demo 0.5.3, 2026-12-03)**: `Rc`, `Heli`, `Boat`, `Plane` y `Tank`
  se ejecutaron completos con **V** sin AV ni excepciones
  (`gtasdk-2026-12-03_103126.log`): RC 010C/0409/046E/04DB, helicóptero 04A2/0564, barco
  02D3/0323/02D4 con 30,5 m de avance y `z=6,0`, avión 04D2 y tanque 0493. El usuario confirmó
  visualmente que el barco flota y navega, y que helicóptero, avión y tanque se ven bien. §6.9.
- **`VCGameplayDemo` 0.5.3 · barco**: la búsqueda de agua usaba “`FindGroundZFor3DCoord` devuelve
  `false`”, que también es cierto fuera del mapa o donde falta colisión; el `speeder` acababa en
  `z=-79,9`. Ahora usa la tabla real del juego (`CWaterLevel.GetWaterLevelNoWaves`), exige que no
  haya colisión por encima de la superficie y lo crea en `nivel + 0,5 m`. Nuevo
  `GTABridge/ViceCity/CWaterLevel.cs` con `GetWaterLevel` (0x5C2C80),
  `GetWaterLevelNoWaves` (0x5C2BE0) e `IsInWaterTable`, que valida el rectángulo de la tabla antes
  de llamar porque la VC 1.0 original no comprueba los índices. Documentado en §5.26.
- **`VCGameplayDemo` 0.5.2 · tecla V**: lote de aceptación de `Rc` (`GiveCar`, `GiveModel`,
  `GetCar`, `SetDetonate`, `SetDetonateOnContact`, `BlowUpBuggy`, `RemoveBuggy`), `Heli`
  (`GotoCoords`, `SetOrientation`, `ClearOrientation`, `SetStabiliser`, `FireHunterGun`,
  `MakeComeCrashingDown`), `Boat` (`Goto`, `Stop`, `SetCruiseSpeed`, `Anchor`), `Plane`
  (`GotoCoords`) y `Tank` (`SetDetonateCars`). Cada comando se ejecuta sobre un vehículo
  desechable y el `MissionScope` limpia coches y modelos; el bloque RC restaura al jugador, los
  flags de detonación y el nivel de búsqueda en un `finally`.
- **`VCGameplayDemo` 0.5.2 · visibilidad del lote especial**: el `hunter` nace a 1,5 m del suelo
  y se le dejan 7 s de rotor (04A2 no lo mueve hasta `m_aWheelSpeed[1] > 0.15`); el tanque nace
  delante y dura 4 s; el avión sigue siendo `deaddodo` porque en el `.ide` de VC es el único
  modelo `plane` (y `CPlane` lo ata a `flight2.dat`; `04D2` se ejecuta pero no manda). La cámara
  sigue a helicóptero, barco, avión y tanque con modo explícito (18/22) y `SwitchJumpCut` (2), y
  se restaura con `RestoreJumpCut`, también en el `finally`. Documentado en §5.24 y §5.25.
- **`CPlane` inicializa su ruta**: el constructor nativo deja `m_nPlaneId` y `m_nCurPathNode`
  sin escribir y `CPlane::ProcessControl` los usa como índices. El wrapper los pone a 0 y expone
  `PlaneId`, `CurrentPathNode` e `IsTempPlane` (0x2A0/0x2A4/0x2B3), evitando leer basura de la
  pool al crear un `deaddodo` desde script.
- **`Camera.PointAt` ya no usa `MODE_NONE` por defecto**: en VC, `MODE_NONE` se resuelve contra el
  target *anterior*, así que pedir la cámara de un coche estando a pie daba `MODE_FOLLOWPED` sobre
  un vehículo y dejaba la vista fija con cielo gris. `PointAt(Car)` usa `ModeCamOnAString` (18),
  `PointAt(Ped)`/`PointAtPlayer` usan `ModeFollowPed` (4), el switchstyle por defecto pasa a
  `SwitchJumpCut` (2) y se exponen las constantes `ModeFixed`, `ModeBehindBoat` y `SwitchSmooth`.
- **`Rc.GiveCar` exige `rcbandit` cargado.** Los opcodes `010C`/`046E` no piden el modelo y el
  juego puede crashear si falta; ahora lanzan `GameplayException.ModelNotLoaded` con la misma
  comprobación que `Rc.GiveModel`. Documentado en `docs/gameplay-implementacion.md` §5.23.
- **Detección de agua para la prueba del barco**: la demo usa `CWorld::FindGroundZFor3DCoord`
  (sin colisión debajo = agua) para encontrar un punto de mar cerca del jugador, en vez de
  depender de coordenadas fijas.

### Corregido

- **`CPhone.PlayerIsClose` era `m_visibleToCam`.** El header de plugin-sdk nombra el byte 0x30
  como `m_bPlayerIsClose`, pero el binario (y el código reverso de VC) lo usa como
  `m_visibleToCam`: es el flag que decide si la cabina se procesa. Se añade
  `CPhone.VisibleToCam` y `PlayerIsClose` queda como alias obsoleto.
- **El timbre de la cabina no es un estado, es una fase de 1880 ms.** `Phone.TurnOn` solo pone
  `m_nState = 9`; el sonido se dispara al entrar en la mitad impar del reloj de juego. La demo
  `VCGameplayDemo` 0.4.6 alinea el encendido con la mitad silenciosa y espera 4 s, y `Phone.TurnOn`
  documenta la cadencia. Antes, con ventanas de 1,2–3 s, el timbre sonaba solo algunas veces.
  **Confirmado en partida:** 5 pulsaciones con la sacudida y el sonido empezando juntos.

- **Test `CallVirtualFunctionReadsTheRightSlot` (AV intermitente en CI).** El delegado que daba el
  puntero de función era un temporal de `Marshal.GetFunctionPointerForDelegate<AddDelegate>(Add)`:
  el GC podía recogerlo antes de la llamada indirecta y el thunk quedaba colgante. Ahora se guarda
  en una variable y se mantiene vivo con `GC.KeepAlive` hasta después de invocarlo.
- **`Settings` leía el JSON en `logs\`.** `PluginDirectory` usaba `Diagnostics.Directory`, que es la
  carpeta del log (`<plugins>\logs`), no la de los plugins: con la configuración por defecto ningún
  `MiMod.json` se encontraba y todo se quedaba en los valores por defecto (afectaba a `VCGameDemo` y
  a cualquier mod con ajustes). Ahora el fichero se resuelve junto al ensamblado que declara la clase
  de ajustes (`MiMod.net.dll` → `MiMod.json`), con fallback a la carpeta del SDK y a la del log para
  assemblies compilados en memoria. Dos tests nuevos cubren `Get` y `Reload` sobre disco.
- **`dev.ps1` compilaba con el juego abierto y aun así relanzaba.** `Deploy` fallaba al copiar el
  `X.net.dll` bloqueado por `gta-vc.exe`, y el resultado del build se mezclaba con la salida de
  `dotnet` (una función que emitía texto siempre era "verdadera"). Ahora compila primero sin tocar el
  juego, cierra `gta-vc.exe` justo antes de copiar, relanza solo si el deploy fue bien y devuelve el
  juego con la versión anterior si el deploy falla. Con `-NoRestart`, Enter reintenta el deploy
  cuando el juego ya está cerrado.
- **API web descargable**: la CI sube `docs/web` como artifact `api-site` mientras GitHub Pages no
  esté disponible para el repo privado.
- **`docs/depuracion.md`**: attach de Visual Studio, breakpoints, AV nativa, breadcrumbs y minidump.

### Documentación y proyecto (Fase 7)

- **`AGENTS.md` pasa a ser un índice** (~110 líneas). El detalle se reparte en
  `docs/arquitectura.md` (mapa, build, convenciones, estado de fases), `docs/cobertura-vc.md`
  (offsets y direcciones por clase) y `docs/gotchas.md` (las 14 reglas y las trampas confirmadas).
- **Documentación nueva**: `docs/compatibilidad.md` (build, SO, ASI, Windowed Mode, D3D8),
  `docs/ejemplos.md` (mods y herramientas, teclas y estado) y `docs/verificacion.md` (antes
  `FINAL.md`). El plan de modernización se movió a `docs/plan-modernizacion.md` (hoy `PLAN.md`).
- **Alcance explícito**: solo GTA Vice City 1.0 EN. GTA III, San Andreas y `IIIExample`/`SAExample`
  quedan congelados; `VCVBExample` se marca como legacy. No hay `CONTRIBUTING.md`: el proyecto es
  cerrado.
- **GitHub Pages automático** (`.github/workflows/pages.yml`): cada push a `master` regenera la
  referencia API y publica `docs/web`. Queda **listo pero inactivo** mientras el repo sea privado
  (Pages no existe para repos privados en el plan gratuito); se activa al hacerlo público.
  `content/api-data.js` deja de commitearse (se genera en CI y en local); `api.json` se queda como
  instantánea para el chequeo de la CI.
- Limpieza: `FINAL.md` y el plan salen de la raíz a `docs/`; el documento de la web ya no menciona
  III/SA como pendientes.

### Rendimiento (Fase 6)

- **Dispatch de eventos sin asignaciones.** `GameEvents.RaiseEvent` y
  `PluginEventsManager.SafeInvoke` llamaban a `Delegate.GetInvocationList()` en cada evento y en
  cada frame, lo que reservaba una `Delegate[]` nueva por raise. Ahora la lista se cachea por
  estado de suscripción (`Base/InvocationListCache.cs`, `[ThreadStatic]`, tope 128).
  - `GameEvents.RaiseEvent`: **0 B/evento** con 3 suscriptores (antes ~24 B).
  - `PluginEventsManager.SafeInvoke`: **0 B/invocación** (antes ~24-32 B).
  - `IsPluginEnabled`: vía rápida sin lock ni `Type.FullName` cuando no hay plugins desactivados.
- **Llamadas nativas sin delegado nuevo.** `Memory.CallFunction<T>` construía un delegado con
  `Marshal.GetDelegateForFunctionPointer` en cada uso (~40 B por llamada, más el stub de
  marshalling). Los wrappers de dibujo (`CFont.PrintString`, `CFont.GetStringWidth`,
  `CSprite2d.DrawRect`, `CPed.FindPlayerPed`…) lo hacían en cada frame. Ahora se cachean por
  (tipo, dirección) en `Base/FunctionPointerCache.cs` (`[ThreadStatic]`, tope 256);
  `CallVirtualFunction` re-lee el slot de la vtable y cachea por destino.
  - `Memory.CallFunction`: **0 B/llamada** (antes ~40 B).
- **HUD de `VCTrainer`**: cachea las líneas de opción (12 strings), el estado y la geometría del
  panel; antes construía ~14 strings y medía todos los textos con `GetStringWidth` en cada frame.
  Un frame estable con el HUD visible ya no genera strings.
- **Medición en partida**: `GTABridge.Smoke` reporta `asignaciones en juego: N B en 120 frames
  (X B/frame)` medido con `GC.GetAllocatedBytesForCurrentThread()` sobre frames reales, con todos
  los mods cargados. El veredicto `SMOKE OK`/`SMOKE FAIL` se imprime **después** de la sonda (antes
  salía primero y el log se quedaba sin el número si se cerraba el juego al verlo).

### Cambios

- **Fuentes `.cs` en caliente con C# moderno (Roslyn).** `SourceCompiler` compila con el
  `csc.exe` de Roslyn de Visual Studio/MSBuild o con el `csc.dll` del .NET SDK (`dotnet exec`),
  fuera del proceso del juego, con `/langversion:latest`. Si no hay toolchain se usa el
  `CSharpCodeProvider` del Framework (C# 5) y se avisa. `GTABRIDGE_CSC` permite forzar un compilador
  concreto. El compilador en uso se escribe en el log al arrancar (`in-memory C# compiler: …`).
  No se carga Roslyn dentro de `gta-vc.exe`: sus dependencias chocarían sin binding redirects.
- **Listas enlazadas del juego validadas** (Fase 5.3): `Memory.IsValidPointer`,
  `Memory.TryReadPointer(addr, targetSize)` y el walker común `Memory.WalkLinkedList` (corta en
  null, puntero corrupto, ciclo y tope). `CPtrList.Nodes()`, `CEntryInfoList.Nodes()` y
  `CTheScripts.ActiveScripts()` los usan; `CPtrNode`, `CEntryInfoNode`, `CRunningScript` y
  `CStreamingInfo` exponen `IsValid` y `Next`/`Previous` seguros.
- **Generador de `Generated/`** (`tools/Generator`) con modo `--check` en CI.

## [1.2.0] — interno, antes del renombre

- Overlay D3D8 **opt-in** (`GTABRIDGE_D3D8_OVERLAY=1` o fichero `d3d8_overlay.on`), desactivado por
  defecto por su interacción con mods de ventana.
- Endurecimiento de `Reset` del overlay (state block liberado/recreado, re-bind del device).
- `GTABridge.Tests` (xUnit, net48/x86) y `GTABridge.Smoke` en partida; CI con build
  `-warnaserror`, tests, docs de API y paquetes.
- Paquete `GTABridge.VC` + plantilla `dotnet new gtabridge-plugin`.
