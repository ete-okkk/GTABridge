# GTASDK.NET — Capa de comandos y scripts (`GTASDK.Gameplay`)

> **Estado:** **Fase 0 cerrada en partida** (ped + M4 + blip + limpieza confirmados). **Fase 1
> cerrada en partida**: catálogo núcleo de `Ped`, `Car`, `Player`, `MapObject`, `Blip`, `Sphere`,
> `Pickup`, `World`, `Clock`, `Camera`, `Text`, `Hud`, `Stats`, `Audio`, `Fx` y `Territory`
> compilado y con el subconjunto de la demo validado (territorio en radar/mapa, captura, coche y
> limpieza); el resto de métodos sigue `Implementado`. **Fase 2 cerrada en partida**:
> `MissionScope`, `Roads`, `Zone` y el lote **B** (`Gang`, `Garage`, `Restart`, `Phone`, `Txd`)
> están `Verified`; los vehículos especiales (`Rc`/`Heli`/`Boat`/`Plane`/`Tank`) también quedaron
> `Verified` en la pasada **V** de la demo **0.5.3** (2026-12-03), con el barco corregido para usar
> la tabla real de agua.
> La bitácora de implementación, retos y planos vive en
> [`gameplay-implementacion.md`](gameplay-implementacion.md).
> **Ámbito:** GTA Vice City **1.0 EN** (build único, direcciones fijas).
> **Runtime:** .NET Framework **4.8 / x86**, C# **7.3**.
> **Objetivo:** que un mod ambicioso (menús, misiones, conversión total) se pueda escribir
> con comandos obvios, sin renunciar al motor.
> **No objetivo:** sustituir los wrappers de plugin-sdk. Se quedan tal cual; esta capa se
> construye **encima** y siempre deja la puerta abierta a ellos.

---

## 0. Resumen ejecutivo

El SDK ya tiene dos formas de API:

1. **Wrappers crudos** (`CVehicle`, `CPed`, `CStreaming`, `Memory`, hooks): potencia total,
   forma de plugin-sdk.
2. **Fachada `Game`** (`Player`, `Input`, `Hud`, `Radar`, `SpawnVehicle`): el día a día seguro.

Falta la tercera forma, la que hace que CLEO/Sanny Builder parezcan fáciles: **comandos con
nombre de tarea y un runtime de script**. Este documento define esa capa.

La decisión central:

> **No se trata de añadir más métodos al wrapper. Se trata de portar la *forma* de Sanny
> Builder: una clase padre y un comando que hace una cosa obvia (`Ped.Create`,
> `Car.Create`, `Camera.Restore`, `Sphere.Create`, `Player.GiveWeapon`,
> `Streaming.RequestModel`), más un runtime con `wait`.**

Dos piezas, no una:

| Pieza | Qué resuelve | Ejemplo |
|---|---|---|
| **Runtime de script** | El `wait` de CLEO, el ciclo de vida, la concurrencia, el watchdog | `yield return Wait.Seconds(1);` |
| **Catálogo de comandos tipado** | El "port" de Sanny: clases, nombres, firmas, condiciones | `var ped = Ped.Create("male01", pos);` |

Y una regla editorial:

> **Damos planos y herramientas, no la casa.** No habrá `Menu.Item` ni una clase base
> `Mission` que lo haga todo. Habrá primitivas (`Hud.DrawRect`, `Text.Print`, `Pad`,
> `Blip`, `MissionScope`) y **recetas** que enseñan a combinarlas. Un menú es un patrón,
> no un componente del SDK.

### Números reales de VC 1.0 EN

Contados sobre la librería pública de Sanny Builder para VC (`vc.json`, 1.689 entradas):

| Categoría | Cantidad | Decisión |
|---|---:|---|
| Comandos nativos de VC | **1.436** | Base del port |
| Nativos con clase (`Car`, `Char`, `Player`, …) | **828** | Objetivo real |
| Nativos sin clase (SCM: `GOTO`, variables, comparaciones, math) | **608** | **No se portan**: C# ya los tiene |
| Condiciones nativas | **279** | Se convierten en `bool` |
| Extensiones CLEO | **128** | **No se portan**: requieren CLEO |
| Otras extensiones (audio, bitwise, clipboard, file, imgui, ini, memory) | **125** | **No se portan**: .NET o fuera de alcance |

El port realista no es de 1.689 comandos: es de **~800 comandos con clase**, de los que la
primera versión cubre **~300**. El resto se añade por fases y cada uno lleva estado
`Ported` / `Verified` / `Unsafe` / `NotPorted`.

---

## 1. Por qué el wrapper actual no basta

El problema no es la cobertura. Es la **forma**:

| | plugin-sdk / GTASDK crudo | Sanny Builder / CLEO | Lo que queremos |
|---|---|---|---|
| Unidad | función del motor | comando con nombre de tarea | comando con nombre de tarea |
| Estado | lo llevas tú (punteros, índices) | el runtime lo lleva | handles seguros + runtime |
| Flujo | eventos (`GameTicking += …`) | lineal con `wait` | corrutinas con `Wait` |
| Entidades | `CPed` sobre una dirección | `Char` (handle) | `Ped` (handle) |
| Errores | AV nativa si el puntero es viejo | el runtime protege | validación + error claro |
| Distribución | proyecto + build + deploy | un `.cs`/`.js` | `.cs` suelto o plantilla |

Un ejemplo concreto. Un script de Sanny Builder:

```text
009A: 1@ = create_char 4 105 1.0 2.0 3.0
01B2: give_weapon 1@ 22 500
018A: 2@ = add_blip_for_coord 1.0 2.0 3.0
00BB: print "Hola" 5000 1
```

El mismo script con la capa propuesta:

```csharp
var ped = Ped.Create("male01", new CVector(1f, 2f, 3f));
ped.GiveWeapon(WeaponType.M4, 500);
var blip = Blip.AddForCoord(ped.Position);
Text.Print("Hola", 5000);
```

Y el mismo con los wrappers actuales: resolver el modelo, pedir streaming, esperar,
crear el `CPed` por la función correcta, añadirlo al mundo, poner el arma, calcular el
blip, formatear el texto… 40 líneas y conocimiento de motor. Las tres formas siguen
existiendo; la diferencia es cuál es la puerta de entrada.

---

## 2. Principios de diseño

1. **Un comando = una acción obvia.** El nombre dice lo que hace y la firma dice lo que
   necesita. `Camera.Restore()` restaura la cámara; no hay que leer 80 líneas de wrapper.
2. **Se conserva el patrón de Sanny: `Clase.Create`.** `Ped.Create`, `Car.Create`,
   `MapObject.Create`, `Sphere.Create`, `Blip.AddForCoord`, `Pickup.Create`.
3. **Los nombres de miembro se conservan.** `Create`, `Delete`, `IsDead`,
   `GiveWeapon`, `Restore`, `RequestModel`, `HasModelLoaded`. Un script de Sanny se
   traduce casi línea a línea.
4. **No se esconde el dominio.** `Streaming.RequestModel` sigue siendo explícito. `Ped.Create`
   **no** carga el modelo por ti: lo comprueba y, si falta, lanza un error que dice
   exactamente qué llamar. Se cambia el crash por una corrección, no por magia.
5. **Handles, no `IntPtr`.** El modder ve `Ped`, `Car`, `Blip`, `Model`; el puntero vive
   dentro. Si la entidad murió o se cargó otra partida, `Exists` es `false` y el método
   falla con un mensaje claro en vez de reventar.
6. **Falla fuerte, no revientes.** Nada de `null` silencioso que explota tres líneas
   después. `Create` lanza `GameplayException` con el remedio; el runtime de script la
   captura, la loguea con `[Id]` y mata solo esa corrutina.
7. **Primitivas, no frameworks.** `Menu` y `Mission` no son clases del SDK. Son recetas
   sobre `Hud`, `Text`, `Pad`, `Camera`, `Blip`, `MissionScope`. El modder compone.
8. **El wrapper crudo está a un paso.** Todo handle expone `.Raw` (`CPed`, `CVehicle`,
   `CObject`). `Game`, `Memory` y los hooks siguen disponibles. Esta capa no encierra nada.
9. **El catálogo se genera, no se teclea.** 800 métodos a mano se desincronizan el primer
   día. Un spec JSON + un generador producen el C# y la documentación; la CI comprueba que
   están al día.
10. **Todo en el hilo del juego.** Comandos, corrutinas y callbacks. Sin hilos propios, sin
    `Task`, sin `async` que salga del frame. El scheduler lo garantiza.
11. **Aditivo y C# 7.3.** No se toca ninguna firma existente. Un plugin viejo sigue
    cargando igual. La capa nueva vive en `GTASDK.Gameplay` y se puede ignorar.

---

## 3. Arquitectura

```text
┌──────────────────────────────────────────────────────────────────────┐
│  L3  Recetas y documentación                                         │
│      "Menú en 40 líneas", "misión con 2 objetivos", "ped con arma"   │
├──────────────────────────────────────────────────────────────────────┤
│  L2  GTASDK.Gameplay  (NUEVA, este documento)                        │
│                                                                      │
│      Runtime:   Script · Wait · Coroutine · Scheduler                │
│      Comandos:  Ped · Car · MapObject · Player · Camera · Blip ·     │
│                 Sphere · Pickup · Streaming · World · Text · Hud ·   │
│                 Pad · Clock · Weather · Fx · Stats · Mission · …     │
│      Seguridad: Model · handles · MissionScope · GameplayException   │
├──────────────────────────────────────────────────────────────────────┤
│  L1  Fachada Game (ya existe)                                        │
│      Player · Input · Hud · World · Radar · SpawnVehicle             │
├──────────────────────────────────────────────────────────────────────┤
│  L0  Wrappers crudos (ya existen)                                    │
│      CVehicle · CPed · CStreaming · CRadar · Memory · hooks ·        │
│      Scripting · CRunningScript                                      │
└──────────────────────────────────────────────────────────────────────┘
```

Reglas de dependencia:

- **L2 llama a L1/L0; nunca al revés.**
- **L2 no duplica lógica nativa.** Si el wrapper ya lo hace bien, el comando lo llama.
- **L0/L1 no cambian de firma.** Solo se añaden miembros `partial` a `Game` cuando el
  comando de Sanny se llama `Game.*` (p. ej. `Game.ActivateSaveMenu`).
- **Un solo namespace nuevo:** `GTASDK.Gameplay`. Nada de tipos nuevos en `GTASDK` salvo
  la extensión de `Game`.

---

## 4. El catálogo de comandos: el port de Sanny

### 4.1 Forma de la API

Hay dos clases de tipos:

| Tipo | Ejemplo | Por qué |
|---|---|---|
| **Handle** (`readonly struct`) | `Ped`, `Car`, `MapObject`, `Blip`, `Sphere`, `Pickup`, `Garage` | Representa una entidad; tiene estado, `Exists` y `.Raw`. |
| **Estático** (`static class`) | `Player`, `Camera`, `Streaming`, `World`, `Text`, `Hud`, `Pad`, `Clock`, `Weather`, `Stats`, `Mission`, `Fx`, `Audio` | No representa una entidad; son comandos del sistema. |

Patrones de firma:

| Comando Sanny | Firma C# |
|---|---|
| constructor (`is_constructor`) | `static Ped Create(Model model, CVector position, float heading = 0f)` |
| acción estática | `static void Camera.Restore()` |
| acción de instancia | `void ped.GiveWeapon(WeaponType weapon, int ammo)` |
| getter de 0 args | propiedad: `ped.Health`, `car.Speed`, `ped.Position` |
| getter con args | método: `car.GetOffsetInWorldCoords(CVector offset)` |
| getter de varios valores | struct/tupla: `CVector car.GetCoordinates()` |
| condición (`is_condition`) | `bool`: `ped.IsDead`, `car.IsInWater`, `player.IsInAnyCar` |
| salida + condición | método con `out` o un struct con `bool` + valores |

Los enums se reutilizan del SDK (`eWeaponType`, `eBlipColour`, `PedType`, `Weather`).
Donde el nombre crudo es feo (`WEAPONTYPE_M4`, `BLIP_COLOUR_RED`), `Gameplay` ofrece
alias legibles (`WeaponType.M4`, `BlipColor.Red`) generados desde el enum existente; no se
duplica el valor.

La regla es: **lo que en Sanny es una condición, en C# es un `bool`**. Eso elimina la
mitad del ruido mental de los opcodes.

Ejemplos que cubren el 80 % de un mod ambicioso:

```csharp
// Entidades
var ped   = Ped.Create("male01", new CVector(10f, 20f, 30f));
var car   = Car.Create("infernus", new CVector(10f, 20f, 30f), 90f);
var obj   = MapObject.Create("crate", new CVector(10f, 20f, 30f));
var blip  = Blip.AddForCoord(car.Position, BlipColor.Red);
var ball  = Sphere.Create(car.Position, 3f);
var pickup = Pickup.Create(PickupType.Health, car.Position);

// Jugador
Player.GiveWeapon(WeaponType.M4, 500);
Player.Money += 1000;
Player.Health = 100f;
Player.WantedLevel = 0;

// Cámara
Camera.Restore();
Camera.Shake(30);
Camera.SetBehindPlayer();

// Streaming (explícito, como en Sanny)
yield return Streaming.LoadModel("male01");   // pide + bombea la cola + espera
```

### 4.2 Nombres y colisiones con .NET

El port conserva el **patrón** y el **nombre del miembro**. Cambia el nombre del tipo solo
cuando chocaría con la BCL de C#, porque un `Object` o un `Char` propios hacen más daño que
un nombre ligeramente distinto:

| Sanny | GTASDK.Gameplay | Motivo |
|---|---|---|
| `Char` | **`Ped`** | `Char` es `System.Char`; `CPed` ya es el nombre del SDK. El patrón `Ped.Create` se mantiene. |
| `Object` | **`MapObject`** | `Object` es `System.Object`. |
| `Path` | **`Roads`** | `Path` es `System.IO.Path`. |
| `Game` | **`GTASDK.Game`** (partial) | Ya existe y es el punto de entrada; se le añaden los comandos de Sanny. |
| `Weather` | **`World.SetWeather` / `World.GetWeather`** | `Weather` ya es un `enum` del SDK; no se puede tener una clase con ese nombre. |
| `Stat` | **`Stats`** | Legibilidad y evitar el singular de un bloque de estadísticas. |
| `Math` | — | C# tiene `Math`; no se porta. |
| `File`, `Fs`, `IniFile`, `Clipboard`, `Memory`, `MemoryLibrary`, `DynamicLibrary`, `ImGui`, `Debugger` | — | .NET, `Settings` o el overlay ya lo cubren; fuera de alcance. |
| `Heli`, `Boat`, `Plane`, `Tank` | `Heli.*`, `Boat.*`, `Plane.*`, `Tank.*` (estáticos sobre `Car`) | En VC el handle es el mismo `CVehicle`; no hace falta un tipo por subtipo. |

Todo lo demás conserva el nombre: `Car`, `Player`, `Camera`, `Blip`, `Sphere`, `Pickup`,
`Streaming`, `World`, `Text`, `Hud`, `Pad`, `Clock`, `Fx`, `Audio`, `Mission`, `Restart`,
`Gang`, `Phone`, `Txd`, `Garage`, `Zone`, `Roads`, `Rc`, `Cutscene`, `CarGenerator`,
`ScriptFire`.

### 4.3 Handles y `Model`

```csharp
namespace GTASDK.Gameplay
{
    public readonly struct Ped : IEquatable<Ped>
    {
        public readonly CPed Raw;          // escape hatch: el wrapper de siempre

        public bool Exists { get; }        // valida puntero y pool
        public CVector Position { get; set; }
        public float Health { get; set; }
        public bool IsDead { get; }
        public Car CurrentCar { get; }

        public static Ped Create(Model model, CVector position);
        public static Ped Player { get; }
        public static Ped From(CPed raw);

        public void GiveWeapon(WeaponType weapon, int ammo);
        public void Delete();
        public void MarkAsNoLongerNeeded();

        public static implicit operator CPed(Ped ped) => ped.Raw;
        public static implicit operator Ped(CPed raw) => From(raw);
    }
}
```

```csharp
public readonly struct Model : IEquatable<Model>
{
    public readonly int Id;
    public string Name { get; }
    public bool IsLoaded => Streaming.HasModelLoaded(this);

    public static Model FromName(string name);   // resuelve contra el .ide
    public static implicit operator Model(string name);
    public static implicit operator Model(int id);
}
```

`Ped.Create` tiene dos formas: `Create(Model, CVector)` infiere el `PedType` del modelo
(el caso común) y `Create(PedType, Model, CVector)` es el equivalente literal de
`CREATE_CHAR`, para cuando el script necesita un tipo concreto (policía, gang, especial).

Consecuencias:

- El modder nunca escribe `IntPtr`, `BaseAddress` ni `new CPed(...)`.
- `ped.Raw` sigue existiendo para el que quiera el motor.
- Un handle viejo **no crashea**: `Exists` es `false`; los métodos lanzan
  `GameplayException("El ped ya no existe; se borró o se cargó otra partida.")`.
- `Model` acepta `"infernus"` o `411`; el nombre se resuelve por `CModelInfo`, nada
  hardcodeado.

### 4.4 Streaming: lo que no se esconde

Esta es la regla más importante del documento, y es exactamente la de Sanny Builder:

```csharp
// 1a) Fuera de un Script: pedir, procesar la cola y comprobar
Streaming.RequestModel("male01");
Streaming.Pump();                    // LOAD_ALL_MODELS_NOW (0x038B)

// 1b) Dentro de un Script: el atajo repite petición + bombeo + espera cada frame
yield return Streaming.LoadModel("male01");

// 2) Crear
var ped = Ped.Create("male01", new CVector(10f, 20f, 30f));
```

`Ped.Create` **no** pide el modelo por dentro. Hace tres comprobaciones y lanza un error
con el remedio:

```text
[MiMod] Ped.Create: el modelo 'male01' no está cargado.
        Dentro de un Script: yield return Streaming.LoadModel("male01");
        Fuera: Streaming.RequestModel("male01");
        Streaming.Pump(); y comprueba Streaming.HasModelLoaded("male01").
```

Una petición SCM **no se carga sola**: el juego necesita que se procese la cola. Si solo se
llama a `RequestModel` y se espera, el `Wait` no termina nunca (es la trampa que apareció con
`infernus` en la primera prueba en partida).

Eso es deliberado:

- **No crea devs ignorantes.** El modelo y su carga son parte del dominio de VC; ocultarlos
  produce mods que funcionan "de casualidad" y crashean en una conversión total.
- **No crashea.** La comprobación convierte la AV nativa en un error de C# capturable.
- **Enseña el patrón correcto en el propio mensaje.**

`Streaming.LoadModel("male01")` (un `Wait` que pide, bombea la cola cada frame y espera) es el
atajo recomendado; la documentación enseña primero el explícito para que se entienda qué hace.
`LoadModel` corta con `GameplayException` a los 15 s en vez de dejar el script colgado.

### 4.5 Backends: nativo, opcode y manual

No todos los comandos se implementan igual:

| Backend | Cuándo | Ejemplo | Coste |
|---|---|---|---|
| **Native** | El wrapper ya lo hace y es rápido | `ped.Health`, `car.Position`, `Game.SpawnVehicle` | Nanosegundos; apto para cada frame |
| **Opcode** | Solo existe como comando SCM | `Char.SetObjKillPlayerOnFoot`, `Text.PrintHelp`, `Stat.*` | Microsegundos; para una vez por evento |
| **Manual** | Necesita combinar varios pasos | `Ped.Create`, `Car.Create`, `Text.Print` con formato | Una implementación cuidada |
| **Descartado** | C# o .NET ya lo cubre | `GOTO`, `SET_VAR_INT`, `Math`, `File` | — |

Regla de rendimiento: **las propiedades que se leen cada frame van por nativo**; los
comandos de comportamiento van por opcode. Así un bucle sobre 200 coches no paga 200
`ProcessOneCommand`.

#### Prerrequisito técnico: un puente de opcodes tipado

El `Scripting.Invoke` actual **no basta** para 800 comandos:

- Detecta salidas comparando `ScriptParams` antes/después; es frágil.
- `ReadScriptParams` lee `int` y construye `ScriptParam(int)`, así que **las salidas
  `float` se pierden** (`FloatValue` queda 0).
- No hay una forma declarativa de decir "esta salida es un `CVector`" o "esto es un
  `bool` de condición".

La Fase 0 añade un `ScriptCall` con contrato explícito:

```csharp
var call = ScriptCall.Begin(ScriptCommands.GET_CAR_COORDINATES)
    .In(car.Raw.BaseAddress)
    .OutFloat("x").OutFloat("y").OutFloat("z");

ScriptResult r = call.Execute();       // ProcessOneCommand + leer locales tipadas
var pos = new CVector(r.Float(0), r.Float(1), r.Float(2));
```

Por dentro:

1. Se usa un `CRunningScript` privado persistente (no uno nuevo por llamada).
2. Las salidas se declaran como `LocalVar(i)`; tras `ProcessOneCommand` se leen con
   `CRunningScript.LocalVar(i)` o `LocalVarFloat(i)` según el descriptor.
3. Se devuelve `ConditionResult` + salidas tipadas.
4. Todo bajo lock y en el hilo del juego.

Sin este puente, el catálogo sería una fachada bonita sobre una base frágil. Es la
primera cosa que se implementa y se valida en partida.

### 4.6 Catálogo, generador y estados

El catálogo vive en `tools/CommandGen/spec/*.json`, un fichero por clase:

```json
{
  "class": "Car",
  "target": "Car",
  "entries": [
    {
      "opcode": "00A5",
      "member": "Create",
      "kind": "constructor",
      "inputs": [
        { "name": "model", "type": "model_car" },
        { "name": "position", "type": "coord" }
      ],
      "outputs": [{ "name": "handle", "type": "Car" }],
      "backend": "native",
      "status": "verified",
      "doc": "Crea un coche en la posición indicada. El modelo debe estar cargado.",
      "example": "var car = Car.Create(\"infernus\", pos);"
    }
  ]
}
```

El generador `tools/CommandGen` (net8, fuera del SDK, como `tools/Generator`) emite
`GTASDKNET/Gameplay/Generated/*.cs` y `docs/comandos-vc.md`. La CI ejecuta
`dotnet run --project tools\CommandGen -- --check` y falla si el árbol no está al día.

Estados por comando:

| Estado | Significado |
|---|---|
| `Ported` | Compila y la firma está revisada; aún no se ha probado en partida. |
| `Verified` | Probado en VC 1.0 EN con el smoke; es el único estado que se documenta como estable. |
| `Unsafe` | Puede crashear o depende de estado frágil; se expone solo en L0 o con aviso. |
| `NotPorted` | Existe en Sanny pero no se porta (C#, CLEO, SA, fuera de alcance). |

**Licencia:** la librería de Sanny Builder no declara licencia en su repositorio. No se
copian sus descripciones ni su JSON. El catálogo se escribe a mano a partir de los
números de opcode, los nombres de comando y la verificación contra el binario; los textos
son propios. Si se quiere acelerar, se pide permiso a los mantenedores por escrito.

---

## 5. Runtime de scripts: el `wait` de CLEO

### 5.1 `Script`

```csharp
using GTASDK.Gameplay;

public sealed class MiMod : Script
{
    protected override IEnumerator Main()
    {
        Streaming.RequestModel("male01");
        yield return Wait.Until(() => Streaming.HasModelLoaded("male01"));

        var ped = Ped.Create("male01", new CVector(10f, 20f, 30f));
        ped.GiveWeapon(WeaponType.M4, 500);

        var blip = Blip.AddForCoord(ped.Position);
        Text.Print("Ahí está tu contacto.", 5000);

        yield return Wait.Seconds(3);
        blip.Remove();
    }
}
```

`Script` deriva de `VCPlugin` (para que el loader lo descubra) e implementa `IPlugin`:

```csharp
public abstract class Script : VCPlugin, IPlugin
{
    protected virtual IEnumerator Main() { yield break; }

    protected virtual void OnStart() { }
    protected virtual void OnTick() { }
    protected virtual void OnDraw() { }
    protected virtual void OnShutdown() { }

    public Coroutine Run(IEnumerator routine);
    public void StopAll();
}
```

### 5.2 `Wait`

```csharp
yield return null;                                  // siguiente frame
yield return Wait.Frames(30);                       // 30 frames
yield return Wait.Seconds(1.5f);                    // tiempo de juego
yield return Wait.Until(() => ped.IsDead);          // condición
yield return Wait.While(() => Player.IsInAnyCar);   // mientras se cumpla
yield return Streaming.LoadModel("male01");         // corrutina anidada
```

`Wait` es un `YieldInstruction`: el scheduler lo avanza una vez por frame. No hay hilos,
no hay `Task`, no hay `async` que se salga del frame. C# 7.3 tiene métodos iteradores, que
es justo lo que hace falta.

### 5.3 Ciclo de vida

| Momento | Qué ocurre |
|---|---|
| Carga del plugin | `OnStart` una vez. |
| Primera partida / carga de save | `Main` arranca (una vez por sesión). |
| `RestartGame` (nueva partida o cargar) | Se cancelan las corrutinas (salvo `Persistent`), se limpian blips/marcadores/textos y `Main` vuelve a arrancar. |
| `ExitGame` | `StopAll` + `OnShutdown`. |
| Excepción en una corrutina | Se loguea con `[Id]`, se mata **solo** esa corrutina; el plugin sigue. |

Esto replica lo que hace CLEO: el script vive mientras vive la partida y se reinicia al
cargar. El modder no escribe `if (cargando) return;` en cada comando.

### 5.4 Watchdog: el script no puede congelar el juego

CLEO termina los scripts que pasan **2 segundos sin `wait`**. Copiamos la idea:

- Si una corrutina consume más de **2 s** sin ceder, se loguea y se aborta.
- Si el tick de un plugin pasa de **4 ms**, se loguea `[MiMod] tick lento (12 ms)` una vez.
- Un `while (true)` sin `yield` no cuelga el juego: lo dice el log y muere esa corrutina.

Es la diferencia entre "mi mod no funciona" y "mi mod tiene un bucle sin `wait`".

### 5.5 Scripts rápidos: `.cs` suelto

El loader ya compila `.cs` con Roslyn fuera de proceso. Se promociona como camino CLEO:

1. Copiar `GTASDKLoader.asi` y `GTASDK.NET\` al juego.
2. Soltar `MiMod.cs` en `GTASDK.NET\`.
3. Arrancar.

Sin `.csproj`, sin build, sin deploy. La clase puede ser mínima:

```csharp
using GTASDK.Gameplay;

public sealed class MiMod : Script
{
    protected override IEnumerator Main()
    {
        Text.Print("Hola desde un .cs suelto", 5000);
        yield return null;
    }
}
```

En una fase posterior, un atributo `[Script]` permitirá un método estático sin clase base.
No es necesario para el MVP: `Script` ya son cinco líneas.

---

## 6. Seguridad y ciclo de vida

1. **Hilo del juego.** `Script`, scheduler y comandos comprueban el hilo en Debug y avisan
   una vez en Release si se llaman desde otro. Nada de hilos propios.
2. **Handles validados.** `Exists` comprueba puntero, vtable y pool. Un handle stale lanza
   `GameplayException`, no AV.
3. **Modelos comprobados.** `Ped.Create`, `Car.Create`, `MapObject.Create` verifican
   `CStreaming.HasModelLoaded` y el tipo de modelo; si no, error con el remedio.
4. **Limpieza de misión.** `MissionScope` (opt-in) registra las entidades creadas dentro de
   un `using` y las borra/marca al salir, incluso si la corrutina se cancela. Sin scope, el
   modder usa `Delete`/`MarkAsNoLongerNeeded` explícitos, como en Sanny.
5. **Sin `null` silencioso.** Lo que puede no existir devuelve un handle con `Exists == false`
   o lanza; nunca un `null` que estalla lejos.
6. **Save/load.** Al cargar, los handles viejos quedan inválidos y las corrutinas se
   reinician. El estado del mod se guarda en `Settings` (fichero aparte o junto al plugin),
   no en el savegame de VC.
7. **Fugas.** El smoke mide los pools antes y después de cargar dos veces la misma partida;
   si suben, falla.

`MissionScope` se usa así:

```csharp
using (MissionScope.Begin("Taxi"))
{
    var taxi = Car.Create("taxi", pos);
    ...
}   // borra o marca las entidades de la misión
```

---

## 7. Qué se porta y qué se descarta

### 7.1 Descarte por categoría

| Qué | Cantidad | Decisión | Motivo |
|---|---:|---|---|
| SCM sin clase (`GOTO`, `GOSUB`, variables, comparaciones, `Math`) | 608 | **No** | C# tiene `if`, `while`, variables, métodos y `Math`. Portearlos sería reimplementar el lenguaje. |
| `WAIT` | 1 | **No** como comando | Lo reemplaza `Wait`/corrutinas. |
| `GOTO` / labels / `GOSUB` | — | **No** | Control de flujo de C#. |
| `SET_VAR_*`, `ADD_VAL_*`, comparaciones | — | **No** | Variables y operadores de C#. |
| Extensiones CLEO | 128 | **No** | Requieren CLEO instalado; el SDK no depende de CLEO. |
| `Memory`, `MemoryLibrary`, `DynamicLibrary` | 43 | **No** | `Memory` del SDK y hooks ya lo cubren; es nivel senior. |
| `ImGui` | 87 | **No** | El overlay D3D8/`Hud` cubre el caso; una dependencia de ImGui no compensa. |
| `File`, `Fs`, `IniFile`, `Clipboard` | 29 | **No** | `System.IO`, `Settings`, `Clipboard` de WinForms. |
| `Debugger`, `Shortcut`, `Credits` | 7 | **No / después** | Herramientas de Sanny o cinemáticas; no son gameplay. |
| `Math` | 15 | **No** | `System.Math`. |
| `Text` con 2/3/4/6 números | ~10 | **Colapsar** | Un `Text.Print(format, args)` claro en vez de diez variantes. |
| Variantes `*Old` de blips | 3 | **No** | Obsoletas. |
| SA / mobile / DE / Unreal | — | **No** | Fuera de alcance: VC 1.0 EN. |
| `World` cheats y comandos raros | ~8 | **Después** | Bajo valor o riesgo alto (`SwapNearestBuildingModel`, `AddPornLeafletToRubbish`). |

### 7.2 Prioridad por clase

| Clase | Nativos | v1 | Notas |
|---|---:|---:|---|
| `Char` → `Ped` | 198 | ~60 | Crear, borrar, vida, arma, posición, coche, objetivos básicos, condiciones. |
| `Player` | 132 | ~50 | Vida, dinero, arma, coche, búsqueda, condiciones. |
| `Car` | 89 | ~40 | Crear, borrar, posición, salud, velocidad, colores, puertas, volcar. |
| `Stat` → `Stats` | 36 | ~15 | Las que usa una misión de verdad; el resto después. |
| `World` | 35 | ~20 | Suelo, densidad, limpiar área, clima (movido aquí), zona. |
| `Text` | 33 | ~15 | `Print`, `PrintBig`, `Help`, `Clear`, formato. |
| `Object` → `MapObject` | 33 | — | v2. |
| `Game` | 23 | ~15 | Extensión partial de `GTASDK.Game`. |
| `Camera` | 22 | 22 | Barata y muy visible. |
| `Blip` | 18 | 18 | Barata y muy visible. |
| `Hud` | 16 | ~10 | Timer, contador, sprite, rect. |
| `Streaming` | 16 | 16 | Es la puerta de seguridad. |
| `Audio` | 14 | ~8 | Sonidos de misión y radio. |
| `Garage` | 13 | — | v2. |
| `Path` → `Roads` | 11 | — | v2. |
| `Cutscene` | 11 | — | v3. |
| `Pickup` | 9 | 9 | Barata. |
| `Clock` | 7 | 7 | Barata. |
| `Weather` | 4 | 4 | Vía `World`. |
| `Pad` | 5 | 5 | Teclas y botones. |
| `Mission` | 3 | 3 | `Finish`, `Fail`, `LoadAndLaunch` (avanzado). |
| `Sphere` | 3 | 3 | Barata. |
| `Fx` | 7 | 7 | Explosiones, coronas, humo. |
| `Restart`, `Gang`, `Phone`, `Txd`, `Rc` | 18 | ~10 | v2. |
| `Heli`, `Boat`, `Plane`, `Tank` | 16 | ~8 | v2. |
| `CarGenerator`, `ScriptFire` | 7 | — | v3 (conversión total). |
| `CutsceneObject`, `ObjectPath`, `StuckCarCheck`, `KillFrenzy`, `CardDecks` | 15 | — | v3 o nunca. |

### 7.3 Lo que deliberadamente no ocultamos

- Que un modelo debe pedirse y esperarse.
- Que un `Ped`/`Car` puede morir o quedar fuera del pool.
- Que las entidades de misión hay que limpiarlas.
- Que los hooks, el renderizado custom, la física y RenderWare son nivel senior.
- Que un bucle sin `wait` congela el juego (el watchdog lo dice, pero no lo evita solo).
- Que `Memory` y las direcciones absolutas son VC 1.0 EN y nada más.

El objetivo no es que un junior no sepa nada del motor. Es que **no necesite saberlo para
empezar** y que, cuando lo necesite, el SDK se lo enseñe en el sitio correcto.

---

## 8. Hoja de ruta

Cada fase se cierra **en partida**, no solo compilando (regla 12 de `AGENTS.md`).

| Fase | Contenido | Entregable | Esfuerzo |
|---|---|---|---|
| **0** | Puente de opcodes tipado (`ScriptCall`, salidas float/int, condiciones), `Model`, `Streaming`, handles `Ped`/`Car`, `Script`/`Wait`/scheduler, `GameplayException`, guard de hilo. | Vertiente vertical: crear un ped con arma, un blip y un texto, con `wait`, y limpiarlo. | 3–5 días |
| **1** | Catálogo núcleo (~300): `Streaming`, `Car`, `Ped`, `Player`, `Camera`, `Blip`, `Sphere`, `Pickup`, `Text`, `Hud`, `World`, `Clock`, `Weather`, `Pad`, `Mission`, `Game`, `Stats`, `Audio`, `Fx`. Generador + `docs/comandos-vc.md`. | Un mod de ejemplo de ~50 líneas que usa 10 clases. | 1-2 semanas |
| **2** | Resto de `Car`/`Ped`/`Player` (~300), `MapObject`, `Roads`, `Zone`, `Garage`, `Restart`, `Gang`, `Phone`, `Txd`, `Rc`, `Heli`/`Boat`/`Plane`/`Tank`. | Cobertura del 80 % de un script de Sanny medio. | 1-2 semanas |
| **3** | `Cutscene`, `CarGenerator`, `ScriptFire`, `ObjectPath`, casos raros, rendimiento, recetas de menú y misión. | Conversión total viable. | 1 semana |
| **4** | Web "Empezar" con `Script`/`Ped.Create`/`Streaming`, página de comandos buscable, guía de migración Sanny → GTASDK, plantilla actualizada, ejemplo `.cs` suelto. | La primera impresión cambia. | 1 semana |

> **Fase 0 (2026-12):** puente, `Model`, `Streaming`, `Ped`, `Car`, `Script`/`Wait` y
> `VCGameplayDemo` implementados y **validados en partida** por el usuario.
>
> **Fase 1 (2026-12):** catálogo núcleo implementado y compilado (`Ped` ampliado, `Car`,
> `Player`, `MapObject`, `Blip` completo, `Sphere`, `Pickup`, `World`, `Clock`, `Camera`,
> `Text`, `Hud`, `Stats`, `Audio`, `Fx`, `Territory`/`TerritoryManager`). `TerritoryVisual`
> recupera el área de radar/mapa del histórico `VCTerritory` (color, alpha y borde), y `Blip`
> separa el handle empaquetado del slot del trace para que `Remove` funcione. **Validada en
> partida** con `VCGameplayDemo` (`T`, `C`, `U`): área visible y captura, coche con streaming
> explícito y limpieza completa. El resto de métodos del catálogo sigue `Implementado` hasta que
> la demo o el smoke los ejerciten. No se ha añadido todavía `tools/CommandGen`: el catálogo se
> escribió a mano contra las firmas de la librería de Sanny Builder VC. El estado detallado está
> en [`gameplay-implementacion.md`](gameplay-implementacion.md).
>
> **Fase 2 (2026-12):** cerrada en partida. `MissionScope` + `ScriptContext`, `Roads`
> (`RoadNode`/`StraightRoad`), `Zone` (`ZoneInfo`/`DayOrNight`), el lote **B** (`Gang`, `Garage`,
> `Restart`, `Phone`, `Txd`) y el lote **V** de vehículos especiales (`Rc`, `Heli`, `Boat`,
> `Plane`, `Tank`) están `Verified`; el detalle de los opcodes RC, del modelo obligatorio, del
> modo de cámara de script, de la ruta de `deaddodo` y de la detección de agua con `CWaterLevel`
> está en §5.23–§5.26 de la bitácora. `MissionScope` registra
> automáticamente ped, coche,
> objeto, blip, esfera, pickup, fuego y los modelos pedidos por `Streaming.LoadModel`; la limpieza
> es por script, así que dos misiones simultáneas no se pisan. La pasada de **R** en partida
> confirmó la creación del taxi, la limpieza automática a los 6 s y la zona real (`STREET3`,
> `LEVEL_BEACH`, densidades 10/12); el fallo de `Zone.At` tratando el `CZone*` como índice quedó
> documentado y corregido en `gameplay-implementacion.md` §5.18. El lote **B** se cerró el
> 2026-12-03 con la demo 0.4.6 (§6.8); el timbre de la cabina era la fase de 1880 ms de
> `CPhoneInfo::Update` (§5.22). El tour **G** quedó cerrado: `MapObject`, `Pickup`, `Stats`,
> `Hud`, `Fx`, `Camera` y `Audio` están `Verified` tras el log y la confirmación visual (§6.7).

Total realista: **5–7 semanas a tiempo parcial** para la capa de comandos, sin contar la
distribución (NuGet/devkit), que es un trabajo paralelo e independiente.

Orden recomendado: **0 → 1 → 4 (solo la parte de docs) → 2 → 3**. La fase 4 pronto evita
que la capa nueva sea un secreto.

---

## 9. Validación

### 9.1 Tests fuera del juego

- Generador: el spec produce exactamente el C# esperado; `--check` no cambia nada.
- `Model`: nombre → id, id → nombre, modelo inválido.
- `Wait`: `Frames`, `Seconds`, `Until`, `While` con reloj falso.
- Handles: `Exists` con puntero nulo/viejo; igualdad; `Raw`.
- Codificación de argumentos del puente: int, float, string, local/global, enum.

### 9.2 Smoke en partida

Un modo nuevo, `GTASDK_SMOKE=commands`, recorre una escena por clase:

- Crear ped, dar arma, comprobar vida/posición, borrar.
- Crear coche, comprobar color/salud/velocidad, borrar.
- Crear objeto, pickup, esfera, blip; comprobar y limpiar.
- Cámara: `Restore`, `Shake`, `SetBehindPlayer`.
- Texto/HUD: imprimir, temporizador, limpiar.
- Clima/hora: forzar y restaurar.
- Misión: `MissionScope`, crear entidades, salir y comprobar que no quedan.

Cada comando `Verified` tiene un ID de smoke. La CI no puede ejecutar el juego, pero el
`release.ps1` puede exigir que el log del smoke no tenga `FAIL`.

### 9.3 Fugas y rendimiento

- Cargar la misma partida dos veces y comparar contadores de `CPools` (peds, vehículos,
  objetos). Si suben, el smoke falla.
- Medir 1.000 comandos de opcode y 100.000 lecturas nativas; dejar el resultado en el log.
- Presupuesto: una corrutina típica < 0,2 ms/frame; un comando de opcode < 50 µs.

### 9.4 Criterios de aceptación

1. Un junior escribe, solo con la documentación, un script de 30 líneas que crea un ped
   con arma, un blip y un texto, y lo limpia, en **< 15 minutos**.
2. Un script de Sanny de 20 opcodes se traduce con la tabla del Anexo A en **< 30 minutos**.
3. Los comandos que ejercitan `VCGameplayDemo` y el smoke están `Verified` en partida; el resto
   del catálogo conserva su estado `Implementado` hasta su propia pasada.
4. Los tests actuales (128) siguen pasando y los plugins viejos cargan sin recompilar.
5. Cargar dos veces no deja entidades, blips ni textos.
6. `dotnet run --project tools\CommandGen -- --check` está limpio.

---

## 10. Compatibilidad

- **Nada de L0/L1 cambia de firma.** `VCPlugin`, `IPlugin`, `Game`, `CVehicle`, `CPed`,
  `Memory`, `Scripting` siguen igual.
- **Namespace nuevo:** `GTASDK.Gameplay`. Se puede ignorar por completo.
- **`Game` se amplía con `partial`** para los comandos que Sanny llama `Game.*`
  (`Game.ActivateSaveMenu`, `Game.MaxWantedLevel`, `Game.Framerate`). No se renombra nada.
- **C# 7.3.** La capa nueva usa métodos iteradores y structs; nada de `record`, `switch`
  expressions ni nullable reference types. Un mod puede subir su propio `LangVersion` sin
  tocar el SDK.
- **NuGet:** la capa entra en `GTASDK.NET.VC` a partir de `1.3.0`. Hasta que esté validada al
  completo, se documenta como experimental; el contrato se congela al cerrar cada fase.
- **El plugin viejo no se enteró.** No hay cambios en el loader salvo, en su caso, descubrir
  `Script` (que deriva de `VCPlugin`, así que ni eso).

### 10.1 Simplificar los wrappers sin reescribirlos

La capa nueva no obliga a tocar `CPed`/`CVehicle`. Lo que sí se puede hacer, de forma
aditiva, es aliviar los wrappers con extensiones que ya usan los comandos:

- `entity.Exists()` como alias legible de `IsValid`, y `entity.DistanceTo(punto)`.
- `entity.PositionOrZero` (ya existe), `vehicle.Driver` (ya existe),
  `ped.IsInVehicle` (ya existe), `ped.CurrentVehicle`.
- Operadores en `CVector` (`+`, `-`, `*`, `DistanceTo`) si falta alguno.
- Propiedades calculadas de una línea (`vehicle.Speed`, `ped.IsOnFoot`) donde hoy hay un
  getter con nombre largo.

Regla: **se añade, no se cambia**. Un wrapper crudo sigue exponiendo todo y no se rompe
ninguna firma; las extensiones son azúcar para el 80 % y la puerta al motor sigue abierta.

---

## 11. Riesgos

| Riesgo | Probabilidad | Mitigación |
|---|---|---|
| El puente de opcodes devuelve mal las salidas | Alta si no se hace bien | Fase 0 con tests + smoke por comando; salidas tipadas, no diff. |
| Un handle viejo crashea | Media | `Exists` + validación + excepción clara; smoke de cargar dos veces. |
| Fugas de entidades/blips | Media | `MissionScope` + contadores de pool en el smoke. |
| El catálogo se desincroniza | Alta | Generador + `--check` en CI; el JSON es la fuente. |
| Rendimiento en bucles | Media | Nativo para propiedades; opcode solo para eventos; benchmark. |
| Alcance de 800 comandos | Alta | Fases + estado `Verified`; no se promete lo que no está probado. |
| Licencia de la librería de Sanny | Media | No copiar JSON/descripciones; catálogo propio o permiso escrito. |
| Choques de nombres con .NET | Media | Tabla §4.2; `Ped`, `MapObject`, `Roads`, `Stats`. |
| Confusión `Game.Player` vs `Player` | Baja | `Game.Player` = `CPlayerPed` crudo; `Player` = comandos del jugador 0. Documentado. |
| Expectativa de hot reload | Media | No hay descarga de assemblies en .NET Framework; `dev.ps1` + reinicio. Se dice claro. |

---

## 12. Decisiones abiertas

1. **`Ped` vs `Char`.** Recomendación: `Ped` (evita `System.Char`, encaja con `CPed`).
   Si se prefiere paridad literal, es un renombrado de una línea antes de generar.
2. **`MapObject` vs `Object`.** Recomendación: `MapObject` (evita `System.Object`).
3. **`Roads` vs `Path`.** Recomendación: `Roads` (evita `System.IO.Path`).
4. **¿Se pide permiso a Sanny Builder Library?** Recomendación: sí, por cortesía y para
   poder contrastar descripciones; el plan no depende de ello.
5. **¿`Script` o `GamePlugin`?** Recomendación: `Script` como nombre público (CLEO), con
   `GamePlugin` como alias obsoleto si hace falta.
6. **¿`MissionScope` en v1?** Recomendación: sí; es barato y evita la fuga clásica.
7. **¿`Text.Print` con formato `{}` o `~1~`?** Recomendación: `{}` en C# y traducir a los
   placeholders de VC por dentro; `~1~` queda como escape para texto crudo.
8. **¿Se publica `GTASDK.Gameplay` como paquete aparte?** Recomendación: no; dentro de
   `GTASDK.NET.VC`, para que un `PackageReference` baste.

---

## Anexo A — Mapeo Sanny Builder → GTASDK.Gameplay

| Sanny | GTASDK | Estado |
|---|---|---|
| `Blip` | `Blip` | v1 |
| `Car` | `Car` | v1 |
| `Char` | `Ped` | v1 |
| `Player` | `Player` | v1 |
| `Camera` | `Camera` | v1 |
| `Sphere` | `Sphere` | v1 |
| `Streaming` | `Streaming` | v1 |
| `Text` | `Text` | v1 |
| `Hud` | `Hud` | v1 |
| `World` | `World` | v1 |
| `Weather` | `World.SetWeather` / `World.GetWeather` | v1 |
| `Clock` | `Clock` | v1 |
| `Pad` | `Pad` | v1 |
| `Pickup` | `Pickup` | v1 |
| `Fx` | `Fx` | v1 |
| `Mission` | `Mission` + `MissionScope` | v1 |
| `Game` | `GTASDK.Game` (partial) | v1 |
| `Object` | `MapObject` | v2 |
| `Garage` | `Garage` | v2 |
| `Path` | `Roads` | v2 |
| `Zone` | `Zone` | v2 |
| `Audio` | `Audio` | v1 |
| `Stat` | `Stats` | v1 |
| `Restart` | `Restart` | v2 |
| `Gang` | `Gang` | v2 |
| `Phone` | `Phone` | v2 |
| `Txd` | `Txd` | v2 |
| `Rc` | `Rc` | v2 |
| `Heli` / `Boat` / `Plane` / `Tank` | `Heli` / `Boat` / `Plane` / `Tank` (sobre `Car`) | v2 |
| `Cutscene` | `Cutscene` | v3 |
| `CarGenerator` | `CarGenerator` | v3 |
| `ScriptFire` | `ScriptFire` | v3 |
| `CutsceneObject` / `ObjectPath` | — | v3 o nunca |
| `StuckCarCheck` / `KillFrenzy` / `CardDecks` | — | v3 o nunca |
| `Math` / `File` / `Fs` / `IniFile` / `Clipboard` / `Memory` / `MemoryLibrary` / `DynamicLibrary` / `ImGui` / `Debugger` / `Shortcut` / `Credits` | — | **No se portan** |

---

## Anexo B — Ejemplo completo (ped, coche, blip, texto, limpieza)

```csharp
using System.Collections;
using GTASDK.Gameplay;

public sealed class Contacto : Script
{
    protected override IEnumerator Main()
    {
        // 1) Modelos: pedir, bombear la cola y esperar. Explícito, como en Sanny.
        yield return Streaming.LoadModel("male01");
        yield return Streaming.LoadModel("infernus");

        // 2) Entidades. Si el modelo faltara, Create lo diría con el remedio.
        var ped = Ped.Create("male01", new CVector(10f, 20f, 30f));
        var car = Car.Create("infernus", new CVector(14f, 20f, 30f), 90f);
        car.PrimaryColor = 3;

        ped.GiveWeapon(WeaponType.M4, 500);

        // 3) Interfaz y radar.
        var blip = Blip.AddForCoord(ped.Position, BlipColor.Red);
        Text.Print("Lleva el coche al muelle.", 6000);

        // 4) Lógica lineal, sin máquina de estados.
        yield return Wait.Until(() => ped.IsInCar(car));
        Text.Print("Bien. Ahora conduce.", 4000);

        yield return Wait.Until(() => car.IsInArea2D(
            new CVector(80f, 180f, 0f), new CVector(120f, 220f, 0f)));

        Text.Print("Misión completada.", 5000);
        Player.Money += 1000;

        // 5) Limpieza. Podría ser un MissionScope; aquí es explícita.
        blip.Remove();
        car.Delete();
        ped.Delete();
    }
}
```

---

## Anexo C — Catálogo inicial (fase 1)

| Clase | Comandos v1 | Backend dominante |
|---|---:|---|
| `Streaming` | 16 | nativo + opcode |
| `Car` | 40 | nativo |
| `Ped` | 60 | opcode + nativo |
| `Player` | 50 | nativo + opcode |
| `Camera` | 22 | opcode |
| `Blip` | 18 | nativo |
| `Sphere` | 3 | opcode |
| `Pickup` | 9 | opcode |
| `Text` | 15 | opcode + `CMessages` |
| `Hud` | 10 | opcode |
| `World` | 20 | nativo + opcode |
| `Clock` | 7 | nativo |
| `Weather` | 4 | opcode |
| `Pad` | 5 | nativo |
| `Mission` | 3 | opcode |
| `Game` | 15 | nativo + opcode |
| `Stats` | 15 | nativo + opcode |
| `Audio` | 8 | opcode |
| `Fx` | 7 | opcode |
| **Total** | **~327** | |

> **Lote implementado (2026-12):** `Ped`, `Car`, `Player`, `MapObject`, `Blip`, `Sphere`,
> `Pickup`, `World`, `Clock`, `Camera`, `Text`, `Hud`, `Stats`, `Audio`, `Fx` y
> `Territory`/`TerritoryManager`, con el subconjunto de `VCGameplayDemo` **validado en partida**
> (territorio en radar/mapa, coche y limpieza). `Weather` se resolvió dentro de `World`; `Pad`,
> `Mission` y la extensión de `Game` siguen pendientes. Los números de la tabla son el objetivo
> de diseño, no un recuento exacto de métodos publicados.

La cifra exacta se congela al cerrar la fase 0, cuando el puente de opcodes y el generador
estén validados en partida. Todo lo que no esté `Verified` no se documenta como estable.
