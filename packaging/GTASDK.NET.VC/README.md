# GTASDK.NET.VC

SDK en C# para crear plugins de **GTA Vice City 1.0 EN** (wrapper de plugin-sdk).

## Uso

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net48</TargetFramework>
    <PlatformTarget>x86</PlatformTarget>
    <OutputType>Library</OutputType>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="GTASDK.NET.VC" Version="1.*" />
  </ItemGroup>
</Project>
```

> Todavía no está publicado en nuget.org: añade `artifacts\` como fuente local (o usa la plantilla,
> que genera el `nuget.config`). Ver `docs/build.md` §8.

- El assembly sale como `<Nombre>.net.dll` sin configurar nada: el loader solo busca `*.net.dll`.
- `dotnet build` compila. `dotnet build -t:Deploy` copia el plugin **y** el runtime
  (`GTASDKNET.dll`, `EasyHook*.dll`, `System.*.dll`) a la carpeta de plugins.
- `Deploy` lee `GameFolder` de `local.props` (junto al `.csproj`) o de la variable de entorno
  `GTASDK_GAME_FOLDER`. Apunta a la carpeta **de plugins**, por ejemplo
  `...\Grand Theft Auto Vice City\GTASDK.NET`.

Lo más rápido es la plantilla:

```powershell
.\pack.ps1
dotnet new install (Get-ChildItem .\artifacts\GTASDK.NET.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1).FullName
dotnet new gtasdk-vc-plugin -n MiMod --author "Tu nombre"
cd MiMod
dotnet build -t:Deploy
```
