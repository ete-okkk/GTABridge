# GTABridge.VC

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
    <PackageReference Include="GTABridge.VC" Version="1.*" />
  </ItemGroup>
</Project>
```

> Si trabajas desde el repo, añade `artifacts\` como fuente local (la plantilla lo hace sola si la
> carpeta existe) o usa el paquete publicado en nuget.org. Ver `docs/build.md` §8.

- El assembly sale como `<Nombre>.net.dll` sin configurar nada: el loader solo busca `*.net.dll`.
- `dotnet build` compila. `dotnet build -t:Deploy` copia el plugin **y** el runtime
  (`GTABridge.dll`, `EasyHook*.dll`, `System.*.dll`) a la carpeta de plugins, y
  `GTABridgeLoader.asi` junto a `gta-vc.exe` (la carpeta padre). No hay que descargar el loader
  aparte: viaja dentro de este paquete.
- `Deploy` lee `GameFolder` de `local.props` (junto al `.csproj`) o de la variable de entorno
  `GTABRIDGE_GAME_FOLDER`. Apunta a la carpeta **de plugins**, por ejemplo
  `...\Grand Theft Auto Vice City\GTABridge`. Si `gta-vc.exe` no está en la carpeta padre, no se
  toca nada y se avisa; `GTABridgeLoaderFolder` cambia el destino y
  `GTABridgeSkipLoader=true` desactiva la copia.

Lo más rápido es la plantilla:

```powershell
.\pack.ps1
dotnet new install (Get-ChildItem .\artifacts\GTABridge.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1).FullName
dotnet new gtabridge-plugin -n MiMod --author "Tu nombre"
cd MiMod
dotnet build -t:Deploy
```

## Soporte

El proyecto es público para leer y usar, pero **no acepta contribuciones** (sin pull requests).
Bugs en [GitHub Issues](https://github.com/ete-okkk/GTABridge/issues), dudas en
[GitHub Discussions](https://github.com/ete-okkk/GTABridge/discussions) y el Discord del proyecto
cuando esté disponible. Al reportar, adjunta el log de `GTABridge\logs\` y los pasos para
reproducirlo.
