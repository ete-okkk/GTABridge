# Loader precompilado

`GTABridgeLoader.asi` es el punto de entrada del SDK: el juego lo carga desde la **raíz**
(junto a `gta-vc.exe`) y desde ahí inicializa los plugins `*.net.dll` de `<juego>\GTABridge\`.

Este binario se versiona a propósito:

- viaja dentro de `GTABridge.VC` (`build/native/GTABridgeLoader.asi`) y `Deploy` lo copia
  junto al ejecutable, así que un mod recién creado funciona sin descargar nada aparte;
- el zip de release lo incluye en la raíz;
- la CI no compila C++/CLI (necesita el toolset de Visual Studio), pero puede empaquetar
  porque la copia está aquí.

## Regenerarlo

Se compila con MSBuild de Visual Studio, no con `dotnet build`. El comando y los ajustes de
toolset están en [`docs/build.md`](../../docs/build.md) §6. Después de compilar:

```powershell
Copy-Item <salida>\GTABridgeLoader.asi GTABridgeLoader\prebuilt\GTABridgeLoader.asi -Force
```

`release.ps1` también copia a `prebuilt` el binario compilado que encuentre en
`GTABridgeLoader\bin\<Configuration>\` o `GTABridgeLoader\x86\<Configuration>\`, y falla si no
hay ninguno: una release sin loader dejaría los paquetes inservibles.

## Copia actual

| Campo | Valor |
|---|---|
| Compilado | 2026-12-05, `Release|Win32` |
| Tamaño | 103.936 bytes |
| SHA-256 | `9E6E233D3E0B6CD56E9B65FE7D6A15BA44FA6EA34313C07108956D8081DDCF8A` |

No edites el `.asi` a mano. Si cambia el código del loader, recompila y actualiza esta tabla.
