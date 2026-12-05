# tools/Generator

Genera `GTABridge/Generated/ViceCity/*.cs` a partir de los specs JSON de `spec/`.

Es una herramienta de desarrollo: corre con **.NET 8** (`RollForward` permite usar un runtime
más nuevo) y **no** forma parte del SDK, que sigue siendo `net48`/x86. Los ficheros generados se
commitean; la CI comprueba que regenerarlos no cambia nada.

## Uso

```powershell
# Regenerar los 10 ficheros
dotnet run --project tools\Generator

# Comprobar sin escribir (lo que ejecuta la CI)
dotnet run --project tools\Generator -- --check

# Rutas alternativas (tests locales)
dotnet run --project tools\Generator -- --spec <dir> --out <dir>
```

`--check` compara **contenido normalizado a LF** y también falla si sobra un `.cs` en la carpeta
de salida (un fichero que ya no produce ningún spec).

## Reglas

1. **`Generated/` no se edita a mano.** Si falta un campo o un método, se añade al JSON del tipo y
   se regenera. La CI falla si el árbol no está regenerado.
2. **Salida determinista y LF**, con salto de línea final. `spec/*.json` se lee en orden alfabético
   y un tipo genera siempre `<Nombre>.Fields.cs` + `<Nombre>.Methods.cs` (un enum, `<Nombre>.cs`).
3. **Nada de lógica**: el generador solo formatea. Las direcciones son las de VC 1.0 EN
   (decisión de `AGENTS.md`: no se migran a `offsets.json`).
4. **No se puede usar desde el proceso del juego** ni se referencia desde `GTABridge.dll`: solo
   escribe texto.

## Formato del spec

Un fichero por tipo en `spec/`:

```json
{
  "kind": "class",
  "name": "CEntity",
  "size": "0x64",
  "newSize": false,
  "hookNew": false,
  "methods": true,
  "fields": [ ... ],
  "members": [ ... ]
}
```

- `size`: `sizeof` nativo (`_Size`). `newSize`/`hookNew` emiten `new const` / `new static class Hook`
  en las clases que ocultan la base (`CPed`, `CVehicle`).
- `methods: false` evita `X.Methods.cs` en tipos sin métodos nativos (`CPad`).
- Un enum usa `kind: "enum"`, `underlying` y `values: [{ "name": "...", "value": 0 }]`.

### Campos (`fields`)

| `kind` | Campos | Emite |
|---|---|---|
| `scalar` | `native`, `name`, `offset`, opcional `docs`, `visibility` | getter/setter `Memory.Read*/Write*` sobre `BaseAddress` |
| `static` | `native`, `name`, `address` | getter/setter sobre una dirección absoluta |
| `struct` | `type`, `name`, `offset` | `ReadStruct<T>`/`WriteStruct<T>` |
| `object` | `type`, `name`, `offset`, `size` | `new T(...)` y copia por `Memory.CopyRegion` |
| `pointer` | `type`, `name`, `offset` | `IntPtr` con el valor del campo (`Memory.ReadInt32`, la **dirección apuntada**) |
| `vtable` | `name`, `offset`, `visibility` | `IntPtr` a la **dirección del campo** (lo que espera `CallVirtualFunction`; `internal` en `CEntity`) |
| `padding` | `name`, `offset`, `size` | `Span<byte>` privado (`GetSpan`/`WriteSpan`) |
| `bitfield` | `native`, `size`, `bits[]` | grupo de bits; cada bit `{ name, offset, bit, width, bool }` |
| `union` | `unionOf`, `members[]` | comentarios `Beginning/End of union` + miembros |
| `array` | `native`, `name`, `offset`, `count`, `size`, `getter`, opcional `setter`, `docs`, `suffix`, `errorName` | par `GetX(index)`/`SetX(index, value)` con comprobación de rango |
| `comment` | `text` | una línea de comentario (huecos que no se exponen) |

`native` es el tipo C++ tal cual aparece en el comentario (`unsigned int`, `char`, `bool`…) y
determina el tipo gestionado y la función de `Memory` (`bool` → `int`).

### Miembros (`members`)

El orden del array es el orden del fichero (los hooks salen de los `method`, en ese mismo orden).

| `kind` | Campos | Emite |
|---|---|---|
| `vtable` | `index`, `name`, `return`, `params[]` | delegado + `Memory.CallVirtualFunction<...>(_vtable.ToInt32(), index)` |
| `method` | `name`, `return`, `address`, `convention` (`ThisCall`/`Cdecl`), `params[]`, `managedReturn`, `hook` | delegado + `Memory.CallFunction<T>(addr)`, y entrada en `Hook` |
| `partial` | `name`, `return`, `impl`, `offset` | sobrecarga que delega en el helper parcial escrito a mano |

Parámetros: `{ "native": "CVector&", "name": "posn" }`. Se traducen a `ref CVector`, `int`
(para `bool`), `IntPtr` (para punteros) o, si llevan `"wrap": "CVehicle"`, a `CVehicle` en la API
pública y `IntPtr` en el delegado (con `(IntPtr)vehicle.BaseAddress` en la llamada).

### Ejemplo mínimo

```json
{
  "kind": "method",
  "name": "AddPedInCar",
  "return": "CPed*",
  "managedReturn": "CPed",
  "address": "0x53A8A0",
  "convention": "Cdecl",
  "params": [
    { "native": "CVehicle*", "name": "vehicle", "wrap": "CVehicle" },
    { "native": "bool", "name": "driver" }
  ]
}
```
