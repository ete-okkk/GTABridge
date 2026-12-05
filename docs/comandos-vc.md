# Comandos de Vice City 1.0 EN

> Generado por `tools/CommandGen` desde Sanny `vc.json` 0.408. **No editar a mano.**

La tabla es el catalogo completo de opcodes nativos de Vice City. Cualquiera se
puede ejecutar por nombre con `Native.Call`, `Native.Check` o `Native.Run`:

```csharp
Native.Call("SET_PLAYER_HEALTH", 0, 100);
bool dead = Native.Check("IS_CHAR_DEAD", ped.Handle);
NativeResult r = Native.Run("GET_CHAR_COORDINATES", ped.Handle);
float x = r.GetFloat(0);
```

| Dato | Total |
|---|---:|
| Nativos | 1436 |
| Con clase | 828 |
| Condiciones | 279 |
| Acciones | 1157 |
| No soportados por Sanny | 451 |
| `Verified` (log en partida) | 84 |

`Native.Check` solo acepta condiciones; `Native.Call` rechaza condiciones, saltos y
comandos marcados como no soportados. Los comandos de control SCM (`GOTO`, labels)
no se pueden ejecutar desde C#.

## Wrappers tipados (Fases 1 y 2)

Los wrappers generados viven en `Generated/Commands/*.g.cs`. Los comandos que ya
cubre un miembro curado no se duplican: se cuentan como `CoveredBy`.

Convenciones del emisor: una salida es el valor de vuelta, tres floats son un
`CVector` y el resto son parametros `out` en el orden de Sanny. Los `Create`
comprueban que el modelo este cargado (sin pedirlo) y registran el handle en el
`MissionScope` activo, igual que los wrappers curados.

Estados: `Generated` (solo el wrapper del generador), `Ported` (lo cubre un
miembro curado revisado a mano) y `Verified` (ejercitado en partida con log en
`tools/CommandGen/spec/verified.json`). La columna de la tabla de opcodes dice el
estado cuando el comando tiene wrapper; `-` cuando queda fuera del catalogo.

| Clase Sanny | Tipo C# | Wrappers | CoveredBy | Verified |
|---|---|---:|---:|---:|
| `Audio` | `Audio` | 14 | 0 | 0 |
| `Sound` | `Audio` | 0 | 3 | 0 |
| `Blip` | `Blip` | 17 | 1 | 6 |
| `Boat` | `Boat` | 0 | 4 | 3 |
| `Camera` | `Camera` | 18 | 4 | 2 |
| `Car` | `Car` | 62 | 27 | 10 |
| `CarGenerator` | `CarGenerator` | 2 | 0 | 0 |
| `CardDecks` | `CardDecks` | 2 | 0 | 0 |
| `Clock` | `Clock` | 4 | 3 | 3 |
| `Cutscene` | `Cutscene` | 11 | 0 | 7 |
| `CutsceneObject` | `CutsceneObject` | 4 | 1 | 4 |
| `Debugger` | `Debugger` | 3 | 0 | 3 |
| `Fx` | `Fx` | 7 | 0 | 0 |
| `Game` | `GameRules` | 23 | 0 | 6 |
| `Gang` | `Gang` | 0 | 4 | 0 |
| `Garage` | `Garage` | 2 | 11 | 0 |
| `Heli` | `Heli` | 0 | 6 | 2 |
| `Hud` | `Hud` | 15 | 1 | 0 |
| `KillFrenzy` | `KillFrenzy` | 2 | 0 | 0 |
| `Object` | `MapObject` | 25 | 8 | 4 |
| `Mission` | `Mission` | 1 | 2 | 0 |
| `ObjectPath` | `ObjectPath` | 5 | 0 | 0 |
| `Pad` | `Pad` | 4 | 1 | 1 |
| `Char` | `Ped` | 158 | 40 | 10 |
| `Phone` | `Phone` | 0 | 3 | 0 |
| `Pickup` | `Pickup` | 7 | 2 | 2 |
| `Plane` | `Plane` | 0 | 1 | 1 |
| `Player` | `Player` | 115 | 17 | 3 |
| `Rc` | `Rc` | 0 | 7 | 4 |
| `Restart` | `Restart` | 3 | 1 | 0 |
| `Path` | `Roads` | 2 | 9 | 0 |
| `ScriptFire` | `ScriptFire` | 3 | 2 | 2 |
| `Sphere` | `Sphere` | 2 | 1 | 2 |
| `Stat` | `Stats` | 34 | 2 | 0 |
| `Streaming` | `Streaming` | 15 | 1 | 3 |
| `StuckCarCheck` | `StuckCarCheck` | 3 | 0 | 0 |
| `Tank` | `Tank` | 0 | 1 | 1 |
| `Shortcut` | `TaxiShortcut` | 4 | 0 | 0 |
| `Text` | `Text` | 31 | 2 | 4 |
| `Txd` | `Txd` | 2 | 1 | 0 |
| `Weather` | `World` | 1 | 3 | 0 |
| `World` | `World` | 35 | 0 | 1 |
| `Zone` | `Zone` | 1 | 4 | 0 |

Clases fuera de alcance a proposito (no generan wrappers):

| Clase Sanny | Comandos | Motivo |
|---|---:|---|
| `Credits` | 3 | reproduce los creditos y deja el script bloqueado |
| `Math` | 15 | son macros sobre variables de script (ABS_VAR_INT, ...): un out de C# no reproduce su semantica |
## Opcodes

| Opcode | Sanny | Clase | Miembro | Tipo | Estado | Argumentos |
|---|---|---|---|---|---|---|
| `0000` | `NOP` |  |  | accion | - |  |
| `0001` | `WAIT` |  |  | accion | - | time:int |
| `0002` | `GOTO` |  |  | accion | - | :label |
| `0003` | `SHAKE_CAM` | Camera | Shake | accion | Verified | intensity:int |
| `0004` | `SET_VAR_INT` |  |  | accion | - | :int, :int |
| `0005` | `SET_VAR_FLOAT` |  |  | accion | - | :float, :float |
| `0006` | `SET_LVAR_INT` |  |  | accion | - | :int, :int |
| `0007` | `SET_LVAR_FLOAT` |  |  | accion | - | :float, :float |
| `0008` | `ADD_VAL_TO_INT_VAR` |  |  | accion | - | :int, :int |
| `0009` | `ADD_VAL_TO_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `000A` | `ADD_VAL_TO_INT_LVAR` |  |  | accion | - | :int, :int |
| `000B` | `ADD_VAL_TO_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `000C` | `SUB_VAL_FROM_INT_VAR` |  |  | accion | - | :int, :int |
| `000D` | `SUB_VAL_FROM_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `000E` | `SUB_VAL_FROM_INT_LVAR` |  |  | accion | - | :int, :int |
| `000F` | `SUB_VAL_FROM_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `0010` | `MULT_INT_VAR_BY_VAL` |  |  | accion | - | :int, :int |
| `0011` | `MULT_FLOAT_VAR_BY_VAL` |  |  | accion | - | :float, :float |
| `0012` | `MULT_INT_LVAR_BY_VAL` |  |  | accion | - | :int, :int |
| `0013` | `MULT_FLOAT_LVAR_BY_VAL` |  |  | accion | - | :float, :float |
| `0014` | `DIV_INT_VAR_BY_VAL` |  |  | accion | - | :int, :int |
| `0015` | `DIV_FLOAT_VAR_BY_VAL` |  |  | accion | - | :float, :float |
| `0016` | `DIV_INT_LVAR_BY_VAL` |  |  | accion | - | :int, :int |
| `0017` | `DIV_FLOAT_LVAR_BY_VAL` |  |  | accion | - | :float, :float |
| `0018` | `IS_INT_VAR_GREATER_THAN_NUMBER` |  |  | condicion | - | :int, :int |
| `0019` | `IS_INT_LVAR_GREATER_THAN_NUMBER` |  |  | condicion | - | :int, :int |
| `001A` | `IS_NUMBER_GREATER_THAN_INT_VAR` |  |  | condicion | - | :int, :int |
| `001B` | `IS_NUMBER_GREATER_THAN_INT_LVAR` |  |  | condicion | - | :int, :int |
| `001C` | `IS_INT_VAR_GREATER_THAN_INT_VAR` |  |  | condicion | - | :int, :int |
| `001D` | `IS_INT_LVAR_GREATER_THAN_INT_LVAR` |  |  | condicion | - | :int, :int |
| `001E` | `IS_INT_VAR_GREATER_THAN_INT_LVAR` |  |  | condicion | - | :int, :int |
| `001F` | `IS_INT_LVAR_GREATER_THAN_INT_VAR` |  |  | condicion | - | :int, :int |
| `0020` | `IS_FLOAT_VAR_GREATER_THAN_NUMBER` |  |  | condicion | - | :float, :float |
| `0021` | `IS_FLOAT_LVAR_GREATER_THAN_NUMBER` |  |  | condicion | - | :float, :float |
| `0022` | `IS_NUMBER_GREATER_THAN_FLOAT_VAR` |  |  | condicion | - | :float, :float |
| `0023` | `IS_NUMBER_GREATER_THAN_FLOAT_LVAR` |  |  | condicion | - | :float, :float |
| `0024` | `IS_FLOAT_VAR_GREATER_THAN_FLOAT_VAR` |  |  | condicion | - | :float, :float |
| `0025` | `IS_FLOAT_LVAR_GREATER_THAN_FLOAT_LVAR` |  |  | condicion | - | :float, :float |
| `0026` | `IS_FLOAT_VAR_GREATER_THAN_FLOAT_LVAR` |  |  | condicion | - | :float, :float |
| `0027` | `IS_FLOAT_LVAR_GREATER_THAN_FLOAT_VAR` |  |  | condicion | - | :float, :float |
| `0028` | `IS_INT_VAR_GREATER_OR_EQUAL_TO_NUMBER` |  |  | condicion | - | :int, :int |
| `0029` | `IS_INT_LVAR_GREATER_OR_EQUAL_TO_NUMBER` |  |  | condicion | - | :int, :int |
| `002A` | `IS_NUMBER_GREATER_OR_EQUAL_TO_INT_VAR` |  |  | condicion | - | :int, :int |
| `002B` | `IS_NUMBER_GREATER_OR_EQUAL_TO_INT_LVAR` |  |  | condicion | - | :int, :int |
| `002C` | `IS_INT_VAR_GREATER_OR_EQUAL_TO_INT_VAR` |  |  | condicion | - | :int, :int |
| `002D` | `IS_INT_LVAR_GREATER_OR_EQUAL_TO_INT_LVAR` |  |  | condicion | - | :int, :int |
| `002E` | `IS_INT_VAR_GREATER_OR_EQUAL_TO_INT_LVAR` |  |  | condicion | - | :int, :int |
| `002F` | `IS_INT_LVAR_GREATER_OR_EQUAL_TO_INT_VAR` |  |  | condicion | - | :int, :int |
| `0030` | `IS_FLOAT_VAR_GREATER_OR_EQUAL_TO_NUMBER` |  |  | condicion | - | :float, :float |
| `0031` | `IS_FLOAT_LVAR_GREATER_OR_EQUAL_TO_NUMBER` |  |  | condicion | - | :float, :float |
| `0032` | `IS_NUMBER_GREATER_OR_EQUAL_TO_FLOAT_VAR` |  |  | condicion | - | :float, :float |
| `0033` | `IS_NUMBER_GREATER_OR_EQUAL_TO_FLOAT_LVAR` |  |  | condicion | - | :float, :float |
| `0034` | `IS_FLOAT_VAR_GREATER_OR_EQUAL_TO_FLOAT_VAR` |  |  | condicion | - | :float, :float |
| `0035` | `IS_FLOAT_LVAR_GREATER_OR_EQUAL_TO_FLOAT_LVAR` |  |  | condicion | - | :float, :float |
| `0036` | `IS_FLOAT_VAR_GREATER_OR_EQUAL_TO_FLOAT_LVAR` |  |  | condicion | - | :float, :float |
| `0037` | `IS_FLOAT_LVAR_GREATER_OR_EQUAL_TO_FLOAT_VAR` |  |  | condicion | - | :float, :float |
| `0038` | `IS_INT_VAR_EQUAL_TO_NUMBER` |  |  | condicion | - | :int, :int |
| `0039` | `IS_INT_LVAR_EQUAL_TO_NUMBER` |  |  | condicion | - | :int, :int |
| `003A` | `IS_INT_VAR_EQUAL_TO_INT_VAR` |  |  | condicion | - | :int, :int |
| `003B` | `IS_INT_LVAR_EQUAL_TO_INT_LVAR` |  |  | condicion | - | :int, :int |
| `003C` | `IS_INT_VAR_EQUAL_TO_INT_LVAR` |  |  | condicion | - | :int, :int |
| `003D` | `IS_INT_VAR_NOT_EQUAL_TO_NUMBER` |  |  | unsupported | - |  |
| `003E` | `IS_INT_LVAR_NOT_EQUAL_TO_NUMBER` |  |  | unsupported | - |  |
| `003F` | `IS_INT_VAR_NOT_EQUAL_TO_INT_VAR` |  |  | unsupported | - |  |
| `0040` | `IS_INT_LVAR_NOT_EQUAL_TO_INT_LVAR` |  |  | unsupported | - |  |
| `0041` | `IS_INT_VAR_NOT_EQUAL_TO_INT_LVAR` |  |  | unsupported | - |  |
| `0042` | `IS_FLOAT_VAR_EQUAL_TO_NUMBER` |  |  | condicion | - | :float, :float |
| `0043` | `IS_FLOAT_LVAR_EQUAL_TO_NUMBER` |  |  | condicion | - | :float, :float |
| `0044` | `IS_FLOAT_VAR_EQUAL_TO_FLOAT_VAR` |  |  | condicion | - | :float, :float |
| `0045` | `IS_FLOAT_LVAR_EQUAL_TO_FLOAT_LVAR` |  |  | condicion | - | :float, :float |
| `0046` | `IS_FLOAT_VAR_EQUAL_TO_FLOAT_LVAR` |  |  | condicion | - | :float, :float |
| `0047` | `IS_FLOAT_VAR_NOT_EQUAL_TO_NUMBER` |  |  | unsupported | - |  |
| `0048` | `IS_FLOAT_LVAR_NOT_EQUAL_TO_NUMBER` |  |  | unsupported | - |  |
| `0049` | `IS_FLOAT_VAR_NOT_EQUAL_TO_FLOAT_VAR` |  |  | unsupported | - |  |
| `004A` | `IS_FLOAT_LVAR_NOT_EQUAL_TO_FLOAT_LVAR` |  |  | unsupported | - |  |
| `004B` | `IS_FLOAT_VAR_NOT_EQUAL_TO_FLOAT_LVAR` |  |  | unsupported | - |  |
| `004D` | `GOTO_IF_FALSE` |  |  | accion | - | :label |
| `004E` | `TERMINATE_THIS_SCRIPT` |  |  | accion | - |  |
| `004F` | `START_NEW_SCRIPT` |  |  | accion | - | :label, :arguments |
| `0050` | `GOSUB` |  |  | accion | - | :label |
| `0051` | `RETURN` |  |  | accion | - |  |
| `0052` | `LINE` | Debugger | Line | accion | Verified | f1:float, f2:float, f3:float, f4:float, f5:float, f6:float |
| `0053` | `CREATE_PLAYER` | Player | Create | constructor | Generated | playerIndex:int, x:float, y:float, z:float, out handle:Player |
| `0054` | `GET_PLAYER_COORDINATES` | Player | GetCoordinates | accion | Verified | self:Player, out x:float, out y:float, out z:float |
| `0055` | `SET_PLAYER_COORDINATES` | Player | SetCoordinates | accion | Generated | self:Player, x:float, y:float, z:float |
| `0056` | `IS_PLAYER_IN_AREA_2D` | Player | IsInArea2D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `0057` | `IS_PLAYER_IN_AREA_3D` | Player | IsInArea3D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `0058` | `ADD_INT_VAR_TO_INT_VAR` |  |  | accion | - | :int, :int |
| `0059` | `ADD_FLOAT_VAR_TO_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `005A` | `ADD_INT_LVAR_TO_INT_LVAR` |  |  | accion | - | :int, :int |
| `005B` | `ADD_FLOAT_LVAR_TO_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `005C` | `ADD_INT_VAR_TO_INT_LVAR` |  |  | accion | - | :int, :int |
| `005D` | `ADD_FLOAT_VAR_TO_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `005E` | `ADD_INT_LVAR_TO_INT_VAR` |  |  | accion | - | :int, :int |
| `005F` | `ADD_FLOAT_LVAR_TO_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `0060` | `SUB_INT_VAR_FROM_INT_VAR` |  |  | accion | - | :int, :int |
| `0061` | `SUB_FLOAT_VAR_FROM_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `0062` | `SUB_INT_LVAR_FROM_INT_LVAR` |  |  | accion | - | :int, :int |
| `0063` | `SUB_FLOAT_LVAR_FROM_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `0064` | `SUB_INT_VAR_FROM_INT_LVAR` |  |  | accion | - | :int, :int |
| `0065` | `SUB_FLOAT_VAR_FROM_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `0066` | `SUB_INT_LVAR_FROM_INT_VAR` |  |  | accion | - | :int, :int |
| `0067` | `SUB_FLOAT_LVAR_FROM_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `0068` | `MULT_INT_VAR_BY_INT_VAR` |  |  | accion | - | :int, :int |
| `0069` | `MULT_FLOAT_VAR_BY_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `006A` | `MULT_INT_LVAR_BY_INT_LVAR` |  |  | accion | - | :int, :int |
| `006B` | `MULT_FLOAT_LVAR_BY_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `006C` | `MULT_INT_VAR_BY_INT_LVAR` |  |  | accion | - | :int, :int |
| `006D` | `MULT_FLOAT_VAR_BY_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `006E` | `MULT_INT_LVAR_BY_INT_VAR` |  |  | accion | - | :int, :int |
| `006F` | `MULT_FLOAT_LVAR_BY_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `0070` | `DIV_INT_VAR_BY_INT_VAR` |  |  | accion | - | :int, :int |
| `0071` | `DIV_FLOAT_VAR_BY_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `0072` | `DIV_INT_LVAR_BY_INT_LVAR` |  |  | accion | - | :int, :int |
| `0073` | `DIV_FLOAT_LVAR_BY_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `0074` | `DIV_INT_VAR_BY_INT_LVAR` |  |  | accion | - | :int, :int |
| `0075` | `DIV_FLOAT_VAR_BY_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `0076` | `DIV_INT_LVAR_BY_INT_VAR` |  |  | accion | - | :int, :int |
| `0077` | `DIV_FLOAT_LVAR_BY_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `0078` | `ADD_TIMED_VAL_TO_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `0079` | `ADD_TIMED_VAL_TO_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `007A` | `ADD_TIMED_FLOAT_VAR_TO_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `007B` | `ADD_TIMED_FLOAT_LVAR_TO_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `007C` | `ADD_TIMED_FLOAT_VAR_TO_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `007D` | `ADD_TIMED_FLOAT_LVAR_TO_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `007E` | `SUB_TIMED_VAL_FROM_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `007F` | `SUB_TIMED_VAL_FROM_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `0080` | `SUB_TIMED_FLOAT_VAR_FROM_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `0081` | `SUB_TIMED_FLOAT_LVAR_FROM_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `0082` | `SUB_TIMED_FLOAT_VAR_FROM_FLOAT_LVAR` |  |  | accion | - | :float, :float |
| `0083` | `SUB_TIMED_FLOAT_LVAR_FROM_FLOAT_VAR` |  |  | accion | - | :float, :float |
| `0084` | `SET_VAR_INT_TO_VAR_INT` |  |  | accion | - | :int, :int |
| `0085` | `SET_LVAR_INT_TO_LVAR_INT` |  |  | accion | - | :int, :int |
| `0086` | `SET_VAR_FLOAT_TO_VAR_FLOAT` |  |  | accion | - | :float, :float |
| `0087` | `SET_LVAR_FLOAT_TO_LVAR_FLOAT` |  |  | accion | - | :float, :float |
| `0088` | `SET_VAR_FLOAT_TO_LVAR_FLOAT` |  |  | accion | - | :float, :float |
| `0089` | `SET_LVAR_FLOAT_TO_VAR_FLOAT` |  |  | accion | - | :float, :float |
| `008A` | `SET_VAR_INT_TO_LVAR_INT` |  |  | accion | - | :int, :int |
| `008B` | `SET_LVAR_INT_TO_VAR_INT` |  |  | accion | - | :int, :int |
| `008C` | `CSET_VAR_INT_TO_VAR_FLOAT` |  |  | accion | - | :int, :float |
| `008D` | `CSET_VAR_FLOAT_TO_VAR_INT` |  |  | accion | - | :float, :int |
| `008E` | `CSET_LVAR_INT_TO_VAR_FLOAT` |  |  | accion | - | :int, :float |
| `008F` | `CSET_LVAR_FLOAT_TO_VAR_INT` |  |  | accion | - | :float, :int |
| `0090` | `CSET_VAR_INT_TO_LVAR_FLOAT` |  |  | accion | - | :int, :float |
| `0091` | `CSET_VAR_FLOAT_TO_LVAR_INT` |  |  | accion | - | :float, :int |
| `0092` | `CSET_LVAR_INT_TO_LVAR_FLOAT` |  |  | accion | - | :int, :float |
| `0093` | `CSET_LVAR_FLOAT_TO_LVAR_INT` |  |  | accion | - | :float, :int |
| `0094` | `ABS_VAR_INT` | Math | Abs | accion | - | out number:int |
| `0095` | `ABS_LVAR_INT` | Math | Abs | accion | - | out number:int |
| `0096` | `ABS_VAR_FLOAT` | Math | Abs | accion | - | out number:float |
| `0097` | `ABS_LVAR_FLOAT` | Math | Abs | accion | - | out number:float |
| `0098` | `GENERATE_RANDOM_FLOAT` | Math | Random | accion | - | out :float |
| `0099` | `GENERATE_RANDOM_INT` | Math | Random | accion | - | out :int |
| `009A` | `CREATE_CHAR` | Char | Create | constructor | Verified | pedType:PedType, modelId:model_char, x:float, y:float, z:float, out handle:Char |
| `009B` | `DELETE_CHAR` | Char | Delete | accion | Verified | self:Char |
| `009C` | `CHAR_WANDER_DIR` | Char | WanderDir | accion | Generated | self:Char, direction:WanderDirection |
| `009D` | `CHAR_WANDER_RANGE` |  |  | unsupported | - |  |
| `009E` | `CHAR_FOLLOW_PATH` | Char | FollowPath | accion | Generated | self:Char, x:float, y:float, z:float, radius:float, moveState:MoveState |
| `009F` | `CHAR_SET_IDLE` | Char | SetIdle | accion | Verified | self:Char |
| `00A0` | `GET_CHAR_COORDINATES` | Char | GetCoordinates | accion | Verified | self:Char, out x:float, out y:float, out z:float |
| `00A1` | `SET_CHAR_COORDINATES` | Char | SetCoordinates | accion | Generated | self:Char, x:float, y:float, z:float |
| `00A2` | `IS_CHAR_STILL_ALIVE` |  |  | unsupported | - |  |
| `00A3` | `IS_CHAR_IN_AREA_2D` | Char | IsInArea2D | condicion | Generated | self:Char, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `00A4` | `IS_CHAR_IN_AREA_3D` | Char | IsInArea3D | condicion | Generated | self:Char, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `00A5` | `CREATE_CAR` | Car | Create | constructor | Verified | modelId:model_vehicle, x:float, y:float, z:float, out handle:Car |
| `00A6` | `DELETE_CAR` | Car | Delete | accion | Verified | self:Car |
| `00A7` | `CAR_GOTO_COORDINATES` | Car | GotoCoordinates | accion | Generated | self:Car, x:float, y:float, z:float |
| `00A8` | `CAR_WANDER_RANDOMLY` | Car | WanderRandomly | accion | Ported | self:Car |
| `00A9` | `CAR_SET_IDLE` | Car | SetIdle | accion | Verified | self:Car |
| `00AA` | `GET_CAR_COORDINATES` | Car | GetCoordinates | accion | Verified | self:Car, out x:float, out y:float, out z:float |
| `00AB` | `SET_CAR_COORDINATES` | Car | SetCoordinates | accion | Generated | self:Car, x:float, y:float, z:float |
| `00AC` | `IS_CAR_STILL_ALIVE` |  |  | unsupported | - |  |
| `00AD` | `SET_CAR_CRUISE_SPEED` | Car | SetCruiseSpeed | accion | Ported | self:Car, maxSpeed:float |
| `00AE` | `SET_CAR_DRIVING_STYLE` | Car | SetDrivingStyle | accion | Ported | self:Car, drivingStyle:DrivingMode |
| `00AF` | `SET_CAR_MISSION` | Car | SetMission | accion | Ported | self:Car, carMission:CarMission |
| `00B0` | `IS_CAR_IN_AREA_2D` | Car | IsInArea2D | condicion | Generated | self:Car, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `00B1` | `IS_CAR_IN_AREA_3D` | Car | IsInArea3D | condicion | Generated | self:Car, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `00B2` | `SPECIAL_0` |  |  | unsupported | - |  |
| `00B3` | `SPECIAL_1` |  |  | unsupported | - |  |
| `00B4` | `SPECIAL_2` |  |  | unsupported | - |  |
| `00B5` | `SPECIAL_3` |  |  | unsupported | - |  |
| `00B6` | `SPECIAL_4` |  |  | unsupported | - |  |
| `00B7` | `SPECIAL_5` |  |  | unsupported | - |  |
| `00B8` | `SPECIAL_6` |  |  | unsupported | - |  |
| `00B9` | `SPECIAL_7` |  |  | unsupported | - |  |
| `00BA` | `PRINT_BIG` | Text | PrintBig | accion | Generated | key:gxt_key, time:int, style:TextStyle |
| `00BB` | `PRINT` | Text | Print | accion | Generated | key:gxt_key, time:int, flag:int |
| `00BC` | `PRINT_NOW` | Text | PrintNow | accion | Generated | key:gxt_key, time:int, flag:int |
| `00BD` | `PRINT_SOON` |  |  | unsupported | - |  |
| `00BE` | `CLEAR_PRINTS` | Text | ClearPrints | accion | Verified |  |
| `00BF` | `GET_TIME_OF_DAY` | Clock | GetTimeOfDay | accion | Verified | out hours:int, out minutes:int |
| `00C0` | `SET_TIME_OF_DAY` | Clock | SetTimeOfDay | accion | Verified | hours:int, minutes:int |
| `00C1` | `GET_MINUTES_TO_TIME_OF_DAY` | Clock | GetMinutesToTimeOfDay | accion | Generated | hours:int, minutes:int, out minutesLeft:int |
| `00C2` | `IS_POINT_ON_SCREEN` | Camera | IsPointOnScreen | condicion | Verified | x:float, y:float, z:float, radius:float |
| `00C3` | `DEBUG_ON` | Debugger | Enable | accion | Verified |  |
| `00C4` | `DEBUG_OFF` | Debugger | Disable | accion | Verified |  |
| `00C5` | `RETURN_TRUE` |  |  | unsupported | - |  |
| `00C6` | `RETURN_FALSE` |  |  | unsupported | - |  |
| `00C7` | `VAR_INT` |  |  | unsupported | - |  |
| `00C8` | `VAR_FLOAT` |  |  | unsupported | - |  |
| `00C9` | `LVAR_INT` |  |  | unsupported | - |  |
| `00CA` | `LVAR_FLOAT` |  |  | unsupported | - |  |
| `00CB` | `{` |  |  | unsupported | - |  |
| `00CC` | `}` |  |  | unsupported | - |  |
| `00CD` | `REPEAT` |  |  | unsupported | - |  |
| `00CE` | `ENDREPEAT` |  |  | unsupported | - |  |
| `00CF` | `IF_INTERNAL` |  |  | unsupported | - |  |
| `00D0` | `IFNOT` |  |  | unsupported | - |  |
| `00D1` | `ELSE` |  |  | unsupported | - |  |
| `00D2` | `ENDIF` |  |  | unsupported | - |  |
| `00D3` | `WHILE` |  |  | unsupported | - |  |
| `00D4` | `WHILENOT` |  |  | unsupported | - |  |
| `00D5` | `ENDWHILE` |  |  | unsupported | - |  |
| `00D6` | `IF` |  |  | accion | - | :int |
| `00D7` | `LAUNCH_MISSION` |  |  | accion | - | :label |
| `00D8` | `MISSION_HAS_FINISHED` | Mission | Finish | accion | Ported |  |
| `00D9` | `STORE_CAR_CHAR_IS_IN` | Char | StoreCarIsIn | accion | Generated | self:Char, out handle:Car |
| `00DA` | `STORE_CAR_PLAYER_IS_IN` | Player | StoreCarIsIn | accion | Generated | self:Player, out handle:Car |
| `00DB` | `IS_CHAR_IN_CAR` | Char | IsInCar | condicion | Verified | self:Char, vehicle:Car |
| `00DC` | `IS_PLAYER_IN_CAR` | Player | IsInCar | condicion | Generated | self:Player, vehicle:Car |
| `00DD` | `IS_CHAR_IN_MODEL` | Char | IsInModel | condicion | Generated | self:Char, modelId:model_vehicle |
| `00DE` | `IS_PLAYER_IN_MODEL` | Player | IsInModel | condicion | Generated | self:Player, modelId:model_vehicle |
| `00DF` | `IS_CHAR_IN_ANY_CAR` | Char | IsInAnyCar | condicion | Ported | self:Char |
| `00E0` | `IS_PLAYER_IN_ANY_CAR` | Player | IsInAnyCar | condicion | Generated | self:Player |
| `00E1` | `IS_BUTTON_PRESSED` | Pad | IsButtonPressed | condicion | Ported | pad:PadId, buttonId:Button |
| `00E2` | `GET_PAD_STATE` |  |  | unsupported | - |  |
| `00E3` | `LOCATE_PLAYER_ANY_MEANS_2D` | Player | LocateAnyMeans2D | condicion | Generated | self:Player, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `00E4` | `LOCATE_PLAYER_ON_FOOT_2D` | Player | LocateOnFoot2D | condicion | Generated | self:Player, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `00E5` | `LOCATE_PLAYER_IN_CAR_2D` | Player | LocateInCar2D | condicion | Generated | self:Player, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `00E6` | `LOCATE_STOPPED_PLAYER_ANY_MEANS_2D` | Player | LocateStoppedAnyMeans2D | condicion | Generated | self:Player, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `00E7` | `LOCATE_STOPPED_PLAYER_ON_FOOT_2D` | Player | LocateStoppedOnFoot2D | condicion | Generated | self:Player, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `00E8` | `LOCATE_STOPPED_PLAYER_IN_CAR_2D` | Player | LocateStoppedInCar2D | condicion | Generated | self:Player, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `00E9` | `LOCATE_PLAYER_ANY_MEANS_CHAR_2D` | Player | LocateAnyMeansChar2D | condicion | Generated | self:Player, target:Char, xRadius:float, yRadius:float, drawSphere:bool |
| `00EA` | `LOCATE_PLAYER_ON_FOOT_CHAR_2D` | Player | LocateOnFootChar2D | condicion | Generated | self:Player, target:Char, xRadius:float, yRadius:float, drawSphere:bool |
| `00EB` | `LOCATE_PLAYER_IN_CAR_CHAR_2D` | Player | LocateInCarChar2D | condicion | Generated | self:Player, target:Char, xRadius:float, yRadius:float, drawSphere:bool |
| `00EC` | `LOCATE_CHAR_ANY_MEANS_2D` | Char | LocateAnyMeans2D | condicion | Generated | self:Char, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `00ED` | `LOCATE_CHAR_ON_FOOT_2D` | Char | LocateOnFoot2D | condicion | Generated | self:Char, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `00EE` | `LOCATE_CHAR_IN_CAR_2D` | Char | LocateInCar2D | condicion | Generated | self:Char, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `00EF` | `LOCATE_STOPPED_CHAR_ANY_MEANS_2D` | Char | LocateStoppedAnyMeans2D | condicion | Generated | self:Char, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `00F0` | `LOCATE_STOPPED_CHAR_ON_FOOT_2D` | Char | LocateStoppedOnFoot2D | condicion | Generated | self:Char, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `00F1` | `LOCATE_STOPPED_CHAR_IN_CAR_2D` | Char | LocateStoppedInCar2D | condicion | Generated | self:Char, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `00F2` | `LOCATE_CHAR_ANY_MEANS_CHAR_2D` | Char | LocateAnyMeansChar2D | condicion | Generated | self:Char, target:Char, xRadius:float, yRadius:float, drawSphere:bool |
| `00F3` | `LOCATE_CHAR_ON_FOOT_CHAR_2D` | Char | LocateOnFootChar2D | condicion | Generated | self:Char, target:Char, xRadius:float, yRadius:float, drawSphere:bool |
| `00F4` | `LOCATE_CHAR_IN_CAR_CHAR_2D` | Char | LocateInCarChar2D | condicion | Generated | self:Char, otherChar:Char, xRadius:float, yRadius:float, drawSphere:bool |
| `00F5` | `LOCATE_PLAYER_ANY_MEANS_3D` | Player | LocateAnyMeans3D | condicion | Generated | self:Player, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `00F6` | `LOCATE_PLAYER_ON_FOOT_3D` | Player | LocateOnFoot3D | condicion | Generated | self:Player, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `00F7` | `LOCATE_PLAYER_IN_CAR_3D` | Player | LocateInCar3D | condicion | Generated | self:Player, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `00F8` | `LOCATE_STOPPED_PLAYER_ANY_MEANS_3D` | Player | LocateStoppedAnyMeans3D | condicion | Generated | self:Player, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `00F9` | `LOCATE_STOPPED_PLAYER_ON_FOOT_3D` | Player | LocateStoppedOnFoot3D | condicion | Generated | self:Player, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `00FA` | `LOCATE_STOPPED_PLAYER_IN_CAR_3D` | Player | LocateStoppedInCar3D | condicion | Generated | self:Player, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `00FB` | `LOCATE_PLAYER_ANY_MEANS_CHAR_3D` | Player | LocateAnyMeansChar3D | condicion | Generated | self:Player, target:Char, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `00FC` | `LOCATE_PLAYER_ON_FOOT_CHAR_3D` | Player | LocateOnFootChar3D | condicion | Generated | self:Player, target:Char, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `00FD` | `LOCATE_PLAYER_IN_CAR_CHAR_3D` | Player | LocateInCarChar3D | condicion | Generated | self:Player, target:Char, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `00FE` | `LOCATE_CHAR_ANY_MEANS_3D` | Char | LocateAnyMeans3D | condicion | Generated | self:Char, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `00FF` | `LOCATE_CHAR_ON_FOOT_3D` | Char | LocateOnFoot3D | condicion | Generated | self:Char, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0100` | `LOCATE_CHAR_IN_CAR_3D` | Char | LocateInCar3D | condicion | Generated | self:Char, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0101` | `LOCATE_STOPPED_CHAR_ANY_MEANS_3D` | Char | LocateStoppedAnyMeans3D | condicion | Generated | self:Char, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0102` | `LOCATE_STOPPED_CHAR_ON_FOOT_3D` | Char | LocateStoppedOnFoot3D | condicion | Generated | self:Char, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0103` | `LOCATE_STOPPED_CHAR_IN_CAR_3D` | Char | LocateStoppedInCar3D | condicion | Generated | self:Char, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0104` | `LOCATE_CHAR_ANY_MEANS_CHAR_3D` | Char | LocateAnyMeansChar3D | condicion | Generated | self:Char, target:Char, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0105` | `LOCATE_CHAR_ON_FOOT_CHAR_3D` | Char | LocateOnFootChar3D | condicion | Generated | self:Char, target:Char, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0106` | `LOCATE_CHAR_IN_CAR_CHAR_3D` | Char | LocateInCarChar3D | condicion | Generated | self:Char, target:Char, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0107` | `CREATE_OBJECT` | Object | Create | constructor | Verified | modelId:model_object, x:float, y:float, z:float, out handle:Object |
| `0108` | `DELETE_OBJECT` | Object | Delete | accion | Verified | self:Object |
| `0109` | `ADD_SCORE` | Player | AddScore | accion | Generated | self:Player, money:int |
| `010A` | `IS_SCORE_GREATER` | Player | IsScoreGreater | condicion | Generated | self:Player, money:int |
| `010B` | `STORE_SCORE` | Player | StoreScore | accion | Generated | self:Player, out money:int |
| `010C` | `GIVE_REMOTE_CONTROLLED_CAR_TO_PLAYER` | Rc | GiveCarToPlayer | accion | Verified | player:Player, x:float, y:float, z:float, angle:float |
| `010D` | `ALTER_WANTED_LEVEL` | Player | AlterWantedLevel | accion | Generated | self:Player, wantedLevel:int |
| `010E` | `ALTER_WANTED_LEVEL_NO_DROP` | Player | AlterWantedLevelNoDrop | accion | Generated | self:Player, wantedLevel:int |
| `010F` | `IS_WANTED_LEVEL_GREATER` | Player | IsWantedLevelGreater | condicion | Generated | self:Player, wantedLevel:int |
| `0110` | `CLEAR_WANTED_LEVEL` | Player | ClearWantedLevel | accion | Ported | self:Player |
| `0111` | `SET_DEATHARREST_STATE` |  |  | accion | - | state:bool |
| `0112` | `HAS_DEATHARREST_BEEN_EXECUTED` |  |  | condicion | - |  |
| `0113` | `ADD_AMMO_TO_PLAYER` |  |  | unsupported | - |  |
| `0114` | `ADD_AMMO_TO_CHAR` | Char | AddAmmo | accion | Ported | self:Char, weaponType:WeaponType, ammo:int |
| `0115` | `ADD_AMMO_TO_CAR` |  |  | unsupported | - |  |
| `0116` | `IS_PLAYER_STILL_ALIVE` |  |  | unsupported | - |  |
| `0117` | `IS_PLAYER_DEAD` | Player | IsDead | condicion | Ported | self:Player |
| `0118` | `IS_CHAR_DEAD` | Char | IsDead | condicion | Ported | handle:any |
| `0119` | `IS_CAR_DEAD` | Car | IsDead | condicion | Ported | handle:any |
| `011A` | `SET_CHAR_THREAT_SEARCH` | Char | SetThreatSearch | accion | Ported | self:Char, pedThreat:int |
| `011B` | `SET_CHAR_THREAT_REACTION` |  |  | unsupported | - |  |
| `011C` | `SET_CHAR_OBJ_NO_OBJ` | Char | SetObjNoObj | accion | Generated | self:Char |
| `011D` | `ORDER_DRIVER_OUT_OF_CAR` |  |  | unsupported | - |  |
| `011E` | `ORDER_CHAR_TO_DRIVE_CAR` |  |  | unsupported | - |  |
| `011F` | `ADD_PATROL_POINT` |  |  | unsupported | - |  |
| `0120` | `IS_PLAYER_IN_GANGZONE` |  |  | unsupported | - |  |
| `0121` | `IS_PLAYER_IN_ZONE` | Player | IsInZone | condicion | Generated | self:Player, zone:zone_key |
| `0122` | `IS_PLAYER_PRESSING_HORN` | Player | IsPressingHorn | condicion | Generated | self:Player |
| `0123` | `HAS_CHAR_SPOTTED_PLAYER` | Char | HasSpottedPlayer | condicion | Generated | self:Char, player:Player |
| `0124` | `ORDER_CHAR_TO_BACKDOOR` |  |  | unsupported | - |  |
| `0125` | `ADD_CHAR_TO_GANG` |  |  | unsupported | - |  |
| `0126` | `IS_CHAR_OBJECTIVE_PASSED` | Char | IsObjectivePassed | condicion | Generated | self:Char |
| `0127` | `SET_CHAR_DRIVE_AGGRESSION` |  |  | unsupported | - |  |
| `0128` | `SET_CHAR_MAX_DRIVESPEED` |  |  | unsupported | - |  |
| `0129` | `CREATE_CHAR_INSIDE_CAR` | Char | CreateInsideCar | constructor | Generated | vehicle:Car, pedType:PedType, modelId:model_char, out handle:Char |
| `012A` | `WARP_PLAYER_FROM_CAR_TO_COORD` | Player | WarpFromCarToCoord | accion | Generated | self:Player, x:float, y:float, z:float |
| `012B` | `MAKE_CHAR_DO_NOTHING` |  |  | unsupported | - |  |
| `012C` | `SET_CHAR_INVINCIBLE` |  |  | unsupported | - |  |
| `012D` | `SET_PLAYER_INVINCIBLE` |  |  | unsupported | - |  |
| `012E` | `SET_CHAR_GRAPHIC_TYPE` |  |  | unsupported | - |  |
| `012F` | `SET_PLAYER_GRAPHIC_TYPE` |  |  | unsupported | - |  |
| `0130` | `HAS_PLAYER_BEEN_ARRESTED` |  |  | unsupported | - |  |
| `0131` | `STOP_CHAR_DRIVING` |  |  | unsupported | - |  |
| `0132` | `KILL_CHAR` |  |  | unsupported | - |  |
| `0133` | `SET_FAVOURITE_CAR_MODEL_FOR_CHAR` |  |  | unsupported | - |  |
| `0134` | `SET_CHAR_OCCUPATION` |  |  | unsupported | - |  |
| `0135` | `CHANGE_CAR_LOCK` |  |  | unsupported | - |  |
| `0136` | `SHAKE_CAM_WITH_POINT` |  |  | unsupported | - |  |
| `0137` | `IS_CAR_MODEL` | Car | IsModel | condicion | Generated | self:Car, modelId:model_vehicle |
| `0138` | `IS_CAR_REMAP` |  |  | unsupported | - |  |
| `0139` | `HAS_CAR_JUST_SUNK` |  |  | unsupported | - |  |
| `013A` | `SET_CAR_NO_COLLIDE` |  |  | unsupported | - |  |
| `013B` | `IS_CAR_DEAD_IN_AREA_2D` |  |  | unsupported | - |  |
| `013C` | `IS_CAR_DEAD_IN_AREA_3D` |  |  | unsupported | - |  |
| `013D` | `IS_TRAILER_ATTACHED` |  |  | unsupported | - |  |
| `013E` | `IS_CAR_ON_TRAILER` |  |  | unsupported | - |  |
| `013F` | `HAS_CAR_GOT_WEAPON` |  |  | unsupported | - |  |
| `0140` | `PARK` |  |  | unsupported | - |  |
| `0141` | `HAS_PARK_FINISHED` |  |  | unsupported | - |  |
| `0142` | `KILL_ALL_PASSENGERS` |  |  | unsupported | - |  |
| `0143` | `SET_CAR_BULLETPROOF` |  |  | unsupported | - |  |
| `0144` | `SET_CAR_FLAMEPROOF` |  |  | unsupported | - |  |
| `0145` | `SET_CAR_ROCKETPROOF` |  |  | unsupported | - |  |
| `0146` | `IS_CARBOMB_ACTIVE` |  |  | unsupported | - |  |
| `0147` | `GIVE_CAR_ALARM` |  |  | unsupported | - |  |
| `0148` | `PUT_CAR_ON_TRAILER` |  |  | unsupported | - |  |
| `0149` | `IS_CAR_CRUSHED` |  |  | unsupported | - |  |
| `014A` | `CREATE_GANG_CAR` |  |  | unsupported | - |  |
| `014B` | `CREATE_CAR_GENERATOR` | CarGenerator | Create | constructor | Generated | x:float, y:float, z:float, heading:float, modelId:model_vehicle, primaryColor:int, secondaryColor:int, forceSpawn:bool, alarmChance:int, doorLockChance:int, minDelay:int, maxDelay:int, out handle:CarGenerator |
| `014C` | `SWITCH_CAR_GENERATOR` | CarGenerator | Switch | accion | Generated | self:CarGenerator, amount:int |
| `014D` | `ADD_PAGER_MESSAGE` |  |  | unsupported | - |  |
| `014E` | `DISPLAY_ONSCREEN_TIMER` | Hud | DisplayTimer | accion | Generated | timer:int, direction:TimerDirection |
| `014F` | `CLEAR_ONSCREEN_TIMER` | Hud | ClearTimer | accion | Generated | timer:int |
| `0150` | `DISPLAY_ONSCREEN_COUNTER` | Hud | DisplayCounter | accion | Generated | counter:int, display:CounterDisplay |
| `0151` | `CLEAR_ONSCREEN_COUNTER` | Hud | ClearCounter | accion | Generated | counter:int |
| `0152` | `SET_ZONE_CAR_INFO` | Zone | SetCarInfo | accion | Ported | zone:zone_key, dayOrNight:DayOrNight, density:int, cuban:int, haitian:int, street:int, diaz:int, security:int, biker:int, player:int, golfer:int, gang9:int, cop:int |
| `0153` | `IS_CHAR_IN_GANG_ZONE` |  |  | unsupported | - |  |
| `0154` | `IS_CHAR_IN_ZONE` | Char | IsInZone | condicion | Verified | self:Char, zone:zone_key |
| `0155` | `SET_CAR_DENSITY` |  |  | unsupported | - |  |
| `0156` | `SET_PED_DENSITY` |  |  | unsupported | - |  |
| `0157` | `POINT_CAMERA_AT_PLAYER` | Camera | PointAtPlayer | accion | Generated | player:Player, mode:CameraMode, switchStyle:SwitchType |
| `0158` | `POINT_CAMERA_AT_CAR` | Camera | PointAtCar | accion | Generated | vehicle:Car, mode:CameraMode, switchStyle:SwitchType |
| `0159` | `POINT_CAMERA_AT_CHAR` | Camera | PointAtChar | accion | Generated | char:Char, mode:CameraMode, switchStyle:SwitchType |
| `015A` | `RESTORE_CAMERA` | Camera | Restore | accion | Ported |  |
| `015B` | `SHAKE_PAD` |  |  | unsupported | - |  |
| `015C` | `SET_ZONE_PED_INFO` | Zone | SetPedInfo | accion | Ported | zone:zone_key, dayOrNight:DayOrNight, density:int, cuban:int, haitian:int, street:int, diaz:int, security:int, biker:int, player:int, golfer:int, gang9:int, cop:int |
| `015D` | `SET_TIME_SCALE` | Clock | SetTimeScale | accion | Ported | scale:float |
| `015E` | `IS_CAR_IN_AIR` |  |  | unsupported | - |  |
| `015F` | `SET_FIXED_CAMERA_POSITION` | Camera | SetFixedPosition | accion | Generated | x:float, y:float, z:float, upVecOffsetX:float, upVecOffsetY:float, upVecOffsetZ:float |
| `0160` | `POINT_CAMERA_AT_POINT` | Camera | PointAtPoint | accion | Generated | x:float, y:float, z:float, switchStyle:SwitchType |
| `0161` | `ADD_BLIP_FOR_CAR_OLD` | Blip | AddForCarOld | constructor | Generated | vehicle:Car, color:BlipColor, display:BlipDisplay, out handle:Blip |
| `0162` | `ADD_BLIP_FOR_CHAR_OLD` | Blip | AddForCharOld | constructor | Generated | char:Char, color:BlipColor, display:BlipDisplay, out handle:Blip |
| `0163` | `ADD_BLIP_FOR_OBJECT_OLD` |  |  | unsupported | - |  |
| `0164` | `REMOVE_BLIP` | Blip | Remove | accion | Verified | self:Blip |
| `0165` | `CHANGE_BLIP_COLOUR` | Blip | ChangeColor | accion | Verified | self:Blip, color:BlipColor |
| `0166` | `DIM_BLIP` | Blip | Dim | accion | Generated | self:Blip, state:bool |
| `0167` | `ADD_BLIP_FOR_COORD_OLD` | Blip | AddForCoordOld | constructor | Generated | x:float, y:float, z:float, colour:BlipColor, display:BlipDisplay, out handle:Blip |
| `0168` | `CHANGE_BLIP_SCALE` | Blip | ChangeScale | accion | Generated | self:Blip, size:int |
| `0169` | `SET_FADING_COLOUR` | Camera | SetFadingColor | accion | Generated | r:int, g:int, b:int |
| `016A` | `DO_FADE` | Camera | DoFade | accion | Generated | time:int, direction:Fade |
| `016B` | `GET_FADING_STATUS` | Camera | GetFadingStatus | condicion | Generated |  |
| `016C` | `ADD_HOSPITAL_RESTART` | Restart | AddHospital | accion | Generated | x:float, y:float, z:float, heading:float |
| `016D` | `ADD_POLICE_RESTART` | Restart | AddPolice | accion | Generated | x:float, y:float, z:float, heading:float |
| `016E` | `OVERRIDE_NEXT_RESTART` | Restart | OverrideNext | accion | Generated | x:float, y:float, z:float, heading:float |
| `0170` | `GET_PLAYER_HEADING` | Player | GetHeading | accion | Generated | self:Player, out heading:float |
| `0171` | `SET_PLAYER_HEADING` | Player | SetHeading | accion | Ported | self:Player, heading:float |
| `0172` | `GET_CHAR_HEADING` | Char | GetHeading | accion | Generated | self:Char, out heading:float |
| `0173` | `SET_CHAR_HEADING` | Char | SetHeading | accion | Ported | self:Char, heading:float |
| `0174` | `GET_CAR_HEADING` | Car | GetHeading | accion | Generated | self:Car, out heading:float |
| `0175` | `SET_CAR_HEADING` | Car | SetHeading | accion | Ported | self:Car, heading:float |
| `0176` | `GET_OBJECT_HEADING` | Object | GetHeading | accion | Generated | self:Object, out heading:float |
| `0177` | `SET_OBJECT_HEADING` | Object | SetHeading | accion | Generated | self:Object, heading:float |
| `0178` | `IS_PLAYER_TOUCHING_OBJECT` |  |  | unsupported | - |  |
| `0179` | `IS_CHAR_TOUCHING_OBJECT` |  |  | unsupported | - |  |
| `017A` | `SET_PLAYER_AMMO` | Player | SetAmmo | accion | Ported | self:Player, weaponType:WeaponType, ammo:int |
| `017B` | `SET_CHAR_AMMO` |  |  | unsupported | - |  |
| `017C` | `SET_CAR_AMMO` |  |  | unsupported | - |  |
| `017D` | `LOAD_CAMERA_SPLINE` |  |  | unsupported | - |  |
| `017E` | `MOVE_CAMERA_ALONG_SPLINE` |  |  | unsupported | - |  |
| `017F` | `GET_CAMERA_POSITION_ALONG_SPLINE` |  |  | unsupported | - |  |
| `0180` | `DECLARE_MISSION_FLAG` |  |  | accion | - | flag:int |
| `0181` | `DECLARE_MISSION_FLAG_FOR_CONTACT` |  |  | accion | - |  |
| `0182` | `DECLARE_BASE_BRIEF_ID_FOR_CONTACT` |  |  | unsupported | - |  |
| `0183` | `IS_PLAYER_HEALTH_GREATER` | Player | IsHealthGreater | condicion | Generated | self:Player, health:int |
| `0184` | `IS_CHAR_HEALTH_GREATER` | Char | IsHealthGreater | condicion | Generated | self:Char, health:int |
| `0185` | `IS_CAR_HEALTH_GREATER` | Car | IsHealthGreater | condicion | Generated | self:Car, health:int |
| `0186` | `ADD_BLIP_FOR_CAR` | Blip | AddForCar | constructor | Verified | vehicle:Car, out handle:Blip |
| `0187` | `ADD_BLIP_FOR_CHAR` | Blip | AddForChar | constructor | Verified | char:Char, out handle:Blip |
| `0188` | `ADD_BLIP_FOR_OBJECT` | Blip | AddForObject | constructor | Generated | object:Object, out handle:Blip |
| `0189` | `ADD_BLIP_FOR_CONTACT_POINT` | Blip | AddForContactPoint | constructor | Generated | x:float, y:float, z:float, out handle:Blip |
| `018A` | `ADD_BLIP_FOR_COORD` | Blip | AddForCoord | constructor | Verified | x:float, y:float, z:float, out handle:Blip |
| `018B` | `CHANGE_BLIP_DISPLAY` | Blip | ChangeDisplay | accion | Generated | self:Blip, display:BlipDisplay |
| `018C` | `ADD_ONE_OFF_SOUND` | Sound | AddOneOffSound | accion | Ported | x:float, y:float, z:float, soundId:ScriptSound |
| `018D` | `ADD_CONTINUOUS_SOUND` | Sound | AddContinuous | constructor | Ported | x:float, y:float, z:float, soundId:ScriptSound, out handle:Sound |
| `018E` | `REMOVE_SOUND` | Sound | Remove | accion | Ported | self:Sound |
| `018F` | `IS_CAR_STUCK_ON_ROOF` | Car | IsStuckOnRoof | condicion | Generated | self:Car |
| `0190` | `ADD_UPSIDEDOWN_CAR_CHECK` | Car | AddUpsidedownCheck | accion | Generated | self:Car |
| `0191` | `REMOVE_UPSIDEDOWN_CAR_CHECK` | Car | RemoveUpsidedownCheck | accion | Generated | self:Car |
| `0192` | `SET_CHAR_OBJ_WAIT_ON_FOOT` | Char | SetObjWaitOnFoot | accion | Generated | self:Char |
| `0193` | `SET_CHAR_OBJ_FLEE_ON_FOOT_TILL_SAFE` | Char | SetObjFleeOnFootTillSafe | accion | Generated | self:Char |
| `0194` | `SET_CHAR_OBJ_GUARD_SPOT` | Char | SetObjGuardSpot | accion | Generated | self:Char, x:float, y:float, z:float |
| `0195` | `SET_CHAR_OBJ_GUARD_AREA` |  |  | unsupported | - |  |
| `0196` | `SET_CHAR_OBJ_WAIT_IN_CAR` |  |  | unsupported | - |  |
| `0197` | `IS_PLAYER_IN_AREA_ON_FOOT_2D` | Player | IsInAreaOnFoot2D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `0198` | `IS_PLAYER_IN_AREA_IN_CAR_2D` | Player | IsInAreaInCar2D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `0199` | `IS_PLAYER_STOPPED_IN_AREA_2D` | Player | IsStoppedInArea2D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `019A` | `IS_PLAYER_STOPPED_IN_AREA_ON_FOOT_2D` | Player | IsStoppedInAreaOnFoot2D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `019B` | `IS_PLAYER_STOPPED_IN_AREA_IN_CAR_2D` | Player | IsStoppedInAreaInCar2D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `019C` | `IS_PLAYER_IN_AREA_ON_FOOT_3D` | Player | IsInAreaOnFoot3D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `019D` | `IS_PLAYER_IN_AREA_IN_CAR_3D` | Player | IsInAreaInCar3D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `019E` | `IS_PLAYER_STOPPED_IN_AREA_3D` | Player | IsStoppedInArea3D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `019F` | `IS_PLAYER_STOPPED_IN_AREA_ON_FOOT_3D` | Player | IsStoppedInAreaOnFoot3D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `01A0` | `IS_PLAYER_STOPPED_IN_AREA_IN_CAR_3D` | Player | IsStoppedInAreaInCar3D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `01A1` | `IS_CHAR_IN_AREA_ON_FOOT_2D` | Char | IsInAreaOnFoot2D | condicion | Generated | self:Char, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `01A2` | `IS_CHAR_IN_AREA_IN_CAR_2D` | Char | IsInAreaInCar2D | condicion | Generated | self:Char, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `01A3` | `IS_CHAR_STOPPED_IN_AREA_2D` | Char | IsStoppedInArea2D | condicion | Generated | self:Char, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `01A4` | `IS_CHAR_STOPPED_IN_AREA_ON_FOOT_2D` | Char | IsStoppedInAreaOnFoot2D | condicion | Generated | self:Char, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `01A5` | `IS_CHAR_STOPPED_IN_AREA_IN_CAR_2D` | Char | IsStoppedInAreaInCar2D | condicion | Generated | self:Char, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `01A6` | `IS_CHAR_IN_AREA_ON_FOOT_3D` | Char | IsInAreaOnFoot3D | condicion | Generated | self:Char, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `01A7` | `IS_CHAR_IN_AREA_IN_CAR_3D` | Char | IsInAreaInCar3D | condicion | Generated | self:Char, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `01A8` | `IS_CHAR_STOPPED_IN_AREA_3D` | Char | IsStoppedInArea3D | condicion | Generated | self:Char, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `01A9` | `IS_CHAR_STOPPED_IN_AREA_ON_FOOT_3D` | Char | IsStoppedInAreaOnFoot3D | condicion | Generated | self:Char, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `01AA` | `IS_CHAR_STOPPED_IN_AREA_IN_CAR_3D` | Char | IsStoppedInAreaInCar3D | condicion | Generated | self:Char, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `01AB` | `IS_CAR_STOPPED_IN_AREA_2D` | Car | IsStoppedInArea2D | condicion | Generated | self:Car, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `01AC` | `IS_CAR_STOPPED_IN_AREA_3D` | Car | IsStoppedInArea3D | condicion | Generated | self:Car, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `01AD` | `LOCATE_CAR_2D` | Car | Locate2D | condicion | Generated | self:Car, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `01AE` | `LOCATE_STOPPED_CAR_2D` | Car | LocateStopped2D | condicion | Generated | self:Car, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `01AF` | `LOCATE_CAR_3D` | Car | Locate3D | condicion | Generated | self:Car, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `01B0` | `LOCATE_STOPPED_CAR_3D` | Car | LocateStopped3D | condicion | Generated | self:Car, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `01B1` | `GIVE_WEAPON_TO_PLAYER` | Player | GiveWeapon | accion | Ported | self:Player, weaponType:WeaponType, ammo:int |
| `01B2` | `GIVE_WEAPON_TO_CHAR` | Char | GiveWeapon | accion | Verified | self:Char, weaponType:WeaponType, ammo:int |
| `01B3` | `GIVE_WEAPON_TO_CAR` |  |  | unsupported | - |  |
| `01B4` | `SET_PLAYER_CONTROL` | Player | SetControl | accion | Ported | self:Player, state:bool |
| `01B5` | `FORCE_WEATHER` | Weather | Force | accion | Ported | type:WeatherType |
| `01B6` | `FORCE_WEATHER_NOW` | Weather | ForceNow | accion | Ported | type:WeatherType |
| `01B7` | `RELEASE_WEATHER` | Weather | Release | accion | Ported |  |
| `01B8` | `SET_CURRENT_PLAYER_WEAPON` | Player | SetCurrentWeapon | accion | Ported | self:Player, weaponType:WeaponType |
| `01B9` | `SET_CURRENT_CHAR_WEAPON` | Char | SetCurrentWeapon | accion | Ported | self:Char, weaponType:WeaponType |
| `01BA` | `SET_CURRENT_CAR_WEAPON` |  |  | unsupported | - |  |
| `01BB` | `GET_OBJECT_COORDINATES` | Object | GetCoordinates | accion | Verified | self:Object, out x:float, out y:float, out z:float |
| `01BC` | `SET_OBJECT_COORDINATES` | Object | SetCoordinates | accion | Generated | self:Object, x:float, y:float, z:float |
| `01BD` | `GET_GAME_TIMER` | Clock | GetGameTimer | accion | Verified | out time:int |
| `01BE` | `TURN_CHAR_TO_FACE_COORD` | Char | TurnToFaceCoord | accion | Generated | self:Char, x:float, y:float, z:float |
| `01BF` | `TURN_PLAYER_TO_FACE_COORD` |  |  | unsupported | - |  |
| `01C0` | `STORE_WANTED_LEVEL` | Player | StoreWantedLevel | accion | Generated | self:Player, out wantedLevel:int |
| `01C1` | `IS_CAR_STOPPED` | Car | IsStopped | condicion | Ported | self:Car |
| `01C2` | `MARK_CHAR_AS_NO_LONGER_NEEDED` | Char | MarkAsNoLongerNeeded | accion | Ported | self:Char |
| `01C3` | `MARK_CAR_AS_NO_LONGER_NEEDED` | Car | MarkAsNoLongerNeeded | accion | Ported | self:Car |
| `01C4` | `MARK_OBJECT_AS_NO_LONGER_NEEDED` | Object | MarkAsNoLongerNeeded | accion | Ported | self:Object |
| `01C5` | `DONT_REMOVE_CHAR` | Char | DontRemove | accion | Generated | self:Char |
| `01C6` | `DONT_REMOVE_CAR` |  |  | unsupported | - |  |
| `01C7` | `DONT_REMOVE_OBJECT` | Object | DontRemove | accion | Generated | self:Object |
| `01C8` | `CREATE_CHAR_AS_PASSENGER` | Char | CreateAsPassenger | constructor | Generated | vehicle:Car, pedType:PedType, modelId:model_char, seat:SeatId, out handle:Char |
| `01C9` | `SET_CHAR_OBJ_KILL_CHAR_ON_FOOT` | Char | SetObjKillCharOnFoot | accion | Generated | self:Char, target:Char |
| `01CA` | `SET_CHAR_OBJ_KILL_PLAYER_ON_FOOT` | Char | SetObjKillPlayerOnFoot | accion | Generated | self:Char, target:Player |
| `01CB` | `SET_CHAR_OBJ_KILL_CHAR_ANY_MEANS` | Char | SetObjKillCharAnyMeans | accion | Generated | self:Char, target:Char |
| `01CC` | `SET_CHAR_OBJ_KILL_PLAYER_ANY_MEANS` | Char | SetObjKillPlayerAnyMeans | accion | Generated | self:Char, target:Player |
| `01CD` | `SET_CHAR_OBJ_FLEE_CHAR_ON_FOOT_TILL_SAFE` |  |  | unsupported | - |  |
| `01CE` | `SET_CHAR_OBJ_FLEE_PLAYER_ON_FOOT_TILL_SAFE` | Char | SetObjFleePlayerOnFootTillSafe | accion | Generated | self:Char, target:Player |
| `01CF` | `SET_CHAR_OBJ_FLEE_CHAR_ON_FOOT_ALWAYS` | Char | SetObjFleeCharOnFootAlways | accion | Generated | self:Char, target:Char |
| `01D0` | `SET_CHAR_OBJ_FLEE_PLAYER_ON_FOOT_ALWAYS` | Char | SetObjFleePlayerOnFootAlways | accion | Generated | self:Char, target:Player |
| `01D1` | `SET_CHAR_OBJ_GOTO_CHAR_ON_FOOT` | Char | SetObjGotoCharOnFoot | accion | Generated | self:Char, target:Char |
| `01D2` | `SET_CHAR_OBJ_GOTO_PLAYER_ON_FOOT` | Char | SetObjGotoPlayerOnFoot | accion | Generated | self:Char, target:Player |
| `01D3` | `SET_CHAR_OBJ_LEAVE_CAR` | Char | SetObjLeaveCar | accion | Generated | self:Char, vehicle:Car |
| `01D4` | `SET_CHAR_OBJ_ENTER_CAR_AS_PASSENGER` | Char | SetObjEnterCarAsPassenger | accion | Generated | self:Char, vehicle:Car |
| `01D5` | `SET_CHAR_OBJ_ENTER_CAR_AS_DRIVER` | Char | SetObjEnterCarAsDriver | accion | Generated | self:Char, vehicle:Car |
| `01D6` | `SET_CHAR_OBJ_FOLLOW_CAR_IN_CAR` |  |  | unsupported | - |  |
| `01D7` | `SET_CHAR_OBJ_FIRE_AT_OBJECT_FROM_VEHICLE` |  |  | unsupported | - |  |
| `01D8` | `SET_CHAR_OBJ_DESTROY_OBJECT` | Char | SetObjDestroyObject | accion | Generated | self:Char, handle:Object |
| `01D9` | `SET_CHAR_OBJ_DESTROY_CAR` | Char | SetObjDestroyCar | accion | Generated | self:Char, vehicle:Car |
| `01DA` | `SET_CHAR_OBJ_GOTO_AREA_ON_FOOT` |  |  | unsupported | - |  |
| `01DB` | `SET_CHAR_OBJ_GOTO_AREA_IN_CAR` |  |  | unsupported | - |  |
| `01DC` | `SET_CHAR_OBJ_FOLLOW_CAR_ON_FOOT_WITH_OFFSET` |  |  | unsupported | - |  |
| `01DD` | `SET_CHAR_OBJ_GUARD_ATTACK` |  |  | unsupported | - |  |
| `01DE` | `SET_CHAR_AS_LEADER` | Char | FollowChar | accion | Generated | self:Char, leader:Char |
| `01DF` | `SET_PLAYER_AS_LEADER` | Char | FollowPlayer | accion | Generated | self:Char, leader:Player |
| `01E0` | `LEAVE_GROUP` | Char | LeaveGroup | accion | Generated | self:Char |
| `01E1` | `SET_CHAR_OBJ_FOLLOW_ROUTE` | Char | SetObjFollowRoute | accion | Generated | self:Char, routeId:int, mode:FollowRoute |
| `01E2` | `ADD_ROUTE_POINT` | Path | AddRoutePoint | accion | Generated | routeId:int, x:float, y:float, z:float |
| `01E3` | `PRINT_WITH_NUMBER_BIG` | Text | PrintWithNumberBig | accion | Generated | key:gxt_key, num:int, duration:int, style:TextStyle |
| `01E4` | `PRINT_WITH_NUMBER` | Text | PrintWithNumber | accion | Generated | key:gxt_key, num:int, duration:int, flag:int |
| `01E5` | `PRINT_WITH_NUMBER_NOW` | Text | PrintWithNumberNow | accion | Generated | key:gxt_key, num:int, duration:int, flag:int |
| `01E6` | `PRINT_WITH_NUMBER_SOON` |  |  | unsupported | - |  |
| `01E7` | `SWITCH_ROADS_ON` | Path | SwitchRoadsOn | accion | Ported | leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float |
| `01E8` | `SWITCH_ROADS_OFF` | Path | SwitchRoadsOff | accion | Ported | leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float |
| `01E9` | `GET_NUMBER_OF_PASSENGERS` | Car | GetNumberOfPassengers | accion | Generated | self:Car, out count:int |
| `01EA` | `GET_MAXIMUM_NUMBER_OF_PASSENGERS` | Car | GetMaximumNumberOfPassengers | accion | Generated | self:Car, out count:int |
| `01EB` | `SET_CAR_DENSITY_MULTIPLIER` | World | SetCarDensityMultiplier | accion | Generated | multiplier:float |
| `01EC` | `SET_CAR_HEAVY` | Car | SetHeavy | accion | Ported | self:Car, state:bool |
| `01ED` | `CLEAR_CHAR_THREAT_SEARCH` | Char | ClearThreatSearch | accion | Ported | self:Char |
| `01EE` | `ACTIVATE_CRANE` |  |  | unsupported | - |  |
| `01EF` | `DEACTIVATE_CRANE` |  |  | unsupported | - |  |
| `01F0` | `SET_MAX_WANTED_LEVEL` | Game | SetMaxWantedLevel | accion | Generated | wantedLevel:int |
| `01F1` | `SAVE_VAR_INT` |  |  | unsupported | - |  |
| `01F2` | `SAVE_VAR_FLOAT` |  |  | unsupported | - |  |
| `01F3` | `IS_CAR_IN_AIR_PROPER` | Car | IsInAirProper | condicion | Generated | self:Car |
| `01F4` | `IS_CAR_UPSIDEDOWN` | Car | IsUpsidedown | condicion | Generated | self:Car |
| `01F5` | `GET_PLAYER_CHAR` | Player | GetChar | accion | Generated | self:Player, out handle:Char |
| `01F6` | `CANCEL_OVERRIDE_RESTART` | Restart | CancelOverride | accion | Ported |  |
| `01F7` | `SET_POLICE_IGNORE_PLAYER` | Game | SetPoliceIgnorePlayer | accion | Generated | player:Player, state:bool |
| `01F8` | `ADD_PAGER_MESSAGE_WITH_NUMBER` |  |  | unsupported | - |  |
| `01F9` | `START_KILL_FRENZY` | KillFrenzy | Start | accion | Generated | text:gxt_key, weaponType:WeaponType, timeInMs:int, targetsNum:int, targetModel1:model_any, targetModel2:model_any, targetModel3:model_any, targetModel4:model_any, betaSoundsAndMessages:bool |
| `01FA` | `READ_KILL_FRENZY_STATUS` | KillFrenzy | ReadStatus | accion | Generated | out status:int |
| `01FB` | `SQRT` | Math | Sqrt | accion | - | num:float, out result:float |
| `01FC` | `LOCATE_PLAYER_ANY_MEANS_CAR_2D` | Player | LocateAnyMeansCar2D | condicion | Generated | self:Player, handle:Car, xRadius:float, yRadius:float, drawSphere:bool |
| `01FD` | `LOCATE_PLAYER_ON_FOOT_CAR_2D` | Player | LocateOnFootCar2D | condicion | Generated | self:Player, handle:Car, xRadius:float, yRadius:float, drawSphere:bool |
| `01FE` | `LOCATE_PLAYER_IN_CAR_CAR_2D` | Player | LocateInCarCar2D | condicion | Generated | self:Player, handle:Car, xRadius:float, yRadius:float, drawSphere:bool |
| `01FF` | `LOCATE_PLAYER_ANY_MEANS_CAR_3D` | Player | LocateAnyMeansCar3D | condicion | Generated | self:Player, handle:Car, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0200` | `LOCATE_PLAYER_ON_FOOT_CAR_3D` | Player | LocateOnFootCar3D | condicion | Generated | self:Player, handle:Car, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0201` | `LOCATE_PLAYER_IN_CAR_CAR_3D` | Player | LocateInCarCar3D | condicion | Generated | self:Player, handle:Car, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0202` | `LOCATE_CHAR_ANY_MEANS_CAR_2D` | Char | LocateAnyMeansCar2D | condicion | Generated | self:Char, vehicle:Car, xRadius:float, yRadius:float, drawSphere:bool |
| `0203` | `LOCATE_CHAR_ON_FOOT_CAR_2D` | Char | LocateOnFootCar2D | condicion | Generated | self:Char, vehicle:Car, xRadius:float, yRadius:float, drawSphere:bool |
| `0204` | `LOCATE_CHAR_IN_CAR_CAR_2D` | Char | LocateInCarCar2D | condicion | Generated | self:Char, handle:Car, xRadius:float, yRadius:float, drawSphere:bool |
| `0205` | `LOCATE_CHAR_ANY_MEANS_CAR_3D` | Char | LocateAnyMeansCar3D | condicion | Generated | self:Char, vehicle:Car, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0206` | `LOCATE_CHAR_ON_FOOT_CAR_3D` | Char | LocateOnFootCar3D | condicion | Generated | self:Char, vehicle:Car, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0207` | `LOCATE_CHAR_IN_CAR_CAR_3D` | Char | LocateInCarCar3D | condicion | Generated | self:Char, vehicle:Car, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0208` | `GENERATE_RANDOM_FLOAT_IN_RANGE` | Math | RandomFloatInRange | accion | - | min:float, max:float, out result:float |
| `0209` | `GENERATE_RANDOM_INT_IN_RANGE` | Math | RandomIntInRange | accion | - | min:int, max:int, out result:int |
| `020A` | `LOCK_CAR_DOORS` | Car | LockDoors | accion | Ported | self:Car, lockStatus:CarLock |
| `020B` | `EXPLODE_CAR` | Car | Explode | accion | Ported | self:Car |
| `020C` | `ADD_EXPLOSION` | Fx | AddExplosion | accion | Generated | x:float, y:float, z:float, type:ExplosionType |
| `020D` | `IS_CAR_UPRIGHT` | Car | IsUpright | condicion | Ported | self:Car |
| `020E` | `TURN_CHAR_TO_FACE_CHAR` | Char | TurnToFaceChar | accion | Generated | self:Char, char:Char |
| `020F` | `TURN_CHAR_TO_FACE_PLAYER` | Char | TurnToFacePlayer | accion | Generated | self:Char, player:Player |
| `0210` | `TURN_PLAYER_TO_FACE_CHAR` | Player | TurnToFaceChar | accion | Generated | self:Player, char:Char |
| `0211` | `SET_CHAR_OBJ_GOTO_COORD_ON_FOOT` | Char | SetObjGotoCoordOnFoot | accion | Generated | self:Char, x:float, y:float |
| `0212` | `SET_CHAR_OBJ_GOTO_COORD_IN_CAR` |  |  | unsupported | - |  |
| `0213` | `CREATE_PICKUP` | Pickup | Create | constructor | Generated | modelId:model_object, pickupType:PickupType, x:float, y:float, z:float, out handle:Pickup |
| `0214` | `HAS_PICKUP_BEEN_COLLECTED` | Pickup | HasBeenCollected | condicion | Ported | self:Pickup |
| `0215` | `REMOVE_PICKUP` | Pickup | Remove | accion | Verified | self:Pickup |
| `0216` | `SET_TAXI_LIGHTS` | Car | SetTaxiLights | accion | Ported | self:Car, state:bool |
| `0217` | `PRINT_BIG_Q` | Text | PrintBigQ | accion | Generated | key:gxt_key, duration:int, style:TextStyle |
| `0218` | `PRINT_WITH_NUMBER_BIG_Q` |  |  | unsupported | - |  |
| `0219` | `SET_GARAGE` | Garage | Create | constructor | Generated | leftBottomX:float, leftBottomY:float, leftBottomZ:float, frontX:float, frontY:float, rightTopX:float, rightTopY:float, rightTopZ:float, type:GarageType, out handle:Garage |
| `021A` | `SET_GARAGE_WITH_CAR_MODEL` |  |  | unsupported | - |  |
| `021B` | `SET_TARGET_CAR_FOR_MISSION_GARAGE` | Garage | SetTargetCarForMission | accion | Ported | self:Garage, vehicle:Car |
| `021C` | `IS_CAR_IN_MISSION_GARAGE` | Garage | IsCarInMission | condicion | Ported | self:Garage |
| `021D` | `SET_FREE_BOMBS` |  |  | unsupported | - |  |
| `021E` | `SET_POWERPOINT` |  |  | unsupported | - |  |
| `021F` | `SET_ALL_TAXI_LIGHTS` |  |  | unsupported | - |  |
| `0220` | `IS_CAR_ARMED_WITH_ANY_BOMB` |  |  | unsupported | - |  |
| `0221` | `APPLY_BRAKES_TO_PLAYERS_CAR` | Player | ApplyBrakesToCar | accion | Generated | self:Player, state:bool |
| `0222` | `SET_PLAYER_HEALTH` | Player | SetHealth | accion | Generated | self:Player, health:int |
| `0223` | `SET_CHAR_HEALTH` | Char | SetHealth | accion | Generated | self:Char, health:int |
| `0224` | `SET_CAR_HEALTH` | Car | SetHealth | accion | Verified | self:Car, health:int |
| `0225` | `GET_PLAYER_HEALTH` | Player | GetHealth | accion | Verified | self:Player, out health:int |
| `0226` | `GET_CHAR_HEALTH` | Char | GetHealth | accion | Verified | self:Char, out health:int |
| `0227` | `GET_CAR_HEALTH` | Car | GetHealth | accion | Verified | self:Car, out health:int |
| `0228` | `IS_CAR_ARMED_WITH_BOMB` |  |  | unsupported | - |  |
| `0229` | `CHANGE_CAR_COLOUR` | Car | ChangeColor | accion | Verified | self:Car, color1:int, color2:int |
| `022A` | `SWITCH_PED_ROADS_ON` | Path | SwitchPedRoadsOn | accion | Ported | leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float |
| `022B` | `SWITCH_PED_ROADS_OFF` | Path | SwitchPedRoadsOff | accion | Ported | leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float |
| `022C` | `CHAR_LOOK_AT_CHAR_ALWAYS` | Char | LookAtCharAlways | accion | Generated | self:Char, target:Char |
| `022D` | `CHAR_LOOK_AT_PLAYER_ALWAYS` | Char | LookAtPlayerAlways | accion | Generated | self:Char, target:Player |
| `022E` | `PLAYER_LOOK_AT_CHAR_ALWAYS` | Player | LookAtCharAlways | accion | Generated | self:Player, target:Char |
| `022F` | `STOP_CHAR_LOOKING` | Char | StopLooking | accion | Ported | self:Char |
| `0230` | `STOP_PLAYER_LOOKING` | Player | StopLooking | accion | Generated | self:Player |
| `0231` | `SWITCH_HELICOPTER` |  |  | unsupported | - |  |
| `0232` | `SET_GANG_ATTITUDE` |  |  | unsupported | - |  |
| `0233` | `SET_GANG_GANG_ATTITUDE` |  |  | unsupported | - |  |
| `0234` | `SET_GANG_PLAYER_ATTITUDE` |  |  | unsupported | - |  |
| `0235` | `SET_GANG_PED_MODELS` | Gang | SetPedModels | accion | Ported | gangId:GangType, modelId1:model_char, modelId2:model_char |
| `0236` | `SET_GANG_CAR_MODEL` | Gang | SetCarModel | accion | Ported | gangId:GangType, modelId:model_vehicle |
| `0237` | `SET_GANG_WEAPONS` | Gang | SetWeapons | accion | Ported | gangId:GangType, weaponType1:WeaponType, weaponType2:WeaponType |
| `0238` | `SET_CHAR_OBJ_RUN_TO_AREA` |  |  | unsupported | - |  |
| `0239` | `SET_CHAR_OBJ_RUN_TO_COORD` | Char | SetObjRunToCoord | accion | Generated | self:Char, x:float, y:float |
| `023A` | `IS_PLAYER_TOUCHING_OBJECT_ON_FOOT` |  |  | unsupported | - |  |
| `023B` | `IS_CHAR_TOUCHING_OBJECT_ON_FOOT` |  |  | unsupported | - |  |
| `023C` | `LOAD_SPECIAL_CHARACTER` | Streaming | LoadSpecialCharacter | accion | Generated | slotId:int, modelName:string |
| `023D` | `HAS_SPECIAL_CHARACTER_LOADED` | Streaming | HasSpecialCharacterLoaded | condicion | Generated | slotId:int |
| `023E` | `FLASH_CAR` |  |  | unsupported | - |  |
| `023F` | `FLASH_CHAR` |  |  | unsupported | - |  |
| `0240` | `FLASH_OBJECT` |  |  | unsupported | - |  |
| `0241` | `IS_PLAYER_IN_REMOTE_MODE` | Player | IsInRemoteMode | condicion | Generated | self:Player |
| `0242` | `ARM_CAR_WITH_BOMB` |  |  | unsupported | - |  |
| `0243` | `SET_CHAR_PERSONALITY` | Char | SetPersonality | accion | Ported | self:Char, pedstat:PedStat |
| `0244` | `SET_CUTSCENE_OFFSET` | Cutscene | SetOffset | accion | Verified | x:float, y:float, z:float |
| `0245` | `SET_ANIM_GROUP_FOR_CHAR` | Char | SetAnimGroup | accion | Ported | self:Char, animGroup:AnimGroup |
| `0246` | `SET_ANIM_GROUP_FOR_PLAYER` |  |  | unsupported | - |  |
| `0247` | `REQUEST_MODEL` | Streaming | RequestModel | accion | Verified | modelId:model_any |
| `0248` | `HAS_MODEL_LOADED` | Streaming | HasModelLoaded | condicion | Verified | modelId:model_any |
| `0249` | `MARK_MODEL_AS_NO_LONGER_NEEDED` | Streaming | MarkModelAsNoLongerNeeded | accion | Verified | modelId:model_any |
| `024A` | `GRAB_PHONE` | Phone | Grab | constructor | Ported | x:float, y:float, out handle:Phone |
| `024B` | `SET_REPEATED_PHONE_MESSAGE` |  |  | unsupported | - |  |
| `024C` | `SET_PHONE_MESSAGE` |  |  | unsupported | - |  |
| `024D` | `HAS_PHONE_DISPLAYED_MESSAGE` |  |  | unsupported | - |  |
| `024E` | `TURN_PHONE_OFF` | Phone | TurnOff | accion | Ported | self:Phone |
| `024F` | `DRAW_CORONA` | Fx | DrawCorona | accion | Generated | x:float, y:float, z:float, size:float, coronaType:CoronaType, flareType:FlareType, r:int, g:int, b:int |
| `0250` | `DRAW_LIGHT` |  |  | unsupported | - |  |
| `0251` | `STORE_WEATHER` |  |  | unsupported | - |  |
| `0252` | `RESTORE_WEATHER` |  |  | unsupported | - |  |
| `0253` | `STORE_CLOCK` | Clock | Store | accion | Ported |  |
| `0254` | `RESTORE_CLOCK` | Clock | Restore | accion | Ported |  |
| `0255` | `RESTART_CRITICAL_MISSION` |  |  | unsupported | - |  |
| `0256` | `IS_PLAYER_PLAYING` | Player | IsPlaying | condicion | Verified | self:Player |
| `0257` | `SET_COLL_OBJ_NO_OBJ` |  |  | unsupported | - |  |
| `0258` | `SET_COLL_OBJ_WAIT_ON_FOOT` |  |  | unsupported | - |  |
| `0259` | `SET_COLL_OBJ_FLEE_ON_FOOT_TILL_SAFE` |  |  | unsupported | - |  |
| `025A` | `SET_COLL_OBJ_GUARD_SPOT` |  |  | unsupported | - |  |
| `025B` | `SET_COLL_OBJ_GUARD_AREA` |  |  | unsupported | - |  |
| `025C` | `SET_COLL_OBJ_WAIT_IN_CAR` |  |  | unsupported | - |  |
| `025D` | `SET_COLL_OBJ_KILL_CHAR_ON_FOOT` |  |  | unsupported | - |  |
| `025E` | `SET_COLL_OBJ_KILL_PLAYER_ON_FOOT` |  |  | unsupported | - |  |
| `025F` | `SET_COLL_OBJ_KILL_CHAR_ANY_MEANS` |  |  | unsupported | - |  |
| `0260` | `SET_COLL_OBJ_KILL_PLAYER_ANY_MEANS` |  |  | unsupported | - |  |
| `0261` | `SET_COLL_OBJ_FLEE_CHAR_ON_FOOT_TILL_SAFE` |  |  | unsupported | - |  |
| `0262` | `SET_COLL_OBJ_FLEE_PLAYER_ON_FOOT_TILL_SAFE` |  |  | unsupported | - |  |
| `0263` | `SET_COLL_OBJ_FLEE_CHAR_ON_FOOT_ALWAYS` |  |  | unsupported | - |  |
| `0264` | `SET_COLL_OBJ_FLEE_PLAYER_ON_FOOT_ALWAYS` |  |  | unsupported | - |  |
| `0265` | `SET_COLL_OBJ_GOTO_CHAR_ON_FOOT` |  |  | unsupported | - |  |
| `0266` | `SET_COLL_OBJ_GOTO_PLAYER_ON_FOOT` |  |  | unsupported | - |  |
| `0267` | `SET_COLL_OBJ_LEAVE_CAR` |  |  | unsupported | - |  |
| `0268` | `SET_COLL_OBJ_ENTER_CAR_AS_PASSENGER` |  |  | unsupported | - |  |
| `0269` | `SET_COLL_OBJ_ENTER_CAR_AS_DRIVER` |  |  | unsupported | - |  |
| `026A` | `SET_COLL_OBJ_FOLLOW_CAR_IN_CAR` |  |  | unsupported | - |  |
| `026B` | `SET_COLL_OBJ_FIRE_AT_OBJECT_FROM_VEHICLE` |  |  | unsupported | - |  |
| `026C` | `SET_COLL_OBJ_DESTROY_OBJECT` |  |  | unsupported | - |  |
| `026D` | `SET_COLL_OBJ_DESTROY_CAR` |  |  | unsupported | - |  |
| `026E` | `SET_COLL_OBJ_GOTO_AREA_ON_FOOT` |  |  | unsupported | - |  |
| `026F` | `SET_COLL_OBJ_GOTO_AREA_IN_CAR` |  |  | unsupported | - |  |
| `0270` | `SET_COLL_OBJ_FOLLOW_CAR_ON_FOOT_WITH_OFFSET` |  |  | unsupported | - |  |
| `0271` | `SET_COLL_OBJ_GUARD_ATTACK` |  |  | unsupported | - |  |
| `0272` | `SET_COLL_OBJ_FOLLOW_ROUTE` |  |  | unsupported | - |  |
| `0273` | `SET_COLL_OBJ_GOTO_COORD_ON_FOOT` |  |  | unsupported | - |  |
| `0274` | `SET_COLL_OBJ_GOTO_COORD_IN_CAR` |  |  | unsupported | - |  |
| `0275` | `SET_COLL_OBJ_RUN_TO_AREA` |  |  | unsupported | - |  |
| `0276` | `SET_COLL_OBJ_RUN_TO_COORD` |  |  | unsupported | - |  |
| `0277` | `ADD_PEDS_IN_AREA_TO_COLL` |  |  | unsupported | - |  |
| `0278` | `ADD_PEDS_IN_VEHICLE_TO_COLL` |  |  | unsupported | - |  |
| `0279` | `CLEAR_COLL` |  |  | unsupported | - |  |
| `027A` | `IS_COLL_IN_CARS` |  |  | unsupported | - |  |
| `027B` | `LOCATE_COLL_ANY_MEANS_2D` |  |  | unsupported | - |  |
| `027C` | `LOCATE_COLL_ON_FOOT_2D` |  |  | unsupported | - |  |
| `027D` | `LOCATE_COLL_IN_CAR_2D` |  |  | unsupported | - |  |
| `027E` | `LOCATE_STOPPED_COLL_ANY_MEANS_2D` |  |  | unsupported | - |  |
| `027F` | `LOCATE_STOPPED_COLL_ON_FOOT_2D` |  |  | unsupported | - |  |
| `0280` | `LOCATE_STOPPED_COLL_IN_CAR_2D` |  |  | unsupported | - |  |
| `0281` | `LOCATE_COLL_ANY_MEANS_CHAR_2D` |  |  | unsupported | - |  |
| `0282` | `LOCATE_COLL_ON_FOOT_CHAR_2D` |  |  | unsupported | - |  |
| `0283` | `LOCATE_COLL_IN_CAR_CHAR_2D` |  |  | unsupported | - |  |
| `0284` | `LOCATE_COLL_ANY_MEANS_CAR_2D` |  |  | unsupported | - |  |
| `0285` | `LOCATE_COLL_ON_FOOT_CAR_2D` |  |  | unsupported | - |  |
| `0286` | `LOCATE_COLL_IN_CAR_CAR_2D` |  |  | unsupported | - |  |
| `0287` | `LOCATE_COLL_ANY_MEANS_PLAYER_2D` |  |  | unsupported | - |  |
| `0288` | `LOCATE_COLL_ON_FOOT_PLAYER_2D` |  |  | unsupported | - |  |
| `0289` | `LOCATE_COLL_IN_CAR_PLAYER_2D` |  |  | unsupported | - |  |
| `028A` | `IS_COLL_IN_AREA_2D` |  |  | unsupported | - |  |
| `028B` | `IS_COLL_IN_AREA_ON_FOOT_2D` |  |  | unsupported | - |  |
| `028C` | `IS_COLL_IN_AREA_IN_CAR_2D` |  |  | unsupported | - |  |
| `028D` | `IS_COLL_STOPPED_IN_AREA_2D` |  |  | unsupported | - |  |
| `028E` | `IS_COLL_STOPPED_IN_AREA_ON_FOOT_2D` |  |  | unsupported | - |  |
| `028F` | `IS_COLL_STOPPED_IN_AREA_IN_CAR_2D` |  |  | unsupported | - |  |
| `0290` | `GET_NUMBER_OF_PEDS_IN_COLL` |  |  | unsupported | - |  |
| `0291` | `SET_CHAR_HEED_THREATS` | Char | SetHeedThreats | accion | Generated | self:Char, state:bool |
| `0292` | `SET_PLAYER_HEED_THREATS` |  |  | unsupported | - |  |
| `0293` | `GET_CONTROLLER_MODE` | Pad | GetControllerMode | accion | Verified | out mode:ControllerMode |
| `0294` | `SET_CAN_RESPRAY_CAR` | Car | SetCanRespray | accion | Generated | self:Car, changeColors:bool |
| `0295` | `IS_TAXI` |  |  | unsupported | - |  |
| `0296` | `UNLOAD_SPECIAL_CHARACTER` | Streaming | UnloadSpecialCharacter | accion | Generated | slotId:int |
| `0297` | `RESET_NUM_OF_MODELS_KILLED_BY_PLAYER` | Player | ResetNumOfModelsKilled | accion | Generated |  |
| `0298` | `GET_NUM_OF_MODELS_KILLED_BY_PLAYER` | Player | GetNumOfModelsKilled | accion | Generated | modelId:model_any, out num:int |
| `0299` | `ACTIVATE_GARAGE` |  |  | unsupported | - |  |
| `029A` | `SWITCH_TAXI_TIMER` |  |  | unsupported | - |  |
| `029B` | `CREATE_OBJECT_NO_OFFSET` | Object | CreateNoOffset | constructor | Generated | modelId:model_object, x:float, y:float, z:float, out handle:Object |
| `029C` | `IS_BOAT` |  |  | unsupported | - |  |
| `029D` | `SET_CHAR_OBJ_GOTO_AREA_ANY_MEANS` |  |  | unsupported | - |  |
| `029E` | `SET_COLL_OBJ_GOTO_AREA_ANY_MEANS` |  |  | unsupported | - |  |
| `029F` | `IS_PLAYER_STOPPED` | Player | IsStopped | condicion | Generated | self:Player |
| `02A0` | `IS_CHAR_STOPPED` |  |  | unsupported | - |  |
| `02A1` | `MESSAGE_WAIT` |  |  | unsupported | - |  |
| `02A2` | `ADD_PARTICLE_EFFECT` |  |  | unsupported | - |  |
| `02A3` | `SWITCH_WIDESCREEN` | Hud | SwitchWidescreen | accion | Generated | state:bool |
| `02A4` | `ADD_SPRITE_BLIP_FOR_CAR` |  |  | unsupported | - |  |
| `02A5` | `ADD_SPRITE_BLIP_FOR_CHAR` |  |  | unsupported | - |  |
| `02A6` | `ADD_SPRITE_BLIP_FOR_OBJECT` |  |  | unsupported | - |  |
| `02A7` | `ADD_SPRITE_BLIP_FOR_CONTACT_POINT` | Blip | AddSpriteForContactPoint | constructor | Generated | x:float, y:float, z:float, sprite:RadarSprite, out handle:Blip |
| `02A8` | `ADD_SPRITE_BLIP_FOR_COORD` | Blip | AddSpriteForCoord | constructor | Generated | x:float, y:float, z:float, sprite:RadarSprite, out handle:Blip |
| `02A9` | `SET_CHAR_ONLY_DAMAGED_BY_PLAYER` | Char | SetOnlyDamagedByPlayer | accion | Ported | self:Char, state:bool |
| `02AA` | `SET_CAR_ONLY_DAMAGED_BY_PLAYER` | Car | SetOnlyDamagedByPlayer | accion | Ported | self:Car, state:bool |
| `02AB` | `SET_CHAR_PROOFS` | Char | SetProofs | accion | Ported | self:Char, bulletProof:bool, fireProof:bool, explosionProof:bool, collisionProof:bool, meleeProof:bool |
| `02AC` | `SET_CAR_PROOFS` | Car | SetProofs | accion | Ported | self:Car, bulletProof:bool, fireProof:bool, explosionProof:bool, collisionProof:bool, meleeProof:bool |
| `02AD` | `IS_PLAYER_IN_ANGLED_AREA_2D` | Player | IsInAngledArea2D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, angle:float, drawSphere:bool |
| `02AE` | `IS_PLAYER_IN_ANGLED_AREA_ON_FOOT_2D` | Player | IsInAngledAreaOnFoot2D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, angle:float, drawSphere:bool |
| `02AF` | `IS_PLAYER_IN_ANGLED_AREA_IN_CAR_2D` | Player | IsInAngledAreaInCar2D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, angle:float, drawSphere:bool |
| `02B0` | `IS_PLAYER_STOPPED_IN_ANGLED_AREA_2D` | Player | IsStoppedInAngledArea2D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, angle:float, drawSphere:bool |
| `02B1` | `IS_PLAYER_STOPPED_IN_ANGLED_AREA_ON_FOOT_2D` | Player | IsStoppedInAngledAreaOnFoot2D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, angle:float, drawSphere:bool |
| `02B2` | `IS_PLAYER_STOPPED_IN_ANGLED_AREA_IN_CAR_2D` | Player | IsStoppedInAngledAreaInCar2D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, angle:float, drawSphere:bool |
| `02B3` | `IS_PLAYER_IN_ANGLED_AREA_3D` | Player | IsInAngledArea3D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, angle:float, drawSphere:bool |
| `02B4` | `IS_PLAYER_IN_ANGLED_AREA_ON_FOOT_3D` | Player | IsInAngledAreaOnFoot3D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, angle:float, drawSphere:bool |
| `02B5` | `IS_PLAYER_IN_ANGLED_AREA_IN_CAR_3D` | Player | IsInAngledAreaInCar3D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, angle:float, drawSphere:bool |
| `02B6` | `IS_PLAYER_STOPPED_IN_ANGLED_AREA_3D` | Player | IsStoppedInAngledArea3D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, angle:float, drawSphere:bool |
| `02B7` | `IS_PLAYER_STOPPED_IN_ANGLED_AREA_ON_FOOT_3D` | Player | IsStoppedInAngledAreaOnFoot3D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, angle:float, drawSphere:bool |
| `02B8` | `IS_PLAYER_STOPPED_IN_ANGLED_AREA_IN_CAR_3D` | Player | IsStoppedInAngledAreaInCar3D | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, angle:float, drawSphere:bool |
| `02B9` | `DEACTIVATE_GARAGE` |  |  | unsupported | - |  |
| `02BA` | `GET_NUMBER_OF_CARS_COLLECTED_BY_GARAGE` |  |  | unsupported | - |  |
| `02BB` | `HAS_CAR_BEEN_TAKEN_TO_GARAGE` |  |  | unsupported | - |  |
| `02BC` | `SET_SWAT_REQUIRED` |  |  | unsupported | - |  |
| `02BD` | `SET_FBI_REQUIRED` |  |  | unsupported | - |  |
| `02BE` | `SET_ARMY_REQUIRED` |  |  | unsupported | - |  |
| `02BF` | `IS_CAR_IN_WATER` | Car | IsInWater | condicion | Ported | self:Car |
| `02C0` | `GET_CLOSEST_CHAR_NODE` | Path | GetClosestCharNode | accion | Ported | x:float, y:float, z:float, out nodeX:float, out nodeY:float, out nodeZ:float |
| `02C1` | `GET_CLOSEST_CAR_NODE` | Path | GetClosestCarNode | accion | Ported | x:float, y:float, z:float, out nodeX:float, out nodeY:float, out nodeZ:float |
| `02C2` | `CAR_GOTO_COORDINATES_ACCURATE` | Car | GotoCoordinatesAccurate | accion | Generated | self:Car, x:float, y:float, z:float |
| `02C3` | `START_PACMAN_RACE` |  |  | unsupported | - |  |
| `02C4` | `START_PACMAN_RECORD` |  |  | unsupported | - |  |
| `02C5` | `GET_NUMBER_OF_POWER_PILLS_EATEN` |  |  | unsupported | - |  |
| `02C6` | `CLEAR_PACMAN` |  |  | unsupported | - |  |
| `02C7` | `START_PACMAN_SCRAMBLE` |  |  | unsupported | - |  |
| `02C8` | `GET_NUMBER_OF_POWER_PILLS_CARRIED` |  |  | unsupported | - |  |
| `02C9` | `CLEAR_NUMBER_OF_POWER_PILLS_CARRIED` |  |  | unsupported | - |  |
| `02CA` | `IS_CAR_ON_SCREEN` | Car | IsOnScreen | condicion | Ported | self:Car |
| `02CB` | `IS_CHAR_ON_SCREEN` | Char | IsOnScreen | condicion | Ported | self:Char |
| `02CC` | `IS_OBJECT_ON_SCREEN` | Object | IsOnScreen | condicion | Ported | self:Object |
| `02CD` | `GOSUB_FILE` |  |  | unsupported | - |  |
| `02CE` | `GET_GROUND_Z_FOR_3D_COORD` | World | GetGroundZFor3DCoord | accion | Verified | x:float, y:float, z:float, out groundZ:float |
| `02CF` | `START_SCRIPT_FIRE` | ScriptFire | Create | constructor | Verified | x:float, y:float, z:float, out handle:ScriptFire |
| `02D0` | `IS_SCRIPT_FIRE_EXTINGUISHED` | ScriptFire | IsExtinguished | condicion | Ported | self:ScriptFire |
| `02D1` | `REMOVE_SCRIPT_FIRE` | ScriptFire | Remove | accion | Verified | self:ScriptFire |
| `02D2` | `SET_COMEDY_CONTROLS` |  |  | unsupported | - |  |
| `02D3` | `BOAT_GOTO_COORDS` | Boat | Goto | accion | Verified | self:Boat, x:float, y:float, z:float |
| `02D4` | `BOAT_STOP` | Boat | Stop | accion | Verified | self:Boat |
| `02D5` | `IS_PLAYER_SHOOTING_IN_AREA` | Player | IsShootingInArea | condicion | Generated | self:Player, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `02D6` | `IS_CHAR_SHOOTING_IN_AREA` |  |  | unsupported | - |  |
| `02D7` | `IS_CURRENT_PLAYER_WEAPON` | Player | IsCurrentWeapon | condicion | Generated | self:Player, weaponType:WeaponType |
| `02D8` | `IS_CURRENT_CHAR_WEAPON` | Char | IsCurrentWeapon | condicion | Generated | self:Char, weaponType:WeaponType |
| `02D9` | `CLEAR_NUMBER_OF_POWER_PILLS_EATEN` |  |  | unsupported | - |  |
| `02DA` | `ADD_POWER_PILL` |  |  | unsupported | - |  |
| `02DB` | `SET_BOAT_CRUISE_SPEED` | Boat | SetCruiseSpeed | accion | Ported | self:Boat, maxSpeed:float |
| `02DC` | `GET_RANDOM_CHAR_IN_AREA` |  |  | unsupported | - |  |
| `02DD` | `GET_RANDOM_CHAR_IN_ZONE` | Zone | GetRandomChar | constructor | Ported | zone:zone_key, civilian:bool, gang:bool, criminalOrProstitute:bool, out handle:Char |
| `02DE` | `IS_PLAYER_IN_TAXI` | Player | IsInTaxi | condicion | Generated | self:Player |
| `02DF` | `IS_PLAYER_SHOOTING` | Player | IsShooting | condicion | Generated | self:Player |
| `02E0` | `IS_CHAR_SHOOTING` | Char | IsShooting | condicion | Ported | self:Char |
| `02E1` | `CREATE_MONEY_PICKUP` | Pickup | CreateMoney | constructor | Verified | x:float, y:float, z:float, cashAmount:int, out handle:Pickup |
| `02E2` | `SET_CHAR_ACCURACY` | Char | SetAccuracy | accion | Ported | self:Char, accuracy:int |
| `02E3` | `GET_CAR_SPEED` | Car | GetSpeed | accion | Generated | self:Car, out speed:float |
| `02E4` | `LOAD_CUTSCENE` | Cutscene | Load | accion | Verified | name:string |
| `02E5` | `CREATE_CUTSCENE_OBJECT` | CutsceneObject | Create | constructor | Generated | modelId:model_any, out handle:CutsceneObject |
| `02E6` | `SET_CUTSCENE_ANIM` | CutsceneObject | SetAnim | accion | Verified | self:CutsceneObject, animation:string |
| `02E7` | `START_CUTSCENE` | Cutscene | Start | accion | Verified |  |
| `02E8` | `GET_CUTSCENE_TIME` | Cutscene | GetTime | accion | Generated | out time:int |
| `02E9` | `HAS_CUTSCENE_FINISHED` | Cutscene | HasFinished | condicion | Generated |  |
| `02EA` | `CLEAR_CUTSCENE` | Cutscene | Clear | accion | Generated |  |
| `02EB` | `RESTORE_CAMERA_JUMPCUT` | Camera | RestoreJumpcut | accion | Generated |  |
| `02EC` | `CREATE_COLLECTABLE1` | Game | CreateCollectable | accion | Generated | x:float, y:float, z:float |
| `02ED` | `SET_COLLECTABLE1_TOTAL` | Game | SetCollectableTotal | accion | Generated | amount:int |
| `02EE` | `IS_PROJECTILE_IN_AREA` |  |  | unsupported | - |  |
| `02EF` | `DESTROY_PROJECTILES_IN_AREA` |  |  | unsupported | - |  |
| `02F0` | `DROP_MINE` |  |  | unsupported | - |  |
| `02F1` | `DROP_NAUTICAL_MINE` |  |  | unsupported | - |  |
| `02F2` | `IS_CHAR_MODEL` | Char | IsModel | condicion | Generated | self:Char, modelId:model_char |
| `02F3` | `LOAD_SPECIAL_MODEL` | Streaming | LoadSpecialModel | accion | Generated | cutsceneModelId:model_any, modelName:string |
| `02F4` | `CREATE_CUTSCENE_HEAD` |  |  | unsupported | - |  |
| `02F5` | `SET_CUTSCENE_HEAD_ANIM` |  |  | unsupported | - |  |
| `02F6` | `SIN` | Math | Sin | accion | - | angle:float, out result:float |
| `02F7` | `COS` | Math | Cos | accion | - | angle:float, out result:float |
| `02F8` | `GET_CAR_FORWARD_X` | Car | GetForwardX | accion | Generated | self:Car, out x:float |
| `02F9` | `GET_CAR_FORWARD_Y` | Car | GetForwardY | accion | Generated | self:Car, out y:float |
| `02FA` | `CHANGE_GARAGE_TYPE` | Garage | ChangeType | accion | Ported | self:Garage, type:GarageType |
| `02FB` | `ACTIVATE_CRUSHER_CRANE` |  |  | unsupported | - |  |
| `02FC` | `PRINT_WITH_2_NUMBERS` |  |  | unsupported | - |  |
| `02FD` | `PRINT_WITH_2_NUMBERS_NOW` | Text | PrintWith2NumbersNow | accion | Generated | key:gxt_key, num1:int, num2:int, duration:int, style:TextStyle |
| `02FE` | `PRINT_WITH_2_NUMBERS_SOON` |  |  | unsupported | - |  |
| `02FF` | `PRINT_WITH_3_NUMBERS` | Text | PrintWith3Numbers | accion | Generated | key:gxt_key, num1:int, num2:int, num3:int, duration:int, style:TextStyle |
| `0300` | `PRINT_WITH_3_NUMBERS_NOW` |  |  | unsupported | - |  |
| `0301` | `PRINT_WITH_3_NUMBERS_SOON` |  |  | unsupported | - |  |
| `0302` | `PRINT_WITH_4_NUMBERS` | Text | PrintWith4Numbers | accion | Generated | key:gxt_key, num1:int, num2:int, num3:int, num4:int, duration:int, style:TextStyle |
| `0303` | `PRINT_WITH_4_NUMBERS_NOW` |  |  | unsupported | - |  |
| `0304` | `PRINT_WITH_4_NUMBERS_SOON` |  |  | unsupported | - |  |
| `0305` | `PRINT_WITH_5_NUMBERS` |  |  | unsupported | - |  |
| `0306` | `PRINT_WITH_5_NUMBERS_NOW` |  |  | unsupported | - |  |
| `0307` | `PRINT_WITH_5_NUMBERS_SOON` |  |  | unsupported | - |  |
| `0308` | `PRINT_WITH_6_NUMBERS` | Text | PrintWith6Numbers | accion | Generated | key:gxt_key, num1:int, num2:int, num3:int, num4:int, num5:int, num6:int, duration:int, style:TextStyle |
| `0309` | `PRINT_WITH_6_NUMBERS_NOW` |  |  | unsupported | - |  |
| `030A` | `PRINT_WITH_6_NUMBERS_SOON` |  |  | unsupported | - |  |
| `030B` | `SET_CHAR_OBJ_FOLLOW_CHAR_IN_FORMATION` |  |  | unsupported | - |  |
| `030C` | `PLAYER_MADE_PROGRESS` | Stat | PlayerMadeProgress | accion | Generated | progress:int |
| `030D` | `SET_PROGRESS_TOTAL` | Stat | SetProgressTotal | accion | Ported | maxProgress:int |
| `030E` | `REGISTER_JUMP_DISTANCE` | Stat | RegisterJumpDistance | accion | Generated | distance:float |
| `030F` | `REGISTER_JUMP_HEIGHT` | Stat | RegisterJumpHeight | accion | Generated | height:float |
| `0310` | `REGISTER_JUMP_FLIPS` | Stat | RegisterJumpFlips | accion | Generated | flips:int |
| `0311` | `REGISTER_JUMP_SPINS` | Stat | RegisterJumpSpins | accion | Generated | spins:int |
| `0312` | `REGISTER_JUMP_STUNT` | Stat | RegisterJumpStunt | accion | Generated | stunt:StuntType |
| `0313` | `REGISTER_UNIQUE_JUMP_FOUND` | Stat | RegisterUniqueJumpFound | accion | Generated |  |
| `0314` | `SET_UNIQUE_JUMPS_TOTAL` | Stat | SetUniqueJumpsTotal | accion | Ported | total:int |
| `0315` | `REGISTER_PASSENGER_DROPPED_OFF_TAXI` | Stat | RegisterPassengerDroppedOffTaxi | accion | Generated |  |
| `0316` | `REGISTER_MONEY_MADE_TAXI` | Stat | RegisterMoneyMadeTaxi | accion | Generated | cashAmount:int |
| `0317` | `REGISTER_MISSION_GIVEN` | Stat | RegisterMissionGiven | accion | Generated |  |
| `0318` | `REGISTER_MISSION_PASSED` | Stat | RegisterMissionPassed | accion | Generated | key:gxt_key |
| `0319` | `SET_CHAR_RUNNING` | Char | SetRunning | accion | Ported | self:Char, state:bool |
| `031A` | `REMOVE_ALL_SCRIPT_FIRES` | World | RemoveAllScriptFires | accion | Generated |  |
| `031B` | `IS_FIRST_CAR_COLOUR` |  |  | unsupported | - |  |
| `031C` | `IS_SECOND_CAR_COLOUR` |  |  | unsupported | - |  |
| `031D` | `HAS_CHAR_BEEN_DAMAGED_BY_WEAPON` | Char | HasBeenDamagedByWeapon | condicion | Generated | self:Char, weaponType:WeaponType |
| `031E` | `HAS_CAR_BEEN_DAMAGED_BY_WEAPON` | Car | HasBeenDamagedByWeapon | condicion | Generated | self:Car, weaponType:WeaponType |
| `031F` | `IS_CHAR_IN_CHARS_GROUP` | Char | IsInCharsGroup | condicion | Generated | self:Char, leader:Char |
| `0320` | `IS_CHAR_IN_PLAYERS_GROUP` | Char | IsInPlayersGroup | condicion | Generated | self:Char, leader:Player |
| `0321` | `EXPLODE_CHAR_HEAD` | Char | ExplodeHead | accion | Generated | self:Char |
| `0322` | `EXPLODE_PLAYER_HEAD` | Player | ExplodeHead | accion | Generated | self:Player |
| `0323` | `ANCHOR_BOAT` | Boat | Anchor | accion | Verified | self:Boat, state:bool |
| `0324` | `SET_ZONE_GROUP` | Zone | SetGroup | accion | Ported | zone:zone_key, dayOrNight:DayOrNight, pedGroup:int |
| `0325` | `START_CAR_FIRE` | ScriptFire | CreateCarFire | constructor | Generated | vehicle:Car, out handle:ScriptFire |
| `0326` | `START_CHAR_FIRE` | ScriptFire | CreateCharFire | constructor | Generated | char:Char, out handle:ScriptFire |
| `0327` | `GET_RANDOM_CAR_OF_TYPE_IN_AREA` | World | GetRandomCarOfTypeInArea | constructor | Generated | leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, modelId:model_vehicle, out handle:Car |
| `0328` | `GET_RANDOM_CAR_OF_TYPE_IN_ZONE` |  |  | unsupported | - |  |
| `0329` | `HAS_RESPRAY_HAPPENED` | Garage | HasResprayHappened | condicion | Ported | self:Garage |
| `032A` | `SET_CAMERA_ZOOM` | Camera | SetZoom | accion | Ported | zoom:int |
| `032B` | `CREATE_PICKUP_WITH_AMMO` | Pickup | CreateWithAmmo | constructor | Generated | modelId:model_object, pickupType:PickupType, ammo:int, x:float, y:float, z:float, out handle:Pickup |
| `032C` | `SET_CAR_RAM_CAR` | Car | SetRamCar | accion | Generated | self:Car, target:Car |
| `032D` | `SET_CAR_BLOCK_CAR` |  |  | unsupported | - |  |
| `032E` | `SET_CHAR_OBJ_CATCH_TRAIN` |  |  | unsupported | - |  |
| `032F` | `SET_COLL_OBJ_CATCH_TRAIN` |  |  | unsupported | - |  |
| `0330` | `SET_PLAYER_NEVER_GETS_TIRED` | Player | SetNeverGetsTired | accion | Ported | self:Player, state:bool |
| `0331` | `SET_PLAYER_FAST_RELOAD` | Player | SetFastReload | accion | Ported | self:Player, state:bool |
| `0332` | `SET_CHAR_BLEEDING` | Char | SetBleeding | accion | Ported | self:Char, state:bool |
| `0333` | `SET_CAR_FUNNY_SUSPENSION` |  |  | unsupported | - |  |
| `0334` | `SET_CAR_BIG_WHEELS` |  |  | unsupported | - |  |
| `0335` | `SET_FREE_RESPRAYS` | Game | SetFreeResprays | accion | Generated | state:bool |
| `0336` | `SET_PLAYER_VISIBLE` | Player | SetVisible | accion | Ported | self:Player, state:bool |
| `0337` | `SET_CHAR_VISIBLE` | Char | SetVisible | accion | Ported | self:Char, state:bool |
| `0338` | `SET_CAR_VISIBLE` |  |  | unsupported | - |  |
| `0339` | `IS_AREA_OCCUPIED` | World | IsAreaOccupied | condicion | Generated | leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, solid:bool, car:bool, char:bool, object:bool, particle:bool |
| `033A` | `START_DRUG_RUN` |  |  | unsupported | - |  |
| `033B` | `HAS_DRUG_RUN_BEEN_COMPLETED` |  |  | unsupported | - |  |
| `033C` | `HAS_DRUG_PLANE_BEEN_SHOT_DOWN` |  |  | unsupported | - |  |
| `033D` | `SAVE_PLAYER_FROM_FIRES` |  |  | unsupported | - |  |
| `033E` | `DISPLAY_TEXT` | Text | Display | accion | Verified | offsetLeft:float, offsetTop:float, key:gxt_key |
| `033F` | `SET_TEXT_SCALE` | Text | SetScale | accion | Generated | widthScale:float, heightScale:float |
| `0340` | `SET_TEXT_COLOUR` | Text | SetColor | accion | Generated | red:int, green:int, blue:int, alpha:int |
| `0341` | `SET_TEXT_JUSTIFY` | Text | SetJustify | accion | Generated | state:bool |
| `0342` | `SET_TEXT_CENTRE` | Text | SetCenter | accion | Generated | state:bool |
| `0343` | `SET_TEXT_WRAPX` | Text | SetWrapX | accion | Generated | width:float |
| `0344` | `SET_TEXT_CENTRE_SIZE` |  |  | unsupported | - |  |
| `0345` | `SET_TEXT_BACKGROUND` | Text | SetBackground | accion | Generated | state:bool |
| `0346` | `SET_TEXT_BACKGROUND_COLOUR` |  |  | unsupported | - |  |
| `0347` | `SET_TEXT_BACKGROUND_ONLY_TEXT` |  |  | unsupported | - |  |
| `0348` | `SET_TEXT_PROPORTIONAL` | Text | SetProportional | accion | Generated | state:bool |
| `034A` | `INDUSTRIAL_PASSED` |  |  | unsupported | - |  |
| `034B` | `COMMERCIAL_PASSED` |  |  | unsupported | - |  |
| `034C` | `SUBURBAN_PASSED` |  |  | unsupported | - |  |
| `034D` | `ROTATE_OBJECT` | Object | Rotate | condicion | Generated | self:Object, fromAngle:float, toAngle:float, collisionCheck:bool |
| `034E` | `SLIDE_OBJECT` | Object | Slide | condicion | Generated | self:Object, posX:float, posY:float, posZ:float, speedX:float, speedY:float, speedZ:float, collisionCheck:bool |
| `034F` | `REMOVE_CHAR_ELEGANTLY` | Char | RemoveElegantly | accion | Generated | self:Char |
| `0350` | `SET_CHAR_STAY_IN_SAME_PLACE` | Char | SetStayInSamePlace | accion | Ported | self:Char, state:bool |
| `0351` | `IS_NASTY_GAME` |  |  | unsupported | - |  |
| `0352` | `UNDRESS_CHAR` | Char | Undress | accion | Generated | self:Char, modelName:string |
| `0353` | `DRESS_CHAR` | Char | Dress | accion | Generated | self:Char |
| `0354` | `START_CHASE_SCENE` |  |  | unsupported | - |  |
| `0355` | `STOP_CHASE_SCENE` |  |  | unsupported | - |  |
| `0356` | `IS_EXPLOSION_IN_AREA` |  |  | unsupported | - |  |
| `0357` | `IS_EXPLOSION_IN_ZONE` |  |  | unsupported | - |  |
| `0358` | `START_DRUG_DROP_OFF` |  |  | unsupported | - |  |
| `0359` | `HAS_DROP_OFF_PLANE_BEEN_SHOT_DOWN` |  |  | unsupported | - |  |
| `035A` | `FIND_DROP_OFF_PLANE_COORDINATES` |  |  | unsupported | - |  |
| `035B` | `CREATE_FLOATING_PACKAGE` |  |  | unsupported | - |  |
| `035C` | `PLACE_OBJECT_RELATIVE_TO_CAR` | Object | PlaceRelativeToCar | accion | Generated | self:Object, vehicle:Car, xOffset:float, yOffset:float, zOffset:float |
| `035D` | `MAKE_OBJECT_TARGETTABLE` | Object | MakeTargetable | accion | Generated | self:Object |
| `035E` | `ADD_ARMOUR_TO_PLAYER` | Player | AddArmour | accion | Ported | self:Player, amount:int |
| `035F` | `ADD_ARMOUR_TO_CHAR` | Char | AddArmor | accion | Generated | self:Char, amount:int |
| `0360` | `OPEN_GARAGE` | Garage | Open | accion | Ported | self:Garage |
| `0361` | `CLOSE_GARAGE` | Garage | Close | accion | Ported | self:Garage |
| `0362` | `WARP_CHAR_FROM_CAR_TO_COORD` | Char | WarpFromCarToCoord | accion | Generated | self:Char, x:float, y:float, z:float |
| `0363` | `SET_VISIBILITY_OF_CLOSEST_OBJECT_OF_TYPE` | World | SetVisibilityOfClosestObjectOfType | accion | Generated | x:float, y:float, z:float, radius:float, modelId:model_object, state:bool |
| `0364` | `HAS_CHAR_SPOTTED_CHAR` |  |  | unsupported | - |  |
| `0365` | `SET_CHAR_OBJ_HAIL_TAXI` | Char | SetObjHailTaxi | accion | Generated | self:Char |
| `0366` | `HAS_OBJECT_BEEN_DAMAGED` | Object | HasBeenDamaged | condicion | Ported | self:Object |
| `0367` | `START_KILL_FRENZY_HEADSHOT` |  |  | unsupported | - |  |
| `0368` | `ACTIVATE_MILITARY_CRANE` |  |  | unsupported | - |  |
| `0369` | `WARP_PLAYER_INTO_CAR` | Player | WarpIntoCar | accion | Ported | self:Player, vehicle:Car |
| `036A` | `WARP_CHAR_INTO_CAR` | Char | WarpIntoCar | accion | Ported | self:Char, vehicle:Car |
| `036B` | `SWITCH_CAR_RADIO` |  |  | unsupported | - |  |
| `036C` | `SET_AUDIO_STREAM` |  |  | unsupported | - |  |
| `036D` | `PRINT_WITH_2_NUMBERS_BIG` | Text | PrintWith2NumbersBig | accion | Generated | key:gxt_key, num1:int, num2:int, duration:int, style:TextStyle |
| `036E` | `PRINT_WITH_3_NUMBERS_BIG` |  |  | unsupported | - |  |
| `036F` | `PRINT_WITH_4_NUMBERS_BIG` |  |  | unsupported | - |  |
| `0370` | `PRINT_WITH_5_NUMBERS_BIG` |  |  | unsupported | - |  |
| `0371` | `PRINT_WITH_6_NUMBERS_BIG` |  |  | unsupported | - |  |
| `0372` | `SET_CHAR_WAIT_STATE` | Char | SetWaitState | accion | Generated | self:Char, stateId:WaitState, timeInMs:int |
| `0373` | `SET_CAMERA_BEHIND_PLAYER` | Camera | SetBehindPlayer | accion | Generated |  |
| `0374` | `SET_MOTION_BLUR` |  |  | unsupported | - |  |
| `0375` | `PRINT_STRING_IN_STRING` |  |  | unsupported | - |  |
| `0376` | `CREATE_RANDOM_CHAR` | Char | CreateRandom | constructor | Generated | x:float, y:float, z:float, out handle:Char |
| `0377` | `SET_CHAR_OBJ_STEAL_ANY_CAR` | Char | SetObjStealAnyCar | accion | Generated | self:Char |
| `0378` | `SET_2_REPEATED_PHONE_MESSAGES` |  |  | unsupported | - |  |
| `0379` | `SET_2_PHONE_MESSAGES` |  |  | unsupported | - |  |
| `037A` | `SET_3_REPEATED_PHONE_MESSAGES` |  |  | unsupported | - |  |
| `037B` | `SET_3_PHONE_MESSAGES` |  |  | unsupported | - |  |
| `037C` | `SET_4_REPEATED_PHONE_MESSAGES` |  |  | unsupported | - |  |
| `037D` | `SET_4_PHONE_MESSAGES` |  |  | unsupported | - |  |
| `037E` | `IS_SNIPER_BULLET_IN_AREA` | World | IsSniperBulletInArea | condicion | Generated | leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float |
| `037F` | `GIVE_PLAYER_DETONATOR` |  |  | unsupported | - |  |
| `0380` | `SET_COLL_OBJ_STEAL_ANY_CAR` |  |  | unsupported | - |  |
| `0381` | `SET_OBJECT_VELOCITY` | Object | SetVelocity | accion | Generated | self:Object, xSpeed:float, ySpeed:float, zSpeed:float |
| `0382` | `SET_OBJECT_COLLISION` | Object | SetCollision | accion | Ported | self:Object, state:bool |
| `0383` | `IS_ICECREAM_JINGLE_ON` | Car | IsIcecreamJingleOn | condicion | Generated | self:Car |
| `0384` | `PRINT_STRING_IN_STRING_NOW` | Text | PrintStringInStringNow | accion | Generated | templateKey:gxt_key, replacementKey:gxt_key, duration:int, style:TextStyle |
| `0385` | `PRINT_STRING_IN_STRING_SOON` |  |  | unsupported | - |  |
| `0386` | `SET_5_REPEATED_PHONE_MESSAGES` |  |  | unsupported | - |  |
| `0387` | `SET_5_PHONE_MESSAGES` |  |  | unsupported | - |  |
| `0388` | `SET_6_REPEATED_PHONE_MESSAGES` |  |  | unsupported | - |  |
| `0389` | `SET_6_PHONE_MESSAGES` |  |  | unsupported | - |  |
| `038A` | `IS_POINT_OBSCURED_BY_A_MISSION_ENTITY` | World | IsPointObscuredByAMissionEntity | condicion | Generated | x:float, y:float, z:float, radiusX:float, radiusY:float, radiusZ:float |
| `038B` | `LOAD_ALL_MODELS_NOW` | Streaming | LoadAllModelsNow | accion | Generated |  |
| `038C` | `ADD_TO_OBJECT_VELOCITY` | Object | AddToVelocity | accion | Generated | self:Object, x:float, y:float, z:float |
| `038D` | `DRAW_SPRITE` | Hud | DrawSprite | accion | Generated | spriteSlot:int, offsetLeft:float, offsetTop:float, width:float, height:float, r:int, g:int, b:int, a:int |
| `038E` | `DRAW_RECT` | Hud | DrawRect | accion | Generated | x:float, y:float, width:float, height:float, r:int, g:int, b:int, a:int |
| `038F` | `LOAD_SPRITE` | Txd | LoadSprite | accion | Generated | spriteSlot:int, textureName:string |
| `0390` | `LOAD_TEXTURE_DICTIONARY` | Txd | LoadDictionary | accion | Generated | name:string |
| `0391` | `REMOVE_TEXTURE_DICTIONARY` | Txd | Remove | accion | Ported |  |
| `0392` | `SET_OBJECT_DYNAMIC` | Object | SetDynamic | accion | Ported | self:Object, state:bool |
| `0393` | `SET_CHAR_ANIM_SPEED` |  |  | unsupported | - |  |
| `0394` | `PLAY_MISSION_PASSED_TUNE` | Audio | PlayMissionPassedTune | accion | Generated | soundId:int |
| `0395` | `CLEAR_AREA` | World | ClearArea | accion | Generated | x:float, y:float, z:float, radius:float, clearParticles:bool |
| `0396` | `FREEZE_ONSCREEN_TIMER` | Hud | FreezeTimer | accion | Ported | state:bool |
| `0397` | `SWITCH_CAR_SIREN` | Car | SwitchSiren | accion | Generated | self:Car, state:bool |
| `0398` | `SWITCH_PED_ROADS_ON_ANGLED` |  |  | unsupported | - |  |
| `0399` | `SWITCH_PED_ROADS_OFF_ANGLED` |  |  | unsupported | - |  |
| `039A` | `SWITCH_ROADS_ON_ANGLED` |  |  | unsupported | - |  |
| `039B` | `SWITCH_ROADS_OFF_ANGLED` |  |  | unsupported | - |  |
| `039C` | `SET_CAR_WATERTIGHT` | Car | SetWatertight | accion | Ported | self:Car, state:bool |
| `039D` | `ADD_MOVING_PARTICLE_EFFECT` | Fx | AddMovingParticleEffect | accion | Generated | particle:ParticleObject, x:float, y:float, z:float, strengthX:float, strengthY:float, strengthZ:float, scale:float, r:int, g:int, b:int, durationInMs:int |
| `039E` | `SET_CHAR_CANT_BE_DRAGGED_OUT` | Char | SetCantBeDraggedOut | accion | Ported | self:Char, state:bool |
| `039F` | `TURN_CAR_TO_FACE_COORD` | Car | TurnToFaceCoord | accion | Generated | self:Car, x:float, y:float |
| `03A0` | `IS_CRANE_LIFTING_CAR` |  |  | unsupported | - |  |
| `03A1` | `DRAW_SPHERE` | Sphere | Draw | accion | Generated | x:float, y:float, z:float, diameter:float |
| `03A2` | `SET_CAR_STATUS` | Car | SetStatus | accion | Generated | self:Car, status:EntityStatus |
| `03A3` | `IS_CHAR_MALE` | Char | IsMale | condicion | Ported | self:Char |
| `03A4` | `SCRIPT_NAME` |  |  | accion | - | name:string |
| `03A5` | `CHANGE_GARAGE_TYPE_WITH_CAR_MODEL` |  |  | unsupported | - |  |
| `03A6` | `FIND_DRUG_PLANE_COORDINATES` |  |  | unsupported | - |  |
| `03A7` | `SAVE_INT_TO_DEBUG_FILE` |  |  | accion | - | _p1:int |
| `03A8` | `SAVE_FLOAT_TO_DEBUG_FILE` |  |  | accion | - | _p1:float |
| `03A9` | `SAVE_NEWLINE_TO_DEBUG_FILE` |  |  | accion | - |  |
| `03AA` | `POLICE_RADIO_MESSAGE` | Audio | PoliceRadioMessage | accion | Generated | x:float, y:float, z:float |
| `03AB` | `SET_CAR_STRONG` | Car | SetStrong | accion | Ported | self:Car, state:bool |
| `03AC` | `REMOVE_ROUTE` | Path | RemoveRoute | accion | Generated | routeId:int |
| `03AD` | `SWITCH_RUBBISH` | World | SwitchRubbish | accion | Generated | state:bool |
| `03AE` | `REMOVE_PARTICLE_EFFECTS_IN_AREA` | World | RemoveParticleEffectsInArea | accion | Generated | leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float |
| `03AF` | `SWITCH_STREAMING` | Streaming | Switch | accion | Generated | state:bool |
| `03B0` | `IS_GARAGE_OPEN` | Garage | IsOpen | condicion | Ported | self:Garage |
| `03B1` | `IS_GARAGE_CLOSED` | Garage | IsClosed | condicion | Ported | self:Garage |
| `03B2` | `START_CATALINA_HELI` |  |  | unsupported | - |  |
| `03B3` | `CATALINA_HELI_TAKE_OFF` |  |  | unsupported | - |  |
| `03B4` | `REMOVE_CATALINA_HELI` |  |  | unsupported | - |  |
| `03B5` | `HAS_CATALINA_HELI_BEEN_SHOT_DOWN` |  |  | unsupported | - |  |
| `03B6` | `SWAP_NEAREST_BUILDING_MODEL` | World | SwapNearestBuildingModel | accion | Generated | x:float, y:float, z:float, radius:float, fromModelId:model_object, toModelId:model_object |
| `03B7` | `SWITCH_WORLD_PROCESSING` | World | SwitchProcessing | accion | Generated | state:bool |
| `03B8` | `REMOVE_ALL_PLAYER_WEAPONS` | Player | RemoveAllWeapons | accion | Ported | self:Player |
| `03B9` | `GRAB_CATALINA_HELI` |  |  | unsupported | - |  |
| `03BA` | `CLEAR_AREA_OF_CARS` | World | ClearAreaOfCars | accion | Generated | leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float |
| `03BB` | `SET_ROTATING_GARAGE_DOOR` | Garage | SetRotatingDoor | accion | Ported | self:Garage |
| `03BC` | `ADD_SPHERE` | Sphere | Create | constructor | Verified | x:float, y:float, z:float, radius:float, out handle:Sphere |
| `03BD` | `REMOVE_SPHERE` | Sphere | Remove | accion | Verified | self:Sphere |
| `03BE` | `CATALINA_HELI_FLY_AWAY` |  |  | unsupported | - |  |
| `03BF` | `SET_EVERYONE_IGNORE_PLAYER` | Game | SetEveryoneIgnorePlayer | accion | Generated | player:Player, state:bool |
| `03C0` | `STORE_CAR_CHAR_IS_IN_NO_SAVE` | Char | StoreCarIsInNoSave | accion | Generated | self:Char, out handle:Car |
| `03C1` | `STORE_CAR_PLAYER_IS_IN_NO_SAVE` | Player | StoreCarIsInNoSave | accion | Generated | self:Player, out handle:Car |
| `03C2` | `IS_PHONE_DISPLAYING_MESSAGE` |  |  | unsupported | - |  |
| `03C3` | `DISPLAY_ONSCREEN_TIMER_WITH_STRING` | Hud | DisplayTimerWithString | accion | Generated | timer:int, direction:TimerDirection, text:gxt_key |
| `03C4` | `DISPLAY_ONSCREEN_COUNTER_WITH_STRING` | Hud | DisplayCounterWithString | accion | Generated | counter:int, display:CounterDisplay, text:gxt_key |
| `03C5` | `CREATE_RANDOM_CAR_FOR_CAR_PARK` | World | CreateRandomCarForCarPark | accion | Generated | x:float, y:float, z:float, heading:float |
| `03C6` | `IS_COLLISION_IN_MEMORY` |  |  | unsupported | - |  |
| `03C7` | `SET_WANTED_MULTIPLIER` | Game | SetWantedMultiplier | accion | Generated | multiplier:float |
| `03C8` | `SET_CAMERA_IN_FRONT_OF_PLAYER` | Camera | SetInFrontOfPlayer | accion | Generated |  |
| `03C9` | `IS_CAR_VISIBLY_DAMAGED` |  |  | unsupported | - |  |
| `03CA` | `DOES_OBJECT_EXIST` | Object | DoesExist | condicion | Verified | handle:any |
| `03CB` | `LOAD_SCENE` | Streaming | LoadScene | accion | Generated | x:float, y:float, z:float |
| `03CC` | `ADD_STUCK_CAR_CHECK` | StuckCarCheck | Add | accion | Generated | vehicle:Car, distance:float, time:int |
| `03CD` | `REMOVE_STUCK_CAR_CHECK` | StuckCarCheck | Remove | accion | Generated | vehicle:Car |
| `03CE` | `IS_CAR_STUCK` | StuckCarCheck | IsCarStuck | condicion | Generated | vehicle:Car |
| `03CF` | `LOAD_MISSION_AUDIO` | Audio | LoadMissionAudio | accion | Generated | slotId:MissionAudioSlot, audio:SfxMission |
| `03D0` | `HAS_MISSION_AUDIO_LOADED` | Audio | HasMissionAudioLoaded | condicion | Generated | slotId:MissionAudioSlot |
| `03D1` | `PLAY_MISSION_AUDIO` | Audio | PlayMissionAudio | accion | Generated | slotId:MissionAudioSlot |
| `03D2` | `HAS_MISSION_AUDIO_FINISHED` | Audio | HasMissionAudioFinished | condicion | Generated | slotId:MissionAudioSlot |
| `03D3` | `GET_CLOSEST_CAR_NODE_WITH_HEADING` | Path | GetClosestCarNodeWithHeading | accion | Ported | x:float, y:float, z:float, out nodeX:float, out nodeY:float, out nodeZ:float, out angle:float |
| `03D4` | `HAS_IMPORT_GARAGE_SLOT_BEEN_FILLED` | Garage | HasSlotBeenFilled | condicion | Ported | self:Garage, importSlot:int |
| `03D5` | `CLEAR_THIS_PRINT` | Text | ClearThisPrint | accion | Generated | key:gxt_key |
| `03D6` | `CLEAR_THIS_BIG_PRINT` | Text | ClearThisBigPrint | accion | Generated | key:gxt_key |
| `03D7` | `SET_MISSION_AUDIO_POSITION` | Audio | SetMissionAudioPosition | accion | Generated | slotId:MissionAudioSlot, x:float, y:float, z:float |
| `03D8` | `ACTIVATE_SAVE_MENU` | Game | ActivateSaveMenu | accion | Generated |  |
| `03D9` | `HAS_SAVE_GAME_FINISHED` | Game | HasSaveGameFinished | condicion | Generated |  |
| `03DA` | `NO_SPECIAL_CAMERA_FOR_THIS_GARAGE` | Garage | NoSpecialCameraForThisGarage | accion | Generated | self:Garage |
| `03DB` | `ADD_BLIP_FOR_PICKUP_OLD` |  |  | unsupported | - |  |
| `03DC` | `ADD_BLIP_FOR_PICKUP` | Blip | AddForPickup | constructor | Verified | pickup:Pickup, out handle:Blip |
| `03DD` | `ADD_SPRITE_BLIP_FOR_PICKUP` |  |  | unsupported | - |  |
| `03DE` | `SET_PED_DENSITY_MULTIPLIER` | World | SetPedDensityMultiplier | accion | Generated | multiplier:float |
| `03DF` | `FORCE_RANDOM_PED_TYPE` | World | ForceRandomPedType | accion | Generated | pedType:PedType |
| `03E0` | `SET_TEXT_DRAW_BEFORE_FADE` |  |  | unsupported | - |  |
| `03E1` | `GET_COLLECTABLE1S_COLLECTED` | Game | GetCollectablesCollected | accion | Verified | out num:int |
| `03E2` | `SET_CHAR_OBJ_LEAVE_ANY_CAR` | Char | SetObjLeaveAnyCar | accion | Generated | self:Char |
| `03E3` | `SET_SPRITES_DRAW_BEFORE_FADE` | Hud | SetSpritesDrawBeforeFade | accion | Generated | state:bool |
| `03E4` | `SET_TEXT_RIGHT_JUSTIFY` | Text | SetRightJustify | accion | Generated | state:bool |
| `03E5` | `PRINT_HELP` | Text | PrintHelp | accion | Ported | key:gxt_key |
| `03E6` | `CLEAR_HELP` | Text | ClearHelp | accion | Ported |  |
| `03E7` | `FLASH_HUD_OBJECT` | Hud | FlashObject | accion | Generated | object:HudObject |
| `03E8` | `FLASH_RADAR_BLIP` |  |  | unsupported | - |  |
| `03E9` | `IS_CHAR_IN_CONTROL` |  |  | unsupported | - |  |
| `03EA` | `SET_GENERATE_CARS_AROUND_CAMERA` | Camera | SetGenerateCarsAround | accion | Generated | state:bool |
| `03EB` | `CLEAR_SMALL_PRINTS` | Text | ClearSmallPrints | accion | Generated |  |
| `03EC` | `HAS_MILITARY_CRANE_COLLECTED_ALL_CARS` |  |  | unsupported | - |  |
| `03ED` | `SET_UPSIDEDOWN_CAR_NOT_DAMAGED` | Car | SetUpsidedownNotDamaged | accion | Generated | self:Car, state:bool |
| `03EE` | `CAN_PLAYER_START_MISSION` | Player | CanStartMission | condicion | Generated | self:Player |
| `03EF` | `MAKE_PLAYER_SAFE_FOR_CUTSCENE` | Player | MakeSafeForCutscene | accion | Generated | self:Player |
| `03F0` | `USE_TEXT_COMMANDS` | Text | UseCommands | accion | Verified | state:bool |
| `03F1` | `SET_THREAT_FOR_PED_TYPE` | Game | SetThreatForPedType | accion | Generated | type:PedType, threatMask:int |
| `03F2` | `CLEAR_THREAT_FOR_PED_TYPE` | Game | ClearThreatForPedType | accion | Generated | type:PedType, threatMask:int |
| `03F3` | `GET_CAR_COLOURS` | Car | GetColors | accion | Verified | self:Car, out color1:int, out color2:int |
| `03F4` | `SET_ALL_CARS_CAN_BE_DAMAGED` | Game | SetAllCarsCanBeDamaged | accion | Generated | state:bool |
| `03F5` | `SET_CAR_CAN_BE_DAMAGED` | Car | SetCanBeDamaged | accion | Verified | self:Car, state:bool |
| `03F6` | `MAKE_PLAYER_UNSAFE` |  |  | unsupported | - |  |
| `03F7` | `LOAD_COLLISION` |  |  | unsupported | - |  |
| `03F8` | `GET_BODY_CAST_HEALTH` |  |  | unsupported | - |  |
| `03F9` | `SET_CHARS_CHATTING` | Game | SetCharsChatting | accion | Generated | char1:Char, char2:Char, duration:int |
| `03FA` | `MAKE_PLAYER_SAFE` |  |  | unsupported | - |  |
| `03FB` | `SET_CAR_STAYS_IN_CURRENT_LEVEL` |  |  | unsupported | - |  |
| `03FC` | `SET_CHAR_STAYS_IN_CURRENT_LEVEL` |  |  | unsupported | - |  |
| `03FD` | `SET_DRUNK_INPUT_DELAY` | Pad | SetDrunkInputDelay | accion | Generated | pad:PadId, delay:int |
| `03FE` | `SET_CHAR_MONEY` | Char | SetMoney | accion | Ported | self:Char, amount:int |
| `03FF` | `INCREASE_CHAR_MONEY` |  |  | unsupported | - |  |
| `0400` | `GET_OFFSET_FROM_OBJECT_IN_WORLD_COORDS` | Object | GetOffsetInWorldCoords | accion | Generated | self:Object, xOffset:float, yOffset:float, zOffset:float, out x:float, out y:float, out z:float |
| `0401` | `REGISTER_LIFE_SAVED` | Stat | RegisterLifeSaved | accion | Generated |  |
| `0402` | `REGISTER_CRIMINAL_CAUGHT` | Stat | RegisterCriminalCaught | accion | Generated |  |
| `0403` | `REGISTER_AMBULANCE_LEVEL` | Stat | RegisterAmbulanceLevel | accion | Generated | highestLevel:int |
| `0404` | `REGISTER_FIRE_EXTINGUISHED` | Stat | RegisterFireExtinguished | accion | Generated |  |
| `0405` | `TURN_PHONE_ON` | Phone | TurnOn | accion | Ported | self:Phone |
| `0406` | `REGISTER_LONGEST_DODO_FLIGHT` |  |  | unsupported | - |  |
| `0407` | `GET_OFFSET_FROM_CAR_IN_WORLD_COORDS` | Car | GetOffsetInWorldCoords | accion | Generated | self:Car, xOffset:float, yOffset:float, zOffset:float, out x:float, out y:float, out z:float |
| `0408` | `SET_TOTAL_NUMBER_OF_KILL_FRENZIES` | Stat | SetTotalNumberOfKillFrenzies | accion | Generated | total:int |
| `0409` | `BLOW_UP_RC_BUGGY` | Rc | BlowUpBuggy | accion | Verified |  |
| `040A` | `REMOVE_CAR_FROM_CHASE` |  |  | unsupported | - |  |
| `040B` | `IS_FRENCH_GAME` | Game | IsFrench | condicion | Verified |  |
| `040C` | `IS_GERMAN_GAME` | Game | IsGerman | condicion | Verified |  |
| `040D` | `CLEAR_MISSION_AUDIO` | Audio | ClearMissionAudio | accion | Generated | slotId:MissionAudioSlot |
| `040E` | `SET_FADE_IN_AFTER_NEXT_ARREST` |  |  | unsupported | - |  |
| `040F` | `SET_FADE_IN_AFTER_NEXT_DEATH` |  |  | unsupported | - |  |
| `0410` | `SET_GANG_PED_MODEL_PREFERENCE` |  |  | unsupported | - |  |
| `0411` | `SET_CHAR_USE_PEDNODE_SEEK` | Char | SetUsePednodeSeek | accion | Generated | self:Char, state:bool |
| `0412` | `SWITCH_VEHICLE_WEAPONS` |  |  | unsupported | - |  |
| `0413` | `SET_GET_OUT_OF_JAIL_FREE` |  |  | unsupported | - |  |
| `0414` | `SET_FREE_HEALTH_CARE` | Player | SetFreeHealthCare | accion | Generated | self:Player, state:bool |
| `0415` | `IS_CAR_DOOR_CLOSED` |  |  | unsupported | - |  |
| `0416` | `LOAD_AND_LAUNCH_MISSION` |  |  | accion | - |  |
| `0417` | `LOAD_AND_LAUNCH_MISSION_INTERNAL` | Mission | LoadAndLaunchInternal | accion | Generated | index:int |
| `0418` | `SET_OBJECT_DRAW_LAST` | Object | SetDrawLast | accion | Ported | self:Object, state:bool |
| `0419` | `GET_AMMO_IN_PLAYER_WEAPON` | Player | GetAmmoInWeapon | accion | Generated | self:Player, weaponType:WeaponType, out ammo:int |
| `041A` | `GET_AMMO_IN_CHAR_WEAPON` |  |  | unsupported | - |  |
| `041B` | `REGISTER_KILL_FRENZY_PASSED` |  |  | unsupported | - |  |
| `041C` | `SET_CHAR_SAY` |  |  | unsupported | - |  |
| `041D` | `SET_NEAR_CLIP` | Camera | SetNearClip | accion | Ported | distance:float |
| `041E` | `SET_RADIO_CHANNEL` | Audio | SetRadioChannel | accion | Generated | channel:RadioChannel, startFromMs:int |
| `041F` | `OVERRIDE_HOSPITAL_LEVEL` |  |  | unsupported | - |  |
| `0420` | `OVERRIDE_POLICE_STATION_LEVEL` |  |  | unsupported | - |  |
| `0421` | `FORCE_RAIN` |  |  | unsupported | - |  |
| `0422` | `DOES_GARAGE_CONTAIN_CAR` |  |  | unsupported | - |  |
| `0423` | `SET_CAR_TRACTION` | Car | SetTraction | accion | Ported | self:Car, traction:float |
| `0424` | `ARE_MEASUREMENTS_IN_METRES` | Game | AreMeasurementsInMeters | condicion | Verified |  |
| `0425` | `CONVERT_METRES_TO_FEET` | Math | ConvertMetersToFeet | accion | - | meters:float, out feet:float |
| `0426` | `MARK_ROADS_BETWEEN_LEVELS` |  |  | unsupported | - |  |
| `0427` | `MARK_PED_ROADS_BETWEEN_LEVELS` |  |  | unsupported | - |  |
| `0428` | `SET_CAR_AVOID_LEVEL_TRANSITIONS` | Car | SetAvoidLevelTransitions | accion | Generated | self:Car, state:bool |
| `0429` | `SET_CHAR_AVOID_LEVEL_TRANSITIONS` |  |  | unsupported | - |  |
| `042A` | `IS_THREAT_FOR_PED_TYPE` |  |  | unsupported | - |  |
| `042B` | `CLEAR_AREA_OF_CHARS` | World | ClearAreaOfChars | accion | Generated | leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float |
| `042C` | `SET_TOTAL_NUMBER_OF_MISSIONS` | Stat | SetTotalNumberOfMissions | accion | Generated | numMissions:int |
| `042D` | `CONVERT_METRES_TO_FEET_INT` | Math | ConvertMetersToFeet | accion | - | meters:int, out feet:int |
| `042E` | `REGISTER_FASTEST_TIME` | Stat | RegisterFastestTime | accion | Generated | id:int, value:int |
| `042F` | `REGISTER_HIGHEST_SCORE` | Stat | RegisterHighestScore | accion | Generated | statId:int, value:int |
| `0430` | `WARP_CHAR_INTO_CAR_AS_PASSENGER` |  |  | unsupported | - |  |
| `0431` | `IS_CAR_PASSENGER_SEAT_FREE` | Car | IsPassengerSeatFree | condicion | Generated | self:Car, seat:SeatId |
| `0432` | `GET_CHAR_IN_CAR_PASSENGER_SEAT` |  |  | unsupported | - |  |
| `0433` | `SET_CHAR_IS_CHRIS_CRIMINAL` | Char | SetIsChrisCriminal | accion | Generated | self:Char, state:bool |
| `0434` | `START_CREDITS` | Credits | Start | accion | - |  |
| `0435` | `STOP_CREDITS` | Credits | Stop | accion | - |  |
| `0436` | `ARE_CREDITS_FINISHED` | Credits | AreFinished | condicion | - |  |
| `0437` | `CREATE_SINGLE_PARTICLE` | Fx | CreateSingleParticle | accion | Generated | type:int, x:float, y:float, z:float, strengthX:float, strengthY:float, strengthZ:float, scale:float |
| `0438` | `SET_CHAR_IGNORE_LEVEL_TRANSITIONS` |  |  | unsupported | - |  |
| `0439` | `GET_CHASE_CAR` |  |  | unsupported | - |  |
| `043A` | `START_BOAT_FOAM_ANIMATION` |  |  | unsupported | - |  |
| `043B` | `UPDATE_BOAT_FOAM_ANIMATION` |  |  | unsupported | - |  |
| `043C` | `SET_MUSIC_DOES_FADE` | Audio | SetMusicDoesFade | accion | Generated | state:bool |
| `043D` | `SET_INTRO_IS_PLAYING` |  |  | unsupported | - |  |
| `043E` | `SET_PLAYER_HOOKER` | Player | SetHooker | accion | Generated | self:Player, hooker:Char |
| `043F` | `PLAY_END_OF_GAME_TUNE` | Audio | PlayEndOfGameTune | accion | Generated |  |
| `0440` | `STOP_END_OF_GAME_TUNE` | Audio | StopEndOfGameTune | accion | Generated |  |
| `0441` | `GET_CAR_MODEL` | Car | GetModel | accion | Verified | self:Car, out modelId:model_vehicle |
| `0442` | `IS_PLAYER_SITTING_IN_CAR` | Player | IsSittingInCar | condicion | Generated | self:Player, vehicle:Car |
| `0443` | `IS_PLAYER_SITTING_IN_ANY_CAR` | Player | IsSittingInAnyCar | condicion | Generated | self:Player |
| `0444` | `SET_SCRIPT_FIRE_AUDIO` |  |  | unsupported | - |  |
| `0445` | `ARE_ANY_CAR_CHEATS_ACTIVATED` | Game | AreAnyCarCheatsActivated | condicion | Generated |  |
| `0446` | `SET_CHAR_SUFFERS_CRITICAL_HITS` | Char | SetSuffersCriticalHits | accion | Generated | self:Char, state:bool |
| `0447` | `IS_PLAYER_LIFTING_A_PHONE` |  |  | unsupported | - |  |
| `0448` | `IS_CHAR_SITTING_IN_CAR` | Char | IsSittingInCar | condicion | Generated | self:Char, vehicle:Car |
| `0449` | `IS_CHAR_SITTING_IN_ANY_CAR` | Char | IsSittingInAnyCar | condicion | Ported | self:Char |
| `044A` | `IS_PLAYER_ON_FOOT` | Player | IsOnFoot | condicion | Ported | self:Player |
| `044B` | `IS_CHAR_ON_FOOT` | Char | IsOnFoot | condicion | Ported | self:Char |
| `044C` | `LOAD_COLLISION_WITH_SCREEN` |  |  | unsupported | - |  |
| `044D` | `LOAD_SPLASH_SCREEN` | Hud | LoadSplash | accion | Generated | txdName:string |
| `044E` | `SET_CAR_IGNORE_LEVEL_TRANSITIONS` |  |  | unsupported | - |  |
| `044F` | `MAKE_CRAIGS_CAR_A_BIT_STRONGER` |  |  | unsupported | - |  |
| `0450` | `SET_JAMES_CAR_ON_PATH_TO_PLAYER` | Car | SetOnPathToPlayer | accion | Generated | self:Car |
| `0451` | `LOAD_END_OF_GAME_TUNE` | Audio | LoadEndOfGameTune | accion | Generated |  |
| `0452` | `ENABLE_PLAYER_CONTROL_CAMERA` |  |  | unsupported | - |  |
| `0453` | `SET_OBJECT_ROTATION` | Object | SetRotation | accion | Generated | self:Object, x:float, y:float, z:float |
| `0454` | `GET_DEBUG_CAMERA_COORDINATES` | Camera | GetDebugCoordinates | accion | Generated | out x:float, out y:float, out z:float |
| `0455` | `GET_DEBUG_CAMERA_FRONT_VECTOR` |  |  | unsupported | - |  |
| `0456` | `IS_PLAYER_TARGETTING_ANY_CHAR` |  |  | unsupported | - |  |
| `0457` | `IS_PLAYER_TARGETTING_CHAR` | Player | IsTargetingChar | condicion | Generated | self:Player, handle:Char |
| `0458` | `IS_PLAYER_TARGETTING_OBJECT` |  |  | unsupported | - |  |
| `0459` | `TERMINATE_ALL_SCRIPTS_WITH_THIS_NAME` |  |  | accion | - | name:string |
| `045A` | `DISPLAY_TEXT_WITH_NUMBER` | Text | DisplayWithNumber | accion | Verified | offsetLeft:float, offsetTop:float, key:gxt_key, num:int |
| `045B` | `DISPLAY_TEXT_WITH_2_NUMBERS` | Text | DisplayWith2Numbers | accion | Generated | offsetLeft:float, offsetTop:float, key:gxt_key, num1:int, num2:int |
| `045C` | `FAIL_CURRENT_MISSION` | Mission | Fail | accion | Ported |  |
| `045D` | `GET_CLOSEST_OBJECT_OF_TYPE` |  |  | accion | - |  |
| `045E` | `PLACE_OBJECT_RELATIVE_TO_OBJECT` |  |  | unsupported | - |  |
| `045F` | `SET_ALL_OCCUPANTS_OF_CAR_LEAVE_CAR` | Car | SetAllOccupantsLeave | accion | Generated | self:Car |
| `0460` | `SET_INTERPOLATION_PARAMETERS` | Camera | SetInterpolationParameters | accion | Generated | interpolationToStopMoving:float, time:int |
| `0461` | `GET_CLOSEST_CAR_NODE_WITH_HEADING_TOWARDS_POINT` |  |  | unsupported | - |  |
| `0462` | `GET_CLOSEST_CAR_NODE_WITH_HEADING_AWAY_POINT` |  |  | unsupported | - |  |
| `0463` | `GET_DEBUG_CAMERA_POINT_AT` | Camera | GetDebugPointAt | accion | Generated | out x:float, out y:float, out z:float |
| `0464` | `ATTACH_CHAR_TO_CAR` | Char | AttachToCar | accion | Generated | self:Char, vehicle:Car, xOffset:float, yOffset:float, zOffset:float, heading:Facing, headingRange:float, weaponType:WeaponType |
| `0465` | `DETACH_CHAR_FROM_CAR` | Char | DetachFromCar | accion | Generated | self:Char |
| `0466` | `SET_CAR_CHANGE_LANE` | Car | SetChangeLane | accion | Generated | self:Car, state:bool |
| `0467` | `CLEAR_CHAR_LAST_WEAPON_DAMAGE` | Char | ClearLastWeaponDamage | accion | Generated | self:Char |
| `0468` | `CLEAR_CAR_LAST_WEAPON_DAMAGE` | Car | ClearLastWeaponDamage | accion | Generated | self:Car |
| `0469` | `GET_RANDOM_COP_IN_AREA` | World | GetRandomCopInArea | accion | Generated | leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, cop:bool, swat:bool, fbi:bool, army:bool, vice:bool, out handle:Char |
| `046A` | `GET_RANDOM_COP_IN_ZONE` |  |  | unsupported | - |  |
| `046B` | `SET_CHAR_OBJ_FLEE_CAR` | Char | SetObjFleeCar | accion | Generated | self:Char, vehicle:Car |
| `046C` | `GET_DRIVER_OF_CAR` | Car | GetDriver | accion | Generated | self:Car, out handle:Char |
| `046D` | `GET_NUMBER_OF_FOLLOWERS` | Char | GetNumberOfFollowers | accion | Generated | self:Char, out number:int |
| `046E` | `GIVE_REMOTE_CONTROLLED_MODEL_TO_PLAYER` | Rc | GiveModelToPlayer | accion | Verified | handle:Player, x:float, y:float, z:float, angle:float, modelId:model_vehicle |
| `046F` | `GET_CURRENT_PLAYER_WEAPON` | Player | GetCurrentWeapon | accion | Generated | self:Player, out weaponType:WeaponType |
| `0470` | `GET_CURRENT_CHAR_WEAPON` | Char | GetCurrentWeapon | accion | Generated | self:Char, out weaponType:WeaponType |
| `0471` | `LOCATE_CHAR_ANY_MEANS_OBJECT_2D` | Char | LocateAnyMeansObject2D | condicion | Generated | self:Char, object:Object, xRadius:float, yRadius:float, drawSphere:bool |
| `0472` | `LOCATE_CHAR_ON_FOOT_OBJECT_2D` | Char | LocateOnFootObject2D | condicion | Generated | self:Char, object:Object, xRadius:float, yRadius:float, drawSphere:bool |
| `0473` | `LOCATE_CHAR_IN_CAR_OBJECT_2D` | Char | LocateInCarObject2D | condicion | Generated | self:Char, object:Object, xRadius:float, yRadius:float, drawSphere:bool |
| `0474` | `LOCATE_CHAR_ANY_MEANS_OBJECT_3D` | Char | LocateAnyMeansObject3D | condicion | Generated | self:Char, object:Object, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0475` | `LOCATE_CHAR_ON_FOOT_OBJECT_3D` | Char | LocateOnFootObject3D | condicion | Generated | self:Char, object:Object, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0476` | `LOCATE_CHAR_IN_CAR_OBJECT_3D` | Char | LocateInCarObject3D | condicion | Generated | self:Char, object:Object, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `0477` | `SET_CAR_TEMP_ACTION` | Car | SetTempAction | accion | Generated | self:Car, actionId:TempAction, time:int |
| `0478` | `SET_CAR_HANDBRAKE_TURN_RIGHT` |  |  | unsupported | - |  |
| `0479` | `SET_CAR_HANDBRAKE_STOP` |  |  | unsupported | - |  |
| `047A` | `IS_CHAR_ON_ANY_BIKE` | Char | IsOnAnyBike | condicion | Generated | self:Char |
| `047B` | `LOCATE_SNIPER_BULLET_2D` |  |  | unsupported | - |  |
| `047C` | `LOCATE_SNIPER_BULLET_3D` |  |  | unsupported | - |  |
| `047D` | `GET_NUMBER_OF_SEATS_IN_MODEL` |  |  | unsupported | - |  |
| `047E` | `IS_PLAYER_ON_ANY_BIKE` | Player | IsOnAnyBike | condicion | Generated | self:Player |
| `047F` | `IS_CHAR_LYING_DOWN` |  |  | unsupported | - |  |
| `0480` | `CAN_CHAR_SEE_DEAD_CHAR` | Char | CanSeeDeadChar | condicion | Generated | self:Char, pedType:PedType |
| `0481` | `SET_ENTER_CAR_RANGE_MULTIPLIER` | Char | SetEnterCarRangeMultiplier | accion | Generated | value:float |
| `0482` | `SET_THREAT_REACTION_RANGE_MULTIPLIER` | Char | SetThreatReactionRangeMultiplier | accion | Generated | value:float |
| `0483` | `SET_CHAR_CEASE_ATTACK_TIMER` | Char | SetCeaseAttackTimer | accion | Generated | self:Char, timer:int |
| `0484` | `GET_REMOTE_CONTROLLED_CAR` | Rc | GetCar | accion | Ported | player:Player, out car:Car |
| `0485` | `IS_PC_VERSION` | Game | IsPcVersion | condicion | Verified |  |
| `0486` | `REPLAY` |  |  | unsupported | - |  |
| `0487` | `IS_REPLAY_PLAYING` |  |  | unsupported | - |  |
| `0488` | `IS_MODEL_AVAILABLE` | Streaming | IsModelAvailable | condicion | Generated | modelId:model_any |
| `0489` | `SHUT_CHAR_UP` | Char | ShutUp | accion | Generated | self:Char, state:bool |
| `048A` | `SET_ENABLE_RC_DETONATE` | Rc | SetEnableDetonate | accion | Ported | state:bool |
| `048B` | `SET_CAR_RANDOM_ROUTE_SEED` | Car | SetRandomRouteSeed | accion | Ported | self:Car, routeSeed:int |
| `048C` | `IS_ANY_PICKUP_AT_COORDS` | World | IsAnyPickupAtCoords | condicion | Generated | x:float, y:float, z:float |
| `048D` | `GET_FIRST_PICKUP_COORDS` |  |  | unsupported | - |  |
| `048E` | `GET_NEXT_PICKUP_COORDS` |  |  | unsupported | - |  |
| `048F` | `REMOVE_ALL_CHAR_WEAPONS` | Char | RemoveAllWeapons | accion | Ported | self:Char |
| `0490` | `HAS_PLAYER_GOT_WEAPON` | Player | HasGotWeapon | condicion | Generated | self:Player, weaponId:WeaponType |
| `0491` | `HAS_CHAR_GOT_WEAPON` |  |  | unsupported | - |  |
| `0492` | `IS_PLAYER_FACING_CHAR` |  |  | unsupported | - |  |
| `0493` | `SET_TANK_DETONATE_CARS` | Tank | SetDetonateCars | accion | Verified | self:Tank, state:bool |
| `0494` | `GET_POSITION_OF_ANALOGUE_STICKS` | Pad | GetPositionOfAnalogueSticks | accion | Generated | pad:PadId, out leftStickX:int, out leftStickY:int, out rightStickX:int, out rightStickY:int |
| `0495` | `IS_CAR_ON_FIRE` | Car | IsOnFire | condicion | Ported | self:Car |
| `0496` | `IS_CAR_TYRE_BURST` | Car | IsTireBurst | condicion | Generated | self:Car, tireId:WheelId |
| `0497` | `SET_CAR_DRIVE_STRAIGHT_AHEAD` |  |  | unsupported | - |  |
| `0498` | `SET_CAR_WAIT` |  |  | unsupported | - |  |
| `0499` | `IS_PLAYER_STANDING_ON_A_VEHICLE` |  |  | unsupported | - |  |
| `049A` | `IS_PLAYER_FOOT_DOWN` |  |  | unsupported | - |  |
| `049B` | `IS_CHAR_FOOT_DOWN` |  |  | unsupported | - |  |
| `049C` | `INITIALISE_OBJECT_PATH` | ObjectPath | Initialise | constructor | Generated | pathId:int, width:float, out handle:ObjectPath |
| `049D` | `START_OBJECT_ON_PATH` | ObjectPath | Start | accion | Generated | self:ObjectPath, object:Object |
| `049E` | `SET_OBJECT_PATH_SPEED` | ObjectPath | SetSpeed | accion | Generated | self:ObjectPath, speed:float |
| `049F` | `SET_OBJECT_PATH_POSITION` | ObjectPath | SetPosition | accion | Generated | self:ObjectPath, position:float |
| `04A0` | `GET_OBJECT_DISTANCE_ALONG_PATH` |  |  | unsupported | - |  |
| `04A1` | `CLEAR_OBJECT_PATH` | ObjectPath | Clear | accion | Generated | self:ObjectPath |
| `04A2` | `HELI_GOTO_COORDS` | Heli | GotoCoords | accion | Verified | self:Heli, x:float, y:float, z:float, speed:int |
| `04A3` | `IS_INT_VAR_EQUAL_TO_CONSTANT` |  |  | condicion | - | :int, :int |
| `04A4` | `IS_INT_LVAR_EQUAL_TO_CONSTANT` |  |  | condicion | - | :int, :int |
| `04A5` | `GET_DEAD_CHAR_PICKUP_COORDS` | World | GetDeadCharPickupCoords | accion | Generated | char:Char, out x:float, out y:float, out z:float |
| `04A6` | `CREATE_PROTECTION_PICKUP` | Pickup | CreateProtection | constructor | Generated | x:float, y:float, z:float, revenueLimit:int, revenueRate:int, out handle:Pickup |
| `04A7` | `IS_CHAR_IN_ANY_BOAT` |  |  | unsupported | - |  |
| `04A8` | `IS_PLAYER_IN_ANY_BOAT` | Player | IsInAnyBoat | condicion | Generated | self:Player |
| `04A9` | `IS_CHAR_IN_ANY_HELI` |  |  | unsupported | - |  |
| `04AA` | `IS_PLAYER_IN_ANY_HELI` | Player | IsInAnyHeli | condicion | Generated | self:Player |
| `04AB` | `IS_CHAR_IN_ANY_PLANE` |  |  | unsupported | - |  |
| `04AC` | `IS_PLAYER_IN_ANY_PLANE` | Player | IsInAnyPlane | condicion | Generated | self:Player |
| `04AD` | `IS_CHAR_IN_WATER` | Char | IsInWater | condicion | Ported | self:Char |
| `04AE` | `SET_VAR_INT_TO_CONSTANT` |  |  | accion | - | :int, :int |
| `04AF` | `SET_LVAR_INT_TO_CONSTANT` |  |  | accion | - | :int, :int |
| `04B0` | `IS_INT_VAR_GREATER_THAN_CONSTANT` |  |  | condicion | - | :int, :int |
| `04B1` | `IS_INT_LVAR_GREATER_THAN_CONSTANT` |  |  | condicion | - | :int, :int |
| `04B2` | `IS_CONSTANT_GREATER_THAN_INT_VAR` |  |  | condicion | - | :int, :int |
| `04B3` | `IS_CONSTANT_GREATER_THAN_INT_LVAR` |  |  | condicion | - | :int, :int |
| `04B4` | `IS_INT_VAR_GREATER_OR_EQUAL_TO_CONSTANT` |  |  | condicion | - | :int, :int |
| `04B5` | `IS_INT_LVAR_GREATER_OR_EQUAL_TO_CONSTANT` |  |  | condicion | - | :int, :int |
| `04B6` | `IS_CONSTANT_GREATER_OR_EQUAL_TO_INT_VAR` |  |  | condicion | - | :int, :int |
| `04B7` | `IS_CONSTANT_GREATER_OR_EQUAL_TO_INT_LVAR` |  |  | condicion | - | :int, :int |
| `04B8` | `GET_CHAR_WEAPON_IN_SLOT` | Char | GetWeaponInSlot | accion | Ported | self:Char, slot:int, out weaponType:WeaponType, out weaponAmmo:int, out weaponModel:model_object |
| `04B9` | `GET_CLOSEST_STRAIGHT_ROAD` | Path | GetClosestStraightRoad | accion | Ported | x:float, y:float, z:float, minDist:float, maxDist:float, out node1X:float, out node1Y:float, out node1Z:float, out node2X:float, out node2Y:float, out node2Z:float, out angle:float |
| `04BA` | `SET_CAR_FORWARD_SPEED` | Car | SetForwardSpeed | accion | Ported | self:Car, forwardSpeed:float |
| `04BB` | `SET_AREA_VISIBLE` | Streaming | SetAreaVisible | accion | Generated | areaId:Interior |
| `04BC` | `SET_CUTSCENE_ANIM_TO_LOOP` | Cutscene | SetAnimToLoop | accion | Verified | animName:string |
| `04BD` | `MARK_CAR_AS_CONVOY_CAR` | Car | MarkAsConvoyCar | accion | Generated | self:Car, state:bool |
| `04BE` | `RESET_HAVOC_CAUSED_BY_PLAYER` | Player | ResetHavoc | accion | Generated | self:Player |
| `04BF` | `GET_HAVOC_CAUSED_BY_PLAYER` | Player | GetHavoc | accion | Generated | self:Player, out level:int |
| `04C0` | `CREATE_SCRIPT_ROADBLOCK` | World | CreateScriptRoadblock | accion | Generated | leftBottomX:float, leftBottomY:float, leftBottomZ:float, topRightX:float, topRightY:float, topRightZ:float |
| `04C1` | `CLEAR_ALL_SCRIPT_ROADBLOCKS` | World | ClearAllScriptRoadblocks | accion | Generated |  |
| `04C2` | `SET_CHAR_OBJ_WALK_TO_CHAR` | Char | SetObjWalkToChar | accion | Generated | self:Char, target:Char |
| `04C3` | `IS_PICKUP_IN_ZONE` |  |  | unsupported | - |  |
| `04C4` | `GET_OFFSET_FROM_CHAR_IN_WORLD_COORDS` | Char | GetOffsetInWorldCoords | accion | Verified | self:Char, xOffset:float, yOffset:float, zOffset:float, out x:float, out y:float, out z:float |
| `04C5` | `HAS_CHAR_BEEN_PHOTOGRAPHED` | Char | HasBeenPhotographed | condicion | Generated | self:Char |
| `04C6` | `SET_CHAR_OBJ_AIM_GUN_AT_CHAR` | Char | SetObjAimGunAtChar | accion | Generated | self:Char, target:Char |
| `04C7` | `SWITCH_SECURITY_CAMERA` | Camera | SwitchSecurity | accion | Generated | state:bool |
| `04C8` | `IS_CHAR_IN_FLYING_VEHICLE` |  |  | unsupported | - |  |
| `04C9` | `IS_PLAYER_IN_FLYING_VEHICLE` | Player | IsInFlyingVehicle | condicion | Generated | self:Player |
| `04CA` | `HAS_SONY_CD_BEEN_READ` |  |  | unsupported | - |  |
| `04CB` | `GET_NUMBER_OF_SONY_CDS_READ` |  |  | unsupported | - |  |
| `04CC` | `ADD_SHORT_RANGE_BLIP_FOR_COORD_OLD` |  |  | unsupported | - |  |
| `04CD` | `ADD_SHORT_RANGE_BLIP_FOR_COORD` |  |  | unsupported | - |  |
| `04CE` | `ADD_SHORT_RANGE_SPRITE_BLIP_FOR_COORD` | Blip | AddShortRangeSpriteForCoord | constructor | Generated | x:float, y:float, z:float, sprite:RadarSprite, out handle:Blip |
| `04CF` | `ADD_MONEY_SPENT_ON_CLOTHES` | Stat | AddMoneySpentOnClothes | accion | Generated | amount:int |
| `04D0` | `SET_HELI_ORIENTATION` | Heli | SetOrientation | accion | Ported | self:Heli, angle:float |
| `04D1` | `CLEAR_HELI_ORIENTATION` | Heli | ClearOrientation | accion | Ported | self:Heli |
| `04D2` | `PLANE_GOTO_COORDS` | Plane | GotoCoords | accion | Verified | self:Plane, x:float, y:float, z:float, speed:int |
| `04D3` | `GET_NTH_CLOSEST_CAR_NODE` | Path | GetNthClosestCarNode | accion | Ported | fromX:float, fromY:float, fromZ:float, n:int, out x:float, out y:float, out z:float |
| `04D4` | `GET_NTH_CLOSEST_CHAR_NODE` |  |  | unsupported | - |  |
| `04D5` | `DRAW_WEAPONSHOP_CORONA` | Fx | DrawWeaponshopCorona | accion | Generated | x:float, y:float, z:float, size:float, coronaType:CoronaType, flareType:FlareType, r:int, g:int, b:int |
| `04D6` | `SET_ENABLE_RC_DETONATE_ON_CONTACT` | Rc | SetEnableDetonateOnContact | accion | Ported | state:bool |
| `04D7` | `FREEZE_CHAR_POSITION` | Char | FreezePosition | accion | Generated | self:Char, state:bool |
| `04D8` | `SET_CHAR_DROWNS_IN_WATER` | Char | SetDrownsInWater | accion | Ported | self:Char, state:bool |
| `04D9` | `SET_OBJECT_RECORDS_COLLISIONS` | Object | SetRecordsCollisions | accion | Generated | self:Object, state:bool |
| `04DA` | `HAS_OBJECT_COLLIDED_WITH_ANYTHING` | Object | HasCollidedWithAnything | condicion | Generated | self:Object |
| `04DB` | `REMOVE_RC_BUGGY` | Rc | RemoveBuggy | accion | Verified |  |
| `04DC` | `HAS_PHOTOGRAPH_BEEN_TAKEN` |  |  | unsupported | - |  |
| `04DD` | `GET_CHAR_ARMOUR` | Char | GetArmor | accion | Generated | self:Char, out armor:int |
| `04DE` | `SET_CHAR_ARMOUR` |  |  | unsupported | - |  |
| `04DF` | `SET_HELI_STABILISER` | Heli | SetStabiliser | accion | Ported | self:Heli, state:bool |
| `04E0` | `SET_CAR_STRAIGHT_LINE_DISTANCE` | Car | SetStraightLineDistance | accion | Generated | self:Car, distance:int |
| `04E1` | `POP_CAR_BOOT` | Car | PopBoot | accion | Ported | self:Car |
| `04E2` | `SHUT_PLAYER_UP` | Player | ShutUp | accion | Generated | self:Player, state:bool |
| `04E3` | `SET_PLAYER_MOOD` | Player | SetMood | accion | Generated | self:Player, mood:PlayerMood, time:int |
| `04E4` | `REQUEST_COLLISION` | Streaming | RequestCollision | accion | Generated | x:float, y:float |
| `04E5` | `LOCATE_OBJECT_2D` | Object | Locate2D | condicion | Generated | self:Object, x:float, y:float, xRadius:float, yRadius:float, drawSphere:bool |
| `04E6` | `LOCATE_OBJECT_3D` | Object | Locate3D | condicion | Generated | self:Object, x:float, y:float, z:float, xRadius:float, yRadius:float, zRadius:float, drawSphere:bool |
| `04E7` | `IS_OBJECT_IN_WATER` | Object | IsInWater | condicion | Ported | self:Object |
| `04E8` | `SET_CHAR_OBJ_STEAL_ANY_CAR_EVEN_MISSION_CAR` |  |  | unsupported | - |  |
| `04E9` | `IS_OBJECT_IN_AREA_2D` | Object | IsInArea2D | condicion | Generated | self:Object, leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, drawSphere:bool |
| `04EA` | `IS_OBJECT_IN_AREA_3D` | Object | IsInArea3D | condicion | Generated | self:Object, leftBottomX:float, leftBottomY:float, leftBottomZ:float, rightTopX:float, rightTopY:float, rightTopZ:float, drawSphere:bool |
| `04EB` | `SET_CHAR_CROUCH` | Char | SetCrouch | accion | Ported | self:Char, state:bool, time:int |
| `04EC` | `SET_ZONE_CIVILIAN_CAR_INFO` | Zone | SetCivilianCarInfo | accion | Generated | zone:zone_key, dayOrNight:DayOrNight, normal:int, poor:int, rich:int, exec:int, worker:int, big:int, taxi:int, moped:int, motorbike:int, leisureBoat:int, workerBoat:int |
| `04ED` | `REQUEST_ANIMATION` | Streaming | RequestAnimation | accion | Generated | animationFile:string |
| `04EE` | `HAS_ANIMATION_LOADED` | Streaming | HasAnimationLoaded | condicion | Generated | animationFile:string |
| `04EF` | `REMOVE_ANIMATION` | Streaming | RemoveAnimation | accion | Generated | animationFile:string |
| `04F0` | `IS_CHAR_WAITING_FOR_WORLD_COLLISION` | Char | IsWaitingForWorldCollision | condicion | Generated | self:Char |
| `04F1` | `IS_CAR_WAITING_FOR_WORLD_COLLISION` | Car | IsWaitingForWorldCollision | condicion | Generated | self:Car |
| `04F2` | `IS_OBJECT_WAITING_FOR_WORLD_COLLISION` |  |  | unsupported | - |  |
| `04F3` | `SET_CHAR_SHUFFLE_INTO_DRIVERS_SEAT` | Char | SetShuffleIntoDriversSeat | accion | Generated | self:Char |
| `04F4` | `ATTACH_CHAR_TO_OBJECT` | Char | AttachToObject | accion | Generated | self:Char, handle:Object, xOffset:float, yOffset:float, zOffset:float, heading:Facing, headingRange:float, weaponType:WeaponType |
| `04F5` | `SET_CHAR_AS_PLAYER_FRIEND` | Char | SetAsPlayerFriend | accion | Ported | self:Char, player:Player, state:bool |
| `04F6` | `DISPLAY_NTH_ONSCREEN_COUNTER` |  |  | unsupported | - |  |
| `04F7` | `DISPLAY_NTH_ONSCREEN_COUNTER_WITH_STRING` | Hud | DisplayNthCounterWithString | accion | Generated | counter:int, display:CounterDisplay, slot:int, text:gxt_key |
| `04F8` | `ADD_SET_PIECE` | World | AddSetPiece | accion | Generated | type:SetPieceType, fromX:float, fromY:float, toX:float, toY:float, spawnPoliceAAtX:float, spawnPoliceAAtY:float, headedTowardsAAtX:float, headedTowardsAAtY:float, spawnPoliceBAtX:float, spawnPoliceBAtY:float, headedTowardsBAtX:float, headedTowardsBAtY:float |
| `04F9` | `SET_EXTRA_COLOURS` | World | SetExtraColors | accion | Generated | color:int, fade:bool |
| `04FA` | `CLEAR_EXTRA_COLOURS` | World | ClearExtraColors | accion | Generated | withFade:bool |
| `04FB` | `CLOSE_CAR_BOOT` |  |  | unsupported | - |  |
| `04FC` | `GET_WHEELIE_STATS` | Player | GetWheelieStats | accion | Generated | self:Player, out twoWheelsTime:int, out twoWheelsDistance:float, out wheelieTime:int, out wheelieDistance:float, out stoppieTime:int, out stoppieDistance:float |
| `04FD` | `DISARM_CHAR` |  |  | unsupported | - |  |
| `04FE` | `BURST_CAR_TYRE` | Car | BurstTire | accion | Generated | self:Car, tireId:WheelId |
| `04FF` | `IS_CHAR_OBJ_NO_OBJ` | Char | IsObjNoObj | condicion | Generated | self:Char |
| `0500` | `IS_PLAYER_WEARING` | Player | IsWearing | condicion | Generated | self:Player, modelName:string |
| `0501` | `SET_PLAYER_CAN_DO_DRIVE_BY` | Player | SetCanDoDriveBy | accion | Ported | self:Player, state:bool |
| `0502` | `SET_CHAR_OBJ_SPRINT_TO_COORD` | Char | SetObjSprintToCoord | accion | Generated | self:Char, x:float, y:float |
| `0503` | `CREATE_SWAT_ROPE` | World | CreateSwatRope | accion | Generated | x:float, y:float, z:float |
| `0504` | `SET_FIRST_PERSON_CONTROL_CAMERA` |  |  | unsupported | - |  |
| `0505` | `GET_NEAREST_TYRE_TO_POINT` |  |  | unsupported | - |  |
| `0506` | `SET_CAR_MODEL_COMPONENTS` | Car | SetModelComponents | accion | Generated | _unused:model_vehicle, component1:int, component2:int |
| `0507` | `SWITCH_LIFT_CAMERA` | Camera | SwitchLift | accion | Generated | state:bool |
| `0508` | `CLOSE_ALL_CAR_DOORS` | Car | CloseAllDoors | accion | Generated | self:Car |
| `0509` | `GET_DISTANCE_BETWEEN_COORDS_2D` | Math | GetDistanceBetweenCoords2D | accion | - | fromX:float, fromY:float, toX:float, toZ:float, out distance:float |
| `050A` | `GET_DISTANCE_BETWEEN_COORDS_3D` | Math | GetDistanceBetweenCoords3D | accion | - | fromX:float, fromY:float, fromZ:float, toX:float, toY:float, toZ:float, out distance:float |
| `050B` | `POP_CAR_BOOT_USING_PHYSICS` | Car | PopBootUsingPhysics | accion | Generated | self:Car |
| `050C` | `SET_FIRST_PERSON_WEAPON_CAMERA` |  |  | unsupported | - |  |
| `050D` | `IS_CHAR_LEAVING_VEHICLE_TO_DIE` | Char | IsLeavingVehicleToDie | condicion | Generated | self:Char |
| `050E` | `SORT_OUT_OBJECT_COLLISION_WITH_CAR` | Object | SortOutCollisionWithCar | accion | Generated | self:Object, handle:Car |
| `050F` | `GET_MAX_WANTED_LEVEL` |  |  | unsupported | - |  |
| `0510` | `IS_CHAR_WANDER_PATH_CLEAR` | Char | IsWanderPathClear | condicion | Generated | self:Char, x:float, y:float, z:float, radius:float |
| `0511` | `PRINT_HELP_WITH_NUMBER` |  |  | unsupported | - |  |
| `0512` | `PRINT_HELP_FOREVER` | Text | PrintHelpForever | accion | Generated | key:gxt_key |
| `0513` | `PRINT_HELP_FOREVER_WITH_NUMBER` |  |  | unsupported | - |  |
| `0514` | `SET_CHAR_CAN_BE_DAMAGED_BY_MEMBERS_OF_GANG` | Char | SetCanBeDamagedByMembersOfGang | accion | Generated | self:Char, gangId:GangType, state:bool |
| `0515` | `LOAD_AND_LAUNCH_MISSION_EXCLUSIVE` |  |  | accion | - |  |
| `0516` | `IS_MISSION_AUDIO_PLAYING` |  |  | unsupported | - |  |
| `0517` | `CREATE_LOCKED_PROPERTY_PICKUP` | Pickup | CreateLockedProperty | constructor | Generated | x:float, y:float, z:float, message:gxt_key, out handle:Pickup |
| `0518` | `CREATE_FORSALE_PROPERTY_PICKUP` | Pickup | CreateForSaleProperty | constructor | Generated | x:float, y:float, z:float, price:int, message:gxt_key, out handle:Pickup |
| `0519` | `FREEZE_CAR_POSITION` | Car | FreezePosition | accion | Generated | self:Car, state:bool |
| `051A` | `HAS_CHAR_BEEN_DAMAGED_BY_CHAR` | Char | HasBeenDamagedByChar | condicion | Generated | self:Char, handle:Char |
| `051B` | `HAS_CHAR_BEEN_DAMAGED_BY_CAR` |  |  | unsupported | - |  |
| `051C` | `HAS_CAR_BEEN_DAMAGED_BY_CHAR` |  |  | unsupported | - |  |
| `051D` | `HAS_CAR_BEEN_DAMAGED_BY_CAR` |  |  | unsupported | - |  |
| `051E` | `GET_RADIO_CHANNEL` |  |  | unsupported | - |  |
| `051F` | `DISPLAY_TEXT_WITH_3_NUMBERS` |  |  | unsupported | - |  |
| `0520` | `IS_CAR_DROWNING_IN_WATER` |  |  | unsupported | - |  |
| `0521` | `IS_CHAR_DROWNING_IN_WATER` | Char | IsDrowningInWater | condicion | Generated | self:Char |
| `0522` | `DISABLE_CUTSCENE_SHADOWS` | Cutscene | DisableShadows | accion | Verified |  |
| `0523` | `HAS_GLASS_BEEN_SHATTERED_NEARBY` | World | HasGlassBeenShatteredNearby | condicion | Generated | x:float, y:float, z:float |
| `0524` | `ATTACH_CUTSCENE_OBJECT_TO_BONE` | CutsceneObject | AttachToBone | accion | Verified | self:CutsceneObject, char:CutsceneObject, boneId:Bone |
| `0525` | `ATTACH_CUTSCENE_OBJECT_TO_COMPONENT` | CutsceneObject | AttachToComponent | accion | Verified | self:CutsceneObject, char:CutsceneObject, frameName:string |
| `0526` | `SET_CHAR_STAY_IN_CAR_WHEN_JACKED` | Char | SetStayInCarWhenJacked | accion | Ported | self:Char, state:bool |
| `0527` | `IS_MISSION_AUDIO_LOADING` |  |  | unsupported | - |  |
| `0528` | `ADD_MONEY_SPENT_ON_WEAPONS` | Stat | AddMoneySpentOnWeapons | accion | Generated | amount:int |
| `0529` | `ADD_MONEY_SPENT_ON_PROPERTY` | Stat | AddMoneySpentOnProperty | accion | Generated | amount:int |
| `052A` | `ADD_MONEY_SPENT_ON_AUTO_PAINTING` |  |  | unsupported | - |  |
| `052B` | `SET_CHAR_ANSWERING_MOBILE` | Char | SetAnsweringMobile | accion | Generated | self:Char, state:bool |
| `052C` | `SET_PLAYER_DRUNKENNESS` | Player | SetDrunkenness | accion | Generated | self:Player, intensity:int |
| `052D` | `GET_PLAYER_DRUNKENNESS` |  |  | unsupported | - |  |
| `052E` | `SET_PLAYER_DRUG_LEVEL` |  |  | unsupported | - |  |
| `052F` | `GET_PLAYER_DRUG_LEVEL` |  |  | unsupported | - |  |
| `0530` | `ADD_LOAN_SHARK_VISITS` |  |  | unsupported | - |  |
| `0531` | `ADD_STORES_KNOCKED_OFF` | Stat | AddStoresKnockedOff | accion | Generated | num:int |
| `0532` | `ADD_MOVIE_STUNTS` |  |  | unsupported | - |  |
| `0533` | `ADD_NUMBER_OF_ASSASSINATIONS` | Stat | AddNumberOfAssassinations | accion | Generated | num:int |
| `0534` | `ADD_PIZZAS_DELIVERED` | Stat | AddPizzasDelivered | accion | Generated | num:int |
| `0535` | `ADD_GARBAGE_PICKUPS` |  |  | unsupported | - |  |
| `0536` | `ADD_ICE_CREAMS_SOLD` | Stat | AddIceCreamsSold | accion | Generated | num:int |
| `0537` | `SET_TOP_SHOOTING_RANGE_SCORE` |  |  | unsupported | - |  |
| `0538` | `ADD_SHOOTING_RANGE_RANK` |  |  | unsupported | - |  |
| `0539` | `ADD_MONEY_SPENT_ON_GAMBLING` |  |  | unsupported | - |  |
| `053A` | `ADD_MONEY_WON_ON_GAMBLING` |  |  | unsupported | - |  |
| `053B` | `SET_LARGEST_GAMBLING_WIN` |  |  | unsupported | - |  |
| `053C` | `SET_CHAR_IN_PLAYERS_GROUP_CAN_FIGHT` | Char | SetInPlayersGroupCanFight | accion | Generated | self:Char, state:bool |
| `053D` | `CLEAR_CHAR_WAIT_STATE` | Char | ClearWaitState | accion | Ported | self:Char |
| `053E` | `GET_RANDOM_CAR_OF_TYPE_IN_AREA_NO_SAVE` | World | GetRandomCarOfTypeInAreaNoSave | accion | Generated | leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, modelId:model_vehicle, out handle:Car |
| `053F` | `SET_CAN_BURST_CAR_TYRES` | Car | SetCanBurstTires | accion | Generated | self:Car, state:bool |
| `0540` | `SET_PLAYER_AUTO_AIM` | Player | SetAutoAim | accion | Ported | self:Player, state:bool |
| `0541` | `FIRE_HUNTER_GUN` | Heli | FireHunterGun | accion | Ported | self:Heli |
| `0542` | `SET_PROPERTY_AS_OWNED` | Stat | SetPropertyAsOwned | accion | Generated | propertyIndex:Property |
| `0543` | `ADD_BLOOD_RING_KILLS` | Stat | AddBloodRingKills | accion | Generated | num:int |
| `0544` | `SET_LONGEST_TIME_IN_BLOOD_RING` | Stat | SetLongestTimeInBloodRing | accion | Generated | timeInSec:int |
| `0545` | `REMOVE_EVERYTHING_FOR_HUGE_CUTSCENE` | World | RemoveEverythingForHugeCutscene | accion | Generated |  |
| `0546` | `IS_PLAYER_TOUCHING_VEHICLE` | Player | IsTouchingVehicle | condicion | Generated | self:Player, vehicle:Car |
| `0547` | `IS_CHAR_TOUCHING_VEHICLE` |  |  | unsupported | - |  |
| `0548` | `CHECK_FOR_PED_MODEL_AROUND_PLAYER` | World | CheckForPedModelAroundPlayer | condicion | Generated | player:Player, offsetX:float, offsetY:float, offsetZ:float, modelId1:model_char, modelId2:model_char |
| `0549` | `CLEAR_CHAR_FOLLOW_PATH` | Char | ClearFollowPath | accion | Generated | self:Char |
| `054A` | `SET_CHAR_CAN_BE_SHOT_IN_VEHICLE` | Char | SetCanBeShotInVehicle | accion | Ported | self:Char, state:bool |
| `054B` | `ATTACH_CUTSCENE_OBJECT_TO_VEHICLE` | CutsceneObject | AttachToVehicle | accion | Verified | self:CutsceneObject, vehicle:Car |
| `054C` | `LOAD_MISSION_TEXT` | Text | LoadMissionText | accion | Generated | tableName:string |
| `054D` | `SET_TONIGHTS_EVENT` | World | SetTonightsEvent | accion | Generated | scrollbarMessage:ScrollbarMessage |
| `054E` | `CLEAR_CHAR_LAST_DAMAGE_ENTITY` | Char | ClearLastDamageEntity | accion | Generated | self:Char |
| `054F` | `CLEAR_CAR_LAST_DAMAGE_ENTITY` |  |  | unsupported | - |  |
| `0550` | `FREEZE_OBJECT_POSITION` | Object | FreezePosition | accion | Generated | self:Object, state:bool |
| `0551` | `SET_PLAYER_HAS_MET_DEBBIE_HARRY` | Player | SetHasMetDebbieHarry | accion | Generated | state:bool |
| `0552` | `SET_RIOT_INTENSITY` | Game | SetRiotIntensity | accion | Generated | level:int |
| `0553` | `IS_CAR_IN_ANGLED_AREA_2D` |  |  | unsupported | - |  |
| `0554` | `IS_CAR_IN_ANGLED_AREA_3D` |  |  | unsupported | - |  |
| `0555` | `REMOVE_WEAPON_FROM_CHAR` |  |  | unsupported | - |  |
| `0556` | `SET_UP_TAXI_SHORTCUT` | Shortcut | SetUpTaxi | accion | Generated | pickUpX:float, pickUpY:float, pickUpZ:float, pickUpAngle:float, dropoffX:float, dropoffY:float, dropoffZ:float, dropoffAngle:float |
| `0557` | `CLEAR_TAXI_SHORTCUT` | Shortcut | ClearTaxi | accion | Generated |  |
| `0558` | `SET_CHAR_OBJ_GOTO_CAR_ON_FOOT` |  |  | unsupported | - |  |
| `0559` | `GET_CLOSEST_WATER_NODE` |  |  | unsupported | - |  |
| `055A` | `ADD_PORN_LEAFLET_TO_RUBBISH` | World | AddPornLeafletToRubbish | accion | Generated | state:bool |
| `055B` | `CREATE_CLOTHES_PICKUP` | Pickup | CreateClothes | constructor | Generated | x:float, y:float, z:float, type:Clothing, out handle:Pickup |
| `055C` | `CHANGE_BLIP_THRESHOLD` |  |  | unsupported | - |  |
| `055D` | `MAKE_PLAYER_FIRE_PROOF` | Player | MakeFireProof | accion | Generated | self:Player, state:bool |
| `055E` | `INCREASE_PLAYER_MAX_HEALTH` | Player | IncreaseMaxHealth | accion | Generated | self:Player, value:int |
| `055F` | `INCREASE_PLAYER_MAX_ARMOUR` | Player | IncreaseMaxArmor | accion | Generated | self:Player, value:int |
| `0560` | `CREATE_RANDOM_CHAR_AS_DRIVER` | Char | CreateRandomAsDriver | constructor | Generated | vehicle:Car, out handle:Char |
| `0561` | `CREATE_RANDOM_CHAR_AS_PASSENGER` | Char | CreateRandomAsPassenger | constructor | Generated | vehicle:Car, seat:SeatId, out handle:Char |
| `0562` | `SET_CHAR_IGNORE_THREATS_BEHIND_OBJECTS` | Char | SetIgnoreThreatsBehindObjects | accion | Generated | self:Char, state:bool |
| `0563` | `ENSURE_PLAYER_HAS_DRIVE_BY_WEAPON` | Player | EnsureHasDriveByWeapon | accion | Generated | self:Player, ammo:int |
| `0564` | `MAKE_HELI_COME_CRASHING_DOWN` | Heli | MakeComeCrashingDown | accion | Verified | self:Heli |
| `0565` | `ADD_EXPLOSION_NO_SOUND` | Fx | AddExplosionNoSound | accion | Generated | x:float, y:float, z:float, type:ExplosionType |
| `0566` | `SET_OBJECT_AREA_VISIBLE` | Object | SetAreaVisible | accion | Generated | self:Object, areaId:Interior |
| `0567` | `WAS_VEHICLE_EVER_POLICE` |  |  | unsupported | - |  |
| `0568` | `SET_CHAR_NEVER_TARGETTED` | Char | SetNeverTargeted | accion | Ported | self:Char, state:bool |
| `0569` | `LOAD_UNCOMPRESSED_ANIM` | Cutscene | LoadUncompressedAnim | accion | Verified | animation:string |
| `056A` | `WAS_CUTSCENE_SKIPPED` | Cutscene | WasSkipped | condicion | Generated |  |
| `056B` | `SET_CHAR_CROUCH_WHEN_THREATENED` | Char | SetCrouchWhenThreatened | accion | Generated | self:Char, state:bool |
| `056C` | `IS_CHAR_IN_ANY_POLICE_VEHICLE` | Char | IsInAnyPoliceVehicle | condicion | Generated | self:Char |
| `056D` | `DOES_CHAR_EXIST` | Char | DoesExist | condicion | Verified | handle:any |
| `056E` | `DOES_VEHICLE_EXIST` |  |  | unsupported | - |  |
| `056F` | `ADD_SHORT_RANGE_BLIP_FOR_CONTACT_POINT` |  |  | unsupported | - |  |
| `0570` | `ADD_SHORT_RANGE_SPRITE_BLIP_FOR_CONTACT_POINT` | Blip | AddShortRangeSpriteForContactPoint | constructor | Generated | x:float, y:float, z:float, sprite:RadarSprite, out handle:Blip |
| `0571` | `IS_CHAR_STUCK` | Char | IsStuck | condicion | Generated | self:Char |
| `0572` | `SET_ALL_TAXIS_HAVE_NITRO` | Game | SetAllTaxisHaveNitro | accion | Generated | state:bool |
| `0573` | `SET_CHAR_STOP_SHOOT_DONT_SEEK_ENTITY` | Char | SetStopShootDontSeekEntity | accion | Generated | self:Char, state:bool |
| `0574` | `FREEZE_CAR_POSITION_AND_DONT_LOAD_COLLISION` | Car | FreezePositionAndDontLoadCollision | accion | Generated | self:Car, state:bool |
| `0575` | `FREEZE_CHAR_POSITION_AND_DONT_LOAD_COLLISION` |  |  | unsupported | - |  |
| `0576` | `FREEZE_OBJECT_POSITION_AND_DONT_LOAD_COLLISION` |  |  | unsupported | - |  |
| `0577` | `SET_FADE_AND_JUMPCUT_AFTER_RC_EXPLOSION` |  |  | unsupported | - |  |
| `0578` | `REGISTER_VIGILANTE_LEVEL` | Stat | RegisterVigilanteLevel | accion | Generated | highestLevel:int |
| `0579` | `CLEAR_ALL_CHAR_ANIMS` | Char | ClearAllAnims | accion | Generated | self:Char |
| `057A` | `SET_MAXIMUM_NUMBER_OF_CARS_IN_GARAGE` | Garage | SetMaximumNumberOfCars | accion | Ported | self:Garage, max:int |
| `057B` | `WANTED_STARS_ARE_FLASHING` | Hud | AreWantedStarsFlashing | condicion | Generated |  |
| `057C` | `SET_ALLOW_HURRICANES` | Weather | SetAllowHurricanes | accion | Generated | state:bool |
| `057D` | `PLAY_ANNOUNCEMENT` | Audio | PlayAnnouncement | accion | Generated | track:AnnouncementTrack |
| `057E` | `SET_PLAYER_IS_IN_STADIUM` | Game | SetIsInStadium | accion | Generated | state:bool |
| `057F` | `GET_BUS_FARES_COLLECTED_BY_PLAYER` | Player | GetBusFaresCollected | accion | Generated | self:Player, out num:int |
| `0580` | `SET_CHAR_OBJ_BUY_ICE_CREAM` | Char | SetObjBuyIceCream | accion | Generated | self:Char, distributionCar:Car, out status:ObjBuyIceCreamStatus |
| `0581` | `DISPLAY_RADAR` | Hud | DisplayRadar | accion | Generated | state:bool |
| `0582` | `REGISTER_BEST_POSITION` | Stat | RegisterBestPosition | accion | Generated | id:int, position:int |
| `0583` | `IS_PLAYER_IN_INFO_ZONE` | Player | IsInInfoZone | condicion | Generated | self:Player, infoZone:gxt_key |
| `0584` | `CLEAR_CHAR_ICE_CREAM_PURCHASE` | Char | ClearIceCreamPurchase | accion | Generated | self:Char |
| `0585` | `IS_IN_CAR_FIRE_BUTTON_PRESSED` | Pad | IsInCarFireButtonPressed | condicion | Generated |  |
| `0586` | `HAS_CHAR_ATTEMPTED_ATTRACTOR` | Char | HasAttemptedAttractor | condicion | Generated | self:Char |
| `0587` | `SET_LOAD_COLLISION_FOR_CAR_FLAG` | Car | SetLoadCollisionFlag | accion | Generated | self:Car, state:bool |
| `0588` | `SET_LOAD_COLLISION_FOR_CHAR_FLAG` | Char | SetLoadCollisionFlag | accion | Generated | self:Char, state:bool |
| `0589` | `SET_LOAD_COLLISION_FOR_OBJECT_FLAG` |  |  | unsupported | - |  |
| `058A` | `ADD_BIG_GUN_FLASH` | Fx | AddBigGunFlash | accion | Generated | fromX:float, fromY:float, fromZ:float, toX:float, toY:float, toZ:float |
| `058B` | `HAS_CHAR_BOUGHT_ICE_CREAM` | Char | HasBoughtIceCream | condicion | Generated | self:Char |
| `058C` | `GET_PROGRESS_PERCENTAGE` | Stat | GetProgressPercentage | accion | Generated | out percentage:float |
| `058D` | `SET_SHORTCUT_PICKUP_POINT` | Shortcut | SetPickupPoint | accion | Generated | x:float, y:float, z:float, angle:float |
| `058E` | `SET_SHORTCUT_DROPOFF_POINT_FOR_MISSION` | Shortcut | SetDropoffPointForMission | accion | Generated | x:float, y:float, z:float, angle:float |
| `058F` | `GET_RANDOM_ICE_CREAM_CUSTOMER_IN_AREA` | World | GetRandomIceCreamCustomerInArea | constructor | Generated | leftBottomX:float, leftBottomY:float, rightTopX:float, rightTopY:float, allowCivilian:int, allowGangMember:int, allowCriminal:int, out handle:Char |
| `0590` | `GET_RANDOM_ICE_CREAM_CUSTOMER_IN_ZONE` |  |  | unsupported | - |  |
| `0591` | `UNLOCK_ALL_CAR_DOORS_IN_AREA` | World | UnlockAllCarDoorsInArea | accion | Generated | leftBottomX:float, leftBottomY:float, topRightX:float, topRightY:float |
| `0592` | `SET_GANG_ATTACK_PLAYER_WITH_COPS` | Gang | SetAttackPlayerWithCops | accion | Ported | gangId:GangType, state:bool |
| `0593` | `SET_CHAR_FRIGHTENED_IN_JACKED_CAR` | Char | SetFrightenedInJackedCar | accion | Generated | self:Char, state:bool |
| `0594` | `SET_VEHICLE_TO_FADE_IN` | Car | SetToFadeIn | accion | Generated | self:Car, alpha:int |
| `0595` | `REGISTER_ODDJOB_MISSION_PASSED` | Stat | RegisterOddjobMissionPassed | accion | Generated |  |
| `0596` | `IS_PLAYER_IN_SHORTCUT_TAXI` | Player | IsInShortcutTaxi | condicion | Generated | self:Player |
| `0597` | `IS_CHAR_DUCKING` | Char | IsDucking | condicion | Ported | self:Char |
| `0598` | `CREATE_DUST_EFFECT_FOR_CUTSCENE_HELI` | Cutscene | CreateDustEffectForHeli | accion | Verified | heliObject:CutsceneObject, radius:float, density:int |
| `0599` | `REGISTER_FIRE_LEVEL` | Stat | RegisterFireLevel | accion | Generated | highestLevel:int |
| `059A` | `IS_AUSTRALIAN_GAME` | Game | IsAustralian | condicion | Verified |  |
| `059B` | `DISARM_CAR_BOMB` | Car | DisarmBomb | accion | Generated | self:Car |
| `059C` | `SET_ONSCREEN_COUNTER_FLASH_WHEN_FIRST_DISPLAYED` |  |  | accion | - |  |
| `059D` | `SHUFFLE_CARD_DECKS` | CardDecks | Shuffle | accion | Generated | type:int |
| `059E` | `FETCH_NEXT_CARD` | CardDecks | FetchNextCard | accion | Generated | out number:int |

## Catalogos

- Enums: 59 definiciones de Sanny, 1053 miembros.
- Modelos: 233 (peds y vehiculos), 37 armas, 4142 objetos en el .ide.
- Zonas: 44.
- GXT: 2449 claves.
