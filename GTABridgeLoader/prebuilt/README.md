# Precompiled loader

`GTABridgeLoader.asi` is the SDK's entry point: the game loads it from the **root** (next to
`gta-vc.exe`) and from there it initializes the `*.net.dll` plugins in `<juego>\GTABridge\`.

This binary is versioned on purpose:

- it travels inside `GTABridge.VC` (`build/native/GTABridgeLoader.asi`) and `Deploy` copies it
  next to the executable, so a freshly created mod works without downloading anything separately;
- the release zip includes it at the root;
- CI does not build C++/CLI (it needs the Visual Studio toolset), but it can package because the
  copy is here.

## Regenerating it

It is built with Visual Studio's MSBuild, not with `dotnet build`. The command and the toolset
settings are in [`docs/build.md`](../../docs/build.md) §6. After building:

```powershell
Copy-Item <salida>\GTABridgeLoader.asi GTABridgeLoader\prebuilt\GTABridgeLoader.asi -Force
```

`release.ps1` also copies to `prebuilt` the built binary it finds in
`GTABridgeLoader\bin\<Configuration>\` or `GTABridgeLoader\x86\<Configuration>\`, and fails if there
is none: a release without the loader would leave the packages useless.

## Current copy

| Field | Value |
|---|---|
| Built | 2026-12-05, `Release|Win32` |
| Size | 103,936 bytes |
| SHA-256 | `9E6E233D3E0B6CD56E9B65FE7D6A15BA44FA6EA34313C07108956D8081DDCF8A` |

Do not edit the `.asi` by hand. If the loader code changes, rebuild and update this table.
