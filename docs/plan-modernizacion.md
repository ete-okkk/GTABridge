# GTASDK.NET — Modernización y Futuro

> **Estado:** propuesta abierta (v2)
> **Ámbito:** GTA Vice City **1.0 EN** — build único, fijo y permanente
> **Runtime:** .NET Framework **4.8 / x86** — sin cambios
> **Publicación:** repo privado hasta superar la puerta de calidad de §9
> **Objetivo:** que crear, depurar y **actualizar** un mod de VC deje de depender de conocimiento tribal, y que publicar una versión corregida sea un proceso de minutos, no de días.

---

## 0. Resumen ejecutivo

El SDK ya está **funcionalmente completo** para VC: 18 bloques de clases cerrados, overlay D3D8, scripting, eventos, 4 mods de ejemplo validados en partida. El problema ya **no es cobertura de API**, es todo lo que rodea al mod:

| Dimensión | Hoy | Objetivo |
|---|---|---|
| Compilar | Editar a mano 233 `<Compile Include>` | Globbing (SDK-style csproj) |
| Referenciar | `HintPath` a `C:\Users\ete\...` | `PackageReference` (NuGet) |
| Desplegar | 3 rutas absolutas distintas y `build.bat` | Target `Deploy` con una sola variable |
| Descubrir la API | Leer 235 archivos `.cs` | IntelliSense con XML docs + fachada `Game` |
| Saber qué rompió | Consola efímera + diálogo de Windows | Log a fichero + breadcrumbs + minidump |
| Publicar una corrección | Manual, sin memoria de lo que cambió | CI + SemVer + `release.ps1` |

**La pieza que hoy no existe y que más duele a medio plazo es el ciclo de soporte**: el SDK arranca dentro de un proceso ajeno (GTA VC), con direcciones hardcodeadas y errores nativos que `try/catch` no captura. Cuando un modder reporte "mi mod peta al guardar", sin instrumentación no hay nada que investigar. Este documento dedica la **sección 5** íntegra a ese ciclo: qué captura el SDK, qué te manda el modder, cómo se triage, cómo se corrige sin romper a los demás, y cómo se publica la versión.

---

## 1. Diagnóstico (con evidencia del repo)

| # | Dolor | Evidencia |
|---|---|---|
| 1 | **Build frágil**: 233 `<Compile Include>` manuales | `GTASDKNET/GTASDKNET.csproj`; AGENTS §2: "al añadir un `.cs` hay que meterlo a mano o no se compila" |
| 2 | **Rutas de máquina en el repo** | `GTASDKNET.csproj` Debug escribe en `..\..\GTA III\mss\GTASDK.NET\` (el SDK de VC se despliega **en la carpeta de GTA III**); `VCTest.csproj` en `..\..\GTAVC\...`; `PluginVC/TuPlugin.csproj` con `HintPath C:\Users\ete\...`; `build.bat` con `C:\Program Files (x86)\Grand Theft Auto Vice City` |
| 3 | **Sin tests ni CI** | No hay `.github/`, ni proyecto de tests. El harness (85 checks) vive en `%TEMP%\opencode\phasea\PhaseATest.cs` |
| 4 | **Sin NuGet ni plantilla** | `PluginVC/` es una carpeta con `build.bat`, `TuPlugin.csproj` y un README con pasos manuales |
| 5 | **Sin IntelliSense documentado** | 4.518 miembros públicos vs 1.565 `<summary>` (~35 %); el csproj **no emite** `DocumentationFile` |
| 6 | **Versión sin significado** | `GTASDKNET/Properties/AssemblyInfo.cs`: `AssemblyVersion 1.0.0.0` fija desde 2020 |
| 7 | **Errores invisibles** | `Main.EnsureConsole` abre consola siempre; `SourceCompiler` bloquea con `MessageBox.Show`; no hay log a fichero (solo la traza de arranque `%TEMP%\GTASDK.NET.startup.log`) |
| 8 | **Diagnóstico imposible ante crash nativo** | AGENTS regla 13: un AV `0xC0000005` **no** lo captura `try/catch` en .NET 4. Sin breadcrumbs, no se sabe qué plugin ni qué llamada lo provocó |
| 9 | **Dedupe roto** | `PluginEventsManager.ReportMessage`: al pasar de 50 errores hace `ReportedErrors.Remove(message)`, borrando el mensaje recién insertado |
| 10 | **Coste por frame** | `GameEvents.Raise` → `GetInvocationList()` + `DynamicInvoke` + `lock` por suscriptor en `GameTick`/`Draw`/`DrawHud` |
| 11 | **2.223 direcciones hex hardcodeadas** vs **73 símbolos** en `Base/offsets.json` | Migración explícitamente diferida (AGENTS Fase A) |
| 12 | **Doc buena escondida** | `README.md` raíz = 15 líneas; no menciona `docs/web` (2 MB de `api.json` commiteado) |
| 13 | **Dependencia en fin de vida** | EasyHook 2.7.7097 vía `packages.config`, sin mantenimiento |
| 14 | **Sin contrato al cargar** | Un plugin compilado contra un SDK más nuevo falla con `MissingMethodException` sin explicación |

---

## 2. Alcance y decisiones

### 2.1 Dentro
- Tooling: csproj, NuGet, plantilla, CI, release automatizado.
- Diagnóstico: logging, breadcrumbs, minidump, interruptores de bisección.
- DX de API: fachada `Game`, helpers de seguridad, docs XML.
- Mantenibilidad: símbolos, generador de `Generated/`, dispatch de eventos.
- **Ciclo de soporte completo** (reporte → triage → fix → release).

### 2.2 Fuera (decidido)
| Descartado | Motivo |
|---|---|
| GTA III y GTA SA | Sin interés del usuario. `IIIExample`/`SAExample` se marcan como WIP congelado; no se tocan `III/` ni `SanAndreas/` |
| Probes de `gta3.exe`/`gta_sa.exe` en `GameInfo` | Consecuencia de lo anterior |
| Migración a .NET 8/9 | Obligaría a reescribir `GTASDKLoader` (C++/CLI, `/clr`, `mscoree.lib`) y el host. No aporta al modder |
| VC 1.1 / Steam / cualquier otra build | **Cerrado y permanente: VC 1.0 EN es el estándar del proyecto.** Se construyó sobre 1.0 EN y se mantiene solo en 1.0 EN. `SignatureScanner`, tablas multi-build y probes de build salen del plan definitivamente |
| Sustituir EasyHook | Solo con un fallo medido y reproducible. Es el punto de mayor riesgo del SDK |

### 2.3 Principio rector
> **Todo cambio del SDK es aditivo.** Un mod compilado contra 1.0 debe cargar en 1.x sin recompilar.

### 2.4 Consecuencias de fijar VC 1.0 EN

Que el objetivo sea una única build no es una limitación: **simplifica** el diseño y ahorra trabajo real.

| Consecuencia | Efecto |
|---|---|
| Las 2.223 direcciones son estables | No hace falta detección por firma ni tabla por build |
| `GameInfo` se queda en VC 1.0 EN | El fingerprint (tamaño 3.088.896 + PE checksum `0x2F4042`) pasa de "confirmación" a **puerta de seguridad**: si no coincide, el SDK **no instala hooks** y lo dice en el log |
| `Addr`/`offsets.json` se mantiene solo por orden interno | Un único sitio por dirección, no por portabilidad |
| La matriz de validación es cerrada | "Funciona en VC 1.0 EN" es una afirmación verificable, no una aspiración |
| El README lo dice en la primera línea | Evita el 90 % de los reportes inútiles ("no me va en el Steam") |

**Añadir a la Fase 0:** si `GameInfo.IsFingerprintExact == false`, el SDK arranca en modo degradado — sin hooks, sin plugins, con un mensaje claro en el log (y un aviso on-screen opcional). Hoy las direcciones equivocadas significan crash; con esta puerta, significan un error legible.

---

## 3. Contrato de compatibilidad

Estas son las reglas que el plan **no puede violar**, porque cada una rompe mods ya publicados. Se documentan en `docs/compatibilidad.md` y se revisan en cada release (sección 5.7).

1. **No eliminar ni renombrar miembros públicos.** Primero `[Obsolete("...", false)]`, se mantiene ≥1 minor, se elimina solo en un MAJOR.
2. **No cambiar la semántica de un miembro existente.** `CWorld.Players[0].Ped`, `CVehicle.Create`, `Scripting.Invoke`, `CFont.PrintString` se comportan igual. Las mejoras van en la fachada nueva (`Game.*`) o en miembros nuevos (`TryGetPlayer`, `IsValid`).
3. **`GameEvents.Raise` conserva**: orden de suscripción, aislamiento por suscriptor (try/catch individual) y firmas de los delegados. La reescritura por rendimiento es **interna**.
4. **`PluginInfo` es opcional.** Sin `Game`/`Id` se infiere del tipo base como hoy. Un manifiesto ausente nunca impide cargar; como mucho emite un aviso en el log.
5. **El núcleo del SDK vive una sola vez** en `GTASDK.NET\GTASDKNET.dll`. El paquete NuGet es de compilación + props de deploy, **no** duplica el runtime.
6. **Nombres públicos del SDK no se tocan** (`GTASDKNET`, namespaces `GTASDK`, `GTASDK.ViceCity`). El assembly no está firmado con nombre fuerte, así que el binding es por nombre simple: renombrarlo sí rompería en runtime.
7. **La convención `X.net.dll` y la carpeta de plugins no cambian.**

---

## 4. Hoja de ruta por fases

Cada fase declara: **objetivo**, **entregables**, **criterio de aceptación** (verificable, no opinable) y **riesgo**.

---

### Fase 0 — Cimientos de diagnóstico y DX *(≈2 días · P0)*

**Objetivo:** que cualquier fallo en partida deje rastro en disco, y que el modder pueda aislar culpables sin borrar archivos.

**Entregables**

1. **Log a fichero** (`Base/Diagnostics.cs`)
   - Destino: `<carpeta plugins>\logs\gtasdk-<fecha>.log` (rotación por sesión, máx. N ficheros).
   - Niveles: `Error`, `Warn`, `Info`, `Debug`, `Trace`.
   - Control por entorno: `GTASDK_LOG=0|1`, `GTASDK_LOGLEVEL=Info`, `GTASDK_LOGDIR=<ruta>`.
   - Línea de cabecera al arrancar (sustituye/amplía el banner actual):
     ```
     [GTASDK 1.2.0] VC 10en | CWD=... | hooks=12 | plugins=3
     [plugins] VCTest 1.0.0 | VCTrainer 1.0.3 | VCTerritory 0.9.1
     ```
   - **Escritura síncrona con `Flush()` en cada línea de nivel `Error`/`Warn`** para que sobreviva a un AV.
2. **Breadcrumbs** (`Diagnostics.Breadcrumb(string)`)
   - Ring buffer en memoria (últimas ~200 entradas) + volcado inmediato en `Error`.
   - Convención: cada plugin marca acciones de riesgo antes de llamar a código nativo:
     ```csharp
     Diagnostics.Breadcrumb("VCTerritory: PlaceMarker");
     C3dMarkers.PlaceMarker(...);
     ```
   - Es la **única** forma práctica de saber qué pasó antes de un `0xC0000005` (regla dura 13).
3. **Minidump opcional** (`Diagnostics.EnableCrashDumps()`)
   - `kernel32!AddVectoredExceptionHandler` + `dbghelp!MiniDumpWriteDump` vía P/Invoke (no requiere tocar `GTASDKLoader`).
   - Volcado + último log + lista de plugins en `logs\crash-<timestamp>\`.
   - Desactivable por `GTASDK_MINIDUMP=0`.
4. **Interruptores de bisección**
   - `GTASDK_SAFEMODE=1` → carga el SDK, **no** instala hooks ni plugins. Sirve para separar "el SDK rompe el juego" de "un mod rompe el juego".
   - `GTASDK_DISABLE=VCTerritory,VCTrainer` → omite plugins por `Id` (o por nombre de tipo si no hay manifiesto) sin tocar archivos.
   - `GTASDK_D3D8_OVERLAY=0` ya existe; se documenta junto a los demás.
5. **Consola opcional**: `GTASDK_CONSOLE=0` para no abrir ventana (por defecto sigue abriéndose).
6. **Manifiesto de plugin opcional**: ampliar `PluginInfo` con `Id`, `Name`, `Game`, `MinSdk`, `Description`. `PluginsLoader` valida y avisa (nunca bloquea).
7. **Arreglos menores**
   - `PluginEventsManager.ReportMessage`: el dedupe debe expulsar el **más antiguo**, no el recién añadido.
   - `SourceCompiler`: eliminar `MessageBox.Show`; error → log + `Console`, devolver `null`.
8. **README raíz real**: qué es, requisitos, instalación en 5 pasos, enlace a `docs/web`, enlace a `docs/reportar-bug.md`.

**Criterio de aceptación**
- Ejecutar VC con `GTASDK_LOGLEVEL=Debug` y los 3 mods → aparece un `.log` con cabecera de versión y lista de plugins.
- Con `GTASDK_DISABLE=VCTerritory` → el log confirma que ese plugin se omitió y el juego arranca normal.
- Con `GTASDK_SAFEMODE=1` → juego arranca, `hooks=0`, ningún plugin cargado.
- Provocar un AV a propósito en un plugin de pruebas → existe `logs\crash-*\` y el log muestra el último breadcrumb.
- Un plugin con `PluginInfo.Game="SA"` cargado en VC → se ignora **con aviso explícito**, no en silencio.

**Riesgo:** bajo. Todo es aditivo. El único punto delicado es el VEH; va desactivado por defecto hasta validarlo.

---

### Fase 1 — Build moderno *(≈2 días · P0)*

**Objetivo:** añadir un archivo `.cs` deja de ser un trámite, y el build no depende de la máquina de nadie.

**Entregables**
1. **SDK-style csproj** para `GTASDKNET`, `VCTest`, `VCVehicleSpawner`, `VCTrainer`, `VCTerritory`:
   `<Project Sdk="Microsoft.NET.Sdk">`, `TargetFramework net48`, `PlatformTarget x86`, `AllowUnsafeBlocks`, `GenerateAssemblyInfo=false` (convive con `Properties\AssemblyInfo.cs`).
2. **`Directory.Build.props`** raíz: `LangVersion`, `TreatWarningsAsErrors` (selectivo), `DocumentationFile` (ver Fase 4), rutas de deploy comunes.
3. **`PackageReference`** sustituyendo `packages.config` + `HintPath`; borrar `packages/`.
4. **Target `Deploy`** único:
   ```xml
   <PropertyGroup>
     <GameFolder Condition="'$(GameFolder)'==''">$(GTASDK_GAME_FOLDER)</GameFolder>
   </PropertyGroup>
   ```
   Con `local.props` (gitignored) para overrides. **Se eliminan las tres rutas absolutas** actuales, incluido el bug de que el SDK de VC se copie a la carpeta de GTA III.
5. **`.editorconfig`** + analyzers básicos (público documentado = warning, no error al principio).
6. Verificar `msbuild` **y** `dotnet build`. El loader C++/CLI sigue con MSBuild de VS (documentado en `docs/build.md`).

**Criterio de aceptación**
- Añadir `Foo.cs` a `GTASDKNET/ViceCity/` y compilar sin tocar el csproj.
- Clonar en una ruta distinta y compilar sin editar un solo archivo (solo `local.props`).
- `Deploy` copia al `GTASDK_GAME_FOLDER` correcto en Debug y Release.
- La solución completa compila con `dotnet build` (salvo el proyecto C++/CLI).

**Riesgo:** medio-bajo. El único tropiezo esperable es `AssemblyInfo` duplicado y el orden de `Compile` (no existe con globbing).

---

### Fase 2 — Distribución: NuGet + plantilla *(≈2 días · P0)*

**Objetivo:** crear un mod VC en menos de 2 minutos, sin XML y sin rutas absolutas.

**Entregables**
1. **Paquete `GTASDK.NET.VC`**
   - `lib/net48/GTASDKNET.dll` + `GTASDKNET.xml` (IntelliSense).
   - `build/GTASDK.NET.VC.props`: define el target `Deploy`, copia `EasyHook32.dll` y los `System.*` necesarios, y valida que `GTASDK_GAME_FOLDER` esté definido (error claro si no).
   - Nomenclatura del assembly de salida forzada a `$(AssemblyName).net.dll` para que el juego lo cargue.
2. **Plantilla `dotnet new gtasdk-vc-plugin`** (+ `--help` decente)
   - Genera: csproj, `Plugin.cs` con `PluginInfo` relleno, `.gitignore`, `local.props.template`, README de 10 líneas.
   - Parámetros: `--name`, `--author`, `--game vc`.
3. **Retirar `PluginVC/TuPlugin.csproj` y `build.bat`**; el README apunta a la plantilla.
4. **`docs/instalacion.md`**: instalar loader `.asi`, carpeta `GTASDK.NET\`, ejecutar desde su carpeta, comprobar el banner.

**Criterio de aceptación**
- `dotnet new gtasdk-vc-plugin -n MiMod` → `dotnet build` → `dotnet build -t:Deploy` → el `.net.dll` está en la carpeta del juego → arranca VC → el log muestra `MiMod 1.0.0` cargado.
- Un mod que referencie el paquete **no** duplica `GTASDKNET.dll` en su salida.

**Riesgo:** bajo. Es empaquetado.

---

### Fase 3 — Tests + CI + release pipeline *(≈3 días · P1)*

**Objetivo:** ninguna versión llega al modder sin haber pasado por lo mismo.

**Entregables**
1. **`GTASDKNET.Tests`** (xUnit, `net48`, x86): portar los 85 checks del harness de `%TEMP%` — `Addr`, `Memory`, `SourceCompiler`, `CVector`/`CMatrix`/`CRGBA`, codificación SCM, verificación de layouts y de las direcciones contra el fichero del exe.
2. **`GTASDKNET.Smoke`** — plugin de verificación en partida que sustituye a `VCTest`: ejecuta por bloques y escribe todo al log (`GTASDK_ SMOKE=1`). Incluye obligatoriamente:
   - crear **un vehículo de cada subtipo** (regla dura 12),
   - disparar **cada evento** (`Draw`, `DrawHud`, `GameTick`, `ProcessScripts`, `Wasted`…),
   - guardar/cargar partida, entrar/salir de cutscene,
   - `D3D8Overlay` presente y `EndScene` = 1/frame.
3. **GitHub Actions** (`windows-latest`):
   - `restore → build (SDK + samples) → test`,
   - `node docs/web/tools/gen-api.js` y **fallar si `content/api-data.js` tiene diff**,
   - artefactos: zip del SDK, `GTASDKLoader.asi`, `.nupkg`.
4. **`release.ps1 -Version 1.2.1`**: hace todo lo mecánico (ver 5.7).

**Criterio de aceptación**
- Un PR que rompe un layout → CI rojo sin intervención humana.
- Un PR que añade un tipo público sin `<summary>` → aviso.
- Un cambio de dirección sin regenerar docs → CI rojo.
- `release.ps1` produce artefactos instalables y un borrador de release desde un tag limpio.

**Riesgo:** bajo. Coste: mantener los tests cuando cambien direcciones verificadas.

---

### Fase 4 — API de entrada: `Game` + seguridad *(≈4 días · P1)*

> **Estado: hecha** (ver `docs/fachada-game.md` y `AGENTS.md` §7). Entregado: `Game`
> (`Player`/`PlayerInfo`/`IsPlaying`/`Camera`/`Script`/`Input`/`World`/`Radar` con
> `Memory.IsReadable`/`TryReadPointer`), helpers (`CEntity.IsValid`, `CPed.Vehicle`,
> `CVehicle.Driver`/pasajeros), `IPlugin` + despacho en `PluginsLoader`, `Settings.Get<T>` con
> lector JSON propio, `[PluginOptions(Priority, DependsOn)]` resuelto en `PluginGraph` (testeado)
> y el ejemplo `VCGameDemo`. **No incluido**: `readonly struct` de `CVector`/`CMatrix` (romper el
> layout existente no compensa) y la cobertura XML al 80 % (ampliada, no cerrada). `Game.Hud`
> llegó después, en M3 de la Fase 8.

**Objetivo:** empezar un mod sin conocer `CWorld.Players[0]`, `CPools` ni `common.FindPlayerPed`.

**Entregables**
1. **Fachada `Game`** (namespace `GTASDK`), *puramente aditiva*:
   ```csharp
   Game.Player            // CPlayerPed o null
   Game.Player.Vehicle    // CVehicle o null
   Game.Player.Money
   Game.World / Game.Camera / Game.Hud / Game.Script / Game.Input / Game.Radar
   Game.IsPlaying         // CPlayerInfo.Player1.IsPlaying
   ```
   Todo con validación de puntero (`VirtualQuery`) y devolviendo `null` en vez de basura.
2. **Helpers de seguridad**: `TryGetPlayer(out CPlayerPed)`, `Entity.IsValid`, `Ped.Vehicle`, `Vehicle.Driver`, `readonly struct` para `CVector`/`CMatrix` (sin romper el layout existente: se añaden, no se convierten).
3. **Ciclo de vida**: interfaz opcional
   ```csharp
   interface IPlugin { void OnTick(); void OnDraw(); void Shutdown(); }
   ```
   Si existe, el loader la invoca; **`PluginInit()` nunca la llama el usuario** (se corrige el README, que hoy lo sugiere).
4. **Config por plugin**: `plugins/<Id>/plugin.json` (o `<MiMod>.json`), con `Settings.Get<T>()` y valores por defecto.
5. **Orden y dependencias**: `[PluginOptions(Priority = 100, DependsOn = "OtroMod")]`, resuelto en `PluginsLoader`.
6. **Documentación XML** hasta un objetivo razonable (≥80 % de miembros públicos de las clases que un mod toca: `CPed`, `CVehicle`, `CPlayerPed`, `CWorld`, `CStreaming`, `CFont`, `CSprite2d`, `Scripting`, `GameEvents`, `Memory`), emitida al `.xml`.

**Criterio de aceptación**
- Un plugin nuevo de 30 líneas que usa **solo** `Game.*` compila y funciona en partida.
- `Game.Player` en el menú principal devuelve `null` sin lanzar ni crashear.
- Un `plugin.json` malformado no impide arrancar (aviso + defaults).
- `DependsOn` inexistente → el plugin se omite con aviso claro.

**Riesgo:** medio. El riesgo real no es el código nuevo, es **tocar** los wrappers viejos: prohibido cambiar firmas o semántica (regla 2 del contrato).

---

### Fase 5 — Mantenibilidad: símbolos y codegen *(≈2 días · P2)*

**Objetivo:** que `Generated/` sea reproducible y que las listas enlazadas del juego no se lean a ciegas.

**Estado (2026-12):**
1. ~~Migrar los 2.223 literales de `ViceCity/` a `Base/offsets.json` + `Addresses.g.cs`.~~
   **Descartado** por la decisión de `AGENTS.md` (solo VC 1.0 EN, direcciones hardcodeadas). `Addr` y
   `offsets.json` se quedan como API opcional para herramientas, sin migración masiva.
2. [x] **Generador de `Generated/` publicado** en `tools/Generator`: un spec JSON por tipo en
   `tools/Generator/spec/`, emisor determinista (LF, salto final) y modo `--check`. La CI ejecuta
   `dotnet run --project tools\Generator -- --check`; los 10 ficheros actuales se reproducen
   exactamente (el único cambio fue normalizar el salto de línea final).
3. [x] **Listas enlazadas validadas** de forma general: `Memory.IsValidPointer(addr, size, alignment)`
   y `Memory.TryReadPointer(addr, targetSize, out ptr)` comprueban el nodo **completo** (no solo 4
   bytes) y la alineación; `Memory.WalkLinkedList(head, nodeSize, linkOffset)` es el walker común
   (valida cabeza/nodo/enlace, corta en null, puntero corrupto, ciclo `HashSet<int>` y tope
   `DefaultMaxListNodes`). `CPtrList.Nodes()` y `CEntryInfoList.Nodes()` lo usan; `CPtrNode`,
   `CEntryInfoNode`, `CRunningScript`, `CStreamingInfo`, `CPtrList` y `CEntryInfoList` exponen
   `IsValid` y `Next`/`Previous` seguros (los setters ya no escriben en memoria ilegible).
   `CTheScripts.ActiveScripts()`/`ActiveScriptCount` se unificaron sobre el walker.
   Cubierto por 5 tests del walker fuera del juego y por `CheckLinkedLists()` en el Smoke
   (recorre el sector real del jugador y la lista de scripts activos). **Verificado en partida**
   (`gtasdk-2026-12-02_100234.log`, F7): sector del jugador con 23 nodos (building 5,
   buildingOverlap 12, object 5, ped 1), `m_pVoid` de todos válido, 1 script activo legible,
   `ActiveScriptCount` coincide y `=== SMOKE OK ===`.

*(`SignatureScanner` eliminado del plan: con VC 1.0 EN fija no tiene caso de uso.)*

**Criterio de aceptación**
- [x] Regenerar `Generated/` produce un diff vacío (lo verifica la CI).
- [x] El Smoke sigue verde.
- [ ] Cero literales `0x` fuera de `Generated/` — descartado junto con el punto 1.

**Riesgo:** medio. La parte de codegen ya está cerrada; la validación de punteros se toca por
listas concretas y con prueba en partida, no en un refactor global.

---

### Fase 6 — Rendimiento y dependencias *(≈3 días · P2)*

**Objetivo:** que un HUD por frame no genere basura, y quitar deuda técnica sin riesgo.

**Estado: cerrada (2026-12).** Medición final en partida (`gtasdk-2026-12-02_103548.log`,
6 plugins cargados): **381 120 B en 120 frames = 3176 B/frame (~93 KB/s a 30 fps)**, por debajo de la
puerta de 64 KB/frame; `=== SMOKE OK ===` después de la sonda.

1. [x] **Dispatch de eventos sin reflexión ni asignaciones.** Sobrecargas tipadas en
   `PluginEventsManager.SafeInvoke`/`GameEvents.RaiseEvent` (sin `DynamicInvoke` en el camino
   caliente) + `Base/InvocationListCache.cs`: `Delegate.GetInvocationList()` devolvía una
   `Delegate[]` nueva en cada raise y ahora se guarda por estado de suscripción
   (`[ThreadStatic]`, clave = el propio delegado, tope 128). Medido: **0 B/evento** (antes ~24 B
   con 3 suscriptores). `IsPluginEnabled` tiene vía rápida sin lock ni `Type.FullName`; el
   dispatch de `IPlugin` ya usaba un snapshot inmutable.
2. [x] **Sin marshalling por llamada en los wrappers.** `Memory.Get<T>/Set<T>` ya no se usaban;
   el gasto real estaba en `Memory.CallFunction<T>`/`CallVirtualFunction<T>`, que construían un
   delegado nuevo con `Marshal.GetDelegateForFunctionPointer` en **cada** llamada nativa
   (`CFont.PrintString`, `CFont.GetStringWidth`, `CSprite2d.DrawRect`, `CPed.FindPlayerPed`…).
   Ahora `Base/FunctionPointerCache.cs` los cachea por (tipo, dirección) con un diccionario
   `[ThreadStatic]` (tope 256); `CallVirtualFunction` re-lee el slot (vtables parcheadas siguen
   funcionando) y cachea por destino. Medido: **0 B/llamada** (antes ~40 B).
3. [x] **Benchmark.** `GTASDKNET.Tests/AllocationTests.cs` mide el dispatch y las llamadas nativas
   fuera del juego; `GTASDKNET.Smoke` mide en partida 120 frames reales tras 60 de warmup
   (`GC.GetAllocatedBytesForCurrentThread`) y publica `asignaciones en juego: N B en 120 frames
   (X B/frame)`. El HUD de `VCTrainer` (el mod de referencia) cachea líneas, estado y geometría:
   antes construía ~14 strings y medía todas las líneas con `GetStringWidth` en cada frame.
4. [x] **Roslyn en `SourceCompiler`**, fuera de proceso: busca `GTASDK_CSC`, el `csc.exe` de
   Visual Studio/MSBuild y el `csc.dll` del .NET SDK (el más nuevo, vía `dotnet exec`), compila con
   `/langversion:latest` a un `.dll` temporal y lo carga con `Assembly.Load(bytes)`. Sin toolchain
   cae al `CSharpCodeProvider` del Framework (C# 5) avisando; el log dice cuál se usó
   (`in-memory C# compiler: …`). **No se carga Roslyn dentro del juego** a propósito: sus
   dependencias chocarían sin `gta-vc.exe.config` (binding redirects) y romperían el arranque.
5. [ ] **EasyHook**: sin cambios; no hay fallo medido.

**Criterio de aceptación**
- [x] Misma salida funcional en el Smoke y en los 4 mods.
- [x] Reducción medible de asignaciones por frame en `Draw`/`DrawHud` (números en `CHANGELOG.md`).
- [x] `MessageBox` desaparece del código (queda sólo el comentario que explica por qué no se usa).

**Riesgo:** **alto** en (1) y (5). Se abordan solo con evidencia y con el smoke en partida como puerta.

---

### Fase 7 — Documentación y comunidad *(≈2 días · P3)* — **cerrada (2026-12)**

1. [x] **`docs/web` publicado en GitHub Pages desde CI.** El workflow `pages.yml` genera
   `content/api-data.js`, empaqueta `docs/web` y lo publica. GitHub Pages no existe para repos
   privados en el plan gratuito: el job se salta mientras el repo sea privado y se activa cuando
   sea público. `api-data.js` ya **no se commitea** (`.gitignore`); `api.json` se queda como
   instantánea contra la que la CI comprueba que la API está al día. La web se puede seguir editando
   (estilos, páginas) y cada push la reconstruye.
2. [x] **`AGENTS.md` partido** en [`arquitectura.md`](arquitectura.md) (mapa, build, convenciones,
   estado de fases) + [`cobertura-vc.md`](cobertura-vc.md) (las tablas de offsets y direcciones) +
   [`gotchas.md`](gotchas.md) (las 14 reglas y las trampas). `AGENTS.md` queda como índice de ~110
   líneas con lo imprescindible.
3. [x] [`compatibilidad.md`](compatibilidad.md) y [`verificacion.md`](verificacion.md) (antes
   `FINAL.md`). `CHANGELOG.md` ya existía. **`CONTRIBUTING.md` no se crea**: el proyecto es cerrado
   y solo VC; no se aceptan contribuciones.
4. [x] Mods de ejemplo documentados como tales (siguen en la raíz para no romper rutas de build y
   despliegue). `IIIExample`/`SAExample`/`VCVBExample` marcados como **congelados** en
   `AGENTS.md`/`arquitectura.md`; fuera del `.slnf` y de CI. Limpieza: `FINAL.md` y el plan salen
   de la raíz a `docs/`.

---

### Fase 8 — Experiencia de modder *(≈6–7 días · P2)* — **cerrada (2026-12)**

> **Objetivo:** que el trabajo diario de un modder —cambiar una línea, verla en el juego, entender por
> qué falla y convivir con otros mods— deje de costar minutos por iteración. La API ya está completa;
> lo que falta es el entorno que la rodea.

**Diagnóstico.** Hoy un cambio de HUD son 40–90 s y varios pasos manuales: parar el juego, compilar,
`-t:Deploy`, arrancar, cargar partida. Con dos mods, un log de 4 plugins no dice quién escribió cada
línea. Y apagar un plugin en runtime (`SetPluginEnabled`) **no detiene su `OnTick`**, porque el
suscriptor del ciclo de vida es `PluginsLoader.DispatchTick`, no el tipo del plugin.

**Lo que NO entra (y por qué):**

| Descartado | Motivo |
|---|---|
| Hot-reload real de assemblies | `Assembly.LoadFrom`/`Assembly.Load` caen en el AppDomain por defecto y .NET Framework no permite descargarlos. Un AppDomain por plugin rompería hooks, delegados y eventos estáticos. Se sustituye por el dev loop |
| Desenganchar hooks en `ExitGame` | El proceso está terminando: no hay nada que restaurar y `Uninstall` desde dentro del hook es la operación más propensa a inestabilidad |
| Forzar guardado/cutscene/Wasted en el smoke | Puede corromper la partida del jugador. Se sustituye por smoke **guiado** con evidencia en el log |
| Sustituir EasyHook | Sigue sin haber un fallo medido. Solo se toca con uno reproducible |

#### M1 — Bucle de iteración *(≈2 días)*

1. [x] **`dev.ps1`**: vigila `*.cs`/`*.csproj`/`app.config`, agrupa ráfagas (debounce), compila con
   `-t:Deploy` y, si el juego no está corriendo, lo lanza. Flags `-Once`, `-NoLaunch`, `-GameExe` y
   `-Project` para probarlo sin el juego. Lee `GameFolder` de `local.props`/`GTASDK_GAME_FOLDER` y
   deriva la carpeta del juego (el `Deploy` apunta a la carpeta de **plugins**).
2. [x] **`Settings.Reload<T>(T target)`**: vuelve a leer el JSON sobre una instancia existente (solo
   las claves presentes; el resto conserva su valor) y devuelve si se aplicó. Se llama desde
   `OnTick`, nunca desde el watcher: el estado del mod se toca en el hilo del juego.
3. [x] **`docs/web` como artifact de CI** (`api-site`): descargable mientras GitHub Pages no esté
   disponible para el repo privado.
4. [x] **`docs/depuracion.md`**: attach de Visual Studio a `gta-vc.exe`, breakpoints en `OnTick`,
   "Just My Code", por qué una AV nativa no la para el depurador, breadcrumbs y minidump.

**Criterio de aceptación:** cambiar una línea del HUD y verla en el juego con **un solo comando**;
retocar una escala en el JSON y aplicarla sin reiniciar; el `site.zip` se descarga desde cualquier
run de CI.

**Validación M1:** build/deploy/watcher probados con `.\dev.ps1 -Once -NoLaunch` y un cambio real;
`Settings.Reload` cubierto por tests (aplica solo claves presentes; sin fichero válido no toca el
objeto). La primera prueba en partida destapó dos fallos reales, ya corregidos: `Settings` buscaba el
JSON en `logs\` (nunca lo encontraba) y `dev.ps1` compilaba con el juego abierto, fallaba el deploy
por el DLL bloqueado y aun así relanzaba. **Validada en partida (2026-12):** F2 aplicó los dos valores
del JSON sin reiniciar y el dev loop cerró, desplegó y relanzó el juego con el DLL nuevo.

#### M2 — Diagnóstico y convivencia *(≈2–3 días)*

1. [x] **Prefijo de plugin en el log**: contexto ambiental `[MiMod]` durante construcción,
   `OnTick`/`OnDraw`/`Shutdown` y eventos, sin cambiar la firma de `Diagnostics`.
2. [x] **`Diagnostics.Once(clave, …)`**: un error por frame no llena el log; la primera vez se escribe
   y las siguientes se cuentan (`OnceCount`, `ResetOnce`; el total va al `context.txt` del crash).
3. [x] **Apagado real de `IPlugin`**: `PluginsLoader` consulta `GameEvents.IsPluginEnabled` en el
   despacho (vía rápida si no hay ninguno desactivado) y acepta el `Id` además del nombre de tipo.
4. [x] **Teclas declaradas**: `Hotkeys = "F5,F7"` en `PluginInfo`; al arrancar se avisa si dos plugins
   declaran la misma tecla. No registra nada: es documentación y diagnóstico.
5. [x] **Smoke guiado** (`GTASDK_SMOKE=guided`): pasos en consola/log y registro de qué eventos se
   vieron (`RestartGame`, `MissionStart/End`, `CCutsceneMgr.Running`, transición de estado del
   jugador, `Wasted`/`Busted`) más el aviso de cada `GTAVCsf#.b` recién escrito. **Validado en
   partida (2026-12).**

**Validación M2.1–M2.3:** `Diagnostics.Once` y el contexto/tinte de log cubiertos por tests fuera del
juego (108); los alias de `SetPluginEnabled` también. **Probado en partida (2026-12):** F1 escribió
el aviso una sola vez y `[once] count=5`; F3 alternó `VCTrainer`/`VCGameDemo` (False/True) y todas
las líneas salieron con el prefijo `[VCTest]`. Los cierres que aparecieron durante la prueba eran del
script de misiones de CLEO (`RpAnimBlendClumpGetAssociation`, con la pila llena de frames de
`cleo_redux.asi`), no del SDK: con `cleo\Mod` fuera de la carpeta de CLEO la sesión se mantuvo viva.

**Validación M2.4:** los ejemplos declaran `F6` (`VCGameDemo` y `VCVehicleSpawner`) y `F7`
(`GTASDKNET.Smoke` y `VCVehicleSpawner`); el log de arranque muestra los dos avisos de conflicto sin
que nadie haya pulsado nada. Tests de `ParseHotkeys` y del aviso único por conflicto (108).

**Validación M2.5 (2026-12, `gtasdk-2026-12-02_133245.log`):** con `GTASDK_SMOKE=guided` y el
`main.scm` stripped del usuario (sin cutscenes ni misiones normales) el log registró
`ticks activos`, el guardado escrito por el menú de CLEO (`guardado escrito #1 (GTAVCsf1.b, …)`),
la recarga (`RestartGame #1`), el arresto (`Busted`, estado 2 → 0), el estado parcial de F7 y el
resumen de `Shutdown` al salir por el menú. Los pasos de misión/cutscene quedaron en `0/0`, que es
lo esperado en ese `main.scm`; el modo no los exige. La salida fue limpia en esta pasada (el
`0x6560BF` de una sesión anterior, dentro de `gta-vc.exe`, no reapareció).

**Criterio de aceptación:** dos mods con la misma tecla lo dicen en el log; `SetPluginEnabled("MiMod",
false)` detiene de verdad su tick; guardar/cargar deja evidencia suficiente para el triage.

#### M3 — API cómoda *(≈2–3 días)*

1. [x] **`Game.SpawnVehicle(modelo, delanteDelJugador)`**: encapsula `RequestModel` +
   `LoadAllRequestedModels` con reintento + `CVehicle.Create` (clase correcta) + color + `Add`,
   en el hilo del juego. **Validado en partida** con `VCVehicleSpawner` (J/K/L): crea coches y
   motos por nombre (`infernus`, `pcj600`, …) sin tocar `CStreaming`; un nombre inexistente
   devuelve `null` y no lanza.
2. [x] **Helper de HUD** (`Game.Hud.Print`/`DrawText`) sobre `CFont`, seguro fuera de partida.
   **Validado en partida** (`Print`, `PrintCentered`, `Measure`, `LineHeight`); no dibuja en el
   menú/carga ni durante `Game.IsShuttingDown`.
3. [x] **Plantilla actualizada**: `dev.ps1`, hotkeys declaradas, config recargable y ejemplo mínimo.
   **Validado** generando una instancia con `dotnet new`, compilando y desplegando con `dev.ps1
   -Once` contra feed/carpeta temporales (ejemplo de ~30 líneas con `Game.SpawnVehicle` y
   `Game.Hud`; teclas G/R para no chocar con el guardado de CLEO en F5).
4. [x] **Overlay de log opcional** (últimas N líneas con `CFont` desde `DrawAfterFade`), opt-in.
   **Validado en partida** (`O` alterna `LogOverlay`; desactivado por defecto, dibuja desde
   `DrawAfterFade` y se apaga con `Game.IsShuttingDown`).

**Criterio de aceptación:** el ejemplo mínimo de la plantilla baja de ~60 a ~20 líneas y no toca
`CStreaming` a mano. El overlay no se activa por defecto.

**Validación en partida (2026-12):** `VCVehicleSpawner` reescrito sobre la fachada (J/K cambian de
modelo, L crea, O alterna el overlay) se probó con una partida cargada: los coches y motos se crean
delante del jugador con la subclase correcta, `Game.Hud` pinta el modelo seleccionado y las
confirmaciones, y el overlay muestra el anillo del log sin caídas. Los tres nombres que fallaron en
la primera pasada (`trashm`, `perennial`, `blista`) eran erróneos en la lista del ejemplo y se
corrigieron a los reales de `data/default.ide` (`trash`, `peren`, `blistac`, `washing`, `rancher`);
`Game.SpawnVehicle` devolvía `null` con aviso en el log, como debe. La plantilla se validó aparte con
`dotnet new` + `dev.ps1 -Once`. Los cierres anómalos que aparecieron antes (`0x6560BF`, `0x649BA8` en
`RwRenderStateSet` con RenderWare ya apagado) no volvieron a reproducirse; las teclas del ejemplo se
separaron de las de CLEO (F5 guarda) para descartar la convivencia.

**Riesgo:** bajo en M1 (solo tooling y una lectura de JSON); medio en M2 (toca el despacho caliente,
por eso la vía rápida); bajo en M3 (aditivo). Ninguna entrega cambia la semántica de un miembro
público existente.

---

## 5. El ciclo de vida del mod: reportar → triage → corregir → publicar

> Esta es la sección que responde a la preocupación central: **"en teoría compila, pero es el modder quien encuentra los bugs; ¿cómo saco una versión corregida sin romper lo que ya funcionaba?"**

### 5.1 Por qué un SDK "que compila" falla en partida

El SDK no corre en su propio proceso: **inyecta código en un binario de 2003 con direcciones absolutas**. Los modos de fallo no son los de una librería normal:

| Modo de fallo | Por qué no lo ve el compilador | Detección |
|---|---|---|
| Offset equivocado | El tipo compila igual; se lee basura | Lectura incorrecta, comportamiento raro |
| Layout/vtable erróneo | `partial class` con los mismos campos puede tener otro tamaño real | Crash en `CMatrix::Attach` (caso motos) |
| AV nativo (`0xC0000005`) | No lo captura `try/catch` (.NET 4, regla 13) | **Solo** breadcrumbs + minidump |
| Reentrada de hook | El hook llama a la dirección que enganchó | Cuelgue o stack overflow |
| Interacción con otro mod | Dos hooks sobre la misma función | Solo visible con los 4 mods juntos |
| Interacción con mods ajenos | Windowed Mode recrea el device → AV en el `Reset` del juego (documentado) | Solo con matriz de compatibilidad |
| Cutscene / guardado | Ruta que casi nadie ejercita | Smoke obligatorio |

**Conclusión de diseño:** el SDK debe ser **observable**. Sin Fase 0, cualquier reporte es "a mí me peta" y no hay nada que investigar.

### 5.2 Qué debe poder capturar el SDK (requisitos de telemetría local)

Todo esto lo produce la Fase 0; aquí está *por qué* cada cosa existe:

| Artefacto | Contenido | Para qué |
|---|---|---|
| `logs\gtasdk-<fecha>.log` | Cabecera (`GTASDK x.y.z`, build VC, hooks, plugins + versiones), niveles, cada línea con `tick` | Saber qué versión exacta corría |
| Breadcrumbs | Últimas ~200 acciones con plugin y función | Localizar la llamada que precedió al AV |
| `logs\crash-<ts>\` | `.dmp` + `session.log` + `context.txt` (plugins y breadcrumbs) | Análisis post-mortem del AV |
| `%TEMP%\GTASDK.NET.startup.log` (ya existe) | Traza de arranque | Distinguir "no arrancó" de "arrancó y petó" |
| Cabecera de entorno | Versión de Windows, si hay Windowed Mode / ASI ajenos | Descartar interacciones conocidas |
| `GTASDK_SAFEMODE` / `GTASDK_DISABLE` | Bisección sin borrar archivos | Aislar el culpable en 2 ejecuciones |

**Regla de oro:** el log se escribe en disco con `Flush()` en cada `Error`. Un AV mata el proceso; un buffer en memoria se pierde.

### 5.3 Lo que el modder te manda

Plantilla `docs/reportar-bug.md`, copiable. **Sin estos 6 campos, no se puede triage**:

```markdown
### BUG-<n>: <título en una línea>
- **SDK:** 1.2.0   (línea 1 del log)
- **Mod:** MiMod 0.4.1  (o "solo SDK / VCTest")
- **Otros plugins:** VCTrainer 1.0.3, VCVehicleSpawner 0.2.0
- **GPU/D3D8:** Windowed Mode mod: sí/no
- **Esperado:** al pulsar F10 aparece el territorio
- **Real:** cuelgue con 0xC0000005 al entrar en el territorio
- **Pasos:** 1) cargar partida guardada 2) F10 3) caminar 3 s al norte
- **Reproducible:** 3 de 5 veces
- **Adjuntos:** gtasdk-2026-05-01.log + crash-20260501-1830\  (o el log pegado)
- **Bisección:** con GTASDK_DISABLE=VCTerritory desaparece
```

**Atajo para el lote que me vas a pasar:** un bloque `### BUG-<n>` por incidencia, sin prosa. Con eso puedo clasificar todos de una vez, proponer parches y redactar el CHANGELOG en una sola pasada.

### 5.4 Triage (clasificar antes de tocar código)

Cada reporte cae en una de cinco categorías. **La categoría determina quién lo arregla**:

| Cat. | Significado | Acción | ¿Release? |
|---|---|---|---|
| **SDK-BUG** | Fallo del SDK (offset, layout, wrapper, dispatch) | Parche + test de regresión | Sí, patch |
| **SDK-GAP** | Falta API o envoltorio | Nuevo miembro/`Game.*` | Sí, minor |
| **MOD-BUG** | El mod usa mal la API | Documentar + mejorar mensaje de error; opcional helper | No (o patch de docs) |
| **LIMITACIÓN** | El juego no permite eso (p. ej. marcadores one-shot por frame) | Documentar en `gotchas.md` | No |
| **ENTORNO** | Windowed Mode, ASI ajeno, antivirus, build incorrecto | Nota en `compatibilidad.md` | No |

**Étiquetas de seguimiento:** `needs-repro`, `blocked`, `wontfix` (con motivo), `duplicate`.

**Criterio de entrada (Definition of Ready):** versión de SDK en el log, pasos, y una salida de bisección (`safemode` / `disable`) **cuando el fallo sea un crash o cuelgue**. Si no, se pide y se queda en `needs-repro`.

**Criterio de salida (Definition of Done):**
1. Existe una reproducción (mínimo: plugin de Smoke o un mod del repo).
2. Existe un test que **falla antes** y pasa después (unitario si es matemática/layout; en partida si es nativo).
3. El Smoke sigue verde.
4. Entrada en `CHANGELOG.md` con el ID del bug.

### 5.5 De bug a corrección (protocolo)

```
Reporte → Triage → Repro → ¿Es SDK? ─ no → respuesta + doc/helper
                                    └ sí → fix en rama → test → Smoke en partida → CHANGELOG → release
```

**Regla anti-pánico:** si el bug es un **AV**, *no* se "prueba a ver si peta" (regla 13). Se lee el breadcrumb, se valida el puntero con `VirtualQuery`, y se añade la comprobación al wrapper. Un `try/catch` no arregla un AV; solo lo esconde hasta el siguiente frame.

**Regla de aislamiento:** ningún fix de un reporte puede cambiar la semántica de un miembro público ya existente (contrato §3). Si el fix "ideal" lo requiere, se hace de dos formas: se arregla el comportamiento roto (si era un bug) **o** se añade un miembro nuevo `TryX`/`XSafe` y se deja el viejo marcado `[Obsolete]`. Se decide y **se anota en el CHANGELOG**.

### 5.6 Versionado (SemVer 2.0)

| Cambio | Versión |
|---|---|
| Eliminar/renombrar miembro público, cambiar semántica, cambiar conjunto de hooks por defecto | **MAJOR** |
| Nuevas clases, miembros, eventos, `Game.*`, soporte de otra build | **MINOR** |
| Fix de offset, de wrapper, de layout, del dispatch, del log | **PATCH** |

**Mecánica del assembly** (importante porque el SDK no está firmado con nombre fuerte):
- `AssemblyVersion` = `major.0.0.0` → **no cambia entre minors ni patches**; elimina cualquier riesgo de binding.
- `AssemblyFileVersion` / `InformationalVersion` = `1.2.1` → lo que se ve en el log y en el Explorador.
- Fuente única: `<Version>` en `Directory.Build.props` (ver Fase 1). `AssemblyInfo.cs` deja de tener la versión a mano.

**Contrato de carga:** al arrancar, `PluginsLoader` compara `PluginInfo.MinSdk`/`BuildSdk` con la versión cargada:
- plugin compilado contra versión **mayor** que la instalada → **aviso** con mensaje accionable ("actualiza GTASDK.NET a ≥1.3.0"), y se intenta cargar (puede funcionar).
- plugin con `MinSdk` mayor → se **omite** con aviso (aquí sí, porque sabemos que no funcionará).

**Ventana de deprecación:** `[Obsolete]` en el minor N → eliminación en el MAJOR siguiente, nunca antes de 2 releases.

### 5.7 Proceso de release (checklist ejecutable)

Automatizado en `tools/release.ps1 -Version 1.2.1`. Un solo comando hace 1–8; el resto son puertas humanas.

1. **Rama limpia** desde `main`; `git status` vacío.
2. **Bump** de `<Version>` → `1.2.1`.
3. **`CHANGELOG.md`**: mover `[Unreleased]` → `[1.2.1] - 2026-05-01`, con secciones `Added / Fixed / Changed / Deprecated / Breaks?`. Cada entrada referencia su `BUG-n`.
4. **Build + tests** (`msbuild` Release, `dotnet test`).
5. **Smoke en partida** (puerta humana, obligatoria): los 4 mods a la vez, checklist de Fase 3.
6. **Regenerar docs** (`node docs/web/tools/gen-api.js`); si hay diff, commit.
7. **Tag** `v1.2.1` y `git push --tags`.
8. **CI de release** (solo en tags): artefactos `.zip` + `.nupkg`, `nuget push` con secreto.
9. **GitHub Release**: notas = resumen manual + `CHANGELOG`; adjuntos: `GTASDK.NET-1.2.1.zip`, `GTASDKLoader.asi`, `GTASDK.NET.VC.1.2.1.nupkg`.
10. **Post-release**: bump a `1.2.2-dev`; publicar `compatibility.md` (tabla de escenarios validados: VC 1.0 EN, Windowed Mode sí/no, cutscenes, guardado).

**Tiempo objetivo por release:** 30–45 min (de los cuales 15 son jugar el Smoke).

### 5.8 Hotfix (cuando el bug es grave y ya está publicado)

```
main ──●──●──●──────────●── (1.2.2)
        \              /
         hotfix/1.2.1 ●   (1.2.1 → 1.2.1.1 o directamente 1.2.2)
```

- Se ramifica de **el tag afectado**, no de `main`, para no arrastrar trabajo a medias.
- Solo el fix + su test + CHANGELOG. Nada de features.
- Se publica como **PATCH** (1.2.2).
- Si el fix toca un offset compartido, el Smoke se ejecuta **completo**, no solo el caso del bug.
- La release anterior **se mantiene descargable** (nunca se borra un tag publicado).

**Cuándo NO es hotfix:** si requiere cambiar API pública (→ minor) o si el bug solo afecta a un mod concreto y se puede resolver en el mod (→ parche de documentación/helper en el siguiente minor).

### 5.9 Distribución, pinning y downgrade

- **El modder fija versión**: `PackageReference Include="GTASDK.NET.VC" Version="1.2.*"` (o exacta). Un patch nunca le rompe; un minor le añade cosas.
- **Compatibilidad declarada**: `GTASDK.NET 1.x` = todos los 1.y cargan mods compilados contra 1.z. Si algún día hace falta romper, es `2.0.0` y se mantiene `1.9.x` con fixes críticos durante ≥6 meses.
- **Downgrade sin dramas**: las releases antiguas siguen adjuntas; el zip contiene el `GTASDKNET.dll` + `GTASDKLoader.asi` de esa versión. Reemplazar la carpeta es el "rollback".
- **Diagnóstico de versión mixta**: si el `GTASDKNET.dll` instalado no es el que espera el plugin, el log lo dice en la cabecera y el `MinSdk` lo confirma.

### 5.10 Notas de release para el modder (no para el mantenedor)

El `CHANGELOG` es técnico; el modder necesita otra cosa. Cada release incluye tres bloques fijos:

1. **"Qué tienes que hacer"** → `Nada` / `Recompilar` / `Actualizar el paquete a ≥x.y.z`.
2. **"Qué se arregla"** → en lenguaje de jugador ("ya no se cuelga al guardar dentro de un territorio").
3. **"Qué se rompe"** → normalmente `nada`; si hay deprecación, se dice aquí con la fecha de eliminación.

Y un cuarto opcional: **"Cambios de comportamiento"**, solo cuando el comportamiento de un miembro existente cambia por ser un bug (siempre con justificación y alternativa).

---

## 6. Estimación

| Fase | Esfuerzo | Prioridad | Bloquea a |
|---|---|---|---|
| 0 · Diagnóstico + DX | 2 d | P0 | 3, 5 (todo lo demás depende de poder ver fallos) |
| 1 · Build moderno | 2 d | P0 | 2, 3 |
| 2 · NuGet + plantilla | 2 d | P0 | adopción por terceros |
| 3 · Tests + CI + release | 3 d | P1 | calidad de cada release |
| 4 · `Game` + seguridad | 4 d | P1 | onboarding real |
| 5 · Símbolos + codegen | 2 d | P2 | — |
| 6 · Perf + dependencias | 3 d | P2 | — (cerrada) |
| 7 · Docs + comunidad | 2 d | P3 | **Publicación** (§9) — cerrada |
| 8 · Experiencia de modder | 6–7 d | P2 | — (mejora el día a día; no bloquea publicar) — cerrada |

**Estado:** fases 0–8 cerradas; **Fase 8 validada en partida** (M1, M2.1–M2.5 y M3.1–M3.4). Pendiente de la
puerta de publicación: resolver licencia/titularidad (§8.2) y la beta cerrada (§9.3); el resto de
requisitos ya están cubiertos.

**Total ≈ 20 días de trabajo efectivo** (≈5–7 semanas a tiempo parcial).
**Ruta mínima viable (P0) ≈ 6 días** para que un tercero pueda crear un mod sin ayuda.
**Ruta mínima para abrir el repo ≈ 14 días** (Fases 0–4 + 7, ver §9).

---

## 7. Riesgos y mitigaciones

| Riesgo | Prob. | Impacto | Mitigación |
|---|---|---|---|
| Se rompe un mod existente | Media | Alto | Contrato §3 + CI con los 4 mods + `[Obsolete]` |
| El refactor de símbolos (F5) introduce errores silenciosos | Media | Alto | Solo **después** de F3; diff mecánico; Smoke completo |
| El minidump/VEH desestabiliza el juego | Media | Medio | Desactivado por defecto; `GTASDK_MINIDUMP=0` |
| EasyHook sigue sin mantenimiento | Alta | Medio | Ya aislado tras `Memory.HookEx`; reemplazo solo con fallo medido |
| El modder no manda logs (reportes inútiles) | Alta | Medio | Plantilla obligatoria + `reportar-bug.md` + breadcrumbs automáticos |
| "Compila pero peta en partida" | Media | Alto | Regla dura 12: la fase no se cierra sin caso en partida; Smoke en cada release |
| `docs/web` se pudre | Media | Bajo | Regeneración en CI con diff-check |
| Ámbito creep hacia III/SA | Media | Medio | §2.2 congelado explícitamente |

---

## 8. Decisiones

### 8.1 Resueltas

| Decisión | Resolución | Impacto en el plan |
|---|---|---|
| Build objetivo | **VC 1.0 EN, fijo y permanente.** Es el estándar sobre el que se construyó y el único que se mantendrá | Fuera `SignatureScanner`, probes de build y tablas multi-versión; Fase 5 baja a 2 días; `GameInfo` se refuerza como puerta de seguridad (§2.4) |
| III / SA | Fuera, sin interés | `IIIExample`/`SAExample` congelados |
| Runtime | .NET Framework 4.8 / x86, sin migración | El loader C++/CLI no se toca |
| Amplitud de cambios | Solo aditivos (contrato §3) | Cada fase respeta §3 o se rechaza |
| Visibilidad | **Público a futuro**, pero **privado hasta cumplir la puerta de calidad de §9** | §9 pasa a ser un bloqueante de publicación |

### 8.2 Abiertas (no bloquean el arranque)

1. **¿Se retira `VCTest`** en favor de `GTASDKNET.Smoke`? **No**: ambos se quedan. `VCTest` es el
   banco de pruebas interactivo (tecla F8) y el Smoke es la puerta automática.
2. **Contribuciones externas:** **descartadas por ahora.** El proyecto es cerrado y solo VC; no hay
   `CONTRIBUTING.md`, plantilla de PR ni revisión de terceros. Se reconsiderará si cambia el alcance.
3. **Titularidad del copyright**: `LICENSE` es MIT con `Copyright (c) 2020 Zeyad A.` Hay que decidir
   si se mantiene, se añade el titular actual o se usa `GTASDK.NET contributors` **antes** de
   publicar.

---

## 9. De privado a público: la puerta de calidad

> **Decisión:** el repo será público, pero **no hasta que cumpla el estándar**. Publicar un SDK inyectable a medio terminar tiene un coste asimétrico: cada usuario que llega, falla y se va no vuelve, y cada issue de la primera semana se convierte en soporte no remunerado. La puerta existe para que el día 1 sea un lanzamiento, no una beta abierta por accidente.

### 9.1 Auditoría de lo que hoy bloquea la publicación

> **Auditoría histórica** (estado anterior a las fases 0–7). Las filas 1–9 y 11 están resueltas; la
> comprobación vigente es la checklist de §9.2.

| # | Hallazgo | Dónde | Por qué bloquea |
|---|---|---|---|
| 1 | **Rutas con el nombre de usuario** | `PluginVC/TuPlugin.csproj`, `PluginVC/build.bat`, `AGENTS.md` (`C:\Users\ete\...`) | Filtra el entorno del mantenedor y no funciona en ninguna otra máquina |
| 2 | **Ruta absoluta al juego** | `VCTerritory.csproj` (`C:\Program Files (x86)\...`) | Idem; además impide compilar sin VC instalado en esa ruta |
| 3 | **El SDK de VC se despliega en la carpeta de GTA III** | `GTASDKNET.csproj` (`..\..\GTA III\mss\GTASDK.NET\`) | Bug visible a la primera inspección del csproj |
| 4 | **Sin tests ni CI** | raíz del repo | No hay forma de verificar una contribución ni de bloquear una regresión |
| 5 | **Sin CHANGELOG y con versión fósil** | `Properties/AssemblyInfo.cs` → `1.0.0.0` | Un usuario no puede saber qué cambió entre dos descargas |
| 6 | **`packages.config` + `packages/` gitignorado** | raíz + 5 csproj | Restore frágil, dependencias sin versionar de forma estándar |
| 7 | **Artefacto generado de 2 MB commiteado** | `docs/web/api.json` | Ruido en cada PR y fuente de conflictos |
| 8 | **README de 15 líneas** | `README.md` | No explica qué es, ni cómo instalar, ni enlaza la documentación real |
| 9 | **La arquitectura vive en `AGENTS.md`** (600+ líneas) | `AGENTS.md` | Es documentación de facto en un archivo que no es para usuarios |
| 10 | **Licencia con titular ajeno al trabajo actual** | `LICENSE` (MIT, `2020 Zeyad A.`) | Hay que resolverlo antes de recibir contribuciones |

Ninguno es grave **si se corrige en privado**. Todos son graves **en público**.

### 9.2 Puerta de publicación (checklist bloqueante)

Cada punto tiene fase asignada y criterio verificable. **Si uno falla, no se publica.**

| # | Requisito | Fase | Criterio de "pasa" |
|---|---|---|---|
| 1 | Build reproducible desde clon limpio | 1 | `dotnet build` + `msbuild` sin editar ningún archivo (solo `local.props`) |
| 2 | Cero rutas de máquina en el repo | 0 / 1 | `grep -r "C:\\\\Users"` y `"Program Files"` → 0 resultados |
| 3 | Deploy por una sola variable | 1 | `GTASDK_GAME_FOLDER` funciona en dos rutas distintas |
| 4 | Tests + CI verde | 3 | PR con regresión → CI rojo sin intervención |
| 5 | Release automatizado e instalable | 3 | `release.ps1` genera zip + `.nupkg` + `.asi` desde un tag limpio |
| 6 | Documentación de usuario | 4 / 7 | README + `instalacion.md` + API publicada en Pages (workflow `pages.yml`; requiere repo público o plan con Pages privado) |
| 7 | Versionado y CHANGELOG | 3 / 5.6 | Primer `1.0.0` con notas legibles |
| 8 | Canal de reporte | 0 | `reportar-bug.md` + plantilla de issue + log/breadcrumbs funcionando |
| 9 | Compatibilidad declarada | 0 / 3 | [`compatibilidad.md`](compatibilidad.md) con la matriz VC 1.0 EN |
| 10 | Licencia y titularidad resueltas | §8.2 | `LICENSE` correcto + mención en README |
| 11 | Sin artefactos generados ni binarios | 7 | `api-data.js` fuera del repo (generado en CI); `.gitignore` cubre logs/dumps |
| 12 | Estado de soporte explícito | 7 | README: "VC 1.0 EN únicamente · mantenido por una persona · sin fechas prometidas" |

**Ruta mínima hasta la puerta: Fases 0 → 1 → 2 → 3 → 7 (≈14 días).** La Fase 4 (`Game` + docs XML) se recomienda incluirla: es lo que separa "funciona" de "se puede usar".

### 9.3 Beta cerrada antes de abrir el repo

Antes de hacerlo público, 2–3 modders **reales** (no tú) reciben el `.zip` con `docs/instalacion.md` y `docs/reportar-bug.md`. Objetivo: descubrir la fricción de instalación y las trampas de la API con gente que no conoce el código.

**Criterios para cerrar la beta:**
- 3 mods creados desde cero sin ayuda del mantenedor.
- 0 crashes reportados **sin** log adjunto (la telemetría de §5.2 funciona).
- Menos de 2 preguntas de soporte por modder y semana.
- Ningún bug `P0` abierto.
- Tiempo medio de instalación desde cero < 15 min (medido).

Los resultados de la beta se vuelcan al `CHANGELOG` y a `gotchas.md`: es la primera cosecha del ciclo de §5.

### 9.4 Qué no entra nunca en el repo público

- `gta-vc.exe`, `gta3.img`, `models/`, `audio/` ni ningún asset de Rockstar.
- Partidas guardadas, logs, minidumps, capturas.
- Claves de NuGet, tokens y `local.props` personales.
- `packages/` y cualquier DLL de terceros sin licencia compatible.

### 9.5 Después de publicar

- `main` protegida; PR obligatorio con CI verde.
- Plantillas de issue (`bug`, `feature`, `crash`) alineadas con §5.3.
- `SECURITY.md` mínimo: cómo reportar en privado y qué se considera vulnerabilidad.
- Política de soporte en el README, en una línea, sin ambigüedad.
- **Un solo canal oficial de release**: GitHub Releases + NuGet. Nada de builds sueltos en Discord.

---

## Anexo A — Estructura del repo (real, 2026-12)

```
Directory.Build.props / Directory.Build.targets   ← framework, versión y Deploy
.editorconfig  .gitattributes  .gitignore
.github/workflows/ci.yml          ← build + tests + API/Generated al día + paquetes
.github/workflows/pages.yml       ← publica docs/web en GitHub Pages
AGENTS.md                          ← índice corto para agentes
README.md  CHANGELOG.md  LICENSE
docs/
  arquitectura.md  cobertura-vc.md  gotchas.md  verificacion.md
  build.md  instalacion.md  fachada-game.md  D3D8Overlay.md  depuracion.md
  reportar-bug.md  compatibilidad.md  ejemplos.md  plan-modernizacion.md
  web/                             ← web estática; api-data.js generado en CI
GTASDKNET/  GTASDKLoader/  GTASDKNET.Tests/  GTASDKNET.Smoke/
VCTest/  VCVehicleSpawner/  VCTrainer/  VCTerritory/  VCGameDemo/
VCVBExample/  IIIExample/  SAExample/        ← congelados
tools/Generator/  packaging/  templates/gtasdk-vc-plugin/
dev.ps1  pack.ps1  release.ps1
```

Los mods de ejemplo se quedan en la raíz (no en `samples/`) para no romper las rutas relativas del
`.slnf`, del `Deploy` ni de los docs; el coste de moverlos no aporta nada funcional.

## Anexo B — Plantilla de issue (copiable)

Ver §5.3. Requisitos mínimos: versión de SDK (del log), mod + otros plugins, pasos, esperado vs real, log adjunto, y bisección con `GTASDK_SAFEMODE`/`GTASDK_DISABLE` si hay crash.

## Anexo C — Checklist de release (imprimible)

```
[ ] Rama main limpia
[ ] <Version> = x.y.z
[ ] CHANGELOG: [Unreleased] → [x.y.z] con BUG-ids
[ ] Build Release OK (SDK + 4 mods)
[ ] dotnet test OK
[ ] SMOKE EN PARTIDA (4 mods, subtypes, eventos, guardar, cutscene, overlay)
[ ] docs regeneradas, sin diff pendiente
[ ] tag vX.Y.Z
[ ] CI release: zip + nupkg + asi
[ ] GitHub Release con notas para el modder (3 bloques de §5.10)
[ ] bump a x.y.(z+1)-dev
[ ] compatibility.md actualizado
```

---

## Anexo D — Orden de ejecución recomendado

> Histórico: es el orden con el que se ejecutaron las fases (0→1→2→3→4/5→6→7). Todas están cerradas,
> incluida la Fase 8 (M1→M2→M3), que era trabajo posterior y **no** requisito de la puerta de publicación.

```
Fase 0 ─┬─> Fase 1 ─> Fase 2 ─> Fase 3 ─┬─> Fase 4 ─> Fase 6
        │                              └─> Fase 5
        └─> (reportar-bug.md desde el día 1)      Fase 7 en paralelo
                                                        │
                                    ┌───────────────────┘
                                    ▼
                        PUERTA DE PUBLICACIÓN (§9)
                     beta cerrada → repo público
```

**Primer bloque concreto a implementar:** `Fase 0 completa + Fase 1 csproj`, en ese orden. Aporta el mayor valor perceptible (logs + bisectores + build que no se rompe) con el riesgo más bajo, y **habilita** todo lo demás: sin log, cada bug reportado cuesta horas; con log, minutos.

**Segundo bloque:** `Fase 2 + Fase 3` (NuGet, plantilla, CI y release). Es lo que convierte "un SDK que funciona" en "un paquete que otra persona puede usar", y es el requisito duro para abrir el repo.

### Anexo E — Estado del documento

| Versión | Fecha | Cambio |
|---|---|---|
| v1 | inicial | Propuesta completa: fases 0–7 + ciclo de vida del mod |
| v2 | — | **VC 1.0 EN fijado como estándar permanente** (fuera `SignatureScanner` y multi-build); **§9 puerta de publicación** privado → público; Fase 5 reducida a 2 días; total 20 días |
| v3 | 2026-12 | **Fases 0–7 cerradas.** Fase 6 medida en partida (3176 B/frame con 6 plugins). Fase 7: `AGENTS.md` partido en `arquitectura`/`cobertura-vc`/`gotchas`, `compatibilidad.md`, Pages desde CI y `api-data.js` fuera del repo; `CONTRIBUTING.md` descartado (proyecto cerrado, solo VC) |
| v4 | 2026-12 | **Fase 8 añadida** (experiencia de modder): M1 dev loop + `Settings.Reload`, M2 diagnóstico/convivencia, M3 API cómoda. Hot-reload real, desenganche en `ExitGame` y smoke forzado quedan explícitamente fuera |
