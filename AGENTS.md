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
packages/                  ← NuGet restore (gitignored, ya restaurado)
```

**Flujo de arranque:** `GTASDKLoader.dll` (inyectado) → `GTASDK.Main.Init()` → `PluginsLoader` (lee `<carpeta>\*.net.dll`, `*.cs`, `*.vb`) → `PluginInit()` 1× por tipo base → ctor de cada plugin → hook de tick → evento `GameTicking`.

**Despliegue real (importante):**
- Carpeta de plugins = `C:\Users\ete\Documents\gtasdk\GTAVC\GTASDK.NET\` (VC) y `...\GTA III\mss\GTASDK.NET\` (III).
- `VCTest` Debug escribe `VCTest.net.dll` **directo en `GTAVC\GTASDK.NET\`**. `GTASDKNET.csproj` Debug escribe en `GTA III\mss\GTASDK.NET\`.
- El juego carga `*.net.dll` (convención: **el plugin precompilado debe llamarse `X.net.dll`**), o fuentes `.cs`/`.vb` compiladas en caliente.

---

## 2. Compilar (obligatorio leer)

```powershell
$MSB = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
$REF = "C:\Users\ete\AppData\Local\Temp\opencode\nf48\build\"   ← ver aviso abajo
& $MSB GTASDKNET\GTASDKNET.csproj /p:Configuration=Debug /p:OutputPath=bin\Debug\ /p:TargetFrameworkRootPath="$REF" /v:quiet /nologo
```

- **Este PC no tiene el targeting pack de .NET Framework 4.8** → sin `TargetFrameworkRootPath` sale `MSB3644`. Referencias ya descargadas en `...\Temp\opencode\nf48\build\` (paquete `Microsoft.NETFramework.ReferenceAssemblies.net48`). Si esa carpeta ya no existe, descargarla de nuevo (nuget.org, es un .zip) o instalar el *Developer Pack* de .NET 4.8.
- Config **Debug compila, Release también** (Release necesitaba `/unsafe`; ya está en el csproj).
- Si NO quieres tocar las carpetas de despliegue, pasa **siempre** `/p:OutputPath=bin\X\`.
- Para validar consumidores: `VCTest`, `IIIExample`, `SAExample`, `VCVBExample` compilan todos.

**⚠️ El csproj es estilo viejo: al añadir un archivo .cs hay que meter `<Compile Include="..." />` a mano o no se compila.**

---

## 3. Convenciones para escribir código aquí

- **Clases por juego**: `namespace GTASDK.ViceCity` / `.III` / `.SanAndreas`. Raíz `GTASDK` (`Memory`, `Scripting`, `Main`, atributos).
- **Entidades = `partial class` con `public int BaseAddress`** + ctor `(IntPtr)`. Dos mitades:
  - `ViceCity/CPed.fields.cs` (mano) y `Generated/ViceCity/CPed.Fields.cs` (offsets) → **el generado usa `// Nombre at offset 0xNN`, const `_Size`, y `MethodImpl(AggressiveInlining)` en cada getter/setter**. Respeta ese patrón exacto.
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
8. `SourceCompiler` usa `csc.exe` del Framework → **las fuentes `.cs` en caliente son C# 5** (sin interpolación, `nameof`, expression-bodied). Un plugin precompilado `X.net.dll` puede usar C# moderno.
9. No modifiques `GTASDKLoader/` salvo que el arranque se rompa: es lo único que arranca el SDK.

---

## 5. Estado real de la cobertura VC vs plugin-sdk

**Existe hoy (VC):** `CEntity`, `CPlaceable`, `CPhysical`, `CPed`, `CCivilianPed`, `CVehicle`, `CAutomobile`, `CWorld`, `CStreaming`, `CStreamingInfo`, `CRunningScript`, `CMessages`, `CHud`, `CWeather`, `CGame`, `CMatrix`, `CPopulation`, `Scripting` (+ enum `ScriptCommands`), `CVector/CVector2D/CRect`.

**No existe (prioridad para "VC = plugin-sdk"):**
1. `CPad`, `CTimer`, `CCamera`/`CCam`, `CPlayerPed`/`CPlayerInfo`, `CWeapon`/`CWeaponInfo`, `CObject`.
2. `CPedStats`, `CPedIntelligence`/`CTask*`, `CEventHandler`, `CCarCtrl`, `CPopulation` completo, `CReferences`.
3. `CRenderer`, `CModelInfo`/`CVehicleModelInfo`/`CBaseModelInfo`, `CTxdStore`, `CVisibilityPlugins`.
4. `CCollision`/`CColModel`/`CColPoint`, `CPathFind`, `CRadar`, `CZone`, `CGarages`, `CScene`.
5. `CFont`, `CText`, `CRGBA`, `CSprite2d`, `CScreen`, `CMenuManager`, `CPauseMenu` (dibujo/overlay).
6. `CTheScripts` (+ globals/locales), `CCheat`, `CProjectileInfo`, `CExplosion`, `CFire`/`CFireManager`.
7. `CAudio`/`CAudioEngine`, `CAnimManager`, `CQuaternion`/`CRwMat`, `CBox`/`CLine`.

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
- [ ] Catálogo en `PluginEventsManager` (o `GameEvents`): `InitGame`, `GameTick` (ya existe), `Draw`/`DrawAfterFade`, `ProcessScripts`, `MissionStart/End`, `Wasted/Busted`, `Keyboard(key, up)`, `PreReset/PostReset` (D3D), `ExitGame` (liberar hooks).
- [ ] Desuscripción/limpieza y des/habilitar plugin en caliente.

### Fase C — Input
- [ ] `CPad` (estados de mando/teclado del juego) en vez de `GetKeyState` de Windows.
- [ ] Detección down/up/repeat real (`IsKeyJustPressed`; hoy F5 dispara cada frame).

### Fase D — Scripting
- [ ] `Invoke<opcode>(...)` tipado en vez de `params object[]`.
- [ ] Strings y variables globales/locales como argumentos; resultado del comando.
- [ ] `CTheScripts`: `Globals[]`, `Locals[]`, `StartNewScript`, lista de threads.

### Fase E — Clases plugin-sdk para VC *(el grueso del trabajo)*
- [ ] Bloque 1: `CPad`, `CTimer`, `CCamera`, `CPlayerPed`/`CPlayerInfo`, `CWeapon`/`CWeaponInfo`, `CObject`.
- [ ] Bloque 2: `CPedStats`, `CPedIntelligence`/`CTask`, `CEventHandler`, `CCarCtrl`, `CReferences`, `CPopulation` completo.
- [ ] Bloque 3: `CRenderer`, `CModelInfo`/`CVehicleModelInfo`, `CTxdStore`, `CVisibilityPlugins`.
- [ ] Bloque 4: `CCollision`/`CColModel`/`CColPoint`, `CPathFind`, `CRadar`, `CZone`, `CGarages`, `CScene`.
- [ ] Bloque 5 (presentación): `CFont`, `CText`, `CRGBA`, `CSprite2d`, `CMenuManager`, `CPauseMenu`, overlay D3D9.
- [ ] Bloque 6: `CTheScripts`, `CCheat`, `CProjectileInfo`, `CExplosion`, `CFire`, `CAudio`, `CAnimManager`.
- [ ] Completar `CStreaming` (faltan `HasModelLoaded`, `RemoveModel`, `SetModelAsDeleted`, `RequestSpecialModel`…) y `CWorld` (`Remove`, `FindPlayer`, iteración).

### Fase F — `Memory` ampliado
- [ ] `Patch` con `IDisposable` (nop/jump/call con revert de bytes originales).
- [ ] `Pattern.Scan(module, "55 8B EC ?? ...")`.
- [ ] `ReadDouble`, `ReadIntPtr`, string null-terminated sin longitud fija.
- [ ] Fix conocido pendiente: `GameVersion` es `internal` y solo detecta VC.

### Fase G — Infraestructura de plugins
- [ ] Logging a archivo (hoy `Console.WriteLine`/`Debug`).
- [ ] Config por plugin + uso real de `[PluginInfo]` (`Id`, `Game`, `Description`).
- [ ] Hot-reload (`FileSystemWatcher`), dependencias entre plugins, orden de carga.
- [ ] Aislamiento/restauración de hooks en `ExitGame`.

### Fase H — Tooling
- [ ] **Portar el harness de pruebas al repo** como `GTASDKNET.Tests` (hoy vive en `%TEMP%\opencode\gtasdk-test\Test.cs`, 38 checks: lecturas, bits, NOP, vtable, strings, compilación de plugin, codificación SCM). Se compila con Roslyn csc y `/platform:x86`.
- [ ] Publicar el generador de `Generated/*.cs` como proyecto de consola (lee JSON de offsets y emite los partials).
- [ ] Migrar a SDK-style csproj / NuGet (`GTASDK.NET` + `.VC`).
- [ ] README con quickstart y ejemplos reales.

### Verificación en partida (bloqueante antes de dar por cerrada una fase)
- [ ] Cargar `VCTest` en VC: **F5** spawn peatón, **F6** vehículo, **F7** clima.
- [ ] Comprobar que **los cutscenes siguen funcionando** (el hook del tick debe llamar al original).
- [ ] Probar 2 plugins a la vez → `GameTicking` debe dispararse **1 vez** por frame.

### Último — III y SA
- [ ] Reutilizar todo lo anterior en III y SA (clases + detección de build + eventos + input + scripting).
