# AGENTS.md — GTASDK.NET

SDK .NET para crear plugins/mods de GTA III, Vice City y San Andreas. Es un **wrapper en C# de plugin-sdk** (DK22Pac). Objetivo inmediato: **dejar Vice City completamente wrappado respecto a plugin-sdk**; III y SA van al final.

---

## 1. Mapa del repo (no pierdas tiempo explorando)

```
GTASDK.NET.sln
GTASDKNET/                 ← el SDK (net48, csproj VIEJO estilo MSBuild)
  Base/                    ← Memory, PluginsLoader, SourceCompiler, *Plugin, eventos, math
  ViceCity/                ← clases VC escritas a mano
  SanAndreas/  III/        ← casi vacíos (2 y 1 archivos) ← NO TOCAR AÚN
  Generated/ViceCity/      ← partial classes de offsets (CEntity, CPed, CVehicle, CPopulation)
  GTASDKNET.csproj
GTASDKLoader/              ← C++/CLI, DllMain → hilo → GTASDK.Main.Init (NO CAMBIAR sin motivo)
VCTest/  IIIExample/  SAExample/  VCVBExample/   ← plugins de ejemplo
VCVehicleSpawner/          ← mod de ejemplo: spawner de vehículos por nombre (F5/F6/F7)
VCTrainer/                 ← mod de ejemplo: trainer con HUD propio (F12/F4)
VCGameDemo/                ← mod de ejemplo mínimo: solo la fachada `Game` + `Settings` (F6)
docs/                      ← documentación (p.ej. docs/D3D8Overlay.md, docs/fachada-game.md, docs/build.md)
FINAL.md                   ← guía de verificación de fidelidad respecto a plugin-sdk
Directory.Build.props      ← propiedades comunes (net48, x86, C# 7.3, versión) y GameFolder
Directory.Build.targets    ← target `Deploy` de los mods del repo (único camino a la carpeta del juego)
pack.ps1                   ← empaqueta GTASDK.NET.VC y GTASDK.NET.VC.Templates en artifacts\
release.ps1                ← tests + paquetes + zip instalable (+ tag / borrador de release)
packaging/                 ← csproj de los paquetes; packaging/GTASDK.NET.VC/build/ = props/targets que viajan en el .nupkg
templates/gtasdk-vc-plugin/ ← plantilla `dotnet new gtasdk-vc-plugin` (fuente del paquete de plantillas)
GTASDKNET.Tests/           ← tests xUnit fuera del juego (net48, x86)
GTASDKNET.Smoke/           ← plugin de verificación en partida (GTASDK_SMOKE=1, F7)
tools/Generator/           ← genera GTASDKNET\Generated desde spec JSON (net8; fuera del .slnf)
.github/workflows/ci.yml   ← CI: build + tests + docs al día + Generated al día + paquetes
local.props                ← overrides de la máquina (gitignored, ver local.props.example)
```

**Flujo de arranque:** `GTASDKLoader.dll` (inyectado) → `GTASDK.Main.Init()` → `PluginsLoader` (lee `<carpeta>\*.net.dll`, `*.cs`, `*.vb`) → `PluginInit()` 1× por tipo base → ctor de cada plugin → hook de tick → evento `GameTicking`.

**Despliegue real (importante):**
- **Una sola variable**: `GameFolder` = `GTASDK_GAME_FOLDER` o `local.props` (raíz, gitignored). Es la **carpeta de plugins** (`<juego>\GTASDK.NET`), no la raíz del juego.
- `Build` **no** toca el juego; `Deploy` copia (`dotnet build -t:Deploy`). El runtime (`GTASDKNET.dll` + `EasyHook*` + `System.*`) se despliega una sola vez, desde `GTASDKNET`; cada plugin copia su `X.net.dll` y la copia recién compilada de `GTASDKNET.dll`.
- El juego carga `*.net.dll` (convención: **el plugin precompilado debe llamarse `X.net.dll`**), o fuentes `.cs`/`.vb` compiladas en caliente.

---

## 2. Compilar (obligatorio leer)

Los cinco proyectos gestionados (`GTASDKNET` + `VCTest`, `VCVehicleSpawner`, `VCTrainer`,
`VCTerritory`) son **SDK-style** (`Microsoft.NET.Sdk`): los `.cs` se incluyen solos, las
dependencias son `PackageReference` y no queda ninguna ruta de máquina en el repo.

```powershell
dotnet build GTASDK.NET.Managed.slnf              # SDK + 5 mods + tests + smoke (Debug)
dotnet build GTASDK.NET.Managed.slnf -c Release   # Release
dotnet build GTASDK.NET.Managed.slnf -t:Deploy    # compila y copia a GameFolder
.\pack.ps1                                        # paquetes NuGet en artifacts\ (Fase 2)
dotnet test GTASDKNET.Tests\GTASDKNET.Tests.csproj # tests fuera del juego (Fase 3)
dotnet run --project tools\Generator              # regenera GTASDKNET\Generated\ViceCity
dotnet run --project tools\Generator -- --check   # falla si Generated/ no está al día (CI)
.\release.ps1 -Version 1.2.0                       # tests + paquetes + zip (Fase 3)
```

- **`GTASDK.NET.Managed.slnf`** = la solución sin `GTASDKLoader` (C++/CLI). Es lo que se construye
  con `dotnet build`; el loader sigue necesitando MSBuild de VS (abajo).
- **Dos `Deploy` distintos, mismo contrato:** los mods **del repo** usan el de
  `Directory.Build.targets` (`GTASDKDeploy=true`); un mod **externo** que referencia el paquete
  `GTASDK.NET.VC` usa el de `packaging/GTASDK.NET.VC/build/GTASDK.NET.VC.targets`, que además
  fuerza `X.net.dll` y copia el runtime completo. No dupliques uno dentro del otro.
- **`pack.ps1`** compila `GTASDKNET` en Release con documentación XML y empaqueta
  `GTASDK.NET.VC` + `GTASDK.NET.VC.Templates`. La plantilla vive en `templates/gtasdk-vc-plugin/`
  y se prueba con `dotnet new install .\artifacts\...nupkg`.
- **`Deploy`** es el único camino a la carpeta del juego y **no** se ejecuta al compilar. Destino:
  `GameFolder` = variable de entorno **`GTASDK_GAME_FOLDER`** o `local.props` en la raíz (gitignored;
  copiar de `local.props.example`). Apunta a la **carpeta de plugins** (`<juego>\GTASDK.NET`).
  Sin ninguna de las dos, `Deploy` falla con un mensaje claro (no hay rutas cableadas).
- **El targeting pack de .NET Framework 4.8 SÍ está instalado** (lo trae VS 18), así que **NO hace
  falta `TargetFrameworkRootPath`**. *Sólo si en otra máquina falta el pack* (`MSB3644`): instalar el
  *Developer Pack* de .NET 4.8 o añadir el paquete `Microsoft.NETFramework.ReferenceAssemblies.net48`
  + `/p:TargetFrameworkRootPath=...\build\`.
- **Visual Studio**: si el MSBuild/IDE de VS no tiene el componente **.NET SDK**, no resuelve
  `Microsoft.NET.Sdk` (`MSB4236` / `No se ha podido resolver el SDK`) → usar **`dotnet build`**
  (o instalar ese componente desde el Instalador de VS). En esta máquina el `dotnet` del sistema sí
  lo resuelve; `msbuild` de VS necesita ese componente (o `MSBuildSDKsPath`, ver `docs/build.md`).
- Detalle de build, despliegue y problemas conocidos: **`docs/build.md`**.
- Versionado: `<Version>` vive en `Directory.Build.props` (`AssemblyVersion` se queda en
  `1.0.0.0` a propósito, contrato §5.6 del plan). Ver `MODERNIZATION AND FUTURE.md`.
- Para validar los ejemplos congelados de III/SA: `dotnet build IIIExample\IIIExample.csproj` y
  `dotnet build SAExample\SAExample.csproj` (siguen siendo old-style y no entran en el `.slnf`).

### Compilar el loader (`GTASDKLoader` → `GTASDKLoader.asi`)

```powershell
$MSB = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
& $MSB GTASDKLoader\GTASDKLoader.vcxproj /p:Configuration=Debug /p:Platform=Win32 `
  /p:PlatformToolset=v145 /p:WindowsTargetPlatformVersion=10.0.26100.0 `
  /p:OutDir="$env:TEMP\opencode\loader\" /v:minimal /nologo
```

- El vcxproj trae `PlatformToolset=v141` y SDK `10.0.17763.0`, **ninguno de los dos instalados** → hay que pasarlos a mano (sólo hay `v145` y `10.0.26100.0`). `OutDir` también, porque el del proyecto es `D:\GTAVC\` y D: no existe (aviso MSB8029 benigno).
- `/clr` necesita `mscoree.lib` → **no generarlo ni fakearlo**: está en `C:\Program Files (x86)\Windows Kits\NETFXSDK\4.8\Lib\um\x86\mscoree.lib` (exporta `__CorDllMain@12`, exactamente lo que pide el CRT). El vcxproj lo referencia con la propiedad `NetFxSdkUm` (override: `/p:NetFxSdkUm=<dir>`).
- Verificación: `dumpbin /imports GTASDKLoader.asi` → `mscoree.dll … _CorDllMain` **por nombre** (hint 76 = el export real de `SysWOW64\mscoree.dll`), así que resuelve en runtime.

**✅ Los csproj son SDK-style: al añadir un `.cs` bajo `GTASDKNET\` (o el mod) se compila solo.**
Ya no hay que registrar `<Compile Include="..." />` a mano (era el trámite que quitó la Fase 1).

### Instalar en el juego (VC)

El juego ya trae **Ultimate ASI Loader** (`vorbisFile.dll`, busca `*.asi` en la raíz), así que el loader va como `.asi` en la raíz. `GTASDKLoader.asi` hace `Assembly.LoadFrom("GTASDK.NET\GTASDKNET.dll")` **relativo al directorio de trabajo**, y `Main.Init` toma esa misma carpeta como carpeta de plugins → todo va junto:

```
C:\Program Files (x86)\Grand Theft Auto Vice City\
├── GTASDKLoader.asi                    ← desde %TEMP%\opencode\loader\ (o OutDir del build)
└── GTASDK.NET\
    ├── GTASDKNET.dll                   ← GTASDKNET\bin\Debug\
    ├── VCTest.net.dll                  ← VCTest\bin\Debug\  (TODO .net.dll de aquí se carga)
    ├── EasyHook.dll, EasyHook32.dll, EasyLoad32.dll
    └── System.{Buffers,Collections.Immutable,Memory,Numerics.Vectors,Runtime.CompilerServices.Unsafe}.dll
```

- Hay que **lanzar `gta-vc.exe` desde su carpeta** (doble clic): si el CWD no contiene `gta-vc.exe`, `Managed()` deja la ruta vacía y el arranque revienta.
- Verificación: `Main.Init` imprime `[GTASDK.NET] VC 10en | <ruta> | hooks: N | plugins: 1` + `loaded VCTest.VCTest`. **`hooks: 0` = `GameEvents` no enganchó** (build distinto de 1.0 EN) y los eventos no se dispararán.
- Errores de arranque/carga van a la misma consola vía `PluginEventsManager.Report`.
- **La consola la abre `Main.Init` (`EnsureConsole`) al principio, antes de cualquier escritura**, no el plugin: .NET cachea `Console.Out` en su primer uso con el handle vigente, así que un solo mensaje escrito mientras aún no hay consola (p.ej. el "events not installed" de `GameEvents.Install`, que corre antes de construir los plugins) deja **toda** la salida — banner incluido — pegada a un handle muerto, y sigue vacía aunque un plugin llame a `AllocConsole()` después (bug real: consola vacía en partida).
- Traza de arranque a fichero: `%TEMP%\GTASDK.NET.startup.log` (se borra en cada arranque) → dice si `Init` corrió y hasta dónde. **Si la consola sale vacía, mirar ese fichero**: no existe = `Init` no corrió (loader/CWD); existe = ahí está el fallo.

### Diagnóstico y bisección (`Base/Diagnostics.cs`, Fase 0)

- **Log a fichero**: `<carpeta plugins>\logs\gtasdk-<fecha>.log` (uno por sesión, se conservan los 10 últimos). Niveles `Trace/Debug/Info/Warn/Error`. `AutoFlush` en cada línea → sobrevive a un AV. `Diagnostics.Info/Warn/Error/Debug/Trace`; `Error` además **vuelca los breadcrumbs**.
- **Breadcrumbs** (`Diagnostics.Breadcrumb("X: PlaceMarker")`): ring buffer de 200 en memoria, se vuelcan al log en `Error`/crash. Regla 13: **marcar ANTES** de toda llamada nativa que pueda AVAR; una AV no la captura `try/catch` en .NET 4, así que el breadcrumb es la única prueba.
- **Minidump**: `AddVectoredExceptionHandler` + `dbghelp!MiniDumpWriteDump` (sin tocar el loader) → `logs\crash-<fecha>\{dump.dmp, session.log, context.txt}`. **Trampa resuelta**: el `ExceptionParam` de `MiniDumpWriteDump` es **`MINIDUMP_EXCEPTION_INFORMATION`** (ThreadId + `EXCEPTION_POINTERS*` + `ClientPointers=0`), **no** un `EXCEPTION_POINTERS`; pasar el struct equivocado da `FALSE` + `ERROR_PARTIAL_COPY` (299) y un `dump.dmp` de 0 bytes. Además el volcado se hace **en un hilo auxiliar** con espera acotada (20 s): en el hilo del VEH dbghelp falla.
- **Interruptores** (leídos una vez en `Diagnostics.Init`, todos opcionales): `GTASDK_LOG=0`, `GTASDK_LOGLEVEL`, `GTASDK_LOGDIR`, `GTASDK_CONSOLE=0`, `GTASDK_SAFEMODE=1` (ni hooks ni plugins), `GTASDK_DISABLE=Id1,Id2`, `GTASDK_MINIDUMP=0`, `GTASDK_ALLOWPATCHEDEXE=1`, `GTASDK_D3D8_OVERLAY` (el overlay D3D8 está **desactivado por defecto**; `=1`/`on`/`true` o el marcador `d3d8_overlay.on` lo activan).
- **Puerta del fingerprint** (plan §2.4): si `GameInfo.Version == ViceCity10en` pero `!IsFingerprintExact` → **no instala hooks ni carga plugins** y lo dice en el log. Un `.exe` parcheado (no-CD/widescreen) conserva las direcciones: se permite con `GTASDK_ALLOWPATCHEDEXE=1` (aviso explícito). Otra build: nunca.
- **Manifiesto**: `PluginInfo` acepta `Id`, `Name`, `Game`, `MinSdk`, `Description` (todos opcionales; `[PluginInfo(Author, Version)]` sigue valiendo). Las reglas viven en `PluginManifest.GetSkipReason(type, game, out reason)` (público y testeado); `PluginsLoader` **avisa siempre** de lo que omite, nunca en silencio.
- `PluginInfoAttribute` **no** puede tener el mismo nombre que un tipo delegado/campo en el mismo ámbito (`CS0102`).
- Tests fuera del juego: `%TEMP%\opencode\phase0\Phase0Test.cs` (45 checks: log/niveles/rotación, breadcrumbs, dedupe, manifiesto, `Main.Init` en safemode, dump real forzando un AV). Se compila con Roslyn csc `/platform:x86` **copiando todos los `.dll` de `bin\Debug`** junto al `.exe` (si no, `FileNotFoundException`).
- Doc para el modder: `docs/reportar-bug.md` (qué adjuntar, cómo subir el nivel de log, cómo bisectar).
- Plugin de prueba del diagnóstico: `tools/CrashTest/` (`CrashTest.net.dll`). `Ctrl+F6` en partida fuerza una AV nativa; `CRASHTEST_AUTO=0` la fuerza desde el constructor (sin cargar partida, porque `GameTicking` **no corre en el menú**). Verificado en partida: `0xC0000005` → `logs\crash-*\` con `dump.dmp` real (~366 KB), `context.txt` con breadcrumbs y `session.log`.

---

## 3. Convenciones para escribir código aquí

- **Clases por juego**: `namespace GTASDK.ViceCity` / `.III` / `.SanAndreas`. Raíz `GTASDK` (`Memory`, `Scripting`, `Main`, atributos).
- **Entidades = `partial class` con `public int BaseAddress`** + ctor `(IntPtr)`. Dos mitades:
  - `ViceCity/CPed.fields.cs` (mano) y `Generated/ViceCity/CPed.Fields.cs` (offsets) → **el generado usa `// Nombre at offset 0xNN`, const `_Size`, y `MethodImpl(AggressiveInlining)` en cada getter/setter**. Respeta ese patrón exacto.
  - **`Generated/` no se edita a mano**: el tipo vive en `tools/Generator/spec/<Tipo>.json` y se regenera con `dotnet run --project tools\Generator`; la CI ejecuta `-- --check` y falla si hay diff. Formato del spec en `tools/Generator/README.md`.
  - Métodos nativos: `[UnmanagedFunctionPointer(CallingConvention.ThisCall)] delegate void X(IntPtr _this, ...)` y llamar con `Memory.CallFunction<...>(0xADDRESS)((IntPtr)BaseAddress, args)`. `Cdecl` cuando no hay `this`.
- **Eventos**: cada base de juego tiene `public static event GameTickingHanlder GameTicking;` y se suscribe `GameTicking += MiTick;` en el ctor del plugin.
- **Lanzar eventos**: SIEMPRE `PluginEventsManager.SafeInvoke(GameTicking)` (nunca `?.Invoke()`): aísla excepciones por suscriptor.
- **Hooks**: `Memory.HookEx(addr, delegado)` y llamar al original con `handle.GetOriginal<T>()()`. `Memory.Hook()` (legacy) no da acceso al original.
- **Atributos de plugin**: `[PluginInfo(Author=..., Version=...)]`, `[PluginOptions(OwnThread = false)]` (hoy honrado: sin atributo = hilo propio).
- Ctor del plugin: `(string[] cmdLine)` o sin parámetros.

---

## 4. Reglas duras (evita re-descubrir bugs)

1. **Nunca llames a la dirección que acabas de enganchar** dentro del handler → recursión infinita (le pasó a `SAPlugin`). Usa el trampolín de `HookEx`.
2. **`PluginInit()` debe correr 1× por tipo base**, no por clase de plugin (si no, hooks duplicados y eventos N× por frame). Ya está protegido con `HashSet` + lock; no lo rompas.
3. **No uses `Span<T>`/`Memory<T>` en caminos críticos**: el proceso del juego no tiene `gta-vc.exe.config` con binding redirect y `System.Runtime.CompilerServices.Unsafe` falla con `FileLoadException`. `Memory.ZeroMemory` ya se reescribió sin Span por eso.
4. **Hooks = objetos vivos**: EasyHook desinstala desde su finalizer si nadie referencia el `LocalHook`. `Memory.Hook` retiene en `RetainedHooks`; los tuyos guárdalos en un campo estático.
5. **Direcciones hardcodeadas = VC 1.0 EN**. Si no coincide el build, el juego crashea. Ver Fase A.
6. `Scripting`/`Command.Call` debe correr **en el hilo del juego** (dentro de `GameTicking`), no en hilos propios. Buffers estáticos y con lock.
7. Los argumentos de script soportados: `int, uint, short, ushort, byte, sbyte, bool, float, double, Enum`. Otros lanzan `NotSupportedException` (antes se ignoraban en silencio).
8. `SourceCompiler` compila las fuentes `.cs` en caliente con **Roslyn fuera de proceso** (Visual Studio/MSBuild o el .NET SDK; override `GTASDK_CSC`), así que admiten C# moderno. Sin toolchain cae al `csc.exe` del Framework (**C# 5**) y lo avisa; el log dice cuál se usó (`in-memory C# compiler: …`). VB sigue con `VBCodeProvider`. Un plugin precompilado `X.net.dll` puede usar C# moderno siempre.
9. No modifiques `GTASDKLoader/` salvo que el arranque se rompa: es lo único que arranca el SDK. (Único cambio hecho hasta hoy: apuntar `mscoree.lib` al del NETFXSDK 4.8 para que linkue `/clr` — ver §2; sin la librería oficial el `.asi` no se construye.)
10. **Ojo con las funciones del juego que GUARDAN el puntero al texto** (no lo copian) y lo leen más tarde (típicamente al renderizar). Pasarles un `string` de .NET crashea: el marshaler crea un buffer temporal que se libera al volver de la llamada, dejando un puntero colgante (cuelgue real en `CMessages::AddBigMessage`). Caso confirmado (VC 1.0 EN): `CMessages::AddBigMessage` 0x584050 hace `mov [edx+861010h], ebx` con `ebx` = puntero recibido. Solución: pasar un `IntPtr` a un buffer nativo persistente (`Marshal.AllocHGlobal`/`Memory.Allocate`) e implementar el delegado con `IntPtr` en vez de `string`. (Los opcodes de script como `PRINT_NOW` sí copian, por eso `Scripting` funciona con `ScriptString`.) **`CMessages` ya lo hace solo**: todos sus métodos públicos copian el texto a un anillo de buffers nativos persistentes (`PinMessage`, 32×2048 `wchar_t`, ~128 KB; más 4×8192 para las utilidades que escriben) y usan delegados con `IntPtr`; los delegados antiguos con `string` se eliminaron.
11. **Al crear entidades, usa la CLASE correcta para el modelo.** `CVehicle`, `CPed`, etc. tienen subclases con layouts y vtables distintos (`CAutomobile`/`CBike`/`CBoat`/`CHeli`/`CPlane`/`CTrain`). Usa la fábrica `CVehicle.Create(modelIndex, createdBy)`, que despacha **por el tipo del `.ide` (`eVehicleType`, tabla de clases 0x6DB7C4)**: `bike → CBike`, `boat → CBoat`, `heli → CHeli`, `plane → CPlane`, `train → CTrain`, `car → CAutomobile`. **No imites el handler `CREATE_CAR` (0x44A1F3)**: sólo distingue barco y moto y crea `CAutomobile` para todo lo demás, lo que **revienta** con los modelos `plane` (crear `CAutomobile` con `deaddodo` #181 hace AV 0xC0000005 ya en el ctor — verificado en partida). El juego crea los aviones como `CPlane` (0x5B1DEF con `deaddodo`) y los helicópteros ambientales como `CHeli` (0x5ACB3E con `chopper`); una moto como `CAutomobile` acaba en `CMatrix::Attach` (0x4DFB00) con puntero nulo. Ojo: el tipo del `.ide` **no** decide si vuela — `maverick`/`hunter`/`sparrow` están declarados `car` y son `CAutomobile`; lo que los hace volar son los bits 16-19 de `tHandlingData::uFlags`, que se consultan con `CVehicle.GetVehicleAppearance` (0x5BAA80). `CTrain` no se usa en VC (no hay modelos de tren).
12. **Una fase NO se cierra sólo con el smoke test: se cierra EN PARTIDA.** El `PhaseATest` valida instalación de hooks, direcciones, interruptores e aislamiento, pero **no crea entidades ni llama al juego de verdad**, así que jamás detectará un layout/vtable erróneo (fue justo lo que dejó pasar el crash de las motos en la Fase E: se probó sólo con coches). Regla: antes de dar una fase por cerrada, ejecutar en `gta-vc.exe` un caso que **ejerza la ruta nueva end-to-end**. Si la fase añade una jerarquía de clases, el test debe **crear/usar un ejemplar de CADA subtipo** (no basta con el más común). "Compila" ≠ "funciona".
13. **Una violación de acceso nativa (AV/0xC0000005) NO la captura `try/catch` en .NET 4.** Es una *corrupted state exception*: el runtime la deja escapar aunque `PluginEventsManager.SafeInvoke` envuelva al suscriptor (se ve como excepción gestionada `e0434352` y diálogo "Unhandled Exception"). Consecuencia: **no se puede "probar a ver si peta"** una función del juego que pueda desreferenciar un puntero null; hay que **comprobar los punteros antes de llamarla**. Caso real: `CColModel::GetLinkPtr` (0x416A70) desreferencia `m_pTrianglePlanes` (0x48) y revienta con null (modelo de jugador sin triángulos). Regla: en los tests en partida, empezar por lecturas y **guardar todo `call` detrás de una comprobación de puntero canónica**; documentar en el wrapper las funciones que pueden AVAR.
14. **Un `bool` de retorno nativo NO se lee como 1 byte: .NET lo marshalea como `BOOL` de 4 bytes.** El compilador C++ sólo pone `AL` (`mov al,1` / `xor al,al`), así que si `EAX[31:8]` trae basura el valor sale `true` **siempre** (bug real: `CTheZones::PointLiesWithinZone` devolvía `True` con el jugador fuera de la caja). **Todos** los delegados nativos que devuelven `bool` deben llevar `[return: MarshalAs(UnmanagedType.U1)]` (verificado con un experimento: `EAX=0x12340000` → `bool`=True, `bool[U1]`=False). Ya aplicado a todos los `delegate bool` del SDK; si añades uno nuevo, acuérdate. (Alternativa: devolver `byte` y comparar `!= 0`.)

---

## 5. Estado real de la cobertura VC vs plugin-sdk

**Existe hoy (VC):** `CEntity`, `CPlaceable`, `CPhysical`, `CPed`, `CCivilianPed`, `CVehicle` (+ `CVehicle.Create`, que despacha por `eVehicleType` / tabla 0x6DB7C4, y `GetVehicleAppearance`), `CAutomobile`, `CBike`, `CBoat`, `CHeli`, `CPlane`, `CTrain`, `CWorld`, `CStreaming`, `CStreamingInfo`, `CRunningScript`, `CMessages`, `CHud`, `CWeather`, `CGame`, `CMatrix`, `CPopulation`, `Scripting` (+ enum `ScriptCommands`), `CVector/CVector2D/CRect`.
Además (Fases C/E): `CPad`/`CControllerState`/`CKeyboardState`, `CTimer`, `CCamera`/`CCam`, `CPlayerPed`/`CPlayerInfo`, `CWeapon`/`CWeaponInfo`, `CObject`, `CWanted`, `CPedStats`, `CPedType`, `CPedPlacement`, `CCarCtrl`, `CRenderer`, `CModelInfo`/`CVehicleModelInfo`/`CBaseModelInfo` (+ `CSimpleModelInfo`/`CClumpModelInfo`/`CTimeModelInfo`/`CWeaponModelInfo`/`CPedModelInfo`), `CTxdStore`/`TxdDef`, `CVisibilityPlugins`, y (Bloque 4) `CColModel`/`CColPoint`/`CColSphere`/`CColBox`/`CColLine`/`CSphere`/`CBox`, `CPathFind`/`CPathNode`/`CNodeAddress`/`CCarPathLinkAddress`, `CRadar`/`tRadarTrace` (+ enums `eBlip*`), `CTheZones`/`CZone`/`CZoneInfo`, `CScene`, y (Bloque 5) `CRGBA`, `CText` (+ `CKeyEntry`/`CKeyArray`/`CData`), `CFont` (+ `CFontDetails`/`CFontRenderState`), `CSprite2d`, `CScreen`, `CMenuManager`, y (Bloque 6) `CFire`/`CFireManager`, `CProjectileInfo`, `CAnimManager`/`CAnimBlock`/`CAnimBlendAssociation`, `cDMAudio`/`cAudioManager`/`cAudioScriptObject`, y (Bloque 7) `CPools`/`CPool`, `CPtrNode`/`CPtrList`/`CEntryInfoNode`/`CEntryInfoList`, `CGeneral`/`CQuaternion`/`CSprite`, `CClock`, `CStats`, y (Bloque 8) `CAutoPilot`, `CWheel`, `CDoor`, `tTransmissionGear`, `cTransmission`, `CCarGenerator`, `CCarAI`, `CTrafficLights` (+ enums `eCarMission`/`eCarTempAction`/`eCarDrivingStyle`), y (Bloque 9) `CPickup`/`tPickupMessage`/`CPickups`, `CGangs`, `CDamageManager` (+ enums `eDamageState`/`tComponent`/`tComponentGroup`/`eWheels`/`ePanels`/`eDoors`/`eLights`), `CBulletInfo`, `CShotInfo`, `CCoronas`, `CPointLight`/`CPointLights`, y (Bloque 10) `cHandlingDataMgr`, `tHandlingData`, `tBikeHandlingData`, `tBoatHandlingData`, `tFlyingHandlingData` (+ enum `eVehicleLightsSize`), y (Bloque 11) `AnimBlendFrameData`, `AnimAssociationData`, `CAnimationStyleDescriptor`, `CAnimBlendAssocGroup`, `CAnimBlendClumpData`, `CCutsceneMgr`, `CCutsceneObject`, y (Bloque 12) `CFileMgr`, `CFileLoader`, `CIniFile`, `CDirectory`, `C_PcSave`, `GenericGameStorage`, `CStore<T>` (+ enums `eSaveSlot`/`eSaveStatus`), y (Bloque 13) `C3dMarker`/`C3dMarkers`, `CBulletTrace`/`CBulletTraces`, `CMotionBlurStreaks`/`CRegisteredMotionBlurStreak`, `CShinyTexts`/`CRegisteredShinyText`, `CWeaponEffects`, `CWaterCannon`/`CWaterCannons`, `CStinger`, `CClouds`, `CTimeCycle`, y (Bloque 14) `CPedAttractor`/`CPedAttractorManager` (+ subclases `CPedAtmAttractor`/`CPedSeatAttractor`/`CPedStopAttractor`/`CPedPizzaAttractor`/`CPedShelterAttractor`/`CPedIceCreamVanAttractor`), `CPedIK` (+ `LimbOrientation`/`LimbMovementInfo`), y (Bloque 15) `CBuilding`, `CDummy`/`CDummyObject`, `CCopPed` (+ enum `eCopType`), `CEmergencyPed`, `CPlayerSkin`/`CPlayerSkinData`, `CGameLogic`, `CRubbish`/`COneSheet`, `CEscalators`, `CCrane`, `CCranes`, `CStoredCollPoly`, y (Bloque 16) `CSector`, `CRouteNode`, `COcclusion`/`COccluder`/`CActiveOccluder`/`ActiveOccluderLine`, `CTreadable`, `cBuoyancy`, `CWindModifiers`/`CWindModifier`, `CLink<T>`/`CLinkList<T>`, `CProjectile`, y (Bloque 17) `CControllerConfigManager` (+ `e_ControllerAction`/`eControllerType`/`CControllerKey`/`CControllerAction`), `CMouseControllerState`, `CMousePointerStateHelper`, `CRestart`, `CReplay`, `CMovie`, `CPhone`/`CPhoneInfo`, `COnscreenTimer`/`COnscreenTimerEntry`/`COnscreenCounterEntry`, `CCurrentVehicle`, `CUserDisplay`, `CDarkel`, `CSceneEdit`, `cSampleManager`/`tSample`, y (Bloque 18) `CParticle` (+ enum `tParticleType`), `tParticleSystemData` (+ enum `eParticleSystemDataFlags`), `cParticleSystemMgr`, `CDraw`, `CShadowCamera`, `CCutsceneShadow` (+ enum `eShadowCameraType`/`RwSphere`), `CBrightLights`/`CBrightLight`, `CPager`, `NodeName`, `Common`, `tCamPathSplines`, `tQueuedMode`, `RwObjectNameIdAssocation` (+ enum `DRAW_FADE_STATE`).

**`CMessages` (cobertura completa y segura).** Implementa los 23 métodos de `CMessages.cpp` de plugin-sdk VC: `AddBigMessage`/`AddBigMessageQ`/`AddBigMessageWithNumber`, `AddMessage`/`AddMessageJumpQ`/`AddMessageWithNumber`/`AddMessageJumpQWithNumber`/`AddMessageJumpQWithString`, `AddToPreviousBriefArray`, `ClearAllMessagesDisplayedByGame`/`ClearMessages`/`ClearSmallMessagesOnly`/`ClearThisBigPrint`/`ClearThisPrint`, `Display`/`Init`/`Process`, `InsertNumberInString`/`InsertStringInString`/`InsertPlayerControlKeysInString`, `WideStringCompare`/`WideStringCopy`/`GetWideStringLength`. **Regla 10 resuelta dentro del wrapper**: cada método copia el texto a un anillo de buffers nativos persistentes con `PinMessage` (32×2048 `wchar_t`; 4×8192 aparte para los que escriben, porque la inserción alarga el texto) y usa delegados con `IntPtr`. `InsertStringInString` recibe un buffer **escribible** (el viejo le pasaba un `string`). `WideStringCompare` apuntaba a `0x583AF0` (`InsertStringInString`) y no devolvía nada: corregido a **0x5848D0** con `[return: MarshalAs(U1)]`. Los delegados públicos que recibían `string` se retiraron: eran la trampa. **Ojo con las longitudes**: en `WideStringCopy` (0x584940) el tercer argumento es el **tamaño del buffer destino**, no el número de caracteres (copia como mucho `length-1` y pone el NUL en `[length-1]`; los call-sites del juego pasan la capacidad, p.ej. `push 100h`); en `WideStringCompare` (0x5848D0) es el **número de caracteres a comparar**. Verificado en partida por el smoke (`F7`): los métodos nativos guardan exactamente el puntero de nuestro buffer (grande en `0x861010 + style*0xB0`, pequeño en `0x9458D0 + slot*0x2C`).

**No existe (prioridad para "VC = plugin-sdk"):**
1. **Todos los bloques de la Fase E (1–18) están implementados**: los 199 headers `.h` de `plugin_vc\game_vc\` tienen wrapper, salvo los que se listan abajo (que **no** tienen ground truth en plugin-sdk VC) y `CGarage` (vacía). Falta únicamente la validación en partida del Bloque 18.
2. `CPauseMenu` (no existe en plugin-sdk VC).
3. No existen en plugin-sdk VC (sin ground truth de direcciones): `CCheat`, `CExplosion`, `CCollision`, `CGarage` (clase VACÍA), `CPedIntelligence`/`CTask*`/`CEventHandler`/`CReferences` (en VC están embebidos en `CPed`).
4. `CStreaming` y `CWorld` ya están completos (ver Fase E, apartado final).

**Infra que falta:** catálogo de eventos de plugin-sdk (`Draw`, `ProcessScripts`, `InitGame`, `ExitGame`, `Keyboard`, `Wasted/Busted`, `VehicleRender`…) — `PluginEventsManager` solo tiene `SafeInvoke`; tablas de offsets por versión; generador de `Generated/` (no está en el repo); tests en el repo; logging a archivo; hot-reload.

---

## 6. Tareas

### Fase A — Direcciones multi-versiones *(bloquea todo lo demás)*
- [x] `GameInfo`: detectar juego + build (III/VC/SA, 10en/11en/Steam) por checksum/bytes, no por un solo byte como `GameVersion`.
      Hecho: nombre del exe → juego; sonda `RVA 0x267BED` (byte leído del **archivo**, nunca de la memoria del proceso) → build de VC; fingerprint (tamaño 3.088.896 + PE CheckSum `0x2F4042`) como confirmación (`IsFingerprintExact`). **III y SA solo a nivel de juego: faltan sus probes.** `GameInfo.DetectFrom(ruta)` permite detectar builds fuera del proceso (tests/tools).
- [x] Base de datos de offsets por build (JSON embebido) con acceso por símbolo: `Addr.Get("CPed::FindPlayerPed")`.
      Hecho: `GTASDKNET/Base/offsets.json` (recurso embebido, admite comentarios `//`), parser propio de 2 niveles sin dependencias externas (evita binding failures dentro del juego). Tabla `ViceCity10en` con 72 símbolos. API: `Addr.Get/TryGet/GetOrDefault/Current/ActiveTable`; la tabla se elige por `GameInfo.Version` con fallback al default del juego.
- [ ] Migrar **todas** las direcciones hardcoded de `ViceCity/`, `Generated/`, `*Plugin.cs` y `Scripting` (p.ej. `ScriptSpace 0x821280`, `ProcessOneCommand 0x44FBE0`, tick `0x405FA0`).
      **Decisión: descartado por ahora** — el SDK usará solo `gta-vc.exe` 1.0 EN, así que las direcciones se quedan hardcodeadas. `Addr.Get` queda listo para cuando se reabra esta tarea.
- [ ] `SignatureScanner` (AOB con `?`) como fallback de builds desconocidos.

### Fase B — Eventos de plugin-sdk
- [x] Catálogo en `PluginEventsManager` (o `GameEvents`): `InitGame`, `GameTick` (ya existe), `Draw`/`DrawAfterFade`, `ProcessScripts`, `MissionStart/End`, `Wasted/Busted`, `Keyboard(key, up)`, `PreReset/PostReset` (D3D), `ExitGame` (liberar hooks).
      Hecho: `GTASDKNET/Base/GameEvents.cs` (clase estática `GameEvents`), instalado por `Main.Init` **solo si** `GameInfo` dice VC 1.0 EN.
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
      | `MissionStart`/`MissionEnd` | llamada (no gancho) a `CTheScripts::IsPlayerOnAMission` 0x44FE30 | transiciones por frame |
      | `Wasted`/`Busted` | sondeo de `CWorld::Players[0].m_nPlayerState` (0x94AD28+0xCC, byte) | transiciones 0→1 / 0→2 |
      | `Keyboard(key, up)` | sondeo de `GetAsyncKeyState` (1×/frame) | solo transiciones, sin repeats; además `IsKeyDown`/`IsKeyJustPressed`/`IsKeyJustReleased` |
      `GameTick` sigue en `VCPlugin`, pero se eleva con `GameEvents.RaiseEvent` para que respete los mismos interruptores.
      Seguridad: cada gancho ata su original **antes** de activarse (`Memory.HookEx(addr, handler, beforeActivate)`), y antes de enganchar se leen los bytes esperados de esa función **del fichero** (`GameInfo.TryReadImageBytes`) y se rechaza el gancho si no coinciden.
      Pendiente de esta fase: `PreReset`/`PostReset` (los call-sites D3D 0x65CE83/0x65CDFB apuntan a rutinas sin prologue verificado; falta identificarlas) y probar todo en partida.
- [x] Desuscripción/limpieza y des/habilitar plugin en caliente.
      Hecho: `-=` normal de C#; `GameEvents.Enabled` (interruptor maestro), `GameEvents.SetPluginEnabled("Tipo.Plugin", false)` (omite a los suscriptores de ese tipo sin desuscribir; funciona con lambdas porque sube al tipo externo), `GameEvents.Uninstall()` (desengancha; nunca llamarse a sí mismo desde un handler).
- Smoke test: `%TEMP%\opencode\phasea\PhaseATest.cs` → **85/85** (instalación guardada fuera del juego, idempotencia, verificación de las 10 direcciones contra el fichero, interruptores, aislamiento de excepciones, teclado con transiciones reales + 26 checks de Fase C: tamaños/layout de `CControllerState`/`CPad`/`CKeyboardState`, `IsKeyDown` contra un buffer falso en las tres zonas del teclado, round-trip de campos de `CPad`). Se compila con Roslyn csc y `/platform:x86` contra `GTASDKNET\bin\Debug\GTASDKNET.dll`.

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

### 📋 Fase D — Detalles técnicos validados en partida (commit 5a9ea92)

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

### Fase E — Clases plugin-sdk para VC *(el grueso del trabajo)*
- [x] Bloque 1: `CTimer`, `CCamera`/`CCam`, `CPlayerPed`/`CPlayerInfo`, `CWeapon`/`CWeaponInfo`, `CObject` (+ `CWanted`). (`CPad` ya está, hecho en la Fase C.)
      **Validado en partida** (tecla **F9**): CTimer (`frame`, `dt=1.6667`, `ts=1.0`), CCamera/CCam (`mode=4` FOLLOW_PED, `fov=70`, `dist=3.70`), CPlayerPed/CPlayerInfo (`state=PLAYING`, `maxHealth=100`), CWanted, CWeaponInfo(PYTHON) (`range=30`, `damage=135`), CObject. Sin crash.
      Offsets y direcciones tomados **directamente del plugin-sdk local** (`<ruta al repo de plugin-sdk>\plugin-sdk\plugin_vc\game_vc\*.h/.cpp`), no inventados:
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CTimer` | Estático. Globals: `TimeInMilliseconds` 0x974B2C, `TimeScale` 0x97F264, `FrameCounter` 0xA0D898, `UserPause` 0xA10B36, `CodePause` 0xA10B76. Métodos: `Update` 0x4D0F30, `Initialise` 0x4D1300, `Suspend` 0x4D0ED0, `Resume` 0x4D0E50 |
      | `CCamera`/`CCam` | `TheCamera` @ **0x7E4688**. `m_asCams` @ +0x188 (3×`CCam.Size` 0x1CC). `m_nActiveCam` +0x76, `m_bWideScreenOn` +0x6D, `m_bFading` +0x86B. Métodos: `Process` 0x46C58C, `Fade` 0x46FBCB, `CamShake` 0x46FF21, `SetMotionBlur` 0x46BA00 |
      | `CPlayerPed` (extiende `CPed`, tam. **0x6D8**) | `SetWantedLevel` 0x532090, `SetWantedLevelNoDrop` 0x532070, `GetWantedLevel` 0x599B20, `ClearAdrenaline` 0x531CC0, `ClearWeaponTarget` 0x533B30, `MakeChangesForNewWeapon` 0x534450/0x534580, `GetPlayerInfoForThisPlayerPed` 0x531D40 |
      | `CPlayerInfo` (tam. **0x170**) | Array `CWorld::Players` @ **0x94AD28**. `m_pPed` +0x0, `m_nMoney` +0xA0, `m_nPlayerState` +0xCC (byte), `m_szSkinName` +0x14C |
      | `CWeapon` (tam. **0x18**) | `IsTypeMelee` 0x5C9B90, `IsType2Handed` 0x5C9B50, `HasWeaponAmmoToBeUsed` 0x5C8AB0, `Reload` 0x5CA3C0. Enum `eWeaponType` 0..47 (VC) |
      | `CWeaponInfo` (tam. **0x64**) | Array `aWeaponInfo[37]` (puntero en **0x782A14**). `GetWeaponInfo` 0x5D5710, `LoadWeaponData` 0x5D5250 |
      | `CObject` (extiende `CPhysical`, tam. **0x194**) | `Init` 0x4E3E50, `CanBeDeleted` 0x4E3E20, `ObjectDamage` 0x4E0990, `RefModelInfo` 0x4E0970, `DeleteAllMissionObjects` 0x4E0820. `nNoTempObjects` @ 0xA10A64 |
      | `CWanted` (tam. **0x210**) | `m_nWantedLevel` +0x20, `m_nChaosLevel` +0x0 |
      **Gotcha de compilación**: el `csproj` viejo exige registrar cada `.cs` a mano; además, si el **tipo delegado** y el **campo `static readonly`** comparten nombre sale `CS0102` → usar sufijo distinto (p. ej. delegado `_VoidFn`, campo `_Init`).
- [x] Bloque 2 (VC): `CPedStats`, `CPedType`, `CPedPlacement`, `CCarCtrl` + `CPopulation` (ya estaba generado).
      Hecho y compilado; pendiente de probar en partida (tecla **F10**). Offsets/direcciones desde plugin-sdk VC:
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CPedStats` (tam. **0x34**) | array `ms_apPedStats[40]` (ptr en **0x938828**); `Initialise` 0x530260, `LoadPedStats` 0x530020, `GetPedStatType` 0x52FFC0. Enum `ePersonalityType` 0..39 |
      | `CPedType` (tam. **0x20**) | array `ms_apPedType[23]` (ptr en **0xA0DA64**); `Initialise` 0x530F00, `LoadPedData` 0x530B90, `FindPedType` 0x530860, `FindPedFlag` 0x530480 |
      | `CPedPlacement` | `FindZCoorForPed` 0x52FA60, `IsPositionClearForPed` 0x52FBD0, `IsPositionClearOfCars` 0x52FBA0 |
      | `CCarCtrl` | estático; `Init` 0x4293D0, `GenerateRandomCars` 0x4292A0, `ChoosePoliceCarModel` 0x426850, `ChooseCarModel` 0x426AA0, `AddToVehicleArray` 0x426820 (+~35 más) |
      **Gotcha de punteros**: plugin-sdk declara los arrays globales como `T* (&C::arr)[N] = *(T* (*)[N])*(int*)0xADDR`, lo que *sugiere* doble indirección, pero el binario los indexa **directamente**: `mov dword ptr [ecx*4 + 0xADDR], eax`. Para `ms_apPedStats[40]` @ 0x938828 y `ms_apPedType[23]` @ 0xA0DA64 el acceso correcto es `Memory.ReadInt32(ADDR + i*4)`. (Verificado en `vc.disasm`: `CPedStats::Initialise` 0x530260 y `CPedType::Initialise` 0x530F00.) Las globales escalares de `CPopulation` también son directas (p.ej. `PedDensityMultiplier` 0x694DC0 se inicializa a `1.0f`=`3F800000` en `CGame::Initialise` 0x451578).
      **Nota**: `CPedIntelligence`, `CTask`/`CTaskManager`, `CEventHandler`, `CReferences` **no existen en plugin-sdk VC** (son abstracciones de SA). En VC el equivalente está embebido en `CPed`. Por eso el Bloque 2 de VC se limita a stats/tipos/población/tráfico.
- [x] Bloque 3: `CRenderer`, `CModelInfo`/`CVehicleModelInfo`, `CTxdStore`, `CVisibilityPlugins`.
      **Validado en partida** (tecla **F11**): count=6500, `model[0]='player'` PED, `model[7]='male01'` PED, `IsVehicleModel(232)=True` (`GetVehicleModelType(232)=VEHICLE_AUTOMOBILE`), `CVehicleModelInfo(232).gameName='HOTRINA'` wheelSize=0.82, `GetModelInfo('landstal')=id 130`, stores clump=5/ped=127/simple=3808/time=342/vehicle=107/weapon=37, `CTxdStore.FindTxdSlot('generic')=6` (refCount=98), `CRenderer.NoOfVisibleEntities=133`. Offsets/direcciones desde plugin-sdk VC (`CModelInfo.*`, `CBaseModelInfo.*`, `CVehicleModelInfo.*`, `CTxdStore.*`, `CRenderer.*`, `CVisibilityPlugins.*`) y verificados contra el desensamblado (`vc.disasm`).
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CModelInfo` | **`ms_modelInfoPtrs` = array DIRECTO en 0x92D4C8** (no doble indirección: el binario hace `mov eax,[eax*4+0092D4C8h]`; el inmediato 0x92D4C8 está en la instrucción de 0x40B824). `ms_modelInfoCount` = inmediato `1964h`=6500 en 0x40B818 (se lee dinámico para soportar limit adjusters). Stores (`m_nCount`@base): clump 0x752988[5], ped 0x75CA70[130], simple 0x709EAC[3885], time 0x74A6B0[385], vehicle 0x752A88[110], weapon 0x751F10[37]. Métodos: `Initialise` 0x55FA40, `ShutDown` 0x55F820, `AddClumpModel` 0x55F640, `AddPedModel` 0x55F580, `AddSimpleModel` 0x55F730, `AddTimeModel` 0x55F6E0, `AddVehicleModel` 0x55F5D0, `AddWeaponModel` 0x55F690, `Get2dEffectStore` 0x55F570, `GetModelInfo(name,*)` 0x55F7D0 / 0x55F780, `IsBikeModel` 0x55F4E0, `IsCarModel` 0x55F510, `IsBoatModel` 0x55F540. `IsPedModel`/`IsVehicleModel`/`GetVehicleModelType`/`FindNextModel`/`IsHeliModel`/`IsPlaneModel`/`IsTrainModel` implementados en C# (como el original). `GetModelInfo`/`FromAddress` devuelven la subclase según `m_nType`. |
      | `CBaseModelInfo` (0x28) | name 0x4[21], type 0x19, num2dEffects 0x1A, hasOwnColModel 0x1B, colModel 0x1C, 2dEffectIndex 0x20, objectDataIndex 0x22, refCount 0x24, txdIndex 0x26. Métodos (thiscall): `RemoveRef` 0x53F1A0, `AddRef` 0x53F1B0, `RemoveTexDictionaryRef` 0x53F1C0, `AddTexDictionaryRef` 0x53F1D0, `ClearTexDictionary` 0x53F1E0, `SetTexDictionary` 0x53F1F0, `Add2dEffect` 0x53F220, `Get2dEffect` 0x53F260, `GetColModel` 0x4739B2. Virtuales (vtable, idx 0=dtor): Shutdown=1, DeleteRwObject=2, CreateInstance=3/4, GetRwObject=5, SetAnimFile=6, ConvertAnimFileIndex=7, GetAnimFileIndex=8 → `Memory.CallVirtualFunction(...,offset)`. |
      | `CSimpleModelInfo` (0x44) | atomics 0x28[2], lod/weaponType 0x30, lodDistances 0x34[2], lodModelDistance 0x3C, numAtomics 0x40, visibility 0x41, flags 0x42. Virtual[9]=SetAtomic. Métodos: 0x56F690/0x56F660/0x56F620/0x56F6F0/0x56F770/0x56F600/0x56F420. |
      | `CClumpModelInfo` (0x30) | clump 0x28, animFile 0x2C. Virtual[9]=SetClump. Estáticos (cdecl): FillFrameArray 0x541100, GetFrameFromId 0x541120, FindFrameFromIdCB 0x541160, FindFrameFromNameWithoutIdCB 0x541190, FindFrameFromNameCB 0x5411E0, SetAtomicRendererCB 0x5412A0; SetFrameIds 0x541090 (thiscall). |
      | `CTimeModelInfo` (0x50) | startHour 0x44, endHour 0x48, pairedModel 0x4C. |
      | `CWeaponModelInfo` (0x48) | animFileName 0x44. `GetWeaponInfo` 0x629C20, `Init` 0x629C70, `SetWeaponInfo` 0x629C30. |
      | `CPedModelInfo` (0x48) | animGroupId 0x30, pedType 0x34, pedStatType 0x38, carsCanDriveMask 0x3C, hitColModel 0x40, preferredRadioStations 0x44. `AnimatePedColModelSkinned` 0x566150, `...World` 0x566060, `CreateHitColModelSkinned` 0x566300. |
      | `CVehicleModelInfo` (0x174) | lastPrimary/SecondaryColor 0x30/0x31, gameName 0x32[10], vehicleType 0x3C, wheelSize 0x40, wheelModelIndex 0x44, handlingId 0x46, numDoors 0x48, vehicleClass 0x49, lvl 0x4A, numExtras 0x4B, frq 0x4C, compRules 0x8C, bikeSteerAngle 0x90, numColorVariations 0x154…animName 0x170. Globales: colourTextureTable 0x939228, compsToUse 0x699538, compsUsed 0xA10A70, environmentMaps 0x978570, vehicleDescs 0x699C78. `GetMaximumNumberOfPassengersFromNumberOfDoors` 0x578A70 (cdecl). |
      | `CTxdStore` | **`ms_pTxdPool` SÍ es puntero** (global en 0x9B6A4C; `ReadInt32` para obtener el `CPool<TxdDef>*`). Pool layout: m_pObjects 0x0, m_byteMap 0x4, m_nSize 0x8, m_nFirstFree 0xC (bit 7 de la byteMap = bEmpty). Métodos (todos cdecl): `AddRef` 0x580A60, `AddTxdSlot` 0x580F00, `Create` 0x580B60, `FindTxdSlot` 0x580D70, `FinishLoadTxd` 0x580BA0, `GameShutdown` 0x580F40, `GetNumRefs` 0x580990, `GetTxdName` 0x580E50, `LoadTxd(stream)` 0x580C60, `LoadTxd(file)` 0x580CD0, `Pop/PushCurrentTxd` 0x580AA0/0x580AC0, `RemoveRef` 0x580A10, `RemoveRefWithoutDelete` 0x5809D0, `RemoveTxd` 0x580B10, `RemoveTxdSlot` 0x580E90, `SetCurrentTxd` 0x580AD0, `Shutdown` 0x580FF0, `StartLoadTxd` 0x580BF0, `Initialise` 0x581010. `TxdDef` (0x1C): rwDictionary 0x0, refCount 0x4, name 0x6[20]. |
      | `CRenderer` | `ms_nNoOfVisibleEntities` @ 0xA0D1E4 (int), `ms_aVisibleEntityPtrs` = array DIRECTO en 0x7D54F8. |
      | `CVisibilityPlugins` | `SetAtomicRenderCallback` 0x581940 (cdecl). |
      **Gotcha**: `CModelInfo::FromAddress` elige la subclase por `m_nType` (@0x19, int8) → `GetModelInfo(id)` devuelve el wrapper correcto; `as CVehicleModelInfo` (o cast) para los campos derivados. En `CWeaponModelInfo`, `Init()` oculta el de `CSimpleModelInfo` (direcciones distintas, 0x629C70 vs 0x56F770) → declarado con `new`.
- [x] Bloque 4: colisiones (`CColModel`, `CColPoint`, `CColSphere`, `CColBox`, `CColLine`, `CSphere`, `CBox`), `CPathFind`/`CPathNode`/`CNodeAddress`/`CCarPathLinkAddress`, `CRadar`/`tRadarTrace`, `CTheZones`/`CZone`/`CZoneInfo`, `CScene`. **Validado en partida (tecla F12).**
      Offsets/direcciones desde plugin-sdk VC (`CCol*.h`, `CPathFind.*`, `CRadar.*`, `CZone*.*`, `CTheZones.*`, `CScene.*`), verificados contra el desensamblado (`vc.disasm`).
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CSphere` (0x10) | centro 0x0, radio 0xC. |
      | `CColSphere` (**0x14**) | centro 0x0, radio 0xC, **material 0x10, flags 0x11**. `Set` 0x4173A0, `IntersectRay` 0x417260. |
      | `CBox` (0x18) | min 0x0, max 0xC. |
      | `CColBox` (**0x1C**) | min 0x0, max 0xC, **material 0x18, flags 0x19**. `Set` 0x4108D0. |
      | `CColPoint` (0x28) | point 0x0, field_C 0xC, normal 0x10, field_1C 0x1C, surfaceA/pieceA/surfaceB/pieceB 0x20-0x23, field_24 0x24. |
      | `CColLine` (0x1C) | start 0x0, gapC 0xC, end 0x10. |
      | `CColModel` (0x4C) | **boundSphere es `CSphere` (0x10), NO `CColSphere`**; boundBox (CBox) 0x10; numSpheres 0x28, numBoxes 0x2A, numTriangles 0x2C, numLines 0x2E, colStoreIndex 0x2F, bLoaded 0x30, pSpheres 0x34, pLines 0x38, pBoxes 0x3C, pVertices 0x40, pTriangles 0x44, pTrianglePlanes 0x48. Ctor 0x417120, `CalculateTrianglePlanes` 0x416AE0, `GetLinkPtr` 0x416A70, `GetTrianglePoint` 0x416B40, `RemoveCollisionVolumes` 0x4169B0, `RemoveTrianglePlanes` 0x416AB0, `operator new` 0x417100, `operator delete` 0x4170E0. |
      | `CPathFind` | `ThePaths` @ **0x9B6E5C**; `nodes[9650]` (CPathNode 0x14, `GetPosition()` = w/8). `FindNodeClosestToCoors` 0x437150, `GeneratePedCreationCoors` 0x437B10, `GenerateCarCreationCoors` 0x4382B0. |
      | `CRadar` | `cachedCos` 0x704840, `cachedSin` 0x70483C, `vec2DRadarOrigin` 0x704734, `m_radarRange` 0x974BEC, `ms_RadarTrace` 0x7D7D38 (tRadarTrace 0x38), `MapLegendCounter` 0xA10A40. `Initialise` 0x4C6200, `SetCoordBlip` 0x4C3C80, `SetEntityBlip` 0x4C3B40, `ShowRadarMarker` 0x4C3100, `ClearBlip` 0x4C3990, `GetRadarTraceColour` 0x4C3050. Transformaciones (`TransformRealWorldPointToRadarSpace` / `TransformRadarPointToRealWorldSpace`) reimplementadas en C# (sólo usan sen/cos/rango/origen).
      **GOTCHA ABI (`CVector` por valor)**: `CRadar::SetCoordBlip` (0x4C3C80), `SetShortRangeCoordBlip` (0x4C3C00) y `ShowRadarMarker` (0x4C3100) reciben el `CVector` **por valor** (12 bytes en la pila: `[esp+8/0xC/0x10]`), NO por referencia, aunque plugin-sdk declare `CVector const&`. Pasar un puntero (`ref`) hacía que el juego leyera el puntero como coordenada → blip en el vacío. Los wrappers de `CRadar.cs` pasan `CVector` por valor (delegate con parámetro struct). Comprobado en el desensamblado (`SetCoordBlip` hace `fld dword ptr [esp+8]` directamente, y `SetShortRangeCoordBlip` reenvía 3 floats + type/colour/display a `SetCoordBlip`). |
      | `CTheZones` | `m_CurrLevel` 0x97F204, `TotalNumberOfMapZones` 0xA10A32, `TotalNumberOfInfoZones` 0xA1096A, `TotalNumberOfNavigationZones` 0xA10A58, `NumberOfAudioZones` 0xA10A46, `FindIndex` 0xA1096C. **Arrays (OJO: el header de plugin-sdk miente):** `ZoneInfoArray` @ 0x7FA370 es `CZoneInfo[]` (**stride 0x44**, NO CZone); `NavigationZoneArray` @ 0x94B990, info-zones @ **0x862508** y `MapZoneArray` @ 0x78BD20 son `CZone[]` con **stride 0x38**; `AudioZoneArray` @ 0x9787B8 es `ushort[]`. `GetNavigationZone(ushort)` 0x4DCC20 (= `0x94B990 + i*0x38`), `GetZoneInfo` 0x4DCEA0 (busca en 0x862508 y **devuelve un `CZoneInfo*`** = `0x7FA370 + idx*0x44`), `GetLevelFromPosition` 0x4DD300, `GetZoneInfoForTimeOfDay` 0x4DC500, `FindZoneByLabelAndReturnIndex` 0x4DD5F0, `PointLiesWithinZone` 0x4DD750, `FindInformationZoneForPosition` 0x4DD160, `FindSmallestNavigationZoneForPosition` 0x4DD060, `FindAudioZone` 0x4DC370, `Update` 0x4DDDF0. |
      | `CZone` (**0x38**) | name 0x0[8] (comparado por FindZoneByLabel), x1 0x8, y1 0xC, z1 0x10, x2 0x14, y2 0x18, z2 0x1C (**6×float**), type/flags 0x20, field24 0x24, zoneInfoIndex 0x28 (ushort), zoneInfoIndex2 0x2A (ushort), ptrs 0x2C/0x30/0x34. |
      | `CZoneInfo` (0x44) | carDensity 0x0, carThreshold[9] 0x2, boatThreshold[2] 0x14, gangThreshold[9] 0x18, copThreshold 0x2A, pedDensity 0x2C, gangPedThreshold[9] 0x2E, copPedThreshold 0x40, pedGroup 0x42. |
      | `CScene` (0x8) | `Scene` @ **0x8100B8**; m_pWorld 0x0, m_pCamera 0x4. |
      **GOTCHA (header plugin-sdk VC incorrecto)**: `VALIDATE_SIZE(CColSphere, 0x10)` y `VALIDATE_SIZE(CColBox, 0x18)` son **FALSOS**. El desensamblado (`CColSphere::Set` 0x4173A0 escribe material@0x10/flags@0x11; `CColBox::Set` 0x4108D0 escribe material@0x18/flags@0x19; los bucles de copia usan `stride 0x14` y `0x1C`) demuestra que miden **0x14** y **0x1C**. Además `CColModel::m_boundSphere` es un `CSphere` (0x10) y **no** un `CColSphere`.
      **GOTCHA 2 (plugin-sdk VC `CZone.h` incorrecto)**: el header declara `CZone`=0x20 con límites `short`; el binario usa **0x38** con límites `float` (0x8..0x1C) — ver `LoadOneZone` 0x4DBB80 y `PointLiesWithinZone` 0x4DD750. Y `CTheZones::ZoneInfoArray` (0x7FA370) **no es `CZone`** sino `CZoneInfo` (stride 0x44); `GetZoneInfo` devuelve `CZoneInfo*`. Las jump-tables (`CreateZone` 0x69152C, `FindZoneByLabelAndReturnIndex` 0x69151C) confirman `eZoneType`: 0 y 1 → navegación (0x94B990), 2 → info (0x862508), 3 → mapa (0x78BD20). `GetTranslatedName` (0x4DE4B0) **no usa `this`** (carga una global 0x94B220) → no es un método de `CZone`.
      **No implementado**: `CCollision` no existe en plugin-sdk VC (no hay ground truth); `CGarage` está vacío en plugin-sdk VC.
- [x] Bloque 5 (presentación): `CRGBA`, `CText` (+ `CKeyEntry`/`CKeyArray`/`CData`), `CFont` (+ `CFontDetails`/`CFontRenderState`), `CSprite2d`, `CScreen`, `CMenuManager`. Test en partida con la tecla **F4** (F8–F12 ya ocupadas). **Validado en partida**: GXT real (2522 claves, `Get('ACCURA')='Precision'`), `CFont.Details`/`RenderState` coherentes, `GetStringWidth('GTASDK')=88.15`, resolución 1366x715, `CMenuManager` (page 32, lang 4) y texto on-screen con `CFont::PrintString` desde el evento `Draw` (sin crash). **Pendiente**: `CPauseMenu` (no existe en plugin-sdk VC). El overlay Direct3D (D3D8) ya está implementado — ver Fase I; el evento `Draw`+`CFont`/`CSprite2d` sigue cubriendo el dibujado por frame. Direcciones desde plugin-sdk VC y confirmadas contra el desensamblado (`vc.disasm`):
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CRGBA` (Base, **0x4**) | r@0x0, g@0x1, b@0x2, a@0x3. Mismo layout que `RwRGBA`. |
      | `CText` (**0x468**) | `TheText` @ **0x94B220**; `Get(char const*)` thiscall **0x584F30** (helper confirmado: lo llaman los opcodes de string/PRINT). `keyArray` @0x0 (`entries`+`count`), `data` @0x8, `mission_keyArray` @0x10, `mission_data` @0x18, `encoding` @0x20. `CKeyEntry` (0xC): `value` (wchar_t*) @0x0, `key[8]` @0x4. |
      | `CFont` | Todo cdecl. `Details` @ **0x97F820**, `RenderState` @ **0x94B8F8**, `Sprite[3]` @ **0xA108B4**. Métodos: `character_code` 0x54FE50, `FindNewCharacter` 0x54FE70, `SetDropShadowPosition` 0x54FF20, `SetDropColor` 0x54FF30, `SetAlphaFade` 0x54FFC0, `SetRightJustifyWrap` 0x54FFD0, `SetFontStyle` 0x54FFE0, `SetPropOn/Off` 0x550020/0x550030, `SetRightJustifyOn/Off` 0x550060/0x550040, `SetBackgroundOn/Off` 0x5500E0/0x5500D0, `SetBackgroundColor` 0x5500A0, `SetCentreOn/Off` 0x550120/0x550110, `SetCentreSize` 0x5500F0, `SetWrapx` 0x550100, `SetJustifyOn/Off` 0x550150/0x550140, `SetColor` 0x550170, `SetSlant` 0x550200, `SetSlantRefPoint` 0x550210, `SetScale` 0x550230, `DrawFonts` 0x550250, `ParseToken` 0x5502D0/0x550510, `GetStringWidth` 0x550650, `GetTextRect` 0x550720, `GetNumberLines` 0x550C70, `PrintString` 0x551040, `PrintStringFromBottom` 0x551620, `RenderFontBuffer` 0x551A30, `PrintChar` 0x551E70, `InitPerFrame` 0x5522B0, `Shutdown` 0x5522E0, `Initialise` 0x552310. **OJO ABI**: los setters de color reciben un **puntero a `CRGBA`** (`SetColor` 0x550170 hace `mov ebx,[esp+18h]; mov dl,[ebx]`) → `ref CRGBA`. |
      | `CFontDetails` (**0x54**) | color 0x0, scale 0x4, slant 0xC, slantRef 0x10, flags bool 0x18..0x1E, alpha 0x24, backgroundColor 0x28, wrapX 0x2C, centreSize 0x30, rightJustifyWrap 0x34, fontStyle 0x38, fontHalfTexture 0x3A, shadowPos 0x40, dropColor 0x42. |
      | `CFontRenderState` (**0x30**) | textPos 0x4/0x8, textSize 0xC/0x10, color 0x14, extraSpace 0x18, slant 0x1C, slantRef 0x20/0x24, isShadow 0x28, fontHalfTexture 0x29, prop 0x2A, fontStyle 0x2C. |
      | `CSprite2d` (**0x4**) | `m_pTexture` @0x0. Globales: `maVertices` 0x7D4040, `RecipNearClip` 0x94DB54, `NearScreenZ` 0x97F05C, `nextBufferIndex` 0x97F214, `nextBufferVertex` 0xA0CFF0. cdecl: `DrawAnyRect` 0x5779B0, `DrawRect` 0x577A80/0x577B00, `Draw2DPolygon` 0x578520, `RenderVertexBuffer` 0x5787E0, `AddToBuffer` 0x578830, `InitPerFrame` 0x578930, `SetRecipNearClip` 0x578A10. thiscall: `SetRenderState` 0x577B90, `Draw` 0x5785D0/0x578640/0x5786A0/0x578710/0x578760, `SetAddressing` 0x578970, `SetTexture` 0x5789B0/0x5789E0, `Delete` 0x578A20. |
      | `CScreen` | No existe en plugin-sdk VC; la resolución vive en `RsGlobal` @ **0x9B48D8**: `maximumWidth` +0x4, `maximumHeight` +0x8, `screenWidth` +0xC, `screenHeight` +0x10, `maxFPS` +0x14. |
      | `CMenuManager` (**0x684**) | `FrontEndMenuManager` @ **0x869630**; `aScreens` @ 0x6D8B70. thiscall: `Draw` 0x49DF40, `UserInput` 0x4965BA, `LoadSettings` 0x48FE76, `SaveSettings` 0x490230, `MessageScreen` 0x498943, `DisplayHelperText` 0x48F429, `SwitchToNewScreen` 0x4983EF, `SwitchMenuOnAndOff` 0x498E5F, `CheckSliderMovement` 0x498A1B, `ChangeRadioStation` 0x4982D3, `PrintMap` 0x49A5B7. Campos clave: `m_bMenuActive` 0x38, `m_nCurrentMenuPage` 0xF8, `m_bGameNotLoaded` 0x6C, `m_nPrefsLanguage` 0x50, `m_nDisplayVideoMode` 0x60. |
      **Añadido a `Memory`**: `ReadUnicodeString(IntPtr)` (wchar_t* → string) para leer el GXT.
- [x] Bloque 6 (gameplay): `CFire`/`CFireManager`, `CProjectileInfo` (+ enum `eExplosionType`), `CAnimManager`/`CAnimBlock`/`CAnimBlendAssociation`, `cDMAudio`/`cAudioManager`/`cAudioScriptObject`. Test en partida: tecla **End**. Direcciones desde plugin-sdk VC y confirmadas contra el desensamblado:
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CFire` (**0x30**) | active 0x0, createdByScript 0x1, moves 0x2, makesNoise 0x3, pos 0x4, entityTarget 0x10, entityCreator 0x14, timeToBurn 0x18, shadowTimer 0x1C, periodTimer 0x20, particleSize 0x24, strength 0x28, beingExtinguished 0x2C. thiscall: `Extinguish` 0x48E5D0, `ProcessFire` 0x48E690; ctor 0x48F290. |
      | `CFireManager` (**0xAE4**) | `gFireManager` @ **0x97F8A0**; `m_aFires[58]` @0x0, `m_nMaxFireGenerationsAllowed` @0xAE0. thiscall: `FindNearestFire` 0x48F170, `FindFurthestFire_NeverMindFireMen` 0x48F0A0, `ExtinguishPoint` 0x48E520, `ExtinguishPointWithWater` 0x48E350, `IsScriptFireExtinguished` 0x48E190, `RemoveScriptFire` 0x48E170, `RemoveAllScriptFires` 0x48E130, `StartFire(point,size,moves)` 0x48EFE0, `StartFire(target,creator,size,moves)` 0x48EC30, `StartScriptFire` 0x48E1B0, `Update` 0x48F230. |
      | `CProjectileInfo` (**0x1C**) | array `ms_apProjectile[32]` @ **0x7DB888**; weaponId 0x0, source 0x4, timer 0x8, inUse 0xC, pos 0x10. cdecl: `Shutdown` 0x5C7C10, `Update` 0x5C6A20, `RemoveNotAdd` 0x5C7180, `RemoveIfThisIsAProjectile` 0x5C6970, `RemoveDetonatorProjectiles` 0x5C71D0, `RemoveAllProjectiles` 0x5C69D0, `Initialise` 0x5C7C30, `GetProjectileInfo` 0x5C7BF0, `AddProjectile` 0x5C7250. |
      | `CAnimManager` | globales: `ms_numAnimations` 0x978540, `ms_aAnimations` 0x7F3D28, `ms_numAnimBlocks` **0x94DDC4**, `ms_aAnimBlocks` 0x7DB428, `ms_aAnimAssocGroups` 0x9B5F0C (ptr), `ms_aAnimAssocDefinitions` 0x6857B0, `ms_animCache` 0xA0D96C. cdecl: `GetAnimationBlockIndex` 0x4059E0, `GetAnimationBlock` 0x405A50, `BlendAnimation` 0x405640, `AddAnimation` 0x4058B0, `GetAnimAssociation(group,name)` 0x405940, `GetAnimAssociation(group,anim)` 0x405960. (plugin-sdk VC sólo tiene estos 6.) |
      | `CAnimBlock` (**0x20**) | name[20] 0x0, bLoaded 0x14, usRefs 0x16, startAnimation 0x18, animationCount 0x1C. |
      | `CAnimBlendAssociation` (**0x3C**) | vtable 0x0, m_link 0x4, numBlendNodes 0xC, animGroup 0xE, pNodeArray 0x10, pHierarchy 0x14, blendAmount 0x18, blendDelta 0x1C, currentTime 0x20, speed 0x24, timeStep 0x28, animId 0x2C, flags 0x2E, callbackType 0x30, callbackData 0x38. |
      | `cDMAudio` | `DMAudio` @ **0xA10B8A**. thiscall: `PlayFrontEndSound` 0x5F9960, `PlayLoadedMissionAudio` 0x5F97B0, `ClearMissionAudio` 0x5F9770, `PreloadMissionAudio` 0x5F9820, `PlayOneShot` 0x5F9DA0, `SetRadioInCar` 0x5F9730, `PlayFrontEndTrack` 0x5F9910, `StopFrontEndTrack` 0x5F98F0, `IsMP3RadioChannelAvailable` 0x5F9BB0, `SetEffectsFadeVol` 0x5F9CC0, `SetMusicFadeVol` 0x5F9C90, `SetEffectsMasterVolume` 0x5F9D50, `SetMusicMasterVolume` 0x5F9D20. |
      | `cAudioManager` (**0x70**) | `AudioManager` @ **0x78D718**; isInitialised 0x0, isSurround 0x1, activeSamples 0x3, speedOfSound 0x8, timerJustReset 0xC, timer 0x10, queueSample 0x14. cdecl: `FindVehicleOfPlayer` 0x5F5A60. |
      | `cAudioScriptObject` (**0x14**) | eventId 0x0, position 0x4, statusIndex 0x10. cdecl: `LoadAllAudioScriptObjects` 0x5F9290, `SaveAllAudioScriptObjects` 0x5F9350. |
      **No existen en plugin-sdk VC** (sin ground truth): `CCheat` y `CExplosion` (solo el enum `eExplosionType`; las explosiones se lanzan con `CWorld.TriggerExplosion`).
- [x] Completar `CStreaming` y `CWorld`. `CStreaming` cubre **todas** las funciones de plugin-sdk VC (`HasModelLoaded`, `RequestModel`, `RemoveModel`, `SetModelIsDeletable`/`SetModelTxdIsDeletable`, `RequestSpecialModel`/`RequestSpecialChar`, `LoadAllRequestedModels`, `LoadScene*`, `ProcessLoadingChannel`, `Delete*RwObjects*`, `StreamVehiclesAndPeds`, `Update`, etc.) + globales (`ms_aInfoForModel` @ **0x94DDD0**, `ms_numModelsRequested`, `ms_disableStreaming`…). `CWorld` cubre `Add`/`Remove`, `Process`, `FindGroundZForCoord`/`FindGroundZFor3DCoord`/`FindRoofZFor3DCoord`, `GetIsLineOfSightClear`, `ProcessLineOfSight`, `ProcessVerticalLine`, `FindObjectsInRange`/`FindObjectsOfTypeInRange`/`FindObjectsKindaColliding` (iteración), `TestSphereAgainstWorld`, `TriggerExplosion`, `SetCarsOnFire`/`SetPedsOnFire`/`SetPedsChoking`, `UseDetonator`, y globales (`Players` @ **0x94AD28**, `PlayerInFocus`, `ms_nCurrentScanCode`, flags de proceso, `ms_aSectors`) + la matemática de sectores. Test en partida: tecla **Home** (todas las F1–F12 ocupadas).
      **GOTCHA (fix)**: el wrapper viejo de `CStreamingInfo` tenía los offsets **desplazados +1** (`ModelIndex` 0xB, `CdPosn` 0xD, `CdSize` 0x11). Los reales (plugin-sdk + desasm `LoadAllRequestedModels` 0x40B5F0, base 0x94DDD0) son **`m_nLoadState` 0x8, `m_nFlags` 0x9, `m_nModelIndex` 0xA, `m_nCdPosn` 0xC, `m_nCdSize` 0x10** (size 0x14). También se corrigió el enum `StreamingFlags` (valores reales: `GAME_REQUIRED`=0x2, `MISSION_REQUIRED`=0x4, `KEEP_IN_MEMORY`=0x8, `PRIORITY_REQUEST`=0x10, `SCM_COMMAND_FLAG`=0x16; antes estaban mal). Esto cambia el valor que pasa `VCVehicleSpawner` (antes 0x8, ahora 0x10 = prioridad real).
      **Nota (`m_nModelIndex`)**: el campo @ **0xA** es un `short` con signo correcto, pero el juego lo **inicializa a -1** (`or word ptr [...+0Ah],0FFFFh` en `CStreaming::Init` 0x4100C6..) y sólo lo asigna al pasar por `RequestModel`. Para modelos permanentes (p.ej. el 0/jugador) sale **-1**: hay que usar el **índice del array**, no el campo.

- [x] Bloque 7 (fundacional): `CPools`/`CPool`, contenedores (`CPtrNode`/`CPtrList`/`CEntryInfoNode`/`CEntryInfoList`), matemáticas (`CGeneral`/`CQuaternion`/`CSprite`), `CClock`, `CStats`. **Validado en partida** (tecla **PageUp**). Direcciones desde plugin-sdk VC (`CPools.cpp`, `CGeneral.cpp`, `CQuaternion.cpp`, `CSprite.cpp`, `CClock.cpp`, `CStats.cpp`).
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CPool` (0x10) | `m_pObjects` 0x0, `m_byteMap` 0x4, `m_nSize` 0x8, `m_nFirstFree` 0xC. Flag por slot = 1 byte (`nId` bits 0..6, `bEmpty` bit 7). Handle/ref = `(idx<<8)|flagByte`. Implementado **managed** (New/Delete/GetRef/GetAtRef/GetNoOfUsedSpaces), sin `Flush` (liberaría memoria del juego). |
      | `CPools` | Pools (globals que contienen `CPool*`): object **0x94DBE0**, colModel 0x9753C0, audioScriptObject 0x978778, treadable 0x978834, building 0x97F240, dummy 0x97F25C, ped **0x97F2AC**, entryInfoNode 0xA0D8BC, ptrNode 0xA0FD38, vehicle **0xA0FDE4**. cdecl: `GetObject` 0x4BFF80, `GetObjectRef` 0x4BFFA0, `GetVehicle` 0x4BFFC0, `GetVehicleRef` 0x4BFFE0, `GetPed` 0x4C0000, `GetPedRef` 0x4C0020, `Initialise` 0x4C0270, `ShutDown` 0x4C0070, `CheckPoolsEmpty` 0x4C0040, `MakeSureSlotInObjectPoolIsEmpty` 0x4BEA80, `Load/Save*Pool` 0x4BEB50/0x4BEDC0/0x4BEF70/0x4BF420/0x4BF6D0/0x4BF9A0. |
      | `CPtrNode` (0xC) | `m_pVoid` 0x0, `m_pNext` 0x4, `m_pPrev` 0x8. `operator new` 0x4C1520, `delete` 0x4C1500 (cdecl). |
      | `CPtrList` (0x4) | `m_pHead` 0x0. `Flush` 0x4C14B0 (thiscall). `Add`/`Remove`/`GetNode` portados (OJO: comparar por **dirección**, no por referencia). |
      | `CEntryInfoNode` (0x14) | `m_pPtrList` 0x0, `m_pPtrNode` 0x4, `m_pSector` 0x8, `m_pNext` 0xC, `m_pPrev` 0x10. `operator new` 0x489BD0, `delete` 0x489BB0. |
      | `CEntryInfoList` (0x4) | `m_pLastEntry` 0x0. `Flush` 0x489B60 (thiscall). |
      | `CGeneral` | cdecl: `GetATanOfXY` 0x4A55E0, `GetAngleBetweenPoints` 0x4A59D0, `GetNodeHeadingFromVector` 0x4A5450, `GetRadianAngleBetweenPoints` 0x4A58E0, `LimitAngle` 0x4A5890, `LimitRadianAngle` 0x4A57F0, `SolveQuadratic` 0x4A53D0 (devuelve nº de raíces, `float&` x1/x2). |
      | `CQuaternion` (0x10) | `imag` (CVector) 0x0, `real` 0xC. Native (thiscall): `Get(RwMatrixTag*)` 0x4DFD30, `Set(RwV3d*,float)` 0x4DFE20, `Slerp` 0x4DFBE0. El resto (`Multiply`/`Normalise`/`Conjugate`/operadores/`Get(axis,angle)`/`Set(matrix)`) portados managed. |
      | `CSprite` | cdecl: `RenderOneXLUSprite` 0x576FE0, `CalcScreenCoors` **0x5778B0** (devuelve `bool` → `[MarshalAs(U1)]`). |
      | `CClock` | Globals: `ms_nMillisecondsPerGameMinute` 0x97F2B4, `ms_nLastClockTick` 0xA0FDEC, `ms_nGameClockSeconds` 0xA10A3C, `ms_Stored_nGameClockSeconds` 0xA10A5E, `ms_Stored_nGameClockHours` 0xA10B33, `bClockHasBeenStored` 0xA10B3C, `ms_Stored_nGameClockMinutes` 0xA10B5D, `ms_nGameClockHours` 0xA10B6B, `ms_nGameClockMinutes` 0xA10B92. cdecl: `GetGameClockMinutesUntil` 0x487130, `GetIsTimeInRange` 0x4870F0, `Initialise` 0x4871B0, `RestoreClock` 0x486FB0, `SetGameClock` 0x487160, `StoreClock` 0x486FE0, `Update` 0x487010. |
      | `CStats` | ~90 globales (arrays @ `FavoriteRadioStationList` 0x862460, `BestPositions` 0xA0FD80, `HighestScores` 0x9B6E20, `FastestTimes` 0x974B80, `PropertyOwned` 0xA10AFD, `PedsKilledOfThisType` 0x94DB64, `LastMissionPassedName` 0x7E9D78, `abSonyCDs` 0xA10B88) + funciones cdecl (`Init` 0x4CE3FB, `FindCriminalRatingNumber` 0x4CD97B, `GetPercentageProgress` 0x4CD907, `RegisterFastestTime` 0x4CE3D1, `BuildStatLine` 0x4CAE8F, `SaveStats` 0x4CA9F7, `LoadStats` 0x4CA5BB, `ConstructStatLine` 0x4CB085, etc.). |
      **Fix de paso**: los operadores de `CVector` (`+ - * /`) tenían copias mal (`l.X` en las tres componentes); corregidos a `l.Y`/`l.Z` donde tocaba.

- [x] Bloque 8 (vehículos): `CAutoPilot` (0x74), `CWheel` (0x28), `CDoor` (0x24), `tTransmissionGear` (0xC), `cTransmission` (0x60), `CCarGenerator` (0x2C), `CCarAI` (cdecl), `CTrafficLights` (cdecl) + enums `eCarMission`/`eCarTempAction`/`eCarDrivingStyle`. **Validado en partida** (tecla única **F8**): tamaños exactos (`0x74/0x28/0x24/0xC/0x60/0x2C`), round-trip de `CAutoPilot` perfecto, `cTransmission` (ctor+InitGearRatios+calculo de marcha) y `CCarGenerator.Setup` sobre memoria propia sin crash, `CCarAI` devolviendo enums válidos. Direcciones desde plugin-sdk VC y el desensamblado (`vc.disasm`).
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CAutoPilot` (0x74) | struct data-only. `m_currentAddress` 0x0, `m_startingRouteNode` 0x4, `m_PreviousRouteNode` 0x8, `m_nTotalSpeedScaleFactor` 0xC … `m_nPreviousDirection` 0x28, `m_nDrivingStyle` 0x2D, `m_nCarMission` 0x2E, `m_nAnimationId` 0x2F, `m_nAnimationTime` 0x30, `m_fMaxTrafficSpeed` 0x34, `m_nCruiseSpeed` 0x38, `m_vecDestinationCoors` 0x44, `m_aPathFindNodesInfo[8]` 0x50, `m_nPathFindNodesCount` 0x70. |
      | `CWheel` (0x28) | `vecWheelPos` 0x0, `vecWheelAngle` 0x10. Sin métodos. |
      | `CDoor` (0x24) | `fAngleInPosOne` 0x0, `fAngleInPosTwo` 0x4, `nAxisDirection` 0x8, `nAxis` 0x9, `nState` 0xA, `fAngle` 0xC, `fPrevAngle` 0x10, `fVelAngle` 0x14, `vecVelocity` 0x18. |
      | `tTransmissionGear` (0xC) | `m_fMaxVelocity` 0x0, `m_fChangeUpVelocity` 0x4, `m_fChangeDownVelocity` 0x8. |
      | `cTransmission` (0x60) | `m_aGears[6]` 0x0, `m_nDriveType` 0x48, `m_nEngineType` 0x49, `m_nNumberOfGears` 0x4A, `m_nHandlingFlags` 0x4B, `m_fEngineAcceleration` 0x4C, `m_fMaxGearVelocity` 0x50, `m_fMaxSpeed` 0x54, `m_fMinGearVelocity` 0x58, `m_fCurrentSpeed` 0x5C. thiscall: `CalculateDriveAcceleration` 0x5B2E20, `CalculateGearForSimpleCar` 0x5B2DC0, `InitGearRatios` 0x5B3120, ctor 0x5B3240. |
      | `CCarGenerator` (0x2C) | `m_nModelId` 0x0, `m_vPos` 0x4, `m_fAngle` 0x10, `m_nPrimaryColor` 0x14, `m_nSecondaryColor` 0x16, `m_nForceSpawn` 0x18, `m_nAlarm` 0x19, `m_nDoorLock` 0x1A, `m_nMinDelay` 0x1C, `m_nMaxDelay` 0x1E, `m_nTimeNextGen` 0x20, `m_nVehicleHandle` 0x24, `m_nEnabled` 0x28. Array global `aCarGenerators` @ **0xA0DC94** (stride 0x2C), contador `NumCarGenerators` @ **0x975360** (confirmado en el binario: `imul ...,2Ch` + `add ...,0A0DC94h`; `inc dword ptr [975360h]`). thiscall: `CheckForBlockage` 0x5A6FC0, `CheckIfWithinRangeOfAnyPlayers` 0x5A6D00, `DoInternalProcessing` 0x5A71C0, `Process` 0x5A7130, `Setup` 0x5A70B0, `SwitchOff` 0x5A7670, `SwitchOn` 0x5A7650. |
      | `CCarAI` | static cdecl: `AddAmbulanceOccupants` 0x419B90, `AddFiretruckOccupants` 0x419B70, `AddPoliceCarOccupants` 0x419BB0, `CarHasReasonToStop` 0x419E70, `FindPoliceBoatMissionForWantedLevel` 0x419880 (→`eCarMission`), `FindPoliceCarMissionForWantedLevel` 0x4198C0 (→`eCarMission`), `FindPoliceCarSpeedForWantedLevel` 0x4196E0, `GetCarToGoToCoors` 0x419D20, `GetCarToParkAtCoors` 0x419CC0, `MakeWayForCarWithSiren` 0x419040, `MellowOutChaseSpeed` 0x4193C0, `MellowOutChaseSpeedBoat` 0x419350, `TellCarToRamOtherCar` 0x419940, `TellOccupantsToFleeCar` 0x419990, `TellOccupantsToLeaveCar` 0x419A80, `UpdateCarAI` 0x419E80. |
      | `CTrafficLights` | static cdecl: `DisplayActualLight` 0x463F90, `LightForPeds` 0x465BE0, `ScanForLightsOnMap` 0x4661C0, `ShouldCarStopForBridge` 0x463F80, `ShouldCarStopForLight` 0x465C10. |
      **Consolidación de tests**: `VCTest` ya no usa una tecla por bloque; ahora **todo se ejecuta con una única tecla, `F8`** (`RunCurrentTests()`), y se van sustituyendo los tests de bloques anteriores por los del bloque nuevo. El overlay D3D8 conserva `Insert` (toggle dibujo) / `Delete` (estado).

- [x] Bloque 9 (gameplay): `CPickUp`/`tPickupMessage`/`CPickups`, `CGangs`, `CDamageManager` (+ enums), `CBulletInfo`, `CShotInfo`, `CCoronas`, `CPointLight`/`CPointLights`. **Validado en partida** (tecla única **F8**): tamaños exactos (`0x34/0x1C/0x18/0x18/0x2C/0x2C/0x2C`); layouts `CBulletInfo`/`CShotInfo`/`CPointLight`/`CGangs` comprobados a **offsets nativos crudos** (porque `Marshal.SizeOf` miente con `bool`); ciclo nativo completo de `CDamageManager` sobre memoria propia (ApplyDamage/FuckCarCompletely(engine=250)/ProgressPanelDamage/Set*/Get*/Reset) sin crash; `CGangs`(`Gang[9]`+`ChooseGangPedModel`), `CPickups`(`ModelForWeapon` 274/277/1), `CCoronas`(punteros reales) y `CPointLights`(NumLights=0, GenerateLightsAffectingObject=1.0). Direcciones desde plugin-sdk VC (`CPickups.*`, `CGangs.*`, `CDamageManager.*`, `CBulletInfo.*`, `CShotInfo.*`, `CCoronas.*`, `CPointLights.*`).
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CPickup` (0x34) | `vecPos` 0x0, `fStandProximity` 0xC, `pObject` 0x10, `pExtraObject` 0x14, `dwPickupQuantity` 0x18, `nTimer` 0x1C, `wMoneySpeed` 0x20, `nModelId` 0x22, `wUniqueId` 0x24, `szPickupTextKey[8]` 0x26, `bPickupType` 0x2E, `bRemoved` 0x2F, `bEffects` 0x30. thiscall: ctor 0x441F30, `Update` 0x440030, `GiveUsAPickUpObject` 0x43D3B0. |
      | `CPickups` | Globales: `PlayerOnWeaponPickup` 0x978744, `StaticCamStartTime` 0x974C24, `StaticCamCoors` 0xA0CFA0, `pPlayerVehicle` 0x978D90, `bPickUpcamActivated` 0xA10B20, `CollectedPickUpIndex` 0xA10A4A, `aPickUpsCollected[20]` 0x94AF48, `NumMessages` 0xA10A5A, `aMessages[16]` 0x7E9B08 (`tPickupMessage` 0x1C), `aPickUps[336]` 0x945D30. cdecl: `Init` 0x441D30, `Update` 0x441BB0, `GenerateNewOne` 0x4418C0, `GetActualPickupIndex` 0x43D360, `GivePlayerGoodiesWithPickUpMI` 0x43D910, `IsPickUpPickedUp` 0x441880, `Load` 0x43CF40, `Save` 0x43D0D0, `ModelForWeapon` 0x4418B0, `PassTime` 0x43D8C0, `RemovePickUp` 0x4417D0, `RemoveUnnecessaryPickups` 0x43E4C0, `RemoveAllPickupsOfACertainWeaponGroupWithNoAmmo` 0x43D240, `RenderPickUpText` 0x43E5E0, `CreateSomeMoney` 0x43E180, `DoCollectableEffects` 0x43ED40, `DoMineEffects` 0x43E840, `DoMoneyEffects` 0x43EAC0, `DoPickUpEffects` 0x43F050. |
      | `CGangs` (0x18) | `nVehicleModel` 0x0, `nPedModels[2]` 0x4/0x8, `uUnknown` 0xC, `nWeapons[2]` 0x10/0x14. Array global `Gang[9]` @ **0x7D9250** (stride 0x18), `GangAttackWithCops[19]` @ **0x691DC1**. cdecl: `SetWillAttackPlayerWithCops` 0x4EEF30, `SetGangWeapons` 0x4EED70, `SetGangVehicleModel` 0x4EEDD0, `SetGangPedModels` 0x4EEDA0, `SaveAllGangData` 0x4EECA0, `Initialise` 0x4EEDF0, `ChooseGangPedModel` 0x4EED20, `GetWillAttackPlayerWithCops` 0x18BB48. |
      | `CDamageManager` (0x18) | `uDamId` 0x0, `bStates[12]` 0x4, `uLightBits` 0x10, `uPanelBits` 0x14. thiscall: `ApplyDamage` 0x5A9650, `FuckCarCompletely` 0x5A9600, `GetComponentGroup` 0x5A98D0, `GetDoorStatus` 0x5A9810, `GetEngineStatus` 0x5A97E0, `GetLightStatus` 0x5A9870, `GetPanelStatus` 0x5A9850, `GetWheelStatus` 0x5A9830, `ProgressPanelDamage` 0x5A9790, `ResetDamageStatus` 0x5A9890, `SetDoorStatus` 0x5A9820, `SetEngineStatus` 0x5A97F0, `SetWheelStatus` 0x5A9840. **`SetLightStatus`** no tiene dirección en plugin-sdk → implementado managed sobre `uLightBits` (2 bits por luz). Enums: `eDamageState`, `tComponent`, `tComponentGroup`, `eWheels`, `ePanels`, `eDoors`, `eLights`. |
      | `CBulletInfo` (0x2C) | `m_nWeaponType` 0x0, `m_pCreator` 0x4, `m_nDestroyTime` 0x8, `m_bExists` 0xC, `m_vecPosition` 0x10, `m_vecVelocity` 0x1C, `m_nDamage` 0x28. Array `aBulletInfos[100]` @ **0x77FB58**. cdecl: `AddBullet` 0x5C47C0, `Initialise` 0x5C48C0, `Shutdown` 0x5C48A0, `TestForSniperBullet` (6 floats) 0x5C3B20, `Update` 0x5C3DE0; ctor 0x5C4B10. |
      | `CShotInfo` (0x2C) | `m_nWeaponType` 0x0, `m_vecOrigin` 0x4, `m_vecTargetOffset` 0x10, `m_fRange` 0x1C, `m_pCreator` 0x20, `fFlameVar` 0x24, `bInUse` 0x28. Array `aShotInfos[100]` @ **0x781710**. cdecl: `Initialise` 0x5C83B0, `Shutdown` 0x5C8390 (dummy), `AddShot` 0x5C8110, `Update` 0x5C7E60. |
      | `CCoronas` | Globales: `SunBlockedByClouds` (bool) 0xA10B25, `bChangeBrightnessImmediately` 0x975380, `aCoronas` (ptr) 0x815128, `LastCamLook` 0x709230, `LightsMult` 0x69567C, `gpCoronaTexture` (ptr) 0x695538. cdecl: `DoSunAndMoon` 0x542210, `UpdateCoronaCoors` 0x5423E0, `RegisterCorona`(textura) 0x542490, `RegisterCorona`(tipo) 0x5427A0, `Shutdown` 0x542800, `Init` 0x542830, `RenderSunReflection` 0x542970, `RenderReflections` 0x542FF0, `Render` 0x543500, `Update` 0x544130. No hay header `CRegisteredCorona.h` → `aCoronas` se expone como `IntPtr`. |
      | `CPointLight` (0x2C) | data-only (`PLUGIN_NO_DEFAULT_CONSTRUCTION`). `m_vecPosn` 0x0, `m_vecDirection` 0xC, `m_fRange` 0x18, `m_fColorRed` 0x1C, `m_fColorGreen` 0x20, `m_fColorBlue` 0x24, `m_nType` 0x28, `m_nFogType` 0x29, `m_bGenerateShadows` 0x2A. |
      | `CPointLights` | `aCachedMapReads[32]` 0x78CD80, `aLights[32]` 0x7E4FE0, `aCachedMapReadResults[32]` 0x945850, `NumLights` 0x9751B0, `NextCachedValue` 0x9B5F20. cdecl: `AddLight` 0x567700, `GenerateLightsAffectingObject` (→float) 0x567440, `Init` 0x5678D0, `RenderFogEffect` 0x566640. |
      **Nota de test**: los structs con `bool` (`CBulletInfo`/`CShotInfo`/`CPointLight`) **no** se validan con `Marshal.SizeOf` (marshalling a 4 bytes); el test escribe el struct y **comprueba los offsets nativos crudos** (`ReadInt32/ReadFloat(m + offset)`), que es como los lee el SDK (blittable).
      **No existen en plugin-sdk VC** (sin ground truth): `CCheat` y `CExplosion` (solo el enum `eExplosionType`; las explosiones se lanzan con `CWorld.TriggerExplosion`).

- [x] Bloque 10 (handling): `cHandlingDataMgr` (0x61FC, singleton `gHandlingDataMgr` @ **0x978E58**), `tHandlingData` (0xDC), `tBikeHandlingData` (0x40), `tBoatHandlingData` (0x3C), `tFlyingHandlingData` (0x4C) + enum `eVehicleLightsSize`. **Validado en partida** (tecla única **F8**): tamaños exactos (`0xDC/0x40/0x3C/0x4C/0x61FC`); `GetHandlingId("LANDSTAL")→0` y `vehHandling[0]` con mass=1700/turnMass=4108/sub=85/nGears=5/driveType='4'/engineType='D' (**exacto para LANDSTAL** → layout correcto); bike/flying/boat leídos (`id=81/96/86`); `GetFlyingPointer(0)` y `GetBoatPointer(0)` devuelven justo `InstanceAddress+offset`; `ConvertDataToGameUnits` sobre scratch y round-trip de `tBikeHandlingData` sin crash. Direcciones desde plugin-sdk VC (`cHandlingDataMgr.*`, `tHandlingData.*`).
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `cHandlingDataMgr` (0x61FC) | `field_0` 0x0 … `field_10` 0x10, `m_aVehicleHandling[106]` @ **0x14** (stride 0xDC), `m_aBikeHandling[5]` @ **0x5B2C** (0x40), `m_aFlyingHandling[10]` @ **0x5C6C** (0x4C), `m_aBoatHandling[11]` @ **0x5F64** (0x3C). ctor 0x5ABDC0; thiscall: `ConvertDataToGameUnits` 0x5ABAA0, `FindExactWord` 0x5ABD30, `GetBoatPointer` 0x5ABA40, `GetFlyingPointer` 0x5ABA70, `GetHandlingId` 0x5ABCC0, `Initialise` 0x5ABA10, `LoadHandlingData` 0x5AAE20. |
      | `tHandlingData` (0xDC) | Es un **`class`** (no struct) porque embebe un `cTransmission` (clase con métodos nativos). `m_dwVehicleId` 0x0, `fMass` 0x4, `fMassInverted` 0x8, `fTurnMass` 0xC, `m_vDimensions` 0x10, `m_vecCentreOfMass` 0x1C, `nPercentSubmerged` 0x28, `fBuoyancyForce` 0x2C, `fTractionMultiplier` 0x30, `m_transmissionData` **0x34** (`cTransmission` 0x60), `fBrakeDeceleration` 0x94, `fBrakeBias` 0x98, `bABS` 0x9C, `fSteeringLock` 0xA0, `fTractionLoss` 0xA4, `fTractionBias` 0xA8, `fABS` 0xAC, `fSuspensionForceLevel` 0xB0, `fSuspensionDampingLevel` 0xB4, `fSuspUpperLimit` 0xB8, `fSuspLowerLimit` 0xBC, `fSuspBias` 0xC0, `fSuspAntiDiveMultiplier` 0xC4, `fCollisionDamageMultiplier` 0xC8, `uFlags` 0xCC, `fSeatOffsetDistance` 0xD0, `nMonetaryValue` 0xD4, `bFrontLights` 0xD8, `bRearLights` 0xD9. |
      | `tBikeHandlingData` (0x40) | `m_dwVehicleId` 0x0, `m_fLeanFwdCOM` 0x4 … `m_fStoppieStabMult` 0x3C. Data-only. |
      | `tFlyingHandlingData` (0x4C) | `m_dwVehicleId` 0x0, `fThrust` 0x4 … `vecTurnRes` 0x34, `vecSpeedRes` 0x40. Data-only. |
      | `tBoatHandlingData` (0x3C) | `m_dwVehicleId` 0x0, `m_fThrustY` 0x4 … `m_vMoveRes` 0x24, `m_vTurnRes` 0x30. Data-only. |
      **Nota**: `eVehicleFlags` (que incluye `tHandlingData.h`) no existe como fichero en plugin-sdk VC → `uFlags` se expone como `uint`. `GetHandlingId` usa un buffer nativo persistente (regla 10).

- [x] Bloque 11 (animación/cutscene): `AnimBlendFrameData` (0x18), `AnimAssociationData` (0x2C), `CAnimationStyleDescriptor` (0x18), `CAnimBlendAssocGroup` (0x14), `CAnimBlendClumpData` (0x14), `CCutsceneMgr` (static), `CCutsceneObject` (0x1A0, extiende `CObject`). **Validado en partida** (tecla única **F8**): tamaños exactos (`0x18/0x2C/0x18/0x14/0x14`) y layouts a offsets nativos crudos (`AnimBlendFrameData` flags@0x0/off@0x4/frame@0x10/nodeId@0x14; `AnimAssociationData` nodes@0x8/group@0xA/blend@0x14/animId@0x28/flags@0x2A; `CAnimBlendAssocGroup` animBlock@0x0/assoc@0x4/num@0x8/idOff@0xC/group@0x10; `CAnimationStyleDescriptor` modelIdx@0x8/anims@0xC; `CAnimBlendClumpData` numFrames@0x8/pedPos@0xC/frames@0x10); `CCutsceneMgr` globales legibles (running=False/numObjs=0/objPtr=0/namePtr=0/timeMs=0, correcto fuera de cutscene); `CCutsceneObject` campos @0x194/0x198/0x19C. El grupo de animación es **data-only** (sin métodos nativos en plugin-sdk → sin direcciones); cutscene tiene globales + `GetCutsceneTimeInMilliseconds`. Direcciones desde plugin-sdk VC (`CCutsceneMgr.*`, `CCutsceneObject.*`).
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `AnimBlendFrameData` (0x18) | `m_nFlags` 0x0, `m_vecOffset` 0x4, `m_pFrame` 0x10 (`RwFrame*`), `m_nNodeId` 0x14. Data-only. |
      | `AnimAssociationData` (0x2C) | `m_link` (RwLLLink, 8 bytes: next/prev) 0x0, `m_nNumBlendNodes` 0x8, `m_nAnimGroup` 0xA, `m_pNodeArray` 0xC, `m_pHierarchy` 0x10, `m_fBlendAmount` 0x14, `m_fBlendDelta` 0x18, `m_fCurrentTime` 0x1C, `m_fSpeed` 0x20, `fTimeStep` 0x24, `m_nAnimId` 0x28, `m_nFlags` 0x2A. Data-only. |
      | `CAnimationStyleDescriptor` (0x18) | `groupName` 0x0, `blockName` 0x4, `modelIndex` 0x8, `animsCount` 0xC, `animNames` 0x10, `animDesc` 0x14 (`struct{int animId; int flags;}*`). Data-only. |
      | `CAnimBlendAssocGroup` (0x14) | `m_pAnimBlock` 0x0, `m_pAssociations` 0x4, `m_nNumAnimations` 0x8, `m_nIdOffset` 0xC, `m_nGroupID` 0x10. Data-only. (`CAnimBlock` es `class` → `AnimBlockValue` devuelve `new CAnimBlock(ptr)`.) |
      | `CAnimBlendClumpData` (0x14) | `m_associationsList` (RwLinkList, 8 bytes) 0x0, `m_nNumFrames` 0x8, `m_pvecPedPosition` 0xC, `m_pFrames` 0x10. Data-only + helper `GetFrame(i)`. |
      | `CCutsceneMgr` | Globales: `ms_cutsceneName` (char*) **0x7EFE08**, `ms_running` (bool) **0xA10AB2**, `ms_pCutsceneObjects` (CCutsceneObject**) **0x938288**, `ms_numCutsceneObjs` (int32) **0xA0FC74**. cdecl: `GetCutsceneTimeInMilliseconds` 0x405F60. |
      | `CCutsceneObject` (0x1A0) | extiende `CObject`. `m_pCutsceneShadow` 0x194, `m_pAttachTo` 0x198 (`RwFrame*`), `m_pAttachmentObject` 0x19C (`CObject*`). thiscall: ctor 0x4E04D0, `CreateShadow` 0x4E03E0. |
      **Pendiente**: `CCutsceneShadow`/`CShadowCamera` (dependen de RenderWare `RwSphere`/`RpAtomic`) para un bloque posterior de sombras/render.

- [x] Bloque 12 (ficheros/config): `CFileMgr` (static, 13 métodos cdecl), `CFileLoader` (static, 21 métodos), `CIniFile` (static), `CDirectory` (0xC) + `DirectoryInfo` (0x20), `C_PcSave` (0x4, singleton `PcSaveHelper` @ **0x9753C4**) + enums `eSaveSlot`/`eSaveStatus`, `GenericGameStorage` (global + 1 función), `CStore<T>` (helper genérico managed). **Validado en partida** (tecla única **F8**): tamaños exactos (`0xC/0x20/0x4`); **round-trip real de fichero** con `CFileMgr` (`OpenFileForWriting`→`Write`(14)→`CloseFile`→`OpenFile("rb")`→`Read`(14)→`CloseFile`, `got="GTASDK-FMGR-OK"`); `ms_dirName`@0x7F9C18 y `ms_rootDirName`@0x68BD50 **son arrays** (`str="C:\Program Files (x86)\Grand Theft Auto Vice City\"`); `CDirectory.FindItem` sin crash (numEntries=0); `DirectoryInfo` a offsets nativos; `C_PcSave` singleton + enum; `CStore<int>` (`allocPtr`/`GetIndex`/`GetItem`); `GenericGameStorage` global. Direcciones desde plugin-sdk VC (`CFileMgr.*`, `CFileLoader.*`, `CIniFile.*`, `CDirectory.*`, `C_PcSave.*`, `GenericGameStorage.*`).
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CFileMgr` | static cdecl. Globales: `ms_dirName` char[128] @ **0x7F9C18**, `ms_rootDirName` char[128] @ **0x68BD50**. `GetErrorReadWrite` 0x48DE90, `CloseFile` 0x48DEA0, `ReadLine` 0x48DEB0, `Seek` 0x48DEE0, `Write` 0x48DF30, `Read` 0x48DF50, `OpenFileForWriting` 0x48DF70, `OpenFile` 0x48DF90, `LoadFile` 0x48DFB0, `SetDirMyDocuments` 0x48E020, `SetDir` 0x48E030, `ChangeDir` 0x48E090, `Initialise` 0x48E100. `FILESTREAM` = `int` (puntero a struct de fichero interno; `GetErrorReadWrite` lee byte @+0xD). |
      | `CFileLoader` | static cdecl (21 métodos). `LoadAtomicFile2Return` 0x48D7C0, `FindRelatedModelInfoCB` 0x48D810, `SetRelatedModelInfoCB` 0x48D690, `LoadLevel` 0x48D950, `LoadCollisionFile(file,colId)` 0x48AAA0, `LoadCollisionFile(buf,size,colId)` 0x48A910, `LoadCollisionFileFirstTime` 0x48A7E0, `LoadAtomicFile` 0x48D630, `LoadClumpFile(file)` 0x48D710, `LoadClumpFile(stream,id)` 0x48D5E0, `StartLoadClumpFile` 0x48D590, `FinishLoadClumpFile` 0x48D540, `LoadObjectTypes` 0x48C810, `LoadScene` 0x48B050, `LoadObject` 0x48C530, `LoadTimeObject` 0x48C330, `LoadVehicleObject` 0x48BEA0, `LoadPedObject` 0x48BD80, `Load2dEffect` 0x48BA80, `LoadObjectInstance` 0x48ABB0, `LoadCollisionModel` 0x48A3A0. |
      | `CIniFile` | static cdecl. `LoadIniFile` — dirección nominal **0x56D070** (comentario plugin-sdk) pero el cuerpo delega en **0x627FE0** (confirmado en el desensamblado); se usa 0x627FE0. |
      | `CDirectory` (0xC) | `m_pEntries` (DirectoryInfo*) 0x0, `m_nCapacity` 0x4, `m_nNumEntries` 0x8. ctor 0x487430, dtor 0x487420; thiscall: `AddItem` 0x4873F0, `FindItem` 0x487220, `ReadDirFile` 0x487370, `WriteDirFile` 0x487320. `DirectoryInfo` (0x20): `m_nOffset` 0x0, `m_nSize` 0x4, `m_szName[24]` 0x8. |
      | `C_PcSave` (0x4) | `nErrorCode` (eSaveStatus) 0x0; singleton `PcSaveHelper` @ **0x9753C4**. thiscall: `DeleteSlot` 0x61D430, `PcClassSaveRoutine` 0x61D7A0, `PopulateSlotInfo` 0x61D4A0, `SaveSlot` 0x61D8B0; cdecl static: `SetSaveDirectory` 0x61D930. |
      | `GenericGameStorage` | `b_FoundRecentSavedGameWantToLoad` (bool) @ **0xA10B6E**; `CheckSlotDataValid(int)` — 0x61A6C0 (cdecl). |
      | `CStore<T>` | Plantilla `CStore<T, int n>` (sin layout de runtime: `n` es de compilación). Adaptado a `CStore<T>` managed con capacidad en el ctor: `allocPtr` @ 0x0, `store[n]` @ 0x4 (stride `sizeof(T)`). Helpers `Alloc`/`Clear`/`GetIndex`/`GetItem`. |
      **Nota ABI**: los métodos que reciben `char*` usan **buffer nativo persistente** (regla 10). `CFileLoader` no se invoca en tests (carga ficheros y muta el mundo). `CStore` es plantilla → no hay instanciación concreta en plugin-sdk; se implementa como helper managed.

- [x] Bloque 13 (efectos/render): `C3dMarker` (0x78) + `C3dMarkers` (static), `CBulletTrace` (0x2C) + `CBulletTraces` (static), `CMotionBlurStreaks` + `CRegisteredMotionBlurStreak` (0x54), `CShinyTexts` + `CRegisteredShinyText` (0x58), `CWeaponEffects` (0x1C), `CWaterCannons` + `CWaterCannon` (0x19C), `CStinger` (0x234), `CClouds`, `CTimeCycle`. **Validado en partida** (tecla única **F8**): tamaños exactos; `C3dMarkers.PlaceMarker` crea un marcador (`type@0x50=1 ident@0x54=0x1234 size@0x6C=3 colour` correcto); `CWeaponEffects.MarkTarget`/`ClearCrossHair` alternan `gCrossHair.m_bActive`; `CBulletTraces.AddTrace` rellena `aTraces[0]`; `CMotionBlurStreaks.RegisterStreak` rellena `aStreaks[0]`; `CStinger`/`CWaterCannon` a offsets nativos; `CShinyTexts`/`CPedIK` globales legibles. Offsets/direcciones desde plugin-sdk VC y verificados contra el binario.
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `C3dMarker` (0x78) | `m_Matrix` 0x0, `m_pAtomic` 0x48, `m_pMaterial` 0x4C, `m_nType` 0x50, `m_bIsUsed` 0x52, `m_bIsActive` 0x53, `m_nIdentifier` 0x54, `m_colour` 0x58, `m_nPulsePeriod` 0x5C, `m_nRotateRate` 0x5E, `m_nStartTime` 0x60, `m_fPulseFraction` 0x64, `m_fStdSize` 0x68, `m_fSize` 0x6C, `m_fBrightness` 0x70, `m_fCameraRange` 0x74. thiscall: `AddMarker` 0x570E90, `Render` 0x570DA0. Comprobado en el binario: `C3dMarkers::Init` 0x570CA0 escribe `m_pAtomic`@0x48 y `m_nType`@0x50; `AddMarker` escribe `m_nIdentifier`@0x54. |
      | `C3dMarkers` | `m_aMarkerArray` (C3dMarker[32]) @ **0x814018**, `m_pRpClumpArray` @ **0x974C10**, `NumActiveMarkers` @ **0x978E10**. cdecl: `Init` 0x570CA0, `Render` 0x570BA0, `PlaceMarkerSet` 0x570270, `PlaceMarker` 0x570340 (→ `C3dMarker*`). **`CVector& pos` = PUNTERO** (verificado: `PlaceMarker` lee `[ebx+4]` con `ebx`=arg2) → `ref CVector`. Enum `e3dMarkerType` (0..4). **GOTCHA**: los marcadores son **one-shot por frame** — `Render` 0x570BA0 dibuja y hace `mov byte [ebp+0x52],0` (`m_bIsUsed=0`) en la misma pasada; los scripts **re-colocan cada frame** → un único `PlaceMarker` se ve 1 frame (comportamiento esperado, no bug). |
      | `CBulletTrace` (0x2C) | `m_vecOrigin` 0x0, `m_vecTarget` 0xC, `m_bExist` 0x18, `m_nCreationTime` 0x1C, `m_nLifeTime` 0x20, `m_fRadius` 0x24, `m_nTransparency` 0x28. |
      | `CBulletTraces` | `aTraces` (CBulletTrace[16]) @ **0x8118D0** (stride 0x2C, confirmado en `Init` 0x573E80). `TraceIndexList` 0x699078, `TraceVertices` 0x77EC54. cdecl: `AddTrace(origin*,target*,radius,time,transparency)` 0x573910, `AddTrace(origin*,target*,weapon,entity)` 0x573D40, `Init` 0x573E80, `Render` 0x5729F0. |
      | `CWeaponEffects` (0x1C) | `m_bActive` 0x0, `m_vecPosn` 0x4, `m_Color` 0x10, `m_fSize` 0x14, `m_fRotation` 0x18. Global `gCrossHair` @ **0x9786EC**, `gpCrossHairTex` (RwTexture**) @ **0xA0FD40**. cdecl: `ClearCrossHair` 0x5D5050, `Init` 0x5D50B0, `MarkTarget` 0x5D5060 (**`CVector` por VALOR**), `Render` 0x5D4E90, `Shutdown` 0x5D5090; ctor thiscall 0x5D5140. |
      | `CRegisteredMotionBlurStreak` (0x54) | `m_nId` 0x0, `m_color` 0x4, `m_avecLeftPoints[3]` 0x8, `m_avecRightPoints[3]` 0x2C, `m_bExists` 0x50. `Render` 0x572660 (comprueba `m_bExists`@0x50). |
      | `CMotionBlurStreaks` | `aStreaks` (CRegisteredMotionBlurStreak[4]) @ **0x94D798**. cdecl: `RegisterStreak` 0x572800 (**`CVector` por VALOR**), `Render` 0x572920. |
      | `CRegisteredShinyText` (0x58) | corners AA/AB/BA/BB 0x0/0xC/0x18/0x24, texcoords 0x30/0x38/0x40/0x48 (RwTexCoords=2 floats), `m_fDistanceToCamera` 0x50, `m_color` 0x54. |
      | `CShinyTexts` | `aShinyTexts` @ **0x94A218**, `NumShinyTexts` @ **0x978618** (confirmado: `Render` 0x571240 compara `[0x978618]`). `Render` 0x571240. |
      | `CWaterCannon` (0x19C) | `m_pCreator` 0x0, `m_nSectionsCount` 0x4, `m_nCreationTime` 0x8, `m_avecPosition[16]` 0xC, `m_avecMoveSpeed[16]` 0xCC, `m_anSectionState[16]` 0x18C. thiscall: ctor 0x57BE40, `Init` 0x57BCD0, `PushPeds` 0x57B2F0, `Render` 0x57B810, `Update_OncePerFrame` 0x57BB90. |
      | `CWaterCannons` | `aCannons` (CWaterCannon[3]) @ **0x97F34C**, `WaterCannonVertices` 0x77EF98, `WaterCannonIndexList` 0x77EF80. cdecl: `Init` 0x57B2C0, `Render` 0x57B0E0, `Update` 0x57B120, `UpdateOne` 0x57B160. |
      | `CStinger` (0x234) | `bIsDeployed` 0x0, `m_nTimeOfDeploy` 0x4, `m_vPos` 0x8, `m_fMax_Z` 0x14, `m_fMin_Z` 0x18, `m_vPositions[60]` (CVector2D) 0x1C, `pSpikes[12]` 0x1FC, `pOwner` 0x22C, `m_nSpikeState` 0x230. thiscall: ctor 0x629B50, `Deploy` 0x628EF0, `CheckForBurstTyres` 0x628F70, `Init` 0x6298D0, `Process` 0x629380, `Remove` 0x629880, dtor 0x629B40. |
      | `CClouds` | cdecl: `Init` 0x540FB0, `Render` 0x53FC50, `RenderBackground` 0x53F650 (`short`×7), `RenderHorizon` 0x53F380, `Shutdown` 0x540F40, `Update` 0x540E90. |
      | `CTimeCycle` | cdecl: `Initialise` 0x4D05E0, `StopExtraColour(bool)` 0x4CE9E0, `Update` 0x4CEA40 (lee `CClock::ms_nGameClockSeconds`@0xA10A3C). |

- [x] Bloque 14 (attractors/IK): `CPedAttractor` (0x64) + `CPedAttractorManager` (0x54) + subclases (`CPedAtmAttractor`, `CPedSeatAttractor`, `CPedStopAttractor`, `CPedPizzaAttractor`, `CPedShelterAttractor`, `CPedIceCreamVanAttractor`) + `CPedIK` (0x28) + `LimbOrientation` (0x8) / `LimbMovementInfo` (0x18). **Validado en partida** (tecla **F8**): `CPedAttractorManager.GetPedAttractorManager()` inicializa `pedAttrMgr`@0x786D80 y devuelve el objeto (conteos de los 7 `std::vector`); `CPedIK.ms_*Info` globales legibles (`maxYaw`=1.571/byHead, etc.); layout de `CPedIK` verificado a offsets nativos (head.yaw@0x4, flags@0x24).
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CPedAttractor` (0x64) | vtable @ **0x6DBF00**: `[0]`=GetHeadOfQueueWaitTime 0x520EF0, `[1]`=dtor 0x62B2E0, `[2]`=GetType, `[3]`=UpdatePedStateOnDeparture, `[4]`=IsAtHeadOfQueue 0x62D120, `[5]`=ComputeAttractPos, `[6]`=ComputeAttractHeading, `[7]`=BroadcastDeparture. Campos: `m_p2dEffect` 0x4, `vApproachingQueue` (std::vector=3 ptr) 0x8, `vWaitingQueue` 0x14, `m_nMaxPedsInAttractor` 0x20, floats 0x24..0x3C, `vecEffectPos` 0x40, `vecQueueDir` 0x4C, `vecUseDir` 0x58. thiscall no-virtual: `BroadcastArrival` 0x62C940, `DeRegisterPed` 0x62CA40, `GetNoOfRegisteredPeds` 0x62DD60, `RegisterPed` 0x62CB80. **OJO**: en la vtable **`[1]` es el destructor**, no `[0]`. |
      | `CPedAttractorManager` (0x54) | Global `pedAttrMgr` (ptr) @ **0x786D80**; `GetPedAttractorManager` 0x62D030 (inicializa el flag 0x786D84). 7 `std::vector` @ 0x0/0xC/0x18/0x24/0x30/0x3C/0x48. thiscall: `BroadcastArrival` 0x62C1E0, `BroadcastDeparture` 0x62C100, `DeRegisterPed` 0x62C2C0, `HasEmptySlot` 0x62B0F0, `IsAtHeadOfQueue` 0x62BEF0, `IsInQueue` 0x62BC40, `IsPedRegisteredWithEffect` 0x62B860, `RegisterPedWithAttractor` 0x62C3A0. cdecl static: `BroadcastArrival` 0x62B370, `BroadcastDeparture` 0x62B240, `ComputeEffectPos` 0x62AE20, `DeRegisterPed` 0x62B3D0, `IsApproachable` 0x62AE80, `RegisterPed` 0x62B470. |
      | subclases (0x64) | Solo cambian la vtable/`GetType`/`UpdatePedStateOnDeparture`: `CPedAtmAttractor` (vt @0x6DBED8, GetType 0x62DD50, Update 0x62ADB0), `CPedIceCreamVanAttractor` (@0x6DBE10), `CPedPizzaAttractor` (@0x6DBE60, GetHeadOfQueueWaitTime 0x62DB00), `CPedSeatAttractor` (@0x6DBEB0), `CPedShelterAttractor` (@0x6DBE38; `ms_displacements` @ **0x9B5F38**, `GetDisplacement` static 0x62CD20), `CPedStopAttractor` (@0x6DBE88). |
      | `CPedIK` (0x28) | `m_pPed` 0x0, `m_sHead` 0x4, `m_sTorso` 0xC, `m_sUpperArm` 0x14, `m_sLowerArm` 0x1C, `m_nFlags` 0x24 (bits: bGunPointedSuccessfully/bLookaroundHeadOnly/bAimsWithArm/bSlopePitch). Globales `LimbMovementInfo` (0x18): `ms_headInfo` **0x694670**, `ms_headRestoreInfo` 0x694688, `ms_torsoInfo` 0x6946A0, `ms_upperArmInfo` 0x6946B8, `ms_lowerArmInfo` 0x6946D0. thiscall: `MoveLimb` 0x52F6E0 (→ enum `MoveLimbResult`), `GetComponentPosition` 0x52F9B0, `ExtractYawAndPitchWorld` 0x52F830. |
      **Nota**: `CPedAttractor` expone `GetAttractorType()` (mapea a `plugin-sdk GetType()`, vtable[2]); no se llama `GetType` para no chocar con `System.Object.GetType`.

- [x] Bloque 15 (gameplay/mundo): `CBuilding` (0x64), `CDummy` (0x68), `CDummyObject` (0x68), `CCopPed` (0x62C), `CEmergencyPed` (0x60C), `CPlayerSkin` + `CPlayerSkinData` (0x308), `CGameLogic`, `CRubbish` + `COneSheet` (0x44), `CEscalators`, `CCrane`, `CCranes`, `CStoredCollPoly` (0x28). **Validado en partida** (tecla **F8**). Offsets/direcciones desde plugin-sdk VC y verificados contra el binario.
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CBuilding` (0x64) | extiende `CEntity`. `GetIsATreadable` vtable[17]; `ReplaceWithNewModel` 0x407DB0; `operator new` 0x407E10 (pool buildings @0x97F240); ctor 0x407E40; `IsBuildingPointerValid` 0x407D30 (cdecl). |
      | `CDummy` (0x68) | extiende `CEntity`. `m_collisionList` (CEntryInfoList) @0x64; `operator new` 0x4877B0 (pool dummies @0x97F25C); ctor 0x4877E0; `IsDummyPointerValid` 0x487460. |
      | `CDummyObject` (0x68) | extiende `CDummy`. ctor(CObject*) 0x4E05D0, ctor() 0x4E0640. |
      | `CCopPed` (0x62C) | extiende `CPed`. `field_5F4` 0x5F4, `field_5F8` 0x5F8, `fAbseilPos` 0x604, `m_copType` 0x608, `bThrowsSpikeTrap` 0x60C, `pHeliAbseil` 0x610, `dwRopeIdentifier` 0x614, `m_pStinger` 0x620. thiscall: ctor 0x4ED720 (`eCopType`,int), `ArrestPlayer` 0x4EB470, `ClearPursuit` 0x4EB770, `CopAI` 0x4EBC10, `ProcessHeliSwat` 0x4EB280, `ProcessStingerCop` 0x4EB010, `ScanForCrimes` 0x4EBAD0, `SetArrestPlayer` 0x4EB5F0, `SetPursuit` 0x4EB9C0. Enum `eCopType` (0..5). |
      | `CEmergencyPed` (0x60C) | extiende `CPed`. `field_5F4..0x608`. thiscall: ctor 0x4EEB40 (`uint emergencyType`: 16=médico, 17=bombero), `FiremanAI` 0x4EDA80, `MedicAI` 0x4EDC90. |
      | `CPlayerSkinData` (0x308) | `m_nSkinId` 0x0, `m_aSkinNameDisplayed[256]` 0x4, `m_aSkinNameOriginal[256]` 0x104, `m_aDateInfo[256]` 0x204, `m_pNextSkin` 0x304. |
      | `CPlayerSkin` | `m_txdSlot` @ **0x978608**, `gpPlayerClump` @ **0x786D50**. cdecl: `BeginFrontendSkinEdit` 0x627D10, `EndFrontendSkinEdit` 0x627CE0, `GetSkinTexture(char*)` 0x627E60 (buffer nativo, regla 10), `Initialise` 0x627FB0, `RenderFrontendSkinEdit` 0x627BC0, `Shutdown` 0x627FA0. |
      | `CRubbish` | `aSheets` (COneSheet[32]) @ **0x7F92F8**; listas `StartMoversList` 0xA0D184, `EndMoversList` 0xA0D244, `StartEmptyList` 0xA0D334, `EndStaticsList` 0xA0D8D4, `EndEmptyList` 0xA0D9D0, `StartStaticsList` 0xA0FCB0; `gpRubbishTexture` 0x7DC0B8. cdecl: `Render` 0x567F20, `SetVisibility` 0x567AF0, `Shutdown` 0x568C00, `StirUp` 0x567B00, `Update` 0x568550. |
      | `COneSheet` (0x44) | `m_avPosn[2]` 0x0, `m_fGroundZ` 0x18, `m_bActive` 0x1C, `m_bMovementActive` 0x1D, `m_nTimer` 0x20, `m_nDuration` 0x24, `m_vOffset` 0x28, `m_fAngle` 0x34, `m_abZoneVissible` 0x38, `m_pNext` 0x3C, `m_pPrev` 0x40. |
      | `CGameLogic` | cdecl: `InitAtStartOfGame` 0x42C480, `Update` 0x42BB70, `RestorePlayerStuffDuringResurrection` 0x42B900 (`CVector` por valor), `ClearShortCut` 0x42B730, `UpdateShortCut` 0x42AE70, `AfterDeathArrestSetUpShortCutTaxi` 0x42AC10, `RemoveShortCutDropOffPointForMission` 0x42ADE0, `PassTime` 0x42B8A0. |
      | `CEscalators` | `NumEscalators` @ **0x9786A4**. cdecl: `Init` 0x54B460, `Shutdown` 0x54B3A0; thiscall: `AddOne` 0x54B0A0 (4 `CVector const&`), `Update` 0x54A9B0. |
      | `CCrane` | cdecl: `RotateCarriedCarProperly` 0x5A8310, `SetHookMatrix` 0x5A7B00, `Update` 0x5A8460. |
      | `CCranes` | cdecl: `InitCranes` 0x5A94B0, `UpdateCranes` 0x5A92E0, `AddThisOneCrane` 0x5A93C0, `DoesMilitaryCraneHaveThisOneAlready` 0x5A7F90, `RegisterCarForMilitaryCrane` 0x5A7EF0, `IsThisCarBeingCarriedByAnyCrane` 0x5A7AB0, `IsThisCarBeingTargettedByAnyCrane` 0x5A7A80. |
      | `CStoredCollPoly` (0x28) | `m_aVertices[3]` (CVector) 0x0/0xC/0x18, `m_bIsActual` 0x24. |

- [x] Bloque 16 (mundo/colisión/containers): `CSector` (0x28), `CRouteNode` (0x10), `COcclusion` + `COccluder` (0x10) + `CActiveOccluder` (0x80) + `ActiveOccluderLine` (0x14), `CTreadable` (0x64), `cBuoyancy` (0xCC), `CWindModifiers` + `CWindModifier` (0x10), `CLink<T>` (0xC), `CLinkList<T>` (0x34), `CProjectile` (0x194). **Validado en partida** (tecla **F8**). Offsets/direcciones desde plugin-sdk VC y verificados contra el binario.
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CSector` (0x28) | 10 `CPtrList` (0x0..0x24): building/object/vehicle/ped/dummy + sus `Overlap`. Array `CWorld::ms_aSectors[6400]` @ **0x792D30** (`CWorld.GetSector/GetSectorForCoors`). |
      | `CRouteNode` (0x10) | `m_nRoute` 0x0 (short), `m_vecPosition` 0x4 (CVector). Array `gaRoutes[200]` @ **0x708018** (stride 0x10). cdecl: `AddRoutePoint` 0x52FCA0 (**`CVector` por valor**), `GetPointPosition` 0x52FC60 (**retorno oculto `CVector*`**), `GetRouteStart` 0x52FC80, `GetRouteThisPointIsOn` 0x52FC50, `Initialise` 0x52FE40, `RemoveRoute` 0x52FCF0; ctor 0x52FFB0. |
      | `COcclusion` | Globales: `FarAwayList` **0x6DC420**, `NearbyList` 0x6DC424, `ListWalkThroughFA` 0x6DC428, `PreviousListWalkThroughFA` 0x6DC42C, `aActiveOccluders` (CActiveOccluder[48]) **0x7EE608**, `aOccluders` (COccluder[350]) **0x944148**, `NumOccludersOnMap` **0x97877C**, `NumActiveOccluders` **0x97F344** (verificado: `AddOne` 0x636960 compara `[0x97877C]` con 0x15E=350; `Init` 0x636B30 pone `ListWalkThroughFA`=-1). cdecl: `AddOne`(7 floats) 0x636960, `Init` 0x636B30, `IsAABoxOccluded` 0x634150 (**`CVector` por valor**), `IsPositionOccluded` 0x634930 (idem), `ProcessBeforeRendering` 0x6363E0. Free: `gOccluderCoorsOnScreen` 0x7D1548, `gOccluderCoors` 0x933B60, `gOccluderCoorsValid` 0x94C030, `gMaxXInOccluder` 0x9B5F10, `gMinXInOccluder` 0x9B5F14, `gCenterOnScreen` 0x9B6E10, `gMaxYInOccluder` 0xA0DAD0, `gMinYInOccluder` 0xA0DAD4, `DoesInfiniteLineTouchScreen` 0x636B60 (4 floats). |
      | `COccluder` (0x10) | `length` 0x0, `width` 0x2, `height` 0x4, `x` 0x6, `y` 0x8, `z` 0xA (short), `angle` 0xC (ushort), `listIndex` 0xE (short). thiscall: `ProcessLineSegment` 0x635270, `ProcessOneOccluder` 0x6358D0. |
      | `CActiveOccluder` (0x80) | `m_lines[6]` 0x0 (stride 0x14), `m_nLinesCount` 0x78, `m_fRadius` 0x7C. `ActiveOccluderLine` (0x14): origin (CVector2D) 0x0, direction 0x8, length 0x10. |
      | `CTreadable` (0x64) | extiende `CBuilding`. `operator new` 0x407FF0, ctor 0x408020. |
      | `cBuoyancy` (0xCC) | Singleton `mod_Buoyancy` @ **0x978940** (verificado: 6 referencias en el binario). Campos: pos 0x0, matrix 0xC, field_54 0x54, posZ 0x58, waterLevel 0x64, waterLevelInc 0x68, buoyancy 0x6C, dimMax 0x70, dimMin 0x7C, numPartialVolumes 0x88, 0x8C/0x90/0x94, haveVolume 0x98, step 0x9C, stepRatio 0xA8, numSteps 0xB4, flipAverage 0xB8, 0xB9, isBoat 0xBA, volumeUnderWater 0xBC, impulsePoint 0xC0. thiscall: `ProcessBuoyancy` 0x5AAC90. |
      | `CWindModifiers` | `Array` (CWindModifier[16]) @ **0x7FFD38**, `Number` @ **0xA0D1F0**. cdecl: `FindWindModifier` 0x629C90 (**`CVector` por valor**, `float*` salida), `RegisterOne` 0x629E90 (idem); ctor `CWindModifier` 0x629F70. `CWindModifier` (0x10): pos 0x0, type 0xC. |
      | `CLink<T>` (0xC) / `CLinkList<T>` (0x34) | Plantillas managed (sin instanciación concreta en plugin-sdk; validado `CLink<void*>`=0xC). `CLink<T>`: data 0x0, prev 0x4, next 0x8. `CLinkList<T>`: usedListHead 0x0, usedListTail 0xC, freeListHead 0x18, freeListTail 0x24, links 0x30. |
      | `CProjectile` (0x194) | extiende `CObject`. ctor `CProjectile(int)` 0x4E8D30. |

- [x] Bloque 17 (front-end/sistema): `CControllerConfigManager` (0x158C) + enums `e_ControllerAction`/`eControllerType` + structs `CControllerKey` (0x8)/`CControllerAction` (0x20), `CMouseControllerState` (0x10), `CMousePointerStateHelper` (0x2), `CRestart`, `CReplay`, `CMovie` (0x24), `CPhone` (0x34), `CPhoneInfo` (0xA30), `COnscreenTimer` (0xF4) + `COnscreenTimerEntry`/`COnscreenCounterEntry` (0x3C), `CCurrentVehicle` (0x4), `CUserDisplay`, `CDarkel`, `CSceneEdit`, `cSampleManager` (0x30D08) + `tSample` (0x14). **Validado en partida** (tecla **F8**). Offsets/direcciones desde plugin-sdk VC y verificados contra el binario.
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CControllerConfigManager` (0x158C) | Singleton `ControlsManager` @ **0x9B491C** (46 refs). `m_bFirstCapture` 0x0, `m_OldState` 0x4, `m_NewState` 0x114, `m_aActionNames[44][40]` 0x224, `m_aButtonStates[17]` 0xFE4, `m_actions[44]` 0xFF8 (stride 0x20), `m_aSimCheckers[4][4]` 0x1578, `m_bMouseAssociated` 0x1588. **OJO**: `NUM_CONTROLLER_ACTIONS`=**44** (no 45). |
      | `CMouseControllerState` (0x10) | lmb 0x0, rmb 0x1, mmb 0x2, wheelUp 0x3, wheelDown 0x4, bmx1 0x5, bmx2 0x6, x 0x8 (float), y 0xC (float). |
      | `CMousePointerStateHelper` (0x2) | `invertV` 0x0, `invertH` 0x1 (`#pragma pack(1)`). Singleton @ **0xA10A4C**. `GetMouseSetUp` 0x4ADA20 (**retorno oculto por puntero**). |
      | `CRestart` | Globales: `HospitalRestartPoints` **0x94B930** (CVector[8]), `HospitalRestartHeadings` 0x7DD740, `NumberOfHospitalRestarts` **0xA10972**, `bFadeInAfterNextDeath` 0xA10B61; `PoliceRestartPoints` 0x933B00, `PoliceRestartHeadings` 0x7DD720, `NumberOfPoliceRestarts` **0xA10970**, `bFadeInAfterNextArrest` 0xA10B18; `OverridePosition` 0x975344, `OverrideHeading` 0x978E54, `bOverrideRestart` 0xA10AF8, `OverrideHospitalLevel` 0xA10AE6, `OverridePoliceStationLevel` 0xA10AEA. cdecl: `LoadAllRestartPoints` 0x4421D0, `SaveAllRestartPoints` 0x4425B0, `CancelOverrideRestart` 0x4429D0, `OverrideNextRestart` 0x4429E0 (**`CVector const&`**), `FindClosestPoliceRestartPoint` 0x442A10, `FindClosestHospitalRestartPoint` 0x442CD0, `AddPoliceRestartPoint` 0x442FC0, `AddHospitalRestartPoint` 0x443010, `Initialise` 0x443060. |
      | `CReplay` | `Mode` @ **0xA10AF6** (verificado: `COnscreenTimer::Process` 0x434B90 lo compara con 1). |
      | `CMovie` (0x24) | cmd 0x0, currentPos 0x4, gotoPos 0x10, actor 0x1C, actor2 0x1E, vehicle 0x20, modelId 0x22. ctor 0x606720 (trivial `mov eax,ecx`). |
      | `CPhone` (0x34) | pos 0x0, `m_pMessages[6]` 0xC (wchar_t*), startTimer 0x24, `m_pEntity` 0x28 (CBuilding*), state 0x2C, playerIsClose 0x30. ctor 0x43CD40. |
      | `CPhoneInfo` (0xA30) | totalPhones 0x0, firstFreeIndex 0x4, `m_aPhones[50]` 0x8 (stride 0x34). Globales: `PhoneEnableControlsTimer` **0x7030E0**, `bDisplayingPhoneMessage` 0x7030E4, `pPhoneDisplayingMessages` 0x7030E8, `bPickingUpPhone` 0x7030EC, `pCallBackPed` **0x7030F0**. thiscall: `FindNearestFreePhone` 0x43CBD0, `GrabPhone` 0x43C490, `Initialise` 0x43CC60, `Load` 0x43C2B0, `Save` 0x43C370, `SetPhoneMessage_JustOnce` 0x43C430, `Shutdown` 0x43CC50, `Update` 0x43C600; cdecl: `PhonePutDownCB` 0x43CD70, `PhonePickUpCB` 0x43CDE0. |
      | `COnscreenTimer` (0xF4) | `m_aClocks[1]` 0x0, `m_aCounters[3]` 0x3C (stride 0x3C), `m_bDisplay` 0xF0, `m_bTimerFeezed` 0xF1. thiscall: `AddClock` 0x434B30, `AddCounter` 0x434AE0, `ClearClock` 0x434AA0, `ClearCounter` 0x434A60, `Init` 0x434CE0, `Process` 0x434B90, `ProcessForDisplay` 0x434BD0; `COnscreenTimerEntry::Process` 0x434DE0. |
      | `CCurrentVehicle` (0x4) | `m_pCurrentVehicle` 0x0. |
      | `CUserDisplay` | `OnscnTimer` @ **0x9B6CF8** (12 refs), `CurrentVehicle` @ **0x9B6A80** (verificado: `Process` 0x4D1400 y `Init` 0x4D1490 lo leen/escriben). cdecl: `Init` 0x4D1490, `Process` 0x4D1400. |
      | `CDarkel` | Globales: `RegisteredKills` 0x7D8E30, `PreviousTime` 0x974AFC, `ModelToKill` 0x97F2C8, `ModelToKill2..4` 0x974B24/0x974B20/0x974B14, `TimeLimit` 0x974BE0, `AmmoInterruptedWeapon` 0x9751A4, `KillsNeeded` 0x978628, `pStartMessage` 0x97F248, `InterruptedWeaponTypeSelected` 0x9B6DFC, `InterruptedWeaponType` 0xA0D37C, `TimeOfFrenzyStart` 0xA0FDE0, `WeaponType` 0xA10244, `Status` **0xA10A72**, `bProperKillFrenzy` 0xA10B55, `bStandardSoundAndMessages` 0xA10B80, `bNeedHeadShot` 0xA10B94. cdecl: `DealWithWeaponChangeAtEndOfFrenzy` 0x429910, `DrawMessages` 0x429FE0, `FrenzyOnGoing` 0x429FC0, `Init` 0x42A7A0, `QueryModelsKilledByPlayer` 0x429AF0, `ReadStatus` 0x429FD0, `RegisterCarBlownUpByPlayer` 0x429DF0, `RegisterKillByPlayer` 0x429E90, `RegisterKillNotByPlayer` 0x429E80, `ResetModelsKilledByPlayer` 0x429B00, `ResetOnPlayerDeath` 0x429F90, `StartFrenzy` 0x429B60, `Update` 0x42A650. |
      | `CSceneEdit` | Globales (bool/ushort/int/CVector*/CPed**/CMovie*): `m_bEditOn` **0xA10B2D**, `m_nWeaponType` **0xA10A6E**, `NumActors` 0xA10A56, `ActorsAddress` 0x94DD1C, `VehiclesAddress` 0x9B6E3C, `MovieAddress` 0x7F9C98, etc. cdecl: `SelectWeapon` 0x6032E0, `SelectVehicle` 0x603520, `SelectActor2` 0x603700, `SelectActor` 0x603980, `PlayBack` 0x603C10, `ProcessCommand` 0x604500, `Draw` 0x605DB0, `Update` 0x606270, `ReInitialise` 0x6062F0, `InitPlayBack` 0x606470, `Initialise` 0x6065B0. |
      | `cSampleManager` (0x30D08) | Singleton `SampleManager` @ **0x983B90** (371 refs). `m_nEffectsVolume` 0x0, `MusicVolume` 0x1, `MP3BoostVolume` 0x2, `EffectsFadeVolume` 0x3, `MusicFadeVolume` 0x4, `m_nMonoMode` 0x5, `m_szCDRomRootPath[80]` 0x6, `m_bInitialised` 0x56, `m_nNumberOfProviders` 0x57, `m_aAudioProviders[64]` 0x58, `m_aSamples[9941]` 0x158 (tSample 0x14), `m_MiscomPath[260]` 0x309FC, `m_WavFilesPath[260]` 0x30B00, `m_MP3FilesPath[188]` 0x30C04, `m_aChannels[18]` 0x30CC0. static: `IsMP3RadioChannelAvailable` 0x5D80E0. |

- [x] Bloque 18 (partículas/render): `CParticle` (0x58) + enum `tParticleType` (0..82), `tParticleSystemData` (0x94) + enum `eParticleSystemDataFlags`, `cParticleSystemMgr` (0x2FFC), `CDraw`, `CShadowCamera` (0x8), `CCutsceneShadow` (0x58) + enum `eShadowCameraType` + `RwSphere` (0x10), `CBrightLights` + `CBrightLight` (0x38), `CPager`, `NodeName`, `common` (`Common`), `tCamPathSplines` (0x4), `tQueuedMode` (0xC), `RwObjectNameIdAssocation` (0xC), enum `DRAW_FADE_STATE`. **Validado en partida** (tecla **F8**; `AddParticle` crea una partícula real). Offsets/direcciones desde plugin-sdk VC y verificados contra el binario.
      | Clase | Notas / direcciones clave (VC 1.0 EN) |
      |---|---|
      | `CParticle` (0x58) | Globals: `gParticles[750]` @ **0x76E4EC**, `ms_afRandTable[20]` 0x7D54A8, `m_CosTable[1024]` 0x7EFE50, `m_SinTable[1024]` 0x943088, `m_pUnusedListHead` 0x98002C, `nParticleCreationInterval` 0x698300, `numWaterDropOnScreen` 0x9753BC. cdecl: `AddJetExplosion` 0x5604F0 (**`CVector const&`=puntero**), `AddParticle`(con color) 0x563CC0, `AddParticle` 0x5648F0 (**verificado: `posn`/`direction` por puntero**), `AddParticlesAlongLine` 0x564940, `HandleShipsAtHorizonStuff` 0x5BC440, `HandleShootableBirdsStuff` 0x5D0180, `Initialise` 0x564EC0, `ReloadConfig` 0x565940, `RemovePSystem` 0x560870, `RemoveParticle` 0x560830, `Render` 0x5608C0, `Shutdown` 0x564AE0, `Update` 0x561E10; ctor 0x565A90. |
      | `tParticleSystemData` (0x94) | `m_nId` 0x0, `m_szName[20]` 0x4, `m_fParticleCreateRange` 0x18, `m_fDefaultInitialRadius` 0x1C, `m_fExpansionRate` 0x20, `m_nZRotationInitialAngle` 0x24, … `m_nFlags` 0x6C, `m_nRed..Alpha` 0x70..0x73, `m_pRaster` 0x8C, `field_90` 0x90. |
      | `cParticleSystemMgr` (0x2FFC) | `m_systems[83]` 0x0 (stride 0x94). Singleton `mod_ParticleSystemManager` @ **0x975428**. thiscall: `Initialise` 0x565F60, `LoadParticleData` 0x565B00. |
      | `CDraw` | Globals: `ms_fFOV` **0x696658**, `ms_fAspectRatio` 0x94DD38, `ms_fFarClipZ` 0xA10678, `ms_fNearClipZ` 0x978534, `ms_fLODDistance` 0x97F274, `FadeRed` 0xA10B4B, `FadeGreen` 0xA10B21, `FadeBlue` 0xA10AED, `FadeValue` 0xA10B16. cdecl: `CalculateAspectRatio` 0x54A270, `SetFOV` 0x54A2E0. |
      | `CShadowCamera` (0x8) | `m_pCamera` 0x0, `m_pTexture` 0x4. thiscall: `Create` 0x626E70, `Destroy` 0x626DE0, `DrawOutlineBorder` 0x6264D0 (`RwRGBA const&`), `InvertRaster` 0x626BD0, `MakeGradientRaster` 0x6269F0, `RasterBlur` 0x626780, `RasterGradient` 0x6266A0, `RasterResample` 0x626900, `Update` 0x626D00; `ShadowRenderCallBack` 0x626DA0. |
      | `CCutsceneShadow` (0x58) | `m_Camera` 0x0, `m_bResample` 0x8, `m_ResampleCamera` 0xC, `m_nBlurPasses` 0x14, `m_BlurCamera` 0x18, `m_bGradient` 0x20, `m_GradientCamera` 0x24, `m_pAtomic` 0x2C, `m_nRwObjectType` 0x30, `m_pLight` 0x34, `m_BoundingSphere` 0x38 (RwSphere), `m_BaseSphere` 0x48. thiscall: ctor 0x626470, `Create` 0x625E60, `DrawBorderAroundTexture` 0x625B60, `GetShadowCamera` 0x625D50, `GetShadowRwTexture` 0x625B80, `IsInitialized` 0x625D80, `SetLightProperties` 0x625D90, `Update` 0x625BC0, `UpdateForCutscene` 0x625BA0. |
      | `CBrightLights` | `aBrightLights` (CBrightLight[32]) @ **0x818848**, `NumBrightLights` @ **0x97F2BC** (verificado: `Render` 0x5719B0 compara `[0x97F2BC]` con 0). `CBrightLight` (0x38): pos 0x0, right 0xC, up 0x18, at 0x24, distToCamera 0x30, color 0x34; ctor 0x575140. cdecl: `RegisterOne` 0x571820 (4 `CVector` por valor según plugin-sdk), `Render` 0x5719B0. |
      | `CPager` | cdecl: `ClearMessages` 0x584B40, `Display` 0x584B90, `Init` 0x584DB0, `Process` 0x584C40 (instancia global en 0x978AA8). |
      | `NodeName` | `gPluginOffset` @ **0x77F470** (verificado). cdecl: `GetFrameNodeName` 0x580600, `NodeNamePluginAttach` 0x580620, `NodeNameStreamGetSize` 0x580670, `NodeNameStreamRead` 0x5806A0, `NodeNameStreamWrite` 0x5806D0, `NodeNameCopy` 0x580700, `NodeNameDestructor` 0x580730, `NodeNameConstructor` 0x580740. |
      | `common` | cdecl: `FindPlayerHeading` 0x4BBF70, `FindPlayerCentreOfWorld_NoSniperShift` 0x4BC020, `FindPlayerCentreOfWorld` 0x4BC0A0, `FindPlayerPed` 0x4BC120, `FindPlayerTrain` 0x4BC140, `FindPlayerEntity` 0x4BC1B0, `FindPlayerVehicle` 0x4BC1E0, `FindPlayerSpeed` 0x4BC210, `FindPlayerCoors` 0x4BC240; Rw (`GetFirstTexture` 0x57F900, `GetFirstObject` 0x57F940, `GetFirstAtomic` 0x57F980); luz (`SetAmbientColours` 0x57FAD0/0x57FB10, `SetFullAmbient` 0x57FB30, `Activate/DeActivateDirectional` 0x57FB50/0x57FB60, `SetBrightMarkerColours` 0x57FBA0, `SetAmbientAndDirectionalColours` 0x57FC50, `LightsCreate/Destroy` 0x57FF50/0x57FE80, `SetLightsWithTimeOfDayColour` 0x5800F0); anim (`RpAnimBlend*` 0x407520..0x407890, `RpAnimBlendPluginAttach` 0x4074D0); `DefinedState` 0x57F9C0. **NO** se expone `GetD3DDevice` (0x662EF0, obsoleto). |

### Fase I — Overlay Direct3D (D3D8)
- [x] **Overlay Direct3D** (`ViceCity/D3DOverlay.cs`). VC **es D3D8** (`gta-vc.exe` importa `Direct3DCreate8` de `d3d8.dll`; los "d3d9" que aparecen en el binario son sólo nombres de ficheros fuente de RenderWare). El overlay expone el `IDirect3DDevice8*` del juego y eventos por frame/reset. Test en partida: tecla **Insert** (toggle dibujo de un rectángulo) / **Delete** (estado). **Validado en partida** (EndScene/Present = 1/frame, sin corromper el render con `FillRect`).
      | Elemento | Notas (VC 1.0 EN) |
      |---|---|
      | Device global | **0x7897A8** = `IDirect3DDevice8*` (RenderWare lo libera por su vtable al apagar: 0x65BC82 `call [edx+8]`). **NO** usar `plugin-sdk common.cpp` `GetD3DDevice` (0x662EF0): está obsoleto para 1.0 EN (nadie lo referencia). |
      | Vtable (`d3d8.h`) | `Reset`=14, `Present`=15, `BeginScene`=34, `EndScene`=35, `Clear`=36, `SetRenderState`=50, `SetTexture`=61, `SetTextureStageState`=63, `DrawPrimitive`=70, `DrawPrimitiveUP`=72, `SetVertexShader`=76 (en el pipeline fijo D3D8 recibe el FVF). ABI COM `__stdcall`: `this` es el **primer argumento de pila** (no `ecx`). |
      | `D3D8Overlay` | `GetDevice()`, `TryInstall()`, `Uninstall()`; eventos `EndScene` (se lanza **antes** del original: la escena sigue abierta → sirve para dibujar encima de todo), `Present`, `PreReset`/`PostReset`; helpers `SetRenderState`/`SetTexture`/`SetTextureStageState`/`SetVertexShader`/`DrawPrimitiveUP`/`Clear` + constantes D3D (`D3DRS_*`, `D3DFVF_*`, `D3DPT_*`…). |
      | Instalación | Un hilo propio (`VCPlugin.StartD3DOverlay`) espera a que exista el device y engancha la vtable. **No** instalar EasyHook desde dentro de otro hook (posible bloqueo en la barrera ACL de EasyHook). Sólo engancha si las entradas de la vtable caen **dentro de `d3d8.dll`** → no puede detourar código aleatorio. |
      `Reset` verificable cambiando la resolución/opciones de vídeo (dispara `PreReset`/`PostReset`) **solo si el slot 14 de la vtable apunta a `d3d8.dll`**; bajo un *shim* de compatibilidad apunta a `apphelp.dll` y el overlay lo omite (`Reset (slot 14) … is not d3d8 (apphelp.dll); skipped.`), así que ahí `EndScene`/`Present` funcionan pero los eventos de reset no se disparan. **GOTCHA**: los call-sites `[reg+0x3C]` de la zona 0x65Dxxx/0x65Exxx son objetos **raster** de RenderWare, no el device; el device se localiza por el global 0x7897A8.
      **Hardening de `Reset` (importante)**: el teardown D3D8 de RenderWare llama directamente a `IDirect3DDevice8::Reset` (`call [device_vtable+0x38]` en `gta-vc.exe` 0x65D8D0) y después libera objetos COM globales (`0x7897A8` device, `0x7897AC`, `0x7897B0`). Un **mod Windowed Mode** que recrea el device al redimensionar la ventana provoca un AV allí (`0x65D8F9`, `mov edx,[eax]` con `[0x7897B0]` inválido) — es la ruta de teardown del juego/mod, **no** código nuestro (nuestro overlay sólo *lee* esos globales). Como el overlay engancha `Reset`, el fallo nativo aflora como *Unhandled Exception* managed. Mitigaciones aplicadas: (1) el **state block `D3DSBT_ALL`** se **libera antes** de `Reset` y se **recrea después** (`ReleaseStateBlock`/`CreateStateBlock` — un state block es un recurso del device); (2) tras `Reset` se **refresca el puntero del device** desde la global (0x7897A8) y se **re-bind**ean los métodos de dibujo (`RebindDeviceMethods`); (3) **interruptor** sin recompilar: el overlay está **DESACTIVADO por defecto** (`D3D8Overlay.RuntimeEnabled` arranca en `false`) y se activa con `GTASDK_D3D8_OVERLAY=1`/`on`/`true` **o** el fichero `d3d8_overlay.on` junto a `GTASDKNET.dll`; `=0`/`off`/`false` o `d3d8_overlay.off` lo fuerzan a off (si hay ambos marcadores gana el `.off`). El hilo de instalación se lanza siempre desde `VCPlugin.PluginInit` (una vez por proceso) pero no engancha nada si está desactivado. El smoke imprime el estado real al arrancar (`D3D8: instalado|pendiente (hilo de instalacion)|desactivado (por defecto)`); antes imprimía `overlay=False` porque leía `Installed` en el ctor, antes de que el hilo de instalación terminara.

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
- [x] **Harness de pruebas portado al repo** como `GTASDKNET.Tests` (xUnit, net48/x86, 70 tests; los checks que necesitan `gta-vc.exe` se saltan si no está) y `GTASDKNET.Smoke` en partida.
- [x] **Generador de `Generated/`** publicado en `tools/Generator` (net8, fuera del `.slnf`): un JSON por tipo en `tools/Generator/spec/`, emisor determinista (LF y salto final) y `--check` en CI ("regenerar = diff vacío"). Reproduce byte a byte los 10 ficheros de `Generated/ViceCity`; el único cambio fue normalizar el salto de línea final. No se referencia desde el runtime.
- [x] Migrar a SDK-style csproj (Fase 1) y empaquetar como NuGet (Fase 2: `GTASDK.NET.VC` + plantilla).
- [x] README con quickstart y ejemplos reales.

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

- [x] `VCTerritory/` — **territorios de pandillas estilo GTA:San Andreas en Vice City**: la zona aparece **morada en el radar y en el mapa**, con borde luminoso en el mundo y mecánica de captura. Proyecto independiente (`VCTerritory.net.dll`), añadido a la solución.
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

### Último — III y SA
- [ ] Reutilizar todo lo anterior en III y SA (clases + detección de build + eventos + input + scripting).

---

## 7. Modernización (`MODERNIZATION AND FUTURE.md`) — estado

| Fase | Estado | Dónde vive |
|---|---|---|
| 0 — diagnóstico | hecha | `Base/Diagnostics.cs`, `tools/CrashTest/`, `docs/reportar-bug.md` |
| 1 — build moderno | hecha | csproj SDK-style, `Directory.Build.props/.targets`, `.slnf` |
| 2 — distribución | hecha | `pack.ps1`, `packaging/`, `templates/`, `docs/instalacion.md` |
| 3 — tests + CI | hecha | `GTASDKNET.Tests/`, `GTASDKNET.Smoke/`, `.github/workflows/ci.yml`, `release.ps1` |
| 4 — API de entrada | hecha | `Base/Game*.cs`, `Base/IPlugin.cs`, `Base/Settings.cs`, `Base/PluginGraph.cs`, `docs/fachada-game.md` |
| 6 — rendimiento | hecha | eventos sin asignaciones (`Base/InvocationListCache.cs`, `Base/FunctionPointerCache.cs`), Roslyn fuera de proceso (`Base/SourceCompiler.cs`), medida en partida (`GTASDKNET.Smoke`) |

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
  `GTASDKNET.Tests/AllocationTests.cs`: **0 B/evento** con 3 suscriptores (antes ~24 B).
- **Delegados nativos cacheados** (`Base/FunctionPointerCache.cs`): `Memory.CallFunction<T>` llamaba a
  `Marshal.GetDelegateForFunctionPointer` en cada uso, y eso crea un delegado nuevo (más su stub de
  marshalling) por llamada: `CFont.PrintString`, `CFont.GetStringWidth`, `CSprite2d.DrawRect`,
  `CPed.FindPlayerPed`... lo hacían en cada frame de `Draw`. Ahora se cachea por
  (tipo de delegado, dirección) en un diccionario `[ThreadStatic]` (tope 256 entradas), y
  `CallVirtualFunction` re-lee el slot de la vtable y cachea por la dirección destino (un vtable
  parcheado se sigue respetando). Medido: **0 B/llamada** (antes ~40 B).
- **Benchmark en partida**: `GTASDKNET.Smoke` mide las asignaciones gestionadas de 120 frames de
  juego real (tras 60 de warmup y sólo cuando ya terminaron las comprobaciones) con
  `GC.GetAllocatedBytesForCurrentThread()` y las reporta como `asignaciones en juego: N B en 120
  frames (X B/frame)`. Es la cifra que incluye el SDK + el HUD de los mods cargados.
- **Roslyn fuera de proceso** (`SourceCompiler`): las fuentes `.cs` en caliente ya **no** están
  limitadas a C# 5. `SourceCompiler` busca, por orden, `GTASDK_CSC` (override), el `csc.exe` de
  Roslyn de Visual Studio/MSBuild (`…\MSBuild\Current\Bin\Roslyn\csc.exe`, corre sobre .NET
  Framework) y el `csc.dll` del .NET SDK (vía `dotnet exec`, el más nuevo). Compila a un `.dll`
  temporal con `/langversion:latest`, lo carga con `Assembly.Load(bytes)` y borra el directorio.
  **A propósito NO se carga Roslyn dentro de `gta-vc.exe`**: sus dependencias
  (`System.Collections.Immutable`, `System.Memory`, `System.Runtime.CompilerServices.Unsafe`)
  chocarían sin binding redirects (no hay `gta-vc.exe.config`) y reventaría el arranque. Si no hay
  toolchain se usa el `CSharpCodeProvider` del Framework (C# 5) y se avisa; si el toolchain existe
  pero no arranca, también se cae al fallback. `SourceCompiler.CSharpCompilerName` se escribe en el
  log al arrancar (`in-memory C# compiler: …`). VB sigue con `VBCodeProvider`.

### Fase 2 — detalles que no son obvios

- **Dos `Deploy`, mismo contrato.** El del repo (`Directory.Build.targets`) sirve a los mods del
  ejemplo y copia solo el plugin + `GTASDKNET.dll`. El del paquete
  (`packaging/GTASDK.NET.VC/build/GTASDK.NET.VC.targets`) copia **todo** el output (plugin,
  `GTASDKNET.dll`, `EasyHook*.dll`, `System.*.dll`) porque un mod externo no tiene el runtime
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
  `_GTASDKCopyNativeRuntime` las copia a `$(TargetDir)`. Sin `EasyHook32.dll` los hooks no arrancan.
- **GOTCHA: MSBuild build server.** Si reempaquetas con la **misma versión** y pruebas en el mismo
  proyecto, el server reutiliza la evaluación vieja del paquete: `dotnet build-server shutdown` +
  borrar `obj/` (o subir la versión). No es un problema del usuario final.
- **Plantilla:** los símbolos se llaman `Author`/`Game`, así que las opciones son `--Author` y
  `--Game`. Con el símbolo en minúscula, `dotnet new` lo expone como `--param:author`.
- **Probar el paquete sin publicar:** `artifacts/` como fuente local en el `nuget.config` del mod.
  El criterio de aceptación (Fase 2) es `dotnet new` → `dotnet build` → `-t:Deploy` → el log
  muestra el plugin cargado.

### Fase 3 — detalles que no son obvios

- **`GTASDKNET.Tests` (xUnit, net48, x86, 68 tests):** `dotnet test GTASDKNET.Tests\GTASDKNET.Tests.csproj`.
  Porta los checks de los harnesses de `%TEMP%` que no necesitan el juego (memoria, layouts,
  SCM, math, `Addr`, manifiesto, diagnóstico, `SourceCompiler`). Los que sí necesitan el
  ejecutable (fingerprint, bytes de las funciones enganchadas) buscan `GTASDK_VC_EXE` y, si no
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
- **`GTASDKNET.Smoke`** sustituye el "probar a mano bloque por bloque" para lo que solo se ve en
  partida: cuenta eventos por frame (`GameTick`, `GameProcess`, `Draw`, `DrawHud`,
  `ProcessScripts`), comprueba el overlay D3D8 (`EndScene`/`Present`) y crea **un vehículo de cada
  subtipo** vía `CVehicle.Create` (`landstal`/`pcj600`/`speeder`/`maverick`/`chopper`/`deaddodo`;
  regla dura 12) y valida `CMessages` (utilidades de cadena + que `AddBigMessage`/`AddMessage`
  conservan el puntero de nuestro buffer persistente) y mide las asignaciones de 120 frames reales
  (tras 60 de warmup), todo al log.
  Se activa con `GTASDK_SMOKE=1` (a los ~60 frames de estar jugando) o con **F7**. El veredicto
  `SMOKE OK`/`SMOKE FAIL` **sale al final**, después de la sonda de asignaciones (avisa antes con
  `midiendo asignaciones: …`): hay que dejar el juego corriendo unos segundos tras la última
  comprobación. Lo que no se puede automatizar sin tocar la partida del jugador (guardar/cargar,
  cutscenes, wasted/busted) se lista en el log como manual.
- **CI** (`.github/workflows/ci.yml`, `windows-latest`): build del `.slnf` + tests + smoke con
  `-warnaserror`, `dotnet test`, `gen-api.js` **y fallo si `api.json`/`api-data.js` cambian**, y
  `pack.ps1` con los `.nupkg` como artefacto. `GTASDKLoader` **no** se compila en CI (`v141` y
  `10.0.17763.0` no están en la imagen).
- **`release.ps1 -Version X.Y.Z`**: exige árbol limpio y `master`, pasa los tests, empaqueta,
  deja `artifacts\GTASDK.NET.VC-<versión>.zip` (runtime + loader si existe + mods) y con `-Tag`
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
  inlining y devolvería `GTASDKNET` si el JIT no inlinea `Get<T>()`. Si la clase vive en otro
  ensamblado, `Settings.Get<T>("MiMod")`. El JSON se parsea con un lector propio
  (`Base/Json.cs`, admite comentarios) porque dentro del juego una dependencia que no resuelve es
  un `FileNotFoundException` en el arranque. Un fichero mal formado o una clave desconocida se
  avisa y se siguen usando los defaults.
- **`PluginGraph`** (público y testeado, como `PluginManifest`) resuelve `Priority`/`DependsOn`
  antes de construir nada: filtrado iterativo (una dependencia que se cae arrastra a sus
  dependientes) y luego orden estable por prioridad con la regla "dependencia antes que
  dependiente". Una dependencia de sí mismo se ignora (typo, no deadlock).
- **Ejemplo del criterio de aceptación**: `VCGameDemo/` (F6 = dinero + blip, Shift+F6 = curar),
  escrito solo con `Game.*` + `Settings`, desplegado por el `Deploy` normal. `GTASDKNET.Smoke`
  comprueba la fachada y el ciclo `IPlugin` en partida (`CheckLifecycle`/`CheckFacade`).

