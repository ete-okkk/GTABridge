# GTASDK.NET.VC.Templates

Plantilla `dotnet new` para crear un plugin de **GTA Vice City 1.0 EN** con GTASDK.NET.

```powershell
dotnet new install GTASDK.NET.VC.Templates
dotnet new gtasdk-vc-plugin -n MiMod
```

Genera el `.csproj` (con `PackageReference` a `GTASDK.NET.VC`), `Plugin.cs`, `dev.ps1`,
`.gitignore`, `local.props.example` y un README de cuatro pasos. Parámetros: `-n` (nombre),
`-author` (autor del mod) y `-game vc`.

Después:

```powershell
Copy-Item local.props.example local.props   # y edita la carpeta de plugins del juego
dotnet build -t:Deploy
```
