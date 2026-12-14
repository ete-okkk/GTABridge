# Verification of fidelity against *plugin-sdk* (GTA Vice City)

> **What this document is for.**
> This guide describes **how to check, class by class and function by function, that what
> GTABridge implements matches what the game actually does** — and not only what
> plugin-sdk *says*.
>
> It is a fact confirmed during development: **plugin-sdk VC contains errors**
> (wrong sizes, offsets and ABIs). That is why the verification flow is always
> **plugin-sdk → binary (`gta-vc.exe`) → session**. This document gathers the method, the
> *gotchas* already found and the list of what is still pending.

---

## 0. Golden rules

1. **Ground truth = `gta-vc.exe` 1.0 EN.** plugin-sdk is the starting point (class names,
   fields and addresses), **never the final word**.
2. **"It compiles" ≠ "it works".** A class is not considered closed until it is **tested in a
   session** (hard rule 12 of [`gotchas.md`](gotchas.md)). The smoke test is a **necessary, not
   sufficient** condition.
3. **A native access violation (AV, `0xC0000005`) is not caught by `try/catch`** in .NET 4
   (it is a *corrupted state exception*). Never "try to see if it blows up" a function that may
   dereference a null pointer: **check the pointers before calling it** (rule 13).
4. **Never call the address you just hooked** inside the handler (rule 1).
5. Every native `delegate` that **returns `bool`** carries `[return: MarshalAs(UnmanagedType.U1)]`
   (rule 14). The C++ compiler only sets `AL`; if it is not marked, garbage in EAX[31:8] turns it
   into `true` almost always.

---

## 1. Tools and paths

| Resource | Path |
|---|---|
| **plugin-sdk (VC) — initial ground truth** | `<path to plugin-sdk>\plugin-sdk\plugin_vc\game_vc\` (`.h`, `.cpp`, `meta/`) |
| **Game binary** | `C:\Program Files (x86)\Grand Theft Auto Vice City\gta-vc.exe` |
| **Full disassembly** | `<dump of gta-vc.exe>.disasm` (dumpbin; **careful: it gets out of sync**, see §3) |
| **Our SDK** | `GTABridge\ViceCity\*.cs` + `GTABridge\Generated\ViceCity\*.cs` |
| **Build** | `MSBuild.exe` + `TargetFrameworkRootPath` (see §7) |

### Binary identity

`gta-vc.exe` **1.0 EN** = size `3.088.896` bytes and PE CheckSum `0x2F4042`.
`GameInfo` (Phase A) checks it by the exe name + byte probe from the **file**.

---

## 2. Binary anatomy: how to convert address → bytes

All SDK/plugin-sdk addresses are **VA with image base `0x400000`**. The exe is **not**
flat: you have to use the section table to go from VA to file offset.

Section table of `gta-vc.exe` 1.0 EN (VA = RVA + `0x400000`):

| Section | RVA | VSize | RawPtr |
|---|---|---|---|
| `.text` | `0x00001000` | `0x0027D000` | `0x00000C00` |
| `.rdata` | `0x0027E000` | `0x00003000` | `0x0027DA00` |
| `.data` | `0x00283000` | `0x0005D000` | `0x00280A00` |
| `.bss` | `0x002F7000` | `0x00319BA1` | `0x00000000` (no data in the file) |
| … | … | … | … |

> ⚠️ The shortcut `offset = VA − 0x400000 − 0x400` **only works for `.text`** (because
> `RawPtr − VA = 0xC00 − 0x1000 = −0x400`). For `.rdata`/`.data` **you have to use the table**.
> (A mistake here is what made us read garbage when looking for floating-point constants.)

### Script to read bytes/constants with the correct mapping

```powershell
$path = "C:\Program Files (x86)\Grand Theft Auto Vice City\gta-vc.exe"
$bytes = [System.IO.File]::ReadAllBytes($path)
$peOff = [BitConverter]::ToInt32($bytes,0x3C)
$numSec = [BitConverter]::ToUInt16($bytes,$peOff+6)
$optSize = [BitConverter]::ToUInt16($bytes,$peOff+20)
$secStart = $peOff + 24 + $optSize
$imgBase = 0x400000
$secs=@()
for($i=0;$i -lt $numSec;$i++){
  $s=$secStart+$i*40
  $secs += [pscustomobject]@{
    VA=[BitConverter]::ToUInt32($bytes,$s+12); VSize=[BitConverter]::ToUInt32($bytes,$s+8)
    Raw=[BitConverter]::ToUInt32($bytes,$s+20); RSize=[BitConverter]::ToUInt32($bytes,$s+16) }
}
function VaToOff($va){
  $rva=$va-$imgBase
  foreach($s in $secs){ if($rva -ge $s.VA -and $rva -lt ($s.VA+[Math]::Max($s.VSize,$s.RSize))){
    if($s.Raw -eq 0){ return -1 }; return ($rva-$s.VA+$s.Raw) } }
  return -1
}
# dump N bytes from a VA
function DumpVa($va,$n){
  $off=VaToOff $va; $sb=New-Object System.Text.StringBuilder
  for($i=0;$i -lt $n;$i++){
    if($i%16 -eq 0){[void]$sb.Append(("{0:X8}: " -f ($va+$i)))}
    [void]$sb.Append(("{0:X2} " -f $bytes[$off+$i]))
    if($i%16 -eq 15){[void]$sb.Append("`n")} }
  $sb.ToString()
}
DumpVa 0x599B20 40
```

---

## 3. The disassembly (`vc_full.disasm`) — use it with care

* It is made with `dumpbin /disasm`. It **gets out of sync** on *jump tables* and in embedded
  data areas: you will see impossible instructions.
* **Rule:** if you cannot find a function's label, **read the raw bytes** with the
  script from §2 and decode them by hand. A `mov eax,[ecx+0x20]; ret` is more reliable than
  any label.
* For functions with a prologue (`push ebp; mov ebp,esp` or `sub esp,NN`) you can locate them
  by their byte signature.

---

## 4. Per-class verification method (checklist)

For **each** class in the wrapper, check in this order:

### A. Size
- plugin-sdk declares `VALIDATE_SIZE(CXxx, 0xNN)` in the `.h`.
- The wrapper declares `public const uint _Size = 0xNN;`.
- **They must match.** If not, suspect plugin-sdk (see GOTCHAS) and confirm it with the binary
  (e.g. `operator new`, `imul ...,stride`, copy loops).
- For structs with `bool` **do not** use `Marshal.SizeOf` to validate (marshalling to 4 bytes):
  write/read **raw native offsets** with `Memory.ReadInt32/ReadFloat(base+off)`.

### B. Field offsets
- plugin-sdk: `VALIDATE_OFFSET(CXxx, m_campo, 0xNN)`.
- Wrapper: `private const int m_campoOffset = 0xNN;` or comment `// field at offset 0xNN`.
- Confirm with `dumpbin`/bytes that the binary accesses that offset.

### C. Method addresses
- plugin-sdk: the `.cpp` has `// Converted from cdecl/thiscall ... CXxx::fn(...) 0xADDR`.
- Wrapper: `Memory.CallFunction<_Delegate>(0xADDR)`.
- **Check** that `0xADDR` really corresponds to that function (look at the prologue and the
  references to the class fields).

### D. Calling convention and signature
- `thiscall` → first parameter `IntPtr _this` (ECX). `cdecl` → no `this`. `__stdcall` (COM,
  e.g. D3D8) → `this` is the **first stack argument**.
- Verify the number and type of arguments against the prologue (`push`/`mov` from `[esp+N]`).

### E. Struct ABI (very common for plugin-sdk to lie)
- **`CRGBA const&`** in plugin-sdk → in our wrapper it is usually passed **by pointer**
  (`ref CRGBA`) because the binary does `mov dl,[ebx]`. Confirm it with the disassembly.
- **`CVector const&`** → **NOT always by reference**: there are functions that pass it
  **by value** (12 bytes on the stack). See GOTCHAS (`CRadar`).
- `CRect` → `{Left, Bottom, Right, Top}` (watch the ctor order `(left, top, right, bottom)`).

### F. `bool` return
- It must carry `[return: MarshalAs(UnmanagedType.U1)]` (rule 14).

### G. Strings (rule 10)
- If the game function **keeps the pointer** to the text and reads it later (e.g. when rendering),
  **do not** pass it a .NET `string` (the marshaler frees the temporary buffer → dangling
  pointer → hang). Pass a **persistent native buffer** (`Memory.Allocate` /
  `Marshal.AllocHGlobal`) and declare the delegate with `IntPtr`.
- Confirmed case: `CMessages::AddBigMessage` 0x584050 (`mov [edx+861010h], ebx`).
- Encoding: `CFont::PrintString`/`GetStringWidth` receive **UTF-16** (`ushort*`/`wchar_t*`)
  → the delegate uses `[MarshalAs(UnmanagedType.LPWStr)] string`.

### H. Global arrays
- plugin-sdk sometimes declares them as `T* (&arr)[N] = *(T*(*)[N])*(int*)0xADDR` (**double**
  indirection). **Check it**: many are **direct indexing** (`mov eax,[eax*4+ADDR]`).
  See GOTCHAS.

### I. Virtuals
- They are called with `Memory.CallVirtualFunction(ptr, vtableOffset)` counting from **index 1**
  (0 is the destructor). Confirm the order against the `.cpp`.

---

## 5. Known GOTCHAS (plugin-sdk VC lies)

| Class / function | What plugin-sdk says | The **truth** (verified in the binary) |
|---|---|---|
| `CColSphere` | `VALIDATE_SIZE 0x10` | **0x14** (`material`@0x10, `flags`@0x11; `Set` 0x4173A0 writes there; copy stride 0x14) |
| `CColBox` | `VALIDATE_SIZE 0x18` | **0x1C** (`material`@0x18, `flags`@0x19; `Set` 0x4108D0; stride 0x1C) |
| `CColModel::m_boundSphere` | `CColSphere` | **`CSphere`** (0x10) |
| `CZone` | 0x20 with `short` bounds | **0x38** with `float` bounds (0x8..0x1C); see `LoadOneZone` 0x4DBB80 |
| `CTheZones::ZoneInfoArray` @0x7FA370 | `CZone[]` | **`CZoneInfo[]`** (stride **0x44**); `GetZoneInfo` 0x4DCEA0 returns `CZoneInfo*` |
| `CZone::GetTranslatedName` | method of `CZone` | **does not use `this`** (it uses the global 0x94B220) → not a method |
| `CStreamingInfo` | shifted offsets | `m_nLoadState` **0x8**, `m_nFlags` **0x9**, `m_nModelIndex` **0xA**, `m_nCdPosn` **0xC**, `m_nCdSize` **0x10**, size **0x14** |
| `StreamingFlags` | values | `GAME_REQUIRED`=0x2, `MISSION_REQUIRED`=0x4, `KEEP_IN_MEMORY`=0x8, `PRIORITY_REQUEST`=0x10, `SCM_COMMAND_FLAG`=0x16 |
| `CPedStats::ms_apPedStats[40]` @0x938828 | double indirection | **direct indexing** (`mov [ecx*4+0x938828]`) |
| `CPedType::ms_apPedType[23]` @0xA0DA64 | double indirection | **direct indexing** |
| `CPopulation` scalar globals | — | **direct** (e.g. `PedDensityMultiplier` 0x694DC0 = 1.0f) |
| `CModelInfo::ms_modelInfoPtrs` @0x92D4C8 | double indirection | **direct array** (`mov eax,[eax*4+0x92D4C8]`) |
| `CTxdStore::ms_pTxdPool` @0x9B6A4C | — | **IS a pointer** (`ReadInt32` → `CPool<TxdDef>*`) |
| `CFileMgr::Seek` | — | **inverted return** |
| `CPlayerPed::GetWantedLevel` 0x599B20 | `CPlayerPed` | it is **`CWanted::GetWantedLevel`** (`mov eax,[ecx+0x20]`, `m_nWantedLevel`@+0x20) → use `ped.Wanted` |
| `CRadar::SetCoordBlip` 0x4C3C80 / `SetShortRangeCoordBlip` 0x4C3C00 / `ShowRadarMarker` 0x4C3100 | `CVector const&` | **`CVector` by VALUE** (12 bytes on the stack: `[esp+8/0xC/0x10]`) |
| `CFont::SetColor/SetBackgroundColor/SetDropColor` | `CRGBA` by value | **`CRGBA` by pointer** (`mov dl,[ebx]`) → `ref CRGBA` |
| `CFont::GetStringWidth` 0x550650 | — | the 2nd parameter is **`sentence`**: with **`false` it stops at the first space** (measures only the first word). To measure the whole string you have to pass **`true`** |
| `CWeaponModelInfo::Init` | — | hides `CSimpleModelInfo::Init` (different addresses) → declare `new` |
| `CIniFile::LoadIniFile` | `0x56D070` | the body delegates to **0x627FE0** |
| `CPlayerPed::GetWantedLevel`/`SetWantedLevel` | — | see above: read/write via `CWanted` |
| `CVehicle` (creation) | — | use the factory **`CVehicle.Create`** according to `eVehicleType` (jump table `0x6DB7C4`); create the correct subtype (`CAutomobile/CBike/CBoat/CHeli/CPlane/CTrain`) or **silent AV** |
| `CCutsceneMgr` / `CCutsceneObject` | — | globals and offsets confirmed (see [`cobertura-vc.md`](cobertura-vc.md), Block 11) |
| `CPointLights`, `CBulletInfo`, `CShotInfo` | structs with `bool` | validate by **raw native offsets**, not `Marshal.SizeOf` |
| `CCheat`, `CExplosion`, `CPauseMenu`, `CCollision` | — | **they do not exist** (or are empty) in plugin-sdk VC → **not** implemented |
| `CGarage` | empty class | no ground truth → not implemented |
| `C3dMarkers` | — | 3D markers are **one-shot per frame**: `C3dMarkers::Render` 0x570BA0 draws each marker with `m_bIsUsed` and immediately afterwards does `mov byte [ebp+0x52],0` (0x570C4C) and `inc NumActiveMarkers`. The game (scripts) **calls `PlaceMarkerSet`/`PlaceMarker` again every frame** while it wants to show it → a single `PlaceMarker` is only seen for 1 frame. |


> Add every new *gotcha* you discover here. This is the central log.

---

## 6. In-session verification (mandatory before closing a block)

**Rule 12:** before considering a block closed, define **in advance** the session case that
exercises the new path **end to end** and run it.

| Block / Phase | How it is tested in `gta-vc.exe` |
|---|---|
| Phase B (events) / C (input) | `PhaseATest.cs` (85/85), outside a session + keys |
| Phase E Block 1 | key **F9** (timer/camera/player/weapon/object) |
| Block 2 | key **F10** (stats/types/population) |
| Block 3 | key **F11** (modelinfo/txd/renderer) |
| Block 4 | key **F12** (collisions/paths/radar/zones) |
| Block 5 | key **F4** at the beginning; then `CFont` on-screen |
| Blocks 6–12 | they are consolidated in **F8** (internal test harness) — the previous block's test is replaced |
| D3D8 overlay | **Insert** (toggle drawing) / **Delete** (state) |

**Keys of the "per-phase" checklist:**
* If the block adds a class hierarchy → create/use **one instance of EACH subtype**
  (not just the most common one). *(That is how the bike crash escaped: it was only tested with cars.)*
* If it adds events → **fire every** new event.
* Start with **reads**; put every `call` behind a **pointer check**.

**In-game test queue in `mimenu`.** The checks a phase still owes live in `mimenu`'s **Tests** tab: a
single button runs the queue, with **10 s between tests** and HUD messages that say what to do and
how much time is left. Before every test the queue calls `Population.Reset()`, so no check depends
on how populated the save happens to be; the checks that need entities create their own. The
empty-city test after a mission raises the `MissionStart`/`MissionEnd` pair through the mission flag
(this install's `main.scm` has no mission table, and launching a missing mission restarts the
script), then restores it: no real mission and no player action are needed. A passed test is
recorded in `%APPDATA%\GTABridge\mimenu-tests.txt` and disappears from the queue; delete that file
to run it again. The file carries a version header (`# mimenu tests v2`): bump it when a test
changes so old PASS lines are not reused. The log leaves `mimenu test <id>: PASS/FAIL/SKIP ...` and
those lines are the evidence to cite. The button stays in the tab even when nothing is pending.

The full contract for writing a test (base class, registration in `CreateTests()`, queue,
persistence, timeouts and cleanup) is in [`pruebas-mimenu.md`](pruebas-mimenu.md).

---

## 7. How to reproduce / check discrepancies (typical flow)

1. Open the class's `.h`/`.cpp` in plugin-sdk and note the size, offsets and addresses.
2. Compare with our wrapper (`GTABridge\ViceCity\CXxx.cs`).
3. **Validate against the binary**:
   ```powershell
   # real size: look at operator new / imul ...,stride / copy loops
   # field offset: look for the instruction that touches it
   DumpVa 0xADDR 0x60
   ```
4. If they differ, **fix the wrapper** and **document the gotcha** in
   [`cobertura-vc.md`](cobertura-vc.md) (corresponding block) and in the table in §5 of this
   document.
5. Compile and **deploy**:
   ```powershell
   dotnet build GTABridge.Managed.slnf -t:Deploy
   ```
   > The `csproj` are **SDK-style**: you do not have to register the `.cs` by hand. The deploy
   > destination is `GTABRIDGE_GAME_FOLDER` / `local.props` (see `docs/build.md`).
6. **Test in a session** (rule 12) before marking the block as done.

---

## 8. Coverage status (VC)

### Implemented and validated in a session
Phases **A/B/C/D**, **I** (D3D8 overlay) and **Phase E Blocks 1–18** (see
[`cobertura-vc.md`](cobertura-vc.md) for the address tables per block). Everything was validated
with the **F8** key in the internal test harness.

* **Block 13:** `C3dMarker`/`C3dMarkers`, `CBulletTrace`/`CBulletTraces`, `CMotionBlurStreaks`/
  `CRegisteredMotionBlurStreak`, `CShinyTexts`/`CRegisteredShinyText`, `CWeaponEffects`,
  `CWaterCannon`/`CWaterCannons`, `CStinger`, `CClouds`, `CTimeCycle`.
* **Block 14:** `CPedAttractor` + `CPedAttractorManager` + subclasses (`CPedAtmAttractor`,
  `CPedIceCreamVanAttractor`, `CPedPizzaAttractor`, `CPedSeatAttractor`, `CPedShelterAttractor`,
  `CPedStopAttractor`), `CPedIK` (+ `LimbOrientation`/`LimbMovementInfo`).
* **Block 15:** `CBuilding`, `CDummy`, `CDummyObject`, `CCopPed` (+ `eCopType`), `CEmergencyPed`,
  `CPlayerSkin` (+ `CPlayerSkinData`), `CGameLogic`, `CRubbish` (+ `COneSheet`), `CEscalators`,
  `CCrane`, `CCranes`, `CStoredCollPoly`.
* **Block 16:** `CSector`, `CRouteNode`, `COcclusion`/`COccluder`/`CActiveOccluder`/`ActiveOccluderLine`,
  `CTreadable`, `cBuoyancy`, `CWindModifiers`/`CWindModifier`, `CLink<T>`/`CLinkList<T>`, `CProjectile`.
* **Block 17:** `CControllerConfigManager` (+ `e_ControllerAction`/`eControllerType`/`CControllerKey`/
  `CControllerAction`), `CMouseControllerState`, `CMousePointerStateHelper`, `CRestart`, `CReplay`,
  `CMovie`, `CPhone`/`CPhoneInfo`, `COnscreenTimer`/`COnscreenTimerEntry`/`COnscreenCounterEntry`,
  `CCurrentVehicle`, `CUserDisplay`, `CDarkel`, `CSceneEdit`, `cSampleManager`/`tSample`.
* **Block 18:** `CParticle` (+ `tParticleType`), `tParticleSystemData` (+ `eParticleSystemDataFlags`),
  `cParticleSystemMgr`, `CDraw`, `CShadowCamera`, `CCutsceneShadow` (+ `eShadowCameraType`/`RwSphere`),
  `CBrightLights`/`CBrightLight`, `CPager`, `NodeName`, `Common`, `tCamPathSplines`, `tQueuedMode`,
  `RwObjectNameIdAssocation` (+ `DRAW_FADE_STATE`).

### Implemented, pending validation in a session
* (none — the 18 blocks of Phase E are validated in a session)

### Intentionally **not** implemented (there is no ground truth in plugin-sdk VC)
`CCheat`, `CExplosion`, `CPauseMenu`, `CCollision`, `CGarage` (empty).
`common.cpp GetD3DDevice` (0x662EF0, obsolete for 1.0 EN — use `D3D8Overlay`).

### Pending (plugin-sdk VC headers **still without a wrapper**)
**None.** With Block 18 the 199 `.h` headers of `plugin_vc\game_vc\` are covered (except those
listed as "intentionally not implemented" and `CGarage`, which is empty).

> **Note:** `CRect` and `CFontDetails` already exist (in `Base\CRect.cs` and inside `CFont.cs`);
> `cDMAudio`/`cAudioManager`/`cAudioScriptObject` are in `cAudio.cs`;
> `CAnimBlendAssociation`/`CAnimBlock`/`CFireManager` in `CAnimManager.cs`/`CFire.cs`.

### Next step
* **III and SA**: frozen until further notice (see [`../PLAN.md`](../PLAN.md)).


---

## 9. Verification template (copy/paste per class)

```
### CXxx  (file: GTABridge/ViceCity/CXxx.cs)
- [ ] Size:       plugin-sdk VALIDATE_SIZE = 0x___   |  our _Size = 0x___   |  binary = 0x___
- [ ] Fields:     offsets compared (VALIDATE_OFFSET ↔ constants)   ✔/✘
- [ ] Methods:    addresses compared with plugin-sdk .cpp          ✔/✘
- [ ] Call:       thiscall / cdecl / stdcall  (does it match?)     ✔/✘
- [ ] Struct ABI: CRGBA/CVector/CRect by ref/value                 ✔/✘
- [ ] bool return:[MarshalAs(U1)] in all delegates                 ✔/✘
- [ ] Strings:    rule 10 if the game keeps the pointer            n/a / ✔
- [ ] Globals:    direct array vs double indirection               ✔/✘
- [ ] GOTCHAS:    none / (documented in §5)
- [ ] SESSION:    tested with key ___  (end-to-end case: ___)
```

---

## 10. Internal links

* [`arquitectura.md`](arquitectura.md) — map, boot flow and phase status.
* [`cobertura-vc.md`](cobertura-vc.md) — address and offset tables per block.
* [`gotchas.md`](gotchas.md) — the 14 hard rules and the confirmed traps.
* [`../PLAN.md`](../PLAN.md) — what is done and what comes next (phases 1–5).
* `docs/D3D8Overlay.md` — what the D3D8 overlay did, why it was disabled and how to re-enable it.
* `GTABridge/Base/GameInfo.cs`, `GTABridge/Base/offsets.json` — build detection and per-symbol
  offset table (Phase A).
