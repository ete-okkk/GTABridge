# Compatibility

> Matrix of what GTABridge supports and what has been tested. **The only supported build is
> GTA Vice City 1.0 EN**: the addresses are absolute and there is no multi-version table.

## Game

| | |
|---|---|
| Game | **GTA Vice City 1.0 EN** (the `gta-vc.exe` of 3,088,896 bytes, PE CheckSum `0x2F4042`) |
| Other VC builds (1.1, Steam, Trilogy, ES/DE…) | **No**. `GameInfo` does not recognize them and no hooks are installed |
| Patched `.exe` (no-CD, widescreen) | Keeps the addresses: it is allowed with `GTABRIDGE_ALLOWPATCHEDEXE=1`, warning in the log |
| GTA III / San Andreas | **Frozen**. Not supported |

If `GameInfo.Version == ViceCity10en` but `!IsFingerprintExact`, the SDK **installs no hooks and loads
no plugins** and leaves it written in the log. `hooks: 0` in the console means exactly that.

## Platform

| | |
|---|---|
| System | Windows 10/11 x86 and x64 (the game runs in 32 bits; the SDK is x86) |
| Runtime | .NET Framework **4.8** (included in Windows 10/11) |
| Loader | Ultimate ASI Loader. VC already includes `vorbisFile.dll`, which looks for `*.asi` in the root |
| Plugin loading | `*.net.dll` (precompiled), and `*.cs` / `*.vb` sources compiled on the fly |
| D3D | Direct3D **8** (what RenderWare uses in VC) |

## Build tools

| | |
|---|---|
| Repo SDK | .NET SDK 8 (the projects are `net48`/`x86`; SDK 8 only provides MSBuild) |
| IDE | Visual Studio 2022/2026 with the .NET Framework 4.8 *targeting pack* |
| Loader (C++/CLI) | Visual Studio MSBuild; see [`build.md`](build.md). It is not built in CI |
| `.cs` sources on the fly | Roslyn **out of process** (VS/MSBuild or the SDK's `csc.dll`); without a toolchain, C# 5 |

## Third-party mods and environment

| Case | Status | Note |
|---|---|---|
| Several SDK plugins at once | Supported | Tested with several development plugins loaded in the same session |
| Windowed Mode / mods that recreate the D3D8 device | **Known risk** | The game/mod teardown may AV on `Reset`; the D3D8 overlay is **disabled by default** (`GTABRIDGE_D3D8_OVERLAY=1` or `d3d8_overlay.on` to enable it). See [`D3D8Overlay.md`](D3D8Overlay.md) |
| Other ASI (CLEO, SilentPatch, your own ASI Loader…) | No guarantee | The case is documented if a reproducible failure appears; use `GTABRIDGE_DISABLE`/`GTABRIDGE_SAFEMODE=1` to bisect |
| Antivirus / SmartScreen | Possible false positives | Injecting an `.asi` and `EasyHook` are techniques some AVs flag; it is not exclusive to this SDK |
| Reproducing a failure | `GTABRIDGE_SAFEMODE=1` (no hooks and no plugins) and `GTABRIDGE_DISABLE=Id1,Id2` | See [`reportar-bug.md`](reportar-bug.md) |
| Saving/loading, cutscenes, Wasted/Busted | Manual paths | They are not automated in the smoke; with `GTABRIDGE_SMOKE=guided` the log leaves evidence (`RestartGame`, cutscene, player state) |

## What the SDK does not do

- It does not modify `gta-vc.exe` on disk (it only patches in memory).
- It does not include or redistribute Rockstar assets.
- It does not load Roslyn inside the game process (without binding redirects, `System.*` would clash).
- It does not support `Span<T>`/`Memory<T>` on the hot path (see rule 3 of [`gotchas.md`](gotchas.md)).
