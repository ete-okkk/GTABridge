# Comandos del wrapper (modo fácil)

> **Para quién es esto.** Vienes de Sanny Builder o CLEO Redux, sabes lo que hace
> `CREATE_CHAR` y quieres el mismo resultado sin pelearte con `CPed`, `CStreaming` ni punteros.
> `GTABridge.Gameplay` es la capa que traduce el catálogo de opcodes de Vice City a clases C#
> (`Ped`, `Car`, `Player`, `World`, `Text`...) con handles seguros, enums y `Wait`.
>
> **Estado:** Fase 2 cerrada en partida. **828** comandos con clase, **810** con wrapper
> (**637** generados + **173** curados), **90** marcados `Verified` con log de partida y **18**
> excluidos con motivo. Los números salen de [`coverage.json`](coverage.json) y se regeneran con
> `tools/CommandGen`.
>
> **Catálogo completo:** [`comandos-vc.md`](comandos-vc.md) lista los 1.436 nativos con opcode,
> nombre Sanny, clase, miembro C#, estado y argumentos. La **referencia API** de la web tiene la
> firma exacta y la documentación de cada miembro. Esta guía explica el modelo, las reglas y los
> comandos que de verdad se usan en una misión.

## 1. Qué es esta capa y qué no es

`GTABridge.Gameplay` **no interpreta `.scm`**. Reescribes el script en C# y llamas a los mismos
opcodes del motor. Lo que aporta:

- **Handles con tipo**: `Ped`, `Car`, `MapObject`, `Blip`... en vez de `0@`, `1@`. Tienen
  `Exists`, `Delete`, `MarkAsNoLongerNeeded`, `Position`, `Health`, etc.
- **Comprobaciones antes de tocar el motor**: un `Create` verifica que el modelo esté cargado y te
  dice cómo arreglarlo; un handle muerto no revienta el juego.
- **Streaming explícito**: `Streaming.LoadModel` se espera con `yield return`, como el `wait` de
  CLEO.
- **Limpieza automática**: `MissionScope` borra lo que creaste dentro, aunque el script falle.
- **Enums y GXT tipados**: `PedType`, `WeaponType`, `BlipColor`, `GxtKey`, `NavZoneKey`...
- **Escotilla**: `Native.Call/Check/Run` para cualquier opcode que aún no tenga wrapper.

No aporta: un transpilador de Sanny, hot-reload (no existe en .NET Framework), ni un editor visual.
El flujo de control (`if`, `while`, `for`) se escribe en C#.

## 2. El modelo mental: un `Script` es una corrutina

```csharp
using System.Collections;
using GTABridge;
using GTABridge.Gameplay;

[PluginInfo(Id = "MiMision", Author = "tu nombre", Version = "1.0.0", Game = "VC")]
public sealed class MiMision : Script
{
    protected override IEnumerator Main()
    {
        yield return Wait.Until(() => Game.IsPlaying);   // menú, carga, muerte...
        yield return Streaming.LoadModel(Model.Male01);  // pide y espera

        using (MissionScope.Begin("MiMision"))
        {
            Ped actor = Ped.Create(Model.Male01, Player.Local.Position, 90f);
            actor.GiveWeapon(WeaponType.M4, 500);
            Blip.AddForPed(actor, BlipColor.Yellow);

            yield return Wait.Ms(15000);                 // 15 s de juego
            Text.Print("Fin de la escena", 3000);
        }   // borra el ped y el blip, aunque el script falle
    }
}
```

- `Script.Main` se avanza **una vez por frame** en el hilo del juego.
- `yield return Wait.Ms(...)`, `Wait.Frames(...)`, `Wait.Until(cond)` y `Wait.While(cond)`.
- `yield return Streaming.LoadModel(model)` compone una espera real.
- Al cargar partida o empezar una nueva, `Script` reinicia `Main` (los handles viejos ya no valen).
- Si el mod es lógica por frame en vez de una secuencia, usa `VCPlugin` + `IPlugin` (`OnTick`,
  `OnDraw`, `Shutdown`). Puedes tener los dos en el mismo assembly.

## 3. Reglas que valen para todos los comandos

1. **Todo va en el hilo del juego.** `OnTick`, `Main` y los eventos corren ahí. Si abres un hilo
   propio (un socket, un `FileSystemWatcher`, una ventana WinForms), **no llames** a la API desde
   ese hilo: encola la acción y ejecútala en `OnTick`/`Main`.
2. **El modelo se pide antes.** `Ped.Create`, `Car.Create`, `MapObject.Create`... **no** piden
   streaming. Haz `yield return Streaming.LoadModel(model)` o `Streaming.RequestModel` +
   `HasModelLoaded`. Si falta, el wrapper lanza `GameplayException.ModelNotLoaded` con la llamada
   que falta.
3. **Grados, no radianes.** `SetHeading(90)`, `Create(..., headingDegrees)` y `GetHeading()` usan
   grados (convención Sanny). Los wrappers nativos de `GTABridge.VC` usan radianes.
4. **Un handle puede morir.** Comprueba `Exists` antes de usar una entidad guardada entre frames.
   `Delete()` es inmediato; `MarkAsNoLongerNeeded()` deja que el streaming la recicle.
5. **`MissionScope` para lo que creas.** `using (MissionScope.Begin("Nombre")) { ... }` borra o
   marca las entidades y modelos creados dentro. También cierra `UiMode` y limpia al cargar.
6. **Los `out` son salidas de Sanny.** `GetColors(out int c1, out int c2)`; los `CVector` se
   devuelven como valor cuando Sanny usa tres floats.
7. **`Native` solo si no hay wrapper.** `Native.Call("NOMBRE", args...)` valida nombre, aridad y
   tipos; `Native.Check` solo acepta condiciones y `Native.Run` devuelve `NativeResult`.
8. **`Ped`, `Car`, `Player`... son structs.** Una propiedad devuelta por `Player.Local` no se puede
   asignar directamente (`CS1612`): guarda el handle en una variable local y asigna ahí
   (`Ped yo = Player.Local.Ped; yo.Health = 200f;`). Los métodos sí funcionan sobre el temporal.
9. **Los comandos de control SCM no existen aquí.** `GOTO`, labels, `gosub`... se escriben con
   `if`/`while`/métodos. `Math` y `Credits` quedan fuera a propósito (ver §9).

## 4. Mapa de clases

| Clase Sanny | Tipo C# | Comandos | Generados | Curados | `Verified` |
|---|---|---:|---:|---:|---:|
| `Char` | `Ped` | 198 | 150 | 37 | 11 |
| `Player` | `Player` | 132 | 113 | 16 | 3 |
| `Car` | `Car` | 89 | 55 | 24 | 10 |
| `Stat` | `Stats` | 36 | 34 | 2 | 0 |
| `World` | `World` | 39 | 35 | 3 | 1 |
| `Object` | `MapObject` | 33 | 20 | 7 | 6 |
| `Text` | `Text` | 33 | 26 | 2 | 5 |
| `Game` | `GameRules` | 23 | 17 | 0 | 6 |
| `Camera` | `Camera` | 22 | 17 | 3 | 2 |
| `Blip` | `Blip` | 18 | 12 | 0 | 6 |
| `Audio` + `Sound` | `Audio` | 17 | 14 | 3 | 0 |
| `Hud` | `Hud` | 16 | 13 | 1 | 2 |
| `Streaming` | `Streaming` | 16 | 13 | 0 | 3 |
| `Garage` | `Garage` | 13 | 2 | 11 | 0 |
| `Cutscene` | `Cutscene` | 11 | 4 | 0 | 7 |
| `Path` | `Roads` | 11 | 2 | 9 | 0 |
| `Pickup` | `Pickup` | 9 | 6 | 1 | 2 |
| `Clock` | `Clock` | 7 | 1 | 3 | 3 |
| `Fx` | `Fx` | 7 | 7 | 0 | 0 |
| `Rc` | `Rc` | 7 | 0 | 3 | 4 |
| `Heli` | `Heli` | 6 | 0 | 4 | 2 |
| `CutsceneObject` | `CutsceneObject` | 5 | 1 | 0 | 4 |
| `ObjectPath` | `ObjectPath` | 5 | 5 | 0 | 0 |
| `Pad` | `Pad` | 5 | 3 | 1 | 1 |
| `ScriptFire` | `ScriptFire` | 5 | 2 | 1 | 2 |
| `Zone` | `Zone` | 5 | 1 | 4 | 0 |
| `Boat` | `Boat` | 4 | 0 | 1 | 3 |
| `Gang` | `Gang` | 4 | 0 | 4 | 0 |
| `Restart` | `Restart` | 4 | 3 | 1 | 0 |
| `Shortcut` | `TaxiShortcut` | 4 | 4 | 0 | 0 |
| `Mission` | `Mission` | 3 | 1 | 2 | 0 |
| `Phone` | `Phone` | 3 | 0 | 3 | 0 |
| `Sphere` | `Sphere` | 3 | 1 | 0 | 2 |
| `StuckCarCheck` | `StuckCarCheck` | 3 | 3 | 0 | 0 |
| `Txd` | `Txd` | 3 | 2 | 1 | 0 |
| `Debugger` | `Debugger` | 3 | 0 | 0 | 3 |
| `CarGenerator` | `CarGenerator` | 2 | 2 | 0 | 0 |
| `CardDecks` | `CardDecks` | 2 | 2 | 0 | 0 |
| `KillFrenzy` | `KillFrenzy` | 2 | 2 | 0 | 0 |
| `Plane` | `Plane` | 1 | 0 | 0 | 1 |
| `Tank` | `Tank` | 1 | 0 | 0 | 1 |

**Receptores.** Unas clases son **estáticas** (`World`, `Text`, `Hud`, `Streaming`, `Camera`,
`Clock`, `Stats`, `GameRules`, `Audio`, `Fx`, `Zone`, `Pad`, `Txd`, `Cutscene`, `Debugger`,
`Restart`, `Roads`, `Mission`, `KillFrenzy`, `StuckCarCheck`, `TaxiShortcut`, `Sphere`,
`CarGenerator`): se llaman por tipo. Otras son **handles** (`Ped`, `Car`, `Player`, `MapObject`,
`Blip`, `Pickup`, `ScriptFire`, `Garage`, `Phone`, `CutsceneObject`, `ObjectPath`, `Boat`, `Heli`,
`Plane`, `Tank`, `Rc`): se obtienen con `Create`, `FromHandle` o `Player.Local`.

## 5. Referencia por clase

Las tablas de esta sección no son el catálogo completo: son los comandos que se usan en el 95 % de
los scripts, con lo que hace cada uno. **La lista entera** (incluidos los que no aparecen aquí)
está en [`comandos-vc.md`](comandos-vc.md) —columna *Miembro*— y en la referencia API, con firma y
argumentos.

### 5.1 `Ped` (Sanny `Char`)

Un personaje del juego. Se crea con `Ped.Create` (necesita el modelo cargado) o se obtiene de
`Player.Local.Ped`, de un `Car.Driver` o con `Ped.FromHandle`. El handle es del pool de peds: si el
juego lo recicla, `Exists` pasa a `false`.

```csharp
yield return Streaming.LoadModel(Model.Male01);
Ped actor = Ped.Create(Model.Male01, Player.Local.Position, 90f);
actor.GiveWeapon(WeaponType.M4, 300);          // curado: pide el model del arma
actor.SetObjGotoCoordOnFoot(x, y);             // tarea: vuelve al instante
```

| Comando | Opcode | Qué hace |
|---|---|---|
| `Create(PedType, Model, x, y, z)` | `009A` | Crea el personaje; registra el handle en el `MissionScope`. |
| `CreateInsideCar(Car, PedType, Model)` | `009A` | Aparece ya sentado en el coche. |
| `CreateRandom(x, y, z)` | `009B` | Personaje aleatorio de la zona. |
| `SetCoordinates(x, y, z)` | `00A1` | Teletransporte sin animación. |
| `SetHealth(int)` / `GetHealth()` | `0223` / `0226` | Salud exacta; 0 lo mata. |
| `AddArmor(int)` / `GetArmor()` | `0224` / `0225` | Blindaje. |
| `SetIdle()` | `009F` | Cancela la tarea y lo deja en reposo. |
| `SetWaitState(WaitState, ms)` | `01A7` | Estado de espera (de pie, sentado...). |
| `SetObjGotoCoordOnFoot(x, y)` | `05E2` | Tarea: ir a pie a la coordenada. |
| `SetObjGotoCharOnFoot(Ped)` | `05E2` | Tarea: acercarse a otro personaje. |
| `SetObjEnterCarAsDriver(Car)` | `05CF` | Tarea: entrar a conducir. |
| `SetObjLeaveCar(Car)` | `05D1` | Tarea: salir del coche. |
| `SetObjKillCharOnFoot(Ped)` | `05E3` | Tarea: atacar y matar a pie. |
| `SetObjFleePlayerOnFootAlways(Player)` | `05E4` | Huir del jugador sin rendirse. |
| `SetObjNoObj()` / `SetObjWaitOnFoot()` | — | Cancelar tarea / esperar de pie. |
| `TurnToFaceCoord(x, y, z)` | `05E1` | Girar la mirada sin moverse. |
| `WarpFromCarToCoord(x, y, z)` | `05DA` | Sacarlo del coche y colocarlo. |
| `StoreCarIsIn()` | `03C1` | Coche en el que va, o handle inválido. |
| `IsInZone(NavZoneKey)` | `0154` | Zona de **navegación**, no de información. |
| `IsSittingInCar(Car)` | `00DB` | Sentado en ese coche. |
| `GetOffsetInWorldCoords(x, y, z)` | `04C4` | Desplazamiento local → mundo. |
| `SetSuffersCriticalHits(bool)` | `0444` | Permite o no golpes críticos. |
| `SetHeedThreats(bool)` | `04E4` | Reaccionar a amenazas. |
| `SetCrouchWhenThreatened(bool)` | `04E5` | Agacharse al sentirse amenazado. |
| `SetAnsweringMobile(bool)` | `05D0` | Animación de hablar por el móvil. |
| `SetShuffleIntoDriversSeat()` | `05D4` | Pasar al asiento del conductor. |
| `SetUsePednodeSeek(bool)` | `05F0` | Usar (o no) nodos de peatones. |
| `ShutUp(bool)` | `05E9` | Silenciar sus frases. |
| `Undress(string)` | `05D8` | Cambiar el modelo sin crear otro. |
| `WanderDir(WanderDirection)` | `05F5` | Deambular en una dirección. |

**Curados** (no generados, misma idea): `Ped.Create(Model, CVector, heading)`, `Delete`,
`MarkAsNoLongerNeeded`, `Position`, `Heading`, `Health`, `Armour`, `GiveWeapon`, `SetCurrentWeapon`,
`RemoveAllWeapons`, `IsInCarWith`, `IsDead`, `Freeze`, `SetProofs`, `WarpIntoCar`, `SetAccuracy`,
`PlayAnimation`, `ClearTasks`... La referencia API los lista con su firma real.

**Áreas y localizaciones.** `Ped`, `Player` y `Car` comparten la misma familia de condiciones, y la
diferencia entre `Is*InArea*` y `Locate*` importa:

- `IsInArea2D/3D(...)` recibe **dos esquinas** (`leftBottom*` y `rightTop*`) y comprueba si la
  entidad está dentro del rectángulo o de la caja. `IsStoppedInArea*` exige además que esté parada.
- `Locate*2D/3D(...)` recibe un **punto de referencia y semianchos** (`xRadius`, `yRadius`,
  `zRadius`): la caja está centrada en la referencia, no usa esquinas. Las variantes `...Car...`,
  `...Char...` y `...Object...` usan esa entidad como referencia.
- El sufijo `2D` ignora la altura; `3D` añade `Z` y comprueba una caja.
- `InCar` exige que la entidad vaya dentro de un vehículo y usa la posición del vehículo; `OnFoot`
  exige que vaya a pie; `AnyMeans` no mira el medio de transporte.
- Las variantes `AngledArea` (solo `Player`) añaden `angle` en grados: el rectángulo está girado.
- `drawSphere` dibuja el área en el mundo; úsalo para depurar los límites y quítalo en producción.

Las **42** variantes de `Ped`, las **48** de `Player` y las **8** de `Car` están documentadas una a
una en el XML del wrapper (y por tanto en IntelliSense y en la referencia API), con el significado de
cada parámetro.

### 5.2 `Car` (Sanny `Car`)

Un vehículo. `Car.Create` elige **la subclase nativa correcta** (coche, barco, avión, heli, moto,
tanque) según el `.ide`; no imites `CREATE_CAR` con `CAutomobile` o el juego revienta. El handle es
del pool de vehículos.

```csharp
yield return Streaming.LoadModel(Model.Infernus);
Car coche = Car.Create(Model.Infernus, Player.Local.Position + new CVector(0f, 0f, 0f), 90f);
coche.SetColors(1, 1);
coche.GotoCoordinates(new CVector(200f, 300f, 10f));
```

| Comando | Opcode | Qué hace |
|---|---|---|
| `Create(Model, x, y, z)` | `00A5` | Crea el vehículo; registra el handle. |
| `SetCoordinates(x, y, z)` / `GetCoordinates()` | `00A1` / `00A0` | Posición. |
| `SetHealth(int)` / `GetHealth()` | `0223` / `0227` | Salud. |
| `ChangeColor(int, int)` / `GetColors(out, out)` | `0229` / `0227` | Pintura. |
| `GotoCoordinates(x, y, z)` | `00A7` | Tarea de conducción. |
| `GotoCoordinatesAccurate(x, y, z)` | `02C2` | Llegada precisa. |
| `SetTempAction(TempAction, ms)` | `05D5` | Derrape, giro, acelerón... |
| `TurnToFaceCoord(x, y)` | `05D3` | Girar sin moverse. |
| `SetRamCar(Car)` | `05D9` | Perseguir y embestir. |
| `FreezePosition(bool)` | `0519` | Congelar en el sitio. |
| `SetStatus(EntityStatus)` | `04BA` | Estado físico (normal, destruido...). |
| `SetCanBurstTires(bool)` / `BurstTire(WheelId)` | `053F` / `04FE` | Pinchazos. |
| `PopBootUsingPhysics()` | `04C0` | Abrir el maletero con física. |
| `SwitchSiren(bool)` | `0397` | Sirena de policía/ambulancia. |
| `SetModelComponents(Model, int, int)` | `046E` | Variantes visuales del modelo. |
| `GetDriver()` | `03C5` | Conductor, o `Ped` inválido. |
| `GetNumberOfPassengers()` / `GetMaximumNumberOfPassengers()` | `03C6` / `01EA` | Ocupantes. |
| `IsPassengerSeatFree(SeatId)` | `03C7` | Asiento libre. |
| `GetSpeed()` | `02DE` | Velocidad en unidades del motor. |
| `GetModel()` / `IsModel(Model)` | `0441` / `0442` | Modelo. |
| `SetAllOccupantsLeave()` | `0508` | Que salgan todos. |
| `AddUpsidedownCheck()` / `RemoveUpsidedownCheck()` | `0190` / `0191` | Aviso de vuelco. |
| `SetUpsidedownNotDamaged(bool)` | `0192` | No dañarse boca abajo. |
| `SetCanRespray(bool)` | `0395` | Permitir respray. |
| `MarkAsConvoyCar(bool)` | `04D8` | Parte de un convoy. |
| `SetChangeLane(bool)` | `04D7` | Cambiar de carril. |
| `SetStraightLineDistance(int)` | `04F0` | Distancia a la que va en línea recta. |
| `SetToFadeIn(int)` | `02F0` | Aparecer con fundido. |
| `ClearLastWeaponDamage()` | `0468` | Olvidar el último daño de arma. |
| `CloseAllDoors()` / `DisarmBomb()` | `0508` / `059B` | Puertas / bomba. |

**Curados**: `Delete`, `MarkAsNoLongerNeeded`, `Position`, `Heading`, `Velocity`, `Health`,
`SetColors`, `SetProofs`, `LockDoors`, `UnlockDoors`, `SetCanBeDamaged`, `SetVisible`, `Freeze`,
`SetHeavy`, `SetStrong`, `SetWatertight`, `SetOnlyDamagedByPlayer`, `SetTaxiLights`, `SetSiren`,
`Explode`, `PopBoot`, `WarpPedIn`, `SetForwardSpeed`, `SetCruiseSpeed`, `SetIdle`, `WanderRandomly`,
`AddBlip`...

### 5.3 `Player` (Sanny `Player`)

El jugador 0 es `Player.Local`; `Player.From(index)` para el 1. La mayoría de métodos comprueban
`Game.IsPlaying` y no hacen nada en el menú o durante la muerte. `Player.Ped` lo convierte en `Ped`.

| Comando | Opcode | Qué hace |
|---|---|---|
| `Create(int, x, y, z)` | `0053` | Crea el jugador (scripts que montan su escenario). |
| `SetCoordinates` / `GetCoordinates` | `00A1` / `0054` | Posición. |
| `SetHealth(int)` / `GetHealth()` | `0223` / `0225` | Salud. |
| `AddScore(int)` / `StoreScore()` | `0109` / `010A` | Dinero. |
| `AlterWantedLevel(int)` / `AlterWantedLevelNoDrop(int)` | `010D` / `010E` | Buscado. |
| `StoreWantedLevel()` / `IsWantedLevelGreater(int)` | `010B` / `010C` | Nivel actual / comparación. |
| `GetChar()` | `01F5` | Su `Ped`. |
| `StoreCarIsIn()` | `03C0` | Coche en el que va. |
| `WarpFromCarToCoord(x, y, z)` | `05DA` | Sacarlo del coche. |
| `IsInAnyCar()` | `00DF` | Va en algún vehículo. |
| `IsInZone(NavZoneKey)` | `0121` | Zona de navegación. |
| `SetDrunkenness(int)` | `052C` | Borrachera. |
| `MakeFireProof(bool)` | `055D` | Inmune al fuego. |
| `SetFreeHealthCare(bool)` | `055E` | Hospital gratis. |
| `IncreaseMaxHealth(int)` / `IncreaseMaxArmour(int)` | `055F` / `0560` | Subir máximos. |
| `GetHeading()` | `0256` | Rumbo en grados. |
| `SetMood(PlayerMood, ms)` | `0565` | Estado de ánimo. |
| `TurnToFaceChar(Ped)` | `05E1` | Mirar a un personaje. |
| `IsShooting()` / `IsPressingHorn()` / `IsStopped()` | `02CF` / `02F5` / `02F6` | Estados. |
| `SetHooker(Ped)` | `0591` | Comportamiento de la calle. |
| `MakeSafeForCutscene()` | `02E4` | Prepararlo para una cutscene. |
| `StopLooking()` | `05C1` | Parar la búsqueda de objetivos. |

**Curados**: `Local`, `From`, `Ped`, `Exists`, `Position`, `Heading`, `Health`, `Armour`, `Money`,
`WantedLevel`, `AddMoney`, `SetWantedLevel`, `ClearWantedLevel`, `GiveWeapon`, `SetAmmo`,
`SetCurrentWeapon`, `RemoveAllWeapons`, `SetControl`, `SetInvincible`, `SetVisible`,
`SetNeverGetsTired`, `SetFastReload`, `SetCanDoDriveBy`, `SetAutoAim`, `SetFireProof`,
`AddArmour`, `WarpIntoCar`, `WarpFromCarTo`, `SetSkin`...

### 5.4 `World` (Sanny `World` + `Weather`)

Comandos globales: no necesitan handle. Aquí están el clima, la densidad, el suelo, las
explosiones, los fuegos y la limpieza de áreas.

| Comando | Opcode | Qué hace |
|---|---|---|
| `GetGroundZFor3DCoord(x, y, z)` | `02CE` | Altura del suelo. |
| `ClearArea(x, y, z, radius, particles)` | `0395` | Borra una esfera del mundo. |
| `ClearAreaOfCars(...)` / `ClearAreaOfChars(...)` | `03C4` / `03C3` | Borra coches o peds de una caja. |
| `IsAreaOccupied(...)` | `03CA` | ¿Hay algo en la caja? |
| `SetCarDensityMultiplier(float)` | `01EB` | Tráfico. |
| `SetPedDensityMultiplier(float)` | `01EC` | Peatones. |
| `SetExtraColors(int, bool)` / `ClearExtraColors(bool)` | `03E0` / `03E1` | Color extra global. |
| `SwitchProcessing(bool)` | `03E2` | Congela IA/física. |
| `SwitchRubbish(bool)` | `03E3` | Basura de la calle. |
| `UnlockAllCarDoorsInArea(...)` | `03E4` | Abrir coches en un área. |
| `CreateScriptRoadblock(...)` / `ClearAllScriptRoadblocks()` | `03E5` / `03E6` | Control policial. |
| `ForceRandomPedType(PedType)` | `03E7` | Forzar tipo de peatones. |
| `GetRandomCopInArea(...)` | `03E8` | Policía aleatorio. |
| `GetRandomCarOfTypeInArea(...)` | `03E9` | Coche aleatorio. |
| `SetAllowHurricanes(bool)` | `03EA` | Huracanes. |
| `SetTonightsEvent(ScrollbarMessage)` | `03EB` | Evento de la radio. |
| `RemoveAllScriptFires()` | `03EC` | Apagar fuegos de script. |
| `RemoveParticleEffectsInArea(...)` | `03ED` | Borrar partículas. |
| `HasGlassBeenShatteredNearby(x, y, z)` | `03EE` | Cristal roto cerca. |
| `IsAnyPickupAtCoords(x, y, z)` | `03EF` | Pickup en el punto. |
| `AddSetPiece(...)` | `03F1` | Persecución/emboscada. |
| `CreateSwatRope(x, y, z)` | `03F2` | Cuerda de SWAT. |

**Curados** (más cómodos): `SetWeather`, `SetWeatherNow`, `ReleaseWeather`, `CurrentWeather`,
`GameTimeMs`, `SetTimeScale`, `SetCarDensity`, `SetPedDensity`, `GroundZ`, `HasLineOfSight`,
`Explosion`, `ExplosionNoSound`, `CreateFire`, `ClearArea`, `ClearCars`, `ClearPeds`,
`DrawSphere`, `IsAreaOccupied`, `RandomCar`, `RandomCharInSphere`, `RandomCarInSphere`,
`RandomObjectInSphere`, `Add/Remove`.

### 5.5 `Text` y `Hud`

`Text` usa la fuente del juego y las claves GXT (7 caracteres). `Text.Print(string, ...)` acepta
texto arbitrario y usa el buffer persistente del SDK: el juego nunca se queda con un puntero a un
`string` marshaled. `Hud` es el resto del HUD: radar, temporizadores, contadores y sprites.

```csharp
Text.Print("Mira el blip", 5000);                       // texto libre
Text.Print(GxtKey.M_PASS, 5000);                        // clave GXT
Hud.ShowTimer(1, true);                                 // cuenta atrás
Hud.SetRadarVisible(false);
```

| Comando | Opcode | Qué hace |
|---|---|---|
| `Print(GxtKey, ms, flag)` | `00BB` | Mensaje central. |
| `PrintNow(GxtKey, ms, flag)` | `00BC` | Igual, inmediato. |
| `PrintBig(GxtKey, ms, style)` | `00BA` | Estilo grande (misión pasada). |
| `PrintHelpForever(GxtKey)` | `03E5` | Caja de ayuda persistente. |
| `PrintWithNumber(GxtKey, int, ms, flag)` | `00BE` | Mensaje con número. |
| `Display(offsetX, offsetY, GxtKey)` | `033E` | Texto libre en pantalla. |
| `DisplayWithNumber(x, y, GxtKey, int)` | `045A` | Texto libre con número. |
| `ClearPrints()` / `ClearSmallPrints()` | `00BE` / `03E5` | Borrar mensajes. |
| `ClearThisPrint(GxtKey)` | `03E5` | Borrar uno. |
| `SetColor(r, g, b, a)` | `03E5` | Color del texto. |
| `SetScale(w, h)` | `03E5` | Escala. |
| `SetCenter(bool)` | `03E5` | Centrar. |
| `SetWrapX(width)` | `03E5` | Ancho de línea. |
| `UseCommands(bool)` | `03F0` | Activar el sistema de texto. |
| `LoadMissionText(string)` | `03E5` | Cargar tabla GXT. |
| `Hud.DisplayRadar(bool)` | `0581` | Radar. |
| `Hud.DisplayTimer(int, TimerDirection)` | `014E` | Temporizador. |
| `Hud.DisplayTimerWithString(...)` | `014F` | Temporizador con etiqueta. |
| `Hud.ClearTimer(int)` | `0150` | Quitarlo. |
| `Hud.DisplayCounter(int, CounterDisplay)` | `0151` | Contador. |
| `Hud.DisplayCounterWithString(...)` | `0152` | Contador con etiqueta. |
| `Hud.DisplayNthCounterWithString(...)` | `0153` | Varios contadores. |
| `Hud.ClearCounter(int)` | `0154` | Quitarlo. |
| `Hud.DrawRect(x, y, w, h, r, g, b, a)` | `03F0` | Rectángulo (barras/paneles). |
| `Hud.DrawSprite(slot, x, y, w, h, r, g, b, a)` | `03F0` | Sprite de un TXD. |
| `Hud.SwitchWidescreen(bool)` | `03F0` | Bandas negras. |
| `Hud.FlashObject(HudObject)` | `03F0` | Parpadear un elemento. |
| `Hud.AreWantedStarsFlashing()` | `03F0` | ¿Parpadean las estrellas? |
| `Hud.SetSpritesDrawBeforeFade(bool)` | `03F0` | Sprites antes del fundido. |
| `Hud.LoadSplash(string)` | `03F0` | Pantalla de presentación. |

**Curados**: `Text.Print(string, ms)` (texto libre), `Text.PrintBig`, `Text.PrintNow`,
`Text.PrintSoon`, `Text.PrintWithNumber`, `Text.PrintBigWithNumber`, `Text.PrintHelp`,
`Text.PrintHelpForever`, `Text.Clear`, `Text.ClearHelp`, `Hud.SetRadarVisible`,
`Hud.ShowTimer`, `Hud.ShowCounter`, `Hud.HideTimer`, `Hud.HideCounter`, `Hud.FreezeTimer`,
`Hud.Flash`, `Hud.ShowHelp`, `Hud.ClearHelp`.

### 5.6 `Streaming`

El streaming **no es automático** en esta capa: pides, esperas y creas. `Streaming.LoadModel`
devuelve un `Wait` que se compone con `yield return`.

```csharp
yield return Streaming.LoadModel(Model.Infernus);   // pide, bombea y espera
var coche = Car.Create(Model.Infernus, pos, 90f);
// ... al terminar:
Streaming.MarkModelAsNoLongerNeeded(Model.Infernus);
```

| Comando | Opcode | Qué hace |
|---|---|---|
| `RequestModel(Model)` | `0247` | Pedir sin esperar. |
| `HasModelLoaded(Model)` | `0248` | ¿Ya está? |
| `MarkModelAsNoLongerNeeded(Model)` | `0249` | Liberar. |
| `LoadAllModelsNow()` | `038B` | Carga bloqueante de todo lo pedido. |
| `IsModelAvailable(Model)` | `03C9` | Disponible ahora. |
| `LoadScene(x, y, z)` | `04A3` | Cargar edificios/colisiones. |
| `RequestCollision(x, y)` | `04A4` | Colisión de la zona. |
| `Switch(bool)` | `04A5` | Pausar el streaming. |
| `RequestAnimation(string)` | `04A6` | Pedir IFP. |
| `HasAnimationLoaded(string)` | `04A7` | ¿Cargado? |
| `RemoveAnimation(string)` | `04A8` | Liberar IFP. |
| `LoadSpecialCharacter(int, string)` | `04A9` | Modelo de cutscene en ranura. |
| `HasSpecialCharacterLoaded(int)` | `04AA` | ¿Cargado? |
| `UnloadSpecialCharacter(int)` | `04AB` | Liberar ranura. |
| `LoadSpecialModel(Model, string)` | `04AC` | Modelo especial. |
| `SetAreaVisible(Interior)` | `04AD` | Hacer visible un interior. |

**Curados**: `Streaming.LoadModel` (Wait), `Streaming.Pump`, `Streaming.ReleaseModel`,
`Streaming.GetNameOfVehicleModel`.

### 5.7 `Camera`

La cámara de script es un override temporal: **devuélvela** con `RestoreJumpcut` o
`SetBehindPlayer` cuando termine la escena, o el jugador pierde el control para siempre.

| Comando | Opcode | Qué hace |
|---|---|---|
| `Shake(int)` (curado) | `0003` | Sacudir la cámara. |
| `DoFade(ms, Fade)` | `016A` | Fundido. |
| `GetFadingStatus()` | `016B` | ¿En fundido? |
| `SetFadingColor(r, g, b)` | `016C` | Color del fundido. |
| `IsPointOnScreen(x, y, z, radius)` | `00C2` | ¿El punto se ve? |
| `PointAtCar(Car, CameraMode, SwitchType)` | `015F` | Mirar al coche. |
| `PointAtChar(Ped, ...)` | `015F` | Mirar al personaje. |
| `PointAtPlayer(Player, ...)` | `015F` | Mirar al jugador. |
| `PointAtPoint(x, y, z, SwitchType)` | `015F` | Mirar a un punto. |
| `RestoreJumpcut()` | `0169` | Volver a la cámara normal. |
| `SetBehindPlayer()` | `016A` | Detrás del jugador. |
| `SetFixedPosition(...)` | `015F` | Cámara fija. |
| `SetInFrontOfPlayer()` | `0160` | Delante del jugador. |
| `SetInterpolationParameters(float, ms)` | `0161` | Suavizado. |
| `SetGenerateCarsAround(bool)` | `0162` | Tráfico alrededor de la cámara. |
| `SwitchLift(bool)` / `SwitchSecurity(bool)` | `0163` / `0164` | Cámaras especiales. |
| `GetDebugCoordinates()` / `GetDebugPointAt()` | `0165` / `0166` | Cámara de debug. |

### 5.8 `Blip`

Un blip es una entrada del radar. **Quítalo siempre** con `Remove()`: es la fuga clásica de un
mod. El juego marca la traza como libre al frame siguiente, así que un blip recién creado puede
responder `Exists = false` hasta el siguiente frame.

| Comando | Opcode | Qué hace |
|---|---|---|
| `AddForCar(Car)` | `0186` | Blip que sigue al coche. |
| `AddForChar(Ped)` | `0187` | Blip que sigue al personaje. |
| `AddForObject(MapObject)` | `0188` | Blip que sigue al objeto. |
| `AddForPickup(Pickup)` | `03DC` | Blip que sigue al pickup. |
| `AddForCoord(x, y, z)` | `018A` | Blip fijo. |
| `AddForContactPoint(x, y, z)` | `0189` | Icono de misión. |
| `AddSpriteForCoord(...)` | `018B` | Sprite de radar. |
| `AddShortRangeSpriteForCoord(...)` | `018C` | Sprite de corto alcance. |
| `ChangeColor(BlipColor)` | `0165` | Color. |
| `ChangeDisplay(BlipDisplay)` | `0167` | Radar/mapa/ambos. |
| `ChangeScale(int)` | `0168` | Tamaño. |
| `Dim(bool)` | `0169` | Atenuar. |

**Curados**: `Blip.AddForPed`, `Blip.AddForCar`, `Blip.AddForCoord`, `Blip.Remove`, `SetColor`,
`SetDisplay`, `SetScale`, `AddForPickup`.

### 5.9 `Clock`, `Stats`, `GameRules`

- **`Clock`**: `GetGameTimer()` (`00BE`) ms de juego; `GetTimeOfDay(out h, out m)` (`00C0`);
  `SetTimeOfDay(h, m)` (`00C1`); `GetMinutesToTimeOfDay(h, m)` (`00C2`). El reloj es el del juego,
  no el del sistema; al cargar partida puede retroceder, por eso `Wait.Ms` usa un reloj monótono.
- **`Stats`**: los contadores del menú de estadísticas y del 100 %. `RegisterMissionPassed(GxtKey)`,
  `GetProgressPercentage()`, `PlayerMadeProgress(int)`, `RegisterJumpDistance/Height/Flips/Spins`,
  `AddMoneySpentOnWeapons/Clothes/Property`, `RegisterHighestScore`, `RegisterFastestTime`,
  `RegisterBestPosition`, `RegisterLifeSaved`, `RegisterCriminalCaught`,
  `RegisterFireExtinguished`, `RegisterPassengerDroppedOffTaxi`, `RegisterMoneyMadeTaxi`,
  `SetPropertyAsOwned`, `SetTotalNumberOfMissions`, `SetTotalNumberOfKillFrenzies`...
- **`GameRules`**: `IsPcVersion()`, `IsFrench()`, `IsGerman()`, `IsAustralian()`,
  `AreMeasurementsInMeters()`, `GetCollectablesCollected()`, `SetMaxWantedLevel(int)`,
  `SetWantedMultiplier(float)`, `SetPoliceIgnorePlayer(Player, bool)`,
  `SetEveryoneIgnorePlayer(Player, bool)`, `SetRiotIntensity(int)`, `SetFreeResprays(bool)`,
  `SetAllCarsCanBeDamaged(bool)`, `SetAllTaxisHaveNitro(bool)`, `SetCharsChatting(Ped, Ped, ms)`,
  `SetThreatForPedType(PedType, int)`, `ClearThreatForPedType(PedType, int)`,
  `ActivateSaveMenu()`, `HasSaveGameFinished()` (ojo: en partida nueva devuelve `True`).

### 5.10 `MapObject` (Sanny `Object`), `Pickup`, `ScriptFire`, `Sphere`

- **`MapObject`**: `Create(Model, x, y, z)` (`0107`) requiere el modelo cargado; `CreateNoOffset`
  lo coloca exacto. `SetCoordinates`, `GetCoordinates`, `SetHeading`, `GetHeading`,
  `SetVelocity`, `AddToVelocity`, `FreezePosition`, `Rotate`, `Slide`, `PlaceRelativeToCar`,
  `SetRotation`, `Locate3D`, `IsInArea3D`, `HasCollidedWithAnything`, `MakeTargetable`,
  `SetRecordsCollisions`, `DontRemove`, `SetAreaVisible`, `SortOutCollisionWithCar`,
  `GetOffsetInWorldCoords`. Curados: `Delete`, `MarkAsNoLongerNeeded`, `Position`, `Heading`,
  `IsValid`.
- **`Pickup`**: `Create(Model, PickupType, x, y, z)`, `CreateWithAmmo(...)`,
  `CreateMoney(x, y, z, cash)`, `CreateClothes(...)`, `CreateProtection(...)`,
  `CreateForSaleProperty(...)`, `CreateLockedProperty(...)`. Curados: `Remove`, `Exists`.
- **`ScriptFire`**: `Create(x, y, z)`, `CreateCarFire(Car)`, `CreateCharFire(Ped)`. Curados:
  `Remove`, `Exists`.
- **`Sphere`**: `Create(x, y, z, radius)` (`03BC`) es una esfera de detección **invisible**, no un
  dibujo; `Draw(...)` (`03BD`) dibuja una esfera de debug. Curados: `Sphere.Remove`,
  `Sphere.Exists`.

### 5.11 `Audio`, `Fx`, `Txd`, `Hud` (dibujo)

- **`Audio`**: `LoadMissionAudio(slot, string)`, `HasMissionAudioLoaded(slot)`,
  `PlayMissionAudio(slot)`, `HasMissionAudioFinished(slot)`, `ClearMissionAudio(slot)`,
  `SetMissionAudioPosition(slot, x, y, z)`, `PlayMissionPassedTune(id)`, `SetRadioChannel(channel, ms)`,
  `SetMusicDoesFade(bool)`, `PlayAnnouncement(track)`, `PoliceRadioMessage(x, y, z)`,
  `LoadEndOfGameTune()`, `PlayEndOfGameTune()`, `StopEndOfGameTune()`.
- **`Fx`**: `AddExplosion(x, y, z, ExplosionType)` (`020C`), `AddExplosionNoSound`,
  `AddBigGunFlash(...)`, `AddMovingParticleEffect(...)`, `CreateSingleParticle(...)`,
  `DrawCorona(...)`, `DrawWeaponshopCorona(...)`. Son efectos de un frame: el juego es el dueño de
  su vida.
- **`Txd`**: `LoadDictionary(string)`, `LoadSprite(slot, string)`. Nombres de 7 caracteres. Curado:
  `Txd.Remove()`.
- **`Hud`**: ver §5.5. Para una UI propia usa `Hud.DrawRect`/`DrawSprite` o el overlay D3D8; para
  un menú con ratón, `UiMode` + `Game.Mouse` (probado en partida).

### 5.12 `Zone`, `Roads`, `Pad`, `Phone`, `Gang`, `Garage`

- **`Zone`**: `Zone.At(pos)` y `Zone.NameAt(pos)` usan `ZoneKey` (`info.zon`); los opcodes de zona
  (`IsInZone`, `IsPlayerInZone`) usan `NavZoneKey` (`navig.zon`). **No los cruces**: un `ZoneKey` en
  `IS_PLAYER_IN_ZONE` cae en AV (`0x004DD75A`). `Zone.SetCivilianCarInfo(...)` es la tabla de coches
  civiles por zona.
- **`Roads`**: `GetClosestCarNode`, `GetClosestCarNodeWithHeading`,
  `GetClosestPedNode`, `GetNthClosestCarNode`, `GetClosestStraightRoad`, `SwitchOn`/`SwitchOff`,
  `SwitchPedOn`/`SwitchPedOff`, `IsAreaOnScreen`, `AddRoutePoint`, `RemoveRoute`... Responde a
  «¿dónde está la carretera más cercana y hacia dónde va?».
- **`Pad`**: `GetControllerMode()`, `GetPositionOfAnalogueSticks(...)`, `IsInCarFireButtonPressed()`,
  `SetDrunkInputDelay(PadId, ms)`. Para teclas concretas usa `Game.Input` (`IsKeyDown` /
  `IsKeyJustPressed`).
- **`Phone`**: `Phone.Grab(pos)` y `phone.TurnOn()/TurnOff()`; el timbre de la cabina es una fase
  de 1880 ms de `CPhoneInfo::Update`, no la reutilización del handle (ver
  [`gameplay-implementacion.md`](gameplay-implementacion.md) §5.22).
- **`Gang`**: `Gang.SetPedModels`, `SetCarModel`, `SetWeapons`, `SetAttackPlayerWithCops`...
  Cambian la tabla global que usa el tráfico; para una misión normal no hace falta.
- **`Garage`**: `Garage.Create(...)` no se puede borrar en VC; se abre/cierra y se cambia de tipo.
  `NoSpecialCameraForThisGarage()`.

### 5.13 `Cutscene`, `CutsceneObject`, `ObjectPath`, `CardDecks`, `Debugger`

- **`Cutscene`**: `Load(name)` (`0390`), `Start()` (`0391`), `HasFinished()` (`0392`),
  `GetTime()` (`0393`), `WasSkipped()` (`0394`), `Clear()` (`0395`), `SetOffset(x, y, z)`,
  `LoadUncompressedAnim(name)`, `SetAnimToLoop(name)`, `DisableShadows()`,
  `CreateDustEffectForHeli(...)`. `Load`/`Start` son **Verified** en partida.
- **`CutsceneObject`**: `Create(Model)`, `SetAnim(name)`, `AttachToBone(CutsceneObject, Bone)`,
  `AttachToVehicle(Car)`. El wrapper curado `AttachToComponent` valida el nombre del componente y
  lanza `GameplayException` con la lista real (el opcode peta si el nombre no existe).
- **`ObjectPath`**: `Initialise(pathId, width)`, `Start(MapObject)`, `SetPosition(float)`,
  `SetSpeed(float)`, `Clear()`. Sigue `Generated`: falta una ruta grabada por una misión.
- **`CardDecks`**: `Shuffle(type)`, `FetchNextCard()`.
- **`Debugger`**: `Enable()`, `Disable()`, `Line(f1..f6)`; **Verified** en partida.

### 5.14 `Restart`, `Mission`, `TaxiShortcut`, `KillFrenzy`, `StuckCarCheck`, `CarGenerator`

- **`Restart`**: `AddHospital(x, y, z, heading)`, `AddPolice(...)`, `OverrideNext(...)`;
  curado `Restart.CancelOverride()`.
- **`Mission`**: `LoadAndLaunchInternal(index)`; curados `Finish`, `Fail`.
- **`TaxiShortcut`**: `SetUpTaxi(...)`, `SetPickupPoint(...)`, `SetDropoffPointForMission(...)`,
  `ClearTaxi()`.
- **`KillFrenzy`**: `Start(GxtKey, WeaponType, ms, targets, Model x4, beta)`, `ReadStatus()`.
- **`StuckCarCheck`**: `Add(Car, distance, ms)`, `IsCarStuck(Car)`, `Remove(Car)`.
- **`CarGenerator`**: `Create(...)` (12 argumentos), `Switch(int)`; curado `CarGenerator.Exists`.

### 5.15 Vehículos especiales: `Boat`, `Heli`, `Plane`, `Tank`, `Rc`

Estas clases no tienen wrappers generados: sus comandos están **curados** sobre `Car`, porque el
vehículo ya existe y solo cambia la tarea.

- **`Boat`**: `Goto(Car, CVector)`, `Stop(Car)`, `Anchor(Car, bool)`, `SetCruiseSpeed(Car, float)`.
- **`Heli`**: `GotoCoords(Car, CVector, speed)`, `SetOrientation(Car, grados)`,
  `ClearOrientation(Car)`, `SetStabiliser(Car, bool)`, `FireHunterGun(Car)`,
  `MakeComeCrashingDown(Car)`.
- **`Plane`**: `GotoCoords(Car, CVector, speed)`.
- **`Tank`**: `SetDetonateCars(Car, bool)`.
- **`Rc`**: `GiveCar(CVector, heading)`, `GiveModel(Model, CVector, heading)`, `RemoveBuggy()`,
  `BlowUpBuggy()`, `SetDetonate(bool)`, `SetDetonateOnContact(bool)`.

## 6. Cómo pasar de Sanny/CLEO a esta capa

| En Sanny | Aquí |
|---|---|
| `waitt 1000` | `yield return Wait.Ms(1000);` |
| `jump @label` / `jump_if_false` | `if` / `while` / `for` |
| `gosub @sub` | un método normal o un `IEnumerator` anidado |
| `$GLOBAL` / `0@` | campo o variable local de C# |
| `$PLAYER_CHAR` | `Player.Local.Ped` |
| `#MALE01` / `#INFERNUS` | `Model.Male01` / `Model.Infernus` |
| `009A: create_char` | `Ped.Create(...)` (pide el modelo antes) |
| `00A5: create_car` | `Car.Create(...)` (elige la subclase correcta) |
| `01B2: give_weapon_to_char` | `ped.GiveWeapon(WeaponType.M4, 60)` |
| `0187: add_blip_for_char` | `Blip.AddForPed(ped, BlipColor.Yellow)` |
| `0164: remove_blip` | `blip.Remove()` |
| `009B/00A6: delete_*` | `ped.Delete()` / `car.Delete()` |
| `01C2/01C3` | `MarkAsNoLongerNeeded()` o `MissionScope` |
| `00BB: print` | `Text.Print(GxtKey.M_PASS, 5000)` |
| `03E5: print_help` | `Text.PrintHelp(...)` |
| `020C: add_explosion` | `World.Explosion(pos, ExplosionType.Rocket)` |
| Opcode sin wrapper | `Native.Call("NOMBRE", args...)` |

La guía completa de traducción, con el mismo script en los dos lenguajes, está en
[`guia-migracion`](https://ete-okkk.github.io/GTABridge/#/guia-migracion) (o
`docs/web/content/guia-migracion.js`).

## 7. `Native`: la escotilla para lo que falte

```csharp
Native.Call("SET_PLAYER_HEALTH", 0, 100);              // acción
bool muerto = Native.Check("IS_CHAR_DEAD", ped.Handle); // condición
NativeResult r = Native.Run("GET_CHAR_COORDINATES", ped.Handle);
float x = r.GetFloat(0);
```

`Native.Call` rechaza condiciones, saltos y comandos marcados como no soportados; `Native.Check`
solo acepta condiciones. Los nombres son los de Sanny (`docs/comandos-vc.md`).

## 8. Estado: `Generated`, `Ported`, `Verified`

- **`Generated`**: solo el wrapper del generador. Tiene firma y opcode, pero puede no haberse
  ejercitado en partida.
- **`Ported`**: lo cubre un miembro curado revisado a mano (firma más cómoda, validaciones).
- **`Verified`**: se ha ejercitado **en partida** y hay un log que lo demuestra
  (`tools/CommandGen/spec/verified.json`, 90 entradas).

«Compila» no cuenta. Si un comando aparece como `Generated` y lo usas, pruébalo en partida y añade
la evidencia; el generador no marca nada solo.

**Cobertura de las descripciones.** Los **637** wrappers generados tienen descripción propia en
`tools/CommandGen/data/descriptions.json` (resumen, parámetros y retorno), incluidas las variantes
`LOCATE_*`/`IS_*IN_AREA*` y las tareas `SET_*OBJ_*`. El generador emite esos textos como XML
(IntelliSense y referencia API) y valida que la clave exista en el catálogo y que cada `<param>`
corresponda a un argumento real: una errata rompe `--generate`, no publica documentación falsa.
Los comandos sin `Verified` siguen conservando su opcode en
[`comandos-vc.md`](comandos-vc.md).

## 9. Fuera de alcance (a propósito)

| Clase Sanny | Comandos | Motivo |
|---|---:|---|
| `Credits` | 3 | Reproduce los créditos y deja el script bloqueado. |
| `Math` | 15 | Son macros sobre variables de script (`ABS_VAR_INT`...): un `out` de C# no reproduce su semántica. |

Los comandos sin clase (608) son control de flujo, variables, comparaciones y matemáticas: en C# se
escriben con el lenguaje, no con opcodes.

## 10. Errores que ya han costado un crash

- **Modelo sin cargar**: `Create` lanza `GameplayException.ModelNotLoaded`; no lo ignores con un
  `catch` vacío. Pide el modelo y espera.
- **`ZoneKey` en un opcode de zona**: AV en `0x004DD75A`. Usa `NavZoneKey` para `IsInZone`.
- **Llamar desde otro hilo**: `Scripting` y los opcodes comparten buffers estáticos; fuera del hilo
  del juego es un crash o corrupción silenciosa.
- **Handle muerto**: guardar un `Ped` entre frames y usarlo después de que el juego lo recicle.
  Comprueba `Exists`.
- **Blip olvidado**: se queda en el radar para siempre. `Remove()` o `MissionScope`.
- **`dev.ps1` cierra el juego sin preguntar** al guardar: guarda la partida antes de cambiar código.
- **`UiMode` sin cerrar**: la cámara se queda bloqueada y el cursor visible. Usa `using` o deja que
  `MissionScope` lo cierre.

---

**Siguiente lectura:** [`fachada-game`](fachada-game.md) (la capa `Game` para plugins),
[`guia-migracion`](https://ete-okkk.github.io/GTABridge/#/guia-migracion),
[`comandos-vc`](comandos-vc.md) (catálogo completo) y
[`gameplay-implementacion`](gameplay-implementacion.md) (bitácora y evidencias).
