# GTABridge — TASKS

> **Backlog único del proyecto.** Reúne lo que ya está cerrado, la fase actual y lo que queda por
> hacer, en el orden en que se piensa atacar. `PLAN.md` es el documento de diseño; esto es la lista
> de trabajo.
>
> **Última actualización:** 2026-12-06. **GTABridge 1.0.4 + Studio 0.4.0**
> publicados: 187 tests del SDK y 146 de Studio verdes, `pack-studio.ps1` y zip generado. La **1.0.3**
> corrige el reinicio de `Script` y `Game.IsShuttingDown` al volver al menú; la **1.0.2** publicó la
> plantilla `gtabridge-plugin` **mínima** (sin la demo de la G ni `MiMod.json`) y el Studio 0.3.1,
> cuyo *Vacío* escribe un `Plugin.cs` propio y cuyos ejemplos son esqueletos cortos; la **0.4.0**
> deja elegir la base de ese esqueleto (`Plugin` o `Script`). Sin cambios de
> API. P0 se probó en partida **desde cero** (sin `GTABridge\`, sin loader, sin `EasyHook*.dll`,
> plantilla desinstalada y caché NuGet vacía): `version 1.0.1 | fingerprint: exact | hooks: 11`,
> `loaded Demo`/`MiPlugin`, ped con M4 y `MissionScope('Demo') cerrado: 2 entidades, 1 modelos`
> (`gtabridge-2026-12-05_181703.log`, `_181850.log`, `_182344.log`). P1 se verificó en la GUI con un
> proyecto temporal: activar/desactivar `test.net.dll`, una línea `ERROR`/`0xC0000005` en el tail con
> el resumen actualizado, el marcador de `dev.ps1` y el cambio `1.0.1 -> 1.* -> 1.0.1` con restore y
> verificación. P2 añade galería de ejemplos, comprobación de actualizaciones, tema oscuro, idioma
> castellano/inglés y persistencia; verificado en la GUI y con capturas reales en `/studio/`.
> La **1.0.1** sigue publicada y la **1.0.0** deslistada.
>
> **Studio 0.4.0 publicado el 2026-12-06** dentro del release `v1.0.3` (la 0.3.1 viajó en `v1.0.2`;
> la 0.3.0 en `v1.0.1`). No se crea un tag `studio-v*`: Studio viaja dentro del release
> del SDK.
>
> **1.0.3 retirada de GitHub (2026-12-06):** su release y tag se borraron; los paquetes 1.0.3
> siguen en NuGet. Arreglo de `Script` y `Game.IsShuttingDown` al volver al menú y
> empezar otra partida (§5.35 de `docs/gameplay-implementacion.md`), **verificado en partida**
> (`gtabridge-2026-12-06_202926.log`). 162/162 tests. La **1.0.2 se retiró** de GitHub; en NuGet
> queda deslistarla.
>
> **1.0.4 publicada (2026-12-06):** `GTABridge.Gameplay.ScriptGlobals` (globales `$n` con rango,
> `Bind`/`Claim` y `ScriptVariable`/`ScriptBindings`), **187/187 tests** y **verificado en partida**
> (`gtabridge-2026-12-06_225648.log`: `$8584` creada y recuperada con valor 3). Release `v1.0.4`
> publicado con Studio 0.4.0, el loader, el zip y los dos `.nupkg`; los paquetes están en
> `artifacts/`. Solo queda `v1.0.4` como release/tag.
>
> **Siguiente tarea:** subir `GTABridge.VC.1.0.4.nupkg` y
> `GTABridge.VC.Templates.1.0.4.nupkg` a nuget.org; deslistar los 1.0.2
> (`dotnet nuget push`, §7 de
> [`docs/publicacion.md`](docs/publicacion.md)) y §8 (publicación y comunidad): Discord, reserva
> del prefijo `GTABridge.*` y revisión de la documentación pública. El checklist P0/P1 y la CI
> verde (P0 `47577504123`, P1 `47582504934`, 0.2.1 `47584302861`) están en §7.3–§7.5.
>
> **Leyenda:**
> - `- [x] ~~texto~~` → **hecho y verificado** (en partida si toca; el log está enlazado).
> - `- [ ]` → **pendiente**.
> - **▶** → **fase actual**: va después de las cerradas y antes de las futuras.
> - Una fase no se marca cerrada solo porque compile (regla 12 de `AGENTS.md`).

---

## 0. Objetivo y alcance

- [x] ~~SDK en C# para crear plugins y mods de GTA Vice City, envolviendo
  [plugin-sdk](https://github.com/DK22Pac/plugin-sdk) con el layout real de las clases y llamadas
  a las funciones del binario.~~
- [x] ~~Alcance cerrado a **GTA Vice City 1.0 EN**; otro ejecutable no instala hooks ni plugins.~~
- [x] ~~GTA III y San Andreas **congelados** hasta nuevo aviso; no se compilan en la solución
  gestionada ni en CI.~~
- [x] ~~Norte de ergonomía: que escribir un mod se sienta como **CLEO Redux**, pero en C# tipado y
  con los nombres, clases y opcodes de **Sanny Builder**.~~
- [x] ~~Decisiones de alcance: sin intérprete SCM, sin ABI de CLEO, sin ejecutar `.cleo` ajenos, sin
  ImGui/toolkit de UI, sin dependencia de CLEO instalado.~~

---

## 1. ✅ Base del SDK — modernización (fases 0–8, cerrada)

- [x] ~~Loader C++/CLI (`DllMain` → hilo propio → `Main.Init`), carga de `*.net.dll`/`*.cs`/`*.vb`,
  `PluginInit()` 1× por tipo base, hook de tick y eventos.~~
- [x] ~~Proyectos SDK-style `net48`/`x86`/C# 7.3, `GTABridge.Managed.slnf` y target `Deploy` con una
  sola ruta (`GTABRIDGE_GAME_FOLDER` o `local.props`).~~
- [x] ~~Paquete NuGet `GTABridge.VC`, plantilla `dotnet new gtabridge-plugin`, `pack.ps1`,
  `release.ps1` y loader dentro del paquete.~~
- [x] ~~Diagnóstico (log por sesión, breadcrumbs, minidump, `Diagnostics.Once`), `dev.ps1`, prefijo
  `[Id]` en el log, apagado real de `IPlugin`, teclas con aviso de conflictos y
  `Game.SpawnVehicle`/`Game.Hud`/`LogOverlay`.~~
- [x] ~~Smoke guiado con guardado/carga, cutscene y `Wasted`/`Busted`; presupuesto medido:
  **3.176 B/frame** con 6 plugins (puerta: < 64 KB/frame).~~
- [x] ~~Descartado por decisión: hot-reload real, desenganchar hooks en `ExitGame` y sustituir
  `EasyHook`. Detalle en [`PLAN.md`](PLAN.md) §1.1.~~
- [ ] Revisar el fix conocido de `GameVersion`: hoy es `internal` y solo detecta VC. No bloquea
  porque el alcance es solo VC 1.0 EN.

---

## 2. ✅ Cobertura de Vice City (cerrada)

- [x] ~~**199 headers** de plugin-sdk VC, bloques 1–18, con layout y métodos nativos; tablas ground
  truth en `docs/cobertura-vc.md`; 18 bloques validados en partida.~~
- [x] ~~Fingerprint del ejecutable: `3.088.896` bytes y PE checksum `0x002F4042`.~~
- [x] ~~`CMessages` con anillo de buffers nativos; pool de objetos con stride `0x1A0`; animaciones y
  huesos resueltos; overlay D3D8 opcional endurecido.~~
- [x] ~~Sin headers pendientes de wrapper; solo quedan fuera los que no tienen ground truth en
  plugin-sdk VC (`CCheat`, `CExplosion`, `CPauseMenu`, `CCollision`, `CGarage`).~~
- [ ] `CPauseMenu` no existe en plugin-sdk VC; si algún día hace falta, documentar la decisión y no
  inventar una dirección.

---

## 3. ✅ GTABridge.Gameplay — fases 0–2 cerradas en partida

- [x] ~~Runtime de scripts (`Script`/`Wait`/scheduler, `ScriptContext`, handles con `Exists`,
  `GameplayException`, guard de hilo) y `MissionScope` con limpieza automática y anidamiento.~~
- [x] ~~Catálogo curado: `Streaming`, `Ped`, `Car`, `Player`, `MapObject`, `Blip`, `Sphere`,
  `Pickup`, `World`, `Clock`, `Camera`, `Text`, `Hud`, `Stats`, `Audio`, `Fx`, `Pad`, `Mission`,
  `Roads`, `Zone`, `Gang`, `Garage`, `Phone`, `Txd`, `Restart` y vehículos especiales.~~
- [x] ~~Fases 0, 1 y 2 validadas en partida; catálogo de Fase 1 con el tour **G**; lote de vehículos
  especiales **V** (incluido el barco sobre agua); cutscenes y `ObjectPath`/`CardDecks`/`Debugger`
  (demo 0.9.3).~~
- [x] ~~Ciclo de vida explícito (§2.7.2): `CleanupMode.Delete`/`MarkAsNoLongerNeeded` y `Keep`.
  Cinco pasadas en partida dieron `delete=False/False/False; mark=True/True/True;
  keep=True/True/True` (`gtasdk-2026-12-04_232221.log`, `_233349.log`).~~
- [x] ~~`AttachToComponent` curado (valida con `0x407BB0` y lanza `GameplayException` con la lista
  real de componentes en vez de la AV de `0x00406599`).~~
- [x] ~~`Fx.DrawShadow` fuera de alcance: VC no expone `CShadows` en plugin-sdk.~~

---

## 4. ✅ Catálogo Sanny tipado — fases 0–1 cerradas en partida

- [x] ~~`tools/CommandGen` (net8): `--refresh-data`, `--generate`, `--check` y `--self-test`.~~
- [x] ~~`NativeTable.g.cs` con los **1.436** nativos; `Native.Call/Check/Run/Get<T>`; **46 enums**
  generados y catálogos (`Model`, `WeaponModel`, `ObjectModel`, `ZoneKey`, `NavZoneKey`, `GxtKey`).~~
- [x] ~~**810/828** comandos con clase (**637** wrappers generados + **173** `CoveredBy`) y **18**
  excluidos con motivo; 608 sin clase fuera por redundantes con C#.~~
- [x] ~~`Verified` por comando: `spec/verified.json` (90 con log), `coverage.json` con
  `typed.commands` (90 `Verified` / 147 `Ported` / 573 `Generated`) y `Estado` por opcode en
  `docs/comandos-vc.md`.~~

---

## 5. ✅ Ratón / UI — Fase 3 cerrada en partida (2026-12-04)

- [x] ~~`Game.Mouse` (`Visible`/`Captured`), `UiMode` y gate en `CPad::UpdateMouse`, con cursor al
  instante y recentrado.~~
- [x] ~~Matriz de UI anidada, 50 toggles, cierre por `MissionScope`, menú de pausa, `Alt+Tab`
  (clip liberado y reaplicado), pantalla completa y cutscene (demo 0.9.1, **F10** + **X**).~~
- [x] ~~Sobrevive a `Wasted`/`Busted`; teclas **X**/**N**/**M**/**Q**/**S** validadas en partida.~~
- [ ] Botones **X1/X2**: solo si el ratón de prueba los tiene; el estado ya sale de
  `CMouseControllerState.Bmx1/Bmx2` y `VK_XBUTTON1/2`.
- [ ] Delta en **fullscreen exclusivo**: si el cursor se queda clavado, acumular el delta crudo de
  `CPad::UpdateMouse`.

---

## 6. ✅ Fase 4 — cierre y experiencia de modder (cerrada el 2026-12-05)

### 6.1 Hecho dentro de la fase

- [x] ~~Ciclo de vida explícito y modelos tipados en todo lo público (§2.7.1/§2.7.2): demo, smoke,
  XML docs, plantilla, fachada y guías con `Model.*` (`gtasdk-2026-12-05_102635.log`).~~
- [x] ~~Smoke por familia: crea/lee/modifica/borra `Ped`, `Car`, `MapObject`, `Blip`, `Sphere`,
  `Pickup` y `ScriptFire` dentro de un `MissionScope`, con 7 entidades y 0 modelos al cerrar
  (`gtasdk-2026-12-05_133726.log`, `SMOKE OK`, sin AV).~~
- [x] ~~Presupuesto de rendimiento: 64 KB/frame configurable con `GTABRIDGE_SMOKE_MAX_ALLOC_KB`,
  referencia 3.176 B/frame y medida de 238 B/frame en la pasada del smoke.~~
- [x] ~~Web repasada contra la API actual: quickstart, plantilla, tutorial con `Game`/`Gameplay` y
  script de 30 líneas, comandos buscables, recetas y `api.json` regenerado (446 tipos).~~
- [x] ~~**Guía de migración Sanny → GTABridge** publicada (`#/guia-migracion`): equivalencias,
  ejemplos lado a lado y trampas (`NavZoneKey`, `ScriptString`, streaming, reloj de `Wait.Ms`).~~
- [x] ~~**Plantilla + ejemplo `.cs` suelto** cerrados en partida (`gtasdk-2026-12-05_120344.log`,
  `_121400.log`, `_113301.log`): dos fallos reales corregidos (`AssemblyResolve`, `MonotonicClock`)
  y `Blip.Remove` con handle `0`. Tests **160/160**.~~
- [x] ~~**Onboarding offline**: `artifacts\` como fuente adicional solo si existe, parámetro
  `Artifacts`, sin `nuget.config`; validado con caché NuGet vacía dentro y fuera del repo
  (`docs/build.md` §7–§8).~~
- [x] ~~**Renombre a GTABridge** (namespace, assembly, paquetes, plantilla, carpeta, loader y
  variables), `Generated`/catálogo/API regenerados y mods migrados.~~
- [x] ~~**1.0.0 publicada en nuget.org** (2026-12-05) y verificada desde el feed público con
  `NUGET_PACKAGES` vacío.~~

### 6.2 Pruebas, incidencias y evidencia (1.0.1)

- [x] ~~**Prueba del junior (primera pasada).**~~ Instalación, `restore`/`build` y `Deploy` desde
  nuget.org funcionaron, pero el juego arrancó con `hooks: 0` y `FileNotFoundException` de EasyHook:
  el CLR no resolvía las dependencias desde `<juego>\GTABridge\` cuando no había copia en la raíz.
  **Fallo real de la 1.0.0**, corregido con un `AssemblyResolve` en `Main.Init`.~~
- [x] ~~**Publicar 1.0.1.**~~ **Hecho el 2026-12-05 21:05 UTC** (`GTABridge.VC`); la plantilla 1.0.1
  quedó indexada a las 21:14. El `.nupkg` del feed lleva `.signature.p7s` de nuget.org, así que su
  SHA-256 no coincide con el local; el `GTABridge.dll` de dentro sí es el build verificado.~~
- [x] ~~**Prueba del junior (segunda pasada, en limpio).**~~ **2026-12-05, 17:26–17:33.** Se
  borraron del juego `GTABridge\`, `GTABridgeLoader.asi` y los `EasyHook*.dll` de la raíz; plantilla
  desinstalada, caché HTTP vaciada y `NUGET_PACKAGES` vacío. Solo con la documentación publicada:
  `dotnet new install` → **1.0.1**, `dotnet new gtabridge-plugin`, `local.props`, el script de 30
  líneas en `Demo.cs` y `dotnet build -t:Deploy`. **De cero a desplegado: ~2 min 20 s.** El `Deploy`
  **creó** `<juego>\GTABridge\` y copió el loader. En partida:
  `version 1.0.1 | hooks: 11 | plugins: 2`, `loaded Demo` y `loaded MiPlugin.Plugin`; ped con M4,
  blip y texto, y `[Demo] MissionScope('Demo') cerrado: 2 entidades, 1 modelos` a los 15 s. Sin AV.~~
- [x] ~~**Fricciones del tutorial corregidas** (commit `637fddf`, desplegado en Pages):
  `Text.Print(GxtKey.M_PASS)` imprimía el marcador `$H` en crudo → ahora cadena literal; se indica
  que el script va en `Demo.cs`; y se avisa de la consola que tapa el juego
  (`GTABRIDGE_CONSOLE=0`).~~
- [x] ~~**Deslistar la 1.0.0 de ambos paquetes.**~~ El API devuelve `"listed": false` para las 1.0.0
  y `true` para las 1.0.1.~~
- [x] ~~**Release `v1.0.1` publicado** con `GTABridge.VC-1.0.1.zip` y los dos `.nupkg`.~~
- Aviso honesto: el juego de pruebas tiene otros mods (CLEO, modloader, SilentPatch, d3d8); se quitó
  GTABridge, no el resto, así que **no es un vanilla literal**. La ruta «máquina que nunca tuvo el
  SDK» sí está probada.

### 6.3 Pendientes abiertos de fases cerradas (no bloquean)

- [ ] `ObjectPath.Start`/`SetSpeed`/`SetPosition` (falta una ruta grabada por una misión).
- [ ] `GameRules.HasSaveGameFinished` (`03D9` devuelve `True` en partida nueva).
- [ ] Decidir si `VCTest`, `VCTrainer`, `VCGameDemo` y `VCVehicleSpawner` siguen en el `Deploy` por
  defecto o se mueven a un perfil de pruebas (sus teclas no chocan con WASD, pero **H** es la
  bocina).
- [ ] Borde 3D opcional de territorios: recuperar los `C3dMarkers` del histórico `VCTerritory` como
  extra de presentación, sin meterlo en la clase de lógica.

---

## ▶ 7. FASE ACTUAL — 5. GTABridge Studio (0.4.0)

### 7.1 Objetivo

Que un modder pueda **crear, listar, compilar, desplegar y lanzar** sus plugins sin escribir
comandos, eligiendo la **versión del paquete**, y que siga pudiendo hacerlo por CLI si lo prefiere.
El diseño completo, el porqué de cada decisión y el detalle de los flujos están en
[`docs/studio.md`](docs/studio.md).

### 7.2 Decisiones cerradas (2026-12-05)

| Tema | Decisión |
|---|---|
| Nombre | **GTABridge Studio**; carpeta `tools/Studio/`; exe `GTABridge.Studio.exe`. |
| III / SA | **Deshabilitados en el combo** con el motivo; no se genera nada para ellos. |
| Distribución | **Solo zip en el release** (`GTABridge.Studio-<ver>.zip`), sin `dotnet tool`. |
| Versión del paquete | La GUI **parchea** la versión del `.csproj`; la plantilla no cambia. |
| Versionado | **Independiente** del SDK (`0.1.0` P0, `0.2.0` P1, `0.2.1` arreglo de *Añadir existente*, `0.3.0` P2, `0.3.1` plantilla/ejemplos mínimos y `0.4.0` base `Plugin`/`Script`). |
| Runtime / UI | WinForms `net8.0-windows` framework-dependent con `RollForward=LatestMajor`; castellano/inglés y tema claro/oscuro desde 0.3.0. |

### 7.3 P0 — checklist (detalle en `docs/studio.md` §12)

- [x] **S0.1** Esqueleto: `Core` (net8), `Studio` (net8-windows) y `Tests` (xUnit) compilan; un test
  trivial verde; los tres fuera de `GTABridge.Managed.slnf`. (`tools/Studio/`.)
- [x] **S0.2** Catálogo de versiones desde
  `api.nuget.org/v3-flatcontainer/gtabridge.vc/index.json`, con «última (1.\*)» por defecto, entrada
  manual, caché y `1.0.0` marcada como no recomendada. Tests.
- [x] **S0.3** Parcheo del `.csproj` (`1.*` → versión elegida, con BOM/CRLF) y escritura de
  `local.props`. Tests, incluido el error claro si no encuentra el `PackageReference`.
- [x] **S0.4** Runner de `dotnet`: `ArgumentList`, salida en streaming, código de salida y
  cancelación con árbol de procesos. Tests con `cmd.exe` y cancelación real.
- [x] **S0.5** `GameInstall`: localiza `gta-vc.exe`, normaliza la carpeta de plugins, prueba de
  escritura, detección/cierre del proceso y lanzamiento con `GTABRIDGE_CONSOLE=0`. Tests de
  resolución, tamaño y permisos.
- [x] **S0.6** Almacén `%LOCALAPPDATA%\GTABridge\Studio\projects.json` (ajustes + proyectos, JSON
  corrupto → respaldo). Tests de ida y vuelta, corrupción y deduplicación.
- [x] **S0.7** Orquestación de creación: instalar la plantilla de la misma versión, `dotnet new`,
  parchear, `local.props`, build, verificación de la versión resuelta y limpieza de caché HTTP si no
  coincide. Tests con runner falso, incluida la plantilla ya instalada (código 106).
- [x] **S0.8** Ventana principal: lista, botones, panel de salida y barra de estado.
- [x] **S0.9** Asistente de creación (nombre, autor, carpeta, juego, versión, resumen de comandos) y
  reanudación tras elevar con `--resume`.
- [x] **S0.10** Compilar/desplegar/jugar desde la lista, cerrando el juego si está abierto.
  Verificado con clics reales sobre `MiPlugin` (build 1,9 s; deploy y `Jugar` arrancaron el juego).
- [x] **S0.11** Ajustes y lanzador de editor (VS Code, Visual Studio 2022/2026, Zed, otro o
  Explorador) con ruta configurable al `.exe` y detección automática.
- [x] **S0.12** `pack-studio.ps1`, pasos de CI (`-warnaserror` + `dotnet test` + `publish` +
  artifact) y asset en `release.ps1`. Primera pasada remota **verde** (run `47577504123`).
- [x] **S0.13** Prueba en partida desde cero y documentación al día (`README`, `#/quickstart`,
  `docs/studio.md`, `AGENTS.md`, `TASKS.md`, `CHANGELOG`). Evidencia en la cabecera y en §7.4.

### 7.4 Criterio de cierre de P0

1. [x] ~~Con el juego **sin** `GTABridge\`, sin `GTABridgeLoader.asi`, sin `EasyHook*.dll`, plantilla
   desinstalada y caché NuGet vacía (`NUGET_PACKAGES` a una carpeta nueva), Studio crea `MiPlugin`
   para VC con la versión **1.0.1**, lo despliega y arranca el juego.~~ (25,9 s la primera vez.)
2. [x] ~~En partida: `version 1.0.1 | fingerprint: exact | hooks: 11`, `loaded MiPlugin`, HUD del
   plugin visible, ped con M4 y blip del tutorial (`Demo`) y limpieza automática
   (`MissionScope('Demo') cerrado: 2 entidades, 1 modelos`), sin AV.~~
3. [x] ~~Al reabrir Studio el proyecto sigue en la lista y *Compilar*, *Desplegar* y *Jugar*
   funcionan (build 1,9 s; el deploy copió DLL + runtime + loader; `Jugar` arrancó el juego y cargó
   `Demo` y `MiPlugin`).~~
4. [x] ~~La creación por CLI (los comandos del tutorial) sigue funcionando igual: la plantilla
   instalada se usa con `dotnet new` y `dotnet build -t:Deploy`.~~
5. [x] ~~Tests y CI verdes; sin AV ni excepciones no controladas.~~ **Local:** 118/118 tests (97 al
   cerrar P0) y build `-warnaserror` verdes. **Remoto:** CI `47577504123` en verde (build + tests +
   `pack-studio.ps1`).

### 7.5 P1

- [x] **P1.1 Pestaña «Juego»**: lista los `*.net.dll` desplegados, activa/desactiva renombrando a
  `.disabled` (cierra el juego si hace falta) y abre la carpeta de logs. Verificado en la GUI con
  `test.net.dll`: `TOGGLE_OFF=True` y `TOGGLE_ON=True`.
- [x] **P1.2 Tail del log**: sigue el `gtabridge-*.log` más reciente con lectura compartida, resalta
  `ERROR`/`WARN`/AV y muestra versión, `fingerprint`, `hooks`, plugins cargados y conteo de
  errores/avisos. Verificado añadiendo `ERROR ... 0xC0000005`: el texto apareció en rojo y el
  resumen pasó a `errores: 1`.
- [x] **P1.3 Dev loop**: lanza el `dev.ps1` del proyecto en una consola real (Ctrl+C funciona) con
  aviso si el juego está abierto. Verificado con un `dev.ps1` temporal que escribió su marcador.
- [x] **P1.4 Cambiar versión**: diálogo con catálogo/manual, parcheo con BOM/CRLF, `restore`,
  verificación de la versión resuelta y **rollback** si falla. Verificado en la GUI:
  `1.0.1 -> 1.* -> 1.0.1` con restore real y sin dejar el `.csproj` a medias.

**Cierre de P1:** 118 tests (21 nuevos de `DeployedPlugins`, `GameLogs`, `DevLoop` y
`VersionChangeOrchestrator`), build `-warnaserror` y GUI con proyecto temporal. La pestaña Juego
solo lista `*.net.dll`; las fuentes `.cs` que el loader compila en caliente no aparecen (se avisa
en la propia pestaña). **CI remota verde: run `47582504934`.**

**0.2.1 (2026-12-05):** corrige el `ObjectDisposedException` de *Añadir existente*. El menú
(`.csproj` / carpeta) se liberaba en `Closed` y `System.Windows.Forms` 9+ seguía cerrando el
desplegable. Ahora se crea una vez por ventana y se libera con el formulario. Verificado en la GUI
añadiendo `MiPlugin.csproj` desde el diálogo (fila en la lista y estado «Añadido MiPlugin», sin
excepción); 118 tests y build `-warnaserror` verdes. **CI remota verde: run `47584302861`.**

### 7.6 P2

- [x] **Página web `/studio/` con capturas** (2026-12-06): requisitos, flujo, galería, tema oscuro e
  idioma, límites; capturas reales de la ventana en claro y oscuro.
- [x] **Comprobar actualizaciones del SDK publicado** (2026-12-06): botón *Actualizaciones* y
  comprobación de arranque contra nuget.org; compara con las versiones fijadas y ofrece abrir el
  paquete.
- [x] **Galería de ejemplos** (2026-12-06): combo *Ejemplo* en el asistente (vacío, misión, vehículo,
  HUD); `Samples.Write` escribe un `Plugin.cs` distinto por opción, sin tocar nada más.
- [x] **Plantilla y vacío mínimos (1.0.2 / Studio 0.3.1, 2026-12-06):** `gtabridge-plugin` genera un
  `Plugin.cs` vacío (sin G, `MiMod.json` ni `Settings`) y *Vacío* de Studio escribe ese mismo
  esqueleto aunque la plantilla instalada traiga la demo. *Misión* queda en `Script` + `Wait.Until`;
  *Vehículo* crea un coche y *HUD* pinta un contador. 141 tests.
- [x] **Tema oscuro, idioma y persistencia** (2026-12-06): `StudioSettings.Theme` y
  `.Language`, aplicados al guardar y recuperados al arrancar; tests de localización, normalización y
  round-trip.
- [x] **Ejemplo interno `examples/PluginModular/`** (varios `.cs`, `PackageReference` de
  terceros, persistencia JSON y menú con `UiMode` + `Game.Mouse`). Se compila en CI, pero desde el
  2026-12-06 no tiene página pública: los mods de prueba y `examples/` salieron de la web. La
  galería generada por Studio (misión/vehículo/HUD con el script ya escrito) se cerró en 0.3.0 y
  se redujo a esqueletos en 0.3.1.
- [x] **Documentación de la capa fácil (2026-12-06):** `docs/comandos-gameplay.md` y `#/ref-comandos`
  cubren el modelo, las reglas y los comandos de las 40 clases (`Ped`/`Car`/`Player`/`World`/`Text`/
  `Hud`/`Streaming`...). Cada clase abre con una explicación de tres o cuatro frases y
  `data/descriptions.json` añade resumen/parámetros/retorno en español a **los 637** wrappers
  generados (IntelliSense y API), con **tres o cuatro frases** por comando, incluidas las variantes
  `LOCATE_*`/`IS_*IN_AREA*` y las tareas `SET_*OBJ_*`. La web estrena portada de presentación
  (`#/home`) y un tema propio de «manual de taller» (pizarra azul-verdosa, texto hueso, acento ámbar,
  cajas planas y fuentes autoalojadas: Newsreader para títulos, IBM Plex Sans y IBM Plex Mono).
  Cobertura publicada: 828 con clase, 810 con
  wrapper, 90 `Verified`; el catálogo completo sigue en `docs/comandos-vc.md`. **CI remota verde:
  run `47658046414`.**
- [x] **Composición del release y limpieza de mods (2026-12-06):** `release.ps1` adjunta siempre
  Studio, `GTABridgeLoader.asi` suelto y `GTABridge.VC-<versión>.zip` con `GTABridgeLoader.asi` +
  `GTABridge/` (runtime, README y licencias), sin ningún `.net.dll` de fábrica. `-Update -Publish`
  reemplaza los assets de un release existente; v1.0.1 corregido en sitio con Studio 0.2.1 y, el
  2026-12-06, con Studio 0.3.0. El 1.0.2 la 0.3.1 reescribe solo `Plugin.cs` y la plantilla del
  paquete deja de traer la demo de la G. Los
  mods de prueba (`VCTest`, `VCTrainer`, `VCVehicleSpawner`, `VCGameplayDemo`, `VCGameDemo`) y
  `examples/` salieron de la web y de las guías públicas; solo quedan como arneses internos.

### 7.7 Riesgos asumidos

- Exe sin firmar → SmartScreen la primera vez; se documenta.
- `dotnet new install` toca el hive global de plantillas: se avisa y no se desinstala nada solo.
- `net8.0-windows` fuera de soporte desde 2026-11; `RollForward=LatestMajor` corre sobre el runtime
  instalado. Subir a `net10.0-windows` es una línea.
- Cualquier función fuera de §7.3–§7.6 queda para una fase posterior.

---

## 8. Pendientes abiertos (no bloquean la fase actual)

- [ ] **Discord propio** y enlazarlo en `README`, README del paquete y web.
- [ ] **Reserva del prefijo `GTABridge.*`** en nuget.org (correo a `account@nuget.org`).
- [ ] **README de la plantilla desfasado** en 1.0.0/1.0.1 (dice que el SDK no está publicado).
  Corregido en el repo; sale en la próxima versión del paquete.
- [ ] Subir el **social preview** a mano (Settings → General → Social preview, `assets/banner.png`).
- [ ] Revisar el AV preexistente al cerrar con el smoke (§5.31): resuelto con `CVehicle.Delete()`,
  pero conviene dejarlo cubierto por el smoke de cierre.
- [ ] `GameVersion` `internal` y solo VC (ver §1); `CPauseMenu` sin ground truth (ver §2).
- [ ] X1/X2 y delta en fullscreen exclusivo (ver §5); `ObjectPath` y `HasSaveGameFinished` (ver §6.3).

---

## 9. Fases futuras

### 9.1 Publicación y puerta de calidad

- [x] ~~Build desde un clon limpio sin `local.props` ni rutas de máquina.~~
- [x] ~~Tests, CI, `Generated/` y catálogo verdes; `release.ps1` genera paquetes y zip instalable.~~
- [x] ~~Documentación de usuario completa: instalar, compilar, primer mod, reportar un bug,
  compatibilidad y soporte.~~
- [x] ~~`CHANGELOG.md` al día y notas de release.~~
- [x] ~~Repo público, Pages, Issues, Discussions y release `v1.0.1`.~~
- [ ] Canal de soporte probado con un caso real (log + `crash-*/` + minidump).

### 9.2 Mantenimiento posterior

- [ ] **Traducción al inglés (1.1.0).** Web (36 páginas), READMEs de los paquetes y los **9.953
  comentarios XML** de 342 archivos C#. La 1.0.x se publica en español por decisión consciente; el
  alcance y el glosario están en [`docs/publicacion.md`](docs/publicacion.md).
- [ ] Ventana de deprecación: `[Obsolete]` en el minor N y eliminación en el MAJOR siguiente.
- [ ] Revisar offsets/wrappers cuando aparezca un fix que afecte a VC 1.0 EN.
- [ ] Seguir ampliando `Verified` a medida que la comunidad ejercite comandos.
- [ ] GTA III y San Andreas: **congelados**; solo se retomarían con una decisión explícita y un
  alcance nuevo.

---

## 10. Descartado por decisión (no son tareas)

- [x] ~~Intérprete SCM, transpilador o ejecutar `.cs`/`.cleo` ajenos.~~
- [x] ~~ABI de CLEO o dependencia de CLEO instalado.~~
- [x] ~~ImGui, file, ini, clipboard, bitwise o memory como comandos: ya están en .NET o en
  `Memory`.~~
- [x] ~~Enums de IDs de modelo o de `SfxMission`; duplicar `PedType`, `Weather`, `PickupType`,
  `GarageType` o `BlipColor`.~~
- [x] ~~Copiar el texto del GXT: solo se usan las claves.~~
- [x] ~~Fallback silencioso a `0`.~~
- [x] ~~Portar los 608 comandos SCM sin clase: C# ya tiene `if`, `while`, variables y `Math`.~~
- [x] ~~Soporte de GTA III y San Andreas (congelados).~~
- [x] ~~Editor de código dentro de Studio o distribución como `dotnet tool`: la GUI lanza el editor
  del usuario y se reparte como zip.~~

---

## 11. Identidad, licencia y créditos (cerrado)

- [x] ~~Licencia **MIT** en `LICENSE` y en los paquetes.~~
- [x] ~~Copyright: `(c) 2020 Zeyad A.` + `(c) 2026 GTABridge contributors`.~~
- [x] ~~`THIRD-PARTY.md` con plugin-sdk (zlib), EasyHook (MIT), paquetes `System.*`, Sanny Builder,
  datos del juego y CLEO Redux (no redistribuido).~~
- [x] ~~Nombre **`GTABridge`** (libre en NuGet, GitHub y dominios comprobados); rename completo.~~
- [x] ~~Créditos (Zeyad A./EightyVice, uwx, DK22Pac, Sanny Builder, CLEO Redux, EasyHook y testers)
  y aviso legal de no afiliación con Rockstar/Take-Two.~~
- [x] ~~Banner e icono propios; README reescrito con linaje, soporte y licencia.~~
- [x] ~~Metadatos de publicación (`Authors=ete-okkk`, `RepositoryUrl`, `PackageProjectUrl`, icono,
  README) y cuenta de nuget.org con API keys.~~
- [x] ~~Repo público con descripción, homepage, 11 topics, Issues, Discussions, secret scanning y
  Pages.~~
