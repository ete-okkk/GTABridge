# GTABridge.Gameplay — bitácora de implementación

> **Nota (2026-12-06):** los nombres de mods de prueba que aparecen en esta bitácora son los
> arneses internos con los que se validó cada fase. No forman parte del release ni se documentan
> como ejemplos: el zip de jugador solo lleva el loader y el runtime.

> **Documento vivo.** Cualquier agente que trabaje en `GTABridge.Gameplay` debe leerlo antes de
> tocar código y actualizarlo al terminar. El plan y el contrato viven en [`PLAN.md`](../PLAN.md);
> aquí van el estado real, los planos, los retos encontrados y lo que falta por validar.
>
> **Estado (2026-12):** **Fase 0 y Fase 1 `Verified` en partida.** La Fase 0 confirmó el ped con
> M4, el blip, el texto y la limpieza. La Fase 1 confirmó el área de territorio en radar/mapa,
> la captura, el coche (`infernus`) y la limpieza de **U** (blips de ped, coche y territorio
> incluidos). **Fase 2 cerrada en partida (2026-12):** `MissionScope` (el taxi, su blip y el modelo
> se liberan solos a los 6 s), `Roads` (nodo y rumbo) y `Zone.At` (`STREET3`, `LEVEL_BEACH`,
> densidades 10/12). El tour **G** quedó cerrado: `MapObject`, `Pickup`, `Stats`, `Audio`,
> `Camera`, `Fx` y `Hud` están `Verified` (log y confirmación visual). El lote **B** quedó
> **cerrado y `Verified`** el 2026-12-03 con la demo 0.4.6: `Gang` (9 slots), `Txd` (`intro`),
> `Phone` (5 pulsaciones con timbre y sacudida sincronizados), `Garage` (`open=True closed=True`)
> y `Restart`, sin AV. El único cabo abierto era el timbre de la cabina, que resultó ser la fase
> de 1880 ms de `CPhoneInfo::Update` (§5.22), no la reutilización. La demo **0.5.3** añade el
> lote de vehículos especiales con **V** (`Rc`, `Heli`, `Boat`, `Plane`, `Tank`) y quedó
> **cerrado y `Verified`** en partida el 2026-12-03: helicóptero, barco, `deaddodo` y tanque
> visibles, barco flotando tras corregir la detección de agua (§5.26) y sin AV. Tests puros en
> verde (140). **Catálogo tipado (Fase 0) cerrado en partida** (§5.27, §6.10): `tools/CommandGen`,
> tabla de los 1.436 nativos, `Native`, 46 enums, `Model`/`WeaponModel`/`ObjectModel`/`ZoneKey`/`GxtKey`
> y el lote **P** de la demo 0.6.0, validado en partida el 2026-12-03
> (`gtasdk-2026-12-03_170944.log` y revalidación visual con el M4 cargado en
> `gtasdk-2026-12-03_171725.log`) sin AV. Los
> métodos del catálogo que la demo no ejercita siguen `Implementado`, no `Verified`.
>
> **Fase 2 del catálogo (cutscenes y clases restantes, PLAN §2.2) cerrada en partida el
> 2026-12-04** (`gtasdk-2026-12-04_113654.log`, demo 0.8.1): §6.14. Después de la pasada,
> `VCGameplayDemo` se redujo a la **0.9.0** (ejemplo mínimo **F9**/**U**) porque los tours de
> las fases 0–3 chocaban con **W**/**A**/**S** y mantenían pruebas viejas mapeadas al arrancar.
>
> **Arnés de cutscene F10 (0.9.3) validado en partida el 2026-12-04**
> (`gtasdk-2026-12-04_231138.log`): modelos precargados, grupo con 4 jerarquías y todos los
> opcodes de `Cutscene`/`CutsceneObject`/`Debugger` sin AV; el guard de `0525` convierte un
> nombre inválido en `GameplayException` con la lista de componentes (§5.33). Solo
> `ObjectPath.Start`/`SetSpeed`/`SetPosition` siguen `Generated`.
>
> **Plantilla `dotnet new` y ejemplo `.cs` suelto cerrados en partida el 2026-12-05** (§6.16,
> `gtasdk-2026-12-05_120344.log`): el `.cs` se compila en memoria, crea ped + M4 + blip y
> `MissionScope` los limpia a los 15 s (`Ped(invalid)`/`Blip(invalid)`). La pasada destapó que el
> reloj de juego retrocede al cargar partida (§5.34): `GameplayRuntime.NowMilliseconds` es ahora
> monótono. `Blip.Remove` acepta el handle `0` (el primero de la partida).
>
> **Ámbito:** GTA Vice City **1.0 EN**, net48, x86, C# 7.3. III y SA siguen congelados.

---

## 1. Reglas para agentes

1. **Leer primero** [`../PLAN.md`](../PLAN.md) y este documento.
2. **No cambiar L0/L1.** Los wrappers (`CPed`, `CVehicle`, `CStreaming`, `Memory`) y la fachada
   `Game` conservan sus firmas. `GTABridge.Gameplay` es aditivo y vive por encima.
3. **Un solo namespace nuevo:** `GTABridge.Gameplay`.
4. **No ocultar el dominio.** `Ped.Create`/`Car.Create` no piden modelos. Comprueban que estén
   cargados y lanzan un error con el remedio.
5. **Nada de `async`/`Task`** en el bucle del juego. El runtime es `IEnumerator` + `Wait`.
6. **Todo corre en el hilo del juego.** Si una ruta nueva puede llamarse desde otro hilo, pasa
   por `GameplayRuntime.EnsureGameThread()`.
7. **Una AV nativa no se captura** con `try/catch` en .NET 4: valida punteros, modelos, pools y
   argumentos antes de llamar a nativo.
8. **Cada cambio se cierra con:**
   `dotnet build GTABridge.Managed.slnf -warnaserror` y
   `dotnet test GTABridge.Tests\GTABridge.Tests.csproj`.
9. **Una fase se cierra en partida**, no solo compilando. Si no lo has probado dentro de
   `gta-vc.exe`, su estado es `Implementado`, nunca `Verified`.
10. **Actualiza este documento** con el reto, el plano o el aprendizaje que haya aparecido.

---

## 2. Estado actual

| Pieza | Archivo | Estado |
|---|---|---|
| Puente de opcodes con salidas tipadas | `GTABridge/Gameplay/ScriptCall.cs` + `ScriptCommands.cs` | **Verified** (salidas `float`/`int` y condiciones) |
| `GameplayException` | `GTABridge/Gameplay/GameplayException.cs` | Implementado |
| Guardia de hilo, reloj y resolución de pools | `GTABridge/Gameplay/GameplayRuntime.cs` | Implementado (`Ped`, `Car`, `Object`) |
| `Model` / `Streaming` | `Model.cs`, `Streaming.cs` | **Verified** (`male01` ya cargado; `infernus` con `Pump` en partida) |
| `Script` / `Wait` | `Script.cs`, `Wait.cs` | **Verified** (demo y reinicio/limpieza) |
| `Ped` | `Ped.cs` | Núcleo y subconjunto de la demo **Verified**; el resto del catálogo, `Implementado` |
| `Car` | `Car.cs` | Núcleo y subconjunto de la demo **Verified**; el resto del catálogo, `Implementado` |
| `Player` | `Player.cs` | **Verified** (dinero, vida y búsqueda leídos en la demo) |
| `Blip` + `BlipColor` | `Blip.cs` | **Verified** (creación, color, handle y `Remove`) |
| `MapObject` | `MapObject.cs` | **Verified** en el tour: `barrel1` creado con posición y limpieza; el resto del catálogo, `Implementado` |
| `Sphere` / `Pickup` | `Sphere.cs`, `Pickup.cs` | `Sphere` **Verified**; `Pickup.CreateMoney`, blip y limpieza **Verified** en el tour; recogida y resto del catálogo, `Implementado` |
| `World` / `Clock` / `Camera` / `Fx` | `World.cs`, `Clock.cs`, `Camera.cs`, `Fx.cs` | `World.GroundZ` y `Clock` **Verified**; `Camera.Shake`/`IsPointOnScreen` y `Fx.Corona` **Verified** visualmente en el tour |
| `Text` / `Hud` | `Text.cs`, `Hud.cs` | `Text` núcleo **Verified**; `Hud.ShowHelp` **Verified** visualmente en el tour |
| `Stats` / `Audio` | `Stats.cs`, `Audio.cs` | `Stats` (lecturas) y `Audio.PlayMissionPassedTune` **Verified** en el tour; escrituras y resto del catálogo, `Implementado` |
| `Territory` / `TerritoryManager` | `Territory.cs`, `TerritoryVisual.cs` | **Verified**: área en radar/mapa, captura, blips y limpieza |
| `Blip` (handle/índice) | `Blip.cs` | **Verified**: handle empaquetado separado del slot y `Remove` |
| `MissionScope` + `ScriptContext` | `MissionScope.cs`, `ScriptContext.cs` | **Verified** en partida: el taxi, su blip y el modelo desaparecieron a los 6 s sin `Delete`; `CleanupMode.MarkAsNoLongerNeeded` y `Keep` por entidad verificados el 2026-12-04 (§6.15) |
| `Roads` / `Zone` | `Roads.cs`, `Zone.cs` | **Verified**: `Roads` devolvió nodo y rumbo (107°) y `Zone.At` la info-zone real (`STREET3`, `LEVEL_BEACH`, densidades 10/12). Los comandos `Set*` de zona siguen `Implementado` |
| `Gang` / `Garage` / `Restart` / `Phone` / `Txd` | `Gang.cs`, `Garage.cs`, `Restart.cs`, `Phone.cs`, `Txd.cs` | **Verified** (lote **B**, demo 0.4.6: 9 slots de `Gang`, `Txd intro`, 5 pulsaciones de `Phone` con timbre y sacudida sincronizados, `Garage` tipo 19 con `open=True closed=True` y `Restart` sin AV) |
| `Rc` / `Heli` / `Boat` / `Plane` / `Tank` | `SpecialVehicles.cs` | **Verified** (lote **V**, demo 0.5.3, `gtasdk-2026-12-03_103126.log`: RC 010C/0409/046E/04DB, heli 04A2/0564, barco 02D3/0323/02D4, avión 04D2 y tanque 0493, sin AV) |
| `Cutscene` / `CutsceneObject` / `Debugger` | `Cutscene.cs`, `CutsceneObject.cs`, `Generated/Commands/*.g.cs` | **Verified** el 2026-12-04 (demo 0.9.3, `gtasdk-2026-12-04_231138.log`): precarga de modelos, `Load`/`Start`/`Clear`, `SetAnim`, `AttachToBone`/`Component`/`Vehicle`, polvo del heli y `Debugger` sin AV; `AttachToComponent` valida el nombre (§5.33). `ObjectPath.Start`/`SetSpeed`/`SetPosition` siguen `Generated` |
| Ejemplo vertical | *(retirado)* | **Verified** hasta la demo 0.8.1 (fases 0–3 con **U T C R G B V P F Y X N M Q S E A W**); desde la 0.9.0 fue un ejemplo mínimo **F9**/**U** y el proyecto `VCGameplayDemo` se retiró del repo el 2026-12-12 (la evidencia queda en los logs) |
| Tests puros | `GTABridge.Tests/GameplayTests.cs` | En verde (134 casos totales, 18 de gameplay) |

**Fase 1 cerrada en partida (2026-12).** La demo confirmó el área del territorio en radar/mapa
(relleno con alpha y borde), la captura tras salir/entrar, el coche con streaming explícito y la
limpieza completa con **U**: ped, coche, sus blips, el área y el blip del territorio. También
confirmó que un coche creado aparte por `VCVehicleSpawner` (el `infernus` rojo de la captura) no
se toca, que es lo correcto: cada mod limpia lo suyo.

Queda para las siguientes fases migrar el catálogo a `tools/CommandGen` y ejercitar en partida
las clases que la demo no toca (`MapObject`, `Pickup`, `Stats`, `Audio`, `Fx`, `Camera`,
`Hud`, `Gang`, `Garage`, `Restart`, `Phone`, `Txd`, `Rc`...). La firma de cada opcode se contrasta
con la librería de Sanny Builder VC (ver §4.9), pero la validación real sigue siendo en partida
(regla 9).

**Fase 2 cerrada en partida (2026-12).** El lote nuevo (`MissionScope`, `Roads`, `Zone`, `Gang`,
`Garage`, `Restart`, `Phone`, `Txd`, `Rc`/`Heli`/`Boat`/`Plane`/`Tank`) compila y los tests puros
pasan. `MissionScope` es la pieza central: las entidades, blips y modelos creados dentro de un
`using (MissionScope.Begin(...))` se limpian solos, por script, sin `finally`. La pasada de **R**
confirmó el taxi en el nodo, la limpieza automática a los 6 s y la zona real (`STREET3`); el fallo
de `Zone.At` tomando un puntero por un índice quedó documentado en §5.18. `Gang`, `Garage`,
`Restart`, `Phone` y `Txd` se cerraron en el lote **B**; los vehículos especiales se cerraron en
la pasada **V** de 0.5.3 (§6.9).

---

## 3. Mapa de archivos

```
GTABridge/Gameplay/
  GameplayException.cs   errores con remedio (modelo, handle stale, hilo, modelo inexistente)
  GameplayRuntime.cs     hilo del juego, reloj, ResolvePed/Vehicle/Object, HandleFor
  ScriptCall.cs          Run/Condition/Call + IntAt/FloatAt sobre el puente de opcodes
  Model.cs               nombre <-> id, tipo, IsPed/IsVehicle/IsLoaded
  Streaming.cs           RequestModel / HasModelLoaded / LoadModel / ReleaseModel
  Ped.cs                 handle y catálogo de ped: vida, armas, tareas, coche, condiciones
  Car.cs                 handle y catálogo de vehículo: salud, colores, AI, pruebas, blip
  Player.cs              jugador: dinero, búsqueda, control, armas, skin, warps
  MapObject.cs           objetos dinámicos: crear, mover, física, rotación, borrar
  Blip.cs                BlipColor/BlipDisplay + blips de coord, entidad, pickup y corto alcance
  Sphere.cs              ADD_SPHERE / REMOVE_SPHERE
  Pickup.cs              CREATE_PICKUP / CREATE_PICKUP_WITH_AMMO / CREATE_MONEY_PICKUP
  World.cs               tiempo, clima, densidad, suelo, línea de visión, explosiones, área
  Clock.cs               hora, minutos, store/restore, time scale
  Camera.cs              restaurar, apuntar, fijar, zoom, shake, fade, widescreen
  Text.cs                Print/PrintBig/PrintHelp/Clear + números
  Hud.cs                 radar, timers, counters, flash, help
  Stats.cs               contadores persistentes y progreso
  Audio.cs               sonidos one-off y loops
  Fx.cs                  explosiones, coronas, gun flash, partículas
  Territory.cs           Territory + TerritoryManager (captura, dueño, blips)
  MissionScope.cs        limpieza automática por script de entidades, blips y modelos
  ScriptContext.cs       script en curso (ambient, por hilo) para aislar scopes
  Roads.cs               RoadNode/StraightRoad y consultas del grafo de tráfico (Path de Sanny)
  Zone.cs                DayOrNight, ZoneInfo, consultas y densidad de zonas
  Gang.cs                GangId y relaciones con bandas
  Garage.cs              GarageType, compra de propiedades y estado de garajes
  Restart.cs             hospital/policía, override del próximo respawn
  Phone.cs               teléfonos públicos (grab, ring on/off)
  Txd.cs                 diccionarios de texturas y sprites del HUD
  SpecialVehicles.cs     Rc, Heli, Boat, Plane, Tank
  Script.cs              runtime de corrutinas, watchdog, restart, shutdown
  Wait.cs                Wait.Frames / Ms / Until / While
```

El `.csproj` del SDK compila cualquier `.cs` bajo `GTABridge\`: no hay lista de `Compile` que
mantener. Los demos de prueba (`VCGameplayDemo`, `VCGameDemo`, `VCGlobalVarDemo`, `VCTest`,
`VCTrainer` y `VCVehicleSpawner`) se retiraron del repo y de `GTABridge.Managed.slnf` el
2026-12-12; `-t:Deploy` ahora solo copia `GTABridge.dll` y `GTABridge.Smoke.net.dll`.

---

## 4. Planos

### 4.1 Puente de opcodes: por qué no vale el diff y cómo funciona ahora

El puente viejo (`Scripting.Invoke`) ejecutaba el opcode y detectaba las salidas comparando
`ScriptParams` antes y después. Tenía dos defectos:

1. **Perdía los `float`**: `ReadScriptParams` leía `int` y construía `ScriptParam(int)`, que pone
   `FloatValue = 0`.
2. **No distinguía una salida de un argumento que cambió**, y una salida con el mismo valor que
   antes no se detectaba.

El puente nuevo es explícito. El wrapper pone un `LocalVar` en la lista de argumentos, el juego
escribe ahí y se lee por índice:

```csharp
int[] locals = ScriptCall.Run(
    ScriptCommands.CREATE_CHAR,
    (int)type, model.Id,
    position.X, position.Y, position.Z,
    new LocalVar(0));           // salida: slot 0 de los 16 locales

int handle = ScriptCall.IntAt(locals, 0);
```

`Scripting.Invoke(short, object[], out int[] localVars)` hace el trabajo:

1. Codifica el comando con `BuildCommand` (tags SCM 1–6 + string de 8 bytes).
2. Bajo `lock (Sync)`, ceroa el `CRunningScript` privado y el buffer de comando.
3. Ejecuta `ProcessOneCommand`.
4. Devuelve `CondResult` y `script.LocalVars` (16 `int`).

Reglas del puente:

- Los locales se ceroan en **cada** llamada: un wrapper no puede asumir que un slot conserva el
  valor de la llamada anterior.
- Usa slots distintos para salidas distintas (`0`, `1`, `2`...). No hay asignación automática.
- Los `float` se leen con `ScriptCall.FloatAt`, que reinterpreta los bits; no los conviertas con
  `(float)int`.
- El puente usa un script privado, no una misión: `UseMissionCleanup = false`. Las entidades
  creadas no se limpian solas; para eso está `Ped.Delete`/`Car.Delete` o el `using` de
  `MissionScope` (fase posterior).

### 4.2 Handles: `Ped`, `Car`, `Blip`

Los handles son `readonly struct` con tres cosas:

```csharp
private readonly bool _bound;   // ¿se construyó de verdad? El default es inválido.
public readonly CPed Raw;       // escape hatch al wrapper
public readonly int Handle;     // handle SCM para los opcodes
```

`_bound` existe porque un `default(Ped)` tiene `Handle == 0`, y el slot 0 de la pool puede ser
un ped vivo. Sin `_bound`, un handle sin asignar parecería válido. Es la misma trampa que un
`IntPtr.Zero` que se interpreta como dirección 0.

`Exists` valida **puntero y pool**:

```csharp
CPool pool = CPools.PedPool;
IntPtr pointer = pool.GetAtRef(Handle);
if (pointer == IntPtr.Zero && Handle < pool.m_nSize)
    pointer = pool.GetAt(Handle);       // por si el handle es índice, no ref
return pointer != IntPtr.Zero && (Raw == null || pointer == Raw.BaseAddress);
```

- `GetAtRef` usa el layout `(index << 8) | flagByte`.
- `GetAt` es el fallback por si el build entrega solo el índice.
- Comparar con `Raw.BaseAddress` detecta un slot reciclado: el handle ya no apunta al mismo ped.

`Ped.From(CPed)` calcula el handle con `CPools.PedPool.GetRef`; si el puntero no está en la pool,
deja `Handle = -1` y `Exists` cae a `Raw.IsValid`.

### 4.3 Streaming: la regla que no se esconde

El orden es siempre el de Sanny:

```csharp
Streaming.RequestModel(Model.Male01);
Streaming.Pump();                      // LOAD_ALL_MODELS_NOW (0x038B)
var ped = Ped.Create(Model.Male01, pos);
```

o, dentro de un `Script`:

```csharp
yield return Streaming.LoadModel(Model.Male01);
```

`LoadModel` no es magia: pide el modelo y devuelve un `Wait.Until` que, en cada frame,
**procesa la cola de streaming** (`Pump`) hasta que el modelo está en memoria. El juego no carga
solo las peticiones hechas por SCM: si no se bombea la cola, `HasModelLoaded` se queda en
`false` para siempre. `Ped.Create` y `Car.Create` **no** llaman a `RequestModel`; comprueban
`CStreaming.HasModelLoaded` y lanzan:

```text
Ped.Create: model male01 is not loaded.
        Inside a Script: yield return Streaming.LoadModel("male01");
        Outside: Streaming.RequestModel("male01");
        Streaming.Pump(); then check Streaming.HasModelLoaded("male01").
```

Esto es deliberado: el modder ve el dominio y aprende el patrón, en vez de que un `Create`
tarde 30 frames y devuelva `null` sin explicación.

### 4.4 Runtime de `Script`: estados, `Wait` y limpieza

`Script` deriva de `VCPlugin` e implementa `IPlugin`, así que el loader lo descubre sin cambios
en `GTABridgeLoader/`. El loader llama `OnTick` una vez por frame en el hilo del juego.

Estados:

```
_started = false  -> primer OnTick: Main() y Push
_started = true   -> Step(): MoveNext hasta un Wait o hasta terminar
_finished = true  -> OnTick no hace nada
```

`Step` mantiene una pila de `IEnumerator` para corrutinas anidadas:

- `yield return null` → `Wait.Frames(1)`, es decir, `wait 0`.
- `yield return Wait.Frames(n)` → espera `n` frames del script.
- `yield return Wait.Ms(ms)` → espera `ms` de `CTimer.TimeInMilliseconds` (se pausa con el juego).
- `yield return Wait.Until(pred)` / `Wait.While(pred)` → evalúa el predicado una vez por frame.
- `yield return otroIEnumerator` → lo apila; cuando termina, el padre sigue en el mismo tick.
- Cualquier otra cosa → `GameplayException` con la lista de lo soportado.

**Watchdog:** `Step` limita a 256 continuaciones por frame. No puede interrumpir un bucle
síncrono del usuario (`while (true) { }` sin `yield`), pero sí detecta una cadena de corrutinas
anidadas que no espera. La regla para el modder: **todo bucle largo lleva un `yield`**.

**Limpieza:** al terminar, fallar o parar la corrutina (`Stop`), `ClearRoutine()` hace `Dispose`
de cada `IEnumerator`. Eso ejecuta los bloques `finally` del usuario, que es donde se borran
peds, coches y blips. Sin `Dispose`, una parada normal se saltaría la limpieza. Antes de
`OnScriptStopped`, `NotifyStopped` cierra los `MissionScope` que dejó abiertos ese script
(§4.10): aunque el modder olvide el `using` o un `yield break` se salte el `finally`, la misión
no filtra entidades.

**Restart/load:** `GameEvents.InitGame` (partida nueva) y `GameEvents.RestartGame` (cargar
partida) invalidan la corrutina: se vacía la pila **sin** `Dispose`, se marca `_started = false` y
el siguiente tick vuelve a llamar a `Main`. No se ejecutan los `finally` porque un `finally` con
opcodes durante la reinicialización de pools y script space es un riesgo de AV; el mundo anterior
ya no existe. La limpieza de estado propio va en `OnRestart`. Los handles viejos quedan stale;
`Exists` los detecta. `GameEvents.GameGeneration` cuenta mundos: si un `Script` no recibió el
evento (por ejemplo porque el catálogo estaba silenciado), `OnTick` ve que la generación cambió y
reinicia la corrutina antes de tocar nada.

**ExitGame:** tampoco se hace `Dispose` de la corrutina. Un `finally` que toque el renderer o la
font durante `CGame::Shutdown` es una AV; la limpieza de cierre pertenece a `Shutdown`, donde el
mod decide. Ojo: `CGame::Shutdown` **no** es solo "cerrar el juego"; también se ejecuta al volver
al menú. El plugin no se descarga, así que la siguiente partida reinicia `Main` (§5.35).

### 4.5 Hilo del juego

`GameplayRuntime` aprende el id del hilo en el primer `GameEvents.GameProcess` o
`RestartGame`. Después:

- **Debug:** `EnsureGameThread` lanza `GameplayException` si se llama desde otro hilo.
- **Release:** avisa una vez con `Diagnostics.Once` y sigue (compatibilidad con mods que ya
  llamaban opcodes desde otros hilos).

Antes de aprender el hilo, el primer llamador se adopta. Eso mantiene los tests puros (que no
tienen juego) y evita falsos positivos en el arranque. **La adopción no marca el runtime como
conectado:** `IsAttached` solo pasa a `true` cuando llega un `GameProcess`/`RestartGame` real. Es
la diferencia entre "sé qué hilo eres" y "detrás hay un `gta-vc.exe` con pools y `CTimer`"; sin
ella, un test que llamaba a `EnsureGameThread` hacía que el siguiente `MissionScope.Cleanup` leyera
direcciones del juego (ver §5.17).

### 4.6 Crear entidades: opcode vs nativo

- **`Ped.Create`** usa `CREATE_CHAR` (0x9A). Es el camino del juego: elige la clase correcta,
   registra el ped en la pool y devuelve un handle SCM. Validamos antes el modelo, el tipo y la
   carga.
- **`Car.Create`** usa `CVehicle.Create` (fábrica nativa del SDK), que elige la subclase correcta
   (`CAutomobile`, `CBike`, `CBoat`, `CHeli`, `CPlane`, `CTrain`) y luego `CWorld.Add`. No imita
   `CREATE_CAR`, que manda los `plane` a `CAutomobile` y revienta (regla 11 del AGENTS).
- **`MapObject.Create`** usa `CREATE_OBJECT` (0x107); **`Pickup`** y **`Sphere`** usan sus
   opcodes porque no hay una fábrica nativa equivalente. Todos validan modelo/carga antes.

### 4.7 Blips: la trampa del frame de creación

`Blip.Exists` lee `CRadar::ms_RadarTrace[i].m_bInUse`. El juego no pone ese byte a 1 hasta el
frame siguiente, así que un blip recién creado se veía como `Blip(invalid)` aunque el radar lo
estuviera dibujando. El handle guarda `_createdFrame = CTimer.FrameCounter` y `Exists` concede
un frame de gracia:

```csharp
if (CTimer.FrameCounter <= _createdFrame + 1)
    return true;
return CRadar.GetTrace(Index).m_bInUse != 0;
```

El campo `_bound` sigue siendo obligatorio: `default(Blip)` no debe parecer válido. La misma
regla aplica a cualquier handle nuevo que se apoye en un estado que el juego actualiza en el
siguiente tick.

### 4.8 `Territory` y `TerritoryManager`

La mecánica del antiguo mod `VCTerritory` es ahora una clase normal; el dibujo vive aparte:

- `Territory` guarda `Name`, bounds, `Owner`, `CaptureProgress`, `CaptureSeconds`,
  `DecayFactor` y `RequireEntry`. `Update(position, deltaSeconds)` devuelve
  `Entered/Left/Capturing/Decaying/Captured` y dispara `Captured`.
- `Territory.CreateAround` crea un cuadrado; `Territory.FromZoneAt` lee la info-zone real con
  `CTheZones.FindInformationZoneForPosition` y el `CZone` (stride 0x38, bounds `float`).
- `TerritoryManager` actualiza varios territorios con un solo `Update`, reenvía `Captured`,
  crea/quita blips y expone `PlayerOwned`/`EnemyOwned`.
- `RequireEntry` reproduce el comportamiento del mod: aparecer dentro no captura; hay que
  entrar desde fuera. La primera llamada a `Update` solo inicializa el estado.
- **Overlay (radar/mapa):** `TerritoryVisual` (interno) se suscribe a `GameEvents.DrawHud` y
  `GameEvents.DrawMenuMap` la primera vez que un territorio llama a `ShowOverlay()`. Dibuja el
  área real (`MinX..MaxY`) recortada al círculo del radar y proyectada sobre el mapa grande, con
  `FillColor`/`EdgeColor` (alpha incluido) y borde opcional. El radar rota con la cámara y el mapa
  usa el espacio de `CRadar::InitFrontEndMap`; no hay hook de `DrawYouAreHereSprite` ni fallback
  D3D8.
- `TerritoryManager.AddAround` activa el overlay por defecto; `Add` lo deja apagado salvo que se
  pida. `Dispose`/`Remove` apagan overlay y blip.
- El borde 3D con `C3dMarkers` y las partículas de captura **no** se portaron: son extras de
  presentación y no afectan a la lógica.

### 4.9 Firmas del catálogo: la librería de Sanny Builder VC

El catálogo nuevo se escribió a mano, pero cada firma se contrastó con
`library.sannybuilder.com` (`vc/vc.json`): nombre, id, parámetros de entrada y salida. La regla
de codificación es la del puente:

1. Primero las entradas, en el orden de la librería.
2. Después las salidas, cada una con un `LocalVar` distinto.
3. `float` se pasa como `float` (tag 6); `bool` como `byte`; enums como `int`.
4. Las condiciones se ejecutan con `ScriptCall.Condition`, no con `Run`.

El JSON de Sanny **no se copia al repo** (licencia); solo se usa como referencia de firma. Si
una firma no está clara, no se implementa: es preferible un método menos a un opcode que corrompe
argumentos.

### 4.10 `MissionScope`: limpieza por script, sin `finally`

El patrón clásico de Sanny es crear coches, peds y blips y borrarlos a mano al final. Si el
script falla, se cancela o el modder olvida una línea, la partida se queda con basura. `MissionScope`
recoge lo que se crea dentro de un bloque y lo limpia solo:

```csharp
using (MissionScope.Begin("Taxi"))
{
    yield return Streaming.LoadModel(Model.Taxi);
    Car taxi = Car.Create(Model.Taxi, Roads.GetClosestCarNode(pos).Position);
    taxi.AddBlip(BlipColor.Yellow);
    ...
}   // taxi, blip y modelo liberados; no hay finally
```

Piezas:

- **`ScriptContext`** guarda el `Script` en curso en un `[ThreadStatic]`. `Script.OnTick` y
  `Script.Shutdown` entran con `using (ScriptContext.Enter(this))`, así que cualquier `Create`
  anidado sabe a qué script pertenece. El juego es monohilo: el `ThreadStatic` no es un modelo de
  concurrencia, solo evita que un scope capture el trabajo de otro script que corre en el mismo tick.
- **Registro automático.** `Ped.Create`, `Car.Create`, `MapObject.Create`, todas las rutas de
  `Blip`, `Sphere.Create`, `Pickup.Create*` y `World.CreateFire` llaman a `MissionScope.Track`;
  `Streaming.LoadModel` registra el modelo **solo si no estaba cargado antes** (el scope nunca
  descarga un modelo que no pidió).
- **Propiedad por script.** `ActiveScopes` es una lista con lock; `Begin` guarda
  `ScriptContext.Current` como dueño y `Current`/`ScopeForCurrentContext` buscan el último scope
  de *ese* dueño. Un `Create` hecho por el script B jamás cae en el scope del script A.
- **Anidamiento.** Varios scopes del mismo script se cierran de dentro hacia fuera:
  `ActiveScopes` se recorre al revés y `Dispose` es idempotente.
- **Orden de limpieza.** Primero los callbacks de `OnCleanup` (todavía pueden inspeccionar las
  entidades), luego blips, coches (antes que sus ocupantes), peds, objetos, pickups, esferas,
  fuegos y al final los modelos. Cada borrado va en su `try/catch`: un fallo no impide limpiar el
  resto.
- **Sin `finally` en el ejemplo.** El cierre automático al terminar el script (`CleanupForScript`)
  cubre el caso de que el `using` esté dentro de una corrutina que se cancela.
- **Reinicio/salida.** `MissionScope` se suscribe una sola vez (constructor estático) a
  `RestartGame`/`ExitGame`; en ese caso marca `_worldGone`, vacía las listas y **no llama a
  opcodes**, porque las pools y el mundo ya no son los mismos. Los `Create` posteriores empiezan
  scopes nuevos.
- **Fuera del juego.** Si `GameplayRuntime.IsAttached` es falso (tests puros) o `Game.IsPlaying`
  es falso (menú), el scope ejecuta solo los callbacks y suelta las referencias: nunca toca
  memoria del juego.
- **Dos ciclos de vida, elegidos por scope o por entidad.** El defecto sigue siendo borrar en el
  acto (`Delete`/`Remove`/`ReleaseModel`): es determinista, se ve en el frame siguiente y no
  depende del streaming ni del tráfico. `MissionScope.Begin(name, CleanupMode)` acepta
  `CleanupMode.MarkAsNoLongerNeeded`, que usa `MARK_CHAR/CAR/OBJECT_AS_NO_LONGER_NEEDED`
  (`01C2`–`01C4`): la entidad se queda y el juego la recicla cuando el jugador se aleja, como
  hace una misión de Sanny. `Keep(ped/car/objeto)` elige ese comportamiento para una entidad
  concreta dentro de un scope `Delete`. Los modelos siempre usan
  `MARK_MODEL_AS_NO_LONGER_NEEDED` porque es el único opcode de descarga que expone VC; blips,
  esferas, pickups y fuegos se borran siempre porque no tienen equivalente.

**Cuándo no usarlo.** `Garage` no tiene opcode de borrado en VC; es estado de sesión y no se
registra. Lo mismo vale para los cambios globales de `Zone`, `Gang` y `Restart`: el scope limpia
entidades, no deshace ajustes globales.

---

## 5. Retos y aprendizajes

### 5.1 Las salidas `float` se perdían

- **Síntoma:** un comando que devuelve un `float` (coordenadas, timer) daba `0` al leerlo con
  `CommandResult.GetOutput<float>`.
- **Causa:** `ReadScriptParams` construía `ScriptParam(int)`, que deja `FloatValue = 0`.
- **Solución:** `ScriptParam.FromRaw(int)` conserva los bits y los interpreta como IEEE-754; el
  puente nuevo lee `LocalVars` explícitos y `FloatAt` reinterpreta.
- **Regla:** una salida se declara con `LocalVar`; no se adivina por diff.

### 5.2 El handle SCM no siempre es `(index << 8) | flag`

- **Síntoma:** después de `CREATE_CHAR`, `CPools.PedPool.GetAtRef(handle)` podía devolver cero.
- **Causa:** hay dos layouts posibles según el build/contexto: ref con generación o índice plano.
- **Solución:** `ResolvePed`/`ResolveVehicle` prueban `GetAtRef` y, si falla, `GetAt`; `Exists`
  hace lo mismo.
- **Regla:** no hardcodees el layout del handle; pasa siempre por `GameplayRuntime` o por
  `Exists`.

### 5.3 Un `default(Ped)` parecía un ped vivo

- **Síntoma:** un handle sin asignar (`Ped ped = default;`) podía devolver `Exists == true` si
  el slot 0 estaba ocupado.
- **Causa:** `Handle` por defecto es `0`, que es un índice válido.
- **Solución:** campo `_bound`; el default es inválido y `Exists` corta antes de tocar la pool.
- **Regla:** cualquier handle nuevo (`Blip`, `Sphere`, `Pickup`...) lleva `_bound`.

### 5.4 Parar la corrutina no ejecutaba los `finally`

- **Síntoma:** al terminar o cancelar un script, el ped y el blip propios seguían vivos.
- **Causa:** vaciar la pila de `IEnumerator` no llama a `Dispose`; los `finally` no corren.
- **Solución:** `ClearRoutine()` hace `Dispose` de cada enumerador y registra si un `finally`
  lanza. En `RestartGame`/`ExitGame` se vacía sin `Dispose` a propósito (ver §4.4).
- **Regla:** para parar en caliente usa `Stop`/`ClearRoutine`; para reinicios del juego, limpia
  estado propio en `OnRestart` y no llames a opcodes desde un `finally` de reinicio.

### 5.5 `CREATE_CHAR` necesita un `PedType` coherente

- **Síntoma:** un ped con tipo incorrecto podía no tener el comportamiento esperado (policía,
  gang, especial).
- **Causa:** el modelo no siempre implica el tipo de script; `CREATE_CHAR` recibe ambos.
- **Solución:** `Ped.Create(model, pos)` infiere `PedType` de `CPedModelInfo.PedType`;
  `Ped.Create(PedType, model, pos)` es la forma literal para forzar uno.
- **Regla:** si el script de Sanny pasaba un tipo explícito, usa la sobrecarga con `PedType`.

### 5.6 El nombre del modelo es sensible al formato

- **Síntoma:** `CModelInfo.GetModelInfo("MALE01")` podía no encontrar el modelo.
- **Causa:** el `.ide` usa nombres en minúsculas.
- **Solución:** `Model.Find` hace `ToLowerInvariant()` antes de resolver.
- **Regla:** acepta nombres humanos, normaliza antes de llamar a nativo.

### 5.7 `-warnaserror` y el guardia de Release

- **Síntoma:** un campo usado solo en la rama `#else` de `#if DEBUG` generaba CS0169 y rompía
  la CI.
- **Causa:** el compilador de Debug no ve el uso.
- **Solución:** en Release se usa `Diagnostics.Once`; no hay campo compartido entre ramas.
- **Regla:** compila las dos configuraciones antes de dar por cerrado un cambio de diagnóstico.

### 5.8 `Script` arranca en el menú, no en la partida

- **Síntoma:** la primera versión podía llamar a `Game.Player` en el menú.
- **Causa:** `OnTick` empieza en cuanto el plugin se carga, y en VC eso es el menú.
- **Solución:** el ejemplo empieza con `yield return Wait.Until(() => Game.IsPlaying)`.
- **Regla:** todo `Script` que toque el mundo espera a `Game.IsPlaying`; el runtime no lo impone
  para no romper scripts de interfaz/menú.

### 5.9 Grados en L2, radianes en L0

- **Síntoma:** un coche creado con `heading = 90` miraba al sitio equivocado.
- **Causa:** Sanny usa grados; `CPlaceable.SetHeading` usa radianes.
- **Solución:** `Car.Create`, `Car.SetHeading` y `Ped.SetHeading` reciben grados y convierten.
- **Regla:** la API de tarea habla grados; si bajas a `Raw`, ya son radianes.

### 5.10 `CVehicle.Create` + `CWorld.Add` no es lo mismo que `CREATE_CAR`

- **Causa:** `CREATE_CAR` crea `CAutomobile` para todo lo que no sea barco/moto; un `plane`
  revienta.
- **Solución:** la fábrica `CVehicle.Create` elige la subclase por el tipo del `.ide`; después se
  añade al mundo con `CWorld.Add`.
- **Regla:** no reimplementes `CREATE_CAR`; usa la fábrica y documenta el `createdBy`.

### 5.11 Un blip recién creado se veía inválido

- **Síntoma:** el log decía `blip Blip(invalid) añadido`, pero el blip aparecía en el radar.
- **Causa:** `m_bInUse` se escribe en el frame siguiente; `Exists` lo consultaba en el mismo.
- **Solución:** `_createdFrame` + un frame de gracia en `Blip.Exists` (§4.7).
- **Regla:** no confundas "el juego aún no lo ha marcado" con "no existe".

### 5.12 `RequireEntry` y la primera actualización

- **Síntoma:** un test de `Territory` capturaba al aparecer dentro, cuando la regla del mod era
  capturar solo tras entrar desde fuera.
- **Causa:** la primera llamada a `Update` marcaba `_entered = true` sin distinguir "primer
  frame" de "cruce del borde".
- **Solución:** `_initialized`; la primera llamada solo registra `_wasInside`. El cruce
  fuera→dentro es el que pone `_entered = true`.
- **Regla:** un estado de transición necesita saber si ya hubo un frame anterior.

### 5.13 Opcodes con salidas: el orden importa

- **Síntoma:** leer un output en el slot equivocado devolvía basura o un `float` 0.
- **Causa:** el SCM escribe las salidas después de las entradas, en el orden de la firma; no hay
  asignación automática.
- **Solución:** `ScriptCall.Run` + `LocalVar` explícitos (`0`, `1`, `2`...) y `FloatAt` para los
  `float`. Las firmas se contrastaron con `vc.json` de Sanny antes de escribirlas.
- **Regla:** una salida se declara; nunca se adivina leyendo `ScriptParams` por diff.

### 5.14 `LoadModel` se quedaba esperando el `infernus`

- **Síntoma (partida real):** `male01` aparecía, pero al pulsar **C** el log decía
  `pidiendo infernus...` y el script no avanzaba nunca; **T** y **U** tampoco respondían.
- **Causa:** `Streaming.LoadModel` solo hacía `CStreaming.RequestModel` y esperaba
  `HasModelLoaded`. El juego no procesa por su cuenta la petición SCM: hay que llamar a
  `LOAD_ALL_MODELS_NOW` (`CStreaming.LoadAllRequestedModels`). `male01` funcionó porque ya
  estaba cargado al empezar la partida, así que el fallo quedó oculto en la Fase 0.
- **Solución:** `Streaming.Pump()` procesa la cola y `LoadModel` la bombea en cada frame del
  `Wait.Until`; a los 15 s lanza `GameplayException` con el id y el `LoadState` en vez de
  esperar eternamente. La ruta ya estaba probada en `Game.SpawnVehicle` (petición + bombeo).
- **Regla:** una petición no es una carga. Si el juego tiene una cola explícita, el helper debe
  bombearla y el `Wait` necesita un timeout con diagnóstico.

### 5.15 `Blip.Remove` no borraba: el handle no es el índice

- **Síntoma (partida real):** los blips de los territorios se veían, pero **U** no los quitaba;
  `Territory.ShowBlip` decía haberlos creado y nunca desaparecían.
- **Causa:** `CRadar::SetCoordBlip` devuelve un **handle empaquetado**
  `(counter << 16) | slot`, no el índice de `ms_RadarTrace`. El wrapper guardaba ese valor en
  `Index` y lo usaba para todo:
  - `GetTrace(Index)` leía fuera del array (32 entradas) → `Exists` mentía.
  - `Territory.ShowBlip` hacía `_hasBlip = _blip.Exists`, que daba `false`, así que
    `HideBlip` nunca llamaba a `Remove`.
  - Aun llamándolo, `ClearBlip`/`ChangeBlip*` necesitan el handle completo; el índice del slot
    solo funciona si el contador empaquetado coincide.
- **Solución:** `Blip` guarda `Handle` (completo, para `ClearBlip`/`ChangeBlip*`) e `Index`
  (`Handle & 0xFFFF`, para leer el trace). `Exists` valida `Index < 32`; `ShowBlip` usa
  `Handle != 0`. `Equals`/`GetHashCode` usan `Handle`.
- **Regla:** un handle opaco se guarda tal cual y se separa del índice interno; no se mezclan.

### 5.16 El territorio no tenía área visible

- **Síntoma (partida real):** **T** decía "territorio creado" pero solo había un blip; ni radar
  ni mapa mostraban el área, y no se podía juzgar el tamaño real.
- **Causa:** la Fase 1 portó la lógica de `VCTerritory` pero dejó fuera su renderer. Un blip de
  coordenada no es un área.
- **Solución:** `TerritoryVisual` recupera del mod histórico el radar y el mapa: transforma las
  cuatro esquinas con `CRadar`, recorta al círculo del radar (Sutherland-Hodgman), proyecta el
  mapa con el espacio de `InitFrontEndMap` y dibuja relleno/borde con `CSprite2d`. Los colores y
  el alpha son propiedades del territorio (`FillColor`, `EdgeColor`, `AutoColors`, `DrawBorder`).
- **Regla:** una mecánica con representación visual incluye su renderer; si se separa, el
  objeto de lógica debe seguir funcionando sin él, pero el ejemplo tiene que enseñar el área.

### 5.17 El testhost se colgaba al mezclar `Territory` y `MissionScope`

- **Síntoma:** cada test de `GameplayTests` pasaba por separado, pero la clase completa colgaba
  el `testhost.net48.x86.exe` (y a veces caía otro test cualquiera de la suite). El último test
  "en ejecución" cambiaba entre pasadas.
- **Causa:** `GameplayRuntime.EnsureGameThread` adoptaba el primer hilo que llamaba y lo guardaba
  en `_gameThreadId`. `IsAttached` se derivaba de ese campo, así que el primer test que tocaba una
  ruta con `EnsureGameThread` (`Territory.ShowOverlay`) convertía el proceso de test en "juego
  conectado". Después, `MissionScope.Cleanup` veía `IsAttached == true` y evaluaba `Game.IsPlaying`,
  que lee `CPools::Players` en las direcciones fijas de VC. En el testhost no hay `gta-vc.exe`
  detrás: AV nativa, que .NET 4 no captura con `try/catch` (regla 13).
- **Solución:** separar "hilo conocido" de "motor conectado". `_attached` solo lo pone
  `CaptureGameThread`, que únicamente se ejecuta desde `GameEvents.GameProcess`/`RestartGame`;
  `IsAttached` y `GameplayRuntime.NowMilliseconds` usan `_attached`, y la adopción de
  `EnsureGameThread` solo habilita la comprobación de hilo.
- **Prueba:** `dotnet test` completo en verde (128), incluida `GameplayTests` en una sola pasada.
- **Regla:** un flag "estoy dentro del juego" no puede inferirse de "alguien llamó primero";
  solo un evento real del motor lo demuestra. En tests puros, ninguna ruta debe evaluar
  `Game.IsPlaying` ni `CTimer`.

### 5.18 `FindInformationZoneForPosition` devuelve un puntero, no un índice

- **Síntoma:** en la primera pasada de **R**, la misión arrancaba, el taxi aparecía en el nodo y
  se limpiaba solo, pero el texto decía `zona (desconocida)` en una calle normal (x≈73, y≈-856).
  `Zone.At` devolvía `ZoneInfo(invalid)`.
- **Causa:** `CTheZones::FindInformationZoneForPosition` (0x4DD160) devuelve un `CZone*` (por
  ejemplo `0x862658 = 0x862508 + 6*0x38`, `&InfoZoneArray[6]`). El wrapper nuevo lo declaraba
  `int` y `Zone.At` lo trataba como índice: el valor `0x86xxxx` caía siempre fuera de
  `TotalNumberOfInfoZones` y se devolvía `default`. La trampa **ya estaba documentada** en
  `arquitectura.md` §6 y `gotchas.md`; el wrapper de `Gameplay` la reintrodujo al escribir la
  firma de memoria.
- **Solución:** `FindInformationZoneForPosition` devuelve `CZone`; `Zone.At` lee
  `zoneinfoDay`/`zoneinfoNight` y elige el slot de `ZoneInfoArray` con el mismo corte día/noche
  que el juego (`8..19` = día). De paso se corrigieron nombres de `CZone` que no coincidían con
  el struct real (`type`, `level`, `zoneinfoDay/Night`, `child/parent/next`), `FindAudioZone`
  (devuelve un índice `short` dentro de `AudioZoneArray`, no un `CZone*`) y
  `Territory.FromZoneAt`, que rodeaba el bug con un heurístico `valor > 0x10000`.
- **Prueba:** build y tests en verde; en partida, el log pasó de `zona (desconocida)` /
  `LEVEL_GENERIC` a `zona STREET3` / `LEVEL_BEACH` con densidades `10/12` (misma posición, 18:21 →
  18:35). Detalle en §6.6.
- **Regla:** el tipo de retorno de cada función nativa se confirma en reVC, no en el header de
  plugin-sdk ni en la memoria de una tanda anterior. Un puntero tratado como índice compila y solo
  se nota en partida.

### 5.19 Un `string` crudo en `ScriptCall` lanza `NotSupportedException`

- **Síntoma:** al pulsar **H** (la tecla del lote en ese momento), el script llegaba a
  `Txd.LoadDictionary("fronten1")` y moría con
  `System.NotSupportedException: 'System.String' has no script command representation`
  (log 2026-12-02 19:22). El juego seguía vivo; solo se detenía la demo.
- **Causa:** los opcodes de script no aceptan `string` de .NET: el argumento tiene que ser un
  `ScriptString` (8 bytes fijos, sin tag). `Txd.LoadDictionary`/`LoadSprite` pasaban `string`
  directo. Al revisar la misma firma apareció el mismo fallo en **todos** los comandos de `Zone`
  con clave GXT (`IsPlayerIn`, `IsPedIn`, `GetRandomChar`, `SetCarInfo`, `SetPedInfo`,
  `SetCivilianCarInfo`, `SetGroup`): habrían lanzado la misma excepción en cuanto se usaran.
  `Text`/`Hud` ya lo hacían bien.
- **Solución:** `Txd` y `Zone` envuelven el nombre en `ScriptString` mediante un helper que valida
  antes de tocar el juego: vacío o más de 7 caracteres lanza `GameplayException` con el motivo
  (los strings SCM son 7 caracteres + terminador; `fronten1` son 8 y se habría truncado a
  `fronten`). La demo usa ahora `intro`, que cabe. Se añadieron dos tests puros (130 en total)
  que comprueban que ambos helpers rechazan nombres/claves malas fuera del juego.
- **Extra:** el arranque avisó de que **H** también estaba declarada por `VCTrainer` (mostrar/ocultar
  su HUD); pulsarla ejecutaba las dos cosas. El lote pasa a la tecla **B** para no chocar.
- **Prueba:** build y tests en verde; falta la pasada en partida con **B**.
- **Regla:** todo argumento de tipo `string` que viaje a un opcode debe pasar por `ScriptString` y
  respetar el límite de 7 caracteres. Los nombres de modelo no van por ahí (se resuelven a id).

### 5.20 `GrabPhone` sin cabina cerca corrompe la tabla y crashea en `Update`

- **Síntoma:** al pulsar **B**, el lote llegaba a `teléfono Phone(0) activado` y el juego moría con
  una AV nativa (minidump `crash-20261202-193042`): `0xC0000005` en `0x0043CB2B`, leyendo la
  dirección `0x5B`. Los pasos siguientes (garaje, restart) no llegaron a ejecutarse.
- **Causa:** es un bug del propio juego. `CPhoneInfo::GrabPhone` (0x43C490) busca la cabina más
  cercana a menos de 100 m y empieza con el índice a `-1`. Si **no hay ninguna** en ese radio no
  corta: escribe `m_aPhones[-1].m_nState = 3` (que cae en `m_nMax`, dejándolo en 3), intercambia
  un `CPhone` basura con el slot 0 y **devuelve 0 igualmente**. `TURN_PHONE_ON` pone ese slot a
  estado 9 y, en el siguiente `CPhoneInfo::Update` (0x43C600), la rama de visibilidad hace
  `m_pEntity->m_randomSeed`. El dump lo confirma: `EIP=0x43CB2B` (`movzx eax, word [ecx+5Ah]`),
  `ECX=1` (el `m_pEntity` basura), `EBX=0x817CF0` (`gPhoneInfo`) y el faulting address `0x5B`.
  La demo grababa primero en la posición del jugador (Ocean Beach, ~83/-848), donde no hay cabina
  a menos de 100 m; la cabina conocida está en 198/-881.
- **Solución:** `Phone.Grab` replica la búsqueda del juego **antes** de llamar al opcode:
  recorre `gPhoneInfo.m_aPhones[m_nScriptPhonesMax..m_nMax)` (base `0x817CF0`), exige
  `m_pEntity` legible y distancia 2D < 100 m, y devuelve `default(Phone)` si no hay candidata,
  sin tocar la tabla. Después valida que el handle devuelto esté dentro del rango de script y que
  su entidad siga siendo legible; `TurnOn` vuelve a comprobarlo antes de armar el estado 9.
  Así la API nunca reproduce el camino `-1`. De paso se añadió `CPhoneInfo.GlobalAddress`
  (`0x817CF0`) al wrapper y se quitó de la demo el barrido en anillos, que ya era redundante
  (un radio menor que 100 m lo cubre la primera búsqueda).
- **Nota 1:** `GRAB_PHONE` **reserva la cabina para toda la sesión**. El juego la mueve al rango
  de script `m_aPhones[0..m_nScriptPhonesMax)`, que solo crece; `TURN_PHONE_OFF` solo cambia el
  estado y no la devuelve al montón. Por eso, pulsar **B** varias veces junto a tres cabinas las
  gastaba de una en una (`Phone(0)`, `Phone(1)`, `Phone(2)` y luego «sin cabina»). La demo
  reutiliza el handle mientras la cabina esté a menos de 60 m (el radio en el que se oye); al
  cambiar de zona graba una nueva. Un mod debe hacer lo mismo: `Grab` una vez por misión o zona,
  no por frame.
- **Nota 2:** la cabina solo se procesa si es visible para la cámara (`m_visibleToCam`, a menos de
  60 m) y el timbre, además, depende de la fase de 1880 ms (§5.22); el estado sí se activa y se
  apaga siempre. Para oírla, pulsa **B** cerca de una cabina y deja tiempo al siguiente flanco.
- **Prueba:** build y tests en verde; falta la pasada en partida con **B**.
- **Regla:** antes de llamar a una función nativa que indexa una tabla con un resultado de
  búsqueda, comprueba que la búsqueda encontró algo. El juego no siempre valida `-1`.

### 5.21 El garaje de script tarda ~2 s por hoja y `Close` no hace nada con el tipo 15

- **Síntoma:** en la misma pasada, el log decía `garaje Garage(0) open=False closed=False` y, en
  pulsaciones posteriores, `open=True closed=False`. Nunca se veía `closed=True`.
- **Causa:** dos cosas a la vez. (1) La demo creaba `GarageType.ForScriptToOpen` (15), y
  `CGarage::Update` para ese tipo solo trata `GS_OPENING`: no tiene rama `GS_CLOSING`, así que
  `CLOSE_GARAGE` deja el garaje atascado en `GS_CLOSING` e `IsClosed` es siempre falso. El tipo
  que abre y cierra es `ForScriptToOpenAndClose` (19). (2) La puerta es una máquina de estados:
  `m_fDoorPos` avanza `0.035 * ms_fTimeStep` por frame (≈2,3 s por recorrido completo, no
  instantáneo) y la demo solo esperaba 1 s.
- **Solución:** la demo usa el tipo 19 y espera 4 s tras `Open` y tras `Close`. El log pasa a
  `open=True closed=True`. La API no cambia: `Open`/`Close` son peticiones, no efectos inmediatos.
- **Prueba:** build y tests en verde; falta la pasada en partida con **B**.
- **Regla:** elige el `GarageType` por su comportamiento real (15 solo abre; 19 abre y cierra) y
  no consultes `IsOpen`/`IsClosed` antes de que termine la animación.

### 5.22 `TURN_PHONE_ON` no es un timbre: es una fase de 1880 ms

- **Síntoma:** la misma cabina se encendía y apagaba sin AV, pero el timbre sonaba solo algunas
  veces y, cuando sonaba, parecía llegar tarde respecto a la sacudida del teléfono. En la pasada
  del 2026-12-03 (8 pulsaciones de 3 s) la mayoría no sonó.
- **Diagnóstico:** la instrumentación de la demo 0.4.5 descartó las dos primeras hipótesis. En
  `gtasdk-2026-12-03_084903.log` el estado va siempre `3 → 9 → 3`, `pickingUp=False`,
  `callBackPed=0x0`, `displaying=False`, `displayPtr=0x0` y `visible=1`, con la cámara entre 1 y
  10 m. No hay descolgado ni problema de visibilidad.
- **Causa:** `CPhoneInfo::Update` no enciende un timbre continuo. Divide `CTimer` en mitades de
  **1880 ms**: en la mitad impar sacude la cabina y, **solo al entrar en ella**, dispara
  `SCRIPT_SOUND_PAYPHONE_RINGING` (`phoneRings` compara con el tiempo del frame anterior). El
  opcode `TURN_PHONE_ON` solo pone `m_nState = 9`; no reinicia la fase. Si se enciende durante la
  mitad impar, la cabina se sacude en silencio hasta la mitad impar siguiente (hasta 3,76 s
  después) y una ventana de 1,2–3 s puede apagarla antes del flanco. El código reverso de VC
  (`src/control/Phones.cpp`, `CPhoneInfo::Update`) lo confirma.
- **Solución:** `Phone.TurnOn` documenta la cadencia; `CPhone.VisibleToCam` sustituye al nombre
  engañoso `PlayerIsClose` del header de plugin-sdk (el byte 0x30 es `m_visibleToCam`). La demo
  0.4.6 espera a la mitad silenciosa antes de encender y la deja 4 s, de modo que la primera
  sacudida y el sonido empiezan juntos.
- **Prueba:** confirmado en partida el 2026-12-03 con la demo 0.4.6
  (`gtasdk-2026-12-03_090205.log`): las 5 pulsaciones de **B** reutilizan `Phone(0)`, el
  encendido cae en `half=silent` y a los 2 s ya está en `half=ring`, sin descolgado ni cambios de
  visibilidad. El usuario confirma que la sacudida y el sonido empiezan juntos.
- **Regla:** un estado 9 no garantiza sonido inmediato. Para oír una cabina, déjala encendida más
  de 3,76 s o enciéndela en la mitad par del reloj de juego. No interpretes la sacudida como
  prueba de que el timbre ya sonó.

### 5.23 Los opcodes RC exigen el modelo cargado y el jugador dentro de un vehículo

- **Síntoma/riesgo:** `010C` y `046E` no piden el modelo por sí mismos. La wiki de GTAMods avisa
  de que el juego **puede crashear** si el modelo RC no está en memoria; `Rc.GiveCar` confiaba en
  que el llamador lo hubiera cargado.
- **Causa:** `CRemote::GivePlayerRemoteControlledCar` crea el vehículo directamente
  (`new CAutomobile(model, MISSION_VEHICLE)`) y lee su handling, sin pasar por
  `CStreaming::RequestModel`. Además, `010C` está pensado para ejecutarse con el jugador dentro de
  un vehículo: deshabilita el coche del jugador (`STATUS_PLAYER_DISABLED`) y mueve la cámara al RC.
  A pie el jugador sigue siendo controlable mientras también responde el RC.
- **Solución:** `Rc.GiveCar` resuelve `rcbandit` y lanza
  `GameplayException.ModelNotLoaded` si no está cargado, igual que `Rc.GiveModel`. La demo 0.5.3
  carga `rcbandit`/`rcgoblin` y mete al jugador en un `landstal` desechable antes de llamar; al
  terminar lo saca con `WarpFromCarTo` y el `MissionScope` limpia el coche.
- **Detalle del motor:** el handler nativo **pega el RC al suelo**
  (`FindGroundZFor3DCoord`), así que la Z que se pasa no sirve para dejarlo en el aire. `0409` y
  `04DB` no son inmediatos: `CRemote::TakeRemoteControlledCarFromPlayer` marca la salida y el
  juego hace el fundido en los frames siguientes (la demo espera 3 s).
- **Regla:** antes de `Rc.GiveCar`/`Rc.GiveModel`, `Streaming.LoadModel` del modelo RC y, para
  `010C`, el jugador dentro de un coche. No encadenes dos sesiones RC sin esperar al fundido de
  salida.

### 5.24 El helicóptero AI necesita rotor y la cámara de script, modo explícito

- **Síntoma:** con la demo 0.5.0 el `hunter` se creaba a 50 m de altura y, tras 04A2, solo caía
  30 m sin desplazarse en horizontal; el usuario no lo vio volar.
- **Causa:** `CCarCtrl::SteerAIHeliTowardsTargetCoors` empieza con
  `if (m_aWheelSpeed[1] < 0.15f) return;`. El rotor sube a **0.001 por frame** en
  `CAutomobile::ProcessControl` (y otros 0.001 en el propio `SteerAIHeli`), así que el umbral
  tarda ~2,5 s en alcanzarse. Mientras tanto el helicóptero cae: la demo esperaba solo 3 s y lo
  creaba demasiado alto, de modo que solo se veía el descenso. `SET_HELI_STABILISER` (04DF) solo
  pone `bHeliMinimumTilt`; no acelera el rotor.
- **Solución en la demo 0.5.2:** crear el `hunter` a `GroundPoint + 1,5 m`, llamar a 04A2 y dejar
  **7 s** de rotor/vuelo antes de disparar y estrellar. La cámara de script sigue al helicóptero,
  al barco, al avión y al tanque, de modo que se ven aunque estén lejos; se restaura con
  `Camera.RestoreJumpCut()` (también en el `finally`).
- **Trampa de la cámara (demo 0.5.1):** `Camera.PointAt(car, 0, 1)` dejaba la cámara fija detrás
  del jugador y la mitad superior de la pantalla en gris. `POINT_CAMERA_AT_CAR` acaba en
  `CCamera::TakeControl`, y en VC el modo `MODE_NONE` (0) se resuelve contra el **target
  anterior**, no el nuevo. Como el target anterior es el jugador (un ped), el juego elige
  `MODE_FOLLOWPED` (4) y luego lo aplica a un vehículo: el proceso de cámara de peatón lee campos
  de coche y la vista queda rota. En 0.5.2 se pasa el modo explícito: **18**
  (`MODE_CAM_ON_A_STRING`) para coche/heli/avión/tanque y **22** (`MODE_BEHINDBOAT`) para el
  barco. El switchstyle **2** es *jump cut* (corte); el 1 es interpolación y el 0 no hace nada.
  `Camera.PointAt(Car)` ya no usa 0 por defecto y expone `Camera.ModeCamOnAString`,
  `Camera.ModeBehindBoat`, `Camera.SwitchSmooth` y `Camera.SwitchJumpCut`.
- **Regla:** no des por hecho que un helicóptero AI vuela en el primer segundo. Cuenta con el
  spin-up del rotor y no lo crees en el aire si no quieres verlo caer. Para la cámara de script,
  pasa siempre modo y switchstyle explícitos; `0` no significa “elige tú” en Vice City.

### 5.25 `deaddodo` es un `CPlane` con ruta fija; 04D2 no lo desplaza

- **Síntoma:** el avión `deaddodo` se creaba en el agua a 120 m y, al segundo de 04D2, aparecía a
  2.838 m de distancia (de `797, -1.025` a `-1.199, 991`), con `avance=2838,6m`.
- **Causa:** el modelo `deaddodo` no es un avión normal. El juego lo instancia como `CPlane`, y
  `CPlane::ProcessControl` no usa el *autopilot*: recalcula la posición desde
  `data/paths/flight2.dat` (`PlanePath2Position[m_nPlaneId]`) en cada frame. El `04D2` se aplica,
  pero el siguiente frame de física devuelve el avión a su ruta de pancarta. El salto de 2,8 km es
  el primer *snap* a esa ruta, no una eyección.
- **Lo que no vale como alternativa:** en el `.ide` de VC el único modelo `plane` es `deaddodo`
  (y `airtrain`); `skimmer` está declarado `boat` y se crea como `CBoat`, y `dodo` no existe en
  el `.ide` de Vice City (solo queda la línea `DODO` en `handling.cfg`). No hay, por tanto, un
  `CAutomobile` de avión con el que `TellPlaneToGoToCoors` pueda volar de verdad.
- **Solución en la demo 0.5.2:** crear el `deaddodo`, dejar **0,5 s** para que el primer frame lo
  pegue a su ruta, enfocar la cámara y llamar a `Plane.GotoCoords` para verificar que 04D2 se
  codifica y se ejecuta sin AV. El log avisa de que la ruta `flight2.dat` manda; no se usa el
  desplazamiento como prueba de 04D2.
- **Inicialización obligatoria:** el constructor nativo de `CPlane` no escribe `m_nPlaneId`
  (0x2A0) ni `m_nCurPathNode` (0x2A4), y `CPlane::ProcessControl` indexa
  `PlanePath2Position[m_nPlaneId]` y el array de nodos con ellos. La pool reutiliza memoria, así
  que un valor basura es un acceso fuera de límites. `CPlane` ahora los pone a 0 en el
  constructor y expone `PlaneId`, `CurrentPathNode` e `IsTempPlane` (0x2B3).
- **Regla:** un modelo de avión no implica física de avión. Si el vehículo sigue una ruta
  pregrabada (banner, airtrain), `04D2` no lo controla. En VC no hay un avión AI libre con modelo
  stock, así que `Plane.GotoCoords` se valida como “opcode seguro”, no como “el avión obedece”.

### 5.26 “No hay suelo” no es agua: el barco aparecía bajo el mapa

- **Síntoma:** en la pasada 0.5.2 el `speeder` se creaba en `182,1, -1150,0, 6,5` y a los 3 s
  estaba en `z=-79,9`, debajo del mapa, en vez de flotar y navegar.
- **Causa:** `TryFindWaterNear` consideraba agua cualquier punto donde
  `CWorld::FindGroundZFor3DCoord` devolviera `false`. Eso solo significa “no hay colisión debajo”:
  también es cierto fuera del mapa, sobre geometría sin *collision* cargada y en huecos de la
  ciudad. El punto elegido (160 m al oeste del jugador) no tenía agua en la tabla real del juego.
  `CBoat` no encontró superficie y cayó hasta el límite.
- **Tabla real:** Vice City no decide el agua con la colisión, sino con
  `data/WATERPRO.DAT` (o `water.dat` si falta): un grid de 128×128 sectores de 32×32 con el nivel
  de cada sector. `CWaterLevel::GetWaterLevelNoWaves` (0x5C2BE0) devuelve ese nivel y `false` si el
  sector es `NO_WATER` (-128). La tabla ya descarta los sectores tapados por tierra y las bolsas
  aisladas de agua.
- **Trampa de seguridad:** el binario de VC 1.0 **no comprueba los índices** del grid (el
  `FIX_BUGS` de reVC añade ese chequeo). La tabla cubre `x ∈ [-2448, 1648)` e `y ∈ [-2048, 2048)`
  (el eje X va desplazado 400 unidades). Llamar fuera de ese rectángulo es una lectura fuera de
  límites y puede ser una AV, no un `false`.
- **Solución en la demo 0.5.3:** nuevo `GTABridge/ViceCity/CWaterLevel.cs` con
  `GetWaterLevel` (0x5C2C80) y `GetWaterLevelNoWaves` (0x5C2BE0), validando el punto antes de
  llamar. La demo busca agua con la tabla (sin olas), exige que no haya colisión por encima de la
  superficie (un sector de 32 m puede contener playa o un pantalán) y crea el `speeder` en
  `nivel + WATER_Z_OFFSET` (0,5 m). El mismo punto se usa para la ruta del barco y para la altura
  del avión.
- **Comprobación offline de la tabla:** `WATERPRO.DAT` mide 21.444 bytes = 4 + 48×4 + 48×16 +
  64×64 + 128×128, exactamente el layout que lee el juego. El sector de `182,1, -1150,0` (donde
  cayó el barco) es `NO_WATER`; desde el jugador de `336,7, -1108,6` el primer sector con agua de
  la tabla está 400 m al este (`736,7, -1108,6`, nivel 6,0), que es donde debe aparecer el barco.
- **Regla:** para saber si hay agua, pregunta a `CWaterLevel`; no deduzcas agua de la ausencia de
  colisión. Y valida el rectángulo de la tabla antes de llamar: la VC 1.0 original no lo hace.

### 5.27 `vc.json` no es una lista plana y el GXT no es `TKEY` de 8 bytes

- **Síntoma:** el primer intento de generador leía `vc.json.commands` (no existe) y parseaba el
  GXT como claves de 8 bytes con offset aparte (0 claves). También asumía que `enums.json` siempre
  trae números, pero `SeatId`, `KeyCode`, `WaitState`, etc. usan `null` para auto-incremento.
- **Forma real de `vc.json`:** `{ meta, extensions: [{ name, commands: [...] }] }`. Solo
  `extensions[name=default]` son los 1.436 nativos de VC; `CLEO`, `audio`, `imgui`, `file`, `ini`,
  `clipboard`, `bitwise` y `memory` son extensiones (y los opcodes `0Axx` no existen en el motor
  vanilla). El generador guarda solo `default`.
- **Forma real del GXT:** cabecera `TABL` (uint32 tamaño), después bloques `TKEY`/`TDAT`. Cada
  entrada de `TKEY` son **4 bytes de offset + 8 bytes de clave** (12 bytes por clave); de ahí salen
  las 2.449 claves. El texto vive en `TDAT` y no se lee nunca.
- **Enums:** un miembro con `null` vale `anterior + 1` (empezando en 0). `KeyCode.LeftButton = 1`,
  `Cancel = 3`, `Back = 8` solo cuadran con esa regla. `SfxMission` y `FileMode` son strings y no
  se emiten como enums de C#.
- **Nombres:** `male01 -&gt; Male01`, `infernus -&gt; Infernus`, `wheel_rim -&gt; WheelRim`,
  `M60 -&gt; M60`, `HFYST -&gt; HFYST`; `CONSTRU -&gt; Constru` para zonas. Si dos nombres
  normalizados chocan, el generador falla en vez de elegir uno.
- **Resultado:** `tools/CommandGen` con `--refresh-data`/`--generate`/`--check`/`--self-test`,
  snapshots commiteados, `NativeTable.g.cs` con 1.436 entradas, 46 enums generados (857 miembros),
  126 peds + 107 vehículos, 37 armas, 317 objetos comunes, 44 zonas y 2.449 claves GXT.

### 5.28 `GiveWeapon` sin streaming: el arma existe pero no se dibuja

- **Síntoma:** en la pasada **P**, el ped `male01` no parecía llevar el M4 aunque el log decía
  `WeaponType.M4=26`. No había AV: el arma simplemente era invisible.
- **Causa:** el modelo del arma (`m4`, #280) es un **modelo aparte**. `Ped.Create` exige
  `male01` cargado, pero `Ped.GiveWeapon`/`GIVE_WEAPON_TO_CHAR` no pide el modelo del arma. Sin
  `CStreaming` cargado no hay nada que dibujar en la mano.
- **Solución:** `yield return Streaming.LoadModel(WeaponModel.M4)` antes de `GiveWeapon`,
  `SetCurrentWeapon(WeaponType.M4)` para que sea el arma activa y `ReleaseModel` en el `finally`.
  El M4 va en el **slot 6** de `weapon.dat` (`WeaponSlot.Slot6`), no en el 5.
- **Evidencia:** `gtasdk-2026-12-03_171725.log`: `current=WEAPONTYPE_M4`, `m4Loaded=True`;
  confirmación visual del ped con el M4 en la mano.
- **Regla:** un arma es `WeaponType` (lógica) + `WeaponModel` (modelo). Cargar el segundo antes
  de darla. Pendiente para la Fase 1: que `Ped.GiveWeapon` valide el modelo o lo cargue y dé un
  error con remedio, en vez de dejar un arma invisible.

### 5.29 `IS_PLAYER_IN_ZONE` usa `navig.zon`, no `info.zon` (AV 0x004DD75A)

- **Síntoma:** al pulsar **P** en la demo 0.6.1, el lote tipado imprimía hasta
  `coche Car(769) ... seatFree=True` y el juego caía con `Unhandled Exception: c0000005` en
  `004DD75A` (`crash-20261203-175142`, y antes `crash-20261203-172031`). En las pasadas del
  2026-12-03 17:10 y 17:20 el **mismo código** había impreso
  `Zone.IsPlayerIn(ZoneKey.Street3)=False` sin caerse: el fallo era intermitente.
- **Causa:** el manejador del opcode `0121` (`0x445C40`) llama a
  `CTheZones::FindZoneByLabelAndReturnIndex(label, 0)`, y el tipo `0` es la tabla de **zonas de
  navegación** (`0x94B990`, la que carga `data/navig.zon`), no las zonas informativas de
  `info.zon`. La comparación copia la etiqueta con `strcpy` y compara **8 bytes exactos**: la caja
  importa. `ZoneKey.Street3` vale `street3` (de `info.zon`), que no está en `navig.zon`
  (`BEACH1`, `BEACH2`, `BEACH3`, `DTOWN`, `A_PORT`, `STARI`, `PORNI`, `GOLFC`, `JUNKY`, `DOCKS`,
  `HAVANA`, `HAITI`), así que la búsqueda devuelve `0xFFFF`. El manejador comprueba `si == 0xFFFF`
  pero **solo** para no avanzar el puntero del script; sigue llamando a
  `CTheZones::GetNavigationZone(0xFFFF)` = `0x94B990 + 0xFFFF * 0x38` = `0xCCB958`, y
  `PointLiesWithinZone` (0x4DD750) hace `fcom dword ptr [ecx+8]` en `0x4DD75A` sobre esa
  dirección. Si `0xCCB960` está mapeada (heap/.NET/DLL de esa sesión) la lectura devuelve basura y
  la condición es `False`; si no, AV. De ahí la intermitencia.
- **Solución:** dos tablas, dos tipos. `NavZoneKey` se genera desde `navig.zon` (12 etiquetas,
  `StringComparer.Ordinal`, constructor `internal`) y es lo que aceptan
  `Zone.IsPlayerIn`/`IsPedIn`/`GetRandomChar`/`SetCarInfo`/`SetPedInfo`/`SetCivilianCarInfo`/
  `SetGroup`, el wrapper generado `Ped.IsInZone` y `Native` para los argumentos `zone_key`.
  `ZoneKey` (`info.zon`) se queda para `Zone.At`. Las sobrecargas de `string` validan la etiqueta
  contra `NavZoneKey.KnownKeys` **antes** de ejecutar el opcode y lanzan `GameplayException` con
  la lista válida; un `ZoneKey` ya no compila en esas llamadas.
- **Evidencia:** desensamblado de `gta-vc.exe` 1.0 EN (`0x445C40`–`0x445C87`, `0x4DD5F0`,
  `0x4DD750`) y `data/navig.zon`; `crash-20261203-175142/context.txt` (breadcrumb
  `Car.Create: modelo #141` + AV en `0x004DD75A`).
- **Regla:** si un nativo indexa una tabla por una cadena, la validación va en la capa managed.
  Un `0xFFFF`/`-1` del juego no es "no encontrado": suele ser un puntero `base + índice * stride`
  fuera de rango. Y un `False` de una sesión no demuestra que la llamada sea correcta (aquí
  leía memoria no mapeada por suerte).

### 5.30 El cursor del sistema se vuelve a ocultar cada frame

`ShowCursor(TRUE)` una sola vez **no** basta en VC: el juego (o el Windowed Mode) vuelve a ocultar
el cursor durante el frame, así que la petición de `Game.Mouse.Visible` se queda en "coordenadas
sí, cursor no". Medido en partida el 2026-12-03: con `UiMode` activo, `Game.Mouse.Position` cambia
y el look está bloqueado, pero el cursor no se ve.

**Solución:** `Visible` no es un `ShowCursor(TRUE)` de una sola vez. En cada `GameProcess` y en
`DrawHud`, mientras la petición siga viva y la ventana esté en primer plano:
- `ShowCursor(TRUE)` hasta que el contador llegue a 0; si ya estaba visible (>= 0), se deshace el
  incremento para que el contador no crezca.
- `SetCursor(LoadCursor(NULL, IDC_ARROW))` para reponer la flecha que el `WM_SETCURSOR` del juego
  deja en `NULL`.

Eso solo no basta: VC vuelve a ocultarlo **después** del re-assert, así que el cursor aparece un
instante y desaparece (parpadeo). Por eso `GameMouse` instala, la primera vez que un mod pide
`Visible`, dos detours en `user32!ShowCursor` y `user32!SetCursor`:
- con la UI activa y sin menú, ignora los `ShowCursor(FALSE)` del juego;
- sustituye `SetCursor(NULL)` por `IDC_ARROW`.
Con el front-end abierto (`MenuActive`) los detours dejan pasar todo: el menú conserva su cursor.
Al soltar, `ShowCursor(FALSE)` hasta quedar por debajo de 0.

**Pantalla completa:** en fullscreen exclusivo de D3D8 el cursor del sistema no se compone sobre
el swap chain, así que `ShowCursor`/`SetCursor` pueden devolver éxito sin que se vea nada. Para ese
caso la demo 0.7.3 dibuja un `+` rojo en `OnDraw` con `Game.Hud` en la posición de `Game.Mouse`
(cursor de respaldo); un mod puede dibujar su propia flecha con el overlay D3D8.

**Evidencia:** `gtasdk-2026-12-03_203251.log` (X a las 20:33:22, `UiMode: activo`, coordenadas
cambiando, sin cursor) y la pasada de revalidación posterior. El usuario confirmó el 2026-12-03 que
con los detours el cursor se muestra y se oculta **al instante** (los `SetCursor` del juego ya no lo
borran a mitad de frame).

### 5.31 Cerrar con el smoke: la AV es de `gta-vc.exe`, no del ratón

Al cerrar por el menú después de **F7**, `crash-20261203-203357`: AV `0xC0000005` en
`0x006657E8` (`.text` de `gta-vc.exe`; `mov esi,[edi+0x10]` con `edi = 0`) y últimos breadcrumbs
`Game.SpawnVehicle: creando modelo #141/#191`. El **mismo patrón** ya estaba el 2026-12-02
(`crash-20261202-140159`, AV en `0x00649BA8`, mismos breadcrumbs), antes de la Fase 3. Es un fallo
de cierre de la partida con los vehículos que crea el smoke (que se sacan del mundo pero dejan el
slot de la pool hasta salir), no del hook del ratón. Queda como deuda aparte.

**Resuelto el 2026-12-04** (`gtasdk-2026-12-04_214638.log`). El smoke ya no hace `CWorld.Remove`
y deja el slot: cada vehículo se borra con el nuevo **`CVehicle.Delete()`**, que valida que el
puntero esté en `CPools.VehiclePool`, calcula el handle SCM con `CPool.GetRef` y ejecuta
**`DELETE_CAR` (0x00A6)**, la ruta del propio juego (`CWorld::Remove` + destructor + slot a la
pool). Resultado: `SMOKE OK`, `238,0 B/frame` y cierre por el menú **sin carpeta `crash-*`
nueva**; la AV de `0x006657E8` no ha vuelto. El smoke deja un breadcrumb
`smoke: CVehicle.Delete @0x...` antes del borrado por si reaparece.

### 5.32 Los botones del ratón: `0x94D788` + fusión con `GetAsyncKeyState`

`CPad::UpdateMouse` (0x4AD820) escribe los siete botones en `0x94D788..0x94D78E`
(`Lmb`, `Rmb`, `Mmb`, `WheelUp`, `WheelDown`, `Bmx1`, `Bmx2`) al final del frame, desde los bytes
que devuelve `CMousePointerStateHelper::GetMouseSetUp` (`& 0x80`, o sea 0/0x80) y el delta de rueda.
El desensamblado lo confirma:

```
0x4AD9B9  A2 88 D7 94 00   mov [0x94D788], al   ; Lmb
0x4AD9C8  88 15 89 D7 94 00 mov [0x94D789], dl  ; Rmb
...
0x4ADA01  A2 8E D7 94 00   mov [0x94D78E], al   ; Bmx2
```

El detour copia ese estado **después** de llamar al original, así que `Game.Mouse` lo ve aunque
luego se ponga a cero para que el juego no gire la cámara.

Pero el mismo `CPad::UpdateMouse` tiene salidas tempranas (`[0x813D3C]`, `GetMouseSetUp < 0`) que
pueden saltarse la copia en un frame; con el estado del pad a cero, ese frame se leería como "todo
suelto". Para que un clic no se pierda, `Poll` **fusiona** el estado del juego con
`GetAsyncKeyState(VK_LBUTTON/VK_RBUTTON/VK_MBUTTON/VK_XBUTTON1/2)`, y solo si el juego está en
partida y su ventana está en primer plano (un clic en otra ventana no cuenta). La rueda sigue
viniendo del estado del juego (no es una tecla).

**Demo 0.7.3:** cada flanco de `JustPressed`/`JustReleased` deja una línea
`GTABridge.Gameplay: CLICK: izquierdo pulsado/soltado` en el log y un rótulo verde 2 s junto al `+`;
el estado mantenido (`L/R/M/W+/W-/X1/X2`) se dibuja cada frame al lado del cursor. La línea de
estado de 500 ms sola se perdía los clics normales (un clic dura menos que el muestreo).

**Validado en partida (2026-12-03 21:20, `gtasdk-2026-12-03_212024.log`):** `CLICK: izquierdo`,
`derecho`, `central`, `rueda arriba` y `rueda abajo` con sus flancos pulsado/soltado; el cursor
aparece y se oculta al instante (`GameMouse: cursor visible` / `cursor oculto`) y el cierre es
limpio (sin F7). X1/X2 no se probaron (el ratón de la sesión no los tiene).

### 5.33 `ATTACH_CUTSCENE_OBJECT_TO_COMPONENT` revienta si el nombre no existe

El opcode `0525` llama a `0x406580(obj, char, nombre)`, que resuelve el frame con
`0x407BB0(clump, nombre)` sobre el clump del **char** (`[char+0x4C]`, segundo argumento) y hace
`mov eax,[eax+0x10]` sin comprobar el resultado. Si el nombre no está, la AV es en `0x00406599`
y `try/catch` no la ve. El nombre tiene que ser un nodo del `.dff` o un hueso de la tabla de ids:
`0x407BB0` recorre los `AnimBlendFrameData` del clump (`CAnimBlendClumpData`: `NumFrames` +8,
frames +0x10, stride 0x18) y compara el nombre de nodo (`GetFrameNodeName`, 0x580600) o el del
hueso (`0x405E70`, tabla `0x685DC0`, ids 0–0x35), sin distinguir mayúsculas.

- `"torso"` no es ni nodo de `CSplay.dff` ni hueso: AV. `"R Hand"`, `"Head"` o `"Spine"` sí.
- El frame encontrado se guarda en `obj+0x198`, y `+0x19C` (objeto adjunto) se pone a 0.
- Los cuatro modelos de la escena deben estar cargados **antes** de `Cutscene.Load`
  (`LoadSpecialCharacter` 1..4 → modelos 109–112) y las animaciones descomprimidas antes de
  `Load`; si no, el grupo sale con jerarquías nulas y `SetAnim`/`Start` fallan o petan.

**Guard (demo 0.9.3).** `CutsceneObject.AttachToComponent` es ahora un wrapper curado
(`CoveredBy` en `tools/CommandGen`): resuelve el objeto con `CPools.GetObject`, exige
`RpAnimBlendClumpData` y hace el mismo lookup (`CAnimManager.FindFrame`, 0x407BB0) antes de
llamar al opcode. Si el nombre no existe lanza `GameplayException` con la lista real de
componentes del modelo. Verificado en partida el 2026-12-04
(`gtasdk-2026-12-04_231138.log`): `"torso"` salió como
`GameplayException: ... Componentes del modelo: Root, Pelvis, Spine, ... R Hand, ...` y
`"R Hand"` adjuntó sin AV.

### 5.34 El reloj de juego retrocede al cargar partida y deja `Wait.Ms` colgado

- **Síntoma:** el ejemplo suelto creaba el ped con M4 y el blip, `MissionScope` los registraba
  (`MissionScope('Ejemplo suelto', 2 entidades, 0 modelos)`) y **nada se limpiaba nunca**; en el
  log no aparecía ni `espera terminada` ni el cierre del scope. Parecía que `Ped.Delete` o
  `Blip.Remove` fallaban, pero la limpieza ni se ejecutaba: el `yield return Wait.Ms(15000)` no
  terminaba.
- **Causa:** `Game.IsPlaying` pasa a `true` **durante la carga**, antes de que el juego termine de
  inicializar el mundo. En ese frame `GameplayRuntime` todavía no había visto ningún evento de
  juego y `NowMilliseconds` devolvía `Environment.TickCount` (p. ej. `5.277.343`); el ped se
  creaba y `Wait.Ms` arrancaba con ese ancla. Un frame después llegaba el primer `GameProcess`,
  el runtime pasaba a `_attached = true` y leía `CTimer.TimeInMilliseconds`, que la carga acaba de
  poner a **0** (`CTimer::Initialise`). El delta salía **−5.275.245 ms**: la espera habría
  necesitado ~88 minutos. Los latidos de la sonda lo dejaron a la vista:
  `latido frames #1: ticks+2219 gameMs+-5275245`.
- **Solución:** `GameplayRuntime.NowMilliseconds` pasa por un `MonotonicClock` que recuerda cuánto
  ha retrocedido la fuente y suma ese desfase a partir de ahí. Da igual que el salto venga de la
  carga (`CTimer` a 0) o del cambio de fuente `TickCount` → `CTimer`: el reloj que ven `Wait`,
  `Streaming.LoadModel` y `World.GameTimeMs` nunca va hacia atrás. Test puro
  `TheRuntimeClockNeverGoesBackwards` (**160/160**).
- **Verificación en partida:** `gtasdk-2026-12-05_120344.log`. La sonda escribió el salto
  negativo, el ped siguió existiendo mientras duró la espera y a los 15 s reales:
  `espera terminada`, `MissionScope('Ejemplo suelto') cerrado: 2 entidades, 0 modelos` y
  `limpieza automatica hecha; ped Ped(invalid); blip Blip(invalid)`. Sin AV. La misma pasada
  confirmó que `GameProcess` y `GameTicking` avanzan juntos (`process≈tick`, 30 fps) y que
  `CTimer.FrameCounter` sí es monótono: el problema era solo el reloj de milisegundos.

### 5.35 `Script` (y el HUD) se quedaban muertos al volver al menú y empezar otra partida

- **Síntoma:** el plugin y sus misiones funcionaban en la primera partida. Después de `Esc` →
  volver al menú → *empezar partida*, el `Script` dejaba de ejecutar `Main` y `Game.Hud.Print` no
  pintaba nada, aunque la lógica por frame siguiera tickeando. Sonaba a "el plugin se descarga".
- **Causa 1: `ExitGame` no significa "cerrar el proceso".** El gancho de `ExitGame` es
  `CGame::Shutdown` (0x4A49E0), y el binario lo llama en la máquina de estados del frontend
  (`call 0x4A49E0` en 0x60057D y 0x6005C9, dentro de `CGame::Process`) cuando se abandona la
  sesión. `Script.OnExitGame` paraba la corrutina y `PluginsLoader.DispatchShutdown` llamaba a
  `Shutdown`, que en la clase base hacía `Unsubscribe()`: el `Script` se quedaba sin el handler de
  `RestartGame` para siempre. Además, el flujo de *partida nueva* solo lanza `InitGame`
  (`InitialiseGame` 0x4A5C40, llamada en 0x600411 cuando `CMenuManager.m_bWantToLoad`
  —0x86966C— está puesto), mientras que `RestartGame` (`CGame::ReInitGameObjectVariables`
  0x4A4850) solo se dispara desde `CGame::InitialiseWhenRestarting` (0x4A4670), que es el camino
  de *cargar partida*. El `Script` escuchaba únicamente `RestartGame`, así que una partida nueva
  no lo resucitaba.
- **Causa 2: `Game.IsShuttingDown` era un latch.** `Game.OnExitGame` lo ponía a `true` y nada lo
  volvía a bajar. A partir de ahí `Game.Hud.Print`, `Game.SpawnVehicle`, `GameMouse` y `UiMode`
  se negaban a tocar el juego para el resto del proceso.
- **Solución:** `Script` escucha `InitGame` **y** `RestartGame`, y su `Shutdown` ya **no** se
  desuscribe (un assembly no se descarga; el plugin sigue vivo). Como red de seguridad,
  `GameEvents.GameGeneration` incrementa con cada mundo (`InitGame`/`RestartGame`) y `OnTick`
  reinicia la corrutina si la generación no coincide, aunque el evento se lo haya perdido.
  `Game` baja `_shuttingDown` en `InitGame`/`RestartGame`. Tests:
  `ScriptStartsMainAgainAfterQuittingToTheFrontend`, `ScriptStartsMainAgainWhenASaveIsLoaded`
  (**162/162**).
- **Lo que NO se toca:** volver al menú sigue parando la corrutina (`OnExitGame`) y sigue
  llamando a `Shutdown` en cada plugin; lo que cambia es que eso ya no es definitivo. Si un mod
  abre ficheros/handles en el constructor, cerrarlos en `Shutdown` y no reconstruirlos en
  `GameEvents.InitGame` sigue siendo responsabilidad suya.
- **Verificación en partida:** `gtabridge-2026-12-06_202926.log` (`version 1.0.3 | fingerprint:
  exact`, `hooks: 11`, plugins `DosPlugins.Teclas`/`DosPlugins.Misiones`). En esa sesión el
  `MissionScope` se cerró tres veces (`MissionScope('Ve al punto') cerrado: 1 entidades,
  0 modelos` a las 20:29:54, 20:30:16 y 20:30:24), con la misión lanzada de nuevo tras
  `Esc` → menú → partida nueva; el autor confirmó que la misión y el HUD de `Teclas` vuelven a
  funcionar. Sin AV. (La 1.0.2 se probó a las 20:02–20:04 con el mismo mod y ahí el `Script`
  se quedaba muerto al reiniciar.)

### 5.36 `ScriptGlobals`: globales `$n` con rango, nombres y reclamo

- **Problema:** `$n` vive en el offset `n * 4` de `ScriptSpace`, pero el límite real no es 16383
  sino `varSpace / 4 - 1` (8583 en el `main.scm` original, 12800 en el de 51.204 bytes de las
  pruebas). `CTheScripts.Globals` solo valida los 260.512 bytes de `ScriptSpace`, así que un slot
  fuera del espacio de variables escribía en el bytecode. Además cada mod repetía el `* 4`, el
  cálculo del límite y no había forma de que dos plugins detectasen que comparten slot.
- **Solución:** `GTABridge.Gameplay.ScriptGlobals` lee la cabecera en cada acceso y valida
  `$2..LastSlot`; `GetInt`/`SetInt`/`GetFloat`/`SetFloat` lanzan `GameplayException` con el rango
  válido y `Try*` devuelven `false`. `VariableSpace`/`LastSlot`/`IsValidSlot`/`IsSafeSlot`
  exponen el cálculo (la zona `$8584+` es la que el script original no puede referenciar).
  `Claim(owner, name, slot)` registra el slot en un diccionario estático del proceso y
  `Bind(owner).Add(...)` devuelve `ScriptBindings`, el equivalente de `SCM.bind` de CLEO Redux.
- **Detalle de ciclo de vida:** `GameplayRuntime` escucha `InitGame` y se suscribe en
  `Main.Init` (`Attach`), porque `InitGame`/`RestartGame` llegan antes del primer tick y
  `GameProcess` corre después del tick. Sin eso, el primer `Main` veía `VariableSpace == 0` y el
  helper desactivaba la variable.
- **Límite que no cubre:** el registro es por proceso, no conoce las variables del script del
  juego. Para un slot nuevo: `$8584+` o declararlo en el `main.scm`. El demo `VCGlobalVarDemo`
  añade el magic (`0x47564200 | valor`) para distinguir "lo mío" de una variable ajena y detectar
  si el juego lo pisa; el helper no impone ese formato.
- **Tests:** `ScriptGlobalsTests` (rangos con 34.336/51.204/260.512 bytes, arena, claims,
  bindings y acceso fuera del juego) — **187/187**. **Verificado en partida**
  (`gtabridge-2026-12-06_225648.log`): `$8584` creada y recuperada con valor 3, `varSpace=51204`.

### 5.37 `Ped.SetModel`: el `this` generado y el ciclo de vida de una skin

- **Problema:** el primer arnés de la Fase 9 (`PedPopTest`, **NUM5**) cerraba el juego al cambiar el
  modelo de los peds de ambiente. El log terminaba justo después de `ped handle=... model=...` sin
  la línea siguiente: no había excepción gestionada.
- **Causa principal (la que ya estaba estudiada):** `SetModel` llamaba a los métodos generados
  `Raw.DeleteRwObject()` y `Raw.SetModelIndex((uint)model.Id)`. `tools/Generator` emitía los
  delegados de la vtable con `CEntity thisArg` (`public delegate void CEntity__SetModelIndex(CEntity
  thisArg, uint modelIndex)`) y los invocaba con `this`. Un parámetro de tipo clase se marshaliza
  como la **dirección del objeto managed**, no como `BaseAddress`; el juego leía los campos del
  wrapper como si fueran el ped nativo y saltaba la AV en la primera llamada. Es exactamente el
  mismo fallo que ya se había documentado para `CEntity.UpdateRwFrame` (Eip=0x489360,
  Ecx=dirección managed) en el lote de recogibles; al escribir `SetModel` se reutilizaron esos
  métodos sin recordar la regla.
- **Causa secundaria:** aun con el `this` correcto, `CPed::SetModelIndex` está escrito para un ped
  **en creación**: sin clump, sin arma en la mano, sin tarea y todavía fuera de `CWorld`. Un ped
  vivo tiene `m_pCurWeaponAtomic` (0x1F0) apuntando dentro del clump que se destruye y está en las
  listas de sector/audio/renderer; liberar el clump deja el arma y las referencias de la tarea
  colgando. `Ped.KillPlayer` (0x01CA) no era el culpable: su handler lee el handle del char y el
  índice de jugador y llama a `CPed::SetObjective` (0x521F10).
- **Solución generador:** `EmitVtable` y `EmitNative` emiten `IntPtr thisArg` y pasan
  `(IntPtr)BaseAddress` en cualquier miembro `vtable`/`ThisCall`; `CEntity.Methods.cs` se regeneró
  (36 delegados). `GeneratedDelegatesTests` falla si un delegado anidado vuelve a tomar una clase
  wrapper como primer parámetro. El overload `CEntity.SetModelIndex(short)` ahora delega en el
  `uint` virtual (llamar a 0x4898B0 directamente es `CEntity::SetModelIndex` y se salta el override
  de `CPed`/`CVehicle`).
- **Solución `SetModel`:** reproduce el ciclo de `CPed::Undress` (0x4EF030) + `CPed::Dress`
  (0x4EEFD0) sin el `RequestSpecialModel` destructivo: `RemoveWeaponModel(-1)` (0x4FFD80) para
  soltar el arma, `CWorld.Remove` (0x4DB310) para desengancharlo, `DeleteRwObject`, `SetModelIndex`
  (crea el clump nuevo), `CWorld.Add` (0x4DB3F0) y el reset de tarea de `Dress`
  (`PedState = IDLE`, `LastAction = 0`, `Objective/PreviousObjective = 0`, `WaitState = 0`).
  Lanza `GameplayException` para el jugador (usa `CPlayerInfo.SetPlayerSkin`) y para un ped dentro
  de un coche. **El arma visible se pierde**: hay que volver a dársela.
- **Lo que no se debe usar para peds de ambiente:** `UNDRESS_CHAR` (0x0352) llama a
  `CStreaming::RequestSpecialModel` (0x40AA60) con el índice de modelo actual del ped; esa función
  **borra los demás peds que usan ese modelo** y reemplaza el modelo del slot. Es el camino de las
  skins del jugador (slot dedicado), no un cambio por ped.
- **Verificado en partida (2026-12-13, `gtabridge-2026-12-13_115707.log`):** **NUM5** cambió 10,
  5, 9, 10 y 7 peds en cinco pulsaciones (incluidos cops con modelo 1, 97 y 98), con
  `model OK`/`objective OK` para cada uno y `failed=0`; **NUM6** restauró 5, 9, 6 y 7 (los que
  seguían vivos; la primera pasada dio `stale=10` porque la población ambiente ya había
  desaparecido). **NUM8** dio las nueve comprobaciones `OK` y **NUM9** rechazó `infernus` con
  `GameplayException`. Sin AV ni cierre.

---

### 5.38 `Population`: apagar la población sin tocar los peds

- **Problema:** la capa fácil sabía enumerar y clasificar peds, pero no controlar lo que el juego
  genera. `Density = 0` solo reduce el objetivo de `AddToPopulation` (y el nivel de búsqueda puede
  seguir pidiendo policías); `MaxPeds = 0` es pegajoso pero tampoco borra a los que ya están en la
  calle, y no hay una forma limpia de vaciar la ciudad.
- **Solución:** `GTABridge.Gameplay.Population` agrupa densidad, topes, tipo forzado, supresión y
  limpieza con `PopulationStats` en un solo escaneo. `Spawning = false` instala un detour perezoso en
  `CPopulation::AddToPopulation` (0x53BA80) que guarda el trampolín y lo llama mientras está
  encendido; `CPopulation::Update` y `GeneratePedsAtStartOfGame` pasan por ahí, así que la calle se
  queda sin spawns a pie sin tocar el reloj ni `CPopulation::ManagePopulation` (que también hace la
  limpieza de lejanos y de cadáveres).
- **Limpiar:** `ClearAmbient` recorre una instantánea del pool y borra solo peds `IsAmbient` a pie,
  con `CPopulation::RemovePed` (0x53B160), que es exactamente
  `CWorld::Remove` + `delete` (el mismo camino que usa `CWorld::ClearPedsFromArea`). Incluye
  cadáveres. **Los que van dentro de un coche se saltan**: el vehículo guarda el puntero al asiento y
  borrarlos dejaría un `m_pDriver`/`pPassengers` colgando; se van con el coche.
- **Persistencia:** `CPopulation::Initialise` resetea `PedDensityMultiplier` y
  `AllRandomPedsThisType` al cargar o empezar partida, y `CMissionCleanup::Process` hace lo mismo al
  cerrar misión; `MaxNumberOfPedsInUse` no se resetea. `ApplyPersistent()` se suscribe una sola vez a
  `InitGame`, `RestartGame` y `MissionEnd` y reaplica lo configurado; cada asignación recuerda su
  valor, para no pisar con los valores por defecto lo que nunca tocó el mod.
- **Trampa:** `AddToPopulation` solo crea peds de ambiente a pie. Conductores y pasajeros de tráfico
  los crea `CCarCtrl` con `AddPedInCar` y no pasan por el hook; para vaciar también el tráfico hay
  que bajar `World.SetCarDensity` o quitarlos a mano. Está documentado en §5.18 de
  `docs/comandos-gameplay.md`.
- **Trampa verificada con dos AV (2026-12-13): los tipos que cambian de modelo no se pueden
  forzar.** `AllRandomPedsThisType` sustituye el **tipo** que `AddToPopulation` pasa a `AddPed`,
  pero no el **modelo** que ya eligió la zona. Con `Cop` (6), `CPopulation::AddPed` (0x53B600) le
  pasa el modelo (WMORI, 56) al constructor de `CCopPed`, que espera un subtipo 0..5 y solo llama a
  `SetModelIndex` en ese rango; el ped se queda con `m_nModelIndex = -1` y el `CWorld::Add` interno
  revienta en `CEntity::GetBoundRect` (0x4BB5C0 -> 0x4893D0, `ms_modelInfoPtrs[-1]`; dump
  `crash-20261213-124013`). Con `Emergency`/`Fireman` el constructor cambia a los modelos 5/6, que
  la población no ha pedido a streaming, y `CPed::SetModelIndex` (0x50D900 -> 0x407890) construye el
  clump desde un puntero nulo (`0x640D0B` leyendo `[0+8]`; dump `crash-20261213-131942`). La opcode
  03DF sufriría lo mismo. Por eso `ForcedType` solo acepta `CivMale`, `CivFemale`, `Gang1..9`,
  `Criminal` y `Prostitute`: esos pasan por `CPed(type, model)` y conservan el modelo, así que la
  única forma de cambiar la piel es el hook previo al spawn (9.4) o `Ped.SetModel` con el modelo
  cargado.
- **Trampa (2026-12-13, vista en partida): `IsPlayerFriend` no sirve como filtro de "no tocar".**
  Es `bScriptPedIsPlayerAlly` (`bfFlagsK`, 0x156, bit 4; la opcode 04F5 pone y quita exactamente ese
  bit), y en una partida con scripts o mods puede estar puesto en **todos** los peds, incluido el
  jugador. `mimenu` lo usaba en *Zombies* y en *No pedestrians* y las dos cosas eran un no-op
  (`near=12` y `removed 0` con la calle llena). Ni `Zombies` ni `ClearAmbient` lo consultan ya; el
  filtro bueno es `IsAmbient` + a pie + no ir dentro de un coche.
- **Hook de spawn (9.4):** `ForcedType` y `ModelOverride` ya no escriben
  `AllRandomPedsThisType`; el detour de `CPopulation::AddPed` (0x53B600) reescribe `(pedType,
  modelIndex)` solo mientras corre `AddToPopulation` (un bool estático marca la ventana). Eso
  arregla tres cosas: **las bandas vuelven a spawnear** (la rama de grupo del motor dependía de
  `AllRandomPedsThisType`, y dejaba de crear peds normales), **el modelo 0 (PLAYER1)** que la tabla
  de la zona puede devolver se sustituye por un civil cargado (antes salían **clones del jugador**
  con `Criminal`), y los tipos `Cop`/`Emergency`/`Fireman` que lleguen por la variable del motor se
  convierten a civiles en vez de reventar. `mimenu` *Zombies* ahora pone `ModelOverride = Male01`
  (modo persistente: los spawns nuevos nacen zombis) y *Restore models* lo quita.
- **Piel del tipo forzado (9.4):** `ForcedType` solo cambiaba la clase, así que la calle seguía
  llena de peatones normales y el ajuste no se veía. Ahora el setter lee de `data/default.ide` los
  modelos que ese archivo declara para cada tipo (`CBa`/`CBb` = `Gang1`, `HNa`/`HNb` = `Gang2`,
  `SGa`/`SGb` = `Gang3`, `CLa`/`CLb` = `Gang4`, `GDa`/`GDb` = `Gang5`, `BKa`/`BKb` = `Gang6`,
  `PGa`/`PGb` = `Gang7`, `BMYCR`/`WMYCR`/`WMYPI` = `Criminal`, `HFYPR`/`BFYPR`/`WFYPR` =
  `Prostitute`), los resuelve **por nombre** (`Model.Find`, nunca por id, para no romper una
  conversión total) y los mantiene con `Streaming.KeepLoaded`. El detour alterna entre ellos y, si
  el modelo todavía no está cargado, deja el de la zona para ese spawn. `Gang8`/`Gang9` no tienen
  modelo en este `default.ide` y los civiles son decenas de modelos, así que esos tipos solo
  cambian la clase. `ModelOverride` gana sobre la piel del tipo. Evidencia: al aplicar,
  `Population: ForcedType Gang1 spawns with model(s) CBa (83), CBb (84) ...`; la primera sustitución
  deja `Population: ambient spawns with ForcedType Gang1 use the model 83 ...`; `mimenu` muestra
  los ids en *Live* (`new peds: models 83/84`) y en su log (`forced GANG1, skin 83/84`).
  **Verificado en partida el 2026-12-13** (`gtabridge-2026-12-13_150314.log`): `GANG1` (83/84),
  `GANG4` (89/90) y `Criminal` (30/48/73) aplicados desde `mimenu`, con `ambient spawns ...
  use the model 83/89/30`, sin AV; el usuario confirmó que la calle cambia de aspecto.
- **Eventos de spawn (9.4):** `PedSpawning` (`PedSpawn` con `Type`, `Model`, `Position`),
  `PedSpawned` (`Ped`) y `PedRemoved` (`Ped` antes de borrar). Se instalan **perezosamente** al
  suscribir el primer handler (`EnsureAddPedHook`/`EnsureRemovePedHook`, 0x53B600 y 0x53B160) y
  exigen el hilo del juego en el `add`. `PedSpawning` corre **después** de `ForcedType`/
  `ModelOverride`, así que el handler ve lo que se va a usar y puede cambiarlo; el tipo debe ser
  forceable y el modelo un ped cargado, y lo que no cumpla se ignora con un warning (un `Cop` o un
  modelo sin stream revientan el motor). **No hay cancelación**: `AddToPopulation` usa el puntero que
  devuelve `AddPed`, así que devolver `null` sería un AV; para cortar spawns está `Spawning = false`.
  `PedSpawned` corre **dentro** de la pila de `AddToPopulation`, así que un handler no debe hacer
  trabajo pesado ni reentrante: `mimenu` encola el handle y llama a `KillPlayer` en el tick
  siguiente (y limpia la cola en `OnRestart`, porque un mundo nuevo invalida los handles).
  `PedRemoved` se lanza antes del original para que el ped aún se pueda leer. Los hooks no se
  desinstalan en `ExitGame`: ese evento es `CGame::Shutdown`, que también salta al volver al menú,
  y quitarlos rompería la siguiente partida (un plugin .NET tampoco se descarga). **`PedSpawned`
  verificado en partida el 2026-12-13** (`gtabridge-2026-12-13_152735.log`): 1500 spawns encolados
  (`zombie spawn N handle=... model=7 -> attack`) y el usuario confirmó que los zombis nuevos
  atacan. `mimenu` registra ahora también los 3 primeros `PedSpawning`
  (`PedSpawning N type=... model=... pos=...`) y `PedRemoved` (`ped removed N handle=... ambient=...`)
  de cada partida, así que la siguiente pasada deja la evidencia de los otros dos.

### 5.39 Estado legible del ped: los flags no tienen opcode de vuelta

- **Problema:** Vice City no tiene `IS_CHAR_FROZEN`, `IS_CHAR_VISIBLE` ni equivalentes para casi
  todos los flags que escriben los `SET_CHAR_*`. El setter ponía un bit y el mod no tenía forma de
  preguntarlo; la única alternativa era repetir el estado en una variable propia que se desincroniza
  en cuanto el motor o otro mod lo cambia.
- **Solución:** `Ped` lee el campo nativo directamente (`Memory.ReadBit` para los bits y
  `Memory.ReadByte`/`ReadInt16` para los valores). No llama a ningún opcode, no asigna memoria y
  devuelve `false`/`0` en un handle viejo. Los offsets están verificados contra el decompilado de
  Vice City: `FREEZE_CHAR_POSITION` (04D7) escribe `CPhysical::bIsFrozen` (0x11B bit 0),
  `SET_CHAR_VISIBLE` (0337) `CEntity::bIsVisible` (0x52 bit 2), `SET_CHAR_PROOFS` (02AB) los cinco
  `CEntity::b*Proof` (0x52-0x53) y `SET_CHAR_ONLY_DAMAGED_BY_PLAYER` (02B8)
  `CEntity::bOnlyDamagedByPlayer` (0x53 bit 5).
- **Mapa de bits del ped:** `CPed::bfFlagsA` (0x14C) a `bfFlagsM` (0x158), ocho bits por byte, en el
  orden del decompilado. Algunos nombres de plugin-sdk no coinciden con el uso real
  (`bIsBeingJacked` es `bGonnaKillTheCarJacker`; `bFiringWeapon` es `bIsShooting`), así que la capa
  expone los que tienen un `SET_CHAR_*` que los escriba o un significado claro. **Trampa:** el orden
  es por bit lineal, no por byte "temático": `bPedIsBleeding` es `bfFlagsD` 0x14F **bit 2**, no
  0x14E; contar mal desplaza todos los getters siguientes. `IsBleeding` se corrigió en la primera
  compilación.
- **Máscaras de amenaza:** `SET_CHAR_THREAT_SEARCH` (011A) hace `m_fearFlags |= pedThreat`, no
  reemplaza. Los bits 0..19 son tipos de ped (`PED_FLAG_CIVMALE`, `PED_FLAG_GANG1`, ...) y los bits
  20..25 las fuentes especiales (`PED_FLAG_GUN`, `COP_CAR`, `FAST_CAR`, `EXPLOSION`, `FIREMAN`,
  `DEADPEDS`). `PedThreat` los nombra; `ClearThreatSearch` (01ED) pone `m_fearFlags = 0`.
- **Armas:** `GET_CHAR_WEAPON_IN_SLOT` (04B8) resta uno al slot, así que es **1-based**;
  `WeaponSlot.Slot1..Slot10` ya lleva ese número y `Ped.GetWeapon(int)` lo documenta. `SET_CHAR_SAY`
  no existe en Vice City (la tabla de opcodes lo marca *unsupported*), y el `CPed::Say` interno
  (0x5226B0) recibe ids de la tabla privada de sonidos, así que no se expone `Ped.Say`.
- **Verificado en partida el 2026-12-13** (`gtabridge-2026-12-13_203522.log`): el botón *Ped state*
  de `mimenu` leyó al jugador y al peatón ambiente más cercano (`model=56 money=400 accuracy=60
  anim=Man personality=SensibleGuy threat=Gun, Explosion, DeadPeds`) y el ciclo
  `frozen False->True`, `visible True->False`, `proofs None->All`, `money 400->1234`,
  `accuracy 60->77`, `threats Gun, Explosion, DeadPeds->Gun, Explosion` devolvió `OK`; después
  restauró los valores. Sin AV ni warnings del SDK.

### 5.40 Vehículos: el flag de policía, las puertas y la altura del coche

- **`IsLawEnforcement` no es el flag `bIsLawEnforcementVeh`.** plugin-sdk VC llama así al bit 0 de
  0x1FC, pero el decompilado (`reVC`, `CVehicle.h`) demuestra que ese bit es `bIsLawEnforcer`
  ("persiguiendo al jugador ahora") y que `CVehicle::IsLawEnforcementVehicle` (VC 1.0 EN:
  **0x5B7D60**) es un **switch por modelo** (`MI_POLICE`, `MI_ENFORCER`, `MI_PREDATOR`, `MI_RHINO`,
  `MI_BARRACKS`, `MI_FBIRANCH`, `MI_VICECHEE`). La capa llama al nativo: un coche de policía creado
  por script es ley aunque no tenga conductor, y uno pintado de policía no lo es.
- **`CDoor::nState` no es "está abierta".** Es el estado de vaivén (`DOORST_SWINGING/OPEN/CLOSED`)
  y solo lo escribe `CDoor::Process`, que corre cuando el estado de daño de la puerta es
  `DOOR_STATUS_SWINGING`. `POP_CAR_BOOT` (0x04E1) pone el **ángulo** de la puerta en su posición
  abierta y rota el nodo, sin tocar `nState`; `CLOSE_ALL_CAR_DOORS` (0x0508) llama a
  `CAutomobile::CloseAllDoors`, que solo cierra las cuatro puertas laterales (ni maletero ni capó).
  Por eso `Car.IsDoorOpen` compara el ángulo con el de cerrado, igual que `CDoor::IsClosed`, y la
  prueba abre la puerta delantera izquierda con la animación de entrada de un peatón (visible) y
  comprueba que `CloseDoors` la deja cerrada.
- **`PlaceOnGround` tiene que sumar la altura del coche.** La primera versión ponía el **origen**
  (el centro del chasis) a la altura del suelo y el coche quedaba medio enterrado (visto en
  partida, 2026-12-13). El motor suma `-CColModel.m_boundBox.min.z`
  (`CVehicle::GetHeightAboveRoad`) en `CAutomobile::PlaceOnRoadProperly`; ahora `PlaceOnGround` hace
  lo mismo (`height above the road=0.99` en el log). No alabea el coche a la pendiente y, si no hay
  suelo debajo (agua, fuera del mapa), lo deja como estaba.
- **`Car.SetModel` no se expone.** Cambiar un coche por un modelo de otra apariencia (coche→barco)
  puede tumbar el juego; se documenta como no soportado y `Car.Create` sigue eligiendo la clase
  correcta por el `.ide`.
- **Verificado en partida el 2026-12-13** (`gtabridge-2026-12-13_235104.log`): `mimenu test
  10.3-vehicles: PASS` con los seis modelos, `police` como ley, la puerta abierta por el peatón y
  cerrada por `CloseDoors`, `PopBoot`, salud 1000→600→1000, la altura de 0.99 y la chatarra tras
  `Explode`.

### 5.41 Objetos y mundo: daño sin salud, handles de pickup y tablas globales

- **`CObject::ObjectDamage` no es "quita salud".** Vice City no guarda salud de objetos: la función
  (VC 1.0 EN, **0x4E0990**) sale enseguida si `m_nCollisionDamageEffect == 0` o si
  `!bUsesCollision`, y solo aplica el efecto de `data/object.dat` cuando
  `amount * m_fCollisionDamageMultiplier > 150`. El efecto `60` de `woodenbox` (multiplicador 1.5)
  necesita más de 100 de daño: `Damage(50)` no hace nada y `Break()` (1000) lo destruye. No lo borra:
  pone `bIsVisible` y `bUsesCollision` a `false` y el objeto sigue en el pool, así que
  `MapObject.Exists` sigue siendo `true` y lo que se comprueba es `HasCollision`. Por eso la prueba
  de partida usa `woodenbox` y no una caja cualquiera: sin entrada en `object.dat` el golpe se
  ignora en silencio.
- **El handle de un pickup codifica hueco y contador.** En VC es
  `slot | (m_nIndex << 16)` (`CPickups::GetNewUniquePickupIndex`), y `GetActualPickupIndex`
  (0x43D360) comprueba que el contador del handle coincide con el del hueco antes de devolver el
  índice bajo. El campo del wrapper en `0x24` que plugin-sdk llama `wUniqueId` es ese `m_nIndex`.
  `Pickup.TryGetAt(slot)` reconstruye el handle para que `Remove` (que vuelve a validar el contador)
  funcione sobre un recogible encontrado al recorrer `aPickUps`; devolver solo el hueco habría hecho
  que el borrado fallara en silencio.
- **`CTheCarGenerators` sí tiene direcciones verificadas.** El array `aCarGenerators` está en
  **0xA0DC94** (stride 0x2C) y el contador `NumOfCarGenerators` en **0x975360**; `Create` devuelve el
  índice, así que es el handle. Un modelo negativo significa «elige un coche de la zona». No hay
  opcode para borrar un generador: se apaga con `Switch(0)`.
- **`CZoneInfo::pedGroup` (0x42) es el grupo de `pedgrp.dat`.** Lo confirma
  `CTheZones::SetPedGroup`, que escribe ese campo en el hueco de día o de noche. La tabla
  `CPopulation::ms_pPedGroups` no tiene dirección verificada, así que la capa lee el grupo de la zona
  y para cambiarlo usa el opcode `SET_ZONE_PED_GROUP` (`Zone.SetGroup`), no una copia propia.
- **Lo que no se expone y por qué.** Los blips no se enumeran porque `ClearBlip`/`ChangeBlip*`
  necesitan el handle completo con su contador y `CRadar` solo guarda el hueco; `Stats` no tiene un
  `GetStatValue(indice)` porque en VC los contadores son globales sueltos; y `MapObject` no tiene
  `Health` ni `AttachTo` entre objetos (para seguir a otro, offset + `SetPosition` cada frame).
- **Verificado en partida el 2026-12-14** (`gtabridge-2026-12-14_092603.log`): `mimenu test
  10.4-objects-world: PASS` con `woodenbox` (estático, colisión, `Damage(50)` sin efecto,
  `Break()` que apaga la colisión), la zona del jugador con su `PedGroup`, el clima forzado y
  restaurado (`ExtraSunny`, `forced=None` tras `ReleaseWeather`), un pickup de $100 creado y
  encontrado en la tabla (`handle=131072 slot=0 actual=0`) y un generador creado con `admiral`
  (`model=#175`, apéndice en 0, `Switch(0)` y `enabled=False`). No se ve ningún coche porque el
  generador nace desactivado; además `COMMAND_CREATE_CAR_GENERATOR` suma **0.015** a la Z
  (`Script2.cpp`), por eso la posición vuelve `10.828` cuando se pidió `10.813` y la comprobación
  usa 0.05 de margen.

### 5.42 Jugador, misión y cámara: lo que Vice City guarda y lo que no

- **La misión es un flag, no un objeto.** `CTheScripts::IsPlayerOnAMission` (0x44FE30) devuelve
  `OnAMissionFlag != 0 && ScriptSpace[OnAMissionFlag] == 1`; el índice del flag está en **0x978748**
  y el motor lo fija al lanzar la misión. La capa expone ese nativo como
  `GameEvents.IsPlayerOnAMission` y `Mission.IsActive` (y `Player.IsOnMission`), así que la prueba de
  partida levanta el flag a mano para comprobar el ida y vuelta sin lanzar una misión.
- **`MISSION_HAS_FINISHED` solo hace algo dentro de un hilo de misión.** El handler comprueba
  `CRunningScript::m_bIsMissionScript` y sale si es falso (reVC `Script.cpp`), de modo que
  `Mission.Finish`/`End` desde el hilo de un plugin es un no-op; el cierre real de las entidades de
  un mod es `MissionScope`. `Fail` sí escribe `FailCurrentMission`, que procesa el script de misión.
- **VC no guarda nombres de misión.** El header de `main.scm` solo trae tamaños y offsets
  (`ReadMultiScriptFileOffsetsFromScript` llena `MultiScriptArray`), y `CRunningScript::Init` escribe
  `"noname"` en cada hilo, así que `Mission.Name` devuelve vacío para las misiones originales; un
  hilo que el mod nombre con `CRunningScript.Name` sí se lee mientras sea la misión activa.
- **No hay campo de objetivo.** `Mission.SetObjective`/`ClearObjective` son la caja de ayuda de
  `Text` (`CHud.SetHelpMessage` permanente y `CLEAR_HELP`), no un estado del motor.
- **`Player.CurrentWeapon` lee la tabla real de armas.** `CPed::m_aWeapons` está en **0x408**
  (`CWeapon[10]`, stride `0x18`, el tipo en `CWeapon::m_eWeaponType` +0) y el slot en mano es
  `m_currentWeapon` en **0x504**; el valor coincide con el opcode `GET_CURRENT_PLAYER_WEAPON`.
  `MaxHealth`/`MaxArmour` son los bytes de `CPlayerInfo` en **0x143/0x144** (100 en una partida
  normal); se suben con `IncreaseMaxHealth`/`IncreaseMaxArmor` (`055E`/`055F`) o escribiendo
  `CPlayerInfo.MaxHealth`/`MaxArmour`. `Zone` es `Zone.At(Position)` y `Vehicle` el alias de
  `CurrentCar`.
- **La cámara sí tiene modo y objetivo legibles.** `CCam::m_nCamMode` está en **0xC** y
  `m_pCamTargetEntity` en **0x1B0**. `Camera.Mode` lee y escribe ese `short` (el setter no monta
  objetivo ni posición: eso lo hacen `PointAt*`/`SetFixedPosition`), y `Camera.Target` convierte el
  puntero en `Entity` mirando los 3 bits de `CEntity::m_nType` en **0x50** (`2` vehículo, `3`
  peatón, `4` objeto) y el `GetRef` del pool.
- **Verificado en partida el 2026-12-14** (`gtabridge-2026-12-14_094600.log`): `mimenu test
  10.6-player-mission-camera: PASS` con `money=0 wanted=0 health=100/100 armour=0/100
  zone='STREET3' weapon=Unarmed`, el admiral como `Vehicle` (handle 769), `Camera.Mode=CamOnAString`
  con `Camera.Target=Car#769`, el flag de misión instalado en `$8585` y subido por la prueba
  (`IsActive=true`, `Name=''`), la caja de objetivo y el flag bajado (`IsActive=false`).

### 5.43 Audio, FX, texto y HUD: tablas tipadas y dos trampas del motor

- **Los sonidos de menú no son opcodes.** VC no tiene `PLAY_FRONTEND_SOUND`; el camino real es
  `cDMAudio::PlayFrontEndSound` (**0x5F9960**), que llama a `PlayOneShot` sobre
  `m_nFrontEndEntity`. `FrontEndSound` fija los ids de `eSound`: `MenuStarting=169`,
  radio `176/177`, `Hud=179`, `HighlightOption=195`, `EnterOrAdjust=196`, `Back=197`, `Fail=198`,
  `AudioTest=199`. `ProcessFrontEnd` usa siempre `FRONTEND_VOLUME` y solo lee el volumen del evento
  para los `BULLETTRACE`, así que el `volume` del nativo no cambia estos sonidos. La capa llama al
  nativo directo (no por SCM): fuera del juego lanza `GameplayException` en vez de tocar 0x5F9960.
- **Hay dos tablas de partículas y no son intercambiables.** `CREATE_SINGLE_PARTICLE` indexa
  `tParticleType` (`Spark=0`, `Smoke=20`, `ExplosionMedium=42`, … hasta `HeatHazeInDist=82`) y
  `ADD_MOVING_PARTICLE_EFFECT` indexa `eParticleObjectType` (`PavementSteam=0`, `DarkSmoke=4`,
  `ExplosionOnce=19`, …). La primera versión del overload tipado usaba `ParticleObject` para
  `Fx.Particle`, que es la tabla equivocada; se sustituyó por el enum `ParticleType` (83 valores de
  `src/renderer/ParticleType.h`) y `Fx.MovingParticle` se queda con `ParticleObject`.
- **`LOAD_MISSION_TEXT` puede colgar el juego.** `CText::LoadMissionText` busca el nombre en la
  tabla de offsets que declara el `main.scm` y recorre chunks hasta encontrar TKEY+TDAT; si el
  offset no apunta a una tabla GXT válida, el bucle no avanza (`m_ChunkHeader.size == 0`) y el hilo
  del juego se queda dentro para siempre (no es un AV: es un cuelgue, y Windows marca la ventana
  como «No responde»). Pasó en la primera pasada de 10.7 (`gtabridge-2026-12-14_100140.log`, última
  línea `Fx: player health=100`): la prueba llamaba `LoadMissionText("MAIN")`. La prueba ya no lo
  usa; el método curado comprueba `CText::HasMissionTextOffsets` (0x21) y documenta que solo vale
  con una tabla que el propio `main.scm` declare.
- **`FLASH_HUD_OBJECT` solo marca el elemento.** El handler escribe `CHud::m_ItemToFlash`; el HUD
  lo pinta durante unos frames. El radar (`8`) se ve claramente porque se redibuja entero, mientras
  que salud (`4`) y armadura (`3`) son un matiz sobre las barras y con los valores al máximo casi no
  se aprecian; la llamada se comprueba por el log, no por el destello.
- **Verificado en partida el 2026-12-14** (`gtabridge-2026-12-14_101345.log`): `mimenu test
  10.7-audio-fx-hud: PASS` con el sonido one-off y el loop (`Sound(257)`), los cuatro beeps de
  menú, los slots de misión vacíos (`slot1 loaded=False finished=False`), los GXT (`M_PASS` en
  centro y abajo-derecha, caja `HELP1`), dos explosiones (una de granada y otra silenciosa de mina
  con el jugador protegido a 100 de salud), la partícula `Smoke` y el `PavementSteam` de 1500 ms,
  las coronas y el fogonazo, y el HUD (radar oculto y restaurado, dos timers, tres contadores,
  barras de widescreen y `Flash(Health/Armor/Radar)`). El audio y los textos se comprobaron a ojo y
  oído durante la prueba.

### 5.44 Calidad de la capa: generación del mundo, asignaciones y guardas

- **Cargar una partida reconstruye los pools y puede reutilizar la dirección.** El motor destruye
  las entidades y vuelve a crear las del save; el slot y la dirección de memoria de un ped pueden
  ser los mismos que antes. Comparar el puntero con el pool, como hacían `Ped.Exists`/`Car.Exists`,
  no basta: el handle viejo controlaría la entidad nueva. `CGame::ReInitGameObjectVariables`
  (`RestartGame`) y `CGame::InitialiseGame` (`InitGame`) incrementan
  `GameEvents.GameGeneration` **antes** de lanzar el evento, y cada wrapper de handle guarda la
  generación en que se creó. `Exists` la compara con
  `GameplayRuntime.IsCurrentWorld`; si no coincide devuelve `false`. Los wrappers son `Ped`, `Car`,
  `MapObject`, `Entity`, `Pickup`, `CarGenerator`, `Blip`, `ScriptFire` y `Sound`. `Ensure` lanza
  `GameplayException.Stale`, que ya dice la solución: **no guardes handles entre partidas**, vuelve
  a resolverlos con `World.TryGetPed/Car/Object` o `TryFromHandle`. En tests puros (runtime no
  attached) la comprobación se salta, porque no hay mundo que cargar.
- **Sin cierres ni LINQ en las consultas por frame.** `World.NearestPed/Car/Object` capturaban
  `best`/`chosen` en un `delegate` anónimo, así que reservaban un cierre y un delegado en cada
  llamada. Ahora recorren el pool en línea, igual que `RandomCharInSphere`/`RandomCarInSphere`, y no
  reservan nada propio. `ForEach` sigue siendo la forma sin array; `All()`/`InSphere()` reservan un
  array (documentado) y son para consultas puntuales.
- **Auditoría de asignaciones.** La prueba `10.8-quality` mide
  `GC.GetAllocatedBytesForCurrentThread` sobre 20 pasadas completas (los tres `ForEach`, `Count`,
  `Nearest*`, `Random*InSphere`, el estado del ped/coche/objeto y `Entity`) después de 3 de
  calentamiento, y exige menos de 64 KB por pasada, el mismo tope del smoke (referencia 3176 B/frame
  con 6 plugins). El resultado queda en el log; no se usa LINQ ni `Span<T>` en esas rutas.
- **Guardas de tabla y de argumentos.** Los wrappers nuevos validan antes de llamar al nativo:
  `Fx.Particle` acepta `tParticleType` 0..82 y `Fx.MovingParticle` `eParticleObjectType` 0..21
  (cruzar las dos tablas era el error de la primera versión de 10.7); `Text.LoadMissionText` exige
  un nombre de 1..7 caracteres y la tabla del `main.scm`; `Mission.LoadAndLaunch` rechaza índices
  negativos; `Hud.Flash(HudObject)` solo acepta `Armor=3`, `Health=4` y `Radar=8`; y
  `Audio.PlayFrontEndSound` solo los ids del enum `FrontEndSound`. Son errores del mod, así que se
  validan **antes** de la comprobación de hilo/partida y el mensaje dice qué usar.
- **Pruebas.** Fuera del juego, `GTABridge.Tests/QualityTests.cs` fija las tablas, los mensajes y la
  generación (con `TestSupport.SetGameplayAttached` y una generación falsa sobre el mismo handle).
  En partida, `10.8-quality` es la demo «kitchen sink» (entidades, estado, mundo, jugador/misión/
  cámara, audio/HUD), las 8 guardas y la auditoría; `10.8-staleness-save` crea un ped (congelado),
  un coche, un objeto, un pickup y un `Entity` antes de una carga manual y exige que los valores
  viejos estén stale después; el generador 0 se comprueba cuando el save trae alguno (este
  `main.scm` no declara ninguno y VC no permite borrarlo, así que la prueba no lo crea).
- **Verificado en partida el 2026-12-14.** `10.8-quality`: PASS en
  `gtabridge-2026-12-14_103842.log` con los handles 257/769/6146, el estado leído
  (`proofs=None threat=Gun, Explosion, DeadPeds money=10 accuracy=60 animGroup=Man
  personality=SensibleGuy slot1=UNARMED`), el coche (`origin=Permanent appearance=Automobile
  law=False occupants=0 health=1000 door=Swinging`), el objeto (`static=True collision=True`),
  `World.Count=2/4/28`, `zone='STREET3'`, el pickup en el slot 0, la cámara `FollowPed` y las 8
  guardas; la auditoría dio **10 088 B/pasada** (20 pasadas, tope 65 536) y los descartes/reemplazos
  fueron `old=257 new=3585`, `old=769 new=1025`, `old=6146 new=8193`. `10.8-staleness-save`: PASS
  en `gtabridge-2026-12-14_105222.log` (`RestartGame=1`) con el ped 257, el coche 769, el objeto
  7425 y el pickup 131072 rechazados (`old=False`), las tres `Entity` y el `Entity` del coche
  también, y el jugador presente en el mundo cargado. En esa pasada el save recargado no reutilizó
  los números (`new=False`); el caso «mismo handle, mundo nuevo» lo fija
  `QualityTests.HandlesFromThePreviousWorldAreStale` con una generación falsa, y el log deja
  `new=False` explícito. **Phase 10 cerrada.**

### 5.45 Consola, cámara y título de guardado (Phase 11, 11.1-11.3)

- **Consola (11.1).** `ConsolePresentation` (interno, `Base/ConsolePresentation.cs`) actúa solo
  sobre la ventana de consola creada por `Main.EnsureConsole`: título
  `GTABridge <versión> - GTA Vice City`, buffer de scroll de 2000 filas, banner ASCII al arrancar
  y colores ANSI/VT para hora, nivel y prefijo `[Id]` del plugin. El log de fichero sigue siendo
  texto plano (las pruebas comprueban que no hay `\x1b` en el log ni en `RecentLines`). El color
  se desactiva con `NO_COLOR`, `GTABRIDGE_CONSOLE_STYLE=plain`, salida redirigida o si el console
  host no acepta `ENABLE_VIRTUAL_TERMINAL_PROCESSING`; `=color` fuerza el intento. Los tests
  puros (`ConsolePresentationTests`) fijan el formato sin códigos, el redondeo de colores, la
  política de variables y el banner. **Verificado en partida el 2026-12-14**
  (`gtabridge-2026-12-14_180654.log`, `mimenu test 11.1-console: PASS`): título
  `GTABridge 1.5.0 - GTA Vice City`, banner en la parte superior del buffer de consola, modo de
  consola `0x7` (VT activo) y log de sesión sin secuencias ANSI.
- **Cámara: FOV, punto de mira y modo de arma (11.2).** `CCamera::Process` (dentro de
  `CGame::Process`) copia el FOV de la cámara activa a `CDraw::SetFOV` cada frame; por eso
  `Camera.FieldOfView` no escribe solo `CCam.FOV`: guarda un override persistente (20..150) que
  `Gameplay.CameraFovOverride` aplica a `CDraw.FOV` (0x696658) en el evento
  `GameEvents.GameProcess`, es decir después de `CGame::Process` y antes del render. El override
  se limpia con `Camera.ResetFieldOfView()` o al cambiar `GameEvents.GameGeneration` (nueva
  partida/carga). `Camera.AimPoint` lee y escribe `CCamera::m_f3rdPersonCHairMultX/Y`
  (0xA0D91C/0xA0D924, 0..1, por defecto 0.53/0.40) y `ResetAimPoint()` los restaura;
  `Camera.AimTarget` usa `CCamera::UpdateAimingCoors` (0x467A8C) sobre
  `m_vecAimingTargetCoors` (+0x724). `Camera.SetWeaponMode(CameraMode, minZoom, maxZoom)` /
  `ClearWeaponMode()` / `IsFirstPersonWeaponMode` validan los modos de arma (Sniper,
  RocketLauncher, FirstPerson, M16FirstPerson, HelicannonFirstPerson, Camera) y llaman a
  `SetNewPlayerWeaponMode` (0x46B90D), `ClearPlayerWeaponMode` (0x46FE51) y
  `Using1stPersonWeaponMode` (0x46B8E2). Se añaden a `CCamera` los wrappers
  `AimingTargetCoors`, `PlayerWeaponMode/MinZoom/MaxZoom` (0x700/0x708/0x70A),
  `Find3rdPersonQuickAimPitch` (0x46F7C6) y los citados. Todo valor fuera de rango lanza
  `GameplayException` con remedio antes de tocar el juego. **Verificado en partida el
  2026-12-14** (`gtabridge-2026-12-14_180654.log`, `mimenu test 11.2-camera-fov-aim: PASS`):
  FOV base 91.91, override 95 y 55 aplicados en `CDraw.FOV`, reset a 91.91, `AimPoint`
  0.60/0.45 y reset 0.53/0.40, `AimTarget` de ida y vuelta y modo 34 con min 3/max 12 limpiado a 0.
- **Título de ranura de guardado (11.3).** Los saves de VC (`GTAVCsf*.b`) son una cadena de
  bloques `[uint32 tamaño][datos]` con un checksum aditivo de 4 bytes al final; el bloque 0
  empieza con una descripción UTF-16LE de 0x30 bytes (24 wchar, con relleno a cero) y el
  `SYSTEMTIME`. El juego siempre escribe el nombre de la última misión o la clave GXT `ITBEG`
  ("Al principio..."). `SaveFileFormat` (interno) valida la cadena de bloques y el checksum, lee
  la descripción y la reescribe con relleno a cero y checksum recalculado. `SaveGame` expone
  `Title` (instala perezosamente un detour en `C_PcSave::SaveSlot` 0x61D8B0: tras el guardado
  original parchea el fichero con el título, recalcula el checksum y llama a
  `C_PcSave::PopulateSlotInfo` 0x61D4A0 para refrescar la tabla de ranuras), `SetSlotTitle(slot,
  title)` (parchea un save existente y refresca la tabla), `SlotTitle`/`TryGetSlotTitle` y
  `GetSlotPath`; las ranuras son 0..7 y los títulos 1..22 caracteres imprimibles. Los errores
  (ranura, título vacío/largo/control, fichero ausente o corrupto) son `GameplayException` antes
  de tocar el juego o el disco. Los tests puros (`SaveGameTests`) usan saves sintéticos y
  ficheros temporales. **Verificado en partida el 2026-12-14**
  (`gtabridge-2026-12-14_180654.log`, `mimenu test 11.3-save-title: PASS`): `SaveSlot` con
  `Title='GTABridge test'` parchea fichero y tabla, `SetSlotTitle` pasa de `Patched existing` a
  `Año Nuevo` con el checksum válido y `PopulateSlotInfo` al día, y al limpiar `Title` el juego
  vuelve a escribir `Al principio...`; la ranura de prueba se borra en `Cleanup`. **SDK 1.5.0,
  346 tests.**

### 5.46 Combate, balas, proyectiles y punto de mira (Phase 11, 11.4-11.5)

- **CWeapon (11.4).** `GTABridge/ViceCity/CWeapon.cs` añade los métodos de disparo del binario
  VC 1.0 EN con sus firmas de plugin-sdk: `Fire` (0x5D45E0), `FireFromCar` (0x5D44E0),
  `FireMelee` (0x5D2CE0), `FireInstantHit` (0x5D1140), `FireShotgun` (0x5CD340), `FireProjectile`
  (0x5CCF90), `FireAreaEffect` (0x5CCBB0), `FireSniper` (0x5CC730), `TakePhotograph` (0x5CC450),
  `FireM16_1stPerson` (0x5CBFF0), `FireInstantHitFromCar` (0x5CB0A0), `LaserScopeDot`
  (0x5CC9E0), `AddGunshell` (0x5D0560), `DoBulletImpact` (0x5CEE60), `Update` (0x5CA0B0),
  `Initialise`/`Shutdown`, los helpers estáticos (`InitialiseWeapons`, `ShutdownWeapons`,
  `UpdateWeapons`, `AddGunFlashBigGuns`, `DoDoomAiming`, `DoTankDoomAiming`,
  `DoDriveByAutoAiming`, `MakePedsJumpAtShot`, `BlowUpExplosiveThings`,
  `CheckForShootingVehicleOccupant`) y `PhotographHasBeenTaken`. **Trampa nativa:** el camino de
  jugador de `FireProjectile` (0x5CCF90) solo lanza si la cámara activa está en un modo de
  puntería (`RocketLauncher` 8, `Sniper` 7, `M16_1stPerson` 34 o sus variantes runabout
  39/40/42); con la cámara normal devuelve `false` sin crear el proyectil. El test arma
  `Camera.Mode = CameraMode.RocketLauncher` durante la llamada y lo restaura; para un ped que no
  es el jugador no hace falta. `CProjectileInfo` expone `MaxProjectiles = 32` y `CBulletInfo`
  añade `TryAddBullet` (devuelve el bool nativo) manteniendo `AddBullet` como `void`.
- **Capa fácil (11.4).** `Combat.Fire(Ped)`/`Fire(Ped, CVector)` y
  `Combat.FireFromCar(Ped, lookLeft, lookRight)` usan el arma en la mano (slot activo de
  `CPed::m_aWeapons`), validan el hilo del juego, el handle, el slot, el arma y que el ped esté
  dentro de un vehículo, y lanzan `GameplayException` con la corrección antes de tocar el nativo.
  `Crosshair` envuelve `CWeaponEffects` (`gCrossHair`, 0x9786EC): `Visible`, `Position`, `Color`,
  `Size` (solo finito > 0), `Rotation`, `Show(CVector, CRGBA, float = 1f)`,
  `Show(CVector, float = 1f)` y `Clear()`. `Show` escribe primero `Global.Color` porque
  `MarkTarget` (0x5D5060) del binario solo actualiza activo/posición/tamaño e ignora los
  argumentos de color. `Bullet` (100 slots de `CBulletInfo::aBulletInfos`) y `Projectile`
  (32 slots de `CProjectileInfo::ms_apProjectile`) son vistas vivas al slot con `Exists`,
  `Weapon`, `Position`, `Creator`/`Source`, `Velocity`/`Damage`/`DestroyTime` o `Timer`,
  `Count`, `All()`, `ForEach`, `At`, `TryGetAt`, `Spawn` (con validación de argumentos y
  `CBulletInfo.TryAddBullet`/`CProjectileInfo.AddProjectile`), `Projectile.RemoveAll()` y
  `RemoveDetonators()`. `GameplayRuntime.EntityFromPointer` resuelve `m_pCreator`/`m_pSource`
  recorriendo los pools de peds, coches y objetos, de modo que `Projectile.Spawn` puede usar
  cualquier `Entity` vivo (incluido `Entity.FromCar(car)`).
- **Tests puros y evidencia (11.4).** `GTABridge.Tests/CombatTests.cs` fija los tamaños
  (100/32, `CWeapon` 0x18, `CWeaponEffects` 0x1C), los valores `default` inertes, las guardas
  de `Combat`/`Bullet`/`Projectile` y la validación de `Crosshair.Size`; el total queda en
  **351 tests**. **Verificado en partida el 2026-12-14**
  (`gtabridge-2026-12-14_185835.log`, `mimenu test 11.4-combat: PASS`): modelos
  `mp5=284 rocketlauncher=287 rocket=273`; crosshair `Show`/lectura/`Clear` con color y tamaño
  1.5; `Bullet.Spawn`/`ForEach`/`TryGetAt` con velocidad, daño 25, `DestroyTime` y caducidad;
  `Projectile.Spawn`/`ForEach`/`TryGetAt` con `source=Ped`, temporizador y `RemoveAll`;
  `Combat.Fire` con la MP5 (clip 100->99, estado `WEAPONSTATE_FIRING`); `FireInstantHit`;
  `FireProjectile` con el lanzacohetes y cámara `RocketLauncher` restaurada a `FollowPed`
  (`projectiles=1`, clip 10->10 porque el lanzamiento lo gestiona el nativo, y `RemoveAll`).
  Dos tropiezos de la primera pasada quedaron como lecciones: `GiveWeapon`/`SetCurrentWeapon`
  no actualizan el slot activo hasta el frame siguiente y hay que esperar un tick, y
  `FireProjectile` devuelve `false` con la cámara `FollowPed`.
- **Sonda drive-by/CarTurret (11.5).** El SDK **no** añade una mecánica CarTurret: solo
  exporta los helpers genéricos anteriores. La sonda experimental vive fuera del repositorio en
  `C:\Users\ete\Documents\GTABridge\CarTurretProbe` (proyecto net48/x86
  `CarTurretProbe.net.dll`, paquete local `GTABridge.VC` 1.6.0, no se empaqueta en NuGet ni en
  el zip de release). Es un plugin `Script` con F8 para armar/desarmar y F9 para informe: armado
  y dentro de un coche con un arma en la mano elige el ped vivo más cercano en 45 m, marca su
  posición con `Crosshair.Show`, elige lado izquierdo/derecho según la posición relativa al
  coche y llama a `Combat.FireFromCar` cada 6 frames; sin objetivo alterna lados y marca un
  punto a 8 m. No da armas, no crea coches ni mueve al jugador; en pie avisa y espera, y el
  informe muestra `armed/place/shots/missed/bullets/projectiles`. `mimenu test
  11.5-driveby-turret` crea un admiral, carga Uzi (modelo 282), comprueba la guarda en pie,
  `Player.InCar`, `SetCanDoDriveBy(true)`, el crosshair dentro del coche, dos disparos
  `Combat.FireFromCar` derecha e izquierda (clip 50->49->48, estado `WEAPONSTATE_FIRING`), y un
  cohete `Projectile.Spawn(Entity.FromCar(car), WeaponType.Rocket, ...)` cuyo `Source` se
  resuelve a `Car#769`, seguido de `RemoveAll`, salida del coche y limpieza. **Verificado en
  partida el 2026-12-14** (`gtabridge-2026-12-14_190715.log`): `mimenu test
  11.5-driveby-turret: PASS` y el plugin cargado con `[CarTurretProbe] shot=1 side=right
  target=Ped#513 weapon=Uzi clip=30->29 bullets=0 projectiles=0`, `off (shots=3 missed=0)`;
  también se verificaron F8/F9 en pie (`armed ... on foot`, `report armed=True place=on foot`,
  `off`). **SDK 1.6.0, 351 tests. Phase 11 cerrada.**

### 5.47 Rayo de puntería de tercera persona y dibujo del crosshair

- **Wrappers (ViceCity).** `CCamera.Find3rdPersonCamTargetVector` (0x46F890) reproduce la firma de
  plugin-sdk: `bool Find3rdPersonCamTargetVector(float distance, CVector weaponPos, ref CVector
  vecSource, ref CVector vecTarget)`. Usa la cámara activa y el punto de mira
  `CCamera::m_f3rdPersonCHairMultX/Y`; rellena `vecSource` con el origen proyectado sobre
  `weaponPos` y `vecTarget` con el punto a `distance` en la dirección de mira. Devuelve `true` en el
  camino normal de tercera persona y `false` con mirar atrás pulsado (`CPad::GetLookBehindForPed`),
  caso en el que también rellena la pareja con el rayo de respaldo desde `weaponPos` a lo largo del
  frente de la cámara activa. `CSprite2d.Draw(CRect, CRGBA, u1..v4)` (0x5786A0) es el overload con
  coordenadas de textura que usa la rutina del crosshair de la HUD. `GameInfoTests` comprueba los
  prólogos de ambas direcciones cuando `gta-vc.exe` está presente.
- **Capa fácil.** `Camera.GetAimRay(distance, weaponPos, out source, out target)` envuelve
  `Find3rdPersonCamTargetVector`: valida el hilo del juego, exige una `distance` finita y > 0 y un
  `weaponPos` finito (si no, `GameplayException` con el remedio antes de tocar el juego) y devuelve
  el mismo booleano nativo conservando `source` y `target` en ambos caminos. `PlayerMissionCameraTests`
  cubre las guardas puras. El overload UV de `CSprite2d.Draw` se queda en la capa ViceCity, como el
  resto de primitivas de dibujo (`ref-dibujo`): la capa fácil dibuja el HUD con las ranuras de script
  de `Txd`/`Hud.DrawSprite`, sin objeto `CSprite2d` ni coordenadas UV propias.

### 5.48 Cobertura P1/P2 y limpieza de documentación (W4-W7, E7, D1)

- **`CHud` completo (W4).** `CHud.cs` cubre los 15 métodos de `CHud.cpp` (10EN): `Draw` 0x557320,
  `DrawAfterFade` 0x5566E0, `DrawFadeState` 0x55BD20, `GetRidOfAllHudMessages` 0x55C200,
  `Initialise` 0x55C8A0, `IsHelpMessageBeingDisplayed` 0x55BFB0, `ReInitialise` 0x55C440,
  `ResetWastedText` 0x556570, `SetBigMessage` 0x5565B0, `SetHelpMessage` 0x55BFC0,
  `SetMessage` 0x5566A0, `SetPagerMessage` 0x5565A0, `SetVehicleName` 0x55BFA0,
  `SetZoneName` 0x55C1F0 y `Shutdown` 0x55C7F0, además de los campos de estado
  (0x78C5F8..0xA10B45). **Regla 10:** `SetZoneName` y `SetVehicleName` guardan el puntero
  (`0x97537C` y `0xA0FC98`), así que el wrapper copia a buffers UTF-16 persistentes; los `bool`
  usan `MarshalAs(U1)`. La capa fácil expone `Hud.IsHelpMessageDisplayed`,
  `SetZoneName`/`ZoneName`, `SetVehicleName`/`VehicleName` y `GetRidOfAllHudMessages`.
  Verificado en partida con `p1-w4-hud`.
- **`CTheScripts.StartNewScript(string)` (W5).** Lanza `NotSupportedException`: en Vice City los
  entry points de `main.scm` son offsets de byte (`MultiScriptArray`) y `CRunningScript::Init`
  escribe `"noname"`, sin tabla de nombres. Se usa `StartNewScript(int)` (0x450270) con un offset
  conocido dentro de `ScriptSpace` (0x821280, 260512 bytes) o `StartTestScript()` (0x44FE60);
  `ReadMultiScriptFileOffsetsFromScript` (0x45E530) rellena la tabla de offsets. Verificado en
  partida con `p1-w5-scripts`.
- **W7 y E7.** Los wrappers nuevos viven en `GTABridge/ViceCity` y `GTABridge/Gameplay`; las
  direcciones y notas de ABI están en `docs/cobertura-vc.md` (§ Añadidos P1/P2) y en el XML.
  **W7:** `CCamera`, `CAnimManager`, `CRadar`, `CPlaceable`, `CFileLoader`, `CClumpModelInfo`,
  `CBox`/`CSphere`/`CColSphere`/`CColBox`, `CQuaternion` (convención real
  `angle = 2*acos(real)`), `CKeyboardState.Clear`, `CPad`, `CWeapon`. **E7:** fuerzas/impulsos en
  `Ped`/`Car`/`MapObject`, `Ped.AttachTo`/`Detach`, `CPathFind.DoPathSearch` 0x439070,
  `World.FindPath`, `Zone.AudioZone*` y `Audio.*` sobre `cDMAudio`. Los delegados nativos son
  perezosos o se enlazan tras `Memory.IsViceCityImage()`; fuera de `gta-vc.exe` las rutas son
  inertes o lanzan `GameplayException`. Evidencia: `p2-w7-wrappers` y
  `p2-e7-physics-path-audio`.
- **D1 (esta limpieza).** `Player.MaxHealth`/`MaxArmour` reconciliados con
  `CPlayerInfo.MaxHealth`/`MaxArmour` (0x143/0x144) y los opcodes `INCREASE_PLAYER_MAX_HEALTH`
  0x055E / `INCREASE_PLAYER_MAX_ARMOUR` 0x055F; `SET_FREE_HEALTH_CARE` es 0x0414.
  `docs/comandos-gameplay.md` (ES/EN) corrige `IncreaseMaxArmor` y los opcodes, y
  `Ped.ClearFollowPath` (0x0549) figura como generado. La consistencia queda fijada por
  `GTABridge.Tests/DocsConsistencyD1Tests.cs` y en partida por `mimenu test
  p2-d1-docs-consistency`.

---

## 6. Validación

### 6.1 Fuera del juego

```powershell
dotnet build GTABridge.Managed.slnf -warnaserror
dotnet test GTABridge.Tests\GTABridge.Tests.csproj
```

El build debe dar **0 warnings** y los tests deben pasar (134 en el último corte; 18 son de
`GTABridge.Gameplay`). Si añades una pieza pura (Wait, Model, Territory, MissionScope, encoding),
añade su test en `GTABridge.Tests/GameplayTests.cs`.

### 6.2 En partida: `VCGameplayDemo` (retirado; registro histórico)

> El proyecto `VCGameplayDemo` se retiró del repo el 2026-12-12. Los pasos de esta sección
> describen la pasada original y se conservan como registro; los logs citados siguen siendo la
> evidencia. Para una verificación nueva, usa `GTABridge.Smoke` (**F7**) o crea un proyecto de mod
> aparte.

1. Compila y despliega:
   ```powershell
   dotnet build GTABridge.Managed.slnf -t:Deploy
   ```
   Comprueba que `VCGameplayDemo.net.dll` está en la carpeta de plugins
   (`<juego>\GTABridge`), junto a `GTABridge.dll`.
2. Arranca VC 1.0 EN y **carga una partida** (no vale el menú).
3. A los pocos segundos debe aparecer el mensaje
   `GTABridge.Gameplay: cargando male01...` y después
   `Ped con M4. T = territorio, C = coche, R = misión, G = catálogo, B = estado, U = salir.`
4. Debe haber un ped cerca del jugador, con un M4, y un blip rojo en el radar.
5. Pulsa **T**: aparece un territorio de 60×60 con un área morada translúcida y borde en el
   radar y en el mapa (abre el mapa con **Esc**), además de un blip rojo. Sal del cuadrado y
   vuelve a entrar; tras 6 s dentro debe capturarse (el área pasa a cian, el blip a verde,
   mensaje y línea en el log).
6. Pulsa **C**: pide `infernus` (streaming explícito), lo crea al lado y le pone un blip cian.
   Pulsa **C** otra vez: lo borra. No debe quedar el modelo cargado al salir.
7. Pulsa **R**: arranca una misión de 6 s con `MissionScope.Begin("Demo")`. Debe pedir `taxi`,
   crearlo en el nodo de carretera más cercano (con el rumbo del nodo), ponerle un blip amarillo
   y mostrar el **nombre real de la zona** (por ejemplo `Little Havana`, nunca `(sin zona)`) con
   su nivel y densidades. A los 6 s el taxi, su blip y el modelo deben desaparecer **sin** que la
   demo los borre a mano; en el log no debe quedar ningún `Delete`/`Remove` de la misión.
8. Pulsa **G**: tour del catálogo dentro de `MissionScope.Begin("Tour")`. Debe pedir un objeto
   (`crate` o el primer candidato válido), crear el objeto con blip verde y un pickup de dinero
   con blip azul, enseñar una ayuda del HUD, agitar la cámara y dibujar una corona durante 2 s, y
   terminar con la melodía de misión superada. A los pocos segundos el objeto, el pickup, sus
   blips y el modelo deben desaparecer solos; la ayuda y la corona son efectos del juego.
9. Pulsa **B**: lote de estado. Lee los nueve slots de `Gang`, reescribe el cubano con sus mismos
   valores, carga y retira el diccionario `intro`, busca un teléfono público a menos de 100 m del
   jugador (o usa la cabina conocida de Ocean Beach), lo activa 1,2 s y lo apaga, crea un garaje de
   script fuera del mapa (una sola vez por sesión, porque VC no tiene comando para destruirlo) y lo
   abre/cierra, y aplica y cancela un `Restart.OverrideNext`. No debe cambiar nada visible ni dejar
   un garaje dentro de la ciudad.
10. Pulsa **U**: territorio, coche, ped y blips desaparecen y sale
    `GTABridge.Gameplay: demo terminada.`
11. Abre el log (`<plugins>\logs\...` o la consola) y busca:
    - `[VCGameplayDemo] GTABridge.Gameplay: partida detectada; pidiendo male01...`
    - `[VCGameplayDemo] GTABridge.Gameplay: ped Ped(n) creado con M4 en ...`
    - `[VCGameplayDemo] GTABridge.Gameplay: blip Blip(n) añadido`
    - `[VCGameplayDemo] GTABridge.Gameplay: sphere Sphere(n) creada`
    - `[VCGameplayDemo] GTABridge.Gameplay: territorio 'DEMO' creado...`
    - `[VCGameplayDemo] GTABridge.Gameplay: territorio capturado 'DEMO'`
    - `[VCGameplayDemo] GTABridge.Gameplay: coche Car(n) creado; blip Blip(n)`
    - `[VCGameplayDemo] GTABridge.Gameplay: misión en RoadNode(...) (nivel ..., zona ...)`
    - `[VCGameplayDemo] GTABridge.Gameplay: tour con MissionScope; stats asesinatos=...`
    - `[VCGameplayDemo] GTABridge.Gameplay: tour objeto MapObject(n) (...)`
    - `[VCGameplayDemo] GTABridge.Gameplay: tour pickup Pickup(n) de 100`
    - `[VCGameplayDemo] GTABridge.Gameplay: tour HUD y cámara onScreen=...`
    - `[VCGameplayDemo] GTABridge.Gameplay: tour audio (melodía de misión superada)`
    - `[VCGameplayDemo] GTABridge.Gameplay: gang Cuban coche=... peds=... armas=...`
    - `[VCGameplayDemo] GTABridge.Gameplay: txd intro con sprite 1 enviado` / `retirado`
    - `[VCGameplayDemo] GTABridge.Gameplay: teléfono Phone(n) activado...` / `apagado`
    - `[VCGameplayDemo] GTABridge.Gameplay: garaje Garage(n) ... open=... closed=...`
    - `[VCGameplayDemo] GTABridge.Gameplay: restart override aplicado y cancelado`
    - `[VCGameplayDemo] GTABridge.Gameplay: limpieza (blips, ped, coche, territorios, modelo)`
    - Cualquier `GTABridge.Gameplay` con `not loaded`, `handle` o `thread`.
    - `Unhandled exception` o un minidump.
12. Prueba también:
    - Pulsar **U** mientras corre la misión de **R** (o el tour de **G**): el scope abierto se
      cierra al parar el script y no quedan taxi, objeto ni pickup.
    - Cargar otra partida con el ped/coche/territorio vivos: el script debe reiniciarse y no
      quedar basura (los scopes abiertos se descartan sin llamar a opcodes).
    - Salir al menú y volver a entrar: `Game.IsPlaying` vuelve a activar el flujo.

### 6.3 Qué significa cada fallo

| Log / síntoma | Causa probable | Qué mirar |
|---|---|---|
| `Ped.Create: model ... is not loaded` | Falta `Streaming.LoadModel` o se creó antes de esperar | El `yield return` de streaming |
| `Ped.Create: ... is not a ped model` | Nombre de coche/objeto | El bloque `peds` del `.ide` |
| `... there is no CPed in the pool` | `CREATE_CHAR` falló (pool llena, modelo raro) | Pool de peds, id del modelo |
| `handle ... no longer exists` | Handle guardado entre partidas | `Exists` antes de usar |
| `called from a thread that is not the game thread` | Comando en un hilo propio | Mover a `OnTick`/`Script` |
| AV nada más crear | Modelo/tipo/handle inesperado | Minidump + breadcrumb `Ped.Create`/`Car.Create` |
| No aparece el texto | `CMessages` no inicializado o font no lista | Probar en partida, no en menú |
| No aparece el blip | `CRadar` no inicializado | Probar en partida; `Blip.Exists` |
| `Car.Create: ... is not loaded` | Falta esperar a `Streaming.LoadModel(Model.Infernus)` | La tecla `C` de la demo |
| `LoadModel` no termina y el script deja de responder | Se pidió el modelo sin bombear la cola (`Pump`) | `Streaming.LoadModel` ya lo hace; no uses `RequestModel` + `Wait` a mano |
| `Territory` no captura al aparecer dentro | `RequireEntry` está activo | Salir y volver a entrar |
| `Sphere`/`Pickup` siempre `Exists` | El juego no expone un "¿existe?" para ellos | Usar `HasBeenCollected`/`IsExtinguished` o el estado propio |

Para un fallo nativo, adjunta el `.dmp` de `logs` y la última línea de breadcrumb
(`GTABridge.Gameplay Ped.Create: modelo #...`). Ver [`depuracion.md`](depuracion.md).

### 6.4 Criterio de cierre de la Fase 0 — **cerrada**

- [x] `VCGameplayDemo` crea el ped, le da el M4, pone el blip y muestra el texto.
- [x] `U` limpia ped y blip; no queda basura al volver a cargar.
- [x] No hay AV, ni `GameplayException` inesperada, ni aviso de hilo.
- [x] El log confirma el ciclo `RequestModel -> HasModelLoaded -> Create` (`male01` ya estaba
      cargado; la petición real no se ejercitó hasta `infernus`, ver §5.14).
- [x] Tests y build `-warnaserror` siguen en verde.
- [x] Este documento refleja el resultado y pasa la pieza a `Verified`.

**Evidencia:** el usuario ejecutó la demo en VC 1.0 EN y confirmó el ped con M4, el blip, el
texto y la limpieza; el log mostró `Ped(257)` y `limpieza (blip, ped, modelo)`. La única
anomalía fue el `Blip(invalid)` del frame de creación, corregido en §5.11. La primera prueba de
Fase 1 con `infernus` destapó que `LoadModel` no bombeaba la cola de streaming (§5.14).

### 6.5 Criterio de cierre de la Fase 1 — **cerrada**

- [x] **T**: territorio creado, **área visible en radar y mapa** (relleno/borde, alpha), blip,
      captura tras salir/entrar y blip verde.
- [x] **U** borra también los blips de territorio y su overlay (no quedan restos).
- [x] **C**: `infernus` pedido, **cargado con `Streaming.Pump`** (sin bloqueo), creado, blip cian
      y borrado con la segunda pulsación.
- [x] Mientras **C** carga el coche, **T** y **U** siguen respondiendo (o el timeout de 15 s
      corta con un error claro).
- [x] La limpieza de **U** borra coche, ped, blips, territorio y libera los dos modelos.
- [x] `Player`, `World`, `Clock`, `Sphere` y `Stats` no lanzan excepciones ni AV.
- [x] Build `-warnaserror`, tests y `docs/web/api.json` al día.
- [x] Si todo pasa, cambiar el estado del lote a `Verified` en §2 y en el plan.

**Evidencia:** el usuario ejecutó `VCGameplayDemo` en VC 1.0 EN y confirmó con capturas el área
morada translúcida (radar y mapa), su paso a cian con blip verde tras la captura, el `infernus`
con streaming explícito y la limpieza completa con **U**. El coche rojo que permanece en pantalla
es el de `VCVehicleSpawner` (otro mod), que no tiene blip ni debe borrarlo esta demo. Los tres
fallos destapados por esta pasada (`LoadModel` sin `Pump`, handle empaquetado del `Blip` y
territorio sin área visible) están corregidos y recogidos en §5.14–§5.16.

### 6.6 Criterio de cierre de la Fase 2 — **cerrada**

- [x] **R** crea taxi + blip + modelo dentro de `MissionScope` sin AV.
- [x] Al terminar los 6 s, taxi, blip y modelo desaparecen solos (sin `Delete` en la demo).
- [x] `Zone.At` devuelve una zona real (nombre y densidades, no `(sin zona)`).
- [x] El resto de la demo (**T** y **U**) sigue funcionando: territorio, captura y limpieza.
- [x] Build `-warnaserror`, tests (128) y `docs/web/api.json` al día.
- [x] `MissionScope`/`Roads`/`Zone` movidos a `Verified` en §2 y en el plan.

**Evidencia (2026-12, VC 1.0 EN):** el log del 18:21, antes del arreglo, mostraba
`nivel LEVEL_GENERIC, zona (desconocida)`. El del 18:35, ya con el fix, muestra:

```
misión en RoadNode(72,9, -855,8, 9,3; 107°) (nivel LEVEL_BEACH, zona STREET3, densidad coches 10/peds 12)
```

La captura de la primera pasada muestra el taxi con blip amarillo y, a los 6 s, el mensaje
`Fin de la misión: taxi, blip y modelo se liberan solos` con el taxi ya fuera de la escena. La
misma sesión siguió con **T** (tres territorios y captura) y **U**
(`limpieza (blips, ped, coche, territorios, modelo)`), sin errores de handle, hilo ni AV.

**Comprobaciones extra (no bloquean el cierre):** abortar con **U** a mitad de la misión y cargar
otra partida con un scope abierto están cubiertos por los tests puros de `MissionScope`; conviene
repetirlos en partida la próxima vez que se toque esa ruta.

**Ejercitados en partida:** `Rc`/`Heli`/`Boat`/`Plane`/`Tank` se validaron con **V** en la demo
0.5.3 (§6.9); el barco necesitó la corrección de detección de agua de §5.26.

### 6.7 Criterio de cierre del tour de catálogo — **cerrado**

- [x] **G** crea un `MapObject` (`barrel1`, handle 7425) con blip verde y un `Pickup` de dinero
      (handle 131072) con blip azul, sin AV.
- [x] `Stats` (`0/0/0,0%`) y `Camera` se leen sin excepción; `Hud.ShowHelp` muestra la ayuda.
- [x] `Audio` suena la melodía de misión superada.
- [x] Al terminar, objeto, pickup, blips y modelo desaparecen solos (confirmado en pantalla).
- [x] `Fx.Corona` (destello continuo), `Camera.Shake` (temblor) y `Hud.ShowHelp` (cuadro de
      ayuda) confirmados visualmente por el usuario.
- [ ] Pulsar **U** durante **G** corta el tour y no deja restos (no se probó en esta pasada).
- [x] El log recoge `tour objeto`, `tour pickup`, `tour HUD y cámara` y `tour audio`.

**Evidencia (2026-12, 18:57):** el tour arrancó a las 18:57:19 y terminó a las 18:57:22. El log
muestra `stats asesinatos=0 coches=0 progreso=0,0%`, `tour objeto MapObject(7425) (barrel1) en
149,5, -840,9`, `tour pickup Pickup(131072) de 100`, `tour HUD y cámara onScreen=True` y `tour
audio (melodía de misión superada)`. El usuario confirma que, sin pulsar **U**, el objeto, el
pickup y sus blips desaparecieron solos al cerrar el scope, que sonó la melodía y que vio el
cuadro de ayuda, la corona y el temblor de cámara. La posición del objeto (unos 65 m al este del
spawn) corresponde a un jugador que se había movido antes de pulsar **G**, no a un error de
offsets. Queda como comprobación opcional el corte con **U** a mitad del tour.

### 6.8 Criterio de cierre del lote de estado — **cerrada**

- [x] **B** lee los nueve slots de `Gang` sin AV y escribe el cubano con sus mismos valores.
- [x] `Txd.LoadDictionary("intro")` + `Txd.LoadSprite` + `Txd.Remove` se ejecutan sin AV y sin
      romper el HUD ni el radar.
- [x] `Phone.Grab` encuentra una cabina a menos de 100 m (o devuelve un teléfono inválido sin
      llamar al opcode); `TurnOn` lo activa y `TurnOff` lo apaga sin AV, aunque la cabina esté lejos
      de la cámara (en ese caso no se oye). Pulsar **B** varias veces reutiliza el mismo
      `Phone(n)` y no consume las cabinas vecinas.
- [x] Reactivar la misma cabina vuelve a sonar en cada pulsación. **Confirmado en 0.4.6:** el
      estado se activa y se apaga, y el timbre suena en cada pulsación. La causa era la fase de
      1880 ms de `CPhoneInfo::Update` (§5.22), no la reutilización; la demo alinea el encendido
      con la mitad silenciosa y la deja 4 s.
- [x] `Garage.Create` devuelve un handle, `Open`/`Close` no lanzan y, con el tipo
      `ForScriptToOpenAndClose` y 4 s de espera, `IsOpen`/`IsClosed` dan `True`. El garaje se crea
      una sola vez por sesión y lejos de la ciudad.
- [x] `Restart.OverrideNext` + `CancelOverride` no lanzan y no cambian el respawn actual.
- [x] El log recoge `gang`, `txd`, `teléfono`, `garaje` y `restart`; no hay AV ni excepciones.
- [x] Si todo pasa, mover `Gang` (lecturas y escritura), `Txd`, `Phone`, `Garage` y `Restart` a
      `Verified` en §2 y en el plan.

**Evidencia (2026-12-02, 19:43–19:56, demo 0.4.2/0.4.3, `gtasdk-2026-12-02_194303.log` y
`gtasdk-2026-12-02_195418.log`):** el lote se ejecutó varias veces sin AV ni excepciones. Los nueve
`Gang` se leyeron (Cuban coche 164, peds 83/84) y el cubano se reescribió con sus valores; `Txd`
cargó `intro`, envió el sprite 1 y lo retiró; `Restart` aplicó y canceló el override; el
`Garage(0)` se creó una vez y, con el tipo 19 y 4 s, dio `open=True closed=True`; `Phone(0)` se
reutilizó en las cinco pulsaciones de 0.4.3.

**Cierre (2026-12-03, demo 0.4.6, `gtasdk-2026-12-03_090205.log`):** cinco pulsaciones de **B**
reutilizan `Phone(0)`. En cada una, `TurnOn` cae en `half=silent` (con `visible=True`), el estado
va `3 → 9 → 3` y a los 2 s el log ya muestra `half=ring`; no hay `pickingUp`, `callBackPed` ni
`displaying`. El garaje da `open=True closed=True` y `Restart` aplica y cancela el override. El
usuario confirma que la sacudida de la cabina y el sonido empiezan juntos en las cinco. Sin AV ni
excepciones.

### 6.9 Criterio de cierre del lote de vehículos especiales — **cerrada**

- [x] **V** a pie carga `landstal`/`rcbandit`/`rcgoblin`, mete al jugador en el coche temporal y
      ejecuta `Rc.GiveCar` (010C) sin AV; `Rc.GetCar` devuelve un `Car` válido con modelo
      `rcbandit` y `GetVehicleAppearance() == AUTOMOBILE`.
- [x] `Rc.SetDetonate`/`SetDetonateOnContact` y `Rc.BlowUpBuggy` (0409) se ejecutan sin AV; el
      fundido devuelve la cámara y el coche RC deja de existir (`mismo=False`).
- [x] `Rc.GiveModel("rcgoblin")` (046E) cambia el modelo RC y `Rc.RemoveBuggy` (04DB) sale sin
      explosión; el segundo fundido también termina.
- [x] `Heli.SetStabiliser`/`SetOrientation`/`ClearOrientation`/`GotoCoords`/`FireHunterGun`/
      `MakeComeCrashingDown` se ejecutan sobre un `hunter` sin AV y el log muestra avance tras 04A2
      (el helicóptero vuela y se estrella lejos).
- [x] `Boat.SetCruiseSpeed`/`Goto`/`Anchor`/`Stop` se ejecutan sobre un `speeder` en agua detectada
      por la demo; el log muestra avance tras 02D3.
- [x] `Plane.GotoCoords` (04D2) se ejecuta sobre un `deaddodo` sin AV; el log avisa de que la
      ruta `flight2.dat` manda (en VC no hay avión AI libre con modelo stock, §5.25).
- [x] `Tank.SetDetonateCars` (0493) se ejecuta sobre un `rhino` sin AV.
- [x] Al terminar, el `MissionScope` deja la escena sin coches ni modelos del lote, el jugador
      vuelve a pie y el nivel de búsqueda es el de antes de pulsar **V**.
- [x] Si todo pasa, mover `Rc`/`Heli`/`Boat`/`Plane`/`Tank` a `Verified` en §2 y en el plan.

**Notas de la demo 0.5.3:** el barco necesita agua a menos de 640 m; la búsqueda usa
`CWaterLevel.GetWaterLevelNoWaves` (tabla real, no “falta de suelo”) y exige que no haya colisión
por encima de la superficie. Se crea en `nivel + 0,5 m`, así que flota desde el primer frame
(§5.26). Si no encuentra agua, se omite con un aviso y se puede repetir **V** en la costa. El RC
Bandit se detona a 30 m para que la explosión no alcance al jugador. El helicóptero aparece a 35 m
delante, a 1,5 m del suelo, y se le dejan 7 s de rotor antes de estrellarlo. La cámara sigue a
helicóptero, barco, avión y tanque con modo explícito (`ModeCamOnAString` 18 / `ModeBehindBoat` 22)
y `SwitchJumpCut` 2; se restaura con `RestoreJumpCut`. El tanque aparece 14 m delante y se mantiene
4 s. El avión es un `deaddodo` sobre el agua (o a 120 m sobre el jugador); tras 0,5 s se pega a
`flight2.dat`, la cámara lo sigue y se llama a 04D2, que se ejecuta pero no manda sobre la ruta
(§5.25). Cada `PointAt` va seguido de una línea
`cámara <vehículo>: cam=... vehículo=... distancia=...m`; si la cámara no se movió, esa distancia
lo delata aunque el log del vehículo sea correcto.

**Evidencia:** la pasada con **V** de la demo 0.5.1 quedó registrada en
`gtasdk-2026-12-03_095851.log`: RC limpio (010C/046E/0409/04DB), helicóptero con `estado=3` y 25 m
de avance, barco con 31 m de avance y tanque sin AV. El usuario confirmó que la cámara se quedaba
fija detrás del jugador con el cielo gris al seguir helicóptero, barco, avión y tanque; el log
mostró además el salto de 2.838 m del `deaddodo`. En la pasada de 0.5.2
(`gtasdk-2026-12-03_101918.log`) el usuario confirmó que **helicóptero, `deaddodo` y tanque ya se
ven bien** (cámara a 17,5 m, 13,7 m y 11,3 m respectivamente), pero el barco seguía debajo del mapa
(`182,1, -1150,0, 6,5` → `z=-79,9`), que es el fallo de §5.26 corregido en 0.5.3. El giro a la
derecha del helicóptero tras disparar es la caída de `0564` (`MakeComeCrashingDown`), no un fallo.

**Cierre (2026-12-03, demo 0.5.3, `gtasdk-2026-12-03_103126.log`):** pasada completa con **V** sin
AV ni excepciones. RC: `010C` con `bandit` válido, `0409` deja `mismo=False`, `046E` cambia a
`goblin` y `04DB` sale limpio. Helicóptero: cámara a 17,5 m, 1,2 m y 24,7 m de avance y `0564` a
69,8 m de altura. Barco: agua real en `814,5, -1020,9` (nivel 6,0, a 400 m), cámara a 19,4 m,
`z=6,0` y **30,5 m de avance** tras 02D3. Avión: cámara a 13,2 m y 75,7 m recorridos por
`flight2.dat`. Tanque: cámara a 11,3 m y 0493 `contacto=true/false`. El usuario confirma
visualmente que el barco flota y navega, y que helicóptero, avión y tanque se ven bien. El
`MissionScope` cierra con `limpieza (blips, ped, coche, territorios, modelo)`. Lote **cerrado**;
`Rc`, `Heli`, `Boat`, `Plane` y `Tank` pasan a `Verified`.

### 6.10 Criterio de cierre del catálogo tipado (Fase 0) — **cerrada en partida**

- [x] `tools/CommandGen` (net8) con `--refresh-data`, `--generate`, `--check` y `--self-test`.
- [x] Snapshots commiteados: `natives.json`, `enums.json`, `models.json`, `zones.json`,
      `gxt-keys.json`; `--check` no necesita el juego ni red.
- [x] `NativeTable.g.cs` con los 1.436 nativos y `Native.Call/Check/Run/Get<T>` con validación de
      nombre, aridad, tipo, `Enum.IsDefined` y tipo de modelo.
- [x] 46 enums generados (857 miembros) y alias en `PedType`/`Weather`/`PickupType`/`GarageType`.
- [x] `Model` (126 peds + 107 vehículos), `WeaponModel` (37), `ObjectModel` (317 comunes),
      `ZoneKey` (44) y `NavZoneKey` (12) y `GxtKey` (2.449), resueltos por nombre y cacheados.
- [x] Overloads tipados en `Text`, `Ped`, `Player`, `Car`, `Camera`, `Zone`, `Gang`, `World` y
      `Pad` (teclas y botones).
- [x] `docs/comandos-vc.md`, `docs/catalogos-vc.md` y `docs/coverage.json` generados; CI con
      `--self-test` y `--check`; `docs/web/api.json` regenerado.
- [x] Build `-warnaserror`, 144 tests y `--check` limpios.
- [x] Pasada en partida con **P** (demo 0.6.0): `TextFont`, `TextStyle`, `Model.Male01`,
      `WeaponType.M4`, `Native.Call`/`Check`/`Run`. Validada el 2026-12-03
      (`gtasdk-2026-12-03_170944.log`, 17:10:22): ped `Ped(513)` con `WeaponType.M4=26`,
      coche `Car(769)` con `AvoidCars` y `seatFree=True`, `Native.Check`/`Run`/`Call` correctos y
      limpieza a los 2,5 s. El `$-1` que muestra `M_PASS` es el placeholder de dinero del GXT:
      `PRINT_BIG` no pasa número (es cosmético, no un fallo).
- [x] **Corrección del 2026-12-03:** el `Zone.IsPlayerIn(ZoneKey.Street3)` del lote no era un
      `False` válido: la etiqueta no existía en `navig.zon` y el juego leía
      `0x94B990 + 0xFFFF * 0x38`; según la sesión devolvía basura o caía en `0x4DD75A` (§5.29).
      Ahora la demo usa `NavZoneKey.Beach2` (el jugador está en `BEACH2`) y la API no acepta un
      `ZoneKey` en los opcodes de zona.
- [x] Revalidación visual del arma (2026-12-03, `gtasdk-2026-12-03_171725.log`): el primer pase
      daba el M4 pero no cargaba `WeaponModel.M4`, así que el arma no se dibujaba (§5.28). El
      lote ya carga el modelo, llama a `SetCurrentWeapon` y el ped se ve con el M4 en la mano;
      `current=WEAPONTYPE_M4`, `m4Loaded=True`, `slot6` (el M4 va en el slot 6 de `weapon.dat`).

### 6.11 Fase 1, piloto `Ped`/`Text` (cerrado en partida)

La Fase 1 arranca con las dos clases que mejor prueban el emisor sin crear una API enorme.
`tools/CommandGen` emite ahora `GTABridge/Gameplay/Generated/Commands/Ped.g.cs` y
`Text.g.cs` desde `natives.json`:

- **189 wrappers**: 158 de `Ped` (clase Sanny `Char`) y 31 de `Text`.
- **42 `CoveredBy`**: 40 comandos de `Char` y 2 de `Text` ya tienen un miembro curado con la
  misma firma (por ejemplo `Ped.Delete`, `Ped.IsDead`, `Text.ClearHelp`); se marcan en
  `CuratedCommandCoverage` y no se duplican.
- **Tipos**: `gxt_key` → `GxtKey`, `zone_key` → `NavZoneKey`, `model_*` → `Model`, `Char` → `Ped`,
  `Car` → `Car`, `Object` → `MapObject`, enums Sanny → enum de Gameplay (o `PedType`/`MoveState`
  del SDK); `string` → `ScriptString`.
- **Salidas**: una salida tipada; tres `float` se devuelven como `CVector`; los constructores
  (`CREATE_CHAR`, `CREATE_CHAR_AS_PASSENGER`, ...) devuelven el handle ya envuelto en `Ped`.
- **Condiciones**: `bool`; las de instancia sin argumentos se emiten como propiedad
  (`ped.IsInAnyCar`). Las condiciones con salidas y los comandos con tipos no representables se
  dejan fuera hasta que exista un override.
- Los wrappers de instancia llaman al `Ensure` privado del `Ped` parcial y pasan `Handle` al
  puente de opcodes; los estáticos no tocan el handle del receptor.
- `coverage.json` gana `typed.generated` (189) y `typed.coveredBy` (42); `docs/comandos-vc.md`
  añade la tabla por clase.

La demo **0.6.1** añade la tecla **F**: crea un ped con el `CREATE_CHAR` generado, lee
`GetCoordinates`/`GetOffsetInWorldCoords`/`GetHealth`, comprueba `DoesExist`, `IsInCar` e
`IsInZone(NavZoneKey.Beach2)`, ejecuta `SetIdle` y `Text.Display`/`DisplayWithNumber`/`ClearPrints`,
y borra el ped **a los 2,5 s** (es un ped de prueba: la desaparición es la limpieza del `finally`,
no un fallo).

**Validación en partida (2026-12-03, `gtasdk-2026-12-03_181903.log`):** tres pasadas con **F**
sin AV; `Ped.Create=Ped(769/1025/1281)`, `GetCoordinates=84,0, -848,8, 11,8`,
`offset=85,0, -848,8, 11,8`, `GetHealth=100`, `DoesExist=True`, `IsInCar=False`,
`IsInZone(BEACH2)=True`, comandos de `Text` ejecutados y `Fase 1: ped liberado` a los 2,5 s. La
misma sesión revalidó **P** con `Zone.IsPlayerIn(NavZoneKey.Beach2)=True` y
`Native.Check(IS_PLAYER_IN_ZONE, BEACH2)=True`. Queda `Verified` lo que ejercita la demo (el
constructor, lecturas, condición, acción y los cuatro comandos de `Text`); el resto de wrappers
sigue `Generated` hasta que se ejercite.

La misma demo registra un rastro de teclas (`GameEvents.Keyboard`) para sus atajos
(**U T C R G B V P F**): cada pulsación deja en el log
`GTABridge.Gameplay: tecla <nombre> recibida (VK <código>)`. Sirve para separar los tres casos
posibles cuando un atajo no responde: la tecla no llega al juego (ventana sin foco), llega pero
el bucle no la ve (`GameTicking` no se emite mientras el juego está en pausa; el borde
`IsKeyJustPressed` se pierde) o el atajo se ejecutó y falló (queda la línea de error). Sin ese
rastro, un `P` que no hace nada y un `P` que nunca llegó son indistinguibles en el log.

---

### 6.12 Fase 1, catálogo con clase completo (**cerrado en partida**)

El piloto demostró el emisor; el paso siguiente era escalarlo **hasta cerrar el catálogo de Sanny**.
`TypedCommandTypes` pasa de 2 a **38 clases Sanny → 36 tipos C#** (`Audio`+`Sound` → `Audio`,
`Weather` → `World`, `Path` → `Roads`, `Shortcut` → `TaxiShortcut`) y
`CuratedCommandCoverage` de 42 a **172** entradas. Resultado en `coverage.json`:

| | Comandos | |
|---|---:|---|
| Generados (`Generated/Commands/*.g.cs`, 39 ficheros) | **612** | |
| `CoveredBy` (catálogo curado) | **172** | |
| Fuera de alcance, documentado | **44** | 7 clases |
| **Con clase en Sanny** | **828** | |
| Total de nativos | 1.436 | 608 sin clase en Sanny: solo con `Native` |

Es decir: **784/828 (95 %)** de los comandos con clase tienen wrapper tipado, el **55 %** de los
1.436 nativos. Lo único que queda fuera son las 7 clases excluidas a propósito (tabla al final). El
objetivo histórico de «881» queda reconciliado: Sanny solo clasifica 828 nativos.

Lo que hubo que resolver en el emisor (todo cubierto por `--self-test`):

- **Salidas múltiples como `out`** en el orden de Sanny, no solo una: `Car.GetColors(out color1,
  out color2)`, `Player.GetWheelieStats` (6), `Pad.GetPositionOfAnalogueSticks` (4). Una salida
  sigue siendo el valor de vuelta y tres `float` siguen siendo `CVector`.
- **Constructores sin caso especial**: un `Create` static devuelve el handle, comprueba antes que el
  `model_*` esté cargado (`GameplayException.ModelNotLoaded`: el emisor no pide el modelo) y
  registra el handle en el `MissionScope` activo (`MissionScope.Track`) para `Ped`, `Car`,
  `MapObject`, `Blip`, `Pickup`, `ScriptFire` y `Sphere`.
- **Receptor implícito por clase**: `Player` usa `Index`, el resto `Handle`; un comando static (o de
  un host static como `World`) no toca el receptor.
- **`SfxMission`** no tiene tabla de enums (Sanny lo declara texto): se emite `ScriptString`, nunca
  un `string` crudo (regla 7). Así entra `Audio.LoadMissionAudio`.
- **`WeatherType`** está en `SkipEnums` porque el SDK ya expone `CWeather.Weather`; el alias del
  emisor evita un segundo enum con los mismos valores.
- **Clases de vehículos especiales, sonido y clima**: `Rc`, `Heli`, `Boat`, `Plane`, `Tank` y
  `Sound` quedan solo como `CoveredBy`; `Weather` mapea a `World` porque `World.SetWeather`,
  `SetWeatherNow` y `ReleaseWeather` ya cubren 3 de sus 4 comandos. Sin comandos propios no se emite
  fichero (un partial vacío rompería el tipo curado).
- **Nombres que chocan**: `Game` → `GameRules` (la fachada del SDK ya es `GTABridge.Game`) y
  `Shortcut` → `TaxiShortcut` (`System.Windows.Forms.Shortcut`, que usan las demos para las teclas).
- **`CarGenerator`** necesita un handle propio: struct curado nuevo (`Handle`, `Exists`,
  `FromHandle`, `Ensure`) para la salida de `CREATE_CAR_GENERATOR` y el receptor de `Switch`.
- **`Roads`** (clase Sanny `Path`) se queda con lo que no cubre el catálogo curado:
  `AddRoutePoint` y `RemoveRoute`; los otros 9 comandos son `CoveredBy`.

**Demo 0.7.x, tecla Y** (`TypedFamiliesTour`): con el coche de la demo si existe, ejercita los
wrappers generados de `Player` (coordenadas, rumbo, arma, `IsInZone`, `IsInAnyCar` y la firma de 6
salidas), `Car` (`GetCoordinates`, `GetOffsetInWorldCoords`, `GetColors`, `GetModel`, `GetDriver`,
`GetSpeed`, pasajeros), `World` (`GetGroundZFor3DCoord`, `IsAnyPickupAtCoords`), `Camera`
(`IsPointOnScreen`, `GetDebugCoordinates`), `Blip.AddForCoord`, `Pad` (`GetPositionOfAnalogueSticks`,
`GetControllerMode`, `IsInCarFireButtonPressed`), `GameRules` (7 lecturas), `Roads.AddRoutePoint` /
`RemoveRoute`, `StuckCarCheck` (`Add`/`IsCarStuck`/`Remove`), `TaxiShortcut` (los 4 comandos, con
`ClearTaxi` al final), `KillFrenzy.ReadStatus`, `CarGenerator.Create` + `Switch(0)` (apagado en el
acto con `CCarGenerator.SwitchOff`, porque VC no tiene comando para borrar un generador) y
`MapObject.Create` dentro de un `MissionScope` que lo borra al cerrar (§6.10). Teclas:
**U T C R G B V P F Y**.

**Validación en partida (2026-12-03)** — dos sesiones, sin AV y sin errores en el log:

1. **A pie** (`gtasdk-2026-12-03_194603.log`, demo 0.7.0, tecla **L**): `Player`, `World`, `Camera`,
   `Blip`, `Pad`, `GameRules`, `Roads`, `TaxiShortcut`, `KillFrenzy` y `MapObject.Create=barrel1`
   (el `MissionScope` lo borró). Ese log dejó dos cosas: la tecla **L** chocaba con
   `VCVehicleSpawner` (el `infernus` que aparecía no era del tour) y `HasSaveGameFinished=True`.
2. **Con coche** (`gtasdk-2026-12-03_195516.log`, demo 0.7.1, **C** y luego **Y**):
   `Car.GetCoordinates=81,3, -848,9`, `GetColors=1/1`, `GetModel=#141`, `GetSpeed=0,0`,
   `pasajeros=0`, `driver=Ped(invalid)`; `StuckCarCheck.Add/IsCarStuck=False/Remove`;
   `CarGenerator.Create=CarGenerator(0)`, `NumCarGenerators 0->1`, `Switch(0)` deja
   `Enabled=False` (confirma que **0 apaga** el generador) y `SwitchOff` idem.

`Verified` lo ejercitado en esas dos pasadas (los 14 grupos de la lista de la demo, más
`Ped`/`Text` de §6.11). El resto de los 612 wrappers sigue `Generated`: se marcará cuando se
ejercite, no antes. `GameRules.HasSaveGameFinished` (opcode `03D9`) devuelve `True` en partida
nueva; se queda `Generated` hasta confirmar contra el binario qué global lee (sospecha: «no hay
partida guardada sin terminar», no «terminé la historia»).

**Fuera de alcance (decisión, no olvido)** — `coverage.json` las publica en `typed.excluded`:

| Clase | Comandos | Motivo |
|---|---:|---|
| `Math` | 15 | son macros sobre variables de script (`ABS_VAR_INT`, …): un `out` de C# no reproduce su semántica |
| `Cutscene` | 11 | necesita los `.cut` del guion original; Fase 2 |
| `CutsceneObject` | 5 | solo existe dentro de una cutscene cargada; Fase 2 |
| `ObjectPath` | 5 | rutas de objetos de cutscene; Fase 2 |
| `Debugger` | 3 | dibujo de líneas de depuración; el SDK ya tiene `LogOverlay` |
| `Credits` | 3 | reproduce los créditos y deja el script bloqueado |
| `CardDecks` | 2 | minijuego de cartas; no es API de mod |

**Cerrado también en esta fase:**

- ~~Breadcrumbs por opcode~~: `ScriptCall` deja un breadcrumb con el número de opcode antes de
  ejecutarlo cuando se activa `GTABRIDGE_TRACE_OPCODES=1` (o `ScriptCall.TraceOpcodes = true`);
  apagado por defecto para no pagar una cadena por llamada.
- ~~Guard de streaming en `Ped.GiveWeapon`~~: consulta `CWeaponInfo.ModelId` y lanza
  `ModelNotLoaded` con las llamadas de streaming si el modelo del arma no está cargado. La demo
  principal carga `WeaponModel.M4` antes de dar el arma.

**Lo que queda abierto (no bloquea la fase):** `HasSaveGameFinished` (arriba) y los wrappers que
solo están `Generated` hasta que un mod o el smoke los ejercite.

## 6.13 Fase 3 - ratón / UI (cerrada en partida el 2026-12-04)

**Implementado** (compila, 153 tests y `CommandGen --check` limpios; falta la pasada en partida):

- `Game.Mouse` (`Base/GameMouse.cs`): `Position` (`GetCursorPos` + `ScreenToClient`), `Delta`
  (posición del frame menos la anterior), `IsDown`/`JustPressed`/`JustReleased`, `Visible`,
  `Captured` y `ResetDelta`.
- `CPad.NewMouseControllerState`/`OldMouseControllerState` (0x94D788/0x936908) como fuente de
  botones y rueda. **No** se vuelve a llamar a `GetMouseSetUp`: el juego ya consumió el
  movimiento del frame.
- `Visible` con contador propio de `ShowCursor` y `Captured` con `ClipCursor` al rect de cliente
  + `SetCursorPos` al centro. El clip se suelta si la ventana pierde el foco y el cursor del
  front-end (`CMenuManager.MenuActive`) no se toca.
- Gate del look: hook en `CPad::UpdateMouse` 0x4AD820 (prólogo `53 83 EC 20 89`). Llama al
  original, copia `NewMouseControllerState` para `Game.Mouse` y pone a cero `PCTempMouseState` de
  los dos pads y el estado del ratón que consume el juego. Si el prólogo no coincide, `UiMode`
  usa `MouseAssociated = false` como plan B y lo restaura.
- `UiMode` (`Gameplay/UiMode.cs`): anidable, `Depth`/`IsActive`, `Dispose` idempotente, inerte
  fuera de partida, limpieza con `MissionScope` y `RestartGame`/`ExitGame`/`Wasted`/`Busted`.
- **`VCGameplayDemo`** 0.7.6, teclas **X** y **N**: **X** alterna `UiMode` con posición/delta/
  botones en pantalla, `CLICK: ...` por cada flanco y crosshair de respaldo para fullscreen; con la
  UI abierta, **N** alterna `Captured` (`ClipCursor` al cliente + liberación al perder foco).
  Ayudas de la matriz: **M** segunda UI anidada, **Q** 50 toggles de `Visible`/`Captured` y **S**
  `UiMode` dentro de `MissionScope` (lo cierra el scope). La demo **sobrevive a Wasted/Busted**: el
  bucle espera al respawn, cierra la UI y las teclas vuelven sin reiniciar el script.
- Smoke con `CheckMouse` (posición, ida y vuelta de `Visible`, `UiMode` abierto/cerrado).
- Tests offline de la parte pura (`MouseTests`: delta, reset, edges, rueda, botones y el mapeo de
  los siete `MouseButton`).

**Primera pasada en partida (2026-12-03 20:32, `gtasdk-2026-12-03_203251.log`):**

- Gate OK: `hooks: 11` (los 10 anteriores + `UpdateMouse`); **X** abre y cierra `UiMode` y mover el
  ratón **no** gira la cámara ni dispara. `Game.Mouse.Position` cambia y el smoke da
  `Game.Mouse.Position no NaN` y `UiMode` abierto/cerrado.
- El cursor parpadeaba con el re-assert por frame → corregido con los detours de
  `ShowCursor`/`SetCursor` (§5.30); el usuario confirmó que ahora aparece y se oculta al instante.
- La UI se abre centrada: `UiMode.Begin` llama a `GameMouse.CenterCursor()` (ocultar el cursor no lo
  congela). Confirmado en partida.
- Al cerrar por el menú después del smoke salió una AV en `gta-vc.exe` (`0x006657E8`) con los
  breadcrumbs de `SpawnVehicle`: es un fallo **preexistente** del cierre con los vehículos del
  smoke, no del ratón (§5.31).

**Segunda pasada en partida (2026-12-03 21:20, `gtasdk-2026-12-03_212024.log`):**

- **X** → `GameMouse: detour de ShowCursor instalado`, `detour de SetCursor instalado`,
  `cursor visible; ventana (1366,38)-(2806,885) pantalla 1366x768`; cerrar con X →
  `cursor oculto` al instante.
- Clics con la UI abierta: `CLICK: izquierdo pulsado/soltado`, `derecho`, `central` y
  `rueda arriba/abajo` (los tres primeros con ambos flancos). Confirma que el estado del juego y
  la fusión con `GetAsyncKeyState` llegan a `IsDown`/`JustPressed`/`JustReleased`.
- Cierre limpio sin F7 (el AV del cierre es solo con el smoke, §5.31).

**Tercera pasada en partida (2026-12-04 08:56, `gtasdk-2026-12-04_085631.log`, demo 0.7.4):**

- **N** con la UI abierta → `GameMouse: clip activo (1366,38)-(2806,885); cursor al centro` y
  `Captured = True` (tres veces en la sesión). El cursor queda atado a la ventana.
- **Menú de pausa** con `Captured=True`: `GameMouse.Visible: menu del juego activo; el cursor lo
  gestiona el juego` + `clip liberado`; al cerrar el menú, `clip activo` otra vez. El front-end
  conserva su cursor.
- **Alt+Tab** repetido (~60 s con seis ciclos): `clip liberado` al perder el foco y `clip activo`
  al volver, sin AV. El rect pasó de `(1366,0)-(2806,900)` a `(1366,38)-(2806,885)` según el modo
  de ventana y el clip siguió al rect correcto.
- **X** cerró la UI con `Captured=True` → `cursor oculto` + `clip liberado` + `UiMode: cerrado`.
- Clics L/R/M y rueda abajo, sin errores ni `crash-*`; limpieza final por **U**.

**Demo 0.7.6 (2026-12-04): la demo sobrevive a Wasted/Busted.** Morir cerraba el bucle
(`while (Game.IsPlaying …)`), así que el `finally` limpiaba y el script terminaba: al reaparecer ya no
había **X**/**N** y los pasos 6 y 7 de la matriz no se podían repetir. Ahora el bucle sigue vivo con
`while (!_stopRequested && !U)` y una guarda `if (!Game.IsPlaying) { …; yield return null;
continue; }` que no toca `Player` ni opcodes mientras el jugador no es jugable. `Wasted`/`Busted`
(manejadores nuevos, suscritos en `OnScriptStarted`) cierran los `UiMode` con el mundo aún vivo, y al
volver a `PLAYING` la demo imprime `partida reanudada` y las teclas vuelven sin reiniciar el script.
El botón **X** descarta un scope obsoleto (`_uiMode != null && !UiMode.IsActive`) en vez de gastar la
pulsación en un `Dispose` inerte, y el `finally` omite la limpieza de entidades si no hay partida
jugable (regla 13: no llamar opcodes con el mundo muerto).

**Cuarta pasada en partida (2026-12-04 09:06 y 09:16, `gtasdk-2026-12-04_090606.log` con 0.7.5 y
`gtasdk-2026-12-04_091608.log` con 0.7.6):**

- **M anidado**: `UiMode anidado abierto, profundidad 2` → `cerrado, profundidad 1` → **X** cierra a
  0 sin dejar profundidad atascada.
- **Q estrés**: 50/50 con `Visibilidad`/`Captured` alternando en cada ciclo y cierre
  `estrés UI completado; Visible=True Captured=False`; el contador de `ShowCursor` no se desborda.
- **S cierre por `MissionScope`**: cuatro ciclos, siempre `MissionScope terminado; UiMode cerrado |
  Captured=False Visible=False` y el look vuelve solo.
- **N** en ambos sentidos (True y False) y menú de pausa con `Captured=True` (clip liberado al abrir,
  reactivado al cerrar) más varios ciclos de `Alt+Tab`.
- **Wasted**: con 0.7.6 el script sobrevive (`Wasted; UI cerrada`, `partida no jugable`, y 4 s
  después `partida reanudada`); **C** (crear coche del demo), **F** y **X**/**N** vuelven a
  responder tras reaparecer.
- **Cargar partida**: `partida detectada` otra vez, demo reiniciada y UI cerrada; sin cursor
  fantasma.
- **En coche**: **X** + **N** con el ratón en el coche del demo y otro `infernus` del spawner; look
  bloqueado y clics correctos.
- La ventana del juego estaba en el segundo monitor `(1366,23)-(2806,870)`, así que el clip usa el
  rect correcto en multimonitor.

**Observación aparcada (2026-12-04): el menú de pausa acumula luces.** En la sesión `_091608.log`
(con **X**/**N** sin usar) el usuario vio que al pausar de noche los brillos del mundo (farolas,
faros del coche) crecían por frame y los FPS se hundían. No es del ratón ni de la demo: en el build
`gta-vc.exe` 1.0 EN, el frame maestro (`0x4A5D80`) reinicia `CPointLights::NumLights` en cada frame
(`0x4A5D96`), y con `CMenuManager::MenuActive` (`0x869668`) **salta el render 3D** (`0x4A5E20` →
`0x4A6098`) y **no llama** a `Render2dStuff` (`0x4A6190`, donde el SDK dispara `Draw`) ni a
`CHud::Draw` (`0x557320`); `CGame::Process` (`0x4A4410`) retorna antes de `CCoronas::Update`
(`0x4A44CC`). Es decir: ni el SDK ni los plugins dibujan ni tocan luces con el menú abierto, así que
la acumulación viene del propio motor a FPS alto o de otra capa (CLEO Redux/Windowed Mode ASI, o el
widescreen/ventana que en otras instalaciones pinta una capa de fondo en los textbox y en el menú).
Decisión del 2026-12-04: **se aparca**, no bloquea la Fase 3 ni se sigue investigando; si vuelve a
molestar, el primer paso es *Frame Limiter* ON y después renombrar `GTABridgeLoader.asi` para confirmar
que no es el SDK.

**Falta (criterio de cierre, regla 12):**

- [x] `Visible`/`Captured` al instante: cursor visible/oculto sin parpadeo y recentrado al abrir
      (`gtasdk-2026-12-03_212024.log`).
- [x] `Alt+Tab`: el clip se libera al perder el foco y se reaplica al volver
      (`gtasdk-2026-12-04_085631.log`, seis ciclos).
- [x] `Captured` real: **N** aplica `ClipCursor` al cliente y centra; el menú de pausa y el cierre
      de `UiMode` lo liberan (`gtasdk-2026-12-04_085631.log`, y ambos sentidos en
      `gtasdk-2026-12-04_090606.log`).
- [x] Estrés de 50 toggles seguidos: 50/50 en `gtasdk-2026-12-04_090606.log` con
      `Visible=True Captured=False` al terminar y el cursor estable.
- [x] `UiMode` activo: el ratón no gira la cámara ni dispara; al salir el look vuelve sin salto
      (visto el 2026-12-03).
- [x] Clics izquierdo/derecho/central y rueda con `IsDown`/`JustPressed`/`JustReleased`
      (`gtasdk-2026-12-03_212024.log`: `CLICK: ...` de cada botón; L/R de nuevo el 2026-12-04).
      X1/X2 sin probar (el ratón de la sesión no los tiene).
- [x] Menú de pausa: no pisa el cursor del front-end y libera el clip
      (`gtasdk-2026-12-04_085631.log` y `_090606.log`).
- [x] `UiMode` anidado (**M**), cierre por `MissionScope` (**S**) y Wasted con reanudación de la
      demo 0.7.6 (`gtasdk-2026-12-04_090606.log` y `_091608.log`).
- [x] Pantalla completa: confirmada en uso real el 2026-12-04 (ventana en el segundo monitor y
      fullscreen), con el `+` de respaldo y el clip siguiendo el rect de la ventana.
- [x] **X** durante una cutscene (2026-12-04): demo **0.9.1** con **F10** no bloqueante +
      **X**; `gtasdk-2026-12-04_204914.log` deja `UiMode: activo (cutscene=si, running=True,
      time=833 ms)` y cierre `Visible=False Captured=False`. El AV al cerrar **con F7** es el
      preexistente de `SpawnVehicle` (§5.31).
- [x] Evidencia en el log y `api.json` regenerado.

**Fase 3 cerrada en partida el 2026-12-04** (núcleo el 2026-12-03), sin pendientes. La decisión
sobre el cursor en fullscreen exclusivo es quedarse con el `+` de respaldo
(`OnDraw`), sin cursor propio por `D3D8Overlay`: el del sistema no se compone en exclusivo y el `+`
ya sirve de ancla visual, que es lo que el mod necesita saber.

**Riesgo abierto:** si en pantalla completa el juego recentra el cursor cada frame, `Position` podría
quedarse clavada y habrá que acumular el delta crudo del juego. El emisor de la cámara se confirmó:
el gate sobre `CPad::UpdateMouse` basta (el look no responde con la UI abierta), así que ese primer
riesgo queda cerrado.

## 6.14 Fase 2 — cutscenes, clases restantes y extras (cerrada en partida el 2026-12-04)

**Qué entró.** Las 5 clases Sanny que quedaban: `Cutscene`, `CutsceneObject`, `ObjectPath`,
`CardDecks` y `Debugger`. El catálogo pasa a **638 wrappers** (+26) y **172 `CoveredBy`**;
`coverage.json` solo deja fuera `Credits` y `Math` con motivo. `CarGenerator`, `StuckCarCheck`,
`KillFrenzy` y `Shortcut` ya estaban desde la Fase 1.

- **`CutsceneObject` y `ObjectPath`** son handles de script parciales: `FromHandle`, `Handle`,
  `Exists`, igualdad y `ToString`; los métodos del catálogo (`Create`, `SetAnim`, `Start`, ...)
  son los opcodes generados. `Cutscene` añade sobrecargas con `string` (envuelven `ScriptString`),
  `Running` (global de `CCutsceneMgr`) y `TimeMilliseconds` (`0x405F60`).
- **Extras nativos** (no opcodes de CLEO; el SDK no depende de CLEO instalado):
  - `Car.NumberOfGears`/`CurrentGear`/`EngineOn`/`LightsOn`: `m_pHandlingData` @ `0x120` y el
    bloque de flags `0x1F9` (`bEngineOn` bit 4, `bLightsOn` bit 6).
  - `Weapon.GetModel`/`GetTypeForModel`/`GetSlot`: `aWeaponInfo[37]` y `CWeaponInfo`.
  - `World.RandomCharInSphere`/`RandomCarInSphere`/`RandomObjectInSphere`: reservorio uniforme
    sobre `CPools` (sin listas auxiliares); `World.CurrentWeather` = `CWeather::NewWeather`.
  - `Streaming.GetNameOfVehicleModel`: `CVehicleModelInfo::m_szGameName` (0x32).
  - `Camera.IsWidescreen`: `TheCamera` (`0x7E4688`) + `0x6D`.
  - `Ped.PlayAnimation`: `CAnimManager::BlendAnimation` sobre `m_pRwObject` (0x4C), comprobando
    antes el clump, su `RpAnimBlendClumpData` (se inicializa con `RpAnimBlendClumpInit`, 0x407520)
    y que el `animationId` caiga dentro del grupo (`GetAnimation` no comprueba límites).
  - `Pad.TestCheat`/`ResetCheats`: `CPad::AddToPCCheatString` carácter a carácter.
- **`CPools.ObjectPool`** usa el stride real `0x1A0` (`CPool<CObject, CCutsceneObject>`); antes
  era 0 y `GetAt` no podía iterar objetos.
- **`--objects=all`** en `tools/CommandGen`: emite los 4.142 objetos de los `.ide` en
  `ObjectModels.g.cs`. Por defecto siguen los 317 comunes (default.ide + generic.ide) para no
  inflar el catálogo.
- **Fuera de alcance:** `Fx.DrawShadow`. VC no expone `CShadows` en plugin-sdk; no se adivina una
  dirección ni se usa el opcode `016F` de CLEO. `Sfx` se cubre con `Audio`/`Sound`.

**Guion de prueba en partida (demo 0.8.1, histórico).** El smoke (`F7`) añade `CheckPhase2`, que
solo lee:
`Cutscene.Running`/`GetTime`/`HasFinished`/`WasSkipped`, `Camera.IsWidescreen`, clima,
`Streaming.GetNameOfVehicleModel(Model.Infernus)`, modelo y tipo de `WeaponType.M4`, y un
`World.Random*InSphere(40)` de cada pool. Los tours con **E**/**W**/**A** se retiraron en la
demo 0.9.0; quedan aquí como registro de lo que se validó y en el historial de git.

1. **E — extras** (a pie y repetir con **C** para el coche):
   - Log esperado: `Weather.CurrentWeather=...`, `Camera.IsWidescreen=...`,
     `Streaming.GetNameOfVehicleModel(infernus)='INFERNS'`, `Weapon.GetModel(M4)=#280`,
     `GetTypeForModel=#26`, `slot=6`, `Random*InSphere(40) ped=... car=... object=...`.
   - Con coche: `gears=5/6`, `gear=...`, `engine=True`, `lights=...`, toggle y **restauración**
     (`coche restaurado engine=... lights=...`).
   - `Ped.PlayAnimation grupo=... animación 0 válida=...` y después `Ped.PlayAnimation(0)=ok`
     (o `sin asociación`, sin AV) y `Debugger.Line dibujada`.
   - `Pad.TestCheat(inválido) + ResetCheats`; el mundo no cambia.
2. **W — CardDecks/ObjectPath/Debugger**: `ObjectPath.Initialise(0, 1)` (y `Clear` si el handle
   es válido), `CardDecks.Shuffle(0) + FetchNextCard=...` y otra `Debugger.Line`; no debe quedar
   nada en pantalla ni en el mundo.
3. **A — cutscene**: `Cutscene.Load(tax_1)`, `CutsceneObject ...`, `START_CUTSCENE`, espera con
   timeout (5 s a que arranque, 15 s a que acabe) y `Cutscene.Clear()`.
   - Log esperado: `cutscene running=... time=... ms`, `cutscene fin ... finished=... skipped=...`,
     `Cutscene.Clear()`.
   - **Prueba pendiente de la Fase 3:** con la cutscene en marcha, pulsar **X** y comprobar que el
     cursor aparece, el look no responde, **X** cierra y no queda cursor ni clip al salir. Es el
     único caso que faltaba de §6.13.
   - Si `anim/cuts.img` no existe, la demo lo dice y se salta la prueba (no es un fallo del SDK).
4. **C + E** (coche) y **C + W** para repetir los extras con vehículo; **U** sale.
5. Repetir **A** después de un `Wasted`/cargar partida no debe dejar `Cutscene.Running=true` ni
   un cursor capturado.

**Fallos de la primera pasada en partida (2026-12-04, `gtasdk-2026-12-04_102318.log`).** El smoke
pasó, pero **E** crasheó con AV `0xC0000005` en `0x405704`, justo después de `Random*InSphere(40)`
y antes de imprimir `Ped.PlayAnimation`. Tres cosas, todas corregidas:

- **`CEntity.RwObject` devolvía la dirección del campo, no el puntero.** El generador emitía
  `get => (IntPtr)(BaseAddress + 0x4C)` para los campos `kind: pointer` (placeholder). `0x4C` es
  la unión `RwObject`/`RwAtomic`/`RwClump`, así que `PlayAnimation` pasaba `&ped->m_pRwObject` a
  `BlendAnimation`: el `add edi,[0x978798]; mov edi,[edi]` leía dentro del `CPed` y `mov esi,[edi]`
  en `0x405704` reventaba. Ahora el getter hace `Memory.ReadInt32(BaseAddress + offset)`; **la
  vtable sigue devolviendo la dirección del campo** porque es lo que espera
  `Memory.CallVirtualFunction` (lee `*(void***)object`). Regenerado `CEntity.Fields.cs`; el resto
  de campos `pointer` del SDK son esos cuatro.
- **`CWeaponInfo.GetByIndex` leía un puntero que no existe.** `0x782A14` **es** el array
  `CWeaponInfo[37]` (lo confirma `GetWeaponInfo` en `0x5D5710`: `lea eax,[tipo*0x64+0x782A14]`);
  el código antiguo hacía `Memory.ReadInt32(0x782A14)` y luego indexaba desde ahí, así que
  `GetTypeForModel(M4)` devolvía `#0` (Unarmed). Ahora indexa directamente en `0x782A14`.
- **El smoke pasaba `ZoneKey.Street3` a `IS_PLAYER_IN_ZONE`**, que exige `NavZoneKey`
  (`navig.zon`); lanzaba `GameplayException` (no AV). Ahora usa `NavZoneKey.Beach1`.

Además, `PlayAnimation` ya no confía en que el `animationId` exista: `CAnimManager.HasAnimation`
lee `m_nNumAnimations`/`m_nIdOffset` del grupo (stride `0x14`) y descarta los ids fuera de rango
antes de llamar, porque `CAnimBlendAssocGroup::GetAnimation` (`0x401180`) sólo hace
`m_pAssociations + (id - idOffset) * 0x3C`, sin comprobar nada.

**Resultado de la pasada de cierre (2026-12-04, `gtasdk-2026-12-04_113654.log`, demo 0.8.1).**
Sin AV ni excepciones. A pie y con el `infernus` de **C**:

- **E (extras):** `Weather.CurrentWeather=Sunnier`, `Camera.IsWidescreen=False`,
  `Streaming.GetNameOfVehicleModel(infernus)='INFERNS'`, `Weapon.GetModel(M4)=#280`,
  `GetTypeForModel=#26`, `slot=6`; `Random*InSphere(40)` devolvió ped, objeto y el coche.
  `Ped.PlayAnimation grupo=0 animación 0 válida=True` → `Ped.PlayAnimation(0)=ok`.
  `Pad.TestCheat(inválido) + ResetCheats` y `Debugger.Line dibujada`. Con coche:
  `gears=5 gear=1 engine=True lights=False`, toggle `engine=False lights=True` y restauración
  `engine=True lights=False`.
- **W (clases):** `ObjectPath(0)` con `Exists=true` y `Clear()`, `CardDecks.Shuffle(0) +
  FetchNextCard=0`, `Debugger.Line ejecutada`. `ObjectPath.Start`/`SetSpeed`/`SetPosition` no se
  ejercitaron: necesitan una ruta grabada por una misión.
- **A (cutscene):** `Cutscene.Load(tax_1)` desde `anim/cuts.img`, `CutsceneObject(7425)` y
  `running=True time=0 ms`. `tax_1` dura unos **89,8 s**: las pasadas que se dejaron 15 s dieron
  `finished=False` (timeout de la demo, no del SDK); la que se saltó dio
  `finished=True skipped=True time=89762 ms` y `Cutscene.Clear()`, sin AV.
- **X durante la cutscene (cerrado el 2026-12-04):** el primer diseño no valía porque el tour era
  una corrutina que bloqueaba el bucle y `X` solo llegaba como evento. La demo **0.9.1** lo hace
  **no bloqueante**: **F10** carga `tax_1` y el bucle sigue sondeando teclas; **X** abre
  `UiMode` con `running=True` (`time=833 ms`) y lo cierra con `Visible=False Captured=False`
  (`gtasdk-2026-12-04_204914.log`).
- **Arnés F10 completo, demo 0.9.3 (2026-12-04, `gtasdk-2026-12-04_231138.log`).** La demo
  precarga los cuatro modelos de la escena (`LoadSpecialCharacter` 1–4) y `LoadUncompressedAnim`
  antes de `Cutscene.Load("tax_1")`; el grupo salió con 4 asociaciones (`cdrivra`, `cdrivrb`,
  `CSdoris`, `CSplay`) y sin AV. Se ejercitaron `DisableShadows`, `SetOffset`, `SetAnimToLoop`,
  `CutsceneObject.Create` (char 112, prop 109, heli), `SetAnim`, `AttachToBone` (`R Hand`),
  `AttachToComponent`, `AttachToVehicle`, `Start`, `CreateDustEffectForHeli`,
  `Debugger.Enable`/`Line`, **X** dentro de la cutscene (varias veces) y el cierre con
  `Debugger.Disable` + `Cutscene.Clear()`.
  - El primer `AttachToComponent` usó a propósito `"torso"` (nombre que el modelo no tiene) y
    salió como `GameplayException` con la lista real de componentes; el segundo, `"R Hand"`,
    adjuntó sin AV (§5.33). El usuario vio la cutscene real de la compra del taxi con las
    animaciones de Tommy.
  - Quedan `Generated` solo `ObjectPath.Start`/`SetSpeed`/`SetPosition` (necesitan una ruta
    grabada por una misión).

**Cierre y limpieza de la demo.** Los tours de las fases 0–3 se retiraron de `VCGameplayDemo`
en la **0.9.0** (ejemplo mínimo **F9**/**U**): **A**/**W**/**S** eran las teclas de movimiento
del jugador y arrancaban cutscene/UI/tour al caminar, y el arranque seguía anunciando
`P = Fase 0`, `F = Fase 1` como si fueran la prioridad. El ejemplo mínimo conserva lo que no
choca: streaming explícito, `Ped.Create` con M4, blip, `infernus`, esfera, `GroundZ` y limpieza.
`ObjectPath.Start`/`SetSpeed`/`SetPosition` siguen `Generated` (necesitan una ruta grabada); el
resto de lo ejercitado queda `Verified`.

La **0.9.0 se verificó en partida** el mismo día (`gtasdk-2026-12-04_115417.log`): el arranque
solo dejó `ejemplo listo`, **F9** creó `Ped(257)` con M4, `Car(769)` y `ground Z=9,27`, y **U**
limpió todo, sin AV ni tours disparados al caminar. Los comandos nuevos que quedaron sin
ejercitar están listados como pendientes en `PLAN.md` §2.6.

## 6.15 Fase 4 — ciclo de vida explícito (`CleanupMode`/`Keep`) (cerrada en partida el 2026-12-04)

**Qué entró.** `MissionScope` deja de borrar siempre: `MissionScope.Begin(name, CleanupMode)`
acepta `Delete` (defecto, comportamiento histórico) o `MarkAsNoLongerNeeded`, y
`Keep(ped/car/objeto)` fuerza el segundo para una entidad concreta dentro de un scope `Delete`.
La política se puede cambiar mientras el scope está abierto con la propiedad `CleanupMode`.
Los modelos siguen liberándose con `MARK_MODEL_AS_NO_LONGER_NEEDED`; blips, esferas, pickups y
fuegos se borran siempre porque no tienen opcode de «no necesario» en VC. Tests puros de la API:
`MissionScopeCleanupModeIsExplicitAndPerEntity` y `MissionScopeBeginTakesTheCleanupMode`
(**157/157** en verde).

**Guion en partida (demo 0.9.4–0.9.5).** **K** en la 0.9.4 y **Y** en la 0.9.5 pedían `male01`,
`taxi` y `barrel1` y abrían tres scopes en fila, cada uno con un coche, un ped y un objeto:

1. `CleanupMode.Delete` → los tres desaparecen al cerrar.
2. `CleanupMode.MarkAsNoLongerNeeded` → los tres siguen vivos al cerrar.
3. `CleanupMode.Delete` + `scope.Keep(...)` por entidad → los tres siguen vivos al cerrar.

Justo después de cada `Dispose` se lee `Exists` de cada entidad; la demo limpia los seis
supervivientes y libera los modelos. La primera pasada usó **K**, que ya estaba declarada por
`VCVehicleSpawner` (`J K L O`): el framework avisó
`hotkey K declared by VCGameplayDemo and VCVehicleSpawner` y la tecla también hacía avanzar el
spawner. La demo **0.9.5** mueve la prueba a **Y**, que está libre; el código del ciclo de vida no
cambió.

**Resultado (2026-12-04, `gtasdk-2026-12-04_232221.log` con K y
`gtasdk-2026-12-04_233349.log` con Y, demo 0.9.5).** Cinco pasadas por tecla, todas exactamente:

```
ciclo de vida delete=False/False/False; mark=True/True/True; keep=True/True/True
```

Sin AV, sin `crash-*` y sin excepciones de limpieza. En la pasada con la demo 0.9.5 el arranque
tampoco muestra el aviso `hotkey K declared by VCGameplayDemo and VCVehicleSpawner`, y **Y** no
dispara el spawner. El usuario no vio las entidades porque se crean delante del jugador en línea
recta y la cámara no las enfocaba; los `Exists` son la prueba determinista de que el borrado y el
marcado ocurrieron en el frame correcto. El criterio de cierre de §2.7.2 («marcado sigue vivo al
cerrar, `Delete` desaparece en el frame siguiente») queda cumplido; el despawn por distancia lo
gestiona el propio juego y no se puede forzar desde el SDK. `MissionScope` pasa a **Verified**
también en este modo.

## 6.16 Fase 4 — plantilla `dotnet new` + ejemplo `.cs` suelto (cerrada en partida el 2026-12-05)

**Qué entró.** `pack.ps1 -Version 1.3.0` publica `GTABridge.VC` y
`GTABridge.VC.Templates`; `dotnet new gtabridge-plugin -n Prueba` genera un plugin que convierte
el nombre del `.json` con `Model.TryFind`, llama a `Game.SpawnVehicle(Model)` y escribe el vehículo
en el log. `examples/EjemploSuelto.cs` es el camino sin proyecto: se copia a la carpeta de plugins,
el loader lo compila **en memoria** con Roslyn y usa `Script`/`Wait`, streaming explícito,
`Ped.Create(Model.Male01)` con M4, `Blip`, `Text` y limpieza automática con `MissionScope`.

**Fallo real de la carga en caliente.** La primera pasada (11:25) no cargaba la fuente:
`ReflectionTypeLoadException` con `FileNotFoundException: GTABridge, Version=1.0.0.0`, porque el
assembly compilado desde bytes no tiene un directorio donde el CLR resuelva el SDK. `SourceCompiler`
registra un `AssemblyResolve` que devuelve `GTABridge` ya cargado y `PluginsLoader` escribe los
`LoaderExceptions` y conserva los tipos parciales. Tests: `CompilesTheSingleFileExample` y
`SourceCompilerTests`.

**Ciclo local.** `dotnet new` → `dotnet build` → `dotnet build -t:Deploy` contra una carpeta
temporal copia `Prueba.net.dll`, el runtime y `EasyHook`/`System.*`. En el juego (`Prueba.net.dll`,
tecla **G**) el Infernus se crea delante del jugador
(`gtasdk-2026-12-05_113301.log`: `[Prueba] vehiculo infernus creado delante del jugador`).

**Ejemplo suelto en partida.** `gtasdk-2026-12-05_120344.log` (sonda `Latido` + ejemplo
instrumentado): `loaded EjemploSuelto`, `ped Ped(257) con WEAPONTYPE_M4; blip Blip(0);
MissionScope('Ejemplo suelto', 2 entidades, 0 modelos)`; al terminar la espera (21 s en esa
pasada, porque los latidos de diagnóstico alargaron la secuencia),
`MissionScope('Ejemplo suelto') cerrado: 2 entidades, 0 modelos` y
`limpieza automatica hecha; ped Ped(invalid); blip Blip(invalid)`. Sin AV. Es la primera prueba en
partida de `Wait.Ms` y de la limpieza automática con un `.cs` sin proyecto.

**Confirmación con el ejemplo limpio.** `gtasdk-2026-12-05_121400.log`, ya sin sondas (un solo
`Wait.Ms(15000)`): ped y blip creados a las 12:14:07, `espera terminada` /
`MissionScope('Ejemplo suelto') cerrado` / `limpieza automatica hecha; ped Ped(invalid);
blip Blip(invalid)` a las 12:14:22. **15,2 s reales**, sin AV. Era exactamente el caso que se
quedaba colgado antes del `MonotonicClock`, así que este log es la prueba definitiva de §5.34.

**Bug que destapó la pasada.** El reloj de juego retrocede al cargar partida (§5.34): el ped no se
limpiaba porque `Wait.Ms` quedaba anclado 5.277.245 ms en el futuro. `Blip.Remove` además ignoraba
el handle `0` (el primero de la partida), que era un segundo fallo real. Los dos están corregidos:
`GameplayRuntime.MonotonicClock` (test `TheRuntimeClockNeverGoesBackwards`) y
`if (!_bound) return;` en `Blip.Remove`.

**Lectura del log para diagnosticar.** El ejemplo deja `espera terminada`, `MissionScope cerrado`
y `limpieza automatica hecha`; si no aparecen, el fallo está en el `Wait` (reloj) y no en la
limpieza. Ese fue exactamente el caso de la primera pasada.

## 6.17 Fase 4 — estado `Verified` por comando y smoke por familia (cerrado en partida el 2026-12-05)

**Qué se cerró (offline, comprobable):**

- **`tools/CommandGen/spec/verified.json`** es la fuente única del estado `Verified`: una entrada
  por nombre Sanny (`CREATE_CHAR`) con `date`, `evidence` (el log) y `how`. `Verified.Index` valida
  que el comando exista en `vc.json`, tenga clase, no sea de una clase excluida y traiga fecha y
  evidencia; un nombre mal escrito rompe `--check` en vez de publicar un `Verified` falso.
- **`docs/coverage.json` gana estado por comando** (`typed.commands`): `Total` (810), `ByStatus`
  (`Verified`/`Ported`/`Generated`), `ByClass` y `VerifiedCommands` (comando C#, Sanny, opcode,
  fecha, log y cómo se ejercitó). El estado no se inventa: `Generated` es solo el wrapper del generador,
  `Ported` lo cubre un miembro curado y `Verified` exige la entrada en `verified.json`. La semilla
  inicial son **84 comandos** documentados en los logs de las fases 0–2; la pasada del smoke
  (abajo) la dejó en **90**.
- **`docs/comandos-vc.md`** gana la columna `Verified` en la tabla por clase y `Estado` en cada
  opcode (`Generated`/`Ported`/`Verified`/`-`), generadas desde el mismo registro.
- **`GTABridge.Smoke.CheckFamilies`** hace crear / leer / modificar / borrar con las familias que
  tienen entidad: `Ped`, `Car`, `MapObject`, `Blip`, `Sphere`, `Pickup`, `ScriptFire`, más
  `Text`, `Hud` y `Clock`. Todo vive dentro de un `MissionScope`, se comprueba la lectura y la
  modificación, y al cerrar el scope se exige que ped/coche/objeto hayan desaparecido (el blip lo
  quita el scope, pero `Exists` da un frame de gracia). Cada
  comando ejercitado deja una línea `verified-candidate: OPCODE (Tipo.Miembro)` en el log.
- **Fallo real destapado por el estado por comando:** `World.g.cs` se emitía dos veces (clases
  Sanny `World` y `Weather` comparten tipo C#) y la segunda pisaba a la primera. El comando
  `SET_ALLOW_HURRICANES` se contaba como generado pero no existía. Ahora se emite un fichero por
  tipo C# (39 comandos en `World`) y `--self-test` lo cubre.
- Tests: build `-warnaserror`, `--check`, `--self-test` y **160/160** xUnit en verde.

**Pasada en partida (2026-12-05, `gtasdk-2026-12-05_133726.log`).** El smoke se lanzó con
`GTABRIDGE_SMOKE=1` al cargar partida y terminó en `=== SMOKE OK ===` sin AV. El bloque nuevo dejó
`familias: crear / leer / modificar / borrar (MissionScope)`, las siete familias con sus `ok`
(`Ped.Create/GetCoordinates/GetHealth/GetOffsetInWorldCoords`, `Car.Create/GetCoordinates/
GetHealth/GetColors`, `MapObject.Create/GetCoordinates/GetHeading/SetHeading/DoesExist`,
`Blip.AddForCoord/ChangeColor`, `Sphere.Create`, `Pickup.CreateMoney/HasBeenCollected`, `World.
CreateFire/IsExtinguished`), `MissionScope registra las familias (7)` y
`MissionScope('smoke families') cerrado: 7 entidades, 0 modelos`, seguido de las comprobaciones de
que ped, coche y objeto desaparecieron. El primer intento del mantenedor usó un
`GTABridge.Smoke.net.dll` viejo (no se había desplegado); el log se distingue porque no trae
ninguna línea `familias:`. Con el build desplegado, los seis candidatos nuevos entraron en
`verified.json`: `SET_CHAR_HEALTH` (150 leído de vuelta), `GET_OBJECT_HEADING`/`SET_OBJECT_HEADING`
(heading+90 leído de vuelta), `PRINT` (`Text.Print` con `UseCommands` activo),
`DISPLAY_ONSCREEN_TIMER` y `CLEAR_ONSCREEN_TIMER` (`Hud.ShowTimer`/`HideTimer`). Total:
**90 `Verified`** / 147 `Ported` / 573 `Generated` de 810.

**Cierre de §6.2:** la pasada **en partida** quedó hecha y los `verified-candidate` del log están
en `verified.json` con su log; el catálogo se regeneró y `--check`/`--self-test` siguen limpios
(regla 12: nada se marca sin log).

## 6.18 Fase 4 — repaso de la web y presupuesto de rendimiento (offline, 2026-12-05)

**Qué se corrigió en la web.** El repaso se hizo contra el código actual, no contra la copia
commiteada de `api.json`:

- `api.json` estaba desfasado (376 tipos y sin `World.SetAllowHurricanes`, el comando que destapó el
  choque `World`/`Weather`). Regenerado: **446 tipos**.
- **Quickstart y plantilla** seguían enseñando MSBuild de VS, `ToolsVersion`/`AssemblyInfo` y
  `AnyCPU`. Ahora reflejan el build real: `dotnet build GTABridge.Managed.slnf`,
  `-t:Deploy` con `GTABRIDGE_GAME_FOLDER` y `dotnet new gtabridge-plugin`.
- **Tutorial** pasa a la fachada `Game`/`IPlugin` y añade el `Script` de 30 líneas con
  `MissionScope`, que es el criterio de cierre de la fase.
- **Errores de API:** la clase es `Common` (no `common`); `FindPlayerSpeed` devuelve un puntero a
  `CVector`, no un `CVector`; `CStats.PedsKilledOfThisType` no existe como array (se usa
  `Get/SetPedsKilledOfThisType`); `CWorld.Players` es `CWorld.GetPlayer(i)`/`PlayersAddress`;
  `Scripting` solo acepta `ScriptString` (un `string` crudo lanza `NotSupportedException`, como ya
  decía la guía de migración); `CSprite2d.DrawRect` necesita `ref CRect`; `ref new CRGBA(...)` no
  compila (hay que declarar la variable y pasar `ref`); `CKeyEntry` es un tipo del namespace, no
  `CText.CKeyEntry`.
- **Ejemplos:** VCVehicleSpawner (J/K/L/O y `Game.SpawnVehicle`), VCTrainer (F12/F4/H),
  VCTest (F1/F2/F3/F8) y `VCGameplayDemo`/`VCGameDemo` en lugar del retirado `VCTerritory`.

**Presupuesto de rendimiento.** El smoke ya medía 120 frames y fallaba por encima de 64 KB/frame.
Ahora imprime el presupuesto junto a la medida (`presupuesto: 64 KB/frame (baseline historico: 3176
B/frame con 6 plugins)`) y se puede apretar con `GTABRIDGE_SMOKE_MAX_ALLOC_KB`. La comprobación es
repetible: `GTABRIDGE_SMOKE=1` (o **F7**) y leer `asignaciones en juego`/`SMOKE OK`. La evidencia en
partida existente es `gtasdk-2026-12-05_133726.log` (238 B/frame); el cambio es de presupuesto y
log, no de la ruta medida.

**Comprobación offline:** `node --check` de las 33 páginas, carga de todas con un stub
(`33 páginas, 33 ids únicos, 0 errores`), `api.json` regenerado, build `-warnaserror`, **160/160**
tests y compilación de los ejemplos completos (tutorial `IPlugin`, `Script` con `MissionScope`,
plantilla y API nativa) contra `GTABridge.csproj` fuera del juego.

**Cobertura Sanny/CLEO auditada.** `tools/CommandGen/verify-coverage.ps1` no confía en el
generador: cruza `natives.json`, la tabla publicada, los `[Sanny]` de `Generated/Commands` y las
firmas curadas por reflexión sobre `GTABridge.dll`. Resultado: **810/810** comandos en alcance con
wrapper o `CoveredBy`, **608 sin clase** fuera (son los que C# ya cubre: `if`, `while`, variables y
`Math`), los **18 excluidos** con motivo (`Credits` 3 + `Math` 15) y **0 opcodes `>= 0A00`** (las
extensiones de CLEO Redux no se importan; el SDK no depende de CLEO). Sin huecos.

**Onboarding offline cerrado.** La plantilla añade `artifacts\` como fuente adicional solo si la
carpeta existe (parámetro `Artifacts`, por defecto `..\artifacts`, sin `nuget.config`) y el flujo está documentado en
`docs/build.md` §7–§8, quickstart, plantilla, tutorial, `README` y los README de los paquetes.
Validado con caché NuGet vacía y hive de plantillas aislado, dentro y fuera del repo, con 0 errores
de restore/build; el tutorial ya crea el ped en `Player.Local.Position`.

**Siguiente:** el **criterio de cierre** (un junior escribe el script de 30 líneas con la
documentación en < 15 minutos). El onboarding offline ya no lo bloquea.

## 6.19 Recogibles personalizados (`CustomPickup`) - implementado y cerrado en partida 2026-12-12

**Qué se hizo.** `GTABridge.Gameplay.CustomPickup` + `PickupOptions`: posición, modelo, color y
tamaño del aura, radio de recogida, efecto (`Weapon`, `Money`, `Health`, `Armour`, `Collectable`,
`None`), blip, `TextKey`, reaparición (`TimeSpan?`; `null` = nunca), `Persistent`, `OnCollected` y
`OnCollectedRoutine` (corrutina con `Wait`, como un `Script`). `PickupManager` es único, se suscribe
a `GameTicking` y hace la comprobación de distancia 3D, el aura, el efecto, los callbacks y los
temporizadores; no hay hilos ni timers por recogible. `CustomPickup.Create` registra `Remove` en el
`MissionScope` actual.

**Lo que el binario ya tenía (y lo que no).** El objeto se crea con
`CPickups::GenerateNewOne` (0x4418C0), así que un arma conserva su objeto extra y las banderas de
`GiveUsAPickUpObject`. Inmediatamente se desconecta de la tabla nativa: `CPickup.DetachObjects`
vacía `pObject`/`pExtraObject` y `PickupType` pasa a `NONE`, de modo que `CPickups::Update`, el
save y la limpieza nativa no vuelven a tocar el objeto; el manager es dueño de su vida. El aura
nativa **no** se puede personalizar: `DoPickUpEffects` la elige de
`aPickupColors[WeaponForModel(modelo)]`, y `tPickupMessage` es solo la etiqueta flotante que dibuja
`RenderPickUpText` (posición/scale de pantalla, color, out-of-stock/cantidad y dinero), no un campo
del recogible. Por eso `AuraColor` se pinta con `DRAW_CORONA` (0x024F) cada tick y se limpia
`CEntity::bHasPreRenderEffects` para no sumar el aura fija del modelo.

**Direcciones y offsets comprobados contra `gta-vc.exe`.** `CPickups::Init` (0x441D30) escribe
`[ecx+0x945D5E]` (tipo, +0x2E) y `[ecx+0x945D40/44]` (objetos, +0x10/+0x14) con `ecx += 8*0x34`,
lo que confirma que `aPickUps` está **inline** en 0x945D30 y el tamaño 0x34 (el `*(int*)` de
plugin-sdk es un artefacto del conversor). `CEntity::SetModelIndex` (0x4898B0) pone el bit 6 de
`[entity+0x55]`; el flag `bHasPreRenderEffects` está en **0x55**, no en 0x54. `CPickup` tenía dos
bits en 0x30 (`WasAmmoCollected`/`WasControlMessageShown`), no un `bool Effects`; se corrigió la
propiedad y la documentación.

**Pruebas.** 243/243 tests net48/x86; 13 nuevos en `CustomPickupTests` (validación de opciones,
radio, reaparición, nunca, `Remove` idempotente, `RespawnNow`, corrutina, persistente/transitorio,
posición/radio en caliente y límites de `CPickups.TryGet`). `tPickupMessage` entra en
`LayoutTests` con 0x1C. `api.json` regenerado (4 tipos nuevos) y `check-i18n --strict` verde.

**Demo.** `VCGameplayDemo` 0.9.6, tecla **P**: salud (reaparece a los 20 s), armadura, M4 con
munición, dinero y paquete coleccionable con callback de corrutina, cada uno con su aura y radio;
**P** otra vez o **U** limpia. La demo carga `health`, `bodyarmour`, `Money`, `package1` y el M4
antes de crear los recogibles.

**Primera pasada en partida.** `gtabridge-2026-12-12_125049.log`: los cinco recogibles se crearon
con sus modelos (366 salud, 368 armadura, 280 M4, 337 dinero, 410 paquete) y sus radios (2 / 2,5 /
3 / 4 / 6); el jugador recogió los cinco, con el callback y la corrutina del paquete
(`coroutine started` → `coroutine finished`) y sin AV. La salud quedó en `Collected` con
`respawn=00:00:20`. La pasada descubrió que los modelos no giraban: al limpiar
`bHasPreRenderEffects` para dibujar el aura propia se pierde también el giro nativo. El manager
ahora reproduce el giro/escala de `DoPickUpEffects` en cada tick con la matriz del objeto y
`CEntity::UpdateRwFrame` (0x489360), y limpia la bandera también en el objeto extra de las armas.
La primera versión llamaba al método generado `CEntity.UpdateRwFrame()`, que declara
`CEntity thisArg` y el marshaler pasa la **dirección del objeto managed**, no `BaseAddress`; el
minidump del crash lo dejó claro (`Eip=0x489360`, `Ecx=0x0F0BFFEC`). El backend llama ahora a
0x489360 con `(IntPtr)BaseAddress`.

**Segunda pasada: el giro seguía sin verse.** Llamar a `UpdateRwFrame` no basta y no es el paso que
mueve el modelo: lo que dibuja el renderer es el `RwMatrix` del frame, y el juego lo copia desde el
`CMatrix` del `CPlaceable` en `CMatrix::UpdateRW` (0x4DF8F0), justo antes de `UpdateRwFrame`, en
`CEntity::PreRender`. Escribir `right`/`at`/`up` en el `CMatrix` sin `UpdateRW` deja el frame con la
matriz anterior (visible, pero estático). `CMatrix` tiene ahora `UpdateRW()` (liga el delegate de
forma perezosa: un campo estático llamaría a `Marshal.GetDelegateForFunctionPointer` fuera del juego
y `MathTests` revienta con 0xC0000005, como ya documenta ese test). El aura también se reescribió:
en vez de un `DRAW_CORONA` fijo, se registran con `CCoronas::RegisterCorona` los **dos anillos** que
`DoPickUpEffects` alterna cada 512 ms (`(CTimer & 0x200) >> 9`) y las **cuatro estrellas** que suben
por el eje del modelo (ids `objeto`, `+1` y `+8+i`, como el nativo), con `AuraColor` y `AuraSize`;
la fase usa `CTimer::TimeInMilliseconds`, así que el giro (2048 ms por vuelta) y el parpadeo se
pausan con el juego. `ModelMetrics` calcula de una vez la escala y la dimensión mayor del `CColModel`
que usan el giro y las estrellas.

**Condición de recogida (`CanCollect`).** `PickupOptions.CanCollect` es un `Func<CustomPickup,bool>`
que se evalúa en cada tick **mientras el jugador está dentro del radio**; si devuelve `false` el
recogible se queda en el mundo (y sigue dibujando el aura). Si lanza, se registra con
`Diagnostics.Error` y se trata como `false`, para no consumir nada por un error del mod. Sin
condición se aplica la regla nativa: `Health` solo por debajo de `CPlayerInfo.MaxHealth`, `Armour`
solo por debajo de `MaxArmour`, y el resto siempre; así el pickup de vida ya no se recoge con la
barra llena. `PickupOptions.Clone` copia la condición. El backend expone `EffectIsUseful` para que
el manager siga siendo comprobable fuera del juego con un backend falso. El radio de la demo bajó a
1,5 / 1,75 / 2 / 2,5 / 3.

**Segunda pasada en partida.** `gtabridge-2026-12-12_134205.log`: los cinco recogibles otra vez
(radios 2 / 2,5 / 3 / 4 / 6, los de antes del ajuste), cinco recogidas, la salud recolectada tres
veces más (`13:44:22`, `13:44:56`, `13:46:43`) tras reaparecer, y a las `13:46:57` una carga de
partida (`new game/load; example restarted`) sin AV y sin recrear los recogibles transitorios ya
recogidos. La sesión dura 4 min 52 s sin AV y confirma el giro y el aura nuevos (imagen del pase).
**Cierre en partida.** `gtabridge-2026-12-12_135902.log`: los cinco recogibles con los radios
ajustados (1,5 / 1,75 / 2 / 2,5 / 3), las cinco recogidas, la salud tomada después de la
comprobación de vida llena y su reaparición de 20 s, y a las `14:00:39` `P pickups cleaned` (el
`Remove` en caliente y el `Dispose` del `MissionScope`), todo sin AV. La condición de vida llena y
`CanCollect` se confirmaron en esa sesión. El bloque de pickups personalizados queda **cerrado**
(ver `TASKS.md` y `CHANGELOG.md`).

## 7. Próximos pasos

1. **Fase 0 cerrada en partida** (§6.10) y **Fase 1 cerrada en partida** (§6.11 y §6.12):
   catálogo con clase completo (637 generados + 173 `CoveredBy` + 18 excluidos = 828/828) y
   ejercicio real de las 14 familias de la demo en dos sesiones (a pie y con coche). La **Fase 3**
   (`Mouse`/`UiMode`) **cerró en partida el 2026-12-04** (§6.13): núcleo, `Captured`, menú de
   pausa, `Alt+Tab`, anidado, 50 toggles, cierre por `MissionScope`, Wasted con reanudación,
   cargar partida, coche y pantalla completa; queda solo la cutscene como pendiente sin bloquear.
   La **Fase 2** del catálogo **cerró en partida el 2026-12-04** (§6.14, log
   `gtasdk-2026-12-04_113654.log`, demo 0.8.1 con **E**/**A**/**W**); después la demo se redujo
   a la 0.9.0 (ejemplo mínimo **F9**/**U**).
2. **Tour de catálogo cerrado** (§6.7): `MapObject`, `Pickup`, `Stats`, `Hud`, `Fx`, `Camera` y
   `Audio` marcados `Verified` tras el log y la confirmación visual.
3. **Catálogo con estado** (§6.17): `spec/verified.json` + `typed.commands` en `coverage.json`
   con `Generated`/`Ported`/`Verified`, validado por `--check` y `--self-test`. Hecho y ampliado en
   partida el 2026-12-05 (`gtasdk-2026-12-05_133726.log`): 90 comandos con log.
4. **Documentación de comandos** (`docs/comandos-vc.md`) generada desde el mismo catálogo, con
   `Estado` por opcode y `Verified` por clase. Hecho en §6.17.
5. **Smoke por familia** (§6.17): `CheckFamilies` crea/lee/modifica/borra Ped, Car, MapObject,
   Blip, Sphere, Pickup, ScriptFire, Text, Hud y Clock dentro de un `MissionScope`. **Cerrado en
   partida el 2026-12-05** (`gtasdk-2026-12-05_133726.log`, 7 entidades y 0 modelos, sin AV) y sus
   candidatos están en `verified.json`. Sigue pendiente la comprobación de pools antes/después de
   cargar dos veces la misma partida.
6. **Borde 3D opcional de territorios:** el radar/mapa ya está en `TerritoryVisual`; queda
   recuperar del histórico `VCTerritory` los `C3dMarkers` de las esquinas como extra de
   presentación, sin meterlo en la clase de lógica.
7. **AV preexistente al cerrar con el smoke** (§5.31): los vehículos de `GTABridge.Smoke` se sacan
   del mundo pero dejan su slot en la pool y el cierre revienta en `gta-vc.exe` (`0x006657E8`). Es
   anterior a la Fase 3; aislarlo (liberar del todo los vehículos del smoke antes de salir) y
   dejarlo sin AV.

La Fase 1 ya no se bloquea por la Fase 0: el puente y el lote núcleo están validados. Lo que no
se puede saltar es la validación de cada opcode nuevo antes de marcarlo `Verified`.

---

## 8. Decisiones tomadas (registro)

| Fecha | Decisión | Motivo |
|---|---|---|
| 2026-12 | `Char` → `Ped`, `Object` → `MapObject`, `Path` → `Roads`, `Stat` → `Stats` | Colisión con la BCL; el patrón `Clase.Create` se conserva |
| 2026-12 | Handles `readonly struct` con `.Raw` | Amigables por defecto, escape hatch al motor |
| 2026-12 | `_bound` en todos los handles | Un `default` no puede parecer válido |
| 2026-12 | Streaming explícito; `Create` no carga | Enseña el dominio y evita `null` silenciosos |
| 2026-12 | `Streaming.LoadModel` bombea la cola y tiene timeout | El juego no carga solo las peticiones SCM; sin `Pump` el script se cuelga |
| 2026-12 | El puente devuelve `LocalVars`, no un diff | Las salidas `float` y los valores repetidos dejan de perderse |
| 2026-12 | `Script : VCPlugin, IPlugin` | El loader lo descubre sin tocar `GTABridgeLoader/` |
| 2026-12 | `yield return null` = 1 frame | Equivale a `wait 0` de Sanny/CLEO |
| 2026-12 | Parar con `Dispose`; reiniciar/salir sin `Dispose` | Los `finally` limpian una parada normal, pero no se ejecutan opcodes durante la reinicialización o el cierre |
| 2026-12 | Grados en la API de tarea | Igual que Sanny; radianes solo en L0 |
| 2026-12 | `Ped.Create` por `CREATE_CHAR` | Es el camino del juego y devuelve handle SCM |
| 2026-12 | `Car.Create` por `CVehicle.Create` + `CWorld.Add` | Evita el bug de `CREATE_CAR` con `plane` |
| 2026-12 | `Blip.Exists` con frame de gracia | El juego marca `m_bInUse` en el frame siguiente |
| 2026-12 | `VCTerritory` sale del build; la mecánica pasa a `Territory` | El usuario quiere una clase reutilizable, no otro mod |
| 2026-12 | `Territory` (lógica) + `TerritoryVisual` (radar/mapa) | La lógica se prueba sin juego; el render se suscribe solo cuando hay áreas visibles |
| 2026-12 | `Blip.Handle` (completo) separado de `Blip.Index` (slot) | El juego empaqueta contador y slot; `ClearBlip`/`ChangeBlip*` quieren el handle |
| 2026-12 | Catálogo a mano, firmas contrastadas con `vc.json` | El generador llegará después; primero se valida el contrato |
| 2026-12 | `Sphere`/`Pickup`/`Sound` `Exists` es "creado por esta API" | El juego no expone un "¿sigue existiendo?" para esos handles |
| 2026-12 | `MissionScope` por script vía `ScriptContext` (`[ThreadStatic]`) | Dos scripts pueden tener una misión abierta sin capturar entidades ajenas |
| 2026-12 | `Streaming.LoadModel` registra el modelo en el scope solo si no estaba cargado | La limpieza no descarga recursos que el mod no pidió |
| 2026-12 | `MissionScope` no registra `Garage`/`Gang`/`Zone`/`Restart` | No hay opcode de borrado o son ajustes globales de sesión |
| 2026-12 | `IsAttached` solo lo activa un evento real del juego | Adoptar el hilo en `EnsureGameThread` no puede habilitar lecturas nativas en tests (§5.17) |
| 2026-12 | `MissionScope` borra al cerrar; no imita el «marcar como no necesario» de Sanny | El borrado inmediato es determinista y se ve en el frame siguiente; el despawn natural depende del tráfico y del streaming. **En revisión (PLAN §2.7.2):** se quiere poder elegir `Delete` vs `MarkAsNoLongerNeeded` por entidad para no romper la inmersión |

---

## 9. Limitaciones conocidas

- **El puente usa un script privado**, no una misión. Para limpiar hay `MissionScope` o los
  `Delete`/`Remove` explícitos; el puente no activa el cleanup de misión del juego.
- **Un comando a la vez**, bajo lock. No hay cola asíncrona ni paralelismo; es deliberado.
- **El watchdog no puede matar un bucle síncrono** del usuario. Solo detecta cadenas de
  corrutinas; un `while (true)` sin `yield` congela el juego.
- **No hay hot reload real** de assemblies en .NET Framework. `dev.ps1` recompila y relanza;
  el `.cs` suelto se compila al arrancar.
- **Los handles no sobreviven a un save/load.** `Exists` lo detecta, pero el mod debe volver a
  crearlos.
- **Solo VC 1.0 EN.** Las direcciones son fijas; otro build crashea a propósito.
- **`Text.Print` usa `CMessages`**, no GXT. Para textos con claves del `american.gxt` hará falta
  una API aparte.
- **`Car.Create` usa `PERMANENT_VEHICLE`** (`createdBy = 4`) y `CWorld.Add`; no replica el
  `CREATE_CAR` completo (colores, puertas, misión). Es suficiente para la Fase 0.
- **El catálogo nuevo está mayormente `Implementado`, no `Verified`.** La Fase 0 y el subconjunto
  de Fase 1 que ejercita `VCGameplayDemo` sí están `Verified`; el resto de métodos
  (`MapObject`, `Pickup`, `Stats`, `Audio`, `Fx`, `Camera`, `Hud`...) necesita su propia pasada
  en partida antes de cambiar de estado.
- **`Sphere`, `Pickup` y `Sound` no tienen consulta nativa de existencia.** Su `Exists` solo dice
  "lo creó esta API"; `Pickup` añade `HasBeenCollected` y `ScriptFire` añade `IsExtinguished`.
- **`Territory` dibuja radar y mapa, no borde 3D.** `TerritoryVisual` cubre relleno/borde 2D con
  color y alpha; los `C3dMarkers` de las esquinas y las partículas de captura siguen pendientes.
- **El overlay del mapa no usa el ancla `DrawYouAreHereSprite`.** Se apoya en la transformación
  calibrada de `InitFrontEndMap`; si apareciera un desfase de pocos píxeles, el ancla es la
  corrección opcional.
- **`Player` es el jugador 0.** No hay multijugador ni selección de jugador en la API de tarea.
- **`World` no expone gravedad** porque VC no tiene un opcode de gravedad; usa `CPhysical` si de
  verdad hace falta. `World` cubre tiempo, clima, densidad, suelo, línea de visión y área.
- **Las firmas de opcodes se contrastaron con Sanny Builder VC, pero no se copia su JSON.**
  Si una firma no está clara, el método no se implementa.

---

## 10. Plantilla para nuevas entradas

Copia esto al añadir una pieza o resolver un fallo:

```markdown
### Fecha — Título corto

- **Síntoma:** qué se vio (log, AV, comportamiento).
- **Causa:** por qué pasaba.
- **Solución:** qué se cambió (archivo y firma).
- **Prueba:** build/tests y, si aplica, pasos en partida.
- **Regla:** qué debe recordar el siguiente agente.
```

Y actualiza la tabla de §2 y, si cambia el contrato, el [`PLAN.md`](../PLAN.md).

---

## 11. Catálogo actual (resumen)

La referencia completa y navegable se regenera con `node docs/web/tools/gen-api.js` y queda en
`docs/web/api.json` / `docs/web/content/api-data.js`. Este resumen sirve para ver de un vistazo
qué hay y qué falta; no sustituye a las firmas.

### `Ped`

- **Handle/estado:** `Raw`, `Handle`, `Exists`, `Model`, `IsAlive`, `IsDead`, `Health`, `Armour`,
  `Position`, `Heading`, `Velocity`, `Speed`, `CurrentCar`, `CurrentWeapon`.
- **Ubicación/estado:** `IsInCar`, `IsOnFoot`, `IsSittingInAnyCar`, `IsInWater`, `IsShooting`,
  `IsMale`, `IsDucking`, `IsStopped`, `IsOnScreen`, `IsInBoat`, `IsInHeli`, `IsInPlane`,
  `IsInFlyingVehicle`, `IsInPoliceVehicle`, `IsInCarWith`, `HasObjectivePassed`.
- **Salud/armas:** `SetHealth`, `AddHealth`, `SetArmour`, `AddArmour`, `GiveWeapon`,
  `AddAmmo`, `SetAmmo` (vía `AddAmmo`), `SetCurrentWeapon`, `RemoveWeapon`,
  `RemoveAllWeapons`, `GetWeapon`, `SetAccuracy`.
- **Flags:** `SetInvincible`, `SetProofs`, `Freeze`, `SetVisible`, `SetBleeding`, `SetCrouch`,
  `SetRunning`, `SetStayInSamePlace`, `SetNeverTargeted`, `SetOnlyDamagedByPlayer`,
  `SetCanBeShotInVehicle`, `SetDrownsInWater`, `SetCantBeDraggedOut`,
  `SetStayInCarWhenJacked`, `SetMoney`, `SetThreatSearch`, `ClearThreatSearch`.
- **Física/adjuntos (E7):** `ApplyForce`, `ApplyImpulse`, `ApplyTurnForce`, `ApplyTurnImpulse`,
  `TurnSpeed`, `AttachTo`, `Detach`, `IsAttached`.
- **Tareas:** `GoTo`, `RunTo`, `SprintTo`, `WalkTo`, `Kill`, `KillPlayer`, `Flee`,
  `GuardSpot`, `WaitOnFoot`, `WaitInCar`, `Idle`, `Wander`, `ClearObjective`,
  `ClearWaitState`, `ClearFollowPath` (`0549`, generado), `EnterCarAsDriver`,
  `EnterCarAsPassenger`, `LeaveCar`, `LeaveAnyCar`, `DestroyCar`, `DestroyObject`,
  `AimGunAt`, `LookAt`, `LookAtPlayer`, `StopLooking`, `TurnToFace`, `WarpIntoCar`,
  `WarpIntoCarAsPassenger`, `WarpFromCarTo`, `SetLeader`, `SetAsPlayerFriend`.
- **Ciclo:** `Create`, `FromHandle`, `From`, `Delete`, `MarkAsNoLongerNeeded`.

### `Car`

- **Handle/estado:** `Raw`, `Handle`, `Exists`, `Model`, `Health`, `IsDead`, `Position`,
  `Heading`, `Velocity`, `Forward`, `Speed`, `PrimaryColor`, `SecondaryColor`, `Driver`,
  `Passenger`, `PassengerCount`, `MaxPassengers`, `IsEmpty`.
- **Condiciones:** `IsOnFire`, `IsInWater`, `IsUpsideDown`, `IsUpright`, `IsStopped`,
  `IsInAir`, `IsOnScreen`, `IsSeatFree`.
- **Daños/flags:** `SetHealth`, `SetProofs`, `LockDoors`, `UnlockDoors`,
  `SetCanBeDamaged`, `SetVisible`, `Freeze`, `SetHeavy`, `SetStrong`, `SetWatertight`,
  `SetOnlyDamagedByPlayer`, `SetCanBurstTyres`, `SetTaxiLights`, `SetSiren`.
- **Colores/estado:** `SetColors`, `Explode`, `PopBoot`, `CloseDoors`, `BurstTyre`,
  `SetForwardSpeed`, `SetCruiseSpeed`, `SetDrivingStyle`, `SetMission`, `GotoCoordinates`,
  `GotoCoordinatesAccurate`, `WanderRandomly`, `SetIdle`, `TurnToFace`, `SetTempAction`,
  `SetTraction`, `SetRandomRouteSeed`, `AddBlip`.
- **Física (E7):** `ApplyForce`, `ApplyImpulse`, `ApplyTurnForce`, `ApplyTurnImpulse`,
  `TurnSpeed`.
- **Ciclo:** `Create`, `FromHandle`, `From`, `Delete`, `MarkAsNoLongerNeeded`, `WarpPedIn`.

### `Player`

- `Local`, `From`, `Index`, `Exists`, `Ped`, `Position`, `Heading`, `Health`, `Armour`,
  `MaxHealth`, `MaxArmour`, `Money`, `WantedLevel`, `IsPlaying`, `IsDead`, `CurrentCar`,
  `InCar`, `IsOnFoot`, `SkinName`.
- `SetSkin`, `AddMoney`, `SetWantedLevel`, `ClearWantedLevel`, `AlterWantedLevel`,
  `SetMaxWantedLevel`, `IncreaseMaxHealth` (`055E`), `IncreaseMaxArmor` (`055F`),
  `GiveWeapon`, `SetAmmo`, `SetCurrentWeapon`, `RemoveAllWeapons`,
  `SetControl`, `SetInvincible`, `SetVisible`, `SetNeverGetsTired`, `SetFastReload`,
  `SetCanDoDriveBy`, `SetAutoAim`, `SetFireProof`, `AddArmour`, `WarpIntoCar`,
  `WarpFromCarTo`, `SetPosition`, `SetHeading`.

### `MapObject`

`Create`, `FromHandle`, `From`, `Exists`, `Raw`, `Handle`, `Position`, `Heading`,
`IsInWater`, `IsOnScreen`, `HasBeenDamaged`, `HasCollided`, `SetPosition`, `SetRotation`,
`SetVelocity`, `AddVelocity`, `SetCollision`, `SetDynamic`, `Freeze`, `SetDrawLast`,
`AddBlip`, `MarkAsNoLongerNeeded`, `Delete`; física (E7): `Velocity`, `TurnSpeed`,
`ApplyForce`, `ApplyImpulse`, `ApplyTurnForce`, `ApplyTurnImpulse`.

### `Blip` / `BlipColor` / `BlipDisplay`

`AddForCoord`, `AddShortRangeForCoord`, `AddForPed`, `AddForCar`, `AddForObject`,
`AddForPickup`, `AddForContactPoint`, `Handle` (handle empaquetado del juego), `Index` (slot del
`ms_RadarTrace`), `Exists`, `Position`, `Color`, `Scale`, `Display`, `Bright`, `ShortRange`,
`Remove`, `SetColor`, `SetDisplay`.

### `Sphere` / `Pickup` / `ScriptFire` / `Sound`

- `Sphere.Create`, `Exists`, `Remove`.
- `Pickup.Create`, `CreateWeapon`, `CreateMoney`, `Create`/`FromHandle`, `Exists`,
  `HasBeenCollected`, `AddBlip`, `Remove`; `PickupType`.
- `World.CreateFire` → `ScriptFire` con `Exists`, `IsExtinguished`, `Remove`.
- `Audio.PlayLoop` → `Sound` con `Exists`, `Stop`; `Audio.PlaySfx`, `PlayMissionPassedTune`,
  `SetRadioChannel`, `PoliceRadio`.

### `World` / `Clock` / `Camera`

- `World`: `GameTimeMs`, `SetTimeScale`, `SetCarDensity`, `SetPedDensity`, `SetWeather`,
  `SetWeatherNow`, `ReleaseWeather`, `GroundZ`, `HasLineOfSight`, `Explosion`,
  `ExplosionNoSound`, `CreateFire`, `RemoveAllFires`, `ClearArea`, `ClearCars`, `ClearPeds`,
  `DrawSphere`, `IsAreaOccupied`, `RandomCar`; `FindPath` (E7, peatón o coche).
- `Clock`: `Hours`, `Minutes`, `GameTimeMs`, `Set`, `Store`, `Restore`, `MinutesUntil`,
  `IsBetween`, `SetTimeScale`.
- `Camera`: `Restore`, `RestoreJumpCut`, `BehindPlayer`, `InFrontOfPlayer`, `SetZoom`,
  `Shake`, `Fade`, `SetFadeColour`, `IsFading`, `IsPointOnScreen`, `PointAt` (punto, ped,
  coche, jugador), `SetFixedPosition`, `SetNearClip`, `SetWidescreen`, `Position`, `Mode`,
  `Target`, `FieldOfView`/`ResetFieldOfView`, `AimPoint`/`ResetAimPoint`, `AimTarget`,
  `GetAimRay`, `GetScreenRect`/`ScreenRect`, `SetWeaponMode`/`ClearWeaponMode`, `IsWeaponMode`,
  `IsFirstPersonWeaponMode`.
- `SaveGame`: `Title`, `SetSlotTitle(slot, title)`, `SlotTitle`, `TryGetSlotTitle`,
  `GetSlotPath`, `SlotCount`, `MaxTitleLength`; ranuras 0..7, títulos de 1..22 caracteres,
  descripción UTF-16LE de 0x30 bytes con checksum aditivo y `PopulateSlotInfo` refrescado.

### `Text` / `Hud` / `Stats` / `Audio` / `Fx`

- `Text`: `Print`, `PrintBig`, `PrintNow`, `PrintSoon`, `PrintWithNumber`,
  `PrintBigWithNumber`, `PrintHelp`, `PrintHelpForever`, `Clear`, `ClearHelp`, `ClearSmall`,
  `ClearThis`, `MeasureWidth`/`Measure`.
- `Hud`: `SetRadarVisible`, `ShowTimer`, `HideTimer`, `ShowCounter`, `HideCounter`,
  `FreezeTimer`, `Flash`, `ShowHelp`, `ClearHelp`, `IsHelpMessageDisplayed`,
  `SetZoneName`/`ClearZoneName`/`ZoneName`, `SetVehicleName`/`ClearVehicleName`/`VehicleName`,
  `GetRidOfAllHudMessages`.
- `Stats`: contadores persistentes (`PeopleKilledByPlayer`, `CarsExploded`, `MissionsPassed`,
  `TimesDied`, `ProgressMade`, `Percentage`, ...), `AddProgress`, `SetProgressTotal`,
  `SetTotalMissions`, `SetUniqueJumpsTotal`.
- `Audio`: `PlaySfx`, `PlayLoop`, `PlayMissionPassedTune`, `SetRadioChannel`, `PoliceRadio`;
  E7: `SetEffectsMasterVolume`, `SetMusicMasterVolume`, `SetEffectsFadeVolume`,
  `SetMusicFadeVolume`, `SetRadioInCar`, `PlayFrontEndTrack`, `StopFrontEndTrack`,
  `IsMp3RadioAvailable`.
- `Fx`: `Explosion`, `ExplosionNoSound`, `Corona`, `BigGunFlash`, `Particle`,
  `RemoveParticles`.

### `Territory` / `TerritoryManager`

- `Territory`: `CreateAround`, `FromZoneAt`, `TryFromZoneAt`, `Name`, bounds, `Center`,
  `Width`, `Height`, `Area`, `Owner`, `CaptureProgress`, `CaptureSeconds`, `DecayFactor`,
  `RequireEntry`, `FillColor`, `EdgeColor`, `AutoColors`, `DrawBorder`, `BorderThickness`,
  `OverlayVisible`, `ShowOverlay`, `HideOverlay`, `Contains`, `Update`, `Reset`, `GiveToPlayer`,
  `GiveToEnemy`, `ShowBlip`, `UpdateBlip`, `HideBlip`, `Captured`, `HasBlip`, `Dispose`; enums
  `TerritoryOwner`, `TerritoryUpdate`.
- `TerritoryManager`: `All`, `Add`, `AddAround`, `AddZoneAt`, `Remove`, `At`, `PlayerOwned`,
  `EnemyOwned`, `ShowBlips`, `HideBlips`, `Update`, `Captured`, `Dispose`.

### `MissionScope` / `ScriptContext`

- `MissionScope.Begin(name)`, `Current`, `Name`, `IsActive`, `EntityCount`, `ModelCount`,
  `OnCleanup`, `Cleanup`, `Dispose`; `ScriptContext` es interno.
- Registro automático desde `Ped.Create`, `Car.Create`, `MapObject.Create`, `Blip.*`,
  `Sphere.Create`, `Pickup.Create*`, `World.CreateFire` y `Streaming.LoadModel`.

### `Roads` / `Zone`

- `Roads`: `SwitchOn`, `SwitchOff`, `SwitchPedOn`, `SwitchPedOff`, `GetClosestCarNode`,
  `GetClosestPedNode`, `GetClosestCarNodeWithHeading`, `GetNthClosestCarNode`,
  `GetClosestStraightRoad`; valores `RoadNode` (posición, rumbo en grados) y `StraightRoad`.
- `Zone`: `At`, `NameAt`, `LevelAt`, `IsPlayerIn`, `IsPedIn`, `GetRandomChar`, `SetCarInfo`,
  `SetPedInfo`, `SetCivilianCarInfo`, `SetGroup`; E7: `AudioZoneAt`, `AudioZoneNameAt`,
  `AudioZoneIndexAt`, `AudioZoneByIndex`, `AudioZoneCount`; `DayOrNight`, `ZoneInfo`,
  `ZoneAudioInfo`.

### `Gang` / `Garage` / `Restart` / `Phone` / `Txd`

- `Gang`: `GangId`, `SetPedModels`, `SetCarModel`, `SetWeapons`, `SetAttackPlayerWithCops`,
  `GetCarModelId`, `GetPedModelIds`, `GetWeaponIds`.
- `Garage`: `GarageType`, `Garage.Create`, `FromHandle`, `Exists`, `SetTargetCarForMission`,
  `IsCarInMission`, `ChangeType`, `HasResprayHappened`, `Open`, `Close`, `IsOpen`, `IsClosed`,
  `SetRotatingDoor`, `HasSlotBeenFilled`, `NoSpecialCamera`, `SetMaximumNumberOfCars`.
- `Restart`: `AddHospital`, `AddPolice`, `OverrideNext`, `CancelOverride`.
- `Phone`: `Grab`, `FromHandle`, `Exists`, `TurnOn`, `TurnOff`.
- `Txd`: `LoadDictionary`, `LoadSprite`, `Remove`.

### `Rc` / `Heli` / `Boat` / `Plane` / `Tank`

- `Rc`: `GiveCar`, `GiveModel`, `GetCar`, `BlowUpBuggy`, `RemoveBuggy`, `SetDetonate`,
  `SetDetonateOnContact`.
- `Heli`: `GotoCoords`, `SetOrientation`, `ClearOrientation`, `SetStabiliser`, `FireHunterGun`,
  `MakeComeCrashingDown`.
- `Boat`: `Goto`, `Stop`, `SetCruiseSpeed`, `Anchor`.
- `Plane`: `GotoCoords`.
- `Tank`: `SetDetonateCars`.

### `Mission`

- `Mission.Finish`, `Mission.Fail`, `Mission.LoadAndLaunch`; la limpieza de entidades es de
  `MissionScope`.

### Generados de la Fase 1

Los escribe `tools/CommandGen` en `GTABridge/Gameplay/Generated/Commands/*.g.cs`; no se editan a
mano y cada uno lleva `[Sanny("OPCODE", 0xNNNN, ClassName = "Clase")]`. Añaden a las clases
curadas lo que aún no existía o no estaba cubierto:

- `Player`: coordenadas, rumbo, arma actual, dinero, `GetWheelieStats` (6 salidas) y las
  condiciones de instancia sin argumentos como propiedades.
- `Car`: lecturas (`GetCoordinates`, `GetModel`, `GetDriver`, `GetColors`, `GetSpeed`, …), acciones
  de puertas/ruedas y `Create(Model, x, y, z)` con guard de streaming y `Track`.
- `Ped`, `MapObject`, `Blip`, `Pickup`, `ScriptFire`, `Sphere`: el resto de comandos de la clase
  Sanny que no cubre el catálogo curado.
- `World`, `Camera`, `Clock`, `Fx`, `Hud`, `Audio`, `Stats`, `Streaming`, `Text`, `Txd`, `Zone`,
  `Gang`, `Garage`, `Mission`, `Phone`, `Restart`, `Pad`: comandos estáticos y de instancia de cada
  familia.
- `GameRules` (clase Sanny `Game`: wanted, policía, coleccionables, riot, idioma), `Roads`
  (`Path`: `AddRoutePoint`/`RemoveRoute`), `TaxiShortcut` (`Shortcut`: pickup/dropoff de la carrera
  de taxi), `StuckCarCheck`, `KillFrenzy`, `CarGenerator` (handle nuevo con
  `Handle`/`Exists`/`FromHandle`/`Ensure`).

### Pendiente de fases posteriores

`Cutscene`, `CutsceneObject` y `ObjectPath` (Fase 2), `Math` (macros sobre variables de script),
`Debugger`, `Credits` y `CardDecks` (fuera de alcance, con el motivo en `coverage.json`).
