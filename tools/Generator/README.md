# tools/Generator

Generates `GTABridge/Generated/ViceCity/*.cs` from the JSON specs in `spec/`.

It is a development tool: it runs on **.NET 8** (`RollForward` allows a newer runtime) and is
**not** part of the SDK, which remains `net48`/x86. The generated files are committed; CI checks
that regenerating them changes nothing.

## Usage

```powershell
# Regenerate the 10 files
dotnet run --project tools\Generator

# Check without writing (what CI runs)
dotnet run --project tools\Generator -- --check

# Rutas alternativas (tests locales)
dotnet run --project tools\Generator -- --spec <dir> --out <dir>
```

`--check` compares **content normalized to LF** and also fails if there is a leftover `.cs` in the
output folder (a file that no spec produces any more).

## Rules

1. **`Generated/` is not edited by hand.** If a field or a method is missing, it is added to the
   type's JSON and regenerated. CI fails if the tree is not regenerated.
2. **Deterministic output and LF**, with a trailing newline. `spec/*.json` is read in alphabetical
   order and a type always generates `<Nombre>.Fields.cs` + `<Nombre>.Methods.cs` (an enum,
   `<Nombre>.cs`).
3. **No logic**: the generator only formats. The addresses are those of VC 1.0 EN (decision in
   `AGENTS.md`: they are not migrated to `offsets.json`).
4. **It cannot be used from the game process** nor referenced from `GTABridge.dll`: it only writes
   text.

## Spec format

One file per type in `spec/`:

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

- `size`: native `sizeof` (`_Size`). `newSize`/`hookNew` emit `new const` / `new static class Hook`
  in the classes that hide the base (`CPed`, `CVehicle`).
- `methods: false` avoids `X.Methods.cs` in types without native methods (`CPad`).
- An enum uses `kind: "enum"`, `underlying` and `values: [{ "name": "...", "value": 0 }]`.

### Fields (`fields`)

| `kind` | Fields | Emits |
|---|---|---|
| `scalar` | `native`, `name`, `offset`, optional `docs`, `visibility` | getter/setter `Memory.Read*/Write*` over `BaseAddress` |
| `static` | `native`, `name`, `address` | getter/setter over an absolute address |
| `struct` | `type`, `name`, `offset` | `ReadStruct<T>`/`WriteStruct<T>` |
| `object` | `type`, `name`, `offset`, `size` | `new T(...)` and copy via `Memory.CopyRegion` |
| `pointer` | `type`, `name`, `offset` | `IntPtr` with the field's value (`Memory.ReadInt32`, the **pointed-to address**) |
| `vtable` | `name`, `offset`, `visibility` | `IntPtr` to the **field address** (what `CallVirtualFunction` expects; `internal` in `CEntity`) |
| `padding` | `name`, `offset`, `size` | private `Span<byte>` (`GetSpan`/`WriteSpan`) |
| `bitfield` | `native`, `size`, `bits[]` | bit group; each bit `{ name, offset, bit, width, bool }` |
| `union` | `unionOf`, `members[]` | `Beginning/End of union` comments + members |
| `array` | `native`, `name`, `offset`, `count`, `size`, `getter`, optional `setter`, `docs`, `suffix`, `errorName` | `GetX(index)`/`SetX(index, value)` pair with range checking |
| `comment` | `text` | a comment line (gaps that are not exposed) |

`native` is the C++ type as it appears in the comment (`unsigned int`, `char`, `bool`…) and
determines the managed type and the `Memory` function (`bool` → `int`). A native `bool` declared as
a one-byte C++ `bool` (plugin-sdk `bool&`) needs `"oneByte": true`: the wrapper then exposes a
managed `bool` and reads/writes one byte, so setting it cannot clobber the next three bytes.

### Members (`members`)

The array order is the file order (the hooks come from the `method` entries, in that same order).

| `kind` | Fields | Emits |
|---|---|---|
| `vtable` | `index`, `name`, `return`, `params[]` | delegate + `Memory.CallVirtualFunction<...>(_vtable.ToInt32(), index)` |
| `method` | `name`, `return`, `address`, `convention` (`ThisCall`/`Cdecl`), `params[]`, `managedReturn`, `wrapReturn`, `hook` | delegate + lazy `Memory.CallFunction<T>(addr)` on first use, and an entry in `Hook` |
| `partial` | `name`, `return`, `impl`, `offset` | overload that delegates to the hand-written partial helper |

Parameters: `{ "native": "CVector&", "name": "posn" }`. They are translated to `ref CVector`,
`int` (for `bool`), `IntPtr` (for pointers) or, if they carry `"wrap": "CVehicle"`, to `CVehicle`
in the public API and `IntPtr` in the delegate (with `(IntPtr)vehicle.BaseAddress` in the call).

`"wrapReturn": "CPed"` does the same for a pointer **return**: the delegate returns `IntPtr` (the
one the hook must use) and the public method wraps it in `new CPed(pointer)` or `null`. Without it,
a class return would be marshaled as a formatted class: the CLR copies the first four bytes of the
native object (its vtable pointer) instead of wrapping the pointer.

The native `this` is never a wrapper class: the delegate of a `vtable` or `ThisCall` `method`
entry always declares `IntPtr thisArg` and the call passes `(IntPtr)BaseAddress`. A class-typed
`thisArg` makes the CLR marshal the address of the **managed object**; the game then reads the
wrapper fields as if they were the native ped/entity and crashes (this is how
`CEntity.UpdateRwFrame` and `Ped.SetModel` broke, see §5.37 of `docs/gameplay-implementacion.md`).

### Minimal example

```json
{
  "kind": "method",
  "name": "AddPedInCar",
  "return": "CPed*",
  "wrapReturn": "CPed",
  "address": "0x53A8A0",
  "convention": "Cdecl",
  "params": [
    { "native": "CVehicle*", "name": "vehicle", "wrap": "CVehicle" },
    { "native": "bool", "name": "driver" }
  ]
}
```
