# Arquitectura y estado del proyecto

> Documento de trabajo para agentes y mantenedores de GTABridge.
> Lo esencial (mapa, comandos y reglas duras) está en [`AGENTS.md`](../AGENTS.md); las trampas
> conocidas, en [`gotchas.md`](gotchas.md); la cobertura clase por clase con offsets y
> direcciones, en [`cobertura-vc.md`](cobertura-vc.md).

## 1. Mapa del repo (no pierdas tiempo explorando)

```
GTABridge.sln / GTABridge.Managed.slnf
GTABridge/                 ← el SDK (net48, x86, SDK-style)
  Base/                    ← Memory, PluginsLoader, SourceCompiler, *Plugin, eventos, fachada Game, math
  ViceCity/                ← clases VC escritas a mano
  SanAndreas/  III/        ← vacíos y CONGELADOS (no se tocan)
  Generated/ViceCity/      ← partial classes de offsets (generado; no editar a mano)
GTABridgeLoader/              ← C++/CLI, DllMain → hilo → GTABridge.Main.Init (NO CAMBIAR sin motivo)
VCTest/ VCVehicleSpawner/ VCTrainer/ VCGameDemo/ VCGameplayDemo/  ← mods de ejemplo (en .slnf)
VCVBExample/ IIIExample/ SAExample/                           ← legacy/congelados (fuera de .slnf)
docs/                      ← documentación (índice en AGENTS.md)
docs/web/                  ← web estática de la API; CI la publica en GitHub Pages
docs/arquitectura.md       ← este documento
docs/cobertura-vc.md       ← offsets y direcciones por clase (ground truth)
docs/gotchas.md            ← reglas duras y trampas confirmadas
docs/verificacion.md       ← método de verificación contra gta-vc.exe
docs/compatibilidad.md     ← builds, SO, ASI, Windowed Mode
docs/ejemplos.md           ← mods y herramientas de ejemplo (teclas y estado)
docs/depuracion.md         ← attach, breakpoints, AV nativa, minidump
PLAN.md                    ← qué está hecho y qué sigue (fases 1–4)
Directory.Build.props      ← propiedades comunes (net48, x86, C# 7.3, versión) y GameFolder
Directory.Build.targets    ← target `Deploy` de los mods del repo (único camino a la carpeta del juego)
dev.ps1                    ← bucle de desarrollo: vigila, compila, despliega y relanza el juego
pack.ps1 / release.ps1     ← paquetes NuGet; tests + zip instalable (+ tag / borrador de release)
packaging/                 ← csproj de los paquetes; packaging/GTABridge.VC/build/ = props/targets del .nupkg
templates/gtabridge-plugin/ ← plantilla `dotnet new gtabridge-plugin` (fuente del paquete de plantillas)
GTABridge.Tests/           ← tests xUnit fuera del juego (net48, x86)
GTABridge.Smoke/           ← plugin de verificación en partida (GTABRIDGE_SMOKE=1/guided, F7)
tools/Generator/           ← genera GTABridge\Generated desde spec JSON (net8; fuera del .slnf)
tools/CommandGen/          ← genera el catálogo de GTABridge.Gameplay (net8; fuera del .slnf)
.github/workflows/ci.yml   ← CI: build + tests + docs al día + Generated al día + paquetes
.github/workflows/pages.yml ← publica docs/web en GitHub Pages (cuando el repo sea público)
local.props                ← overrides de la máquina (gitignored, ver local.props.example)
```

**Flujo de arranque:** `GTABridgeLoader.dll` (inyectado) → `GTABridge.Main.Init()` → `PluginsLoader` (lee `<carpeta>\*.net.dll`, `*.cs`, `*.vb`) → `PluginInit()` 1× por tipo base → ctor de cada plugin → hook de tick → evento `GameTicking`.

**Despliegue real (importante):**
- **Una sola variable**: `GameFolder` = `GTABRIDGE_GAME_FOLDER` o `local.props` (raíz, gitignored). Es la **carpeta de plugins** (`<juego>\GTABridge`), no la raíz del juego.
- `Build` **no** toca el juego; `Deploy` copia (`dotnet build -t:Deploy`). El runtime (`GTABridge.dll` + `EasyHook*` + `System.*`) se despliega una sola vez, desde `GTABridge`; cada plugin copia su `X.net.dll` y la copia recién compilada de `GTABridge.dll`.
- El juego carga `*.net.dll` (convención: **el plugin precompilado debe llamarse `X.net.dll`**), o fuentes `.cs`/`.vb` compiladas en caliente.

---

## 2. Compilar (obligatorio leer)

Los proyectos gestionados (`GTABridge` + `VCTest`, `VCVehicleSpawner`, `VCTrainer`,
`VCGameDemo`, `VCGameplayDemo`) son **SDK-style** (`Microsoft.NET.Sdk`): los `.cs` se incluyen solos,
las dependencias son `PackageReference` y no queda ninguna ruta de máquina en el repo.

```powershell
dotnet build GTABridge.Managed.slnf              # SDK + mods + tests + smoke (Debug)
dotnet build GTABridge.Managed.slnf -c Release   # Release
dotnet build GTABridge.Managed.slnf -t:Deploy    # compila y copia a GameFolder
.\dev.ps1                                         # vigila + compila + despliega + relanza el juego
.\pack.ps1                                        # paquetes NuGet en artifacts\ (Fase 2)
dotnet test GTABridge.Tests\GTABridge.Tests.csproj # tests fuera del juego (Fase 3)
dotnet run --project tools\Generator              # regenera GTABridge\Generated\ViceCity
dotnet run --project tools\Generator -- --check   # falla si Generated/ no está al día (CI)
dotnet run --project tools\CommandGen             # regenera el catálogo de GTABridge.Gameplay
dotnet run --project tools\CommandGen -- --check  # falla si el catálogo no está al día (CI)
.\release.ps1 -Version 1.0.0                       # tests + paquetes + zip (Fase 3)
```

- **`GTABridge.Managed.slnf`** = la solución sin `GTABridgeLoader` (C++/CLI). Es lo que se construye
  con `dotnet build`; el loader sigue necesitando MSBuild de VS (abajo).
- **Dos `Deploy` distintos, mismo contrato:** los mods **del repo** usan el de
  `Directory.Build.targets` (`GTABridgeDeploy=true`); un mod **externo** que referencia el paquete
  `GTABridge.VC` usa el de `packaging/GTABridge.VC/build/GTABridge.VC.targets`, que además
  fuerza `X.net.dll` y copia el runtime completo. No dupliques uno dentro del otro.
- **`pack.ps1`** compila `GTABridge` en Release con documentación XML y empaqueta
  `GTABridge.VC` + `GTABridge.VC.Templates`. La plantilla vive en `templates/gtabridge-plugin/`
  y se prueba con `dotnet new install .\artifacts\...nupkg`; el proyecto generado trae un
  fuente local `..\artifacts` que solo se añade si la carpeta existe (el SDK aún no está en
  nuget.org).
- **`Deploy`** es el único camino a la carpeta del juego y **no** se ejecuta al compilar. Destino:
  `GameFolder` = variable de entorno **`GTABRIDGE_GAME_FOLDER`** o `local.props` en la raíz (gitignored;
  copiar de `local.props.example`). Apunta a la **carpeta de plugins** (`<juego>\GTABridge`).
  Sin ninguna de las dos, `Deploy` falla con un mensaje claro (no hay rutas cableadas).
- **El targeting pack de .NET Framework 4.8 SÍ está instalado** (lo trae VS 18), así que **NO hace
  falta `TargetFrameworkRootPath`**. *Sólo si en otra máquina falta el pack* (`MSB3644`): instalar el
  *Developer Pack* de .NET 4.8 o añadir el paquete `Microsoft.NETFramework.ReferenceAssemblies.net48`
  + `/p:TargetFrameworkRootPath=...\build\`.
- **Visual Studio**: si el MSBuild/IDE de VS no tiene el componente **.NET SDK**, no resuelve
  `Microsoft.NET.Sdk` (`MSB4236` / `No se ha podido resolver el SDK`) → usar **`dotnet build`**
  (o instalar ese componente desde el Instalador de VS). En esta máquina el `dotnet` del sistema sí
  lo resuelve; `msbuild` de VS necesita ese componente (o `MSBuildSDKsPath`, ver `docs/build.md`).
- **`dev.ps1`** es el bucle de desarrollo (Fase 8): compila, vigila
  `*.cs/*.csproj/*.props/*.targets/*.config/*.resx/*.slnf` (ignora `bin`, `obj`, `.git`, `docs`) y,
  tras un debounce, recompila, **cierra `gta-vc.exe` antes de copiar** (mantiene los DLL bloqueados),
  despliega y relanza. Deriva el ejecutable de la carpeta padre de `GameFolder`.
  `-Once -NoLaunch` para CI/pruebas, `-NoRestart` para cerrar el juego a mano (Enter reintenta el
  deploy) y `-Smoke` para arrancar con `GTABRIDGE_SMOKE=1`.
- Detalle de build, despliegue y problemas conocidos: **`docs/build.md`**.
- Versionado: `<Version>` vive en `Directory.Build.props` (`AssemblyVersion` se queda en
  `1.0.0.0` a propósito, contrato de versionado de `PLAN.md` §5). Ver
  [`../PLAN.md`](../PLAN.md).
- `IIIExample/` y `SAExample/` están **congelados**: siguen siendo old-style y no entran en el
  `.slnf` ni en CI; no se compilan ni se tocan.

### Compilar el loader (`GTABridgeLoader` → `GTABridgeLoader.asi`)

```powershell
$MSB = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
& $MSB GTABridgeLoader\GTABridgeLoader.vcxproj /p:Configuration=Debug /p:Platform=Win32 `
  /p:PlatformToolset=v145 /p:WindowsTargetPlatformVersion=10.0.26100.0 `
  /p:OutDir="$env:TEMP\opencode\loader\" /v:minimal /nologo
```

- El vcxproj trae `PlatformToolset=v141` y SDK `10.0.17763.0`, **ninguno de los dos instalados** → hay que pasarlos a mano (sólo hay `v145` y `10.0.26100.0`). `OutDir` también, porque el del proyecto es `D:\GTAVC\` y D: no existe (aviso MSB8029 benigno).
- `/clr` necesita `mscoree.lib` → **no generarlo ni fakearlo**: está en `C:\Program Files (x86)\Windows Kits\NETFXSDK\4.8\Lib\um\x86\mscoree.lib` (exporta `__CorDllMain@12`, exactamente lo que pide el CRT). El vcxproj lo referencia con la propiedad `NetFxSdkUm` (override: `/p:NetFxSdkUm=<dir>`).
- Verificación: `dumpbin /imports GTABridgeLoader.asi` → `mscoree.dll … _CorDllMain` **por nombre** (hint 76 = el export real de `SysWOW64\mscoree.dll`), así que resuelve en runtime.

**✅ Los csproj son SDK-style: al añadir un `.cs` bajo `GTABridge\` (o el mod) se compila solo.**
Ya no hay que registrar `<Compile Include="..." />` a mano (era el trámite que quitó la Fase 1).

### Instalar en el juego (VC)

El juego ya trae **Ultimate ASI Loader** (`vorbisFile.dll`, busca `*.asi` en la raíz), así que el loader va como `.asi` en la raíz. `GTABridgeLoader.asi` hace `Assembly.LoadFrom("GTABridge\GTABridge.dll")` **relativo al directorio de trabajo**, y `Main.Init` toma esa misma carpeta como carpeta de plugins → todo va junto:

```
C:\Program Files (x86)\Grand Theft Auto Vice City\
├── GTABridgeLoader.asi                    ← desde %TEMP%\opencode\loader\ (o OutDir del build)
└── GTABridge\
    ├── GTABridge.dll                   ← GTABridge\bin\Debug\
    ├── VCTest.net.dll                  ← VCTest\bin\Debug\  (TODO .net.dll de aquí se carga)
    ├── EasyHook.dll, EasyHook32.dll, EasyLoad32.dll
    └── System.{Buffers,Collections.Immutable,Memory,Numerics.Vectors,Runtime.CompilerServices.Unsafe}.dll
```

- Hay que **lanzar `gta-vc.exe` desde su carpeta** (doble clic): si el CWD no contiene `gta-vc.exe`, `Managed()` deja la ruta vacía y el arranque revienta.
- Verificación: `Main.Init` imprime `[GTABridge] VC 10en | <ruta> | hooks: N | plugins: 1` + `loaded VCTest.VCTest`. **`hooks: 0` = `GameEvents` no enganchó** (build distinto de 1.0 EN) y los eventos no se dispararán.
- Errores de arranque/carga van a la misma consola vía `PluginEventsManager.Report`.
- **La consola la abre `Main.Init` (`EnsureConsole`) al principio, antes de cualquier escritura**, no el plugin: .NET cachea `Console.Out` en su primer uso con el handle vigente, así que un solo mensaje escrito mientras aún no hay consola (p.ej. el "events not installed" de `GameEvents.Install`, que corre antes de construir los plugins) deja **toda** la salida — banner incluido — pegada a un handle muerto, y sigue vacía aunque un plugin llame a `AllocConsole()` después (bug real: consola vacía en partida).
- Traza de arranque a fichero: `%TEMP%\GTABridge.startup.log` (se borra en cada arranque) → dice si `Init` corrió y hasta dónde. **Si la consola sale vacía, mirar ese fichero**: no existe = `Init` no corrió (loader/CWD); existe = ahí está el fallo.

### Diagnóstico y bisección (`Base/Diagnostics.cs`, Fase 0)

- **Log a fichero**: `<carpeta plugins>\logs\gtabridge-<fecha>.log` (uno por sesión, se conservan los 10 últimos). Niveles `Trace/Debug/Info/Warn/Error`. `AutoFlush` en cada línea → sobrevive a un AV. `Diagnostics.Info/Warn/Error/Debug/Trace`; `Error` además **vuelca los breadcrumbs**.
- **Prefijo de plugin**: cada línea y breadcrumb sale con `[Id]` (el `Id` de `PluginInfo` o el nombre de la clase). El contexto es *thread-static* y lo pone el SDK al construir el plugin, en `OnTick`/`OnDraw`/`Shutdown` y alrededor de cada suscriptor de `GameEvents`; no cambia la firma de `Diagnostics`. `Diagnostics.PluginContext` lo expone en modo lectura.
- **`Diagnostics.Once(clave, nivel, mensaje)`**: escribe la primera aparición y cuenta las siguientes (clave única por aviso); `OnceCount` consulta el total y `ResetOnce` lo borra. El `context.txt` del crash lista los repetidos como «Suppressed repeats».
- **Breadcrumbs** (`Diagnostics.Breadcrumb("X: PlaceMarker")`): ring buffer de 200 en memoria, se vuelcan al log en `Error`/crash. Regla 13: **marcar ANTES** de toda llamada nativa que pueda AVAR; una AV no la captura `try/catch` en .NET 4, así que el breadcrumb es la única prueba.
- **Minidump**: `AddVectoredExceptionHandler` + `dbghelp!MiniDumpWriteDump` (sin tocar el loader) → `logs\crash-<fecha>\{dump.dmp, session.log, context.txt}`. **Trampa resuelta**: el `ExceptionParam` de `MiniDumpWriteDump` es **`MINIDUMP_EXCEPTION_INFORMATION`** (ThreadId + `EXCEPTION_POINTERS*` + `ClientPointers=0`), **no** un `EXCEPTION_POINTERS`; pasar el struct equivocado da `FALSE` + `ERROR_PARTIAL_COPY` (299) y un `dump.dmp` de 0 bytes. Además el volcado se hace **en un hilo auxiliar** con espera acotada (20 s): en el hilo del VEH dbghelp falla.
- **Interruptores** (leídos una vez en `Diagnostics.Init`, todos opcionales): `GTABRIDGE_LOG=0`, `GTABRIDGE_LOGLEVEL`, `GTABRIDGE_LOGDIR`, `GTABRIDGE_CONSOLE=0`, `GTABRIDGE_SAFEMODE=1` (ni hooks ni plugins), `GTABRIDGE_DISABLE=Id1,Id2`, `GTABRIDGE_MINIDUMP=0`, `GTABRIDGE_ALLOWPATCHEDEXE=1`, `GTABRIDGE_D3D8_OVERLAY` (el overlay D3D8 está **desactivado por defecto**; `=1`/`on`/`true` o el marcador `d3d8_overlay.on` lo activan).
- **`GTABRIDGE_TRACE_OPCODES=1`** deja un breadcrumb con el número de opcode antes de cada comando
  de `ScriptCall` (diagnóstico de AV nativa; apagado por defecto porque cuesta una cadena por
  llamada). También se puede activar en caliente con `ScriptCall.TraceOpcodes = true`.
- **Puerta del fingerprint** (plan §2.4): si `GameInfo.Version == ViceCity10en` pero `!IsFingerprintExact` → **no instala hooks ni carga plugins** y lo dice en el log. Un `.exe` parcheado (no-CD/widescreen) conserva las direcciones: se permite con `GTABRIDGE_ALLOWPATCHEDEXE=1` (aviso explícito). Otra build: nunca.
- **Manifiesto**: `PluginInfo` acepta `Id`, `Name`, `Game`, `MinSdk`, `Description` y `Hotkeys` (todos opcionales; `[PluginInfo(Author, Version)]` sigue valiendo). Las reglas viven en `PluginManifest.GetSkipReason(type, game, out reason)` (público y testeado); `PluginsLoader` **avisa siempre** de lo que omite, nunca en silencio. `Hotkeys` solo documenta las teclas y hace que el loader avise al arrancar si dos plugins declaran la misma.
- `PluginInfoAttribute` **no** puede tener el mismo nombre que un tipo delegado/campo en el mismo ámbito (`CS0102`).
- Tests fuera del juego: `%TEMP%\opencode\phase0\Phase0Test.cs` (45 checks: log/niveles/rotación, breadcrumbs, dedupe, manifiesto, `Main.Init` en safemode, dump real forzando un AV). Se compila con Roslyn csc `/platform:x86` **copiando todos los `.dll` de `bin\Debug`** junto al `.exe` (si no, `FileNotFoundException`).
- Doc para el modder: `docs/reportar-bug.md` (qué adjuntar, cómo subir el nivel de log, cómo bisectar).
- Plugin de prueba del diagnóstico: `tools/CrashTest/` (`CrashTest.net.dll`). `Ctrl+F6` en partida fuerza una AV nativa; `CRASHTEST_AUTO=0` la fuerza desde el constructor (sin cargar partida, porque `GameTicking` **no corre en el menú**). Verificado en partida: `0xC0000005` → `logs\crash-*\` con `dump.dmp` real (~366 KB), `context.txt` con breadcrumbs y `session.log`.

---

## 3. Convenciones para escribir código aquí

- **Clases por juego**: `namespace GTABridge.ViceCity` / `.III` / `.SanAndreas`. Raíz `GTABridge` (`Memory`, `Scripting`, `Main`, atributos).
- **Entidades = `partial class` con `public int BaseAddress`** + ctor `(IntPtr)`. Dos mitades:
  - `ViceCity/CPed.fields.cs` (mano) y `Generated/ViceCity/CPed.Fields.cs` (offsets) → **el generado usa `// Nombre at offset 0xNN`, const `_Size`, y `MethodImpl(AggressiveInlining)` en cada getter/setter**. Respeta ese patrón exacto.
  - **`Generated/` no se edita a mano**: el tipo vive en `tools/Generator/spec/<Tipo>.json` y se regenera con `dotnet run --project tools\Generator`; la CI ejecuta `-- --check` y falla si hay diff. Formato del spec en `tools/Generator/README.md`.
  - Métodos nativos: `[UnmanagedFunctionPointer(CallingConvention.ThisCall)] delegate void X(IntPtr _this, ...)` y llamar con `Memory.CallFunction<...>(0xADDRESS)((IntPtr)BaseAddress, args)`. `Cdecl` cuando no hay `this`.
- **Eventos**: cada base de juego tiene `public static event GameTickingHanlder GameTicking;` y se suscribe `GameTicking += MiTick;` en el ctor del plugin.
- **Lanzar eventos**: SIEMPRE `PluginEventsManager.SafeInvoke(GameTicking)` (nunca `?.Invoke()`): aísla excepciones por suscriptor.
- **Hooks**: `Memory.HookEx(addr, delegado)` y llamar al original con `handle.GetOriginal<T>()()`. `Memory.Hook()` (legacy) no da acceso al original.
- **Atributos de plugin**: `[PluginInfo(Author=..., Version=...)]`, `[PluginOptions(OwnThread = false)]` (hoy honrado: sin atributo = hilo propio).
- Ctor del plugin: `(string[] cmdLine)` o sin parámetros.

## 4. Estado de las fases (A-D)

### Fase A — Direcciones multi-versiones *(bloquea todo lo demás)*
- [x] `GameInfo`: detectar juego + build (III/VC/SA, 10en/11en/Steam) por checksum/bytes, no por un solo byte como `GameVersion`.
      Hecho: nombre del exe → juego; sonda `RVA 0x267BED` (byte leído del **archivo**, nunca de la memoria del proceso) → build de VC; fingerprint (tamaño 3.088.896 + PE CheckSum `0x2F4042`) como confirmación (`IsFingerprintExact`). `GameInfo.DetectFrom(ruta)` permite detectar builds fuera del proceso (tests/tools).
      *(Decisión posterior: VC 1.0 EN es el único build soportado; la detección multi-build y los probes de III/SA quedan congelados con el resto de III/SA.)*
- [x] Base de datos de offsets por build (JSON embebido) con acceso por símbolo: `Addr.Get("CPed::FindPlayerPed")`.
      Hecho: `GTABridge/Base/offsets.json` (recurso embebido, admite comentarios `//`), parser propio de 2 niveles sin dependencias externas (evita binding failures dentro del juego). Tabla `ViceCity10en` con 72 símbolos. API: `Addr.Get/TryGet/GetOrDefault/Current/ActiveTable`; la tabla se elige por `GameInfo.Version` con fallback al default del juego.
- [ ] Migrar **todas** las direcciones hardcoded de `ViceCity/`, `Generated/`, `*Plugin.cs` y `Scripting` (p.ej. `ScriptSpace 0x821280`, `ProcessOneCommand 0x44FBE0`, tick `0x405FA0`).
      **Decisión: descartado por ahora** — el SDK usará solo `gta-vc.exe` 1.0 EN, así que las direcciones se quedan hardcodeadas. `Addr.Get` queda listo para cuando se reabra esta tarea.
- [ ] `SignatureScanner` (AOB con `?`) como fallback de builds desconocidos.

### Fase B — Eventos de plugin-sdk
- [x] Catálogo en `PluginEventsManager` (o `GameEvents`): `InitGame`, `GameTick` (ya existe), `Draw`/`DrawAfterFade`, `ProcessScripts`, `MissionStart/End`, `Wasted/Busted`, `Keyboard(key, up)`, `PreReset/PostReset` (D3D), `ExitGame` (liberar hooks).
      Hecho: `GTABridge/Base/GameEvents.cs` (clase estática `GameEvents`), instalado por `Main.Init` **solo si** `GameInfo` dice VC 1.0 EN.
      Direcciones (10en) verificadas dos veces: contra los `meta/*.h` de plugin-sdk y contra el desensamblado de `gta-vc.exe` (`dumpbin /disasm`).
      | Evento | Gancho (entrada de función, cdecl) | Momento |
      |---|---|---|
      | `InitGame` | `InitialiseGame` 0x4A5C40 | después |
      | `ExitGame` | `CGame::Shutdown` 0x4A49E0 | **antes** (liberar en caliente) |
      | `GameProcess` | `CGame::Process` 0x4A4410 | después (aquí corren los sondeos de teclado/estado) |
      | `ProcessScripts` | `CTheScripts::Process` 0x44FED0 | después |
      | `InitScripts` | `CTheScripts::Init` 0x450330 | después |
      | `Draw` | `Render2dStuff` 0x4A6190 | **antes** (queda por debajo del HUD) |
      | `DrawHud` | `CHud::Draw` 0x557320 | después (encima del HUD) |
      | `DrawAfterFade` | `CHud::DrawAfterFade` 0x5566E0 | después |
      | `RestartGame` | `CGame::ReInitGameObjectVariables` 0x4A4850 | después (cargar/guardar) |
      | `CPad::UpdateMouse` (no es evento) | 0x4AD820 | siempre llama al original; con `UiMode` copia el ratón para `Game.Mouse` y pone a cero el estado del pad (gate del look/disparo) |
      | `MissionStart`/`MissionEnd` | llamada (no gancho) a `CTheScripts::IsPlayerOnAMission` 0x44FE30 | transiciones por frame |
      | `Wasted`/`Busted` | sondeo de `CWorld::Players[0].m_nPlayerState` (0x94AD28+0xCC, byte) | transiciones 0→1 / 0→2 |
      | `Keyboard(key, up)` | sondeo de `GetAsyncKeyState` (1×/frame) | solo transiciones, sin repeats; además `IsKeyDown`/`IsKeyJustPressed`/`IsKeyJustReleased` |
      `GameTick` sigue en `VCPlugin`, pero se eleva con `GameEvents.RaiseEvent` para que respete los mismos interruptores.
      Seguridad: cada gancho ata su original **antes** de activarse (`Memory.HookEx(addr, handler, beforeActivate)`), y antes de enganchar se leen los bytes esperados de esa función **del fichero** (`GameInfo.TryReadImageBytes`) y se rechaza el gancho si no coinciden.
      *(Los `PreReset`/`PostReset` pendientes aquí se resolvieron en la Fase I enganchando la vtable del device: ver más abajo.)*
- [x] Desuscripción/limpieza y des/habilitar plugin en caliente.
      Hecho: `-=` normal de C#; `GameEvents.Enabled` (interruptor maestro), `GameEvents.SetPluginEnabled("Tipo.Plugin", false)` (omite a los suscriptores de ese tipo sin desuscribir; funciona con lambdas porque sube al tipo externo), `GameEvents.Uninstall()` (desengancha; nunca llamarse a sí mismo desde un handler).
- Smoke test: `%TEMP%\opencode\phasea\PhaseATest.cs` → **85/85** (instalación guardada fuera del juego, idempotencia, verificación de las 10 direcciones contra el fichero, interruptores, aislamiento de excepciones, teclado con transiciones reales + 26 checks de Fase C: tamaños/layout de `CControllerState`/`CPad`/`CKeyboardState`, `IsKeyDown` contra un buffer falso en las tres zonas del teclado, round-trip de campos de `CPad`). Se compila con Roslyn csc y `/platform:x86` contra `GTABridge\bin\Debug\GTABridge.dll`.

### Fase C — Input
- [x] `CPad` (estados de mando/teclado del juego) en vez de `GetKeyState` de Windows.
      Hecho: `ViceCity/CPad.cs` (getters y `*JustDown` thiscall, `GetPad`/`UpdatePads`/`UpdateMouse`… cdecl, y los snapshots `TempKeyState` 0x864A00 → `NewKeyState` 0x7D15A8 → `OldKeyState` 0x7DDB88), `Generated/ViceCity/CPad.Fields.cs` (offsets, `_Size` 0x114), `ViceCity/CControllerState.cs` (struct de 21 `short`, 0x2A) y `ViceCity/CKeyboardState.cs` (0x270 = `FKeys[12]` + `standardKeys[256]` + 44 campos con nombre `esc..apps`).
      **Clave de `CKeyboardState.IsKeyDown(vk)`**: el juego reparte cada tecla entre las tres zonas (VK normal → `standardKeys`, F1..F12 → `FKeys`, 44 teclas especiales → campos con nombre vía códigos 1000+i), así que **hay que mirar las tres**; `VK_SHIFT`/`VK_RETURN`… apuntan a varios campos (genérico + lateral).
- [x] Detección down/up/repeat real (`IsKeyJustPressed`; hoy F5 dispara cada frame).
      Hecho: `GameEvents` muestrea 1×/frame y guarda transiciones (`PollKeyboard`, tras el `CGame::Process` original → `CPad::UpdatePads` ya corrió); `VCPlugin` expone `IsKeyPressed` (estado), `IsKeyJustPressed` y `IsKeyJustReleased` delegando en `GameEvents`. Fuente = teclado del juego: `VCPlugin.PluginInit` hace `GameEvents.SetKeySampler(CPad.IsKeyDown)`; sin sampler → `GetAsyncKeyState`. Sin hooks instalados `IsKeyJustPressed/Released` devuelven `false` (no hay frame que muestrear) y `IsKeyDown` cae a `GetAsyncKeyState`. `VCTest` usa ya `IsKeyJustPressed` en F5/F6/F7.
      **Verificado en partida: F5/F6/F7 disparan una sola vez por pulsación.**

### Fase D — Scripting
- [x] `Invoke<opcode>(...)` tipado + `CommandResult` (`Scripting.Invoke` / `Command.CallResult`).
- [x] Strings y variables globales/locales como argumentos; resultado del comando.
      Tipos: `GlobalVar` (tag 2), `LocalVar` (tag 3), `ScriptString` (8 bytes sin tag), + int/uint/short/ushort/byte/sbyte/bool/float/double/Enum (tags 1,4,5,6).
      Salida: `CommandResult.ConditionResult` (m_bCondResult) + `OutputParams` (params tag 2/3 escritos por el juego).
- [x] `CTheScripts`: `Globals[]`, `Locals[]`, `StartNewScript`, lista de threads.
      `CTheScripts.Globals(offset)`, `CTheScripts.Locals(script, index)`, `CTheScripts.StartNewScript(ipOffset)`, `CTheScripts.ActiveScripts()`, `CTheScripts.AllScriptSlots()`, `CTheScripts.ActiveScriptCount`.

---

### Fase D - Detalles técnicos validados en partida (commit 5a9ea92)

**Archivos nuevos/modificados:**
| Archivo | Qué añade |
|---------|-----------|
| `ScriptCommands.cs` | `GlobalVar` (tag 2), `LocalVar` (tag 3), `ScriptString` (8 bytes sin tag), `CommandResult` (`ConditionResult` + `OutputParams`), `Invoke`/`CallResult` tipados, compat `InvokeVoid`/`Call` |
| `CTheScripts.cs` | `Globals/GlobalsFloat`, `Locals/LocalsFloat`, `StartNewScript(ipOffset)`, `ActiveScripts()`, `AllScriptSlots()`, `ActiveScriptCount`, `Read/WriteStringFromScriptSpace` |
| `CRunningScript.cs` | `LocalVar(index)`, `LocalVarFloat(index)`, `LocalVars[]` snapshot |

**Fixes críticos post-testing en partida (commit 5a9ea92):**

*Problema:* `ActiveScripts` crasheaba al leer `Name` (puntero inválido en lista enlazada) y `StartNewScript(0x1000)` spawnaba ped extra.

**Validación de punteros (Fase 5.3, generalizada):**

```csharp
// Memoria: un puntero solo es usable si es non-null, user-space, alineado y con sus
// bytes legibles. TryReadPointer(targetSize) valida el nodo completo, no solo 4 bytes.
Mem.IsValidPointer(addr, size, alignment);
Mem.TryReadPointer(addr, targetSize, out ptr);

// Cualquier lista enlazada se recorre con el walker comun: valida cabeza, nodo y enlace,
// corta en null / puntero corrupto / ciclo (HashSet) y tiene tope (DefaultMaxListNodes).
foreach (int node in Mem.WalkLinkedList(head, nodeSize, linkOffset)) { ... }
```

Los wrappers exponen `IsValid` y un iterador seguro: `CPtrList.Nodes()`,
`CEntryInfoList.Nodes()`, `CTheScripts.ActiveScripts()`; `CPtrNode`/`CEntryInfoNode`/
`CRunningScript`/`CStreamingInfo` validan `Next`/`Previous` y sus setters no escriben en
memoria ilegible. **Nunca** recorrer a mano con `while (node != null) node = node.Next`.

**Direcciones VC 1.0 EN confirmadas/usadas en Fase D:**
| Símbolo | Dirección | Uso |
|---------|-----------|-----|
| `ScriptSpace` | `0x821280` | Base globals + bytecode |
| `ScriptParams` | `0x7D7438` | 32 params × 4 bytes (inputs/outputs) |
| `pActiveScripts` | `0x975338` | Head lista enlazada scripts activos |
| `ScriptsArray` | `0x7DFC40` | Pool estático `CRunningScript[128]` |
| `ScriptSize` | `0x88` | `sizeof(CRunningScript)` |
| `StartNewScript` | `0x450270` | Cdecl, retorna `CRunningScript*` |
| `ProcessOneCommand` | `0x44FBE0` | Thiscall |
| `CollectParameters` | `0x451010` | Thiscall, tags 1-6 + string 8b sin tag |
| `m_aLocalVars` | `CRunningScript+0x30` | 16 × `tScriptParam` (4 bytes c/u) |
| `m_bCondResult` | `CRunningScript+0x79` | Flag condición |

**Encoding SCM (ground truth desde desensamblado `gta-vc.exe`):**
| Tag | Tipo | Tamaño | Notas |
|-----|------|--------|-------|
| `0x01` | `int32` / `uint32` / `Enum` | 4 | Inmediato |
| `0x02` | Global var | 2 | Offset `ushort` desde `ScriptSpace` |
| `0x03` | Local var | 2 | Índice `ushort` 0..15 → `m_aLocalVars[i]` |
| `0x04` | `int8` / `bool` / `byte` / `sbyte` | 1 | Inmediato |
| `0x05` | `int16` / `uint16` | 2 | Inmediato |
| `0x06` | `float` / `double` | 4 | Inmediato |
| *(ninguno)* | `string` | 8 | **Sin tag**, 8 bytes raw (ASCII, null-padded) — PRINT, PRINT_NOW, etc. |

**Output params:** Tags `0x02`/`0x03` se escriben de vuelta por el juego en `ScriptParams` tras `ProcessOneCommand`.

**Lecciones / Gotchas para futuras fases:**
- **Validar SIEMPRE punteros** antes de dereferenciar en listas enlazadas del juego. Usa `Memory.WalkLinkedList` (o los iteradores `Nodes()`/`ActiveScripts()`): valida que el nodo esté completo, corta en kernel space, enlaces corruptos y self-loops.
- **Detectar ciclos** con el `HashSet<int>` interno de `Memory.WalkLinkedList` (el juego puede tener corrupción o bucles) y respetar `DefaultMaxListNodes` como tope.
- **`cond=False` en script temporal** es normal: nuestro `CRunningScript` privado no mantiene estado de condición igual que los scripts reales. **Los output params SÍ funcionan** (comparar `ScriptParams` antes/después).
- **`StartNewScript` con offset aleatorio es peligroso**: `0x1000` cae dentro de `main.scm` → ejecuta bytecode real → spawnea entidades. Usar offsets de entry points conocidos o no testear aleatoriamente.
- **`ScriptString` = 8 bytes fijos sin tag**: `Encoding.ASCII.GetBytes`, truncar a 7 chars + null. Los opcodes de string (PRINT_NOW, etc.) leen 8 bytes y luego llaman a helper `0x584F30`.
- **`CollectParameters` (0x451010)** usa `m_nIp` (offset 0x10) como puntero al bytecode. El handler de cada opcode decide qué tags leer.
- **`ScriptParams` @ 0x7D7438**: array de 32 `int32`. Leer antes/después de `ProcessOneCommand` detecta outputs (tags 2/3 modificados).

## 5. Overlay, infraestructura y tooling

### Fase I — Overlay Direct3D (D3D8)
- [x] **Overlay Direct3D** (`ViceCity/D3DOverlay.cs`). VC **es D3D8** (`gta-vc.exe` importa `Direct3DCreate8` de `d3d8.dll`; los "d3d9" que aparecen en el binario son sólo nombres de ficheros fuente de RenderWare). El overlay expone el `IDirect3DDevice8*` del juego y eventos por frame/reset. Test en partida: tecla **Insert** (toggle dibujo de un rectángulo) / **Delete** (estado). **Validado en partida** (EndScene/Present = 1/frame, sin corromper el render con `FillRect`).
      | Elemento | Notas (VC 1.0 EN) |
      |---|---|
      | Device global | **0x7897A8** = `IDirect3DDevice8*` (RenderWare lo libera por su vtable al apagar: 0x65BC82 `call [edx+8]`). **NO** usar `plugin-sdk common.cpp` `GetD3DDevice` (0x662EF0): está obsoleto para 1.0 EN (nadie lo referencia). |
      | Vtable (`d3d8.h`) | `Reset`=14, `Present`=15, `BeginScene`=34, `EndScene`=35, `Clear`=36, `SetRenderState`=50, `SetTexture`=61, `SetTextureStageState`=63, `DrawPrimitive`=70, `DrawPrimitiveUP`=72, `SetVertexShader`=76 (en el pipeline fijo D3D8 recibe el FVF). ABI COM `__stdcall`: `this` es el **primer argumento de pila** (no `ecx`). |
      | `D3D8Overlay` | `GetDevice()`, `TryInstall()`, `Uninstall()`; eventos `EndScene` (se lanza **antes** del original: la escena sigue abierta → sirve para dibujar encima de todo), `Present`, `PreReset`/`PostReset`; helpers `SetRenderState`/`SetTexture`/`SetTextureStageState`/`SetVertexShader`/`DrawPrimitiveUP`/`Clear` + constantes D3D (`D3DRS_*`, `D3DFVF_*`, `D3DPT_*`…). |
      | Instalación | Un hilo propio (`VCPlugin.StartD3DOverlay`) espera a que exista el device y engancha la vtable. **No** instalar EasyHook desde dentro de otro hook (posible bloqueo en la barrera ACL de EasyHook). Sólo engancha si las entradas de la vtable caen **dentro de `d3d8.dll`** → no puede detourar código aleatorio. |
      `Reset` verificable cambiando la resolución/opciones de vídeo (dispara `PreReset`/`PostReset`) **solo si el slot 14 de la vtable apunta a `d3d8.dll`**; bajo un *shim* de compatibilidad apunta a `apphelp.dll` y el overlay lo omite (`Reset (slot 14) … is not d3d8 (apphelp.dll); skipped.`), así que ahí `EndScene`/`Present` funcionan pero los eventos de reset no se disparan. **GOTCHA**: los call-sites `[reg+0x3C]` de la zona 0x65Dxxx/0x65Exxx son objetos **raster** de RenderWare, no el device; el device se localiza por el global 0x7897A8.
      **Hardening de `Reset` (importante)**: el teardown D3D8 de RenderWare llama directamente a `IDirect3DDevice8::Reset` (`call [device_vtable+0x38]` en `gta-vc.exe` 0x65D8D0) y después libera objetos COM globales (`0x7897A8` device, `0x7897AC`, `0x7897B0`). Un **mod Windowed Mode** que recrea el device al redimensionar la ventana provoca un AV allí (`0x65D8F9`, `mov edx,[eax]` con `[0x7897B0]` inválido) — es la ruta de teardown del juego/mod, **no** código nuestro (nuestro overlay sólo *lee* esos globales). Como el overlay engancha `Reset`, el fallo nativo aflora como *Unhandled Exception* managed. Mitigaciones aplicadas: (1) el **state block `D3DSBT_ALL`** se **libera antes** de `Reset` y se **recrea después** (`ReleaseStateBlock`/`CreateStateBlock` — un state block es un recurso del device); (2) tras `Reset` se **refresca el puntero del device** desde la global (0x7897A8) y se **re-bind**ean los métodos de dibujo (`RebindDeviceMethods`); (3) **interruptor** sin recompilar: el overlay está **DESACTIVADO por defecto** (`D3D8Overlay.RuntimeEnabled` arranca en `false`) y se activa con `GTABRIDGE_D3D8_OVERLAY=1`/`on`/`true` **o** el fichero `d3d8_overlay.on` junto a `GTABridge.dll`; `=0`/`off`/`false` o `d3d8_overlay.off` lo fuerzan a off (si hay ambos marcadores gana el `.off`). El hilo de instalación se lanza siempre desde `VCPlugin.PluginInit` (una vez por proceso) pero no engancha nada si está desactivado. El smoke imprime el estado real al arrancar (`D3D8: instalado|pendiente (hilo de instalacion)|desactivado (por defecto)`); antes imprimía `overlay=False` porque leía `Installed` en el ctor, antes de que el hilo de instalación terminara.

### Fase F — `Memory` ampliado
- [ ] `Patch` con `IDisposable` (nop/jump/call con revert de bytes originales).
- [ ] `Pattern.Scan(module, "55 8B EC ?? ...")`.
- [ ] `ReadDouble`, `ReadIntPtr`, string null-terminated sin longitud fija.
- [ ] Fix conocido pendiente: `GameVersion` es `internal` y solo detecta VC.

### Fase G — Infraestructura de plugins
- [x] Logging a archivo → `Base/Diagnostics.cs` (Fase 0: log por sesión, niveles, breadcrumbs, minidump).
- [x] Config por plugin + manifiesto (`Id`, `Game`, `Description`) → `Base/Settings.cs` + `PluginInfoAttribute` (Fases 0/4).
- [x] Dependencias y orden de carga → `Base/PluginGraph.cs` (Fase 4).
- [ ] Hot-reload (`FileSystemWatcher`).
- [ ] Cierre/restauración de hooks en `ExitGame`: `GameEvents.Uninstall()` existe, pero **no** se llama desde el handler (desinstalar dentro de un hook es peligroso); falta un cierre diferido probado.

### Fase H — Tooling
- [x] **Harness de pruebas portado al repo** como `GTABridge.Tests` (xUnit, net48/x86, 108 tests; los checks que necesitan `gta-vc.exe` se saltan si no está) y `GTABridge.Smoke` en partida.
- [x] **Generador de `Generated/`** publicado en `tools/Generator` (net8, fuera del `.slnf`): un JSON por tipo en `tools/Generator/spec/`, emisor determinista (LF y salto final) y `--check` en CI ("regenerar = diff vacío"). Reproduce byte a byte los 10 ficheros de `Generated/ViceCity`; el único cambio fue normalizar el salto de línea final. No se referencia desde el runtime.
- [x] Migrar a SDK-style csproj (Fase 1) y empaquetar como NuGet (Fase 2: `GTABridge.VC` + plantilla).
- [x] README con quickstart y ejemplos reales.

## 6. Mods de ejemplo y verificación en partida

### Mods de ejemplo (validación funcional end-to-end)
- [x] `VCVehicleSpawner/` — spawner de vehículos por NOMBRE. Proyecto independiente (`VCVehicleSpawner.net.dll`), añadido a la solución y desplegado junto a `VCTest.net.dll` → cubre el pendiente de **2 plugins a la vez**.
  **Validado en partida**: **F5** anterior · **F6** siguiente · **F7** spawnear. El log confirma `comet (#210)`, `voodoo (#142)` con colores aleatorios y sin cuelgues.
  - Id por nombre con `CModelInfo.GetModelInfo(name, out id)` + `CModelInfo.IsVehicleModel` (nada hardcodeado).
  - Streaming real (`CStreaming.RequestModel` + `LoadAllRequestedModels`) y spawn con **`CVehicle.Create(id, createdBy)`** (despacha por `eVehicleType`: moto/barco/heli/avión/coche; ver regla 11) en `CWorld` (`CWorld::Add` 0x4DB3F0); borrar con `CWorld::Remove` 0x4DB310.
  - **La clase la decide el tipo del `.ide` (tabla de clases 0x6DB7C4), no el handler `CREATE_CAR`** (0x44A1F3): el handler sólo consulta `CModelInfo::IsBoatModel` (0x55F540) y `CModelInfo::IsBikeModel` (0x55F4E0) y manda **todo lo demás** a `CAutomobile` (0x5DC/ctor 0x59E620) → con un modelo `plane` (`deaddodo` #181, `airtrain` #180) eso es **AV 0xC0000005 en el ctor** (verificado en partida). La fábrica usa la tabla real: `CBoat`(0x4C0/0x5A6470), `CBike`(0x4EC/0x615740), `CHeli`(0x360/0x5AF7F0), `CPlane`(0x2B4/0x5B2B50), `CTrain`(0x2FC/0x5B2D00) y `CAutomobile` para `car`. Los ctors reciben `(int modelIndex, byte createdBy)` y se invocan tras `CVehicle::operator new` (0x5BAB20). Los helicópteros/aviones declarados `car` (`maverick`, `hunter`) **vuelan por el handling**, no por la clase: `CVehicle::GetVehicleAppearance` (0x5BAA80) lee los bits 16-19 de `tHandlingData::uFlags` (0 = coche, 0x10000 = moto, 0x20000 = heli, 0x40000 = avión, 0x80000 = barco). `CTrain` no se usa: no hay modelos de tren en los `.ide` de VC.
  - Color por `CVehicleModelInfo.ChooseVehicleColour` → `CVehicle+0x1A0/0x1A1`.
  - **Spawn delante del jugador**: el forward horizontal es el campo de `CMatrix` en **0x10** (plugin-sdk `GetForward(){return up;}`; `CPlaceable::SetHeading` 0x4BBA80 → `CMatrix::SetRotateZ` 0x4DF3B0 escribe `(cos h, sin h, 0)` en `[this+0x10]`). Posición = `player.pos + forward * 5.0` (+1 en Z). Si te sale encima, sube/baja `SpawnDistance`.
  - **Teclas**: F1/F2/F3 son las de **replay** en VC → congelan si se enganchan desde un plugin; por eso el mod usa F5/F6/F7 y `VCTest` liberó F5-F7 (solo reserva F8-F11).
  - Aviso on-screen por el camino probado: opcode `PRINT_NOW` con `ScriptString` (copia la cadena; limitado a 7 caracteres). Para texto arbitrario usa `CMessages.AddBigMessage`/`AddMessage` (ya gestionan el buffer persistente, regla 10).

- [x] `VCTrainer/` — trainer con **HUD propio dibujado con `CFont`** cada frame desde el evento `GameEvents.Draw` (ruta HUD validada en la Fase E, Bloque 5). Proyecto independiente (`VCTrainer.net.dll`), añadido a la solución. Menú de **12 opciones** que ejercitan subsistemas distintos: hora (`CClock.SetGameClock`), clima (`CWeather.ForceWeatherNow`), salud/chaleco (`CPed.Health`/`Armour`), búsqueda (`CPlayerPed.SetWantedLevel`/`GetWantedLevel`), dinero (`CPlayerInfo.Money`), cámara (`CCamera.CamShake`), explosión (`CWorld.TriggerExplosion`), blip (`CRadar.ShowRadarMarker`), sprint infinito (`CPlayerInfo.InfiniteSprint`) y teletransporte (`CPlaceable.pos`). **Teclas**: **F12** = siguiente opción, **F4** = ejecutar (F1-F3 replay; F5-F7 spawner; F8-F11 VCTest → sin colisiones). **Validado en partida** (log con las 12 opciones). **Correcciones aplicadas tras probar**: (1) **búsqueda** — `CPlayerPed::GetWantedLevel` (0x599B20) es en realidad `CWanted::GetWantedLevel` (`mov eax,[ecx+0x20]`, `m_nWantedLevel` @ +0x20); llamado sobre el ped leía basura (`CPlayerPed+0x20`) → siempre 0. Ahora se lee/escribe vía `ped.Wanted` (`CWanted`). (2) **blip** — `CRadar::ShowRadarMarker` dibuja un marcador de mundo, no un blip persistente → `CRadar.SetCoordBlip(BLIP_COORD, …)` (asigna un `tRadarTrace` en 0x7D7D38, visible en radar/mapa); **además** había un bug de ABI: `SetCoordBlip`/`SetShortRangeCoordBlip`/`ShowRadarMarker` pasan `CVector` **por valor** (plugin-sdk dice `CVector const&`) → corregido en `CRadar.cs`. (3) **cam shake** — `CCamera::CamShake` (0x46FF21) escala la fuerza **según la distancia** al punto `(x,y,z)` → con `(0,0,0)` no se notaba; ahora se pasa la posición del jugador. (4) **explosión** — `CWorld::TriggerExplosion` recorre sectores y **solo afecta a entidades dentro del radio** (en calle vacía = nada) → ahora se usa el opcode de script **`ADD_EXPLOSION` (0x20C)** vía `Scripting.Invoke`, que crea la explosión visible.
  **HUD estilo GTA VC**: panel **centrado** en pantalla con **fondo** (doble borde **rosa + cian** sobre fondo morado semitransparente, todo vía `CSprite2d::DrawRect` 0x577B00, la misma función que el juego usa en `CFont::PrintString` para los recuadros de subtítulo) y fuente **`FONT_HEADING`** (`eFontStyle.FONT_HEADING`) para el título. La geometría se adapta a la resolución: `CScreen.MaximumWidth/Height` (= `RsGlobal`, que RenderWare inicializa a 640x448 y el modo de vídeo actualiza a la resolución real) y todo se escala por `H/448`; el centrado del texto se calcula con `CFont::GetStringWidth` (medición manual, `SetCentreOff`). Tamaño y paleta configurables con las constantes `HudScaleX/HudScaleY/HudPad/HudLineH` y los campos `_colXxx`. **Tecla `H`**: mostrar/ocultar el HUD. **GOTCHA**: `CFont::GetStringWidth` (0x550650) con 2º arg `false` **se detiene en el primer espacio** (mide sólo la primera palabra) → hay que pasar **`true`** para medir la línea completa.

- [x] `VCTerritory/` — **retirado como mod de ejemplo.** Su mecánica (límites, dueño, captura por permanencia y blip) vive ahora en `GTABridge.Gameplay.Territory` / `TerritoryManager`, y `VCGameplayDemo` la probó con **T** hasta la 0.8.1. El proyecto salió de `.sln`, `.slnf`, del despliegue y de los paquetes. Lo que sigue es documentación histórica y sirve de plano para recuperar el overlay de radar/mapa como ayuda de renderizado opcional.
  **Teclas**: **F9** = mostrar/ocultar overlay (radar + mapa) · **F10** = recolocar el territorio como cuadrado de 180×180 alrededor del jugador (nombre = zona actual) · **F11** = usar la **zona REAL del juego** (`CTheZones`) bajo el jugador. Entra en el territorio morado y quédate 12 s → se captura (pasa a cian, +$3000, explosión, partículas y coche de tu banda).
  - **Dibujo en radar y mapa**: el overlay se dibuja desde **`GameEvents.DrawHud`** (que engancha `CHud::Draw` 0x557320 y se lanza **después** del HUD → queda encima del radar/mapa). También se dejan hooks propios a **`CRadar::DrawMap` 0x4C5C60** / **`CRadar::DrawRadarMap` 0x4C17C0** con `Memory.HookEx` como respaldo, con un guard de "una vez por frame" (`CTimer::FrameCounter` 0xA0D898). **GOTCHA**: los hooks propios a funciones *llamadas desde dentro de `CHud::Draw`* no llegaban a dispararse (hook anidado dentro del hook de `CHud::Draw` de `GameEvents`) → usar la infraestructura de `GameEvents` es el camino fiable.
  - **GOTCHA `CTheZones::FindInformationZoneForPosition` (0x4DD160)**: devuelve un **PUNTERO** al `CZone` (no un índice) — p.ej. `0x862658 = 0x862508 + 6*0x38` = `&InfoZoneArray[6]`. Hay que validar la dirección (`VirtualQuery`) antes de leer el nombre.
  - **Transformación exacta**: `CRadar::TransformRealWorldPointToRadarSpace` + la reimplementación en C# de **`CRadar::TransformRadarPointToScreenSpace`** (constantes de layout en `.rdata` 0x68FD00 leídas en runtime; `m_fMapZoom/m_fMapBaseX/m_fMapBaseY` = `CMenuManager`+0x40/0x44/0x48; `m_bDrawRadarOrMap` = +0x35). **GOTCHA**: `CRadar::CalculateCachedSinCos` 0x4C3D80 prueba que el **mapa del menú es north-up** (`sin=0, cos=1`) mientras el **radar in-game gira con la cámara** → por eso el mapa se dibuja como rect alineado con `CSprite2d::DrawRect` 0x577B00 (probado) y el radar como polígono rotado recortado (Sutherland-Hodgman) con **`CSprite2d::DrawAnyRect` 0x5779B0**.
  - **Zonas**: nombre y geometría reales vía `CTheZones.FindInformationZoneForPosition` + las bounds del `CZone` (stride 0x38). **Mundo**: borde de `C3dMarkers.PlaceMarker` (tipo `MARKERTYPE_CYLINDER`) replantado cada frame con la altura del suelo (`CWorld.FindGroundZForCoord`). **Efectos**: `CParticle.AddParticle`, `CCamera.CamShake`, `Scripting.Invoke(ADD_EXPLOSION)`, `CRadar.SetCoordBlip`, y spawn de coche con `CVehicle.Create`+`CStreaming` (diferido por carga). **HUD** propio con `CFont`/`CSprite2d` en `GameEvents.Draw`.
  - **Robustez**: `Tick` sólo auto-coloca cuando `CPlayerInfo.Player1.IsPlaying` (en el menú la posición no es fiable) y toda lectura de punteros va validada con `VirtualQuery` (`IsReadable`) — una AV nativa **no** la captura `try/catch` (regla dura 13).
  **PENDIENTE de validar en partida** (F9/F10/F11): el log imprime una vez `DrawHud OK`, `zona: …`, `RADAR: screen=… marco=…` y `MAP: zoom=… rect=…` — si el marco no cuadra con la posición real del radar/mapa, ajustar con esos valores.

### Verificación en partida (bloqueante antes de dar por cerrada una fase)
- [x] Cargar `VCTest` + `VCVehicleSpawner` (+ `VCTrainer`) a la vez en VC: `plugins: 3` y `GameTicking` 1×/frame.
- [ ] Comprobar que **los cutscenes siguen funcionando** (el hook del tick debe llamar al original).
- [x] **Crear un vehículo de CADA subtipo** sin crash. `CVehicle.Create` despacha por `eVehicleType` (`CAutomobile`/`CBike`/`CBoat`/`CHeli`/`CPlane`/`CTrain`); el smoke prueba `landstal`, `pcj600`, `speeder`, `maverick` (CAutomobile + `GetVehicleAppearance()==HELI`), `chopper` (CHeli) y `deaddodo` (CPlane). `CTrain` no aplica (VC no tiene modelos de tren). *(Dos huecos encontrados y cerrados: la moto como `CAutomobile` acababa en `CMatrix::Attach`; el avión `deaddodo` como `CAutomobile` hacía AV en el ctor.)*
- [x] **`CMessages` seguro**: el smoke (`F7`) comprueba `GetWideStringLength`, `WideStringCompare` (dos casos) y `WideStringCopy` (dos longitudes, incluida la semántica de tamaño de buffer: `4` → `'Vic'`), y que `AddBigMessage`/`AddMessage` guardan **exactamente el puntero de nuestro buffer persistente** (grande en `0x861010 + style*0xB0`, pequeño en `0x9458D0 + slot*0x2C`). Es la prueba directa de la regla dura 10: si el juego guardara un `string` temporal, el contenido leído no coincidiría.
- 🔁 **Checklist por fase (regla dura 12)**: al cerrar una fase nueva, definir de antemano el caso en partida que **ejerce la ruta nueva de punta a punta** (crear/usar un ejemplar de cada subtipo nuevo, disparar cada evento nuevo, etc.) y ejecutarlo antes de marcarla como hecha. El smoke test es condición necesaria, no suficiente.
- **Gap detectado y corregido**: los nombres on-screen por `PRINT_NOW` con `ScriptString` **sólo se ven si coinciden con una clave GXT** (no es texto crudo). La consola es la fuente fiable. Para texto arbitrario, `CMessages` ya usa buffers nativos persistentes (`AddBigMessage`/`AddMessage`, regla 10) y el smoke verifica que el juego conserva el puntero.
- **Menor (no bloqueante)**: `RequestModel`+`LoadAllRequestedModels` a veces no termina en el mismo frame y hay que reintentar el spawn (el log muestra `no terminó de cargar; reintenta` y el 2º intento va bien). Opcional: repetir la carga en bucle más frames o precargar al seleccionar.

## 7. Modernización: estado y notas

| Fase | Estado | Dónde vive |
|---|---|---|
| 0 — diagnóstico | hecha | `Base/Diagnostics.cs`, `tools/CrashTest/`, `docs/reportar-bug.md` |
| 1 — build moderno | hecha | csproj SDK-style, `Directory.Build.props/.targets`, `.slnf` |
| 2 — distribución | hecha | `pack.ps1`, `packaging/`, `templates/`, `docs/instalacion.md` |
| 3 — tests + CI | hecha | `GTABridge.Tests/`, `GTABridge.Smoke/`, `.github/workflows/ci.yml`, `release.ps1` |
| 4 — API de entrada | hecha | `Base/Game*.cs`, `Base/IPlugin.cs`, `Base/Settings.cs`, `Base/PluginGraph.cs`, `docs/fachada-game.md` |
| 5 — símbolos + codegen | hecha | `tools/Generator/`, `GTABridge/Generated/` |
| 6 — rendimiento | hecha | eventos sin asignaciones (`Base/InvocationListCache.cs`, `Base/FunctionPointerCache.cs`), Roslyn fuera de proceso (`Base/SourceCompiler.cs`), medida en partida (`GTABridge.Smoke`) |
| 7 — documentación | hecha | `AGENTS.md` partido, `docs/` y `docs/web`, Pages desde CI |
| 8 — experiencia de modder | M1–M3 validadas en partida | `dev.ps1`, `Settings.Reload`, `docs/depuracion.md` |

### Fase 8 — detalles que no son obvios

- **No hay hot-reload de assemblies.** `PluginsLoader` (`Assembly.LoadFrom`) y `SourceCompiler`
  (`Assembly.Load(bytes)`) cargan en el AppDomain por defecto, y .NET Framework no lo puede
  descargar. Un AppDomain por plugin rompería hooks, delegados y eventos estáticos: el sustituto es
  `dev.ps1` (compilar + desplegar + relanzar).
- **`Settings.Reload<T>(instancia)`** relee el JSON sobre un objeto existente; solo toca las claves
  presentes (una clave borrada del JSON conserva el último valor, no vuelve al default). Se llama en
  el hilo del juego, desde `OnTick` o tras una tecla, nunca desde el watcher.
- **`docs/web` como artefacto**: mientras Pages no esté disponible para el repo privado, la CI sube
  `docs/web` como `api-site`; el workflow `pages.yml` publica solo cuando el repo sea público.
- La validación manual de guardado/cutscene/Wasted la cubre el **smoke guiado** (`GTABRIDGE_SMOKE=guided`,
  M2): no fuerza el estado del juego, imprime el checklist y registra los eventos que el jugador
  provoca, para adjuntarlos a un reporte.

### Fase 6 — detalles que no son obvios

- **Eventos sin reflexión en el camino caliente.** `PluginEventsManager.SafeInvoke` y
  `GameEvents.RaiseEvent` tienen sobrecargas tipadas (`GameEventHandler`, `KeyboardEventHandler`,
  `D3DDeviceEventHandler`, `VCPlugin.GameTickingHanlder`) que llaman al delegado directamente. La
  sobrecarga genérica (`Delegate, params object[]`) se queda para eventos con argumentos
  arbitrarios, pero ya no se usa por frame: `DynamicInvoke` alocaba el array de argumentos, hacía
  *boxing* y reflexionaba sobre el método en cada llamada.
- **Dispatch de `IPlugin` sin asignaciones.** `PluginsLoader` cachea `OnTick`/`OnDraw`/`Shutdown`
  por plugin al adjuntarlo y publica un `LifecycleEntry[]` inmutable; el frame solo lo recorre (ni
  `ToArray()` ni delegeados ligados nuevos, ni `LifecycleLock`).
- **`IsPluginEnabled` con vía rápida.** Si no hay ningún plugin deshabilitado
  (`_anyDisabledPlugins == false`) no se toma el lock por suscriptor/evento/frame.
- **`gen-api.js` solo documenta superficie pública**: ignora tipos `private`/`internal`. Si un tipo
  interno desaparece de `api.json`, es intencionado.
- **Lista de invocación cacheada** (`Base/InvocationListCache.cs`): `Delegate.GetInvocationList()`
  alocaba una `Delegate[]` en **cada** raise de **cada** evento por frame. El delegado del evento es
  inmutable, así que la instancia es la clave (cambia al suscribir/desuscribir); la caché es
  `[ThreadStatic]`, con tope de 128 entradas y comparador por referencia. Medido en
  `GTABridge.Tests/AllocationTests.cs`: **0 B/evento** con 3 suscriptores (antes ~24 B).
- **Delegados nativos cacheados** (`Base/FunctionPointerCache.cs`): `Memory.CallFunction<T>` llamaba a
  `Marshal.GetDelegateForFunctionPointer` en cada uso, y eso crea un delegado nuevo (más su stub de
  marshalling) por llamada: `CFont.PrintString`, `CFont.GetStringWidth`, `CSprite2d.DrawRect`,
  `CPed.FindPlayerPed`... lo hacían en cada frame de `Draw`. Ahora se cachea por
  (tipo de delegado, dirección) en un diccionario `[ThreadStatic]` (tope 256 entradas), y
  `CallVirtualFunction` re-lee el slot de la vtable y cachea por la dirección destino (un vtable
  parcheado se sigue respetando). Medido: **0 B/llamada** (antes ~40 B).
- **Benchmark en partida**: `GTABridge.Smoke` mide las asignaciones gestionadas de 120 frames de
  juego real (tras 60 de warmup y sólo cuando ya terminaron las comprobaciones) con
  `GC.GetAllocatedBytesForCurrentThread()` y las reporta como `asignaciones en juego: N B en 120
  frames (X B/frame)`. Es la cifra que incluye el SDK + el HUD de los mods cargados. La puerta es
  **< 64 KB/frame** (se puede apretar con `GTABRIDGE_SMOKE_MAX_ALLOC_KB`); la referencia medida es
  **3.176 B/frame** con seis plugins, y el log imprime el presupuesto junto a la medida. Una
  regresión por frame (array o `string` reconstruido) se ve como decenas de KB.
- **Roslyn fuera de proceso** (`SourceCompiler`): las fuentes `.cs` en caliente ya **no** están
  limitadas a C# 5. `SourceCompiler` busca, por orden, `GTABRIDGE_CSC` (override), el `csc.exe` de
  Roslyn de Visual Studio/MSBuild (`…\MSBuild\Current\Bin\Roslyn\csc.exe`, corre sobre .NET
  Framework) y el `csc.dll` del .NET SDK (vía `dotnet exec`, el más nuevo). Compila a un `.dll`
  temporal con `/langversion:latest`, lo carga con `Assembly.Load(bytes)` y borra el directorio.
  Como el assembly cargado desde bytes no tiene un directorio junto al que probar `GTABridge.dll`,
  `SourceCompiler` registra un `AssemblyResolve` que devuelve el propio SDK; sin él
  `Assembly.GetTypes()` lanza `ReflectionTypeLoadException` y la fuente en caliente no carga.
  `PluginsLoader` reporta los `LoaderExceptions` y conserva los tipos que sí se pudieron cargar.
  **A propósito NO se carga Roslyn dentro de `gta-vc.exe`**: sus dependencias
  (`System.Collections.Immutable`, `System.Memory`, `System.Runtime.CompilerServices.Unsafe`)
  chocarían sin binding redirects (no hay `gta-vc.exe.config`) y reventaría el arranque. Si no hay
  toolchain se usa el `CSharpCodeProvider` del Framework (C# 5) y se avisa; si el toolchain existe
  pero no arranca, también se cae al fallback. `SourceCompiler.CSharpCompilerName` se escribe en el
  log al arrancar (`in-memory C# compiler: …`). VB sigue con `VBCodeProvider`.

### Fase 2 — detalles que no son obvios

- **Dos `Deploy`, mismo contrato.** El del repo (`Directory.Build.targets`) sirve a los mods del
  ejemplo y copia solo el plugin + `GTABridge.dll`. El del paquete
  (`packaging/GTABridge.VC/build/GTABridge.VC.targets`) copia **todo** el output (plugin,
  `GTABridge.dll`, `EasyHook*.dll`, `System.*.dll`) porque un mod externo no tiene el runtime
  desplegado. No metas uno dentro del otro.
- **GOTCHA: en el primer `dotnet build` los `.props`/`.targets` del paquete aún no existen.**
  MSBuild restaura y evalúa en la misma pasada, así que el `nuget.g.props` todavía no está. Por eso
  la plantilla declara **también** en el csproj `AssemblyName`, `AppendTargetFrameworkToOutputPath`
  y las `Reference` de `System.Windows.Forms`/`System.Drawing`. Si tocas la plantilla, mantén esas
  líneas; el paquete las repite como red de seguridad para el resto de builds.
- **GOTCHA: `X.net.dll`.** El sufijo se fuerza en el `.targets` (`AssemblyName`, `TargetName` y
  `TargetPath` recalculado), que se importa **después** de `Microsoft.Common.targets`; hacerlo en un
  `.props` no basta si el proyecto ya definió `AssemblyName` en su csproj.
- **GOTCHA: las nativas de EasyHook no viajan solas.** El paquete de EasyHook 2.7.7097 las trae como
  `content`, que `PackageReference` ignora. `pack.ps1` las mete en `build/native/` y el target
  `_GTABridgeCopyNativeRuntime` las copia a `$(TargetDir)`. Sin `EasyHook32.dll` los hooks no arrancan.
- **GOTCHA: MSBuild build server.** Si reempaquetas con la **misma versión** y pruebas en el mismo
  proyecto, el server reutiliza la evaluación vieja del paquete: `dotnet build-server shutdown` +
  borrar `obj/` (o subir la versión). No es un problema del usuario final.
- **Plantilla:** los símbolos se llaman `Author`/`Game`, así que las opciones son `--Author` y
  `--Game`. Con el símbolo en minúscula, `dotnet new` lo expone como `--param:author`.
- **Probar el paquete sin publicar:** `artifacts/` como fuente adicional en el `.csproj` del mod
  (`RestoreAdditionalProjectSources`).
  El criterio de aceptación (Fase 2) es `dotnet new` → `dotnet build` → `-t:Deploy` → el log
  muestra el plugin cargado.

### Fase 3 — detalles que no son obvios

- **`GTABridge.Tests` (xUnit, net48, x86, 108 tests):** `dotnet test GTABridge.Tests\GTABridge.Tests.csproj`.
  Porta los checks de los harnesses de `%TEMP%` que no necesitan el juego (memoria, layouts,
  SCM, math, `Addr`, manifiesto, diagnóstico, `SourceCompiler`). Los que sí necesitan el
  ejecutable (fingerprint, bytes de las funciones enganchadas) buscan `GTABRIDGE_VC_EXE` y, si no
  está, la ruta típica; sin juego **se saltan** (la CI no tiene VC). La CI los trata igual.
- **GOTCHA: `Marshal.GetDelegateForFunctionPointer` sobre una dirección NO mapeada produce una
  AV (0xC0000005) en el acto**, no un error gestionado. Muchos wrappers (`CQuaternion`, `CWheel`…)
  tienen campos estáticos `static readonly _Fn = Memory.CallFunction<_Fn>(0x4DFD30)`, así que
  **tocar el tipo** fuera de `gta-vc.exe` mata el proceso (fue justo lo que rompía un test de
  `CQuaternion`). Los tests solo comprueban sus constantes `_Size` (que no inicializan la clase,
  porque son `const`). Regla: en tests fuera del juego, nunca instancies un wrapper con
  delegados nativos; si hace falta el layout, usa `typeof(T)` + constantes.
- **`Diagnostics.Init` es una vez por proceso** (es el camino real de arranque). Para probar los
  interruptores en un solo proceso, `TestSupport.ResetDiagnostics()` cierra el log y pone
  `_initialised = false` por reflexión; sin eso el segundo `Init()` no relee el entorno.
  `[assembly: CollectionBehavior(DisableTestParallelization = true)]` es obligatorio: el SDK es
  estado estático.
- **`gen-api.js` es determinista**: se quitó `generatedAt` del `api.json` (cambiaba en cada
  ejecución y hacía imposible el "falla si hay diff" de la CI) y `stripModifiers()` quita **todos**
  los modificadores iniciales (un `.replace(/^.../g)` solo quitaba el primero: aparecían tipos
  como `static int` o `new const uint`). Si cambias el SDK, `node docs/web/tools/gen-api.js` y
  commitea `api.json` + `content/api-data.js`.
- **`-warnaserror` limpio:** los 11 `CS0108` que había (constantes `_Size` y `Hook`/`Construct`
  ocultando los de la clase base) se resolvieron con `new`. La CI compila con
  `-warnaserror`; no reintroduzcas ocultaciones sin `new`.
- **`GTABridge.Smoke`** sustituye el "probar a mano bloque por bloque" para lo que solo se ve en
  partida: cuenta eventos por frame (`GameTick`, `GameProcess`, `Draw`, `DrawHud`,
  `ProcessScripts`), comprueba el overlay D3D8 (`EndScene`/`Present`) y crea **un vehículo de cada
  subtipo** vía `CVehicle.Create` (`landstal`/`pcj600`/`speeder`/`maverick`/`chopper`/`deaddodo`;
  regla dura 12) y valida `CMessages` (utilidades de cadena + que `AddBigMessage`/`AddMessage`
  conservan el puntero de nuestro buffer persistente) y mide las asignaciones de 120 frames reales
  (tras 60 de warmup), todo al log.
  Se activa con `GTABRIDGE_SMOKE=1` (a los ~60 frames de estar jugando) o con **F7**. El veredicto
  `SMOKE OK`/`SMOKE FAIL` **sale al final**, después de la sonda de asignaciones (avisa antes con
  `midiendo asignaciones: …`): hay que dejar el juego corriendo unos segundos tras la última
  comprobación. Lo que no se puede automatizar sin tocar la partida del jugador (guardar/cargar,
  cutscenes, wasted/busted) se lista en el log como manual.
  `GTABRIDGE_SMOKE=guided` **no ejecuta la batería**: imprime el checklist y registra lo que el jugador
  hace (`RestartGame`, `MissionStart/End`, transiciones de `CCutsceneMgr.Running` y del estado del
  jugador, `Wasted`/`Busted`) y avisa cuando aparece un `GTAVCsf#.b` recién escrito (guardado hecho
  con el menú, CLEO o un mod; el smoke no guarda). En ese modo **F7** muestra el estado acumulado y
  `Shutdown` escribe el resumen; es la evidencia que se adjunta a un bug de guardado/cutscene.
- **CI** (`.github/workflows/ci.yml`, `windows-latest`): build del `.slnf` + tests + smoke con
  `-warnaserror`, `dotnet test`, `gen-api.js` **y fallo si `api.json`/`api-data.js` cambian**, y
  `pack.ps1` con los `.nupkg` como artefacto. `GTABridgeLoader` **no** se compila en CI (`v141` y
  `10.0.17763.0` no están en la imagen).
- **`release.ps1 -Version X.Y.Z`**: exige árbol limpio y `master`, pasa los tests, empaqueta,
  deja `artifacts\GTABridge.VC-<versión>.zip` (runtime + loader si existe + mods) y con `-Tag`
  crea `vX.Y.Z` (`-Publish` añade el borrador con `gh`). La puerta en partida sigue siendo humana.

### Fase 4 — detalles que no son obvios

Doc para el modder: **`docs/fachada-game.md`**.

- **`Game` es aditiva por contrato.** `Game.Player`, `Game.Input`, `Game.World`, `Game.Radar`,
  `Game.Camera` y `Game.Script` devuelven wrappers que ya existían; no cambian ninguna firma ni la
  semántica de los wrappers viejos (regla 2 del contrato del plan). `Game.Script` es
  `Scripting.Shared`, una instancia más; el estado real está en buffers estáticos del SDK.
- **`Game.Player` es `null` más veces de las que parece**: menú principal, carga, fundido de
  muerte (`PLAYERSTATE_HASDIED`), arresto y misión fallida. Es a propósito: `IsPlaying` es el
  gate que evita tocar punteros muertos. En el menú `m_pPed` vale 0, que es lo que devuelve el
  `null` (el estado por defecto del slot es `PLAYING`, así que **el estado solo no basta**).
- **La validación vive en `Memory`**, no en `CEntity`: `Memory.IsReadable` (VirtualQuery por
  regiones, no por bloque), `Memory.TryReadPointer` y `Memory.IsValidObject`. Motivo: tocar
  `CEntity`/`CPed`/`CPlayerInfo` fuera de `gta-vc.exe` ejecuta sus inicializadores estáticos
  (`static readonly _Fn = Memory.CallFunction(0x...)`) y **mata el test host con una AV**. Los
  tests cubren la lógica en `Memory` y los wrappers solo se ejercitan en partida (smoke).
  `D3DOverlay` ya no tiene su copia de `VirtualQuery`/`IsReadable`: usa la de `Memory`.
- **Offsets nuevos verificados contra plugin-sdk `CVehicle.h`**: `m_pDriver` **0x1A8**,
  `m_passengers[8]` 0x1AC, `m_nNumPassengers` 0x1CC, `m_nMaxPassengers` 0x1D0, `m_nCreatedBy`
  0x1F8, `m_fHealth` 0x204 (los colores 0x1A0/0x1A1 que ya usaba `VCVehicleSpawner` cuadran).
  En `CPed`, `m_pVehicle` @ **0x3A8** y el flag `byteIsInVehicle` @ 0x3AC.
- **`IPlugin`**: si el plugin lo implementa, el loader engancha `GameTicking`→`OnTick`,
  `GameEvents.Draw`→`OnDraw` y `GameEvents.ExitGame`→`Shutdown`, y **fuerza la construcción
  inline** (`OwnThread` se ignora): el primer tick puede llegar antes de que termine un
  constructor lanzado en otro hilo. El despachador envuelve cada callback en `try/catch` porque
  es **un solo suscriptor** llamando a N plugins (el aislamiento de `SafeInvoke` no basta ahí).
- **`Settings.Get<T>()`** deduce el id del **ensamblado donde está declarada la clase de ajustes**
  (`typeof(T).Assembly`, `MiMod.net` → `MiMod`), no de la pila: `GetCallingAssembly` depende del
  inlining y devolvería `GTABridge` si el JIT no inlinea `Get<T>()`. Si la clase vive en otro
  ensamblado, `Settings.Get<T>("MiMod")`. El JSON se parsea con un lector propio
  (`Base/Json.cs`, admite comentarios) porque dentro del juego una dependencia que no resuelve es
  un `FileNotFoundException` en el arranque. Un fichero mal formado o una clave desconocida se
  avisa y se siguen usando los defaults.
- **`PluginGraph`** (público y testeado, como `PluginManifest`) resuelve `Priority`/`DependsOn`
  antes de construir nada: filtrado iterativo (una dependencia que se cae arrastra a sus
  dependientes) y luego orden estable por prioridad con la regla "dependencia antes que
  dependiente". Una dependencia de sí mismo se ignora (typo, no deadlock).
- **Ejemplo del criterio de aceptación**: `VCGameDemo/` (F6 = dinero + blip, Shift+F6 = curar),
  escrito solo con `Game.*` + `Settings`, desplegado por el `Deploy` normal. `GTABridge.Smoke`
  comprueba la fachada y el ciclo `IPlugin` en partida (`CheckLifecycle`/`CheckFacade`).

## 8. Alcance

GTABridge se mantiene **solo para GTA Vice City 1.0 EN**. GTA III y San Andreas quedan
**congelados** hasta nuevo aviso: `IIIExample/` y `SAExample/` se conservan como referencia
histórica, no se compilan en `.slnf` ni en CI, y no se aceptan cambios en `GTABridge/III` ni en
`GTABridge/SanAndreas`.
