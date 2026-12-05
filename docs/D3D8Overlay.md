# Overlay Direct3D 8 (`D3D8Overlay`)

Documento de referencia del overlay D3D8 del SDK: **qué hace**, **por qué está desactivado por
defecto** y **cómo activarlo/desactivarlo**.

> Archivo: `GTABridge/ViceCity/D3DOverlay.cs` (clase `GTABridge.ViceCity.D3D8Overlay`).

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

La instalación es **automática cuando está activado** (opt-in, ver §3): un hilo propio
(`VCPlugin.StartD3DOverlay`) espera a que exista el device y engancha la vtable. Sólo engancha si
las entradas de la vtable caen **dentro de `d3d8.dll`** (no puede detourar código aleatorio). Se
instala **una vez por proceso**, lanzado desde `VCPlugin.PluginInit()`.

---

## 2. Por qué está desactivado por defecto (Windowed Mode)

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
- **Interruptor en runtime** (`D3D8Overlay.RuntimeEnabled`) — ver abajo.

Aun así, mientras se use el mod de ventana, conviene **dejar el overlay desactivado** (ver §3).

---

## 3. Activarlo y desactivarlo

**El overlay está DESACTIVADO por defecto**: `D3D8Overlay.RuntimeEnabled` arranca en `false` y el
hilo de instalación no engancha nada. Es deliberado: enganchar el device solo aporta cuando un
plugin dibuja por D3D8, y así el SDK es seguro por defecto con Windowed Mode y otros mods de render.

Se **activa** (opt-in, leído una vez por proceso) con **cualquiera** de estas dos:

1. **Variable de entorno** `GTABRIDGE_D3D8_OVERLAY` con valor `1`, `on` o `true`.
2. **Fichero marcador** `d3d8_overlay.on` en la carpeta donde está `GTABridge.dll`
   (normalmente `…\Grand Theft Auto Vice City\GTABridge\`).

Y se **fuerza a desactivado** con `GTABRIDGE_D3D8_OVERLAY=0`/`off`/`false` o con el marcador
`d3d8_overlay.off`. Si conviven `d3d8_overlay.on` y `d3d8_overlay.off`, gana el `.off`.

> La variable de entorno es la forma duradera: no se pierde al copiar/actualizar carpetas. El
> marcador `.on` es cómodo para un A/B puntual, pero si actualizas copiando sólo `GTABridge.dll`
> sobre una carpeta limpia **desaparece** y el overlay vuelve a estar desactivado.
>
> Cuando el juego corre bajo un *shim* de compatibilidad (`apphelp.dll`), el log añade
> `Reset (slot 14) … is not d3d8 (apphelp.dll); skipped.` Es **normal**: `EndScene` y `Present`
> quedan enganchados y sólo se omite `Reset`, porque no se puede detourar código ajeno al
> renderer. Consecuencia: en esas máquinas `PreReset`/`PostReset` **no se disparan** aunque
> cambies la resolución (el slot 14 no apunta a `d3d8.dll`).

### Activarlo (necesario si un plugin dibuja por D3D8)

```powershell
# Opción A: variable de entorno (sesión actual; la más duradera entre actualizaciones)
$env:GTABRIDGE_D3D8_OVERLAY = "1"

# Opción B: fichero marcador
New-Item -ItemType File -Force "C:\Program Files (x86)\Grand Theft Auto Vice City\GTABridge\d3d8_overlay.on"
```

### Desactivarlo

```powershell
# Opción A: borrar el marcador (o no crearlo)
Remove-Item "C:\Program Files (x86)\Grand Theft Auto Vice City\GTABridge\d3d8_overlay.on" -ErrorAction SilentlyContinue

# Opción B: variable de entorno explícita
$env:GTABRIDGE_D3D8_OVERLAY = "0"

# Opción C: marcador de bloqueo (gana sobre d3d8_overlay.on)
New-Item -ItemType File -Force "C:\Program Files (x86)\Grand Theft Auto Vice City\GTABridge\d3d8_overlay.off"
```

Después, **reinicia el juego** (el estado se lee una vez al arrancar).

Cuando esté activo, la consola mostrará algo como
`D3D8 overlay installed (device 0x…).`; si está desactivado,
`disabled by default; renderer hooks not installed. Set GTABRIDGE_D3D8_OVERLAY=1 or create d3d8_overlay.on next to GTABridge.dll to enable it.`

---

## 4. Uso desde un plugin

```csharp
using GTABridge.ViceCity;

// Dibujar un rectángulo sobre la escena (se guarda/restaura el estado del device).
D3D8Overlay.EndScene += device => D3D8Overlay.FillRect(20, 20, 200, 50, unchecked((int)0xA0FF00FF));
```

> El HUD del `VCTrainer` **no** usa este overlay: dibuja con `CFont` desde el evento `GameEvents.Draw`,
> que va por otro camino (hooks de funciones del juego, no del device D3D). Por eso el trainer funciona
> con el overlay desactivado.
