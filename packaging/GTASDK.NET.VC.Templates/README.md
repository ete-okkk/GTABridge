# GTASDK.NET.VC.Templates

Plantilla `dotnet new` para crear un plugin de **GTA Vice City 1.0 EN** con GTASDK.NET.

> `GTASDK.NET.VC` todavía no está publicado en nuget.org. Hasta que lo esté, instala la plantilla y
> el SDK desde los paquetes locales de `artifacts\`.

## Desde el repo del SDK (sin publicar)

```powershell
.\pack.ps1
$tpl = Get-ChildItem .\artifacts\GTASDK.NET.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1
dotnet new install $tpl.FullName

dotnet new gtasdk-vc-plugin -n MiMod        # en la raíz del repo: nuget.config usa ..\artifacts
cd MiMod
Copy-Item local.props.example local.props   # y edita la carpeta de plugins del juego
dotnet build -t:Deploy
```

Si creas el proyecto **fuera** del repo, indica dónde están los `.nupkg`:

```powershell
dotnet new gtasdk-vc-plugin -n MiMod --Artifacts C:\ruta\al\SDK\artifacts
```

La plantilla genera el `.csproj` (con `PackageReference` a `GTASDK.NET.VC`), `Plugin.cs`,
`nuget.config`, `dev.ps1`, `.gitignore`, `local.props.example` y un README con los pasos. Parámetros:
`-n` (nombre), `--Author` (autor del mod), `--Game vc` y `--Artifacts` (carpeta con los paquetes
locales; por defecto `..\artifacts`).

## Cuando esté en nuget.org

```powershell
dotnet new install GTASDK.NET.VC.Templates
dotnet new gtasdk-vc-plugin -n MiMod
```

En ese caso borra la entrada `gtasdk-local` de `nuget.config` para que el proyecto use el feed
público.
