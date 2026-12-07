# AGENTS.md — GTABridge

SDK .NET (net48, x86) para crear plugins/mods de **GTA Vice City 1.0 EN**: un wrapper en C# de
[plugin-sdk](https://github.com/DK22Pac/plugin-sdk) donde cada clase del juego tiene el layout real
y sus métodos llaman a las funciones del binario.

> **Alcance cerrado: solo Vice City 1.0 EN.** Las direcciones son absolutas y de ese build; otro
> ejecutable crashea a propósito. **GTA III y San Andreas están congelados** hasta nuevo aviso
> (`IIIExample/`, `SAExample/`, `GTABridge/III`, `GTABridge/SanAndreas`: no se tocan, no se compilan
> en `.slnf`/CI). El proyecto es cerrado: no hay `CONTRIBUTING.md` ni se aceptan contribuciones.

## Estado (2026-12)

- **Traducción al inglés (2026-12-07).** La web publica `/` (español) y `/en/` (inglés) desde
  las mismas fuentes: 30 páginas en `docs/web/content/en/`, 20 guías en `docs/en/`, referencia API
  inglesa completa (399 tipos, 5.902 miembros, 4.957 parámetros y 236 retornos) en
  `docs/web/i18n/`, y el flujo `gen-api`/`build-static`/`check-i18n --strict` en CI. Studio genera
  los ejemplos en el idioma activo y sus errores/progreso pasan por `Localization.M(es, en)`;
  las `GameplayException`, avisos del SDK y logs de demos/ejemplos están en inglés. READMEs,
  plantilla y metadatos NuGet están en inglés. Queda la revisión técnica/QA en navegador, los
  documentos internos de la raíz y las notas de release. Ver [`docs/i18n.md`](docs/i18n.md).

- **1.0.4 (2026-12-06).** Añade `GTABridge.Gameplay.ScriptGlobals`: acceso validado a las
  globales `$n` del `main.scm` (`GetInt`/`SetInt`/`GetFloat`/`SetFloat` y `Try*`, con
  `VariableSpace`/`LastSlot`/`IsValidSlot`/`IsSafeSlot`), handles con nombre
  (`ScriptVariable`, `ScriptBindings` estilo `SCM.bind`) y registro por proceso para reclamar
  slots (`Claim`) sin choques entre plugins. 187/187 tests y **verificado en partida** con
  `VCGlobalVarDemo` (`gtabridge-2026-12-06_225648.log`: `$8584` creada y recuperada con valor 3,
  `varSpace=51204`). Release `v1.0.4` **publicado**; los `.nupkg` están en `artifacts/` y adjuntos
  al release, falta subirlos a nuget.org. Detalle en §5.36 de `docs/gameplay-implementacion.md`.
- **1.0.3 retirada de GitHub (2026-12-06).** El release y el tag se borraron; sus paquetes 1.0.3
  siguen en nuget.org. Arreglo del ciclo de vida al volver al menú: `ExitGame` es
  `CGame::Shutdown`, que también corre al abandonar la sesión (no solo al cerrar), y `Script` solo
  escuchaba `RestartGame` (cargar partida) mientras que una partida nueva lanza `InitGame`.
  Ahora `Script` escucha los dos, no se desuscribe en `Shutdown`, y usa `GameEvents.GameGeneration`
  como red. `Game.IsShuttingDown` vuelve a `false` en `InitGame`/`RestartGame` (antes dejaba
  `Game.Hud.Print`, `Game.SpawnVehicle`, `GameMouse` y `UiMode` inertes para siempre). Tests
  162/162 y **verificada en partida** (`gtabridge-2026-12-06_202926.log`). La **1.0.2 se retiró**
  (release y tag borrados; en NuGet solo se puede deslistar). Detalle en §5.35 de
  `docs/gameplay-implementacion.md`.
- **Renombre a GTABridge (2026-12-05).** El proyecto deja de llamarse GTASDK.NET: namespace
  `GTABridge`, assembly `GTABridge.dll`, paquetes `GTABridge.VC` y `GTABridge.VC.Templates`,
  plantilla `gtabridge-plugin`, carpeta `<juego>\GTABridge\`, loader `GTABridgeLoader.asi` y
  variables `GTABRIDGE_*`. Rompe los mods existentes (pre-1.0, decisión consciente). Los logs
  históricos conservan el prefijo `gtasdk-` como evidencia y el README explica el linaje con
  `EightyVice/GTASDKNET`.
- Fases 0–8 de la modernización cerradas. La Fase 8 (experiencia de modder) quedó **validada en
  partida**: M1, M2.1–M2.5 y M3.1–M3.4 (dev loop, prefijo `[Id]` en el log, `Diagnostics.Once`,
  apagado real de `IPlugin`, teclas declaradas con aviso de conflictos, smoke guiado con
  guardado/carga y Busted en un `main.scm` sin cutscenes; `Game.SpawnVehicle`, `Game.Hud`,
  `LogOverlay` y plantilla nueva probados con `VCVehicleSpawner` J/K/L/O).
- Cobertura VC completa respecto a plugin-sdk (199 headers, bloques 1–18), verificada en partida con
  el smoke y los mods de ejemplo.
- **`GTABridge.Gameplay`** (capa de comandos y scripts estilo Sanny, encima de los wrappers): Fase 0
  **validada en partida** (puente de opcodes, `Model`, `Streaming`, `Ped`, `Car`, `Script`/`Wait`,
  blip y limpieza) y Fase 1 **validada en partida** con `VCGameplayDemo` (`Player`, `Sphere`,
  `World`, `Clock`, `Text`/`Hud`, `Territory` con área en radar/mapa y captura, y `Car` con
  streaming explícito; limpieza completa con **U**). Fase 2 **cerrada en partida**: `MissionScope`
  con limpieza automática por script, `Roads` y `Zone` validados con **R** (taxi, nodo con rumbo,
  limpieza a los 6 s y zona `STREET3`/`LEVEL_BEACH`). El lote **B** de `VCGameplayDemo` quedó
  **`Verified`** en partida (demo 0.4.6): `Gang` (9 slots), `Txd`, `Phone` (5 pulsaciones con
  timbre y sacudida sincronizados), `Garage` (`open=True closed=True`) y `Restart`, sin AV. El
  timbre de la cabina resultó ser la fase de 1880 ms de `CPhoneInfo::Update` (§5.22), no la
  reutilización del handle. La demo **0.5.3** añade el lote de vehículos especiales con **V**
  (`Rc`/`Heli`/`Boat`/`Plane`/`Tank`) y quedó **`Verified`** en partida el 2026-12-03. En 0.5.2 ya
  se vieron bien el helicóptero, el `deaddodo` y el tanque; 0.5.3 corrigió el barco, que aparecía
  bajo el mapa porque el agua se detectaba como “no hay suelo” (§5.26 de
  `docs/gameplay-implementacion.md`). El
  catálogo de Fase 1
  (`MapObject`, `Pickup`, `Stats`, `Audio`, `Fx`, `Camera`, `Hud` ampliado) quedó **Verified** con
  el tour **G** de `VCGameplayDemo` (log y confirmación visual).
  `VCTerritory` se retiró como mod. Ver
  [`docs/gameplay-implementacion.md`](docs/gameplay-implementacion.md).
- Rendimiento medido en partida: **3176 B/frame** con 6 plugins cargados (puerta: < 64 KB/frame).
- Descartado por decisión: hot-reload real (sin AppDomain aislado no se puede recargar un assembly;
  se usa `dev.ps1`), cierre de hooks en `ExitGame` y sustituir `EasyHook` (sin fallo medido).
  Detalle en [`PLAN.md`](PLAN.md) §1.1.
- **Prioridad actual:** **Fase 5 — GTABridge Studio** (2026-12-06). **P0, P1 y P2 implementados y
  verificados**: `tools/Studio/` (Core net8 + GUI WinForms + 141 tests), `pack-studio.ps1`, CI y
  asset en `release.ps1`. P0 se probó en partida desde una instalación limpia (logs
  `gtabridge-2026-12-05_181703.log`, `_181850.log` y `_182344.log`; `version 1.0.1`, `hooks: 11`,
  `loaded Demo`/`MiPlugin`, ped/blip y `MissionScope('Demo') cerrado`). P1 añade la pestaña
  **Juego** (plugins desplegados y activar/desactivar con `.disabled`), **tail del log** con
  `ERROR`/AV y resumen, **Dev loop** y **Cambiar versión** con rollback; verificado en la GUI con
  un proyecto temporal; CI verde (P0 `47577504123`, P1 `47582504934`). La **0.2.1** corrige el
  `ObjectDisposedException` de *Añadir existente* (menú liberado en `Closed`) y se verificó
  añadiendo un `.csproj` real desde el diálogo; CI verde (`47584302861`). La **0.3.0** (P2) añade
  **galería de ejemplos**, **comprobación de actualizaciones** contra nuget.org, **tema
  claro/oscuro**, **idioma castellano/inglés** y la persistencia de ambos en `projects.json`; página
  en `/studio/` con capturas reales. La **0.3.1** (2026-12-06) convierte la galería en
  **esqueletos mínimos** (vacío = `Plugin.cs` propio sin lógica; misión = `Script` + `Wait.Until`;
  vehículo = crear un coche; HUD = un contador) y solo reescribe `Plugin.cs`. La **0.4.0** añade
  al asistente la **base del esqueleto vacío**: `Plugin` (`VCPlugin, IPlugin`) o `Script`
  (corrutina con `Main`); los ejemplos siguen siendo `Script` y el modo headless acepta
  `--base plugin|script` (146 tests). La
  **documentación de la
  capa fácil** quedó publicada el 2026-12-06 (`docs/comandos-gameplay.md`, `/ref-comandos/`) con una
  introducción de tres o cuatro frases por clase y los **637** wrappers generados con descripción
  completa (resumen de tres o cuatro frases, parámetros y retorno) en
  `tools/CommandGen/data/descriptions.json`; la web estrena portada `/` y un tema propio de
  «manual de taller» (pizarra azul-verdosa, texto hueso, acento ámbar y títulos en Newsreader con
  texto en IBM Plex Sans y código en IBM Plex Mono, las tres autoalojadas). La web publica además
  una **versión estática por página** generada por `docs/web/tools/build-static.js` desde las
  mismas páginas: `<id>/index.html`, `<id>.md` en la misma ruta, `api/<Tipo>/index.html` +
  `api/<Tipo>.md`, `llms.txt` (mapa), `llms-core.txt` (una lectura corta), `llms-full.txt`
  (fichero), `sitemap.xml` y `robots.txt`. La SPA por hash ya no es la única entrada: un crawler o
  un lector de URL recibe el contenido sin ejecutar JavaScript. Se ejecuta en `pages.yml`/CI y las
  salidas están gitignored (salvo `index.html` y `api.json`). **Un lector de URL no se traga un
  fichero grande**: Gemini se quedó en el carácter 13.472 de `llms-full.txt` (138 KB), así que
  `llms-core.txt` es la lectura corta y las páginas se parten solo a partir de 50.000 caracteres
  (umbral de AFDocs), entre secciones y nunca dentro de un bloque de código. No recomiendes
  `llms-full.txt` a un chat: es para agentes con acceso al fichero. `examples/PluginModular/`
  (varios `.cs`, NuGet y menú con `UiMode`) entra en
  CI (run `47658046414`). **P2** quedó cerrado en Studio 0.3.0 (§7.6 de `TASKS.md`).
- **Composición del release (2026-12-06).** `release.ps1` adjunta siempre
  `GTABridge.Studio-<ver>.zip`, `GTABridgeLoader.asi` suelto y `GTABridge.VC-<ver>.zip` con
  `GTABridgeLoader.asi` en la raíz + `GTABridge\` (runtime, README y licencias). **Cero mods de
  fábrica**: ni smoke ni proyectos de prueba. `-Update -Publish` reconstruye y reemplaza los assets
  de un release existente; la v1.0.1 se corrigió en sitio el 2026-12-06 y ese mismo día pasó de
  Studio 0.2.1 a **Studio 0.3.0** (asset viejo retirado y tabla de notas actualizada; no se creó
  tag `studio-v*`, el Studio viaja dentro del release del SDK). El release **v1.0.2** (2026-12-06)
  publica la plantilla mínima y **Studio 0.3.1**; sus paquetes NuGet quedan en `artifacts\` para
  subirlos. Los mods de prueba salieron de la
  web y de las guías públicas; `examples/` tampoco se documenta como ejemplo.
- **Fase 4 cerrada** (cierre y experiencia de modder). La **guía de migración Sanny → GTABridge**
  quedó **publicada el
  2026-12-05** (`docs/web/content/guia-migracion.js`, `/guia-migracion/`; ejemplos compilados
  contra el SDK fuera del juego). El **estado `Verified` por comando** y el **smoke por familia**
  quedaron **cerrados en partida el 2026-12-05** (§6.17 de la bitácora,
  `gtasdk-2026-12-05_133726.log`): `spec/verified.json` guarda la evidencia
  (**90 comandos** con log), `coverage.json` publica `typed.commands`
  (`Generated`/`Ported`/`Verified`) y `GTABridge.Smoke.CheckFamilies` creó/leyó/modificó/borró las
  familias con entidad dentro de un `MissionScope` (7 entidades, 0 modelos, sin AV). La **web quedó
  repasada el 2026-12-05** contra la API actual (quickstart/plantilla con `dotnet`, tutorial y
  ejemplos con `Game`/`Gameplay`/`MissionScope`, teclas vivas) y el **presupuesto de rendimiento**
  documentado (64 KB/frame, configurable con `GTABRIDGE_SMOKE_MAX_ALLOC_KB`; referencia 3.176 B/frame).
  El **onboarding offline quedó cerrado el 2026-12-05**: la plantilla añade `artifacts\` como fuente
  adicional solo si la carpeta existe (parámetro `Artifacts`, sin `nuget.config`), documentado en
  `docs/build.md` §7–§8,
  quickstart, plantilla, tutorial, `README` y los README de los paquetes; validado con caché NuGet
  vacía, dentro y fuera del repo, con 0 errores de restore/build. **La 1.0.0 se publicó el
  2026-12-05** (`GTABridge.VC` y `GTABridge.VC.Templates` indexados en nuget.org), con el repo
  público, Pages (`https://ete-okkk.github.io/GTABridge/`), Issues/Discussions y release `v1.0.0`.
  La prueba del junior destapó un fallo de resolución de EasyHook en instalación limpia (el CLR no
  buscaba en `<juego>\GTABridge\`); `Main.Init` registra ahora un `AssemblyResolve` y el arreglo
  sale como **1.0.1**. Verificado sin EasyHook en la raíz: `hooks: 11` y el vehículo se crea.
  **Siguiente tarea:** crear el Discord, pedir la reserva del prefijo `GTABridge.*` y revisar la
  documentación pública (§8). El proyecto sigue cerrado a contribuciones.
  El tutorial ya crea el ped en `Player.Local.Position`.
  La **plantilla `dotnet new` + ejemplo `.cs` suelto** quedó **cerrada en
  partida el 2026-12-05** (`gtasdk-2026-12-05_121400.log`, ejemplo limpio): el `.cs` se compila en
  memoria, crea ped + M4 + blip y `MissionScope` los limpia en 15,2 s
  (`Ped(invalid)`/`Blip(invalid)`). La
  **plantilla `gtabridge-plugin`** pasó a ser un **esqueleto mínimo** en 1.0.2 (2026-12-06): genera
  `[PluginInfo]` + `VCPlugin, IPlugin` con `OnTick`/`OnDraw`/`Shutdown` vacíos, sin la demo de la
  **G**, `MiMod.json` ni `Settings`. Studio 0.3.1 escribe ese mismo `Plugin.cs` para *Vacío*, así que
  no depende de la versión instalada del paquete de plantillas. La
  pasada destapó dos fallos reales, ya cerrados: la carga de fuentes en caliente no resolvía
  `GTABridge` y el reloj de juego retrocede al cargar partida y colgaba `Wait.Ms` (§5.34 de la
  bitácora, `GameplayRuntime.MonotonicClock`); `Blip.Remove` además ignoraba el handle `0`.
  §2.7.1 (modelos tipados) quedó cerrada en partida el 2026-12-05
  (`gtasdk-2026-12-05_102635.log`, demo 0.9.5). **Fases 0 y 1 del catálogo cerradas en partida**
  (2026-12-03:
  `gtasdk-2026-12-03_194603.log` a pie y `gtasdk-2026-12-03_195516.log` con coche, demo **0.7.1**):
  38 clases Sanny → 36 tipos, con las 14 familias de la demo ejercitadas sin AV. La Fase 2 del
  catálogo cerró después las 5 clases de cutscene y dejó **810/828** comandos con clase
  (**637 wrappers generados + 173 `CoveredBy`**) y **18 excluidos** con motivo. La **Fase 3** (`Mouse`/`UiMode`) quedó
  **cerrada en partida el 2026-12-04**: núcleo validado el 2026-12-03
  (`gtasdk-2026-12-03_212024.log`, demo **0.7.3**, tecla **X**: `Game.Mouse`,
  `Visible`/`Captured`, `UiMode`, gate en `CPad::UpdateMouse`, cursor al instante, recentrado y
  `CLICK: ...` de L/R/M y rueda). La demo **0.7.6** añade **N** para alternar `Captured` con la
  UI abierta (`ClipCursor`) y **M**/**Q**/**S** para la matriz (UI anidada, 50 toggles y cierre
  por `MissionScope`); además **sobrevive a Wasted/Busted** (bucle con guarda y espera al
  respawn). El 2026-12-04 (`gtasdk-2026-12-04_085631.log`, `_090606.log` y `_091608.log`)
  quedaron validados `Captured`, el menú de pausa, `Alt+Tab` (clip liberado al perder foco y
  reaplicado al volver), el anidado, los 50 toggles, el cierre por `MissionScope`, Wasted con
  reanudación, cargar partida, **X**/**N** en coche y pantalla completa. **X** en una cutscene se
  cerró el 2026-12-04 con la demo **0.9.1** (`F10` no bloqueante + `X`,
  `gtasdk-2026-12-04_204914.log`). La **Fase 2** (cutscenes + paridad CLEO) quedó **cerrada en
  partida el 2026-12-04** (`gtasdk-2026-12-04_113654.log`, demo 0.8.1): 5 clases nuevas
  (`Cutscene`, `CutsceneObject`, `ObjectPath`, `CardDecks`, `Debugger`) y extras nativos
  (`Car` marchas/motor/luces, `Weapon`, `World` random y clima, `Streaming`
  nombre de vehículo, `Camera.IsWidescreen`, `Ped.PlayAnimation`, `Pad.TestCheat`); 637 wrappers
  generados + 173 `CoveredBy` = **810/828** comandos con clase. Teclas
  **E** (extras), **A** (cutscene de `cuts.img`) y **W** (`ObjectPath`/`CardDecks`/`Debugger`).
  Después de cerrarla, `VCGameplayDemo` se redujo a un **ejemplo mínimo** (demo **0.9.0**, **F9**
  monta/limpia y **U** sale): los tours de las fases 0–3 se retiraron porque **A**/**W**/**S**
  chocaban con el movimiento del jugador y mantenían pruebas viejas mapeadas en cada arranque.
  La 0.9.0 quedó **verificada en partida el 2026-12-04** (`gtasdk-2026-12-04_115417.log`):
  arranque limpio, **F9** montó el ped/coche y **U** limpió, sin AV. La demo **0.9.3**
  (`gtasdk-2026-12-04_231138.log`, tecla **F10**) cerró en partida el resto de la Fase 2:
  precarga de los 4 modelos de la escena, `Load`/`Start`/`Clear`, `SetAnim`,
  `AttachToBone`/`Component`/`Vehicle`, polvo del heli y `Debugger`, sin AV. `AttachToComponent`
  es un wrapper curado que valida el nombre con `0x407BB0` y lanza `GameplayException` con la
  lista real de componentes (el opcode peta en `0x00406599` si el nombre no existe, §5.33).
  El histórico queda en §6.14 de `docs/gameplay-implementacion.md`. Ver [`PLAN.md`](PLAN.md)
  §2.2, §2.3 y §2.6. La demo **0.9.5** (tecla **Y**) cerró además el ciclo de vida explícito de
  §2.7.2 (`gtasdk-2026-12-04_232221.log` con **K** y `gtasdk-2026-12-04_233349.log` con **Y**):
  `MissionScope` acepta `CleanupMode.MarkAsNoLongerNeeded` y `Keep` por entidad; cinco pasadas
  por tecla dieron `delete=False/False/False; mark=True/True/True; keep=True/True/True`, sin AV.
  **K** chocaba con `VCVehicleSpawner`; la pasada con **Y** ya no muestra el aviso de conflicto.
  Detalle en §6.15.
  Abierto, sin bloquear: `GameRules.HasSaveGameFinished` (`03D9` devuelve
  `True` en partida nueva) y `ObjectPath.Start`/`SetSpeed`/`SetPosition`, que siguen `Generated`
  hasta tener una ruta grabada por una misión.
  Detalle en §6.12 de [`docs/gameplay-implementacion.md`](docs/gameplay-implementacion.md) y en
  [`PLAN.md`](PLAN.md).
  Ojo con las zonas: `ZoneKey` es de `info.zon` (solo `Zone.At`); los opcodes de zona usan
  `NavZoneKey` (`navig.zon`, comparación byte a byte). Un `ZoneKey` en `IS_PLAYER_IN_ZONE` cae en
  AV (`0x004DD75A`); está documentado en §5.29 de `docs/gameplay-implementacion.md`.

## Mapa del repo

```
GTABridge.sln / GTABridge.Managed.slnf   ← lo que se construye con dotnet (sin el loader C++/CLI)
GTABridge/                  ← el SDK: Base/ (Memory, loader, eventos, diagnóstico, fachada Game),
                             ViceCity/ (wrappers a mano), Generated/ViceCity/ (offsets, generado),
                             III/ y SanAndreas/ (congelados)
GTABridgeLoader/            ← C++/CLI: DllMain → hilo → GTABridge.Main.Init (no cambiar sin motivo)
GTABridge.Tests/            ← xUnit fuera del juego (net48, x86)
GTABridge.Smoke/            ← plugin de verificación en partida (GTABRIDGE_SMOKE=1 o F7)
VCVBExample/ IIIExample/ SAExample/                             ← legacy/congelados (fuera de .slnf; ver docs/herramientas.md)
tools/Generator/          ← genera GTABridge/Generated desde tools/Generator/spec (net8, fuera de .slnf)
tools/CommandGen/         ← genera el catálogo de GTABridge.Gameplay (nativos, enums, modelos, zonas, GXT)
tools/Studio/             ← GTABridge Studio 0.3.1: Core (net8) + GUI WinForms (net8-windows) + tests
packaging/ templates/     ← paquetes NuGet GTABridge.VC + plantilla dotnet new
docs/                     ← documentación (ver índice abajo); docs/web/ = web estática publicada
Directory.Build.props/.targets ← net48/x86/C# 7.3/versión y target Deploy
dev.ps1                   ← bucle de desarrollo: vigila, compila, despliega y (re)lanza el juego
sync.ps1                  ← comprueba/sincroniza los worktrees con origin/master
pack.ps1 / release.ps1    ← paquetes en artifacts/; tests + zip (loader + GTABridge/) + Studio
tools/git-hooks/          ← hooks locales opcionales (pre-commit/post-commit)
local.props               ← rutas de la máquina (gitignored; ver local.props.example)
```

**Arranque:** `GTABridgeLoader.dll` (inyectado como `.asi`) → `Main.Init()` → `PluginsLoader` (carga
`<carpeta>\*.net.dll`, `*.cs`, `*.vb`) → `PluginInit()` 1× por tipo base → ctor de cada plugin →
hook de tick → `GameTicking` / eventos de `GameEvents`.

**Despliegue:** `GameFolder` = `GTABRIDGE_GAME_FOLDER` o `local.props`, y apunta a la **carpeta de
plugins** (`<juego>\GTABridge`), no a la raíz del juego. `Build` no toca el juego; `Deploy` copia.
Un plugin precompilado **debe llamarse `X.net.dll`**.

## Comandos

```powershell
dotnet build GTABridge.Managed.slnf              # SDK + mods + tests + smoke (Debug)
dotnet build GTABridge.Managed.slnf -c Release   # Release
dotnet build GTABridge.Managed.slnf -t:Deploy    # compila y copia a GameFolder
.\dev.ps1                                         # vigila + compila + despliega + relanza el juego
dotnet test GTABridge.Tests\GTABridge.Tests.csproj
dotnet run --project tools\Generator              # regenera GTABridge\Generated
dotnet run --project tools\Generator -- --check   # falla si Generated/ no está al día (CI)
dotnet build tools\Studio\GTABridge.Studio\GTABridge.Studio.csproj -c Release -warnaserror
dotnet test tools\Studio\GTABridge.Studio.Tests\GTABridge.Studio.Tests.csproj -c Release
.\pack-studio.ps1                                 # zip de Studio en artifacts\
node docs\web\tools\gen-api.js                    # regenera la referencia API (api.json + api-data.js)
.\pack.ps1                                        # paquetes NuGet en artifacts\
.\release.ps1 -Version 1.0.0                      # tests + paquetes + zip + Studio
.\release.ps1 -Version 1.0.0 -Update -Publish      # reemplaza assets de un release existente
```

- CI (`.github/workflows/ci.yml`): build `-warnaserror`, tests, API y `Generated/` al día, paquetes,
  artefacto `api-site` (`docs/web` descargable) y publicación en GitHub Pages
  (`.github/workflows/pages.yml`). El loader C++/CLI **no** se compila en CI (necesita el toolset
  `v141`, que no está en la imagen): se compila en local con MSBuild de VS, ver
  [`docs/build.md`](docs/build.md).
- `docs/web/content/api-data.js` es **generado y no se commitea**; `docs/web/api.json` sí (es la
  instantánea contra la que la CI comprueba que la API está al día).

## Git, ramas y worktrees (obligatorio)

> Un worktree desfasado produjo una verificación falsa el 2026-12-05: el checkout estaba 9 commits
> detrás de `origin/master` y los documentos que leyó el agente decían que `2.7.1` y el ejemplo
> `.cs` suelto seguían pendientes cuando ya estaban cerrados. La regla no es solo "pushear": es
> **sincronizar antes de leer o tocar nada** y **no dejar commits locales**.

1. **`origin/master` es la única referencia de integración.** Los worktrees son checkouts, no
   historias paralelas. Toda rama de trabajo debe seguir `origin/master` (o su propia rama remota
   si algún día se abre una PR).
2. **Al empezar una sesión o tarea:** `git fetch --prune` y compara `HEAD` con `origin/master`.
   - `0 N` → fast-forward (`git merge --ff-only origin/master`) antes de leer documentos o editar.
   - `N 0` → hay commits sin pushear: `git push` inmediatamente.
   - `N M` → divergió: `git fetch`, rebase sobre `origin/master`; nunca un merge con commit en
     `master`.
   - Si no puedes sincronizar (sin red, cambios locales), **no afirmes que el estado del repo es el
     actual**; di en qué commit estás.
3. **Cada commit se publica antes de cambiar de worktree, de tarea o de responder "está hecho".**
   No se deja un commit solo en local "para luego". El push forma parte del commit.
4. **Antes de verificar o planificar:** confirma que `HEAD == origin/master` (o que tu rama está
   pusheada) y cita el commit. Nunca analices `TASKS.md`/`PLAN.md`/`docs/` de un HEAD desfasado.
5. **Un worktree = una rama.** No hagas checkout de la misma rama en dos worktrees. Crea los
   worktrees desde `origin/master` y elimínalos al terminar (`git worktree remove`), no los dejes
   aparcados.
6. **Prohibido** `git push --force` sobre `master`, `git reset --hard` sobre ramas compartidas y
   reescribir commits ya publicados.
7. **Antes de `release.ps1`:** `.\sync.ps1 -Check` debe dar `0 0` en el worktree de release y el
   árbol debe estar limpio (esto último ya lo exige `release.ps1`).
8. **Automatización:** `.\sync.ps1` diagnostica; `-All -Pull` sincroniza worktrees limpios;
   `-Push` publica; `-InstallHooks` instala los hooks locales que bloquean commits desde un
   worktree desfasado y avisan de commits sin pushear. Detalle y casos en
   [`docs/git-worktrees.md`](docs/git-worktrees.md).

```powershell
.\sync.ps1 -All              # ¿algún worktree detrás o con commits sin pushear?
.\sync.ps1 -All -Pull        # fast-forward de los worktrees limpios que solo están detrás
.\sync.ps1 -Push             # publica el commit actual en origin/master
.\sync.ps1 -InstallHooks     # hooks locales (una vez por clon)
```

## Reglas duras (el detalle está en [`docs/gotchas.md`](docs/gotchas.md))

1. **Nunca llames a la dirección que acabas de enganchar** dentro del handler: recursión infinita.
   Usa el trampolín de `Memory.HookEx`.
2. `PluginInit()` corre **1× por tipo base**, no por plugin (si no, hooks duplicados y eventos N×).
3. **Nada de `Span<T>`/`Memory<T>`** en caminos críticos: sin binding redirects, `Unsafe` revienta
   el arranque.
4. Los hooks son objetos vivos: guarda el `LocalHook` en un campo estático (EasyHook lo desinstala
   desde su finalizer).
5. Direcciones hardcodeadas = **VC 1.0 EN**. Otro build → crash.
6. `Scripting` y `Command.Call` corren **en el hilo del juego** (`GameTicking`), nunca en hilos
   propios; buffers estáticos y con lock.
7. Argumentos de script admitidos: `int, uint, short, ushort, byte, sbyte, bool, float, double,
   Enum`; el resto lanza `NotSupportedException`. Los strings de script son `ScriptString`
   (8 bytes: 7 caracteres + terminador) y hay que envolverlos explícitamente; un `string` crudo
   falla en partida (le pasó a `Txd` y `Zone`, ver §5.19 de `docs/gameplay-implementacion.md`).
8. `SourceCompiler` compila las fuentes `.cs` con **Roslyn fuera de proceso** (C# moderno); sin
   toolchain cae a C# 5 y lo avisa. Roslyn **nunca** se carga dentro del juego. VB sigue con
   `VBCodeProvider`.
9. No toques `GTABridgeLoader/` salvo que el arranque se rompa.
10. Si el juego **guarda** el puntero al texto (no lo copia), pasa un buffer nativo persistente
    (`IntPtr`), nunca un `string`: el marshaler lo libera al volver y queda colgante. `CMessages` ya
    lo hace con su anillo de buffers.
11. Crea entidades con la **clase correcta** para el modelo: usa `CVehicle.Create` (despacha por
    `eVehicleType`), no imites `CREATE_CAR` (manda los `plane` a `CAutomobile` → AV). Que un vehículo
    vuele lo decide `tHandlingData::uFlags`, no el tipo del `.ide`.
12. **Una fase se cierra EN PARTIDA**, no solo con el smoke: ejercita la ruta nueva end-to-end y, si
    hay jerarquía de clases, un ejemplar de **cada** subtipo. "Compila" ≠ "funciona".
13. **Una AV nativa (`0xC0000005`) no la captura `try/catch`** en .NET 4: valida los punteros antes
    de llamar (`Memory.IsReadable`, `IsValidPointer`, `TryReadPointer`). Marca breadcrumbs antes de
    las llamadas nativas peligrosas.
14. Un `bool` de retorno nativo necesita `[return: MarshalAs(UnmanagedType.U1)]`; si no, .NET lee
    `EAX` como `BOOL` de 4 bytes y sale `true` siempre.

## Índice de documentación

| Tema | Documento |
|---|---|
| Mapa detallado, flujo de arranque, build, despliegue, diagnóstico, convenciones y estado de fases | [`docs/arquitectura.md`](docs/arquitectura.md) |
| Cobertura clase por clase con offsets, tamaños y direcciones (ground truth) | [`docs/cobertura-vc.md`](docs/cobertura-vc.md) |
| Las 14 reglas completas y las trampas confirmadas | [`docs/gotchas.md`](docs/gotchas.md) |
| Método de verificación contra `gta-vc.exe` (plugin-sdk → binario → partida) | [`docs/verificacion.md`](docs/verificacion.md) |
| Compatibilidad (builds, Windows, ASI, Windowed Mode, .NET) | [`docs/compatibilidad.md`](docs/compatibilidad.md) |
| Instalar el SDK y compilar (incluido el loader C++/CLI) | [`docs/build.md`](docs/build.md), [`docs/instalacion.md`](docs/instalacion.md) |
| Fachada `Game` para mods nuevos | [`docs/fachada-game.md`](docs/fachada-game.md) |
| Comandos del wrapper fácil (`Ped`/`Car`/`Player`/`World`/`Text`/`Hud`...) | [`docs/comandos-gameplay.md`](docs/comandos-gameplay.md) |
| Git, ramas y worktrees: sincronización, push y hooks | [`docs/git-worktrees.md`](docs/git-worktrees.md) |
| Capa de comandos y scripts (`GTABridge.Gameplay`): bitácora, retos, planos y validación | [`docs/gameplay-implementacion.md`](docs/gameplay-implementacion.md) |
| Traducción al inglés: estado, flujo, API y decisiones | [`docs/i18n.md`](docs/i18n.md) |
| Plan del proyecto: qué está hecho y qué sigue (fases 1–5 y criterios de cierre) | [`PLAN.md`](PLAN.md) |
| GTABridge Studio: plan, arquitectura, flujos y criterios de cierre | [`docs/studio.md`](docs/studio.md) |
| Backlog único: tareas hechas (tachadas), fase actual, futuras e identidad/licencia | [`TASKS.md`](TASKS.md) |
| Publicación: checklist operativa, repo público, paquetes y verificación | [`docs/publicacion.md`](docs/publicacion.md) |
| Catálogo de los 1.436 nativos de VC (opcode, Sanny, clase y argumentos) | [`docs/comandos-vc.md`](docs/comandos-vc.md) |
| Catálogos de enums, armas, zonas y claves GXT | [`docs/catalogos-vc.md`](docs/catalogos-vc.md) |
| Herramientas de desarrollo internas (tests, smoke, generadores) | [`docs/herramientas.md`](docs/herramientas.md) |
| Depurar un plugin (attach, breakpoints, AV nativa, minidump) | [`docs/depuracion.md`](docs/depuracion.md) |
| Overlay Direct3D 8 | [`docs/D3D8Overlay.md`](docs/D3D8Overlay.md) |
| Qué adjuntar al reportar un bug | [`docs/reportar-bug.md`](docs/reportar-bug.md) |
| Referencia API navegable (web estática en `docs/web/`; se puede alojar fuera de GitHub) | [`docs/web/`](docs/web/) |
