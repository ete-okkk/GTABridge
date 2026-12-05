# GTABridge.VC.Templates

Plantilla `dotnet new` para crear un plugin de **GTA Vice City 1.0 EN** con GTABridge.

## Desde nuget.org (recomendado)

```powershell
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiMod
cd MiMod
Copy-Item local.props.example local.props   # edita la carpeta de plugins del juego
dotnet build -t:Deploy
```

El proyecto restaura `GTABridge.VC` de nuget.org. No hace falta clonar el repo: el loader viaja
dentro del paquete y `Deploy` lo copia junto a `gta-vc.exe`.

## Desde los paquetes locales

Útil si trabajas en el repo del SDK o quieres probar un paquete sin publicar.

```powershell
.\pack.ps1
$tpl = Get-ChildItem .\artifacts\GTABridge.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1
dotnet new install $tpl.FullName

dotnet new gtabridge-plugin -n MiMod        # en la raíz del repo: ..\artifacts se añade si existe
cd MiMod
Copy-Item local.props.example local.props   # y edita la carpeta de plugins del juego
dotnet build -t:Deploy
```

Si creas el proyecto **fuera** del repo, indica dónde están los `.nupkg`:

```powershell
dotnet new gtabridge-plugin -n MiMod --Artifacts C:\ruta\al\SDK\artifacts
```

La plantilla genera el `.csproj` (con `PackageReference` a `GTABridge.VC`), `Plugin.cs`,
`dev.ps1`, `.gitignore`, `local.props.example` y un README con los pasos. Parámetros:
`-n` (nombre), `--Author` (autor del mod), `--Game vc` y `--Artifacts` (carpeta con los paquetes
locales; por defecto `..\artifacts`).
