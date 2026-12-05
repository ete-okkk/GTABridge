# GTABridge — TASKS

> **Backlog único del proyecto.** Reúne lo que ya está cerrado, la fase actual y lo que queda por
> hacer, en el orden en que se piensa atacar. `PLAN.md` sigue siendo el documento de diseño; esto es
> la lista de trabajo.
>
> **Última actualización:** 2026-12-05 (**1.0.1 publicada, 1.0.0 deslistada** y prueba del junior
> pasada en limpio; repo público con Pages, Issues/Discussions y release `v1.0.0`).
>
> **Siguiente tarea:** publicar el release `v1.0.1` (está en borrador), crear el **Discord** y pedir
> la **reserva del prefijo `GTABridge.*`** en nuget.org. La prueba del junior queda en §6.2.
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

- [x] ~~Loader C++/CLI: `DllMain` → hilo propio → `GTABridge.Main.Init`.~~
- [x] ~~Carga de plugins: `*.net.dll`, `*.cs` y `*.vb` desde la carpeta de plugins.~~
- [x] ~~`PluginInit()` una sola vez por tipo base; ctor por plugin; hook de tick y eventos.~~
- [x] ~~Migración a proyectos SDK-style, `net48` / `x86` / C# 7.3 y `GTABridge.Managed.slnf`.~~
- [x] ~~Target `Deploy` con una sola ruta (`GameFolder` = `GTABRIDGE_GAME_FOLDER` o `local.props`).~~
- [x] ~~Paquete NuGet `GTABridge.VC`, plantilla `dotnet new gtabridge-plugin`, `pack.ps1` y
  `release.ps1`.~~
- [x] ~~Diagnóstico: log por sesión, niveles, breadcrumbs, minidump y `Diagnostics.Once`.~~
- [x] ~~`dev.ps1`: vigila, compila, despliega y relanza el juego.~~
- [x] ~~Prefijo `[Id]` en el log, apagado real de `IPlugin` y teclas declaradas con aviso de
  conflictos (`Hotkeys`).~~
- [x] ~~`Game.SpawnVehicle`, `Game.Hud` y `LogOverlay` para la experiencia de modder.~~
- [x] ~~Smoke guiado con guardado/carga, cutscene y `Wasted`/`Busted`.~~
- [x] ~~Presupuesto de rendimiento medido: **3.176 B/frame** con 6 plugins cargados (puerta:
  < 64 KB/frame).~~
- [x] ~~Descartado por decisión: hot-reload real de assemblies (se usa `dev.ps1`).~~
- [x] ~~Descartado por decisión: desenganchar hooks en `ExitGame` (el proceso ya termina).~~
- [x] ~~Descartado por decisión: sustituir `EasyHook` (sin fallo medido).~~
- [ ] Revisar el fix conocido de `GameVersion`: hoy es `internal` y solo detecta VC. No bloquea
  porque el alcance es solo VC 1.0 EN.

---

## 2. ✅ Cobertura de Vice City (cerrada)

- [x] ~~**199 headers** de plugin-sdk VC, bloques 1–18, con layout y métodos nativos.~~
- [x] ~~Tablas ground truth de offsets, tamaños y direcciones en `docs/cobertura-vc.md`.~~
- [x] ~~18 bloques validados en partida con el smoke y los mods de ejemplo.~~
- [x] ~~Fingerprint del ejecutable: `3.088.896` bytes y PE checksum `0x002F4042`.~~
- [x] ~~`CMessages` con anillo de buffers nativos para textos que el juego guarda.~~
- [x] ~~Pool de objetos con stride real `0x1A0`; animaciones y nombres de nodo/hueso resueltos
  (`CAnimManager`, `NodeName`).~~
- [x] ~~Overlay Direct3D 8 opcional, desactivado por defecto, con `Reset` endurecido.~~
- [x] ~~Sin headers pendientes de wrapper; solo quedan fuera los que no tienen ground truth en
  plugin-sdk VC (`CCheat`, `CExplosion`, `CPauseMenu`, `CCollision`, `CGarage`).~~
- [ ] `CPauseMenu` no existe en plugin-sdk VC; si algún día hace falta, documentar la decisión y no
  inventar una dirección.

---

## 3. ✅ GTABridge.Gameplay — fases 0–2 cerradas en partida

- [x] ~~Runtime de scripts: `ScriptCall`, `Script`/`Wait`/scheduler, `ScriptContext`, handles con
  `Exists`, `GameplayException` y guard de hilo.~~
- [x] ~~`MissionScope` con limpieza automática por script, anidamiento, `RestartGame` y `ExitGame`.~~
- [x] ~~Catálogo curado: `Streaming`, `Ped`, `Car`, `Player`, `MapObject`, `Blip`, `Sphere`,
  `Pickup`, `World`, `Clock`, `Camera`, `Text`, `Hud`, `Stats`, `Audio`, `Fx`, `Pad`, `Mission`,
  `Roads`, `Zone`, `Gang`, `Garage`, `Phone`, `Txd`, `Restart` y vehículos especiales.~~
- [x] ~~Primer lote validado en partida (Fase 0): puente de opcodes, modelo, streaming, ped, coche,
  blip y limpieza.~~
- [x] ~~Fase 1 validada en partida: `Player`, `Sphere`, `World`, `Clock`, `Text`/`Hud`, `Territory`
  y `Car` con streaming explícito.~~
- [x] ~~Fase 2 validada en partida: `MissionScope`, `Roads`, `Zone` y lote B (`Gang`, `Txd`,
  `Phone`, `Garage`, `Restart`).~~
- [x] ~~Lote de vehículos especiales **V** (`Rc`/`Heli`/`Boat`/`Plane`/`Tank`), incluido el barco
  sobre agua (`CWaterLevel`).~~
- [x] ~~Catálogo de Fase 1 (`MapObject`, `Pickup`, `Stats`, `Audio`, `Fx`, `Camera`, `Hud`) con el
  tour **G**; `VCTerritory` se retiró como mod.~~
- [x] ~~Cutscenes y clases restantes (Fase 2 del catálogo, demo 0.9.3): `Cutscene`,
  `CutsceneObject`, `ObjectPath`, `CardDecks`, `Debugger`, `AttachToBone`/`Component`/`Vehicle`,
  polvo del heli y guard de componente inválido (§5.33).~~
- [x] ~~`AttachToComponent` curado: valida el nombre con `0x407BB0` y lanza `GameplayException` con
  la lista real de componentes en vez de la AV de `0x00406599`.~~
- [x] ~~Ciclo de vida explícito (§2.7.2): `CleanupMode.Delete` / `MarkAsNoLongerNeeded` y
  `Keep(ped/car/objeto)` por entidad. Cinco pasadas en partida dieron
  `delete=False/False/False; mark=True/True/True; keep=True/True/True` sin AV
  (`gtasdk-2026-12-04_232221.log`).~~
- [x] ~~Demo **0.9.5**: **Y** prueba el ciclo de vida (se movió de **K** porque
  `VCVehicleSpawner` ya usaba esa tecla). Cinco pasadas en partida dieron el resultado esperado
  (`gtasdk-2026-12-04_233349.log`), sin aviso de conflicto y sin AV.~~
- [x] ~~`Fx.DrawShadow` fuera de alcance por decisión: VC no expone `CShadows` en plugin-sdk.~~

---

## 4. ✅ Catálogo Sanny tipado — fases 0–1 cerradas en partida

- [x] ~~`tools/CommandGen` (net8): `--refresh-data`, `--generate`, `--check` y `--self-test`.~~
- [x] ~~`NativeTable.g.cs` con los **1.436** nativos y `Native.Call/Check/Run/Get<T>` como escape
  hatch.~~
- [x] ~~**46 enums** generados y `Model`, `WeaponModel`, `ObjectModel`, `ZoneKey`, `NavZoneKey`,
  `GxtKey`.~~
- [x] ~~Catálogos: 126 peds, 107 vehículos, 37 armas, 317 objetos comunes, 44 zonas de `info.zon`,
  12 de `navig.zon` y 2.449 claves GXT.~~
- [x] ~~`docs/comandos-vc.md`, `docs/catalogos-vc.md` y `docs/coverage.json` generados.~~
- [x] ~~**38 clases Sanny → 36 tipos C#**; **637 wrappers generados + 173 `CoveredBy` = 810/828**
  comandos con clase (97,8%). Los 18 restantes están excluidos con motivo en `coverage.json`
  (`Credits` 3 + `Math` 15).~~
- [x] ~~**Auditoría independiente de cobertura**~~ **Cerrada el 2026-12-05** con
  `tools/CommandGen/verify-coverage.ps1` (no confía en el generador; cruza `natives.json`,
  `docs/comandos-vc.md`, los `[Sanny]` de `Generated/Commands` y las firmas reales por reflexión):
  **810/810** comandos en alcance con wrapper o `CoveredBy`, los **608 sin clase** fuera (C# cubre
  `if`/`while`/variables/`Math`), los **18 excluidos** con motivo, **0 opcodes `>= 0A00`** (las
  extensiones de CLEO Redux no se importan) y **90 `Verified`** con log. Sin huecos.
- [x] ~~Salidas múltiples como `out`, `Create` con guard de streaming y `MissionScope.Track`,
  `Index`/`Handle` por clase y `CarGenerator` como handle nuevo.~~
- [x] ~~Demo **0.7.1** con 14 familias, a pie y con coche, sin AV.~~
- [x] ~~Guard de streaming en `Ped.GiveWeapon` (error con remedio si falta el modelo del arma) y
  trace opt-in de opcodes (`GTABRIDGE_TRACE_OPCODES=1`).~~
- [x] ~~Zonas corregidas: `ZoneKey` es de `info.zon`; los opcodes usan `NavZoneKey` (`navig.zon`).
  Un `ZoneKey` en `IS_PLAYER_IN_ZONE` producía AV en `0x004DD75A`.~~
- [ ] `GameRules.HasSaveGameFinished` (`03D9`) devuelve `True` en partida nueva. Confirmar qué
  global lee contra el binario antes de documentarlo o corregir la lectura. No bloquea.
- [ ] Marcar como `Verified` el resto de los wrappers **solo cuando un mod o el smoke los
  ejercite**. El mecanismo ya existe (§6.2): `spec/verified.json` es la evidencia y
  `coverage.json` publica el estado por comando; están en `Verified` los 90 con log.
- [ ] Overrides manuales para los comandos que no encajan en el mapa de tipos y los flags de
  dominio (`CarProofs`, `WeaponSlot`, …). Las salidas múltiples ya están resueltas como `out`.
- [ ] `ObjectPath.Start`/`SetSpeed`/`SetPosition` siguen `Generated`: necesitan una ruta grabada
  por una misión. `Initialise`/`Clear` ya se ejercitaron.

---

## 5. ✅ Ratón / UI — Fase 3 cerrada en partida el 2026-12-04

- [x] ~~`Game.Mouse`: `Visible`, `Captured`, `Position`, `Delta`, botones y rueda.~~
- [x] ~~Contador propio de `ShowCursor`, `ClipCursor` a la ventana y recentrado.~~
- [x] ~~`UiMode` anidable con gate en `CPad::UpdateMouse` y `ClearMouseHistory` al entrar/salir.~~
- [x] ~~Restauración en `ExitGame`/`RestartGame`, cierre por `MissionScope` y Wasted/Busted.~~
- [x] ~~Matriz validada en partida: ventana, pantalla completa, `Alt+Tab`, menú de pausa, anidado,
  50 toggles, cargar partida, a pie, en coche y durante una cutscene.~~
- [x] ~~`X` durante una cutscene con arnés **F10** no bloqueante
  (`gtasdk-2026-12-04_204914.log`).~~
- [x] ~~`--check` no se toca: el ratón no entra en el catálogo Sanny.~~
- [ ] Botones **X1/X2**: solo si el ratón de prueba los tiene; el estado ya sale de
  `CMouseControllerState.Bmx1/Bmx2` y `VK_XBUTTON1/2`.
- [ ] Delta en **fullscreen exclusivo**: si el juego recentra el cursor cada frame, `Position` puede
  quedarse clavada; medir y, si pasa, acumular el delta crudo de `CPad::UpdateMouse`.

---

## ▶ 6. FASE ACTUAL — 4. Cierre y experiencia de modder

**Objetivo:** que un modder nuevo pueda instalar, escribir y depurar un mod de 30 líneas solo con la
documentación, en menos de 15 minutos, y que el catálogo esté en un estado honesto (`Verified` solo
con evidencia).

### 6.1 Ya hecho dentro de la fase

- [x] ~~Ciclo de vida explícito por entidad (`CleanupMode` + `Keep`, §2.7.2).~~
- [x] ~~Modelos tipados en todo lo público (§2.7.1): demo, smoke, XML docs, plantilla, fachada y
  guías con `Model.*`; `Game.SpawnVehicle(Model)` y `Model.TryFind`. Validado en partida el
  2026-12-05 (`gtasdk-2026-12-05_102635.log`, demo 0.9.5). Sin alias `Model.MALE01`: la
  correspondencia con Sanny queda en la guía de migración.~~
- [x] ~~Smoke `CheckPhase2` y extras nativos de la Fase 2 del catálogo.~~
- [x] ~~Arnés de cutscene **F10** y **X** dentro de la cutscene, con guard de componentes.~~
- [x] ~~Demo reducida a ejemplo mínimo (**F9** monta/limpia, **U** sale) para no chocar con WASD.~~
- [x] ~~`docs/web` con quickstart, tutorial de plugin, recetas, guías y referencia API buscable.~~
- [x] ~~`api.json` al día y regenerado tras los últimos cambios (`gen-api.js`).~~
- [x] ~~`AGENTS.md`, `PLAN.md`, `docs/ejemplos.md` y la bitácora al día con el estado real.~~
- [x] ~~CI con build `-warnaserror`, tests, `Generated/` y catálogo al día, paquetes y artefacto
  `api-site`.~~

### 6.2 Trabajo pendiente de la fase actual

- [x] ~~**Plantilla `dotnet new` + ejemplo `.cs` suelto.**~~ **Cerrada en partida el 2026-12-05**
  (`gtasdk-2026-12-05_120344.log` con sonda y `gtasdk-2026-12-05_121400.log` con el ejemplo limpio,
  §6.16 de la bitácora). Ciclo local: `.\pack.ps1 -Version 1.3.0`,
  `dotnet new gtabridge-plugin -n Prueba` → `dotnet build` → `-t:Deploy` contra una carpeta
  temporal (copia `Prueba.net.dll` + runtime). En el juego, el Infernus de la plantilla se creó con
  **G** (`gtasdk-2026-12-05_113301.log`). `examples/EjemploSuelto.cs` se compiló en memoria
  (`loaded EjemploSuelto`), creó `ped Ped(257) con WEAPONTYPE_M4` + `blip Blip(0)` a las 12:14:07 y
  `MissionScope` los limpió a las 12:14:22 (15,2 s reales, sin sonda:
  `ped Ped(invalid); blip Blip(invalid)`), sin AV. La primera pasada destapó dos fallos reales, ya
  corregidos: la carga en caliente no resolvía `GTABridge` (`ReflectionTypeLoadException`, arreglado
  con `AssemblyResolve`) y el reloj de juego retrocedía al cargar partida y colgaba `Wait.Ms`
  (§5.34, `MonotonicClock`); además `Blip.Remove` ignoraba el handle `0`. Tests: **160/160**.
- [x] ~~**Guía de migración Sanny → GTABridge.**~~ **Cerrada el 2026-12-05.**
  Página `docs/web/content/guia-migracion.js` (`#/guia-migracion`): tabla de equivalencias
  (`#MALE01` → `Model.Male01`, `CREATE_CHAR`, `MARK_*_AS_NO_LONGER_NEEDED`, `wait`, `if`/`while`,
  variables locales, texturas, GXT), ejemplos Sanny/C# lado a lado y las trampas ya documentadas
  (`NavZoneKey` frente a `ZoneKey`, `ScriptString` de 7 caracteres, streaming explícito y reloj de
  `Wait.Ms` al cargar partida). Los ejemplos C# se compilaron contra `GTABridge.csproj` fuera del
  juego (0 errores); la página está registrada en `docs/web/index.html` y enlazada desde el
  quickstart. Tests **160/160**.
- [x] ~~**Estado `Verified` por comando (infraestructura, 2026-12-05).**~~
  `tools/CommandGen/spec/verified.json` es la fuente de evidencia (nombre Sanny + fecha + log);
  `--check` falla si un nombre no existe, no tiene clase o es de una clase excluida.
  `docs/coverage.json` gana `typed.commands` (`Total` 810, `ByStatus`
  `Verified`/`Ported`/`Generated`, `ByClass` y `VerifiedCommands` con comando C#, opcode, fecha y
  log). `docs/comandos-vc.md` añade
  `Estado` por opcode y `Verified` por clase. Semilla: **84 comandos** con log de las fases 0-2,
  ampliada a **90** por la pasada del smoke.
  Tests: build, `--check`, `--self-test` y **160/160**.
- [x] ~~**Smoke por familia (código, 2026-12-05).**~~ `GTABridge.Smoke.CheckFamilies` crea, lee,
  modifica y borra `Ped`, `Car`, `MapObject`, `Blip`, `Sphere`, `Pickup`, `ScriptFire` y ejercita
  `Text`, `Hud` y `Clock`, todo dentro de un `MissionScope`; al cerrar exige que ped/coche/objeto
  hayan desaparecido (el blip lo quita el scope, con un frame de gracia en `Exists`). Deja
  `verified-candidate: OPCODE (Tipo.Miembro)` por comando.
  El trabajo destapó y corrigió el choque `World`/`Weather` (un fichero por tipo C#; antes
  `SET_ALLOW_HURRICANES` se contaba pero no existía).
- [x] ~~**Pasada en partida del smoke por familia.**~~ **Cerrada el 2026-12-05**
  (`gtasdk-2026-12-05_133726.log`): `SMOKE OK`, sin AV, con `familias: crear / leer / modificar /
  borrar`, las siete familias `ok` y `MissionScope` cerrando con 7 entidades y 0 modelos. Seis
  `verified-candidate` nuevos pasaron a `spec/verified.json`: `SET_CHAR_HEALTH`, `PRINT`,
  `GET_OBJECT_HEADING`, `SET_OBJECT_HEADING`, `DISPLAY_ONSCREEN_TIMER` y `CLEAR_ONSCREEN_TIMER`.
  `typed.commands` queda en **90 `Verified`** / 147 `Ported` / 573 `Generated`.
- [x] ~~**Repaso de la web contra la API actual**~~ **Cerrado el 2026-12-05**: quickstart y
  plantilla alineados con `dotnet build`/`-t:Deploy` y `dotnet new gtabridge-plugin`; `api.json`
  regenerado (446 tipos, incluye `World.SetAllowHurricanes` que faltaba); tutorial con la fachada
  `Game` + script de 30 líneas con `MissionScope`; corregidos `Common` (mayúscula), retorno de
  `FindPlayerSpeed`, `CStats.PedsKilledOfThisType`, `CWorld.Players`, `ScriptString` en
  `Scripting`, `CSprite2d.DrawRect(ref CRect, ...)`, `ref new CRGBA(...)` y `CText.CKeyEntry`;
  ejemplos actualizados a las teclas vivas
  (J/K/L/O, F12/F4/H, F9/F10/Y/X/U) y `VCTerritory` sustituido por `VCGameplayDemo`.
- [x] ~~**Presupuesto de rendimiento**~~ **Cerrado el 2026-12-05**: el smoke ya fallaba por encima
  de 64 KB/frame; ahora imprime el presupuesto junto a la medida, lo deja configurar con
  `GTABRIDGE_SMOKE_MAX_ALLOC_KB` (por defecto 64) y documenta la referencia de **3.176 B/frame** con
  seis plugins en `recomendaciones`, `arquitectura.md` y `build.md`. La evidencia en partida es
  `gtasdk-2026-12-05_133726.log` (238 B/frame, `ok asignaciones por frame < 64 KB`).
- [x] ~~**Onboarding offline desde los paquetes locales.**~~ **Cerrado el 2026-12-05.** La plantilla
  añade `artifacts\` como fuente adicional solo si la carpeta existe y un parámetro `Artifacts` (por
  defecto `..\artifacts`), sin `nuget.config`; el flujo completo está en `docs/build.md` §7–§8,
  quickstart, plantilla, tutorial,
  `README` y los README de los dos paquetes. El tutorial usa `Player.Local.Position` para que el ped
  aparezca junto al jugador. Validado con `NUGET_PACKAGES` vacío y hive de plantillas aislado,
  instalando el `.nupkg` de plantilla desde `artifacts\`: proyecto en la raíz del repo
  (`..\artifacts`) y fuera del repo (`--Artifacts <ruta>`), ambos con restore y build sin errores.
  Publicar en NuGet queda para después de cerrar nombre, licencia y créditos (§9); no bloquea la
  prueba.
- [x] ~~**Renombre a GTABridge (2026-12-05).**~~ Namespace `GTABridge`, assembly `GTABridge.dll`,
  paquetes `GTABridge.VC`/`GTABridge.VC.Templates`, plantilla `gtabridge-plugin`, carpeta
  `<juego>\GTABridge\`, loader `GTABridgeLoader.asi`, variables `GTABRIDGE_*` y logs `gtabridge-*`.
  Rompe los mods existentes (pre-1.0, decisión consciente). Build y **160/160** tests;
  `Generated`, catálogo y API regenerados. Los logs históricos conservan `gtasdk-*`.
- [x] ~~**Publicar en nuget.org.**~~ **Publicado el 2026-12-05.** `GTABridge.VC` y
  `GTABridge.VC.Templates` 1.0.0 están disponibles en el feed (indexados a las 16:29). Verificado
  desde una carpeta limpia y con `NUGET_PACKAGES` vacío: `dotnet new install
  GTABridge.VC.Templates` descarga de nuget.org, `restore`/`build` pasan, el paquete trae
  `build/native/GTABridgeLoader.asi` y `Deploy` lo copia junto a `gta-vc.exe`. Repo público, Pages y
  release `v1.0.0` publicados. La lista queda en
  [`docs/publicacion.md`](docs/publicacion.md).
- [x] ~~**Prueba del junior (primera pasada).**~~ **Hecha el 2026-12-05 por ete-okkk en una
  instalación limpia.** La instalación desde nuget.org, `restore`/`build` y `Deploy` funcionaron,
  pero el juego arrancó con `hooks: 0` y `FileNotFoundException` de EasyHook: el CLR no resolvía
  las dependencias desde `<juego>\GTABridge\` cuando no había una copia en la raíz. **Fallo real
  de la 1.0.0**, corregido con un `AssemblyResolve` en `Main.Init`; verificado después sin
  EasyHook en la raíz (`hooks: 11`, Infernus creado). Se publica como **1.0.1**.
- [x] ~~**Publicar 1.0.1.**~~ **Publicado el 2026-12-05 21:05 UTC** (`GTABridge.VC`); la plantilla
  1.0.1 se subió a la vez y quedó indexada a las 21:14. El paquete del feed lleva la firma de
  repositorio de nuget.org (`.signature.p7s`, ~13 KB), por eso su SHA-256 no coincide con el
  `.nupkg` local; el `GTABridge.dll` de dentro sí es idéntico al build verificado en partida.
- [x] ~~**Prueba del junior (segunda pasada, 1.0.1).**~~ **Hecha el 2026-12-05, 17:26–17:33.** Se
  borraron del juego todos los artefactos del SDK (`GTABridge\`, `GTABridgeLoader.asi`,
  `EasyHook*.dll` de la raíz), se desinstaló la plantilla, se vació la caché HTTP y se restauró
  con una carpeta de paquetes vacía: el escenario de una máquina que nunca tuvo GTABridge. Solo con
  la documentación publicada (`#/quickstart` y `#/tutorial-plugin`): `dotnet new install
  GTABridge.VC.Templates` → 1.0.1; `dotnet new gtabridge-plugin`; `local.props`; el script de 30
  líneas en `Demo.cs`; `dotnet build -t:Deploy`. **De cero a desplegado: ~2 min 20 s** (sin contar
  una interrupción manual). El `Deploy` **creó** `<juego>\GTABridge\` y dejó el
  `GTABridgeLoader.asi` junto a `gta-vc.exe` (en la raíz no hay EasyHook). En partida:
  `version 1.0.1 | hooks: 11 | plugins: 2`, `loaded Demo` y `loaded MiPlugin.Plugin`; el ped con M4
  y el blip aparecen y `[Demo] MissionScope('Demo') cerrado: 2 entidades, 1 modelos` a los 15 s.
  Sin AV ni excepciones. **Fricciones encontradas y corregidas en la web:** el tutorial imprimía
  `M_PASS` y salía «¡MISIÓN SUPERADA! **$H**» (el marcador GXT en crudo) → ahora usa una cadena
  literal; no decía en qué archivo va el script → ahora indica `Demo.cs`; y no avisaba de que la
  consola del log se abre encima del juego y roba el foco → ahora lo explica con
  `GTABRIDGE_CONSOLE=0`. Ojo: el juego de la máquina de pruebas tiene otros mods (CLEO, modloader,
  SilentPatch, etc.); se quitó GTABridge, no el resto, así que no es un vanilla literal.
- [x] ~~**Deslistar la 1.0.0 de ambos paquetes.**~~ **Hecho el 2026-12-05.** El lápiz de *Manage
  Packages* abre la página **Edit** de la versión; el deslistado es la casilla «List … in search
  results» desmarcada. El API devuelve `"listed": false` para `GTABridge.VC` 1.0.0 y
  `GTABridge.VC.Templates` 1.0.0, y `true` para las 1.0.1.
- [ ] **▶ SIGUIENTE PASO — Publicar el release `v1.0.1`.** Está en borrador con el zip y los dos
  `.nupkg`: `gh release edit v1.0.1 --repo ete-okkk/GTABridge --draft=false`.
- [ ] **README de la plantilla desfasado en 1.0.0/1.0.1.** Dice que `GTABridge.VC` aún no está
  publicado. Corregido en el repo (abre con `dotnet new install`); sale en la próxima versión.
- [ ] **Discord y reserva del prefijo `GTABridge.*`.** Crear el Discord y enlazarlo; enviar la
  petición a `account@nuget.org`.

### 6.3 Pendientes abiertos que no bloquean la fase

- [ ] `ObjectPath.Start`/`SetSpeed`/`SetPosition` (ruta grabada por una misión).
- [ ] `GameRules.HasSaveGameFinished` (`03D9`).
- [ ] Decidir si los otros mods de ejemplo (`VCTest`, `VCTrainer`, `VCGameDemo`,
  `VCVehicleSpawner`) siguen en el `Deploy` por defecto o se mueven a `_disabled_plugins_`/un perfil
  de pruebas. Sus teclas no chocan con WASD, pero **H** es la bocina del juego.
- [ ] Botones X1/X2 y delta en fullscreen exclusivo (ver Fase 3).
- [ ] Borde 3D opcional de territorios: recuperar los `C3dMarkers` de las esquinas del histórico
  `VCTerritory` como extra de presentación, sin meterlo en la clase de lógica.

---

## 7. Fases futuras (después de la fase actual)

### 7.1 Publicación y puerta de calidad

- [x] Build desde un **clon limpio** sin `local.props` ni rutas de máquina.
- [x] Tests, CI, `Generated/` y catálogo verdes; `release.ps1` genera paquetes y zip instalable.
- [x] Documentación de usuario completa: instalar, compilar, primer mod, reportar un bug,
  compatibilidad y estado de soporte explícito.
- [x] `CHANGELOG.md` al día y notas de release ("qué tienes que hacer / qué se arregla / qué se
  rompe").
- [ ] Canal de soporte y reporte de bugs (log + `crash-*/` + minidump) probado con un caso real.
- [x] **Sin beta cerrada:** la 1.0.0 salió pública directamente el 2026-12-05.
- [x] Repo público, GitHub Pages, Issues y Discussions activados.
- [ ] Revisar el AV preexistente al cerrar con el smoke (§5.31): ya resuelto con
  `CVehicle.Delete()`, pero conviene dejarlo cubierto por el smoke de cierre.

### 7.2 Mantenimiento posterior

- [ ] **Traducción al inglés (1.1.0).** Web (36 páginas, ~200 KB), READMEs de los paquetes y los
  **9.953 comentarios XML** de 342 archivos C# que alimentan la referencia API y el IntelliSense.
  La 1.0.0 se publicó en español por decisión consciente; el alcance y el glosario están en
  [`docs/publicacion.md`](docs/publicacion.md).
- [ ] Ventana de deprecación: `[Obsolete]` en el minor N y eliminación en el MAJOR siguiente.
- [ ] Revisar los offsets/wrappers cuando aparezca un fix que afecte a VC 1.0 EN (sin abrir otros
  builds).
- [ ] Seguir ampliando `Verified` a medida que la comunidad ejercite comandos.
- [ ] GTA III y San Andreas: **congelados**; solo se retomarían con una decisión explícita y un
  alcance nuevo.

---

## 8. Descartado por decisión (no son tareas)

- [x] ~~Intérprete SCM, transpilador o ejecutar `.cs`/`.cleo` ajenos.~~
- [x] ~~ABI de CLEO o dependencia de CLEO instalado.~~
- [x] ~~ImGui, file, ini, clipboard, bitwise o memory como comandos: ya están en .NET o en
  `Memory`.~~
- [x] ~~Enums de IDs de modelo (`Model` resuelve por nombre) o de `SfxMission` (son strings).~~
- [x] ~~Duplicar `PedType`, `Weather`, `PickupType`, `GarageType` o `BlipColor`.~~
- [x] ~~Copiar el texto del GXT: solo se usan las claves.~~
- [x] ~~Fallback silencioso a `0`.~~
- [x] ~~Portar los 608 comandos SCM sin clase: C# ya tiene `if`, `while`, variables y `Math`.~~
- [x] ~~Soporte de GTA III y San Andreas (congelados).~~

---

## 9. Identidad, licencia y créditos (lo último, antes de publicar)

> Estas decisiones no bloquean el desarrollo, pero **sí** la puerta de publicación. Se dejan al final
> a propósito: primero el SDK, después la marca.

- [x] ~~Licencia **MIT** añadida en `LICENSE` y declarada en los paquetes NuGet.~~
- [x] ~~**Titularidad del copyright.**~~ `LICENSE` conserva `Copyright (c) 2020 Zeyad A.` y añade
  `Copyright (c) 2026 GTABridge contributors`; los paquetes declaran el mismo copyright.
- [x] ~~**Compatibilidad de licencias de terceros.**~~ `THIRD-PARTY.md` con plugin-sdk (zlib),
  EasyHook (MIT), paquetes `System.*` (MIT), los datos factuales de Sanny Builder, los datos del
  juego y CLEO Redux (no redistribuido).
- [x] ~~**Nombre definitivo.**~~ **`GTABridge`** (2026-12-05): libre en NuGet, GitHub y todos los
  dominios comprobados; válido para III/VC/SA. Rename completo de namespace, assembly, paquetes,
  plantilla, repo, carpeta, loader y variables.
- [x] ~~**Créditos.**~~ Zeyad A. (EightyVice), uwx, DK22Pac y plugin-sdk, Sanny Builder, CLEO Redux,
  EasyHook y los testers, en `README` y `THIRD-PARTY.md`.
- [x] ~~**Aviso legal.**~~ `README` y `THIRD-PARTY.md`: sin afiliación con Rockstar/Take-Two y sin
  distribuir `gta-vc.exe`, assets, partidas ni binarios de terceros sin licencia compatible.
- [x] ~~**Marca y README.**~~ Banner propio en `assets/banner.png`, icono `assets/icon.png`, README
  reescrito con linaje, soporte y licencia. El Discord propio se enlazará cuando se cree.
- [x] ~~**Metadatos de publicación.**~~ `Authors=ete-okkk`, copyright compartido, `RepositoryUrl`,
  `PackageProjectUrl`, icono y README en ambos paquetes.
- [x] ~~**Cuenta de nuget.org.**~~ Correo confirmado el 2026-12-05; API keys y Trusted Publishing
  disponibles.
- [x] ~~**Publicar en nuget.org.**~~ **Hecho el 2026-12-05:** `GTABridge.VC` y
  `GTABridge.VC.Templates` 1.0.0 indexados; plantilla, restore, build y `Deploy` verificados desde
  el feed público en una carpeta limpia.
- [ ] **Publicar 1.0.1 y deslistar 1.0.0.** El arreglo del `AssemblyResolve` (EasyHook en
  instalación limpia) sale como 1.0.1. Subir el SDK y la plantilla, verificar sin EasyHook en la
  raíz y deslistar 1.0.0 desde Manage Packages; no se puede borrar.
- [x] ~~**Visibilidad del repositorio.**~~ **Público** (decisión 2026-12-05): el código se publica
  con licencia MIT, como el proyecto original, para que la gente lo encuentre y le dé estrellas.
  Se activan GitHub Pages, Issues y Discussions; el proyecto sigue cerrado a contribuciones. El
  loader viaja dentro de `GTABridge.VC`, así que el GitHub Release es una comodidad, no un
  requisito de instalación.
- [x] ~~**Abrir el repositorio.**~~ Descripción, homepage, 11 topics, Issues, Discussions, secret
  scanning y Pages (Source: GitHub Actions) activados; `pages.yml` desplegado y verificado en
  `https://ete-okkk.github.io/GTABridge/`. Queda subir el **social preview** a mano
  (Settings → General → Social preview, `assets/banner.png`).
- [x] ~~**GitHub Release `v1.0.0`.**~~ Tag `v1.0.0` publicado y release con
  `GTABridge.VC-1.0.0.zip` + los dos `.nupkg`.
- [ ] **Canal de soporte.** Crear el Discord propio y enlazarlo en `README.md`, en el README del
  paquete y en la web; Issues/Discussions son el canal público de bugs y dudas.
- [ ] **Prueba del junior** desde el paquete publicado (script de 30 líneas en < 15 min), y anotar
  la evidencia en §6.2.
