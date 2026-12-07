# Direct3D 8 overlay (`D3D8Overlay`)

Reference document for the SDK's D3D8 overlay: **what it does**, **why it is disabled by
default** and **how to enable/disable it**.

> File: `GTABridge/ViceCity/D3DOverlay.cs` (class `GTABridge.ViceCity.D3D8Overlay`).

---

## 1. What it is and what it did

Vice City renders with **Direct3D 8** (`gta-vc.exe` imports `Direct3DCreate8` from `d3d8.dll`).
RenderWare keeps the live `IDirect3DDevice8*` in the global **`0x7897A8`**.

`D3D8Overlay` hooked **three vtable methods** of that device to expose events and
drawing utilities to plugins:

| Slot (vtable) | Method | SDK event | What for |
|---|---|---|---|
| 35 | `IDirect3DDevice8::EndScene` | `D3D8Overlay.EndScene` (raised **before** the original) | Draw **on top of the game scene** (the scene is still open). |
| 15 | `IDirect3DDevice8::Present` | `D3D8Overlay.Present` | Per-frame notification (after presentation). |
| 14 | `IDirect3DDevice8::Reset` | `D3D8Overlay.PreReset` / `PostReset` | The video mode changed: release/recreate your own resources. |

It also offered **drawing helpers** and utilities on the game device:
`SetRenderState`, `SetTexture`, `SetTextureStageState`, `SetVertexShader`, `DrawPrimitiveUP`,
`Clear`, plus `SaveState()`/`RestoreState()` (state block `D3DSBT_ALL` so as not to break
RenderWare's state) and `FillRect(...)` (solid rectangle with alpha). Also D3D constants
(`D3DRS_*`, `D3DFVF_*`, `D3DPT_*`, …).

Installation is **automatic when enabled** (opt-in, see §3): its own thread
(`VCPlugin.StartD3DOverlay`) waits for the device to exist and hooks the vtable. It only hooks if
the vtable entries fall **inside `d3d8.dll`** (it cannot detour random code). It is
installed **once per process**, launched from `VCPlugin.PluginInit()`.

---

## 2. Why it is disabled by default (Windowed Mode)

With VC's **"Windowed Mode" mod**, **resizing the window** made the game:

1. **Crash** (native AV `0xC0000005`) in `gta-vc.exe` `0x65D8F9` — the **teardown/recreation
   routine of RenderWare's D3D8 device** (`call [device_vtable+0x38]` = `Reset`, and then releasing the
   global COM objects `0x7897A8`/`0x7897AC`/`0x7897B0`). The native fault surfaced as a managed
   *Unhandled Exception* because it went through our hooks.
2. After hardening the handling of `Reset`, the crash disappeared but the game **froze** and the
   render stayed at the old scale.

**Cause**: the window mod does not tolerate us hooking `Reset`/`Present`/`EndScene` during its
device recreation. With the overlay **disabled, resize works fine** (confirmed in a session).

It is not a defect of the overlay *per se* (it only *reads* those globals), but a coexistence
incompatibility with that specific mod.

### Mitigations that stayed in the code

- The **`D3DSBT_ALL` state block** is **released before** `Reset` and **recreated lazily**
  (only when drawing, in `SaveState()`), so that **no call is made to the device inside the
  `Reset` hook**.
- After `Reset` the device pointer is only refreshed if it is still a valid D3D8 device
  (`IsRenderDevice`), avoiding touching freed memory.
- **Runtime switch** (`D3D8Overlay.RuntimeEnabled`) — see below.

Even so, while the window mod is in use, it is best to **leave the overlay disabled** (see §3).

---

## 3. Enabling and disabling it

**The overlay is DISABLED by default**: `D3D8Overlay.RuntimeEnabled` starts at `false` and the
installation thread hooks nothing. It is deliberate: hooking the device only helps when a
plugin draws through D3D8, and this way the SDK is safe by default with Windowed Mode and other render mods.

It is **enabled** (opt-in, read once per process) with **any** of these two:

1. **Environment variable** `GTABRIDGE_D3D8_OVERLAY` with the value `1`, `on` or `true`.
2. **Marker file** `d3d8_overlay.on` in the folder where `GTABridge.dll` is
   (normally `…\Grand Theft Auto Vice City\GTABridge\`).

And it is **forced off** with `GTABRIDGE_D3D8_OVERLAY=0`/`off`/`false` or with the marker
`d3d8_overlay.off`. If `d3d8_overlay.on` and `d3d8_overlay.off` coexist, the `.off` wins.

> The environment variable is the durable form: it is not lost when copying/updating folders. The
> `.on` marker is handy for a one-off A/B, but if you update by copying only `GTABridge.dll`
> onto a clean folder it **disappears** and the overlay is disabled again.
>
> When the game runs under a compatibility *shim* (`apphelp.dll`), the log adds
> `Reset (slot 14) … is not d3d8 (apphelp.dll); skipped.` This is **normal**: `EndScene` and `Present`
> stay hooked and only `Reset` is skipped, because code foreign to the renderer cannot be detoured. Consequence:
> on those machines `PreReset`/`PostReset` **do not fire** even if you change the resolution (slot 14 does not point to `d3d8.dll`).

### Enabling it (necessary if a plugin draws through D3D8)

```powershell
# Option A: environment variable (current session; the most durable across updates)
$env:GTABRIDGE_D3D8_OVERLAY = "1"

# Option B: marker file
New-Item -ItemType File -Force "C:\Program Files (x86)\Grand Theft Auto Vice City\GTABridge\d3d8_overlay.on"
```

### Disabling it

```powershell
# Option A: delete the marker (or do not create it)
Remove-Item "C:\Program Files (x86)\Grand Theft Auto Vice City\GTABridge\d3d8_overlay.on" -ErrorAction SilentlyContinue

# Option B: explicit environment variable
$env:GTABRIDGE_D3D8_OVERLAY = "0"

# Option C: blocking marker (wins over d3d8_overlay.on)
New-Item -ItemType File -Force "C:\Program Files (x86)\Grand Theft Auto Vice City\GTABridge\d3d8_overlay.off"
```

Afterwards, **restart the game** (the state is read once at startup).

When it is active, the console will show something like
`D3D8 overlay installed (device 0x…).`; if it is disabled,
`disabled by default; renderer hooks not installed. Set GTABRIDGE_D3D8_OVERLAY=1 or create d3d8_overlay.on next to GTABridge.dll to enable it.`

---

## 4. Use from a plugin

```csharp
using GTABridge.ViceCity;

// Draw a rectangle on top of the scene (the device state is saved/restored).
D3D8Overlay.EndScene += device => D3D8Overlay.FillRect(20, 20, 200, 50, unchecked((int)0xA0FF00FF));
```

> A plugin HUD does **not** use this overlay: it draws with `CFont` from the `GameEvents.Draw` event,
> which goes another way (hooks of game functions, not of the D3D device). That is why it works
> with the overlay disabled.
