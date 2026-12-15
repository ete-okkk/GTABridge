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

Fuera del catálogo de Sanny, **`ScriptGlobals`** da acceso validado a las variables globales
`$n` del `main.scm` (ver §5.16), **`Population`** controla la población ambiente: densidad, topes,
tipo forzado, supresión de spawns y limpieza (ver §5.18), y **`Combat`, `Crosshair`, `Bullet` y
`Projectile`** cubren disparo genérico, punto de mira, balas y proyectiles (ver §5.20).

## 5. Referencia por clase

Las tablas de esta sección no son el catálogo completo: son los comandos que se usan en el 95 % de
los scripts, con lo que hace cada uno. **La lista entera** (incluidos los que no aparecen aquí)
está en [`comandos-vc.md`](comandos-vc.md) —columna *Miembro*— y en la referencia API, con firma y
argumentos. Cada wrapper generado lleva además una descripción de **tres o cuatro frases** (qué
hace, qué devuelve, cuándo se usa y qué cuidado tiene) en su documentación XML: aparece en
IntelliSense y en la página de la clase en la web, no solo en esta guía.

### 5.1 `Ped` (Sanny `Char`)

Un personaje del juego: el jugador, un peatón, un policía, un miembro de banda o un actor de
misión. Se crea con `Ped.Create` (necesita el modelo cargado) o se obtiene de `Player.Local.Ped`,
de un `Car.Driver` o con `Ped.FromHandle`. El handle es del pool de peds: si el juego lo recicla,
`Exists` pasa a `false` y cualquier llamada posterior se ignora o lanza. Esta clase cubre todo lo
que un script hace con un personaje: tareas de IA, salud y blindaje, armas, animaciones, relaciones
con el jugador y condiciones de área o de estado.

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
| `Undress(string)` | `0352` | Cambia el modelo **reutilizando el slot del ped**: es el camino de las skins del jugador y reemplaza el modelo de ese slot. Para un ped vivo usa `Ped.SetModel`. |
| `Dress()` | `0353` | Reconstruye el clump después de `Undress`; solo tiene sentido con `0352`. |
| `WanderDir(WanderDirection)` | `05F5` | Deambular en una dirección. |

**Curados** (no generados, misma idea): `Ped.Create(Model, CVector, heading)`, `Delete`,
`MarkAsNoLongerNeeded`, `Position`, `Heading`, `Health`, `Armour`, `GiveWeapon`, `SetCurrentWeapon`,
`RemoveAllWeapons`, `IsInCarWith`, `IsDead`, `Freeze`, `SetProofs`, `WarpIntoCar`, `SetAccuracy`,
`PlayAnimation`, `ClearTasks`... La referencia API los lista con su firma real.

**Estado legible.** Vice City no tiene opcode `IS_CHAR_*` para casi todos los flags que escriben los
`SET_CHAR_*`: el setter ponía un bit y no había forma de preguntarlo. Estos getters leen el campo
nativo directamente (sin opcode y sin asignar memoria) y devuelven `false`/`0` en un handle viejo:

| Miembro | Campo leído | Qué dice |
|---|---|---|
| `IsFrozen` | `CPhysical::bIsFrozen` | `Freeze`/`FreezePosition` activo, venga del mod o del motor. |
| `IsVisible` | `CEntity::bIsVisible` | `SetVisible`. |
| `Proofs` | `CEntity::b*Proof` | Las cinco pruebas de `SetProofs`/`SetInvincible` como `PedProofs`. |
| `IsOnlyDamagedByPlayer` | `CEntity::bOnlyDamagedByPlayer` | `SetOnlyDamagedByPlayer`. |
| `IsBleeding`, `IsInAir`, `IsLanding`, `IsRunning`, `IsAimingGun`, `IsPointingGunAt`, `IsLooking`, `IsTalking`, `IsFiringWeapon` | `CPed::b*` | Estado de animación y combate del motor. |
| `HeedsThreats`, `StaysInSamePlace`, `CantBeDraggedOut`, `NeverTargeted` | `CPed::b*` | Los `SetHeedThreats`, `SetStayInSamePlace`, `SetCantBeDraggedOut` y `SetNeverTargeted`. |
| `DrownsInWater`, `CanBeShotInVehicle`, `StaysInCarWhenJacked` | `CPed::b*` | Los tres `Set*` de vehículo/agua. |
| `KnockedUpIntoAir`, `HasFallenDown`, `HasMoneyFromScript` | `CPed::b*` | Sucesos que el motor recuerda. |
| `Money` | `CPed::m_nPedMoney` | El `SetMoney` (campo sin signo de 16 bits). |
| `Accuracy` | `CPed::m_wepAccuracy` | El `SetAccuracy` (0..100). |
| `AnimGroup` / `Personality` | `CPed::m_nAnimGroupId` / `m_pPedStats` | Grupo de animación y `PedStat` de `SetPersonality` (`null` si no coincide). |
| `ThreatSearch` | `CPed::m_fearFlags` | La máscara de `SetThreatSearch`/`ClearThreatSearch`. |

`PedThreat` es la máscara con nombre: los bits 0..19 son tipos de ped (`PedThreat.Gang1`,
`CivilianMale`, ...) y los bits 20..25 las fuentes especiales que escanea la IA (`Gun`, `CopCar`,
`FastCar`, `Explosion`, `Fireman`, `DeadPeds`). `SetThreatSearch(PedThreat)` **suma** bits (el
opcode hace `OR`): llama antes a `ClearThreatSearch` si quieres reemplazar la máscara.
`GameRules.SetThreatForPedType(PedType, PedThreat)` tiene el mismo enum.

`GetWeapon(int)` es **1-based** (el opcode resta uno): usa `GetWeapon(WeaponSlot.Slot1..Slot10)`.
`Undress`/`Dress` ya existen como comandos generados; `SET_CHAR_SAY` no existe en Vice City, así que
no hay `Ped.Say` en esta capa (el `CPed::Say` interno necesita ids de sonido de la tabla privada).

Verificado en partida el 2026-12-13 (`gtabridge-2026-12-13_203522.log`): lectura del jugador y de un
peatón ambiente (`money=400 accuracy=60 anim=Man personality=SensibleGuy threat=Gun, Explosion,
DeadPeds`) y ciclo `frozen False->True`, `visible True->False`, `proofs None->All`, `money 400->1234`,
`accuracy 60->77`, `threats ...->Gun, Explosion` con resultado `OK` y restauración posterior.


**Población y consultas.** Además de una entidad concreta, `Ped` sabe recorrer el pool (140 slots) y
decir de dónde salió cada personaje. `Ped.All()` devuelve una foto y asigna un array (no la llames
por frame), `Ped.ForEach` recorre sin asignar y `Ped.InSphere` filtra por radio. `Type` es el
`PedType` del motor; `Origin` distingue `Random` (población ambiente), `Mission` (script o misión) y
`Unknown`; `IsAmbient` es el filtro de un mod de zombies (excluye al jugador y a los peds de misión)
y `IsPlayer/IsMission/IsGang/IsCop/IsEmergency/IsSpecial/IsPlayerFriend` cubren el resto. `SetModel`
cambia el modelo de un ped vivo **a pie** (el modelo debe ser de ped y estar cargado) sin tocar su
tipo ni su handle: suelta el arma en la mano, lo saca de `CWorld`, reconstruye el clump y lo vuelve
a meter, así que el arma visible se pierde y hay que volver a dársela. No vale para el jugador
(`CPlayerInfo.SetPlayerSkin`) ni para un ped dentro de un coche (sácalo primero).

```csharp
foreach (Ped ped in Ped.All())
{
    if (!ped.IsAmbient || ped.IsDead) continue;
    ped.SetModel(Model.Male01);   // modelo de ped ya cargado
    ped.KillPlayer();             // SET_CHAR_OBJ_KILL_PLAYER_ON_FOOT
}
```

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

**Física y adjuntos (E7).** `Ped`, `Car` y `MapObject` comparten `ApplyForce`, `ApplyImpulse`,
`ApplyTurnForce` (seis componentes, fuerza y punto de aplicación), `ApplyTurnImpulse` y `TurnSpeed`.
`Ped.AttachTo(Entity, offsetX, offsetY, offsetZ, ...)` envuelve `CPed::AttachPedToEntity` y
`Ped.Detach()` `DettachPedFromEntity`; `IsAttached` y `CPed.AttachedTo` leen `m_pAttachedTo`
(`0x5A0`). No es un adjunto de objetos: `MapObject` no tiene `AttachTo` entre objetos.

### 5.2 `Car` (Sanny `Car`)

Un vehículo: coche, moto, barco, helicóptero, avión, tanque o RC. `Car.Create` elige **la subclase
nativa correcta** (coche, barco, avión, heli, moto, tanque) según el `.ide`; no imites `CREATE_CAR`
con `CAutomobile` o el juego revienta. El handle es del pool de vehículos y puede morir si el
streaming lo recicla o el coche explota. Aquí están la posición y el rumbo, la salud y los daños,
la pintura, las tareas de conducción, los ocupantes, las puertas, la sirena y las variantes del
modelo.

```csharp
yield return Streaming.LoadModel(Model.Infernus);
Car coche = Car.Create(Model.Infernus, Player.Local.Position + new CVector(0f, 0f, 0f), 90f);
coche.SetColors(1, 1);
coche.GotoCoordinates(new CVector(200f, 300f, 10f));
```

**Estado y acciones (10.3).** `Car` lee la clasificación nativa: `CreatedBy` (`VehicleOrigin`),
`Appearance` (`VehicleAppearance`), `IsAutomobile`/`IsBike`/`IsHeli`/`IsPlane`/`IsBoat` y
`IsLawEnforcement` (el switch por **modelo** de `CVehicle::IsLawEnforcementVehicle`, no el flag
`bIsLawEnforcer`, que solo dice si persigue al jugador en ese momento). `IsWrecked` es
`Health <= 0`. La ocupación es una consulta: `OccupantCount`, `IsOccupied`, `Occupants` y
`ForEachOccupant(PedVisitor)` (conductor primero y luego los ocho asientos, sin array). Las
acciones son `Burn()` (devuelve el `ScriptFire`), `Repair()` (salud 1000 +
`CDamageManager.ResetDamageStatus` + cerrar puertas, solo en coche/heli/avión), `Damage(float)`
(resta salud; no crea daño visual ni explosión) y `PlaceOnGround()` (baja el coche a la altura del
suelo **más** su altura sobre la carretera, así que queda sobre las ruedas; no lo alabea a la
pendiente). Las puertas son `DoorState(CarDoor)` (estado de vaivén) e `IsDoorOpen(CarDoor)` (por
ángulo, lo que pregunta el motor: `POP_CAR_BOOT` mueve el ángulo sin tocar `nState`); `CloseDoors()`
ya existía. `Car.SetModel` **no** se expone: cambiar a un modelo de otra apariencia puede tumbar el
juego.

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
`CreatedBy`, `Appearance`, `IsAutomobile`/`IsBike`/`IsHeli`/`IsPlane`/`IsBoat`, `IsLawEnforcement`,
`IsWrecked`, `OccupantCount`, `IsOccupied`, `Occupants`, `ForEachOccupant`, `Burn`, `Repair`,
`Damage`, `PlaceOnGround`, `IsDoorOpen`, `DoorState`, `SetColors`, `SetProofs`, `LockDoors`,
`UnlockDoors`, `SetCanBeDamaged`, `SetVisible`, `Freeze`, `SetHeavy`, `SetStrong`, `SetWatertight`,
`SetOnlyDamagedByPlayer`, `SetTaxiLights`, `SetSiren`, `Explode`, `PopBoot`, `WarpPedIn`,
`SetForwardSpeed`, `SetCruiseSpeed`, `SetIdle`, `WanderRandomly`, `AddBlip`...

### 5.3 `Player` (Sanny `Player`)

El jugador 0 es `Player.Local`; `Player.From(index)` para el 1. La mayoría de métodos comprueban
`Game.IsPlaying` y no hacen nada en el menú o durante la muerte, así que puedes llamarlos desde un
`OnTick` sin comprobar el estado a cada frame. `Player.Ped` lo convierte en `Ped` para las
operaciones que no tienen equivalente de jugador. Esta clase cubre dinero, salud, armadura,
buscado, armas, posición, vehículo actual y los estados que el HUD muestra del jugador.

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
| `SetFreeHealthCare(bool)` | `0414` | Hospital gratis. |
| `IncreaseMaxHealth(int)` / `IncreaseMaxArmor(int)` | `055E` / `055F` | Subir máximos. |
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

**Control e invulnerabilidad, por separado.** `SetControl(state)` es el opcode
`SET_PLAYER_CONTROL` (`MakePlayerSafe`): quita el input **y** hace invulnerable. Para quedarte con
una sola mitad:

```csharp
Player.Local.SetControl(false, invulnerable: false);  // congelado, pero se le puede matar
Player.Local.SetControl(false, invulnerable: true);   // igual que SetControl(false)
Player.Local.FreezeInput(true);    // solo input (máscara del pad), dañable
Player.Local.SetProtected(true);   // solo daño: no muere, pero se mueve y usa la cámara
Player.Local.IsInputFrozen;        // ¿input bloqueado?
Player.Local.IsProtected;          // ¿invulnerable?
```

`FreezeInput` no toca los flags de daño y al soltar solo quita su bit, sin rehabilitar un
`SET_PLAYER_CONTROL 0` que haya puesto una misión. `SetProtected` escribe
`CPlayerPed.CanBeDamaged` (`m_bCanBeDamaged`), la puerta que `InflictDamage` y `SetDie` consultan
para el jugador, así que bloquea todo el daño (balas, fuego, explosión, atropello, caída,
ahogarse) sin tocar el input; al apagarlo limpia también los cinco proofs y
`bOnlyDamagedByPlayer` que deja `MakePlayerSafe`. Nada de esto depende de `UiWindow`.
`SetInvincible` no existe como opcode en VC (`012D` está marcado unsupported): ahora es un alias de
`SetProtected` y, en `Ped`, de `SetProofs`.

**Estado legible (10.6).** `MaxHealth` y `MaxArmour` leen los techos de `CPlayerInfo` (`0x143` y
`0x144`, 100 en una partida normal); se suben con `IncreaseMaxHealth` (`055E`) y
`IncreaseMaxArmor` (`055F`) o escribiendo `CPlayerInfo.MaxHealth`/`MaxArmour`. `Zone` devuelve el `ZoneInfo` del
jugador (`Zone.At(Position)`, con nombre, nivel, densidades y `PedGroup`). `Vehicle` es el alias de
`CurrentCar` y `IsOnMission` sigue a `Mission.IsActive`. `CurrentWeapon` lee el slot activo de
`CPed::m_aWeapons` (`m_currentWeapon` en `0x504`, arma en `0x408`), el mismo valor que devuelve
`GET_CURRENT_PLAYER_WEAPON`: vale `WeaponType.Unarmed` cuando no lleva nada en la mano.

### 5.4 `World` (Sanny `World` + `Weather`)

Comandos globales: no necesitan handle ni entidad. Aquí están el clima, la hora y la densidad de
tráfico, la altura del suelo, las explosiones y los fuegos, la limpieza de áreas y las reglas que
afectan a todo el mapa. Son la clase que se llama cuando el cambio no pertenece a un ped ni a un
coche concreto. Casi todos son acciones inmediatas; si necesitas esperar a que algo ocurra, la
condición se consulta aparte o se usa `Wait.Until`.

| Comando | Opcode | Qué hace |
|---|---|---|
| `GetGroundZFor3DCoord(x, y, z)` | `02CE` | Altura del suelo. |
| `ClearArea(x, y, z, radius, particles)` | `0395` | Borra una esfera del mundo. |
| `ClearAreaOfCars(...)` / `ClearAreaOfChars(...)` | `03BA` / `042B` | Borra coches o peds de una caja. |
| `IsAreaOccupied(...)` | `0339` | ¿Hay algo en la caja? |
| `SetCarDensityMultiplier(float)` | `01EB` | Tráfico. |
| `SetPedDensityMultiplier(float)` | `03DE` | Peatones. |
| `SetExtraColors(int, bool)` / `ClearExtraColors(bool)` | `04F9` / `04FA` | Color extra global. |
| `SwitchProcessing(bool)` | `03B7` | Congela IA/física. |
| `SwitchRubbish(bool)` | `03AD` | Basura de la calle. |
| `UnlockAllCarDoorsInArea(...)` | `0591` | Abrir coches en un área. |
| `CreateScriptRoadblock(...)` / `ClearAllScriptRoadblocks()` | `04C0` / `04C1` | Control policial. |
| `ForceRandomPedType(PedType)` | `03DF` | Forzar tipo de peatones. |
| `GetRandomCopInArea(...)` | `0469` | Policía aleatorio. |
| `GetRandomCarOfTypeInArea(...)` | `0327` | Coche aleatorio. |
| `SetAllowHurricanes(bool)` | `057C` | Huracanes. |
| `SetTonightsEvent(ScrollbarMessage)` | `054D` | Evento de la radio. |
| `RemoveAllScriptFires()` | `031A` | Apagar fuegos de script. |
| `RemoveParticleEffectsInArea(...)` | `03AE` | Borrar partículas. |
| `HasGlassBeenShatteredNearby(x, y, z)` | `0523` | Cristal roto cerca. |
| `IsAnyPickupAtCoords(x, y, z)` | `048C` | Pickup en el punto. |
| `AddSetPiece(...)` | `04F8` | Persecución/emboscada. |
| `CreateSwatRope(x, y, z)` | `0503` | Cuerda de SWAT. |

**Curados** (más cómodos): `SetWeather`, `SetWeatherNow`, `ReleaseWeather`, `CurrentWeather`,
`PreviousWeather`, `ForcedWeather`, `GameTimeMs`, `SetTimeScale`, `SetCarDensity`, `SetPedDensity`,
`GroundZ`, `HasLineOfSight`, `Explosion`, `ExplosionNoSound`, `CreateFire`, `ClearArea`, `ClearCars`,
`ClearPeds`, `DrawSphere`, `IsAreaOccupied`, `RandomCar`, `RandomCharInSphere`,
`RandomCarInSphere`, `RandomObjectInSphere`, `Add/Remove`.

**Rutas (E7).** `World.FindPath(start, target, pedestrian = true, maxNodes = 8, ...)` devuelve un
`CPathNode[]` con la ruta de `CPathFind::DoPathSearch` (`0x439070`); el overload con `Car` usa el
tipo de vehículo y su vtable. `PathTypeCar = 0`, `PathTypePed = 1` y `DefaultDistanceLimit =
100000f`; el resultado queda acotado por `maxNodes` (1..64) y vacío fuera del juego o sin ruta.

**Estado del clima (10.5).** `CurrentWeather` lee `CWeather::NewWeather` (el tipo al que el motor
va), `PreviousWeather` lee `OldWeather` (el que se está fundiendo) y `ForcedWeather` el que fijó
`SetWeather` (`Weather.None` cuando no hay ninguno forzado); los tres son `Weather`, no un `short`.

### 5.5 `Text` y `Hud`

`Text` es el sistema de mensajes del juego: usa la fuente nativa y las claves GXT (7 caracteres)
para los textos traducidos, o `Text.Print(string, ...)` para texto arbitrario. El texto libre pasa
por un buffer nativo persistente del SDK, así que el juego nunca se queda con un puntero a un
`string` marshaled. `Hud` es el resto de la interfaz: radar, temporizadores, contadores, ayuda,
rectángulos, sprites, bandas de widescreen y parpadeos. Los dos son estáticos: se llaman por tipo,
sin crear nada, y el HUD se dibuja encima de la escena en cada frame.

```csharp
Text.Print("Mira el blip", 5000);                       // texto libre
Text.Print(GxtKey.M_PASS, 5000);                        // clave GXT
Hud.ShowTimer(1, true);                                 // cuenta atrás
Hud.SetRadarVisible(false);
```

| Comando | Opcode | Qué hace |
|---|---|---|
| `Text.Print(string, ms)` / `PrintNow` / `PrintSoon` | — | Texto libre por `CMessages` (buffer persistente, sin GXT). |
| `Text.Print(GxtKey, ms)` | `00BB` | Mensaje central con clave GXT. |
| `Text.PrintBig(GxtKey, style, ms)` | `00BA` | Estilo grande (misión pasada). |
| `Text.PrintBigQ(GxtKey, ms, style)` | `0217` | Texto grande abajo. |
| `Text.PrintHelp(GxtKey)` | `03E5` | Caja de ayuda. |
| `Text.PrintHelp(string)` / `PrintHelpForever(string)` | — | `CHud::SetHelpMessage` con el buffer del SDK. |
| `Text.PrintHelpForever(GxtKey)` | `0512` | Caja de ayuda persistente. |
| `Text.PrintWithNumber(GxtKey, int, ms, flag)` | `01E4` | Mensaje GXT con número. |
| `Text.PrintWithNumber(string, int, ms)` | — | Texto libre con número (`CMessages`). |
| `Text.Display(x, y, GxtKey)` | `033E` | Texto en una posición de pantalla. |
| `Text.DisplayWithNumber(x, y, GxtKey, int)` | `045A` | Igual con número. |
| `Text.ClearPrints()` / `ClearSmallPrints()` | `00BE` / `03EB` | Borrar mensajes. |
| `Text.ClearThisPrint(GxtKey)` / `ClearThisBigPrint(GxtKey)` | `03D5` / `03D6` | Borrar uno concreto. |
| `Text.SetColor` / `SetScale` / `SetCenter` / `SetWrapX` | `0340` / `033F` / `0342` / `0343` | Formato del texto. |
| `Text.UseCommands(bool)` | `03F0` | Activar el sistema de texto. |
| `Text.LoadMissionText(string)` | `054C` | Tabla GXT de misión (ver aviso abajo). |
| `Hud.SetRadarVisible(bool)` | `0581` | Radar. |
| `Hud.ShowTimer(int, bool[, label])` | `014E` / `03C3` | Temporizador, con etiqueta `string` o `GxtKey`. |
| `Hud.ShowCounter(int, display[, label])` | `0150` / `03C4` | Contador, con etiqueta `string` o `GxtKey`. |
| `Hud.ShowNthCounter(int, CounterDisplay, slot, GxtKey)` | `04F7` | Varios contadores. |
| `Hud.HideTimer(int)` / `HideCounter(int)` | `014F` / `0151` | Quitarlos. |
| `Hud.FreezeTimer(bool)` | `0396` | Congelar el reloj. |
| `Hud.Flash(int)` / `Hud.Flash(HudObject)` | `03E7` | Parpadear un elemento. |
| `Hud.AreWantedStarsFlashing()` | `057B` | ¿Parpadean las estrellas? |
| `Hud.DrawRect(x, y, w, h, r, g, b, a)` | `038E` | Rectángulo (barras/paneles), un frame. |
| `Hud.DrawSprite(slot, x, y, w, h, r, g, b, a)` | `038D` | Sprite de un TXD, un frame. |
| `Hud.SwitchWidescreen(bool)` | `02A3` | Bandas negras. |
| `Hud.SetSpritesDrawBeforeFade(bool)` | `03E3` | Orden de dibujo de los sprites. |
| `Hud.LoadSplash(string)` | `044D` | Pantalla de presentación. |

**Tipado (10.7)**: `Hud.Flash(HudObject)` (Armor/Health/Radar), `Hud.ShowTimer(int, bool,
GxtKey)`, `Hud.ShowCounter(int, CounterDisplay, GxtKey)` y `Hud.ShowNthCounter(...)`; siguen
existiendo las versiones con `string` para texto libre. `FLASH_HUD_OBJECT` solo escribe
`CHud::m_ItemToFlash`: el radar se ve parpadear claro, mientras salud y armadura son un matiz sobre
las barras y al máximo casi no se notan.

> **Aviso: `LOAD_MISSION_TEXT` no es «carga la tabla principal».** VC busca el nombre en la tabla
> de offsets que declara el `main.scm`; si no encaja, `CText::LoadMissionText` puede quedarse en un
> bucle infinito (no es un AV, es un cuelgue). `Text.LoadMissionText(string)` comprueba
> `CText::HasMissionTextOffsets` y lanza `GameplayException` fuera del juego, pero solo debes
> llamarlo con una tabla que tu propio `main.scm` declare; para las claves normales usa
> `Text.Print(GxtKey...)` sin cargar nada.

### 5.6 `Streaming`

El streaming **no es automático** en esta capa: pides, esperas y creas. `Streaming.LoadModel`
devuelve un `Wait` que se compone con `yield return`, de modo que el script se pausa sin bloquear
el juego mientras el modelo termina de cargar. Si creas una entidad sin pedir su modelo antes,
`Ped.Create`, `Car.Create` o `MapObject.Create` lanzan `GameplayException.ModelNotLoaded`. Además
de modelos, aquí se cargan colisiones, interiores, animaciones IFP y modelos especiales de
cutscene; el streaming se libera con `MarkModelAsNoLongerNeeded` o al cerrar el `MissionScope`.
Para un modelo que se reutiliza (por ejemplo, el que un hook de spawn cambia), `KeepLoaded(Model)` lo
pide con `KEEP_IN_MEMORY` y `ReleaseKeepLoaded(Model)` lo libera.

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
`Streaming.KeepLoaded`, `Streaming.ReleaseKeepLoaded`, `Streaming.GetNameOfVehicleModel`.

### 5.7 `Camera`

La cámara de script es un override temporal: **devuélvela** con `RestoreJumpcut` o
`SetBehindPlayer` cuando termine la escena, o el jugador pierde el control para siempre. Desde
aquí se hacen fundidos, sacudidas, miradas a una entidad o a un punto, cámaras fijas y consultas
sobre si un punto está en pantalla. Los cambios de cámara no se acumulan: el último gana, y la
cámara normal solo vuelve cuando se restaura explícitamente o el script termina con limpieza.

**Modo y objetivo (10.6).** `Camera.Mode` lee y escribe `CCam::m_nCamMode` de la cámara activa con
el enum `CameraMode`; el setter solo escribe el campo (no da objetivo ni posición): para una cámara
completa usa `PointAtCar`/`PointAtChar`/`PointAtPlayer`/`SetFixedPosition` y `Restore` al terminar.
`Camera.Target` devuelve la entidad a la que apunta (`CCam::m_pCamTargetEntity`) como `Entity`, o
una entidad inválida cuando no hay objetivo o no es un peatón, un coche o un objeto.

**FOV, mira y modo de arma (11.2).** `Camera.FieldOfView` fija un override persistente de 20 a 150
grados que se aplica a `CDraw.FOV` después de `CGame::Process` (el juego lo sobrescribe cada frame
desde `CCamera::Process`); `ResetFieldOfView()` vuelve al valor del motor y una nueva partida o
carga también lo limpia. `Camera.AimPoint` lee y escribe el punto de mira normalizado
(`CCamera::m_f3rdPersonCHairMultX/Y`, 0..1, por defecto 0.53/0.40) y `ResetAimPoint()` restaura
los valores del motor. `Camera.AimTarget` lee y escribe `m_vecAimingTargetCoors` mediante
`UpdateAimingCoors`. `Camera.SetWeaponMode(CameraMode, minZoom?, maxZoom?)` encola un modo de cámara
de arma (Sniper, RocketLauncher, FirstPerson, M16FirstPerson, HelicannonFirstPerson o Camera),
`ClearWeaponMode()` lo limpia e `IsFirstPersonWeaponMode` consulta si el motor está en primera
persona de arma; los valores fuera de rango lanzan `GameplayException` con el remedio.

**Rayo de puntería (11.4, wrapper).** `Camera.GetAimRay(distance, weaponPos, out source, out target)`
llama a `CCamera::Find3rdPersonCamTargetVector` (0x46F890), la misma función con la que el motor
apunta el disparo del jugador desde la cámara activa y `Camera.AimPoint`: `source` recibe el origen
del rayo proyectado sobre `weaponPos` y `target` el punto a `distance` unidades en la dirección de
mira. Devuelve `true` en el camino normal de tercera persona y `false` mientras el jugador mantiene
pulsado mirar atrás; en ambos casos rellena `source` y `target`. Comprueba el hilo del juego y
rechaza con `GameplayException` una `distance` no finita o <= 0 y un `weaponPos` con NaN/infinito.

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
| `GetAimRay(float, CVector, out CVector, out CVector)` (curado) | `0x46F890` | Rayo de puntería en tercera persona. |
| `SetInFrontOfPlayer()` | `0160` | Delante del jugador. |
| `SetInterpolationParameters(float, ms)` | `0161` | Suavizado. |
| `SetGenerateCarsAround(bool)` | `0162` | Tráfico alrededor de la cámara. |
| `SwitchLift(bool)` / `SwitchSecurity(bool)` | `0163` / `0164` | Cámaras especiales. |
| `GetDebugCoordinates()` / `GetDebugPointAt()` | `0165` / `0166` | Cámara de debug. |

### 5.8 `Blip`

Un blip es una entrada del radar ligada a una entidad, a una coordenada o a un contacto. Se crea
con `Blip.AddForPed`, `AddForCar`, `AddForCoord` o `AddForContactPoint`, y se configura con color,
icono, escala y dónde se muestra (radar, mapa o ambos). **Quítalo siempre** con `Remove()`: es la
fuga clásica de un mod, porque el juego no lo borra al desaparecer la entidad. El juego marca la
traza como libre al frame siguiente, así que un blip recién creado puede responder
`Exists = false` hasta el siguiente frame.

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

**No hay enumeración de blips (10.5).** El array `CRadar::ms_RadarTrace` (32 huecos) se puede leer,
pero `ClearBlip`/`ChangeBlip*` no reciben el hueco: exigen el handle completo
`(contador << 16) | hueco` y el contador no está expuesto con una dirección verificada. Devolver
handles inventados que fallan en silencio sería peor que no tener la consulta, así que se conserva
el handle que devuelve el `Add`.

### 5.9 `Clock`, `Stats`, `GameRules`

Tres clases estáticas que no crean nada: se llaman por tipo desde cualquier `Script` o evento. El
reloj marca la hora y el tiempo de juego; las estadísticas son los contadores que el juego guarda
para el menú y el 100 %; y las reglas globales cambian cómo se comporta la partida entera (buscado,
tráfico, riñas, guardado). Ninguna necesita handle ni limpieza, pero varias solo tienen efecto
mientras el jugador está en partida.

- **`Clock`**: el reloj del juego, no el del sistema. `GetGameTimer()` (`00BE`) devuelve
  milisegundos de juego; `GetTimeOfDay(out h, out m)` (`00C0`) lee la hora;
  `SetTimeOfDay(h, m)` (`00C1`) la fija; `GetMinutesToTimeOfDay(h, m)` (`00C2`) calcula cuánto
  falta. Al cargar partida el reloj puede retroceder, por eso `Wait.Ms` usa un reloj monótono.
- **`Stats`**: los contadores del menú de estadísticas y del 100 %. `RegisterMissionPassed(GxtKey)`,
  `GetProgressPercentage()`, `PlayerMadeProgress(int)`, `RegisterJumpDistance/Height/Flips/Spins`,
  `AddMoneySpentOnWeapons/Clothes/Property`, `RegisterHighestScore`, `RegisterFastestTime`,
  `RegisterBestPosition`, `RegisterLifeSaved`, `RegisterCriminalCaught`,
  `RegisterFireExtinguished`, `RegisterPassengerDroppedOffTaxi`, `RegisterMoneyMadeTaxi`,
  `SetPropertyAsOwned`, `SetTotalNumberOfMissions`, `SetTotalNumberOfKillFrenzies`... Varias
  suman al progreso; no las llames dos veces para el mismo evento.
  Vice City no tiene un `GetStatValue(indice)` como San Andreas: los contadores son globales
  sueltos, así que la capa expone propiedades tipadas (`PeopleKilledByPlayer`, `CarsExploded`,
  `ProgressMade`…) en vez de un índice que no existe.
- **`GameRules`**: las reglas globales de la partida. `IsPcVersion()`, `IsFrench()`, `IsGerman()`,
  `IsAustralian()`, `AreMeasurementsInMeters()`, `GetCollectablesCollected()`,
  `SetMaxWantedLevel(int)`, `SetWantedMultiplier(float)`, `SetPoliceIgnorePlayer(Player, bool)`,
  `SetEveryoneIgnorePlayer(Player, bool)`, `SetRiotIntensity(int)`, `SetFreeResprays(bool)`,
  `SetAllCarsCanBeDamaged(bool)`, `SetAllTaxisHaveNitro(bool)`, `SetCharsChatting(Ped, Ped, ms)`,
  `SetThreatForPedType(PedType, int)`, `ClearThreatForPedType(PedType, int)`,
  `ActivateSaveMenu()`, `HasSaveGameFinished()` (ojo: en partida nueva devuelve `True`).
- **`SaveGame` (11.3)**: título de las ranuras de guardado en lugar del `ITBEG` del juego
  ("Al principio..."). `SaveGame.Title` se aplica a cada guardado que haga el juego mientras esté
  puesto (`C_PcSave::SaveSlot` se engancha de forma perezosa, parchea el fichero y su checksum
  aditivo y refresca `PopulateSlotInfo`); `SetSlotTitle(slot, title)` parchea un save existente;
  `SlotTitle(slot)`/`TryGetSlotTitle(slot, out title)` lo leen y `GetSlotPath(slot)` devuelve la
  ruta. Las ranuras van de 0 a 7 (`GTAVCsf1..8.b`) y el título admite 1..22 caracteres imprimibles;
  los errores (ranura, título, fichero ausente/corrupto) lanzan `GameplayException` con la
  solución. `Title = null` devuelve el texto original del juego.

### 5.10 `MapObject` (Sanny `Object`), `Pickup`, `ScriptFire`, `Sphere`

Cuatro clases para cosas que no son peds ni vehículos: objetos del mapa con física, recogibles,
fuegos de script y esferas de detección invisibles. Las cuatro crean algo que el juego posee, así
que hay que borrarlo o marcarlo como no necesario al terminar; el `MissionScope` lo hace solo si
los creaste dentro. `MapObject` y `Pickup` necesitan el modelo cargado antes de crearse.

- **`MapObject`**: un objeto del mapa con física y rotación (cajas, vallas, muebles, rampas).
  `Create(Model, x, y, z)` (`0107`) requiere el modelo cargado; `CreateNoOffset` lo coloca exacto.
  `SetCoordinates`, `GetCoordinates`, `SetHeading`, `GetHeading`, `SetVelocity`, `AddToVelocity`,
  `FreezePosition`, `Rotate`, `Slide`, `PlaceRelativeToCar`, `SetRotation`, `Locate3D`,
  `IsInArea3D`, `HasCollidedWithAnything`, `MakeTargetable`, `SetRecordsCollisions`, `DontRemove`,
  `SetAreaVisible`, `SortOutCollisionWithCar`, `GetOffsetInWorldCoords`. Curados: `Delete`,
  `MarkAsNoLongerNeeded`, `Position`, `Heading`, `IsValid`.
  **Estado y daño (10.4).** `IsStatic` y `HasCollision` leen los bits de `CEntity` (`0x51` bit 2 y
  bit 0); `Create` deja el objeto estático y con colisión, y `SetDynamic`/`SetCollision` los
  cambian. `Damage(float)` y `Break()` llaman al nativo `CObject::ObjectDamage` (0x4E0990), que es
  lo que el motor ejecuta cuando algo golpea el objeto. **Vice City no guarda salud de objetos**:
  el resultado depende de la columna *collision damage effect* de `data/object.dat` y de
  `amount * m_fCollisionDamageMultiplier > 150`; un modelo destructible (`woodenbox`, `cardbox`,
  `trafficcone`…) reproduce su efecto y desaparece, y uno sin efecto ignora el golpe. `Break()` es
  el golpe máximo (1000), lo más parecido al `BREAK_OBJECT` de San Andreas, que VC no tiene. No hay
  `Health`/`SetHealth` ni `AttachTo` entre objetos: para algo que siga a otro, guarda el offset y
  llama a `SetPosition` cada frame. `Velocity` y `TurnSpeed` son la velocidad lineal y angular;
  `ApplyForce`, `ApplyImpulse`, `ApplyTurnForce` y `ApplyTurnImpulse` (E7) aplican fuerzas e
  impulsos sobre la misma `CPhysical` del objeto.
- **`Pickup`**: un recogible: arma, dinero, salud, ropa, propiedad o protección.
  `Create(Model, PickupType, x, y, z)`, `CreateWithAmmo(...)`, `CreateMoney(x, y, z, cash)`,
  `CreateClothes(...)`, `CreateProtection(...)`, `CreateForSaleProperty(...)`,
  `CreateLockedProperty(...)`. Curados: `Remove`, `Exists`. Si no lo recoge el jugador, queda en el
  mundo hasta que lo borres.
  **Consultar la tabla (10.5).** `Pickup.Count`, `All()` (asigna un array) y
  `ForEach(PickupVisitor)` (sin asignar por recogible) recorren los 336 huecos de
  `CPickups::aPickUps` y devuelven solo los activos. `TryGetAt(slot, out pickup)` envuelve uno y
  `Slot`, `IsActive`, `Model` y `Position` lo describen. El handle de VC codifica el hueco y un
  contador (`slot | (m_nIndex << 16)`), que es lo que valida `CPickups::GetActualPickupIndex`; la
  capa lo reconstruye para que `Remove` funcione sobre un recogible encontrado.
- **`CustomPickup` + `PickupOptions`**: un recogible **gestionado**: tú eliges el modelo, el color y
  el tamaño del aura, el radio de recogida, el efecto, el blip y si reaparece (y cuándo). El objeto
  se crea con `CPickups::GenerateNewOne` para que un arma tenga su objeto extra y las banderas
  correctas, pero el `PickupManager` lo saca de la tabla nativa y controla el ciclo de vida: aura
  propia, comprobación de distancia en `GameTicking`, efecto, callbacks y temporizador de reaparición.
  No hay un hilo ni un temporizador por recogible.

  ```csharp
  yield return Streaming.LoadModel(Model.Find("health"));

  CustomPickup health = CustomPickup.SpawnAt(position, new PickupOptions
  {
      Kind = PickupKind.Health,
      Radius = 2.5f,                                  // radio propio, en unidades
      AuraColor = new CRGBA(255, 40, 40),             // aura roja
      Respawn = TimeSpan.FromSeconds(30),             // null = nunca reaparece
      Blip = BlipColor.Red,
      OnCollected = p => Text.Print("+salud", 2000),
  });

  // También acepta una corrutina, con Wait y el resto del catálogo:
  // OnCollectedRoutine = p => MyHandler(p)
  ```

  `Kind` es `PickupKind.Weapon(arma, munición)`, `Money(cantidad)`, `Health`, `Armour`,
  `Collectable(recompensa)` o `None` (solo callback). Si no pones `Model`, la capa usa `health`,
  `bodyarmour`, `Money` o `package1`; para un arma sí hace falta el modelo (`WeaponModel.M4`, por
  ejemplo) y cargarlo antes. `Remove()` es idempotente, `RespawnNow()` lo revive y
  `IsAlive`/`IsCollected`/`HasBeenCollected`/`Position`/`Radius` se pueden consultar (y mover) en
  caliente. `Persistent` re-crea el recogible tras cargar una partida o empezar una nueva; por
  defecto es `false`, así que un pickup de misión desaparece con el mundo aunque no lo hayas
  recogido. `CanCollect` es una condición opcional que se evalúa en cada tick mientras el jugador
  está dentro del radio: si devuelve `false`, el recogible se queda en el mundo. Sin ella se aplica
  la regla nativa: la salud solo se recoge por debajo de `CPlayerInfo.MaxHealth`, la armadura por
  debajo de `MaxArmour` y el resto siempre (`p => false` lo bloquea, `p => true` lo permite aunque
  estés al máximo). El `MissionScope` lo borra al cerrar si lo creaste
  dentro. La tabla nativa tiene 336 huecos y la comprobación de distancia es 3D; el color del aura
  nativo de VC depende del modelo, por eso `AuraColor` se dibuja aparte. El manager también
  reproduce el giro y la escala que `DoPickUpEffects` aplica al modelo, y pinta el aura con el mismo
  patrón: dos anillos que se alternan cada 512 ms y cuatro estrellas que suben por el eje del
  modelo, así que se ve y se mueve como un pickup normal.
- **`ScriptFire`**: un fuego creado por el script, distinto de los incendios del motor.
  `Create(x, y, z)`, `CreateCarFire(Car)`, `CreateCharFire(Ped)`. Curados: `Remove`, `Exists`.
  Se apaga solo con el tiempo o al borrarlo; no esperes a que el juego lo limpie.
- **`Sphere`**: una esfera de detección **invisible**, no un dibujo. `Create(x, y, z, radius)`
  (`03BC`) registra la esfera para condiciones como «¿hay algo dentro?»; `Draw(...)` (`03BD`)
  dibuja una esfera de debug. Curados: `Sphere.Remove`, `Sphere.Exists`. Úsala para triggers de
  misión y dibújala solo mientras ajustas el radio.

### 5.11 `Audio`, `Fx`, `Txd`, `Hud` (dibujo)

Cuatro clases de soporte para la presentación: sonido de misión y radio, efectos visuales, texturas
y el dibujo del HUD. `Audio` y `Fx` son efectos que el juego reproduce o anima por su cuenta; tú
solo los disparas. `Txd` y `Hud` sí requieren que gestiones recursos y orden de dibujo, porque el
HUD se pinta cada frame y un sprite o textura mal liberado se nota en el siguiente.

- **`Audio`**: el sonido de misión, la radio y los avisos. `LoadMissionAudio(slot, string)`,
  `HasMissionAudioLoaded(slot)`, `PlayMissionAudio(slot)`, `HasMissionAudioFinished(slot)`,
  `ClearMissionAudio(slot)`, `SetMissionAudioPosition(slot, x, y, z)`, `PlayMissionPassedTune(id)`,
  `SetRadioChannel(channel, ms)`, `SetMusicDoesFade(bool)`, `PlayAnnouncement(track)`,
  `PoliceRadioMessage(x, y, z)`, `LoadEndOfGameTune()`, `PlayEndOfGameTune()`,
  `StopEndOfGameTune()`. Los slots son fijos: carga uno, úsalo y límpialo antes de reutilizarlo.
  `PlaySfx`/`PlayLoop` aceptan `ScriptSound` (tabla de sonidos de script) además del id crudo.
  **Sonidos de menú (10.7):** no hay opcode; `Audio.PlayFrontEndSound(FrontEndSound)` llama a
  `cDMAudio::PlayFrontEndSound` (0x5F9960), el mismo camino de los menús
  (`HighlightOption=195`, `EnterOrAdjust=196`, `Back=197`, `Fail=198`). Fuera del juego lanza
  `GameplayException` en vez de tocar la dirección.
  **Controles sin opcode (E7):** `SetEffectsMasterVolume`, `SetMusicMasterVolume`,
  `SetEffectsFadeVolume`, `SetMusicFadeVolume` (0..127), `SetRadioInCar`, `PlayFrontEndTrack`,
  `StopFrontEndTrack` e `IsMp3RadioAvailable` llaman a `cDMAudio` con la guarda de imagen del juego.
- **`Fx`**: efectos de un frame cuyo dueño es el juego. `Explosion(pos, ExplosionType)` (`020C`),
  `ExplosionNoSound`, `BigGunFlash(...)`, `MovingParticle(ParticleObject, ...)` (`039D`),
  `Particle(ParticleType, ...)` (`0437`), `Corona(...)` (`024F`), `WeaponshopCorona(...)`
  (`04D5`). No intentes conservarlos ni moverlos después: si necesitas algo persistente, crea el
  efecto cada frame. **Ojo con las dos tablas:** `CREATE_SINGLE_PARTICLE` indexa `ParticleType`
  (`Spark=0`, `Smoke=20`, …) y `ADD_MOVING_PARTICLE_EFFECT` indexa `ParticleObject`
  (`PavementSteam=0`, `DarkSmoke=4`, …); no son intercambiables.
- **`Txd`**: diccionarios de texturas para sprites y fuentes. `LoadDictionary(string)`,
  `LoadSprite(slot, string)`. Los nombres son de 7 caracteres, como en el juego. Curado:
  `Txd.Remove()`. Carga el TXD antes de dibujar el sprite y libera ambos al cerrar la UI.
- **`Hud`**: ver §5.5. Para una UI propia usa `Hud.DrawRect`/`DrawSprite` o el overlay D3D8; para
  un menú con ratón, `UiMode` + `Game.Mouse` (probado en partida). El dibujo del HUD va en
  `GameEvents.DrawHud`, no en `OnTick`, para que aparezca en el orden correcto.

### 5.12 `Zone`, `Roads`, `Pad`, `Phone`, `Gang`, `Garage`

Seis clases de mundo que no son entidades: zonas, nodos de carretera, mando, teléfono, bandas y
garajes. Son las que usan las misiones para saber dónde está el jugador, mover la IA por la ciudad
o abrir una puerta de garaje. Casi todas son globales o tablas del juego, así que un cambio afecta
a toda la partida y no solo a tu escena; comprueba el estado antes de tocarlas.

- **`Zone`**: los límites y nombres de las zonas del mapa. `Zone.At(pos)` y `Zone.NameAt(pos)` usan
  `ZoneKey` (`info.zon`); los opcodes de zona (`IsInZone`, `IsPlayerInZone`) usan `NavZoneKey`
  (`navig.zon`). **No los cruces**: un `ZoneKey` en `IS_PLAYER_IN_ZONE` cae en AV (`0x004DD75A`).
  `Zone.SetCivilianCarInfo(...)` es la tabla de coches civiles por zona.
  El `ZoneInfo` de `At` incluye `CarDensity` y `PedDensity` (el hueco de día o de noche, según la
  hora) y `PedGroup`, el grupo de `pedgrp.dat` que la zona usa; `Zone.PedGroupAt(pos)` lo devuelve
  sin construir el snapshot. La tabla `ms_pPedGroups` de `CPopulation` no tiene dirección
  verificada, así que para cambiar qué skins salen se usa `Zone.SetGroup(NavZoneKey, DayOrNight,
  pedGroup)`, que es el opcode del juego, no una copia propia.
  **Zonas de audio (E7):** `Zone.AudioZoneAt(pos)`, `AudioZoneNameAt(pos)`, `AudioZoneIndexAt(pos)`,
  `AudioZoneByIndex(index)` y `AudioZoneCount` resuelven `CTheZones::FindAudioZone`
  (`0x4DC370`) y `AudioZoneArray` (`0x9787B8`); `ZoneAudioInfo` es una foto de la zona de
  navegación apuntada, no un puntero vivo.
- **`Roads`**: la red de nodos de tráfico y de peatones. `GetClosestCarNode`,
  `GetClosestCarNodeWithHeading`, `GetClosestPedNode`, `GetNthClosestCarNode`,
  `GetClosestStraightRoad`, `SwitchOn`/`SwitchOff`, `SwitchPedOn`/`SwitchPedOff`,
  `IsAreaOnScreen`, `AddRoutePoint`, `RemoveRoute`... Responde a «¿dónde está la carretera más
  cercana y hacia dónde va?», que es lo que necesita una IA para conducir.
- **`Pad`**: el estado del mando y de los ejes analógicos. `GetControllerMode()`,
  `GetPositionOfAnalogueSticks(...)`, `IsInCarFireButtonPressed()`, `SetDrunkInputDelay(PadId, ms)`.
  Para teclas concretas usa `Game.Input` (`IsKeyDown` / `IsKeyJustPressed`); esta clase es para
  leer el mando como lo lee el juego.
- **`Phone`**: el teléfono público de una misión. `Phone.Grab(pos)` y `phone.TurnOn()/TurnOff()`;
  el timbre de la cabina es una fase de 1880 ms de `CPhoneInfo::Update`, no la reutilización del
  handle (ver [`gameplay-implementacion.md`](gameplay-implementacion.md) §5.22).
- **`Gang`**: las tablas globales de cada banda. `Gang.SetPedModels`, `SetCarModel`, `SetWeapons`,
  `SetAttackPlayerWithCops`... Cambian qué peds y coches genera el tráfico; para una misión normal
  no hace falta y el cambio se queda hasta que lo restaures.
- **`Garage`**: una puerta de garaje con su tipo y su cámara. `Garage.Create(...)` no se puede
  borrar en VC; se abre/cierra y se cambia de tipo con los métodos existentes. Curado:
  `NoSpecialCameraForThisGarage()`. Si la escena termina, cierra la puerta antes de salir.

### 5.13 `Cutscene`, `CutsceneObject`, `ObjectPath`, `CardDecks`, `Debugger`

Cinco clases para escenas y depuración: cutscenes completas, objetos animados dentro de una
cutscene, rutas de objetos, barajas de cartas y el depurador de líneas. Una cutscene bloquea el
control del jugador y tiene su propio ciclo (`Load`, `Start`, `HasFinished`, `Clear`), así que se
encadena con `Wait` y se limpia siempre al terminar. `ObjectPath` sigue en estado `Generated`:
falta una ruta grabada por una misión para validarlo en partida.

- **`Cutscene`**: una cutscene de `cuts.img`. `Load(name)` (`0390`), `Start()` (`0391`),
  `HasFinished()` (`0392`), `GetTime()` (`0393`), `WasSkipped()` (`0394`), `Clear()` (`0395`),
  `SetOffset(x, y, z)`, `LoadUncompressedAnim(name)`, `SetAnimToLoop(name)`, `DisableShadows()`,
  `CreateDustEffectForHeli(...)`. `Load`/`Start` son **Verified** en partida. Carga antes de
  arrancar y llama a `Clear` al terminar, incluso si el jugador la salta.
- **`CutsceneObject`**: un objeto que solo existe dentro de una cutscene.
  `Create(Model)`, `SetAnim(name)`, `AttachToBone(CutsceneObject, Bone)`, `AttachToVehicle(Car)`.
  El wrapper curado `AttachToComponent` valida el nombre del componente y lanza `GameplayException`
  con la lista real (el opcode peta si el nombre no existe). Los nombres de hueso son los del
  `.dff`, no los del `.ifp`.
- **`ObjectPath`**: una ruta predefinida para mover un objeto. `Initialise(pathId, width)`,
  `Start(MapObject)`, `SetPosition(float)`, `SetSpeed(float)`, `Clear()`. Sigue `Generated`:
  falta una ruta grabada por una misión. No lo uses como sustituto de una tarea de `Ped`.
- **`CardDecks`**: la baraja de cartas de una misión. `Shuffle(type)`, `FetchNextCard()`.
  Devuelve la siguiente carta y avanza el mazo; no hay forma de rebobinar, así que guarda el
  estado si la escena puede repetirse.
- **`Debugger`**: el depurador de líneas del juego. `Enable()`, `Disable()`, `Line(f1..f6)`;
  **Verified** en partida. Sirve para dibujar líneas y comprobar posiciones; quítalo en producción.

### 5.14 `Restart`, `Mission`, `TaxiShortcut`, `KillFrenzy`, `StuckCarCheck`, `CarGenerator`

Seis clases para montar el flujo de una misión: puntos de reaparición, el estado de la misión,
atajos de taxi, frenesíes, avisos de coche atascado y generadores de vehículos. Son estáticas o
globales, no entidades que se crean y se borran, y muchas siguen el ciclo de la partida. Úsalas
cuando tu script necesite que el juego reaccione (morir, fallar, reaparecer), no para mover objetos.

- **`Restart`**: los puntos de reaparición y el override del siguiente. `AddHospital(x, y, z, heading)`,
  `AddPolice(...)`, `OverrideNext(...)`; curado `Restart.CancelOverride()`. Cambia dónde reaparece
  el jugador tras morir o ser detenido; si no lo cancelas, el override sigue activo.
- **`Mission`**: el estado de la misión interna. `LoadAndLaunchInternal(index)`; curados `Finish`,
  `Fail`. Marca el resultado para que el juego muestre «misión pasada» o «fallida» y actualice el
  progreso; no lo llames dos veces por el mismo final. **Estado legible (10.6).** `IsActive` llama
  al nativo `CTheScripts::IsPlayerOnAMission` (0x44FE30), el mismo que consulta el motor;
  `Name` devuelve el nombre del hilo de misión activo o vacío (VC no guarda nombres en `main.scm`:
  su tabla solo tiene offsets y `CRunningScript::Init` escribe `"noname"`); `Start(index)` es el
  alias de `LoadAndLaunch` y `End()` el de `Finish`; `SetObjective(texto)`/`ClearObjective()` son la
  caja de ayuda de `Text` (HUD), no un campo del motor. `MISSION_HAS_FINISHED` solo actúa si el hilo
  que llama tiene `m_bIsMissionScript`, así que desde un plugin `Finish`/`End` es un no-op.
- **`TaxiShortcut`**: el viaje en taxi de una misión. `SetUpTaxi(...)`, `SetPickupPoint(...)`,
  `SetDropoffPointForMission(...)`, `ClearTaxi()`. Define los dos puntos y limpia el taxi al
  terminar la carrera; sin `ClearTaxi` el pasajero puede quedarse esperando.
- **`KillFrenzy`**: el frenesí de matar. `Start(GxtKey, WeaponType, ms, targets, Model x4, beta)`,
  `ReadStatus()`. Arranca el contador y devuelve si sigue activo o ha terminado; el tiempo va en
  milisegundos y los modelos son los cuatro tipos de objetivo.
- **`StuckCarCheck`**: el aviso de coche atascado. `Add(Car, distance, ms)`, `IsCarStuck(Car)`,
  `Remove(Car)`. Registra un coche con su radio y su tiempo; consulta `IsCarStuck` y quita el
  registro con `Remove` al terminar la escena.
- **`CarGenerator`**: un punto de generación de vehículos del mapa. `Create(...)` (12 argumentos),
  `Switch(int)`; curado `CarGenerator.Exists`. No crea el coche al instante: el juego lo genera
  cuando el jugador se acerca, así que no cuentes con él en el mismo frame.
  **Listar la tabla (10.5).** `CarGenerator.Count` lee `CTheCarGenerators::NumOfCarGenerators`
  (0x975360), `At(index)`, `TryGet`, `All()` y `ForEach(CarGeneratorVisitor)` recorren el array
  global (índice = handle) y `Model`, `Position` e `IsEnabled` describen uno. Un modelo negativo
  significa «elige un coche de la zona» y `Model` devuelve un modelo inválido. VC no tiene un
  comando para borrar un generador: se crea una vez y se apaga con `Switch(0)`.

### 5.15 Vehículos especiales: `Boat`, `Heli`, `Plane`, `Tank`, `Rc`

Estas clases no tienen wrappers generados: sus comandos están **curados** sobre `Car`, porque el
vehículo ya existe y solo cambia la tarea. Se usan cuando el script necesita que un barco atraque,
un helicóptero sobrevuele un punto o un tanque detone lo que pise. La entidad sigue siendo un
`Car`: estas clases solo le mandan una orden específica del subtipo, así que comprueba el modelo
antes y no las uses con un coche normal.

- **`Boat`**: `Goto(Car, CVector)`, `Stop(Car)`, `Anchor(Car, bool)`, `SetCruiseSpeed(Car, float)`.
  Solo tiene sentido con un modelo de barco; `Anchor` lo deja quieto en el agua.
- **`Heli`**: `GotoCoords(Car, CVector, speed)`, `SetOrientation(Car, grados)`,
  `ClearOrientation(Car)`, `SetStabiliser(Car, bool)`, `FireHunterGun(Car)`,
  `MakeComeCrashingDown(Car)`. `FireHunterGun` solo dispara si el modelo tiene cañón.
- **`Plane`**: `GotoCoords(Car, CVector, speed)`. El avión vuela hacia el punto; no es una tarea de
  conducción y no respeta semáforos ni coches.
- **`Tank`**: `SetDetonateCars(Car, bool)`. Activa que el tanque explote los vehículos que aplasta.
- **`Rc`**: `GiveCar(CVector, heading)`, `GiveModel(Model, CVector, heading)`, `RemoveBuggy()`,
  `BlowUpBuggy()`, `SetDetonate(bool)`, `SetDetonateOnContact(bool)`. El RC se controla aparte; si
  no lo retiras con `RemoveBuggy`, sigue en el mundo al terminar la escena.

### 5.16 Variables globales del `main.scm`: `ScriptGlobals`

Las globales del script (`$n`) son un array fijo dentro de `CTheScripts::ScriptSpace`: `$n`
vive en el offset `n * 4`, la primera válida es `$2` y el tamaño (la última que cabe) lo declara
el `main.scm` en su cabecera. El juego guarda ese espacio entero en la partida, así que una
variable de aquí persiste al guardar y cargar sin ficheros propios.

`ScriptGlobals` es el acceso fácil y validado:

```csharp
int stage = ScriptGlobals.GetInt(300);       // $300
ScriptGlobals.SetInt(300, stage + 1);
float f = ScriptGlobals.GetFloat(301);       // el mismo slot como float
ScriptGlobals.SetFloat(301, 1.5f);

int last = ScriptGlobals.LastSlot;           // $8583 con el main.scm original, $12800 con 51.204
bool ok = ScriptGlobals.IsValidSlot(300);    // no deja escribir fuera del espacio
```

- `GetInt`/`SetInt`/`GetFloat`/`SetFloat` lanzan `GameplayException` si no hay partida o si el
  slot se sale del espacio de variables (escribir fuera machaca el bytecode del script).
  `TryGetInt`/`TrySetInt`/`TryGetFloat`/`TrySetFloat` devuelven `false` en vez de lanzar.
- `VariableSpace` es el tamaño en bytes leído de la cabecera; `LastSlot` la última global válida
  (limitada a `$16383`, el máximo del argumento de 16 bits del SCM).
- `IsSafeSlot(slot)` dice si el slot queda por encima del espacio del `main.scm` original
  (`$8584` en adelante): la zona que el script original no puede referenciar y la recomendada
  para un mod. No garantiza que un `main.scm` custom no la use.

**Con nombre (estilo `SCM.bind` de CLEO Redux).** `Claim` reclama un slot y `Bind` devuelve un
conjunto con nombre. El registro es por proceso: si otro plugin de GTABridge ya reclamó el slot,
`Claim`/`Add` lanzan con el nombre del dueño en vez de dejar que se pisen en silencio.

```csharp
private static readonly ScriptBindings Vars = ScriptGlobals.Bind("MiMision")
    .Add("stage", 300)
    .Add("flag_a", 301);

protected override IEnumerator Main()
{
    yield return Wait.Until(() => Game.IsPlaying);

    Vars["stage"].Value = 2;          // $300
    int stage = Vars["stage"].Value;
    Vars["flag_a"].FloatValue = 1.5f; // $301 como float
}
```

`Claim(owner, name, slot)` devuelve un `ScriptVariable` suelto para una sola variable.
`ScriptVariable.Value`/`FloatValue` leen y escriben con la misma validación.

**Qué significa "reclamar" (y qué no).** El slot ya existe siempre; reclamarlo no lo crea. El
registro de GTABridge evita choques entre plugins, pero no conoce las variables del script del
juego. Para una variable nueva de un mod: usa un slot por encima de `$8583`
(`IsSafeSlot`), o declara el `$n` en el `main.scm` si controlas su fuente. Los `$300-$303` de un
`main.scm` normal son del juego. Si necesitas una marca que sobreviva a la partida y distinga
lo tuyo de una variable ajena, guarda una **marca** en los 24 bits altos y el valor en el byte bajo
(por ejemplo `0x47564200 | valor`): si el slot contiene otra cosa, es del juego o de otro mod y no
lo escribas.

Cada slot guarda un `int` (4 bytes). `GetFloat`/`FloatValue` leen esos mismos 4 bytes como
IEEE 754; el juego no distingue tipos, igual que `$var` y `$var@` en Sanny.

### 5.17 `UiWindow<TForm>` — una ventana WinForms sobre el juego

Una ventana externa (como la consola, pero un formulario diseñado en Visual Studio) para menús,
mapas e inventarios. El mod diseña un `Form` normal (`MainForm.cs` + `MainForm.Designer.cs`) y el
SDK se encarga del resto: el hilo STA, `WS_EX_NOACTIVATE` para que un clic nunca le quite el foco
al juego, la posición anclada al área cliente de la ventana del juego, `UiMode` (cursor visible,
look detenido), el control del jugador y la restauración en todas las salidas (muerte, arresto,
cargar partida, volver al menú).

```csharp
public sealed class Plugin : VCPlugin, IPlugin
{
    public void OnTick()
    {
        UiWindow<MainForm>.Toggle(Keys.NumPad7);            // NUM7 la abre y la cierra
        UiWindow<MainForm>.Update();                        // cola, cierres y posición

        if (UiWindow<MainForm>.IsOpen)
        {
            // Datos tipados en un solo objeto: sin métodos con firmas enormes.
            UiWindow<MainForm>.Channel<Snapshot>().Send(
                new Snapshot(Player.Local.Health, Game.PlayerInfo.Money));
        }
    }

    public void Shutdown() { UiWindow<MainForm>.Shutdown(); }
}

// MainForm.cs, diseñado en Visual Studio: se suscribe una vez y recibe en su propio hilo.
public MainForm()
{
    InitializeComponent();
    UiWindow<MainForm>.Channel<Snapshot>().Received += s =>
    {
        healthLabel.Text = s.Health.ToString("0");
        moneyLabel.Text = s.Money.ToString();
    };
}

private void money_Click(object sender, EventArgs e)
{
    // Se ejecuta en el hilo del juego y devuelve el resultado a la ventana.
    int money = UiWindow<MainForm>.InvokeInGame(() =>
    {
        Game.PlayerInfo.Money += 1000;
        return Game.PlayerInfo.Money;
    });
    moneyLabel.Text = money.ToString();
}
```

- `Update()` se llama cada frame desde `OnTick` (en un `Script`, dentro del bucle de espera); es
  la que **ejecuta la cola**: sin `Update()` `RunInGame`/`InvokeInGame` no corren, `RequestClose()`
  no cierra y el cierre por muerte, carga o front-end no ocurre. No abre ni cierra la ventana: para
  la tecla están `Toggle(Keys)` (o `Tick(Keys)`, que hace las dos cosas) y, para elegir tú el
  momento, `Toggle()`, `Open()` y `Close()`. `Tick()` es el nombre antiguo de `Update()`.
- `Open`/`Close`/`Toggle`/`IsOpen`/`RequestClose` y `Shutdown` la controlan por código.
- `Margin` y `Corner` (`UiCorner`) la colocan. `Corner` acepta `TopLeft`, `TopRight`,
  `BottomLeft`, `BottomRight`, `TopCenter`, `BottomCenter` y `Center`; `Margin` separa del borde y
  `Offset` desplaza la esquina elegida. Para centrarla:
  `UiWindow<MainForm>.Corner = UiCorner.Center;`. `Position` fija un punto exacto en píxeles del
  área cliente (manda sobre esquina, margen y `Offset`). En todos los casos acompaña a la ventana
  del juego cuando se mueve.
- `ClickThrough = true` la convierte en HUD: layered y transparente al mouse, así cada clic va al
  juego; sin `UiMode` y sin quitarle el control al jugador (sus botones no se pueden pulsar).
- `FreezePlayer` (true por defecto) le quita el input al jugador mientras está abierta: sin WASD,
  sin salto, sin disparo y sin cámara. Usa la máscara del pad (`CPad.SetDisablePlayerControls`, el
  mismo `CPad.DisablePlayerControls` que el juego mira en cada `Get*`), así que el ped queda
  **quieto pero dañable**: se le puede disparar, atropellar o matar con la ventana abierta. Es lo
  que quiere un menú de depuración y no rompe una misión en la que lo abras. Al cerrar solo se
  limpia el bit de esta ventana, nunca el que puso una misión con su propio `SET_PLAYER_CONTROL 0`.
- `ProtectPlayer` (false por defecto) añade invulnerabilidad: `SET_PLAYER_CONTROL 0` →
  `CPlayerInfo::MakePlayerSafe(true)`, que deja al ped bullet/fire/explosion/collision/melee proof y
  con `m_bCanBeDamaged = false`, así que `ExplodeHead` (1000 de daño de sniper) o una salud a 0 no
  empiezan la muerte hasta que se cierra. También para a la policía y apaga fuegos y proyectiles
  alrededor. Para una pausa de verdad, no para un menú que tiene que matar: con esto activo hay que
  cerrar la ventana o devolver el control para el golpe. Implica el congelado del input.
- `KeepOpenOnDeath` (false por defecto): al morir o ser arrestado la ventana **no se cierra**; se
  queda sobre el Wasted/Busted y, cuando el jugador reaparece, `Update()` vuelve a coger el cursor y
  a congelar el input (línea `re-armed after death` en el log). Una carga de partida o la vuelta al
  menú la cierran igual. Con los valores por defecto el jugador puede morir con el menú abierto, así
  que un menú de depuración que mata no necesita nada más.
  Lo mismo vale para cualquier opcode del juego: `Post` ejecuta en el hilo de la ventana; usa
  `RunInGame`/`InvokeInGame`.
- **Fondo transparente.** Un formulario de nivel superior no admite `BackColor = Color.Transparent`;
  el fondo transparente es un `TransparencyKey` igual al `BackColor` del formulario (ventana
  layered con clave de color). El par se pone en la rejilla de propiedades o, en el Designer de
  GTABridge, con **Window > Transparent background**, que además pinta el damero en el lienzo. Todo
  control que pinte ese mismo color es parte del fondo; una tarjeta o un panel con su propia
  superficie sigue opaco.
- `BackgroundOpacity` (0 por defecto) es la versión para el fondo de la `Opacity` del formulario:
  por encima de cero el helper pone detrás una ventana translúcida de `BackgroundColor` (negro por
  defecto), así el juego se ve a través del fondo pero atenuado y los controles mantienen su propia
  opacidad. Es una segunda ventana topmost y click-through con `WS_EX_NOACTIVATE`, así que el mouse
  y el juego siguen funcionando, y acompaña al formulario cuando se mueve. El fondo del formulario
  tiene que ser transparente para que se vea el velo; sin `TransparencyKey` el helper usa el
  `BackColor` del formulario como clave.
- Se oculta sola cuando la ventana del juego está minimizada, no es visible, pierde el foco o está
  abierto el menú de pausa, y vuelve a la misma posición al volver; el hilo de la ventana lo
  comprueba él mismo, así que también funciona si el juego deja de dar ticks con la ventana
  minimizada.
- `Channel<T>(nombre?)` es el canal tipado juego → ventana: `Send` desde `OnTick` y `Received` en
  el hilo de la ventana, con `Last` para pintar una apertura nueva. Los valores enviados antes de
  suscribirse se entregan al suscribirse; con la ventana cerrada se descartan.
- `InvokeInGame`/`TryInvokeInGame` ejecutan en el hilo del juego y devuelven el resultado (o
  relanzan allí la excepción); desde el propio hilo del juego se ejecutan en línea.
- `Post` (juego a ventana) y `RunInGame` (ventana a juego) siguen ahí para acciones sueltas. Un
  delegado creado en el hilo del juego tiene que llevar valores, no handles del juego.
- No se ve sobre fullscreen exclusivo, igual que la consola.

Hay un ejemplo completo en `examples/UiMenu/`: el formulario (`UI/MenuForm.cs` +
`UI/MenuForm.Designer.cs`) se diseña en Visual Studio y el plugin son tres llamadas.

El diseñador es **opcional**: un `Form` es una clase que agrega sus controles en el constructor y el
diseñador sólo genera ese código. También se puede escribir a mano, en un solo `MenuForm.cs` sin
`.Designer.cs`, en cualquier editor; `examples/UiMenu.Preview` lo abre fuera del juego para probar
pestañas y clics sin cargar una partida.

### 5.18 `Population` - la población ambiente

`GTABridge.Gameplay.Population` controla los peatones que genera el juego sin crear ni tocar un
`Ped` concreto. Es la pieza que faltaba para un mod de zombis o para una ciudad vacía:
`Ped.All()`/`Ped.InSphere` dicen quién está, `Population` decide quién aparece.

| Miembro | Qué hace |
|---|---|
| `Density` | Multiplicador de densidad (0..3; 1 = normal). 0 corta la generación, pero no borra a los que ya están. |
| `MaxPeds` | Tope de peds de ambiente (0..140, 25 por defecto). Es **pegajoso**: cargar partida no lo resetea. |
| `MaxPedsInterior` | Tope dentro de interiores (40 por defecto). |
| `ForcedType` | `PedType?` que se impone a los peds nuevos (`null` = mezcla normal). Se aplica en el spawn **con la piel del tipo**: las bandas, `Criminal` y `Prostitute` usan los modelos que `data/default.ide` declara para ellos. Los civiles y `Gang 8`/`Gang 9` conservan la de la zona. Rechaza `Cop`, `Emergency` y `Fireman` (ver abajo). |
| `ForcedTypeModels` | Modelos que usa el tipo forzado (leído de `default.ide`). Vacío cuando el tipo conserva la piel de la zona. |
| `ModelOverride` | `Model?` que se impone a los peds nuevos: todos nacen con esa piel. `Model.Male01` deja la ciudad llena de zombis persistentes. Solo peds y solo si el modelo está cargado; también sustituye el modelo 0 (PLAYER1) que la tabla de la zona puede devolver y que creaba un clon del jugador. Gana sobre la piel del `ForcedType`. |
| `Spawning` | `false` instala un detour en `CPopulation::AddToPopulation` (0x53BA80): no se genera ningún peatón a pie. Los que ya están siguen hasta `ClearAmbient()`. |
| `Stats()` | Un escaneo del pool: `Total`, `Ambient`, `Mission`, `Other`, `Players`, `CivMale`, `CivFemale`, `Cops`, `Gangs`, `Emergency`, `Special`, `OtherType`. |
| `Ambient()` / `AmbientCount` | Instantánea y número de peds de ambiente (incluye los que van en coche). |
| `ClearAmbient()` / `ClearAmbient(centro, radio)` | Borra peds de ambiente a pie con `CPopulation::RemovePed` (0x53B160), incluidos cadáveres. No toca al jugador, a los de misión ni a los que van dentro de un coche. |
| `ApplyPersistent()` | Aplica los ajustes y se suscribe una vez a `InitGame`, `RestartGame` y `MissionEnd`: el juego resetea densidad y tipo forzado al cargar y al cerrar misión. |
| `Reset()` | Vuelve a 1 / 25 / 40 / sin tipo forzado y enciende `Spawning`. |
| `PedSpawning` | Evento previo al spawn (`PedSpawn`: `Type`, `Model`, `Position`). Corre en el hilo del juego después de `ForcedType`/`ModelOverride`; el handler puede cambiar tipo y piel, y se valida antes de `AddPed`. |
| `PedSpawned` | Evento posterior: recibe el `Ped` real (handle, tipo, modelo). El origen puede aún ser el de por defecto (`AddToPopulation` lo marca después de `AddPed`), así que comprueba `IsAmbient` en un tick posterior. Es el que usa un mod de zombis para ordenar el ataque. |
| `PedRemoved` | Evento en `CPopulation::RemovePed` (0x53B160) antes de borrar: el `Ped` aún se puede leer. Salta con `ClearAmbient()` y con los peds que el motor descarga. |

**`ForcedType` y `ModelOverride` se aplican en el spawn.** Los dos se aplican dentro de
`CPopulation::AddPed` (0x53B600) y solo mientras corre `CPopulation::AddToPopulation`, así que no
tocan a los peds que crea un script (`CREATE_CHAR`) ni la variable
`CPopulation.AllRandomPedsThisType` del motor. `ForcedType` cambia la **clase** del ped **y la
piel**: cada tipo usa los modelos que `data/default.ide` declara para él (`CBa`/`CBb` para
`Gang1`, `HNa`/`HNb` para `Gang2`, ..., `BMYCR`/`WMYCR`/`WMYPI` para `Criminal`,
`HFYPR`/`BFYPR`/`WFYPR` para `Prostitute`), que el setter mantiene cargados con `KeepLoaded` y el
detour va alternando para que una banda con dos modelos mezcle ambos. Así la calle se llena de
verdad de ese tipo en vez de quedar llena de peatones normales. Los civiles y `Gang 8`/`Gang 9`
no tienen modelo en `default.ide`: cambian la clase y conservan la piel de la zona. La piel del
tipo se puede sustituir con `ModelOverride`, que gana siempre. Las bandas vuelven a aparecer
sueltas en vez de "no spawnear nada". El hook además convierte los tres tipos que revientan el
motor (`Cop`, `Emergency`, `Fireman`) y sustituye el modelo 0 (PLAYER1) por un civil cargado,
que es lo que producía clones del jugador. Para policías o médicos concretos usa `Ped.Create` o
`Ped.SetModel` con el modelo cargado.

**Zombis.** Cambiar el modelo de los que ya están es `Ped.SetModel`; ordenar que ataquen,
`Ped.KillPlayer`, y que los nuevos nazcan zombis, `Population.ModelOverride` más
`Population.PedSpawned`. La piel debe estar cargada y conviene mantenerla con `KeepLoaded`. El
evento corre dentro de `AddPed`, así que el ataque se encola y se hace en el tick siguiente:

```csharp
Streaming.KeepLoaded(Model.Male01);
yield return Streaming.LoadModel(Model.Male01);

Population.MaxPeds = 40;
Population.ModelOverride = Model.Male01;   // los spawns nuevos ya nacen zombis
Population.ApplyPersistent();

foreach (Ped ped in Ped.InSphere(Player.Local.Position, 60f))
{
    if (!ped.IsAmbient || ped.IsInCar) continue;
    ped.SetModel(Model.Male01);   // suelta el arma que llevara en la mano
    ped.KillPlayer();
}

var pending = new Queue<int>();
Population.PedSpawned += ped => { if (ped.Exists) pending.Enqueue(ped.Handle); };

while (true)
{
    while (pending.Count > 0)
    {
        Ped ped;
        if (Ped.TryFromHandle(pending.Dequeue(), out ped) && ped.Exists &&
            !ped.IsInCar && !ped.IsDead && ped.Model.Id == Model.Male01.Id)
        {
            ped.KillPlayer();
        }
    }

    yield return Wait.Frames(1);
}
```

**Eventos de spawn.** `PedSpawning` deja reescribir el tipo y la piel antes de que el ped exista
(`PedSpawn.Model` debe estar cargado y `PedSpawn.Type` ser uno de los tipos que acepta
`ForcedType`; si no, se ignora y se avisa en el log). No hay cancelación: el código de la población
usa el puntero que devuelve `AddPed`, así que un `null` reventaría; para cortar spawns está
`Spawning = false`. `PedRemoved` avisa antes de que el ped desaparezca (el handle deja de ser válido
al volver del evento), así que no lo guardes.

**Ciudad vacía.** `Spawning = false` corta `AddToPopulation`; `ClearAmbient()` limpia la calle. El log
deja evidencia: `Population: spawns suspended (Spawning = false)`, una línea
`Population: AddToPopulation suppressed N times` cada 3000 llamadas (una cada ~50 s a 60 fps) y
`Population: spawns resumed` al volver. Los pasajeros y conductores de tráfico los crea `CCarCtrl`
con `AddPedInCar` y no pasan por ese hook, así que se van con el coche; para un vacío absoluto usa
`World.SetCarDensity(0)` y `Car` a mano.

```csharp
Population.Spawning = false;
Population.ClearAmbient();
Population.ApplyPersistent();   // tras cargar partida sigue vacía
```

`Density = 0` es la alternativa suave (deja los spawns de policía por nivel de búsqueda), y
`MaxPeds = 0` el tope pegajoso. `Population` no crea peds: para uno concreto usa `Ped.Create`.

### 5.19 `Entity` y consultas del mundo

`Entity` es la forma común de un ped, un coche o un objeto cuando el mod no necesita saber cuál es.
Guarda `Kind` (`Ped`, `Car`, `Object`) y el handle, y cada propiedad delega en el wrapper que toca,
así que no hay código nativo duplicado:

```csharp
Entity entity = Entity.FromPed(ped);
if (entity.Exists)
{
    entity.Position = spawn;
    entity.Heading = 90f;    // grados, como el resto de la capa
    entity.Delete();
}
```

| Miembro | Qué hace |
|---|---|
| `Kind` / `Handle` / `IsValid` | Familia, handle de SCM y si el valor está ligado (un `default` no lo está). |
| `Exists` | Vuelve a mirar el pool; un handle viejo no revienta. |
| `Position` / `Heading` | Get/set; `Heading` en **grados** (convención Sanny). |
| `Model` | Solo lectura; para cambiar la piel, `entity.AsPed().Model = ...`. |
| `IsOnScreen` | Cámara, vía el opcode del tipo. |
| `Delete()` | Borra con el opcode del tipo; un handle viejo no hace nada. |
| `AsPed()` / `AsCar()` / `AsObject()` | El wrapper concreto; si el tipo no coincide, `GameplayException` con la corrección. |
| `FromPed` / `FromCar` / `FromObject` | Construye la entidad; un wrapper `default` da una entidad inválida (no toca memoria). |

Las consultas están repartidas entre el tipo y `World`, con la misma semántica:

| Llamada | Resultado |
|---|---|
| `World.TryGetPed/Car/Object(handle, out ...)` | El wrapper, o `false` si el handle está viejo. |
| `World.TryGetEntity(handle, out Entity)` | Prueba ped, coche y objeto (los handles son espacios distintos). `TryGetEntity(handle, kind, out ...)` cuando ya sabes la familia. |
| `World.Count(EntityKind)` / `World.Count<Ped>()` | Vivos de una familia; `Count<T>` rechaza cualquier otro tipo con la corrección. |
| `World.PedsInSphere` / `CarsInSphere` / `ObjectsInSphere` | Atajos de `Ped.InSphere`, `Car.InSphere` y `MapObject.InSphere`. |
| `World.NearestPed/Car/Object(pos, maxDistance, predicate)` | El más cercano; escanea con `ForEach` (sin array). |
| `Ped.All/ForEach/InSphere`, `Car.All/ForEach/InSphere`, `MapObject.All/ForEach/InSphere` | Instantánea (asigna array), recorrido sin asignar por entidad y esfera. |

`All()` y `InSphere()` asignan un array por llamada: úsalos en un comando o un evento, no cada
frame. `ForEach` recibe un visitante (`PedVisitor`, `CarVisitor`, `MapObjectVisitor`) que devuelve
`false` para parar. `Nearest*` asigna solo el delegado de la condición (o ninguno si pasas `null`).
`Car.InSphere` salta por defecto los coches con salud 0 (`skipWrecked`), igual que
`World.RandomCarInSphere`.

### 5.20 `Combat`, `Crosshair`, `Bullet` y `Projectile`

Estos cuatro tipos son la superficie genérica de combate de 11.4; no incluyen ninguna mecánica de
turret de coche (la sonda `CarTurretProbe` de 11.5 vive fuera del SDK). `Combat` dispara el arma
que el ped ya tiene en la mano y devuelve el resultado nativo: `true` si el disparo salió.

```csharp
Player.Local.SetProtected(true);                       // disparo de prueba inocuo
Ped ped = Player.Local.Ped;
Player.Local.GiveWeapon(WeaponType.Mp5, 500);
Player.Local.SetCurrentWeapon(WeaponType.Mp5);
// El opcode de arma actualiza el slot activo en el frame siguiente.
bool fired = Combat.Fire(ped);

// En un coche: lado izquierdo o derecho del disparo.
Player.Local.WarpIntoCar(car);
Player.Local.SetCanDoDriveBy(true);
bool driveBy = Combat.FireFromCar(ped, false, true);

// Punto de mira del motor sobre un objetivo.
Crosshair.Show(targetPosition, new CRGBA(255, 96, 32, 220), 1.5f);
Crosshair.Clear();

// Balas y proyectiles: vistas vivas sobre las tablas nativas.
int bullets = Bullet.Count;
int rockets = Projectile.Count;
bool launched = Projectile.Spawn(Entity.FromPed(ped), WeaponType.Rocket, position, 1f);
Projectile.RemoveAll();
```

| Miembro de `Combat` | Qué hace |
|---|---|
| `Fire(Ped)` | `CWeapon::Fire` (0x5D45E0) con la boca calculada por el motor; despacha por tipo de arma (hitscan, escopeta, proyectil, área, melee). |
| `Fire(Ped, CVector)` | Igual desde una posición de origen explícita; rechaza NaN/infinito. |
| `FireFromCar(Ped, lookLeft = false, lookRight = false)` | `CWeapon::FireFromCar` (0x5D44E0): disparo drive-by desde el vehículo en el que está el ped. |

Las tres llamadas validan hilo del juego, `Exists`, slot activo, arma utilizable y (en
`FireFromCar`) que el ped esté dentro de un vehículo válido; si no, `GameplayException` con la
corrección. `GiveWeapon`/`SetCurrentWeapon` no cambian el slot activo hasta el frame siguiente:
espera un `yield return Wait.Frames(1)`. `CWeapon.FireProjectile` (0x5CCF90) solo lanza para el
**jugador** si la cámara activa está en un modo de puntería (`Camera.Mode = CameraMode.RocketLauncher`,
`Sniper`, `M16FirstPerson` o variantes runabout); con la cámara normal devuelve `false` sin crear el
proyectil.

| Miembro de `Crosshair` | Qué hace |
|---|---|
| `Show(CVector, CRGBA, float size = 1f)` / `Show(CVector, float size = 1f)` | Marca una posición del mundo con `CWeaponEffects::MarkTarget` (0x5D5060); guarda el color antes porque el binario ignora los argumentos de color. `size` debe ser finito y > 0. |
| `Clear()` | Oculta el marcador (`CWeaponEffects::ClearCrossHair`). |
| `Visible`, `Position`, `Color`, `Size`, `Rotation` | Get/set del marcador global `gCrossHair` (0x9786EC). `Size` rechaza valores no válidos. |

| Miembro de `Bullet` (100 slots) y `Projectile` (32 slots) | Qué hace |
|---|---|
| `Exists`, `Index` | Vista viva del slot en el mundo actual; un `default` o un slot de antes de cargar partida no existe. |
| `Bullet.Weapon` / `Position` / `Velocity` / `Damage` / `DestroyTime` / `Creator` | Lectura de la bala; `Creator` resuelve el puntero al pool de peds, coches u objetos y devuelve `Entity`. |
| `Projectile.Weapon` / `Position` / `Timer` / `Source` | Lectura del proyectil; `Source` resuelve igual que `Creator` (puede ser un coche). |
| `Count`, `All()`, `ForEach(visitor)`, `At(index)`, `TryGetAt(index, out ...)` | Recorrido de la tabla; `ForEach` no asigna por elemento y se corta si el visitante devuelve `false`; `All()` asigna un array. |
| `Bullet.Spawn(Entity creator, WeaponType weapon, CVector pos, CVector velocity)` | Añade una bala con `CBulletInfo::AddBullet` (0x5C47C0); arma 1..36 y coordenadas finitas. Devuelve `false` si la tabla está llena. |
| `Projectile.Spawn(Entity source, WeaponType weapon, CVector pos, float power)` | Lanza con `CProjectileInfo::AddProjectile` (0x5C7250); solo `Grenade`, `DetonatorGrenade`, `Teargas`, `Molotov` o `Rocket` y `power` finito >= 0. |
| `Projectile.RemoveAll()` / `RemoveDetonators()` | Vacía todos los proyectiles o solo los de detonador. |

`Bullet.Spawn` y `Projectile.Spawn` aceptan cualquier `Entity` vivo (`Entity.FromPed`,
`Entity.FromCar`, `Entity.FromObject`), así que un mod puede lanzar un cohete con el coche como
origen sin API nueva. Los errores de argumento son `GameplayException` con remedio antes de tocar
el juego.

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
`tools/CommandGen/data/descriptions.json` (resumen de tres o cuatro frases, parámetros y retorno),
incluidas las variantes `LOCATE_*`/`IS_*IN_AREA*` y las tareas `SET_*OBJ_*`. El generador emite esos
textos como XML (IntelliSense y referencia API) y valida que la clave exista en el catálogo y que
cada `<param>` corresponda a un argumento real: una errata rompe `--generate`, no publica
documentación falsa. Los comandos sin `Verified` siguen conservando su opcode en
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
