# Verificación de fidelidad respecto a *plugin-sdk* (GTA Vice City)

> **Para qué sirve este documento.**
> Esta guía describe **cómo comprobar, clase por clase y función por función, que lo que
> implementa GTABridge coincide con lo que el juego hace de verdad** — y no sólo con lo
> que *dice* plugin-sdk.
>
> Es un hecho comprobado durante el desarrollo: **plugin-sdk VC contiene errores**
> (tamaños, offsets y ABIs incorrectos). Por eso el flujo de verificación es siempre
> **plugin-sdk → binario (`gta-vc.exe`) → partida**. Este documento recoge el método, los
> *gotchas* ya encontrados y la lista de lo que queda por hacer.

---

## 0. Reglas de oro

1. **Ground truth = `gta-vc.exe` 1.0 EN.** plugin-sdk es el punto de partida (nombres de
   clase, campos y direcciones), **nunca la palabra final**.
2. **"Compila" ≠ "funciona".** Una clase no se da por cerrada hasta **probarla en partida**
   (regla dura 12 de [`gotchas.md`](gotchas.md)). El smoke test es condición **necesaria, no
   suficiente**.
3. **Una violación de acceso nativa (AV, `0xC0000005`) no la captura `try/catch`** en .NET 4
   (es una *corrupted state exception*). Nunca "pruebes a ver si peta" una función que pueda
   desreferenciar un puntero nulo: **comprueba los punteros antes de llamarla** (regla 13).
4. **Nunca llames a la dirección que acabas de enganchar** dentro del handler (regla 1).
5. Todo `delegate` nativo que **devuelva `bool`** lleva `[return: MarshalAs(UnmanagedType.U1)]`
   (regla 14). El compilador de C++ sólo pone `AL`; si no se marca, EAX[31:8] basura lo
   convierte en `true` casi siempre.

---

## 1. Herramientas y rutas

| Recurso | Ruta |
|---|---|
| **plugin-sdk (VC) — ground truth inicial** | `<ruta a plugin-sdk>\plugin-sdk\plugin_vc\game_vc\` (`.h`, `.cpp`, `meta/`) |
| **Binario del juego** | `C:\Program Files (x86)\Grand Theft Auto Vice City\gta-vc.exe` |
| **Desensamblado completo** | `<dump de gta-vc.exe>.disasm` (dumpbin; **ojo: se desincroniza**, ver §3) |
| **Nuestro SDK** | `GTABridge\ViceCity\*.cs` + `GTABridge\Generated\ViceCity\*.cs` |
| **Build** | `MSBuild.exe` + `TargetFrameworkRootPath` (ver §7) |

### Identidad del binario

`gta-vc.exe` **1.0 EN** = tamaño `3.088.896` bytes y PE CheckSum `0x2F4042`.
`GameInfo` (Fase A) lo comprueba por el nombre del exe + sonda de bytes del **fichero**.

---

## 2. Anatomía del binario: cómo convertir dirección → bytes

Todas las direcciones del SDK/plugin-sdk son **VA con image base `0x400000`**. El exe **no**
es plano: hay que usar la tabla de secciones para pasar de VA a offset de fichero.

Tabla de secciones de `gta-vc.exe` 1.0 EN (VA = RVA + `0x400000`):

| Sección | RVA | VSize | RawPtr |
|---|---|---|---|
| `.text` | `0x00001000` | `0x0027D000` | `0x00000C00` |
| `.rdata` | `0x0027E000` | `0x00003000` | `0x0027DA00` |
| `.data` | `0x00283000` | `0x0005D000` | `0x00280A00` |
| `.bss` | `0x002F7000` | `0x00319BA1` | `0x00000000` (sin datos en fichero) |
| … | … | … | … |

> ⚠️ El atajo `offset = VA − 0x400000 − 0x400` **sólo vale para `.text`** (porque
> `RawPtr − VA = 0xC00 − 0x1000 = −0x400`). Para `.rdata`/`.data` **hay que usar la tabla**.
> (Un fallo aquí fue lo que hizo leer basura al buscar constantes de coma flotante.)

### Script para leer bytes/constantes con el mapeo correcto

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
# volcar N bytes de una VA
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

## 3. El desensamblado (`vc_full.disasm`) — úsalo con cuidado

* Está hecho con `dumpbin /disasm`. **Se desincroniza** en *jump tables* y en zonas de datos
  embebidas: verás instrucciones imposibles.
* **Regla:** si no encuentras la etiqueta de una función, **lee los bytes crudos** con el
  script de §2 y decodifícalos a mano. Un `mov eax,[ecx+0x20]; ret` es más fiable que
  cualquier etiqueta.
* Para funciones con prologue (`push ebp; mov ebp,esp` o `sub esp,NN`) puedes localizarlas
  por su firma de bytes.

---

## 4. Método de verificación por clase (checklist)

Para **cada** clase del wrapper, comprueba en este orden:

### A. Tamaño
- plugin-sdk declara `VALIDATE_SIZE(CXxx, 0xNN)` en el `.h`.
- El wrapper declara `public const uint _Size = 0xNN;`.
- **Deben coincidir.** Si no, sospecha de plugin-sdk (ver GOTCHAS) y confírmalo con el binario
  (p. ej. `operator new`, `imul ...,stride`, bucles de copia).
- Para structs con `bool` **no** uses `Marshal.SizeOf` para validar (marshalling a 4 bytes):
  escribe/lee **offsets nativos crudos** con `Memory.ReadInt32/ReadFloat(base+off)`.

### B. Offsets de campos
- plugin-sdk: `VALIDATE_OFFSET(CXxx, m_campo, 0xNN)`.
- Wrapper: `private const int m_campoOffset = 0xNN;` o comentario `// campo at offset 0xNN`.
- Confirma con `dumpbin`/bytes que el binario accede a ese offset.

### C. Direcciones de métodos
- plugin-sdk: el `.cpp` tiene `// Converted from cdecl/thiscall ... CXxx::fn(...) 0xADDR`.
- Wrapper: `Memory.CallFunction<_Delegate>(0xADDR)`.
- **Comprueba** que `0xADDR` corresponde de verdad a esa función (mira el prologue y las
  referencias a los campos de la clase).

### D. Convención de llamada y firma
- `thiscall` → primer parámetro `IntPtr _this` (ECX). `cdecl` → sin `this`. `__stdcall` (COM,
  p. ej. D3D8) → `this` es el **primer argumento de pila**.
- Verifica el número y tipo de argumentos contra el prologue (`push`/`mov` desde `[esp+N]`).

### E. ABI de structs (muy común que plugin-sdk mienta)
- **`CRGBA const&`** en plugin-sdk → en nuestro wrapper se suele pasar **por puntero**
  (`ref CRGBA`) porque el binario hace `mov dl,[ebx]`. Confírmalo con el desensamblado.
- **`CVector const&`** → **NO siempre es por referencia**: hay funciones que lo pasan
  **por valor** (12 bytes en la pila). Ver GOTCHAS (`CRadar`).
- `CRect` → `{Left, Bottom, Right, Top}` (ojo al orden del ctor `(left, top, right, bottom)`).

### F. Retorno `bool`
- Debe llevar `[return: MarshalAs(UnmanagedType.U1)]` (regla 14).

### G. Strings (regla 10)
- Si la función del juego **guarda el puntero** al texto y lo lee después (p. ej. al renderizar),
  **no** le pases un `string` de .NET (el marshaler libera el buffer temporal → puntero
  colgante → cuelgue). Pasa un **buffer nativo persistente** (`Memory.Allocate` /
  `Marshal.AllocHGlobal`) y declara el delegado con `IntPtr`.
- Caso confirmado: `CMessages::AddBigMessage` 0x584050 (`mov [edx+861010h], ebx`).
- Codificación: `CFont::PrintString`/`GetStringWidth` reciben **UTF-16** (`ushort*`/`wchar_t*`)
  → el delegado usa `[MarshalAs(UnmanagedType.LPWStr)] string`.

### H. Arrays globales
- plugin-sdk a veces los declara como `T* (&arr)[N] = *(T*(*)[N])*(int*)0xADDR` (**doble**
  indirección). **Compruébalo**: muchos son **indexación directa** (`mov eax,[eax*4+ADDR]`).
  Ver GOTCHAS.

### I. Virtuales
- Se llaman con `Memory.CallVirtualFunction(ptr, vtableOffset)` contando desde el **índice 1**
  (el 0 es el destructor). Confirma el orden contra los `.cpp`.

---

## 5. GOTCHAS conocidos (plugin-sdk VC miente)

| Clase / función | Lo que dice plugin-sdk | La **verdad** (verificada en el binario) |
|---|---|---|
| `CColSphere` | `VALIDATE_SIZE 0x10` | **0x14** (`material`@0x10, `flags`@0x11; `Set` 0x4173A0 escribe ahí; stride de copia 0x14) |
| `CColBox` | `VALIDATE_SIZE 0x18` | **0x1C** (`material`@0x18, `flags`@0x19; `Set` 0x4108D0; stride 0x1C) |
| `CColModel::m_boundSphere` | `CColSphere` | **`CSphere`** (0x10) |
| `CZone` | 0x20 con límites `short` | **0x38** con límites `float` (0x8..0x1C); ver `LoadOneZone` 0x4DBB80 |
| `CTheZones::ZoneInfoArray` @0x7FA370 | `CZone[]` | **`CZoneInfo[]`** (stride **0x44**); `GetZoneInfo` 0x4DCEA0 devuelve `CZoneInfo*` |
| `CZone::GetTranslatedName` | método de `CZone` | **no usa `this`** (usa la global 0x94B220) → no es método |
| `CStreamingInfo` | offsets desplazados | `m_nLoadState` **0x8**, `m_nFlags` **0x9**, `m_nModelIndex` **0xA**, `m_nCdPosn` **0xC**, `m_nCdSize` **0x10**, size **0x14** |
| `StreamingFlags` | valores | `GAME_REQUIRED`=0x2, `MISSION_REQUIRED`=0x4, `KEEP_IN_MEMORY`=0x8, `PRIORITY_REQUEST`=0x10, `SCM_COMMAND_FLAG`=0x16 |
| `CPedStats::ms_apPedStats[40]` @0x938828 | doble indirección | **indexación directa** (`mov [ecx*4+0x938828]`) |
| `CPedType::ms_apPedType[23]` @0xA0DA64 | doble indirección | **indexación directa** |
| `CPopulation` globales escalares | — | **directas** (p.ej. `PedDensityMultiplier` 0x694DC0 = 1.0f) |
| `CModelInfo::ms_modelInfoPtrs` @0x92D4C8 | doble indirección | **array directo** (`mov eax,[eax*4+0x92D4C8]`) |
| `CTxdStore::ms_pTxdPool` @0x9B6A4C | — | **SÍ es puntero** (`ReadInt32` → `CPool<TxdDef>*`) |
| `CFileMgr::Seek` | — | **retorno invertido** |
| `CPlayerPed::GetWantedLevel` 0x599B20 | `CPlayerPed` | es **`CWanted::GetWantedLevel`** (`mov eax,[ecx+0x20]`, `m_nWantedLevel`@+0x20) → usar `ped.Wanted` |
| `CRadar::SetCoordBlip` 0x4C3C80 / `SetShortRangeCoordBlip` 0x4C3C00 / `ShowRadarMarker` 0x4C3100 | `CVector const&` | **`CVector` por VALOR** (12 bytes en pila: `[esp+8/0xC/0x10]`) |
| `CFont::SetColor/SetBackgroundColor/SetDropColor` | `CRGBA` por valor | **`CRGBA` por puntero** (`mov dl,[ebx]`) → `ref CRGBA` |
| `CFont::GetStringWidth` 0x550650 | — | el 2º parámetro es **`sentence`**: con **`false` se detiene en el primer espacio** (mide sólo la primera palabra). Para medir la cadena completa hay que pasar **`true`** |
| `CWeaponModelInfo::Init` | — | oculta `CSimpleModelInfo::Init` (direcciones distintas) → declarar `new` |
| `CIniFile::LoadIniFile` | `0x56D070` | el cuerpo delega en **0x627FE0** |
| `CPlayerPed::GetWantedLevel`/`SetWantedLevel` | — | ver arriba: leer/escribir vía `CWanted` |
| `CVehicle` (creación) | — | usar la fábrica **`CVehicle.Create`** según `eVehicleType` (jump table `0x6DB7C4`); crear el subtipo correcto (`CAutomobile/CBike/CBoat/CHeli/CPlane/CTrain`) o **AV silenciosa** |
| `CCutsceneMgr` / `CCutsceneObject` | — | globales y offsets confirmados (ver [`cobertura-vc.md`](cobertura-vc.md), Bloque 11) |
| `CPointLights`, `CBulletInfo`, `CShotInfo` | structs con `bool` | validar por **offsets nativos crudos**, no `Marshal.SizeOf` |
| `CCheat`, `CExplosion`, `CPauseMenu`, `CCollision` | — | **no existen** (o vacíos) en plugin-sdk VC → **no** se implementan |
| `CGarage` | clase vacía | sin ground truth → no se implementa |
| `C3dMarkers` | — | los marcadores 3D son **one-shot por frame**: `C3dMarkers::Render` 0x570BA0 dibuja cada marcador con `m_bIsUsed` y acto seguido hace `mov byte [ebp+0x52],0` (0x570C4C) y `inc NumActiveMarkers`. El juego (scripts) **vuelve a llamar** a `PlaceMarkerSet`/`PlaceMarker` **cada frame** mientras quiere mostrarlo → un único `PlaceMarker` sólo se ve 1 frame. |


> Añade aquí cada nuevo *gotcha* que descubras. Este es el registro central.

---

## 6. Verificación en partida (obligatoria antes de cerrar un bloque)

**Regla 12:** antes de dar por cerrado un bloque, define **de antemano** el caso de partida que
ejerza la ruta nueva **de punta a punta** y ejecútalo.

| Bloque / Fase | Cómo se prueba en `gta-vc.exe` |
|---|---|
| Fase B (eventos) / C (input) | `PhaseATest.cs` (85/85), fuera de partida + teclas |
| Fase E Bloque 1 | tecla **F9** (timer/cámara/jugador/arma/objeto) |
| Bloque 2 | tecla **F10** (stats/tipos/población) |
| Bloque 3 | tecla **F11** (modelinfo/txd/renderer) |
| Bloque 4 | tecla **F12** (colisiones/paths/radar/zonas) |
| Bloque 5 | tecla **F4** al principio; luego `CFont` on-screen |
| Bloques 6–12 | se consolidan en **F8** (arnés interno de pruebas) — se sustituye el test del bloque anterior |
| Overlay D3D8 | **Insert** (toggle dibujo) / **Delete** (estado) |

**Claves del checklist "por fase":**
* Si el bloque añade jerarquía de clases → crear/usar **un ejemplar de CADA subtipo**
  (no sólo el más común). *(Así se escapó el crash de las motos: sólo se probó con coches.)*
* Si añade eventos → **disparar cada evento** nuevo.
* Empieza por **lecturas**; pon todo `call` detrás de una **comprobación de puntero**.

**Cola de pruebas en `mimenu`.** Las comprobaciones pendientes de una fase viven en la pestaña
**Tests** de `mimenu`: un solo botón ejecuta la cola, con **10 s entre pruebas** y mensajes en el HUD
que dicen qué hacer y cuánto queda. Antes de cada prueba la cola llama a `Population.Reset()`, así
que ninguna comprobación depende de la población que traiga la partida; las que necesitan entidades
las crean. La prueba de ciudad vacía tras misión levanta el par `MissionStart`/`MissionEnd` a través
del flag de misión (el `main.scm` de esta instalación no trae tabla de misiones, y lanzar una que no
existe reinicia el script), y después restaura el flag: no necesita una misión real ni que el
jugador haga nada. Al pasar, la prueba se apunta en `%APPDATA%\GTABridge\mimenu-tests.txt` y
desaparece de la cola; borra ese archivo para repetirla. El archivo lleva una cabecera de versión
(`# mimenu tests v2`): súbela al cambiar una prueba para que no se reutilicen PASS antiguos. El log
deja `mimenu test <id>: PASS/FAIL/SKIP ...` y esas líneas son la evidencia que se cita. El botón
permanece en la pestaña aunque no queden pruebas.

El contrato completo para escribir una prueba (clase base, registro en `CreateTests()`, cola,
persistencia, timeouts y limpieza) está en [`pruebas-mimenu.md`](pruebas-mimenu.md).

---

## 7. Cómo reproducir / comprobar discrepancias (flujo típico)

1. Abre el `.h`/`.cpp` de la clase en plugin-sdk y anota tamaño, offsets y direcciones.
2. Compara con nuestro wrapper (`GTABridge\ViceCity\CXxx.cs`).
3. **Valida contra el binario**:
   ```powershell
   # tamaño real: mira operator new / imul ...,stride / bucles de copia
   # offset de campo: busca la instrucción que lo toca
   DumpVa 0xADDR 0x60
   ```
4. Si discrepan, **corrige el wrapper** y **documenta el gotcha** en
   [`cobertura-vc.md`](cobertura-vc.md) (bloque correspondiente) y en la tabla de §5 de este
   documento.
5. Compila y **despliega**:
   ```powershell
   dotnet build GTABridge.Managed.slnf -t:Deploy
   ```
   > Los `csproj` son **SDK-style**: no hay que registrar los `.cs` a mano. El destino del
   > despliegue es `GTABRIDGE_GAME_FOLDER` / `local.props` (ver `docs/build.md`).
6. **Prueba en partida** (regla 12) antes de marcar el bloque como hecho.

---

## 8. Estado de la cobertura (VC)

### Implementado y validado en partida
Fases **A/B/C/D**, **I** (overlay D3D8) y **Fase E Bloques 1–18** (ver
[`cobertura-vc.md`](cobertura-vc.md) para las tablas de direcciones por bloque). Todo se validó con
la tecla **F8** en el arnés interno de pruebas.

* **Bloque 13:** `C3dMarker`/`C3dMarkers`, `CBulletTrace`/`CBulletTraces`, `CMotionBlurStreaks`/
  `CRegisteredMotionBlurStreak`, `CShinyTexts`/`CRegisteredShinyText`, `CWeaponEffects`,
  `CWaterCannon`/`CWaterCannons`, `CStinger`, `CClouds`, `CTimeCycle`.
* **Bloque 14:** `CPedAttractor` + `CPedAttractorManager` + subclases (`CPedAtmAttractor`,
  `CPedIceCreamVanAttractor`, `CPedPizzaAttractor`, `CPedSeatAttractor`, `CPedShelterAttractor`,
  `CPedStopAttractor`), `CPedIK` (+ `LimbOrientation`/`LimbMovementInfo`).
* **Bloque 15:** `CBuilding`, `CDummy`, `CDummyObject`, `CCopPed` (+ `eCopType`), `CEmergencyPed`,
  `CPlayerSkin` (+ `CPlayerSkinData`), `CGameLogic`, `CRubbish` (+ `COneSheet`), `CEscalators`,
  `CCrane`, `CCranes`, `CStoredCollPoly`.
* **Bloque 16:** `CSector`, `CRouteNode`, `COcclusion`/`COccluder`/`CActiveOccluder`/`ActiveOccluderLine`,
  `CTreadable`, `cBuoyancy`, `CWindModifiers`/`CWindModifier`, `CLink<T>`/`CLinkList<T>`, `CProjectile`.
* **Bloque 17:** `CControllerConfigManager` (+ `e_ControllerAction`/`eControllerType`/`CControllerKey`/
  `CControllerAction`), `CMouseControllerState`, `CMousePointerStateHelper`, `CRestart`, `CReplay`,
  `CMovie`, `CPhone`/`CPhoneInfo`, `COnscreenTimer`/`COnscreenTimerEntry`/`COnscreenCounterEntry`,
  `CCurrentVehicle`, `CUserDisplay`, `CDarkel`, `CSceneEdit`, `cSampleManager`/`tSample`.
* **Bloque 18:** `CParticle` (+ `tParticleType`), `tParticleSystemData` (+ `eParticleSystemDataFlags`),
  `cParticleSystemMgr`, `CDraw`, `CShadowCamera`, `CCutsceneShadow` (+ `eShadowCameraType`/`RwSphere`),
  `CBrightLights`/`CBrightLight`, `CPager`, `NodeName`, `Common`, `tCamPathSplines`, `tQueuedMode`,
  `RwObjectNameIdAssocation` (+ `DRAW_FADE_STATE`).

### Implementado, pendiente de validar en partida
* (ninguno — los 18 bloques de la Fase E están validados en partida)

### Intencionadamente **no** implementado (no hay ground truth en plugin-sdk VC)
`CCheat`, `CExplosion`, `CPauseMenu`, `CCollision`, `CGarage` (vacía).
`common.cpp GetD3DDevice` (0x662EF0, obsoleto para 1.0 EN — usar `D3D8Overlay`).

### Pendiente (headers de plugin-sdk VC **sin wrapper** todavía)
**Ninguno.** Con el Bloque 18 quedan cubiertos los 199 headers `.h` de `plugin_vc\game_vc\` (salvo
los listados como "intencionadamente no implementado" y `CGarage`, que está vacía).

> **Nota:** `CRect` y `CFontDetails` ya existen (en `Base\CRect.cs` y dentro de `CFont.cs`);
> `cDMAudio`/`cAudioManager`/`cAudioScriptObject` están en `cAudio.cs`;
> `CAnimBlendAssociation`/`CAnimBlock`/`CFireManager` en `CAnimManager.cs`/`CFire.cs`.

### Siguiente paso
* **III y SA**: congelados hasta nuevo aviso (ver [`../PLAN.md`](../PLAN.md)).


---

## 9. Plantilla de verificación (copia/pega por clase)

```
### CXxx  (fichero: GTABridge/ViceCity/CXxx.cs)
- [ ] Tamaño:      plugin-sdk VALIDATE_SIZE = 0x___   |  nuestra _Size = 0x___   |  binario = 0x___
- [ ] Campos:      offsets comparados (VALIDATE_OFFSET ↔ constantes)   ✔/✘
- [ ] Métodos:     direcciones comparadas con plugin-sdk .cpp          ✔/✘
- [ ] Llamada:     thiscall / cdecl / stdcall  (¿coincide?)           ✔/✘
- [ ] ABI structs: CRGBA/CVector/CRect por ref/valor                  ✔/✘
- [ ] Retorno bool:[MarshalAs(U1)] en todos los delegates             ✔/✘
- [ ] Strings:     regla 10 si el juego guarda el puntero              n/a / ✔
- [ ] Globales:    array directo vs doble indirección                 ✔/✘
- [ ] GOTCHAS:     ninguno / (documentado en §5)
- [ ] PARTIDA:     probado con tecla ___  (caso de punta a punta: ___)
```

---

## 10. Enlaces internos

* [`arquitectura.md`](arquitectura.md) — mapa, flujo de arranque y estado de las fases.
* [`cobertura-vc.md`](cobertura-vc.md) — tablas de direcciones y offsets por bloque.
* [`gotchas.md`](gotchas.md) — las 14 reglas duras y las trampas confirmadas.
* [`../PLAN.md`](../PLAN.md) — qué está hecho y qué sigue (fases 1–5).
* `docs/D3D8Overlay.md` — qué hacía el overlay D3D8, por qué se desactivó y cómo reactivarlo.
* `GTABridge/Base/GameInfo.cs`, `GTABridge/Base/offsets.json` — detección de build y tabla de
  offsets por símbolo (Fase A).
