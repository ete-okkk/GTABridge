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
- **BUG 1 CORREGIDO**: radar usa escala uniforme (`rx == ry`), sin deformación ni calibración verde.
- **BUG 2 CORREGIDO**: mapa del menú dibuja el overlay vía hook `CMenuManager::Draw(int)` (0x49DF40).

---

## ✅ BUG 1 — Radar: deformación y calibración verde (RESUELTO)

### Síntoma original
La zona salía **desplazada** y **se movía/desfasaba al girar la cámara** (rx ≠ ry → escala no
uniforme). La elipse verde de calibración era el diagnóstico visual.

### Fix aplicado
`RadarToScreen` (rama radar) usa la escala vertical `R = K[9]*(sh*K[5])*K[7]` **para los dos ejes**:
```csharp
float R = K[9] * (sh * K[5]) * K[7];
outX = inX * R + R + K[8];
outY = R + sh - K[10] * (sh * K[5]) - inY * R;
```
→ `rx == ry` (círculo). La calibración verde (cruz + elipse) **se eliminó** del código.

El recorte en `DrawRadar` usa radio uniforme `r = (rx+ry)*0.5f` (robusto ante drift de float).

Log de confirmación (en partida, una vez):
```
[VCTerritory] RADAR centro=(112,591) r=60.6 origen=(83,-850) rango=180 sin/cos=(0.000,1.000) centroTerr=(0.000,0.000)
```
- `r=60.6` = radio correcto (≈13% de la altura de pantalla = tamaño del radar VC).
- `centroTerr=(0,0)` = el territorio está centrado en radar-space → el transform mundo→radar es correcto.

---

## ✅ BUG 2 — Mapa del menú no dibujaba el overlay (RESUELTO)

### Causa raíz
`CHud::Draw` (donde engancha `GameEvents.DrawHud`) **no se ejecuta** durante el front-end (mapa del
menú, pantallas de pausa). Por tanto `OnDrawHud` nunca veía `m_bDrawRadarOrMap == 1`.

El hook a `CMenuManager::PrintMap` (0x49A5B7) tampoco se disparaba (PrintMap no es el caller
directo del dibujado del mapa).

### Fix aplicado
Se engancha **`CMenuManager::Draw(int)` (0x49DF40)**, que corre **cada frame** durante el front-end.
El handler `OnMenuDraw` llama a `DrawOverlay()` cuando `m_bDrawRadarOrMap == 1`:

```csharp
private static void OnMenuDraw(IntPtr _this, int unk)
{
    _origMenuDraw(_this, unk);
    if (Memory.Read1bBool(FeMenuAddr + OffDrawRadarOrMap))
        DrawOverlay();
}
```

`OnDrawHud` ya solo gestiona el radar in-game (`m_bDrawRadarOrMap == 0`), sin solapamiento.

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
| `CMenuManager::Draw` (thiscall, `Draw(int)`) ← **hook activo** | 0x49DF40 |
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
  el camino fiable para dibujar en el juego; para el front-end hay que enganchar `CMenuManager::Draw`.
- Los `delegate bool` nativos → `[return: MarshalAs(UnmanagedType.U1)]`; las AV nativas **no** las
  captura `try/catch` (validar punteros con `VirtualQuery` antes de leer).
- **`CHud::Draw` no corre en el front-end**: `GameEvents.DrawHud` sólo funciona in-game. Para dibujar
  durante el mapa/pausa usar el hook a `CMenuManager::Draw`.

---

## Archivos
- `VCTerritory/VCTerritory.cs` — todo el mod.
- `VCTerritory/VCTerritory.csproj` — proyecto (AssemblyName `VCTerritory.net`).
- Despliegue: `GTASDKNET.dll` + `VCTerritory\bin\Debug\VCTerritory.net.dll` →
  `C:\Program Files (x86)\Grand Theft Auto Vice City\GTASDK.NET\` (**con el juego cerrado**).
- Build: ver `AGENTS.md` §2 (`MSBuild` + `TargetFrameworkRootPath` del net48).
