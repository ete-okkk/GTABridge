# GTABridge.VC.Templates

Plantilla `dotnet new` para crear un plugin de **GTA Vice City 1.0 EN** con GTABridge.

> `GTABridge.VC` todavía no está publicado en nuget.org. Hasta que lo esté, instala la plantilla y
> el SDK desde los paquetes locales de `artifacts\`.

## Desde el repo del SDK (sin publicar)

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

## Cuando esté en nuget.org

```powershell
dotnet new install GTABridge.VC.Templates
dotnet new gtabridge-plugin -n MiMod
```

El proyecto restaura de nuget.org. Si quieres usar los `.nupkg` locales, pásalos con
`--Artifacts` al crear el proyecto.
