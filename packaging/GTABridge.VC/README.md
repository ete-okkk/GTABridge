# GTABridge.VC

C# SDK for writing plugins for **GTA Vice City 1.0 EN** (a plugin-sdk wrapper).

## Usage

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

> If you work from the repo, add `artifacts\` as a local source (the template does it automatically
> when the folder exists) or use the package published on nuget.org. See `docs/en/build.md` §8.

- The assembly is emitted as `<Name>.net.dll` with no configuration: the loader only looks for
  `*.net.dll`.
- `dotnet build` compiles. `dotnet build -t:Deploy` copies the plugin **and** the runtime
  (`GTABridge.dll`, `EasyHook*.dll`, `System.*.dll`) into the plugins folder, and
  `GTABridgeLoader.asi` next to `gta-vc.exe` (the parent folder). You do not need to download the
  loader separately: it ships inside this package.
- `Deploy` reads `GameFolder` from `local.props` (next to the `.csproj`) or from the
  `GTABRIDGE_GAME_FOLDER` environment variable. It points to the **plugins** folder, for example
  `...\Grand Theft Auto Vice City\GTABridge`. If `gta-vc.exe` is not in the parent folder, nothing
  is touched and a warning is printed; `GTABridgeLoaderFolder` changes the destination and
  `GTABridgeSkipLoader=true` disables the copy.

The fastest path is the template:

```powershell
.\pack.ps1
dotnet new install (Get-ChildItem .\artifacts\GTABridge.VC.Templates.*.nupkg |
    Sort-Object LastWriteTime | Select-Object -Last 1).FullName
dotnet new gtabridge-plugin -n MyMod --author "Your name"
cd MyMod
dotnet build -t:Deploy
```

## Support

The project is public to read and use, but **it does not accept contributions** (no pull requests).
Bugs in [GitHub Issues](https://github.com/ete-okkk/GTABridge/issues), questions in
[GitHub Discussions](https://github.com/ete-okkk/GTABridge/discussions) and the project Discord
when it is available. When reporting, attach the log from `GTABridge\logs\` and the steps to
reproduce it.
