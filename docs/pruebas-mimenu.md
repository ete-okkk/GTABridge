# Pruebas en partida de `mimenu`

> Cómo se escribe una prueba que aparece en **mimenu > Tests**, cómo la ejecuta la cola y qué
> evidencia debe dejar. Es el contrato que complementa la regla 12 de [`AGENTS.md`](../AGENTS.md) y
> la sección 6 de [`verificacion.md`](verificacion.md).

## 1. Dónde vive

`mimenu` es el mod de menú y de pruebas del proyecto. Vive **fuera** de este repositorio, en
`C:\Users\ete\Documents\GTABridge\mimenu`, y no forma parte del build del SDK. Los archivos que
importan:

| Archivo | Papel |
|---|---|
| `Menus/GameplayTests.cs` | `GameplayTest`, `GameplayTestRunner` y todas las pruebas. Es el único archivo que hay que tocar para añadir una prueba. |
| `Plugin.cs` | Llama a `GameplayTestRunner.Tick()` en cada frame del hilo del juego; también lleva los contadores de los eventos de población que usan las pruebas. |
| `Menus/MainForm.cs` | Pestaña **Tests**: muestra el estado, la lista de pendientes y el botón que llama a `GameplayTestRunner.Start()`. |
| `Menus/MainForm.Designer.cs` | Controles de la pestaña; solo se toca si la prueba necesita un botón nuevo. |

Compilación y despliegue:

```powershell
cd C:\Users\ete\Documents\GTABridge\mimenu
dotnet build mimenu.csproj -t:Deploy -warnaserror
```

El juego debe reiniciarse para cargar el `mimenu.net.dll` nuevo. Un cambio en `GTABridge.dll`
también exige reiniciar.

## 2. Contrato de una prueba

Una prueba es una clase `internal sealed` que hereda de `GameplayTest`:

| Miembro | Qué hace |
|---|---|
| `Id` | Identificador estable, `<hito>-<slug>` (por ejemplo `10.3-vehicles`). Es la clave del archivo de verificadas y de las líneas del log. |
| `Name` | Texto que ve el jugador en la pestaña Tests. |
| `Start()` | Se llama una vez. Debe llamar a `Begin()` y dejar el estado inicial (modelos, entidades, contadores). |
| `Tick()` | Se llama cada frame del hilo del juego. Devuelve `State` mientras está en `Running` y termina en `Passed`, `Failed` o `Skipped`. |
| `Cleanup()` | Se llama **siempre** después de terminar, pase lo que pase. Restaura entidades, modelos, flags y estado global. |
| `Seconds` | Segundos desde `Begin()`, para timeouts y mensajes. No usar `Thread.Sleep`. |
| `Require(condición, texto)` | Comprueba una condición; si falla registra `FAILED: texto` y lanza `TestAbortException`. |
| `Pass(detalle)` | Marca `Passed` y registra `PASS: detalle`. |
| `Fail(detalle)` | Marca `Failed` y registra `FAIL: detalle`. |
| `Skip(detalle)` | Marca `Skipped` y registra `SKIP: detalle` (por ejemplo, si falta un modelo o una acción manual no ocurre). |
| `Help(texto)` / `HelpAndLog(texto)` | Escribe la instrucción en el HUD y la guarda en `Detail`; `HelpAndLog` también la registra. |
| `Log(texto)` | Escribe `mimenu test <Id>: texto` en el log del SDK. |

El runner captura `TestAbortException` y cualquier excepción: una prueba que lanza termina en
`Failed`, nunca deja el juego colgado.

## 3. Cómo aparece en la pestaña Tests

No hay registro por reflexión ni por atributos. La lista es explícita en
`GameplayTestRunner.CreateTests()`:

```csharp
private static List<GameplayTest> CreateTests()
{
    return new List<GameplayTest>
    {
        new EntityQueriesTest(),
        new ClassificationTest(),
        new SpawnEventsTest(),
        new EmptyCityTest("9.3-empty-city-save",
            "9.3 Empty city 5 min after a save load", false),
        new EmptyCityTest("9.3-empty-city-mission",
            "9.3 Empty city 5 min after a mission end", true)
        // new VehiclesTest(),   <-- la prueba nueva entra aquí
    };
}
```

Al añadir la clase y su línea en `CreateTests()`:

- `PendingCount` y `PendingNames()` la incluyen automáticamente si su `Id` no está en el archivo
  de verificadas.
- El botón de la pestaña cambia a `Run N tests` y `Start()` la pone en la cola.
- La pestaña no necesita cambios salvo que la prueba añada un botón propio.

El botón llama a `GameplayTestRunner.Start()` dentro de `UiWindow<MainForm>.RunInGame(...)`, es
decir, en el hilo del juego. No hay que crear hilos ni temporizadores.

## 4. Qué hace la cola

1. `Start()` recarga `%APPDATA%\GTABridge\mimenu-tests.txt`, crea todas las pruebas y pone en cola
   solo las que no están verificadas.
2. Antes de cada prueba llama a `Population.Reset()`: densidad, caps, `ForcedType`, `ModelOverride`
   y `Spawning` vuelven a los valores por defecto. Una prueba **no puede depender** de la población
   que traiga la partida; si necesita zombis, los activa ella después de `Start()`.
3. Hay **10 segundos** entre pruebas. El HUD muestra la cuenta atrás y el estado.
4. Cada `Tick()` corre en el hilo del juego, desde el bucle de `Plugin.Main`. No se puede bloquear.
5. Al terminar, llama a `Cleanup()`. Si el estado es `Passed`, apunta el `Id` en el archivo y lo
   elimina de la cola. `Failed` y `Skipped` **no** se apuntan: la próxima vez se repiten.
6. El archivo de verificadas lleva la cabecera `# mimenu tests v2` en
   `GameplayTestRunner.VerifiedHeader`. Un archivo sin esa cabecera se ignora y se ejecuta todo.
   **Sube la versión** (v3, v4...) cuando cambies una prueba de forma que un `PASS` antiguo ya no
   sea válido. Añadir una prueba nueva no obliga a subirla.
7. Para repetir una prueba, borra el archivo `%APPDATA%\GTABridge\mimenu-tests.txt` (o su línea).
   El botón sigue en la pestaña aunque no queden pendientes.

## 5. Reglas para escribirla

1. **Autocontenida.** Crea sus propias entidades (`Ped.Create`, `Car.Create`,
   `MapObject.Create`) y comprueba handles con `TryFromHandle`. No dependas de peds o coches
   ambientales: el `Population.Reset()` y la partida cargada pueden no tenerlos.
2. **Restaura siempre.** `Cleanup()` debe borrar las entidades creadas, devolver los modelos a
   `ReleaseKeepLoaded` si la prueba los pidió, restaurar `Population.ModelOverride`,
   `Population.Spawning`, flags de misión y cualquier invulnerabilidad. El jugador no puede quedar
   protegido ni dentro de una misión.
3. **Sin bloquear.** Nada de `Thread.Sleep`, bucles `while` largos ni esperas síncronas. Se avanza
   con `Tick()` y `Seconds`; si algo no ocurre, `Skip` con el motivo.
4. **El HUD guía.** Si hace falta una acción del jugador (conducir, cargar una partida), usa
   `Help`/`HelpAndLog` con una cuenta atrás y un timeout. No pidas que busque una misión.
5. **Timeout y SKIP.** Modelos que no cargan, una partida que no se carga o una acción que no
   ocurre terminan en `Skip`, no en un cuelgue. Un fallo real de la API es `Fail`.
6. **Streaming.** Para un modelo nuevo: `Streaming.RequestModel`, `Streaming.Pump()` en cada tick y
   `Streaming.HasModelLoaded`; si la prueba lo necesita entre frames, `Streaming.KeepLoaded` y
   liberarlo en `Cleanup`.
7. **Misión.** En esta instalación el `main.scm` no tiene tabla de misiones y
   `Mission.LoadAndLaunch` reinicia el script. La prueba de ciudad vacía levanta
   `MissionStart`/`MissionEnd` poniendo el flag de misión a 1 y a 0 (slot `$8584` si el script no
   declara el flag) y lo restaura. No lances una misión que no existe.
8. **Save/load.** VC no expone `CGame::LoadGame`/`SaveGame` en plugin-sdk. Pide al jugador que
   guarde/cargue, detecta `GameEvents.RestartGame`/`InitGame` y continúa. La prueba
   `9.3-empty-city-save` es el ejemplo.
9. **Una prueba, un `Id`.** Si cambias el significado de una prueba existente, sube la cabecera de
   versión; si solo añades una nueva, no hace falta.
10. **Evidencia en el log.** `Log`, `Require`, `Pass`, `Fail` y `Skip` ya escriben el prefijo
    `mimenu test <Id>:`. No uses `Console.WriteLine` ni `Debug.WriteLine`: el log del SDK es la
    evidencia que se cita.

## 6. Esqueleto

```csharp
internal sealed class VehiclesTest : GameplayTest
{
    private bool _done;
    private int _lastHelpSecond = -1;
    private Car _car;

    public override string Id { get { return "10.3-vehicles"; } }
    public override string Name { get { return "10.3 Vehicles"; } }

    public override void Start()
    {
        Begin();
    }

    public override TestState Tick()
    {
        if (_done)
            return State;

        try
        {
            if (_car == null)
            {
                // Pide y espera el modelo; no bloquea el hilo.
                Streaming.RequestModel(Model.Admiral);
                Streaming.Pump();
                if (!Streaming.HasModelLoaded(Model.Admiral))
                {
                    if (Seconds > 30)
                    {
                        Skip("the admiral model did not load in 30 s");
                        _done = true;
                    }
                    return TestState.Running;
                }

                _car = Car.Create(Model.Admiral, Player.Local.Position, 0f);
                Require(_car.Exists, "Car.Create creates the admiral");
            }

            Require(_car.Driver == null, "the new admiral has no driver");

            Pass("vehicle checks");
            _done = true;
            return State;
        }
        catch (TestAbortException ex)
        {
            Fail(ex.Message);
            _done = true;
            return State;
        }
        catch (Exception ex)
        {
            Fail(ex.ToString());
            _done = true;
            return State;
        }
    }

    public override void Cleanup()
    {
        if (_car != null && _car.Exists)
            _car.Delete();
        Streaming.ReleaseModel(Model.Admiral);
    }
}
```

`Pass` ya deja `State = Passed`; `_done` solo evita volver a ejecutar la lógica mientras el runner
llama a `Cleanup()`.

## 7. Cómo se ejecuta y se cierra

1. Compila y despliega `mimenu`; reinicia GTA VC.
2. **NumPad0 > Tests > Run N tests**. El HUD va indicando qué hacer y cuánto queda.
3. En el log aparecen `mimenu tests: start (...)`, las líneas `ok:`/`FAILED:`, y al final
   `mimenu test <id>: PASS ...`, `FAIL ...` o `SKIP ...`.
4. Un `PASS` se apunta en `%APPDATA%\GTABridge\mimenu-tests.txt` y desaparece de la cola.
5. La evidencia que se cita es la línea `PASS`. Después se actualizan `AGENTS.md` (estado del
   hito), `PLAN.md`, `TASKS.md` y `CHANGELOG.md`, y la documentación de la función probada.

## 8. Lista rápida

- [ ] La clase hereda de `GameplayTest` y tiene `Id` y `Name` únicos.
- [ ] Está añadida a `GameplayTestRunner.CreateTests()`.
- [ ] `Start()` llama a `Begin()`.
- [ ] `Tick()` no bloquea y tiene timeouts con `Skip`.
- [ ] `Cleanup()` borra entidades y restaura el estado global.
- [ ] El HUD explica cualquier acción manual.
- [ ] La prueba crea sus propias entidades si las necesita.
- [ ] Compila con `-warnaserror` y se despliega.
- [ ] El `PASS` está en un log y se cita en los documentos del hito.
