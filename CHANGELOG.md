# Changelog

Formato basado en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/).
El proyecto usa versionado semántico para los paquetes (`GTASDK.NET.VC`).

## [Sin publicar]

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
  `GTASDK_LOG=0`).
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
  `GTASDK_GAME_FOLDER`; `-Once`, `-NoLaunch`, `-NoRestart`, `-Smoke`, `-Project` y `-GameExe`.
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
- **Smoke guiado**: `GTASDK_SMOKE=guided` no ejecuta la batería automática; imprime el checklist y
  registra `RestartGame`, `MissionStart/End`, transiciones de cutscene y del estado del jugador,
  `Wasted`/`Busted`, y el aviso de cada `GTAVCsf#.b` recién escrito. **F7** muestra el estado
  acumulado y `Shutdown` escribe el resumen.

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
  `FINAL.md`). El plan de modernización se mueve a `docs/plan-modernizacion.md`.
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
- **Medición en partida**: `GTASDKNET.Smoke` reporta `asignaciones en juego: N B en 120 frames
  (X B/frame)` medido con `GC.GetAllocatedBytesForCurrentThread()` sobre frames reales, con todos
  los mods cargados. El veredicto `SMOKE OK`/`SMOKE FAIL` se imprime **después** de la sonda (antes
  salía primero y el log se quedaba sin el número si se cerraba el juego al verlo).

### Cambios

- **Fuentes `.cs` en caliente con C# moderno (Roslyn).** `SourceCompiler` compila con el
  `csc.exe` de Roslyn de Visual Studio/MSBuild o con el `csc.dll` del .NET SDK (`dotnet exec`),
  fuera del proceso del juego, con `/langversion:latest`. Si no hay toolchain se usa el
  `CSharpCodeProvider` del Framework (C# 5) y se avisa. `GTASDK_CSC` permite forzar un compilador
  concreto. El compilador en uso se escribe en el log al arrancar (`in-memory C# compiler: …`).
  No se carga Roslyn dentro de `gta-vc.exe`: sus dependencias chocarían sin binding redirects.
- **Listas enlazadas del juego validadas** (Fase 5.3): `Memory.IsValidPointer`,
  `Memory.TryReadPointer(addr, targetSize)` y el walker común `Memory.WalkLinkedList` (corta en
  null, puntero corrupto, ciclo y tope). `CPtrList.Nodes()`, `CEntryInfoList.Nodes()` y
  `CTheScripts.ActiveScripts()` los usan; `CPtrNode`, `CEntryInfoNode`, `CRunningScript` y
  `CStreamingInfo` exponen `IsValid` y `Next`/`Previous` seguros.
- **Generador de `Generated/`** (`tools/Generator`) con modo `--check` en CI.

## [1.2.0]

- Overlay D3D8 **opt-in** (`GTASDK_D3D8_OVERLAY=1` o fichero `d3d8_overlay.on`), desactivado por
  defecto por su interacción con mods de ventana.
- Endurecimiento de `Reset` del overlay (state block liberado/recreado, re-bind del device).
- `GTASDKNET.Tests` (xUnit, net48/x86) y `GTASDKNET.Smoke` en partida; CI con build
  `-warnaserror`, tests, docs de API y paquetes.
- Paquete `GTASDK.NET.VC` + plantilla `dotnet new gtasdk-vc-plugin`.
