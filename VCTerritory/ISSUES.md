# VCTerritory — estado y bugs pendientes

Mod de ejemplo **`VCTerritory.net.dll`** (`VCTerritory/VCTerritory.cs`): territorios de pandillas
estilo GTA:San Andreas en Vice City — una zona del mapa sale **de color morado en el radar y en el
mapa**, con borde luminoso en el mundo y mecánica de captura.

> Referencia de que es posible: **VCMP** dibuja gang zones en VC (ver el vídeo
> https://www.youtube.com/watch?v=QaySibvD4cI). Nuestro enfoque es un **overlay gestionado**
> (no toca el motor), así que hay que reproducir a mano el transform del radar.

**Teclas**: `F9` overlay on/off · `F10` cuadrado 180×180 en el jugador · `F11` zona real del juego
(`CTheZones`). Entrar en un territorio enemigo y quedarse dentro 12 s lo captura (pasa a cian, +$3000,
explosión, partículas, coche de tu banda).

---

## ✅ Lo que YA funciona (validado en partida)

- **El overlay se dibuja** (vía `GameEvents.DrawHud` → encima del HUD). Se ve la zona morada **en el radar**.
- **Captura**: barra `CAPTURANDO %`, `TERRITORIO CAPTURADO`, +$3000, explosión, partículas y coche
  (`sentinel`, se ve en el log `coche 'sentinel' (#135) @0x...`).
- **Sin crashes**: todas las lecturas de punteros van validadas (`IsReadable`/`VirtualQuery`) y el
  `Tick` sólo auto-coloca cuando `CPlayerInfo.Player1.IsPlaying`.
- **Nombre de zona real** (`STREETS`) vía `CTheZones.FindInformationZoneForPosition`.

---

## 🐞 BUG 1 — El radar: centro y escala X MAL (desplazamiento + deformación)

### Síntoma
- La zona sale **desplazada** en el radar y **se mueve/desfasa al girar la cámara**
  ("desde unos ángulos tapa el centro comercial y desde otros no").
- No respeta la **forma redonda** del radar.

### Evidencia (calibración en verde, build del commit `d3af7c5`→siguiente)
En la captura del radar: **la cruz verde (centro calculado) sale a la DERECHA del radar**, fuera del
círculo rosa, y **la elipse verde (rx × ry) es mucho más ANCHA que el radar**, aunque su **alto
coincide** con el radio del radar.

### Log (1366×715)
```
[VCTerritory] RADAR: screen=1366x715 centro=(152,591) rx=100,3 ry=60,6
              origen=(83,-850) rango=180 sin/cos=(0,026,1,000) centroRadar=(0,000,0,000)
```
- `origen=(83,-850)` = **posición del jugador** → el radar SÍ está centrado en el jugador.
- `rango=180` = `CRadar::m_radarRange`.
- `centroRadar=(0,0)` = el centro del territorio cae en radar-space (0,0) → **el transform de
  mundo→radar es correcto** (el territorio está centrado). El problema es **radar→pantalla**.
- **`rx=100,3` vs `ry=60,6`**: el transform mapea radar-space `[-1,1]` a un rect de **200×121 px**
  (escala x/y **1,66× distinta**). Con escala no uniforme + rotación el cuadrado **no puede** quedarse
  quieto ni salir redondo.

### Análisis
El transform que estoy usando es la **reimplementación de plugin-sdk** de
`CRadar::TransformRadarPointToScreenSpace` (leído de `.rdata` 0x68FD00-0x68FD34). **Parece estar MAL
en la rama X** (o el disco del radar no usa ese transform). Constantes decodificadas (VC 1.0 EN):

| Dir | Valor | |
|---|---|---|
| 0x68FD14 | 0.0015625 | K[2] |
| 0x68FD20 | 0.002234 | K[5] |
| 0x68FD24 | 94.0 | K[6] |
| 0x68FD28 | 0.5 | K[7] |
| 0x68FD2C | 40.0 | K[8] |
| 0x68FD30 | 76.0 | K[9] |
| 0x68FD34 | 116.0 | K[10] |

Rama **radar** (la que uso):
```
w    = screenWidth * 0.0015625 * 94          // 1366 -> 200.6
outX = inX * w * 0.5 + w * 0.5 + 40          // rx = 100.3, centro.x = 140.3
outY = 76*(screenHeight*0.002234)*0.5 + screenHeight - 116*(screenHeight*0.002234)
       - inY * (76*(screenHeight*0.002234))*0.5   // ry = 60.6
```
→ `rx ≠ ry` (100.3 vs 60.6). **El radar es redondo**, así que o el transform está mal, o el disco del
radar NO se dibuja con él (se dibuja con un radio aparte).

`CRadar::CalculateCachedSinCos` (0x4C3D80) confirma que el radar **gira con la cámara**
(`cachedSin/cos` salen de `TheCamera` 0x7E4688). El radar **NO** es north-up.

### Siguiente paso (retomar aquí)
1. **Desensamblar `CRadar::DrawRadarMap` (0x4C17C0) con alineación LIMPIA** (el dump por ventanas
   solapadas despista). Usar `dumpbin /disasm` o un dump de 32 bytes/línea a `0x20`. Leer la rama X
   REAL (usa los floats 0x68FD00/0x68FD04/0x68FD0C y `vec2DRadarOrigin` 0x704734/0x704738).
2. **Encontrar el código que dibuja el disco/ring del radar** (probablemente un `CSprite2d` con
   radio fijo, o `CRadar::CentreSprite` @ 0x9B6E08). De ahí salen el **centro y el radio exactos**
   en píxeles → usar ESOS para el overlay (y olvidarse del transform).
3. Alternativa rápida a probar: usar **`ry`** como radio uniforme (`r = ry`) en vez de la media →
   el alto ya cuadra; si el ancho se queda corto, entonces `rx` debe ser igual a `ry` (disco redondo
   de radio `ry`).
   → **APLICADO en el último commit**: `RadarToScreen` (rama radar) ahora usa la escala vertical
   `R = K[9]*(sh*K[5])*K[7]` **para los dos ejes** (`outX = inX*R + R + K[8]`) → `rx == ry` (círculo,
   sin deformación). **FALTA probar en partida** si el centro (que ahora sale `(R+K[8], R+sh-K[10]*(sh*K[5]))`)
   coincide con el del radar y si el radio cuadra; la cruz/elipse verde de calibración lo dice al momento.
4. La **calibración verde** (cruz + elipse en `DrawRadar`) ya está puesta para iterar rápido; quitarla
   cuando cuadre.

---

## 🐞 BUG 2 — El mapa grande del menú NUNCA dibuja el territorio

### Síntoma
Abriendo el mapa (imagen con `Leyenda del mapa` / `VOLVER` / `estás aquí`) **no aparece** la zona morada.

### Evidencia
- **`[VCTerritory] DrawHud modo=MAPA` NUNCA aparece** (sólo `modo=RADAR`) → durante el mapa del menú
  **`CHud::Draw` no se ejecuta** (o `m_bDrawRadarOrMap` no está a 1 en ese momento).
- **`[VCTerritory] PrintMap OK` NUNCA aparece** → el hook a `CMenuManager::PrintMap` (0x49A5B7) **no
  se dispara**.
- La ruta del mapa es **front-end**, no HUD: `OptionalRainbow`/`CMenuManager::Draw` (0x49DF40,
  llamado desde 0x4A325E/0x4A32AD) → `CMenuManager::PrintMap` (0x49A5B7) que hace
  `mov byte [ebx+0x35], 1` (pone `m_bDrawRadarOrMap=1`) y llama a `CRadar::InitFrontEndMap` (0x4C5B30).
- OJO: `m_fMapZoom` (0x869670) SÓLO se referencia en funciones de `CRadar`
  (0x4C1Axx–0x4C59xx) → el contenido del mapa SÍ lo dibuja `CRadar` (probablemente `DrawRadarMap`),
  pero **desde el front-end**, no desde el HUD.

### Siguiente paso (retomar aquí)
1. Confirmar **quién llama a `CMenuManager::Draw` (0x49DF40)** y en qué hilo/fase; si es por frame
   durante el mapa, **engancharlo** (es `__thiscall`, cuidado con la firma: `Draw(int)`).
2. Si `PrintMap` no se llama con el mapa abierto, buscar el escritor de `m_bDrawRadarOrMap`
   (`mov byte [reg+0x35], 1`) y/o la función real que pinta el mapa del menú.
3. Alternativa robusta: dibujar el overlay del mapa desde el **overlay D3D8** (`D3D8Overlay.EndScene`),
   que corre **cada frame incluso en el menú** — pero está **desactivado** por el mod Windowed Mode
   (`d3d8_overlay.off` / `GTASDK_D3D8_OVERLAY=0`).

---

## 🔩 Direcciones / datos ya recogidos (VC 1.0 EN)

| Qué | Dirección |
|---|---|
| `CRadar::DrawMap` (top-level radar/mapa, llamado desde `CHud::Draw`) | 0x4C5C60 |
| `CRadar::DrawRadarMap` (dibuja radar o mapa según el flag) | 0x4C17C0 |
| `CRadar::CalculateCachedSinCos` | 0x4C3D80 |
| `CRadar::DrawRadarMask` | 0x4C1A20 |
| `CRadar::InitFrontEndMap` | 0x4C5B30 |
| `CMenuManager::PrintMap` (thiscall, sin args) | 0x49A5B7 |
| `CMenuManager::Draw` (thiscall, `Draw(int)`) | 0x49DF40 |
| `CTheZones::FindInformationZoneForPosition` (**devuelve PUNTERO al CZone, no índice**) | 0x4DD160 |
| `CMenuManager` (FrontEndMenuManager): `m_bDrawRadarOrMap` +0x35, `m_fMapZoom` +0x40, `m_fMapBaseX` +0x44, `m_fMapBaseY` +0x48 | 0x869630 |
| `CRadar::vec2DRadarOrigin` / `m_radarRange` / `cachedSin` / `cachedCos` | 0x704734 / 0x974BEC / 0x70483C / 0x704840 |
| `RsGlobal` (screenWidth +0xC, screenHeight +0x10) | 0x9B48D8 |
| `CTimer::FrameCounter` (**se CONGELA al pausar → NO usar como guard**) | 0xA0D898 |

### GOTCHAS confirmados
- **`FindInformationZoneForPosition` devuelve un PUNTERO** al `CZone` (p.ej. `0x862658 = 0x862508+6*0x38`),
  no un índice. Array de info-zones en **0x862508**, stride 0x38.
- **No usar `CTimer::FrameCounter` como guard de "una vez por frame"**: al pausar se congela y
  bloquea el dibujado para siempre (era el bug que impedía el overlay del mapa).
- **Hooks anidados**: enganchar funciones que se llaman **desde dentro de `CHud::Draw`** (que ya
  engancha `GameEvents`) no se disparaban. Usar la infraestructura de `GameEvents` (`DrawHud`) es
  el camino fiable para dibujar.
- Los `delegate bool` nativos → `[return: MarshalAs(UnmanagedType.U1)]`; las AV nativas **no** las
  captura `try/catch` (validar punteros con `VirtualQuery` antes de leer).

---

## Archivos
- `VCTerritory/VCTerritory.cs` — todo el mod.
- `VCTerritory/VCTerritory.csproj` — proyecto (AssemblyName `VCTerritory.net`).
- Despliegue: `GTASDK.NET\GTASDKNET.dll` + `VCTerritory\bin\Debug\VCTerritory.net.dll` →
  `C:\Program Files (x86)\Grand Theft Auto Vice City\GTASDK.NET\` (**con el juego cerrado**).
- Build: ver `AGENTS.md` §2 (`MSBuild` + `TargetFrameworkRootPath` del net48).
