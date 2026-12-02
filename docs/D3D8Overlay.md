# Overlay Direct3D 8 (`D3D8Overlay`)

Documento de referencia del overlay D3D8 del SDK: **qué hacía**, **por qué se desactivó por
defecto** y **cómo volver a activarlo**.

> Archivo: `GTASDKNET/ViceCity/D3DOverlay.cs` (clase `GTASDK.ViceCity.D3D8Overlay`).

---

## 1. Qué es y qué hacía

Vice City renderiza con **Direct3D 8** (`gta-vc.exe` importa `Direct3DCreate8` de `d3d8.dll`).
RenderWare guarda el `IDirect3DDevice8*` vivo en la global **`0x7897A8`**.

`D3D8Overlay` enganchaba **tres métodos de la vtable** de ese device para exponer eventos y
utilidades de dibujo a los plugins:

| Slot (vtable) | Método | Evento del SDK | Para qué |
|---|---|---|---|
| 35 | `IDirect3DDevice8::EndScene` | `D3D8Overlay.EndScene` (se lanza **antes** del original) | Dibujar **encima de la escena** del juego (la escena sigue abierta). |
| 15 | `IDirect3DDevice8::Present` | `D3D8Overlay.Present` | Notificación por frame (tras la presentación). |
| 14 | `IDirect3DDevice8::Reset` | `D3D8Overlay.PreReset` / `PostReset` | Cambió el modo de vídeo: liberar/recrear recursos propios. |

Además ofrecía **helpers de dibujo** y utilidades sobre el device del juego:
`SetRenderState`, `SetTexture`, `SetTextureStageState`, `SetVertexShader`, `DrawPrimitiveUP`,
`Clear`, más `SaveState()`/`RestoreState()` (state block `D3DSBT_ALL` para no romper el estado de
RenderWare) y `FillRect(...)` (rectángulo sólido con alpha). También constantes D3D
(`D3DRS_*`, `D3DFVF_*`, `D3DPT_*`, …).

La instalación era **automática**: un hilo propio (`VCPlugin.StartD3DOverlay`) esperaba a que
existiera el device y enganchaba la vtable. Sólo enganchaba si las entradas de la vtable caían
**dentro de `d3d8.dll`** (no puede detourar código aleatorio). Se instalaba **una vez por proceso**,
lanzado desde `VCPlugin.PluginInit()`.

---

## 2. Por qué se desactivó por defecto

Con el **mod "Windowed Mode"** de VC, **redimensionar la ventana** hacía que el juego:

1. **Crasheara** (AV nativa `0xC0000005`) en `gta-vc.exe` `0x65D8F9` — la rutina de **teardown/recreación
   del device D3D8 de RenderWare** (`call [device_vtable+0x38]` = `Reset`, y luego liberar los objetos
   COM globales `0x7897A8`/`0x7897AC`/`0x7897B0`). El fallo nativo afloraba como *Unhandled Exception*
   managed porque pasaba por nuestros hooks.
2. Tras endurecer el manejo de `Reset`, el crash desapareció pero el juego **se congelaba** y el
   render quedaba a escala vieja.

**Causa**: el mod de ventana no tolera que enganchemos `Reset`/`Present`/`EndScene` durante su
recreación del device. Con el overlay **desactivado, el resize funciona bien** (confirmado en partida).

No es un fallo del overlay *per se* (sólo *lee* esas globales), sino una incompatibilidad de
coexistencia con ese mod concreto.

### Mitigaciones que quedaron en el código

- El **state block `D3DSBT_ALL`** se **libera antes** de `Reset` y se **recrea de forma perezosa**
  (sólo al dibujar, en `SaveState()`), de modo que **no se hace ninguna llamada al device dentro del
  hook de `Reset`**.
- Tras `Reset` sólo se refresca el puntero del device si sigue siendo un device D3D8 válido
  (`IsRenderDevice`), evitando tocar memoria liberada.
- **Opt-out** (`D3D8Overlay.RuntimeEnabled`) — ver abajo.

Aun así, mientras se use el mod de ventana, **dejar el overlay desactivado**.

---

## 3. Cómo volver a activarlo

El overlay está **desactivado** si se cumple **cualquiera** de estas dos condiciones
(`D3D8Overlay.RuntimeEnabled`):

1. **Variable de entorno** `GTASDK_D3D8_OVERLAY` con valor `0`, `off` o `false`.
2. **Fichero marcador** `d3d8_overlay.off` en la carpeta donde está `GTASDKNET.dll`
   (normalmente `…\Grand Theft Auto Vice City\GTASDK.NET\`).

> **«Desactivado por defecto» significa que el paquete de instalación trae el marcador**, no que
> el código tenga otro valor por defecto: `D3D8Overlay.RuntimeEnabled` arranca en `true` y sólo
> se apaga si ve la variable o el fichero. Por eso, si **falta** `d3d8_overlay.off` (lo borraste,
> o actualizaste copiando sólo `GTASDKNET.dll` sobre una carpeta limpia), el overlay **se instala
> solo** y el log lo dice: `D3D8 overlay installed (device 0x…)`. Es exactamente lo que pasó
> durante las pruebas de la Fase 0: el marcador desapareció un rato y el overlay volvió a
> engancharse sin que nadie lo pidiera.
>
> Si no quieres depender de que el fichero sobreviva a las actualizaciones, usa la variable de
> entorno (opción B): no se puede perder al copiar carpetas.
>
> Y cuando el juego corre bajo un *shim* de compatibilidad (`apphelp.dll`), el log añade
> `Reset (slot 14) … is not d3d8 (apphelp.dll); skipped.` Es **normal**: `EndScene` y `Present`
> quedan enganchados y sólo se omite `Reset`, porque no se puede detourar código ajeno al
> renderer.

### Desactivarlo (recomendado si usas Windowed Mode)

```powershell
# Opción A: fichero marcador
New-Item -ItemType File -Force "C:\Program Files (x86)\Grand Theft Auto Vice City\GTASDK.NET\d3d8_overlay.off"

# Opción B: variable de entorno (sesión actual)
$env:GTASDK_D3D8_OVERLAY = "off"
```

### Reactivarlo

```powershell
# Opción A: borrar el marcador
Remove-Item "C:\Program Files (x86)\Grand Theft Auto Vice City\GTASDK.NET\d3d8_overlay.off"

# Opción B: quitar la variable
Remove-Item Env:\GTASDK_D3D8_OVERLAY
```

Después, **reinicia el juego** (el estado se lee una vez al arrancar).

Cuando esté activo, la consola mostrará algo como
`D3D8 overlay installed (device 0x…).`; si está desactivado,
`D3D8 overlay disabled via GTASDK_D3D8_OVERLAY=0 / d3d8_overlay.off; renderer hooks not installed.`

---

## 4. Uso desde un plugin

```csharp
using GTASDK.ViceCity;

// Dibujar un rectángulo sobre la escena (se guarda/restaura el estado del device).
D3D8Overlay.EndScene += device => D3D8Overlay.FillRect(20, 20, 200, 50, unchecked((int)0xA0FF00FF));
```

> El HUD del `VCTrainer` **no** usa este overlay: dibuja con `CFont` desde el evento `GameEvents.Draw`,
> que va por otro camino (hooks de funciones del juego, no del device D3D). Por eso el trainer funciona
> con el overlay desactivado.
